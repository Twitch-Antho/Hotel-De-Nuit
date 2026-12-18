using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// Règles de l'Étage 5 « Le Jardin d'hiver » (aperçu de la mise à jour, partagé sur le réseau).
    /// But : trouver les 3 Graines de Lune et les planter dans la vasque haute de la fontaine.
    /// La 3e graine réveille l'Arbre de Lune et rend la Fleur-Gueule furieuse : c'est la fuite.
    /// 90 secondes pour que tous les survivants rejoignent l'ascenseur ; les retardataires sont perdus.
    /// </summary>
    public class Etage5Game : NetworkBehaviour
    {
        public const int SeedCount = 3;
        public const long InPlace = -1, Planted = -2;

        public static Etage5Game Instance { get; private set; }

        [Tooltip("Durée de la fuite (secondes) après la 3e graine.")]
        public float fleeDuration = 90f;

        /// <summary>État de chaque graine : -1 à sa place, -2 plantée, sinon l'identifiant du joueur qui la porte.</summary>
        public NetworkList<long> Seeds;
        /// <summary>Heure serveur de la fin de la fuite (-1 : pas de fuite).</summary>
        public readonly NetworkVariable<float> FleeEnd = new(-1f);
        /// <summary>0 : en cours, 1 : l'équipe a fui, 2 : le jardin a gardé tout le monde.</summary>
        public readonly NetworkVariable<byte> Outcome = new(0);

        GUIStyle _style, _big, _introTitle, _introText, _center;

        bool _introOpen = true;
        float _introShownAt = -1f;
        /// <summary>Heure de la fin de l'étage (fuite ou défaite), -1 tant que ça continue.</summary>
        float _endedAt = -1f;
        float _allDeadFor;
        /// <summary>Le temps de lire le message de fin, puis l'ascenseur ramène tout le monde à la boutique.</summary>
        const float ReturnDelay = 6f;

        void Awake() => Seeds = new NetworkList<long>();

        [Tooltip("La Fleur-Gueule (prefab réseau), qui apparaît dans son nid.")]
        public NetworkObject fleurPrefab;
        public const string NestMarker = "Nid de la Fleur-Gueule (apparition)";

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer) return;
            if (Seeds.Count == 0)
                for (int i = 0; i < SeedCount; i++) Seeds.Add(InPlace);
            var nest = GameObject.Find(NestMarker);
            if (fleurPrefab != null && nest != null && FleurGueuleMonster.Instance == null)
                Instantiate(fleurPrefab, nest.transform.position, nest.transform.rotation).Spawn(true);
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        public int PlantedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Seeds.Count; i++) if (Seeds[i] == Planted) n++;
                return n;
            }
        }

        public bool Fleeing => FleeEnd.Value > 0f && Outcome.Value == 0;
        public float FleeRemaining => Mathf.Max(0f, FleeEnd.Value - NetworkManager.ServerTime.TimeAsFloat);

        /// <summary>Nombre de graines portées par ce joueur.</summary>
        public int CarriedBy(ulong clientId)
        {
            int n = 0;
            for (int i = 0; i < Seeds.Count; i++) if (Seeds[i] == (long)clientId) n++;
            return n;
        }

        public long SeedState(int index) => index >= 0 && index < Seeds.Count ? Seeds[index] : InPlace;

        // ------------------------------------------------------------------
        // Demandes des joueurs
        // ------------------------------------------------------------------

        [Rpc(SendTo.Server)]
        public void TakeSeedRpc(int index, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (index < 0 || index >= Seeds.Count || Seeds[index] != InPlace || Outcome.Value != 0) return;
            if (!PlayerNetwork.All.TryGetValue(sender, out var player) || player.IsDead) return;
            Seeds[index] = (long)sender;
            Announce($"{player.DisplayName} a trouvé une Graine de Lune.");
        }

        [Rpc(SendTo.Server)]
        public void PlantRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (Outcome.Value != 0 || !PlayerNetwork.All.TryGetValue(sender, out var player) || player.IsDead) return;
            bool any = false;
            for (int i = 0; i < Seeds.Count; i++)
                if (Seeds[i] == (long)sender) { Seeds[i] = Planted; any = true; }
            if (!any) return;
            int planted = PlantedCount;
            var gm = GameManager.Instance;
            if (gm != null) gm.MapPieces.Value = planted; // l'objectif du HUD compte les graines plantées
            if (planted < SeedCount)
            {
                Announce($"{player.DisplayName} a planté une Graine de Lune : {planted}/{SeedCount}.");
                return;
            }
            FleeEnd.Value = NetworkManager.ServerTime.TimeAsFloat + fleeDuration;
            Announce("L'Arbre de Lune s'éveille... et la Fleur-Gueule enrage. FUYEZ vers l'ascenseur !");
        }

        /// <summary>Quelqu'un tousse (pollen) : tout le monde l'entend, à sa position.</summary>
        [Rpc(SendTo.Everyone)]
        public void CoughRpc(Vector3 position)
        {
            AudioSource.PlayClipAtPoint(CoughClip(), position, 0.9f);
        }

        static AudioClip _cough;

        /// <summary>Toux : trois quintes de souffle rauque (bruit filtré qui claque puis s'éteint).</summary>
        static AudioClip CoughClip()
        {
            if (_cough != null) return _cough;
            const int rate = 22050;
            var rng = new System.Random(21);
            var data = new float[rate];
            float lp = 0f;
            foreach (var (start, amp) in new[] { (0f, 1f), (0.28f, 0.8f), (0.55f, 0.6f) })
                for (int i = 0; i < rate * 0.25f; i++)
                {
                    float t = i / (float)rate;
                    lp += (((float)rng.NextDouble() * 2f - 1f) - lp) * 0.3f;
                    float voice = Mathf.Sin(2f * Mathf.PI * (180f - t * 120f) * t) * 0.3f;
                    int k = Mathf.RoundToInt(start * rate) + i;
                    if (k < data.Length) data[k] += (lp + voice) * amp * Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * 14f);
                }
            float peak = 0.001f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] /= peak;
            _cough = AudioClip.Create("Toux", data.Length, 1, rate, false);
            _cough.SetData(data, 0);
            return _cough;
        }


        /// <summary>
        /// Fin de l'étage. Dans le jeu principal (la boutique est dans la même scène) : vente et boutique, comme les
        /// autres étages. Dans la scène de test séparée : retour au jeu principal par changement de scène.
        /// </summary>
        void Finish(bool fled, string message)
        {
            var gm = GameManager.Instance;
            var layout = LevelLayout.Instance;
            if (gm != null && layout != null && layout.shopSpawnPoints != null && layout.shopSpawnPoints.Length > 0) gm.FinishGarden(fled, message);
            else Network.NetworkBootstrap.ReturnToShop(message);
        }
        void Announce(string text)
        {
            var gm = GameManager.Instance;
            if (gm != null) gm.Announce(text);
        }

        // ------------------------------------------------------------------
        // Serveur : graines perdues, fin de la fuite
        // ------------------------------------------------------------------

        void Update()
        {
            // Présentation : Entrée la ferme, F1 la rouvre ; elle se ferme seule au bout de 45 s.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (_introOpen && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) _introOpen = false;
                else if (keyboard.f1Key.wasPressedThisFrame) { _introOpen = !_introOpen; _introShownAt = Time.time; }
            }
            if (_introOpen && _introShownAt > 0f && Time.time - _introShownAt > 45f) _introOpen = false;

            if (!IsServer) return;
            // Toute l'équipe est morte (pendant la fouille ou la fuite) : quelques secondes, puis retour à la boutique.
            if (Outcome.Value == 0 && PlayerNetwork.All.Count > 0 && PlayerNetwork.All.Values.All(p => p.IsDead))
            {
                _allDeadFor += Time.deltaTime;
                if (_allDeadFor > 4f) Finish(false, "Toute l'équipe est tombée dans le Jardin d'hiver...");
                return;
            }
            _allDeadFor = 0f;
            if (Outcome.Value != 0)
            {
                // Fin de l'étage : retour au jeu principal, directement à la boutique.
                if (_endedAt < 0f) _endedAt = Time.time;
                else if (Time.time - _endedAt > ReturnDelay)
                    Finish(Outcome.Value == 1, Outcome.Value == 1 ? "Vous avez fui le Jardin d'hiver !" : "Le Jardin d'hiver a gardé les retardataires...");
                return;
            }

            // Le porteur est mort (ou parti) : la graine retourne à sa place.
            for (int i = 0; i < Seeds.Count; i++)
            {
                long s = Seeds[i];
                if (s < 0) continue;
                if (!PlayerNetwork.All.TryGetValue((ulong)s, out var carrier) || carrier.IsDead) Seeds[i] = InPlace;
            }

            if (!Fleeing) return;
            var layout = LevelLayout.Instance;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            bool allSafe = alive.Count > 0 && alive.All(p => layout != null && layout.IsInSpawnZone(p.transform.position));
            if (allSafe)
            {
                Outcome.Value = 1;
                GameManager.MarkEndingReached();
                Announce("Les portes de l'ascenseur se referment sur le Jardin d'hiver. Vous avez fui !");
                return;
            }
            if (FleeRemaining > 0f) return;
            // Trop tard : le jardin garde ceux qui ne sont pas dans l'ascenseur.
            int saved = 0;
            foreach (var p in alive)
            {
                if (layout != null && layout.IsInSpawnZone(p.transform.position)) { saved++; continue; }
                p.TakeDamage(9999, "le Jardin d'hiver");
            }
            Outcome.Value = (byte)(saved > 0 ? 1 : 2);
            if (saved > 0) GameManager.MarkEndingReached();
            Announce(saved > 0 ? "L'ascenseur part sans les retardataires..." : "Personne n'a atteint l'ascenseur. Le jardin vous a gardés.");
        }

        // ------------------------------------------------------------------
        // Affichage : graines, compte à rebours de la fuite, fin
        // ------------------------------------------------------------------

        void OnGUI()
        {
            if (!IsSpawned || World.BasementCinematic.IsPlaying) return;
            GUI.depth = -50; // par-dessus le HUD (la présentation « Level 5 ??? » couvre la carte le temps de la lire)
            float s = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float w = Screen.width / s;
            const float h = 1080f;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.UpperCenter, richText = true };
            _big ??= new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true };

            ulong me = NetworkManager.LocalClientId;
            int carried = CarriedBy(me);
            string text = $"<color=#9CD7FF>Graines de Lune plantées : {PlantedCount}/{SeedCount}</color>";
            if (carried > 0) text += $"\n<color=#CFE9FF>Tu portes {carried} graine{(carried > 1 ? "s" : "")}</color>";
            // À gauche, sous la carte et l'état de l'étage, sur un bandeau sombre
            // (la droite est prise par les missions, le haut au centre par les messages).
            var box = new Rect(15f, 530f, 340f, carried > 0 ? 64f : 36f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x, box.y + 4f, box.width, box.height), text, _style);

            if (Fleeing)
            {
                float t = FleeRemaining;
                var c = t < 20f && Mathf.Repeat(Time.time, 0.6f) < 0.3f ? "#FF3030" : "#FFB0A0";
                GUI.Label(new Rect(0f, h / 2f - 260f, w, 70f), $"<color={c}>FUYEZ ! {Mathf.FloorToInt(t / 60f)}:{Mathf.FloorToInt(t % 60f):00}</color>", _big);
            }
            else if (Outcome.Value != 0)
            {
                GUI.Label(new Rect(0f, h / 2f - 260f, w, 70f), Outcome.Value == 1 ? "<color=#BFF5C0>Vous avez fui le Jardin d'hiver</color>" : "<color=#FF6060>Le jardin vous a gardés</color>", _big);
                _center ??= new GUIStyle(_style) { alignment = TextAnchor.UpperCenter };
                GUI.Label(new Rect(0f, h / 2f - 185f, w, 40f), "<color=#E8DCC0>L'ascenseur vous ramène à la boutique...</color>", _center);
            }

            DrawIntro();
            GUI.matrix = Matrix4x4.identity;
        }
        /// <summary>
        /// « Level 5 ??? » en haut à gauche : ce niveau n'a pas le même but que les autres, on l'explique
        /// clairement à l'arrivée (pas d'images : on découvre le jardin et ses dangers en jouant). Fermé : un onglet « F1 ».
        /// </summary>
        void DrawIntro()
        {
            if (PlayerNetwork.Local == null) return;
            if (_introShownAt < 0f) _introShownAt = Time.time;
            var gold = new Color(1f, 0.8f, 0.35f);
            if (_introTitle == null)
            {
                _introTitle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, richText = true };
                _introTitle.normal.textColor = gold;
                _introText = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, richText = true };
                _introText.normal.textColor = new Color(0.93f, 0.9f, 0.84f);
            }

            if (!_introOpen)
            {
                // Onglet discret à droite de la carte.
                var tab = new Rect(345f, 15f, 190f, 30f);
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(tab, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(tab.x + 10f, tab.y + 4f, tab.width, 24f), "<b>Level 5 : le but</b>  <color=#BBBBBB>F1</color>", _introText);
                return;
            }

            var box = new Rect(15f, 15f, 600f, 345f);
            GUI.color = new Color(0.05f, 0.04f, 0.035f, 1f); // opaque : la carte et le texte du HUD ne transparaissent pas
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = gold;
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, 3f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(box.x, box.y, 3f, box.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUI.Label(new Rect(box.x + 20f, box.y + 12f, box.width - 40f, 40f), "LEVEL 5 : LE JARDIN D'HIVER", _introTitle);
            GUI.Label(new Rect(box.x + 20f, box.y + 52f, box.width - 40f, 50f),
                "<i>Ici, pas de bouts de carte ni de clé : le but change.</i>", _introText);

            GUI.Label(new Rect(box.x + 20f, box.y + 90f, box.width - 40f, 260f),
                "<b><color=#FFCC59>LE BUT</color></b>\n" +
                "1.  Trouvez les <b>3 Graines de Lune</b> (elles brillent) cachées dans le jardin.\n" +
                "2.  Plantez-les dans la vasque de la <b>fontaine</b>, au pied de l'Arbre de Lune (au centre de la Serre).\n" +
                "3.  À la 3e graine : <b>90 secondes</b> pour revenir <b>tous à l'ascenseur</b>.\n\n" +
                "<b><color=#FFCC59>ATTENTION</color></b>\n" +
                "Quelque chose vit sous la terre et vient vers le bruit.\n" +
                "Le pollen fait tousser : maintenez <b>B</b> pour retenir votre souffle.", _introText);
            GUI.Label(new Rect(box.x + 20f, box.yMax - 32f, box.width - 40f, 24f),
                "<color=#AAAAAA>Entrée : compris  ·  F1 : revoir</color>", _introText);
        }
    }
}
