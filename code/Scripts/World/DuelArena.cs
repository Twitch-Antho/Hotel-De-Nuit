using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// La Rotonde (Mode duel, planches de Claude Design du 18/12) : tout ce qui vit dans l'arène, calculé sur chaque PC.
    /// Bord de piste et bannières aux couleurs des joueurs, médaillons, deux projecteurs de poursuite (le meneur, le
    /// dernier K.O.), la foule fantôme de la galerie qui se lève, les étoiles au-dessus des K.O., et les sons.
    /// Rien ne s'allume tant que ce joueur n'est pas dans l'arène.
    /// </summary>
    public class DuelArena : MonoBehaviour
    {
        public static DuelArena Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        public Transform[] spawnPoints;
        [Tooltip("Ne s'active que pour un joueur dans l'arène (lumières, foule).")]
        public GameObject live;
        [Tooltip("Dans l'ordre des couleurs de combinaison : rouge, bleu, vert, jaune, violet.")]
        public Renderer[] rim;
        public GameObject[] banners, rolledBanners;
        public Renderer[] medals;
        public Light leaderSpot, koSpot;
        public Transform[] crowd, crowdArms;
        public Material starMaterial;

        static readonly int Emission = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _block;
        AudioSource _ambience;
        Vector3[] _crowdHome;
        Renderer _leaderBeam, _koBeam;
        float _excited, _spotBase;
        byte _phase;
        bool _inside;
        readonly float[] _medalGlow = new float[8];
        readonly Color[] _medalColor = new Color[8];
        readonly Dictionary<ulong, float> _ko = new();
        readonly Dictionary<ulong, Transform> _stars = new();
        Vector3 _koAt;
        float _koShown = -10f;

        void Awake()
        {
            Instance = this;
            _block = new MaterialPropertyBlock();
            _crowdHome = crowd.Select(c => c.localPosition).ToArray();
            _spotBase = leaderSpot.intensity;
            _leaderBeam = leaderSpot.GetComponentInChildren<MeshRenderer>(true);
            _koBeam = koSpot.GetComponentInChildren<MeshRenderer>(true);
            live.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static Color Suit(PlayerNetwork p) => PlayerNetwork.SuitColors[Mathf.Clamp(p.ColorIndex.Value, 0, PlayerNetwork.SuitColors.Length - 1)];

        void Update()
        {
            var gm = GameManager.Instance;
            var me = PlayerNetwork.Local;
            bool inside = gm != null && me != null && me.InDuel.Value && gm.Phase.Value == GamePhase.Attente;
            if (inside != _inside) Enter(inside, gm);
            if (!inside) return;

            var players = GameManager.DuelRanking();
            UpdateSounds(gm);
            UpdateKo(gm, players);
            UpdateColors(players);
            UpdateSpots(players);
            UpdateCrowd();
        }

        void Enter(bool inside, GameManager gm)
        {
            _inside = inside;
            live.SetActive(inside);
            if (inside)
            {
                _phase = gm.DuelPhase.Value;
                _ko.Clear();
                _excited = 0f;
                if (_ambience == null)
                {
                    _ambience = gameObject.AddComponent<AudioSource>();
                    _ambience.clip = ProceduralAudio.Custom("Arene_Ambiance");
                    _ambience.loop = true;
                    _ambience.spatialBlend = 0f;
                    _ambience.volume = 0.3f;
                }
                _ambience.Play();
                return;
            }
            if (_ambience != null) _ambience.Stop();
            foreach (var s in _stars.Values) if (s != null) Destroy(s.gameObject);
            _stars.Clear();
        }

        void UpdateSounds(GameManager gm)
        {
            byte phase = gm.DuelPhase.Value;
            if (phase == _phase) return;
            if (phase == GameManager.DuelFight) ProceduralAudio.PlayMonster2D("Arene_Gong", 0.8f);
            if (phase == GameManager.DuelOver)
            {
                ProceduralAudio.PlayMonster2D("Arene_Cloche_Fin", 0.8f);
                ProceduralAudio.PlayMonster2D("Arene_Applaudissements_Fin", 0.7f);
                _excited = 8f;
            }
            _phase = phase;
        }

        /// <summary>Un joueur tombe (la foule crie), puis se relève sur un médaillon qui s'éclaire 1 s de sa couleur.</summary>
        void UpdateKo(GameManager gm, List<PlayerNetwork> players)
        {
            foreach (var p in players)
            {
                _ko.TryGetValue(p.OwnerClientId, out float before);
                float now = p.DuelKoUntil.Value;
                if (now > 0f && now != before)
                {
                    _koAt = p.transform.position;
                    _koShown = Time.time;
                    _excited = Mathf.Max(_excited, 3f);
                    ProceduralAudio.PlayMonster2D("Arene_Foule_KO", 0.75f);
                }
                if (now <= 0f && before > 0f && gm.DuelPhase.Value == GameManager.DuelFight) StartCoroutine(WakeUp(p));
                _ko[p.OwnerClientId] = now;
                UpdateStars(p, now > 0f);
            }
            if (_stars.Count <= players.Count) return;
            foreach (var id in _stars.Keys.Where(id => players.All(p => p.OwnerClientId != id)).ToList())
            {
                if (_stars[id] != null) Destroy(_stars[id].gameObject);
                _stars.Remove(id);
            }
        }

        System.Collections.IEnumerator WakeUp(PlayerNetwork p)
        {
            yield return new WaitForSeconds(0.2f); // le temps que sa nouvelle place arrive par le réseau
            if (p == null) yield break;
            int best = 0;
            for (int i = 1; i < medals.Length; i++)
                if ((medals[i].transform.position - p.transform.position).sqrMagnitude < (medals[best].transform.position - p.transform.position).sqrMagnitude) best = i;
            _medalGlow[best] = 1f;
            _medalColor[best] = Suit(p);
            ProceduralAudio.PlayMonster("Arene_Reapparition", medals[best].transform.position, 0.8f, 3f, 25f);
        }

        /// <summary>Cinq étoiles dorées qui tournent au-dessus de la tête (pas de sang dans la Rotonde).</summary>
        void UpdateStars(PlayerNetwork p, bool on)
        {
            _stars.TryGetValue(p.OwnerClientId, out var ring);
            if (!on)
            {
                if (ring != null && ring.gameObject.activeSelf) ring.gameObject.SetActive(false);
                return;
            }
            if (ring == null)
            {
                ring = new GameObject("Étoiles du K.O.").transform;
                ring.SetParent(transform, false);
                for (int i = 0; i < 5; i++)
                for (int k = 0; k < 2; k++) // deux carrés croisés : une étoile
                {
                    var star = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(star.GetComponent<Collider>());
                    star.transform.SetParent(ring, false);
                    float a = i * Mathf.PI * 0.4f;
                    star.transform.localPosition = new Vector3(Mathf.Sin(a) * 0.32f, 0f, Mathf.Cos(a) * 0.32f);
                    star.transform.localRotation = Quaternion.Euler(0f, a * Mathf.Rad2Deg, k * 45f);
                    star.transform.localScale = new Vector3(0.075f, 0.075f, 0.02f);
                    star.GetComponent<Renderer>().sharedMaterial = starMaterial;
                }
                _stars[p.OwnerClientId] = ring;
            }
            if (!ring.gameObject.activeSelf) ring.gameObject.SetActive(true);
            ring.SetPositionAndRotation(p.transform.position + Vector3.up * (1.2f + 0.03f * Mathf.Sin(Time.time * 5f)), Quaternion.Euler(0f, Time.time * 200f, 0f));
        }

        void Glow(Renderer r, Color color, float intensity)
        {
            _block.Clear();
            _block.SetColor(BaseColor, color * 0.6f);
            _block.SetColor(Emission, color.linear * intensity);
            r.SetPropertyBlock(_block);
        }

        void UpdateColors(List<PlayerNetwork> players)
        {
            int leader = players.Count > 1 && players[0].DuelWins.Value > 0 ? players[0].ColorIndex.Value : -1;
            for (int i = 0; i < rim.Length; i++)
            {
                bool present = false;
                foreach (var p in players) present |= p.ColorIndex.Value == i;
                Glow(rim[i], PlayerNetwork.SuitColors[i], i == leader ? 3.2f + 0.5f * Mathf.Sin(Time.time * 3f) : present ? 1.6f : 0.35f);
                if (banners[i].activeSelf != present) banners[i].SetActive(present);
                if (rolledBanners[i].activeSelf == present) rolledBanners[i].SetActive(!present);
            }
            for (int i = 0; i < medals.Length; i++)
            {
                if (_medalGlow[i] <= 0f) continue;
                _medalGlow[i] -= Time.deltaTime;
                if (_medalGlow[i] <= 0f) medals[i].SetPropertyBlock(null);
                else Glow(medals[i], _medalColor[i], 4f * _medalGlow[i]);
            }
        }

        /// <summary>P1 suit le meneur ; P2 se pose 2 s sur le dernier K.O., puis repart balayer la piste.</summary>
        void UpdateSpots(List<PlayerNetwork> players)
        {
            var center = transform.position;
            Vector3 Sweep(float phase) => center + new Vector3(Mathf.Sin(Time.time * 0.35f + phase) * 5f, 0f, Mathf.Cos(Time.time * 0.27f + phase) * 5f);
            bool leads = players.Count == 1 || players.Count > 0 && players[0].DuelWins.Value > 0;
            Aim(leaderSpot, leads ? players[0].transform.position : Sweep(0f), 4f);
            bool ko = Time.time - _koShown < GameManager.DuelKoTime + 0.1f;
            Aim(koSpot, ko ? _koAt : Sweep(3f), ko ? 14f : 2f);
            koSpot.intensity = _spotBase * (ko ? 1.6f : 0.7f);
            // Dans le faisceau, on ne verrait qu'un grand rond pâle : celui qui est éclairé ne voit que la lumière.
            var cam = Camera.main;
            if (cam == null) return;
            _leaderBeam.enabled = !InBeam(leaderSpot, cam.transform.position);
            _koBeam.enabled = !InBeam(koSpot, cam.transform.position);
        }

        static bool InBeam(Light spot, Vector3 point) => Vector3.Angle(spot.transform.forward, point - spot.transform.position) < 9.5f;

        static void Aim(Light spot, Vector3 at, float speed)
        {
            var to = Quaternion.LookRotation(at + Vector3.up * 0.8f - spot.transform.position);
            spot.transform.rotation = Quaternion.Slerp(spot.transform.rotation, to, 1f - Mathf.Exp(-speed * Time.deltaTime));
        }

        /// <summary>La foule du dernier bal : elle se balance ; à chaque K.O. elle se lève, bras en l'air.</summary>
        void UpdateCrowd()
        {
            _excited = Mathf.Max(0f, _excited - Time.deltaTime);
            float up = Mathf.Clamp01(_excited * 1.2f);
            for (int i = 0; i < crowd.Length; i++)
            {
                float t = Time.time + i * 1.37f;
                float mine = Mathf.Clamp01(up * 1.6f - i * 7 % 10 * 0.06f);
                crowd[i].localPosition = _crowdHome[i] + Vector3.up * (0.03f * Mathf.Sin(t * 1.1f) + mine * (0.14f + 0.07f * Mathf.Abs(Mathf.Sin(t * 7f))));
                crowdArms[i].localRotation = Quaternion.Euler(Mathf.Lerp(-8f + 4f * Mathf.Sin(t), -165f + 14f * Mathf.Sin(t * 9f), mine), 0f, 0f);
            }
        }
    }
}
