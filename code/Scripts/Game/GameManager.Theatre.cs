using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 10 : le Théâtre Valcourt, la Grande Soirée. Pas de bouts de carte : il faut capturer le fantôme,
    /// le Maître de Cérémonie, avec un piège monté de toutes pièces, façon dessin animé :
    /// - la cage du dompteur (numéro de 1957) : on la hisse dans les cintres au treuil (côté cour, 6 s sans lâcher) ;
    /// - la ficelle : la pelote est dans la fosse d'orchestre, on la tend entre les deux crochets de la scène ;
    /// - les peaux de banane : la corbeille de fruits est dans la loge de la Diva, on les jette devant le piège ;
    /// - la police : le téléphone d'urgence (à fil) est dans le bureau de Valcourt, derrière sa loge fermée à clé
    ///   (la clé est sur la coiffeuse de la Diva). L'appel dure 12 s, sans s'éloigner du combiné.
    /// Le Maître fait son annonce au fond de la scène ; la poursuite (régie, côté jardin) l'y appelle tout de suite.
    /// Quand il fonce sur un joueur à travers le piège, il se prend les pieds dans la ficelle, glisse sur les bananes,
    /// et reste au sol quelques secondes : c'est le moment de tirer le levier de la cage (régie). Cage tombée à vide :
    /// il faut la remonter au treuil. Fantôme en cage ET police appelée : cinématique devant l'hôtel (PoliceEnding),
    /// puis la boutique, où un nouveau disque attend dans le tiroir de la salle serveur.
    /// </summary>
    public partial class GameManager
    {
        public const int TheatreLevel = 10;

        [Header("Level 10 : le Théâtre (la capture du fantôme)")]
        public NetworkObject ceremonyMasterPrefab;
        public float winchTime = 6f;
        public float phoneCallTime = 12f;
        [Tooltip("Pris dans la ficelle : au sol pendant ce temps (s).")]
        public float tripTime = 4f;
        [Tooltip("Les peaux de banane ajoutent ce temps au sol (s).")]
        public float slipBonus = 3f;
        [Tooltip("Rayon du piège autour de son centre (m).")]
        public float trapRadius = 1.7f;
        public float cageFallTime = 0.45f;
        [Tooltip("Délai entre la capture (police appelée) et la cinématique (s).")]
        public float endingDelay = 3f;

        /// <summary>Treuil : heure de départ (-1 : personne ne tourne la manivelle) et qui tourne (id + 1).</summary>
        public readonly NetworkVariable<float> WinchStart = new(-1f);
        public readonly NetworkVariable<ulong> WinchPlayer = new();
        public readonly NetworkVariable<bool> CageUp = new();
        /// <summary>La cage tombe (heure serveur), pour l'animation ; -1 = pas de chute en cours.</summary>
        public readonly NetworkVariable<float> CageDropAt = new(-1f);
        public readonly NetworkVariable<ulong> RopeCarriers = new();
        /// <summary>Crochets où la ficelle est attachée (bit 0 : jardin, bit 1 : cour).</summary>
        public readonly NetworkVariable<byte> RopeHooks = new();
        public readonly NetworkVariable<ulong> BananaCarriers = new();
        public readonly NetworkVariable<bool> BananasPlaced = new();
        public readonly NetworkVariable<bool> DivaKeyTaken = new();
        public readonly NetworkVariable<float> CallStart = new(-1f);
        public readonly NetworkVariable<ulong> Caller = new();
        public readonly NetworkVariable<bool> PoliceCalled = new();
        public readonly NetworkVariable<bool> SpotOn = new();
        public readonly NetworkVariable<bool> GhostCaptured = new();
        /// <summary>Début de la cinématique de la police (heure serveur), -1 = pas encore.</summary>
        public readonly NetworkVariable<float> EndingStart = new(-1f);

        public bool RopeTied => RopeHooks.Value == 3;
        public bool TrapArmed => CageUp.Value && RopeTied && BananasPlaced.Value;
        public bool CarriesRope(ulong id) => (RopeCarriers.Value & Bit(id)) != 0;
        public bool CarriesBananas(ulong id) => (BananaCarriers.Value & Bit(id)) != 0;
        public bool EndingPlaying => EndingStart.Value >= 0f;

        CeremonyMasterMonster _ghost;
        float _endingAt = -1f, _callNoise, _winchNoise;
        bool _tripped, _endingDone;
        int _callLine;

        static readonly string[] CallLines =
        {
            "« Allô ? La police ? ... Oui, au Minuit Palace. Le théâtre. »",
            "« Un fantôme. ... Non, pas un cambrioleur, un vrai fantôme. Avec un chapeau. »",
            "« ... D'accord. On le garde au chaud. Faites vite. »",
        };

        /// <summary>
        /// La prochaine chose à faire pour ce joueur, et l'objet à utiliser (il brille doucement). Une phrase courte,
        /// sous la liste du piège : les joueurs ne savaient pas par où commencer.
        /// </summary>
        public (TheatrePropKind prop, string text)? TheatreNextStep(ulong id)
        {
            if (!TheatreActive || EndingPlaying) return null;
            if (!RopeTied)
                return CarriesRope(id) ? (RopeHooks.Value & 1) == 0 ? (TheatrePropKind.CrochetJardin, "Attache la ficelle aux 2 crochets de la scène.") : (TheatrePropKind.CrochetCour, "Attache la ficelle à l'autre crochet.")
                    : (TheatrePropKind.Pelote, "Ficelle : la pelote est dans la fosse d'orchestre.");
            if (!BananasPlaced.Value)
                return CarriesBananas(id) ? (TheatrePropKind.Bananes, "Jette les peaux de banane devant le piège.")
                    : (TheatrePropKind.Corbeille, "Bananes : la corbeille est dans la loge de la Diva.");
            if (!CageUp.Value && !GhostCaptured.Value)
                return (TheatrePropKind.Treuil, WinchStart.Value >= 0f ? "Ne lâche pas la manivelle !" : "Cage : tourne le treuil, côté cour, sans le lâcher.");
            if (!PoliceCalled.Value)
                return DivaKeyTaken.Value || CallStart.Value >= 0f
                    ? (TheatrePropKind.Telephone, CallStart.Value >= 0f ? "Reste près du téléphone pendant l'appel." : "Police : téléphone du bureau de Valcourt (sa loge).")
                    : (TheatrePropKind.CleDiva, "Clé de Valcourt : sur la coiffeuse de la Diva.");
            if (!GhostCaptured.Value)
                return SpotOn.Value ? (TheatrePropKind.Levier, "Quand il tombe dans le piège : levier de la cage !")
                    : (TheatrePropKind.Poursuite, "Attire-le : allume la poursuite, côté jardin.");
            return null;
        }

        bool IsTheatre(LevelLayout layout) => layout != null && layout.levelNumber == TheatreLevel && layout.trapCenter != null;
        /// <summary>Vrai sur l'étage du théâtre (pas de bouts de carte : le HUD montre le piège).</summary>
        public bool TheatreActive => IsTheatre(LevelLayout.Instance);

        void ResetTheatre(LevelLayout layout)
        {
            WinchStart.Value = -1f;
            WinchPlayer.Value = 0;
            CageUp.Value = false;
            CageDropAt.Value = -1f;
            RopeCarriers.Value = 0;
            RopeHooks.Value = 0;
            BananaCarriers.Value = 0;
            BananasPlaced.Value = false;
            DivaKeyTaken.Value = false;
            CallStart.Value = -1f;
            Caller.Value = 0;
            PoliceCalled.Value = false;
            SpotOn.Value = false;
            GhostCaptured.Value = false;
            EndingStart.Value = -1f;
            _ghost = null;
            _endingAt = -1f;
            _tripped = false;
            _endingDone = false;
            _callLine = 0;
        }

        void SpawnTheatreMonsters(LevelLayout layout)
        {
            if (!IsTheatre(layout) || ceremonyMasterPrefab == null || layout.ceremonyStart == null) return;
            var no = SpawnMonster(ceremonyMasterPrefab, layout.ceremonyStart.position, layout.ceremonyStart.rotation);
            if (no == null) return;
            _ghost = no.GetComponent<CeremonyMasterMonster>();
            if (_ghost != null) _ghost.stagePoints = layout.ceremonyPoints;
        }

        PlayerNetwork Near(ulong idPlusOne)
        {
            if (idPlusOne == 0) return null;
            return PlayerNetwork.All.TryGetValue(idPlusOne - 1, out var p) ? p : null;
        }

        void UpdateTheatre(LevelLayout layout)
        {
            if (!IsTheatre(layout)) return;
            float now = ServerNow;

            // Treuil : il faut rester à la manivelle jusqu'au bout.
            if (WinchStart.Value >= 0f)
            {
                var p = Near(WinchPlayer.Value);
                var winch = TheatreProp.Find(TheatrePropKind.Treuil);
                if (p == null || p.IsDead || winch == null || Vector3.Distance(p.transform.position, winch.transform.position) > 2.4f)
                {
                    WinchStart.Value = -1f;
                    WinchPlayer.Value = 0;
                    Announce("La manivelle a été lâchée : la cage redescend.");
                }
                else if (now - WinchStart.Value >= winchTime)
                {
                    WinchStart.Value = -1f;
                    WinchPlayer.Value = 0;
                    CageUp.Value = true;
                    Announce($"{p.DisplayName} a hissé la cage du dompteur dans les cintres, juste au-dessus du piège.");
                }
                else if ((_winchNoise -= Time.deltaTime) <= 0f)
                {
                    _winchNoise = 1f;
                    NoiseSystem.Emit(new NoiseEvent(winch.transform.position, 0.55f, p.OwnerClientId, NoiseKind.Chute));
                }
            }

            // Téléphone : 12 s au bout du fil (le combiné ne va pas loin).
            if (CallStart.Value >= 0f)
            {
                var p = Near(Caller.Value);
                var phone = TheatreProp.Find(TheatrePropKind.Telephone);
                if (p == null || p.IsDead || phone == null || Vector3.Distance(p.transform.position, phone.transform.position) > 2.2f)
                {
                    CallStart.Value = -1f;
                    Caller.Value = 0;
                    Announce("La communication est coupée : le fil du téléphone ne va pas plus loin. Il faut rappeler.");
                }
                else
                {
                    float t = now - CallStart.Value;
                    int line = Mathf.Min(CallLines.Length - 1, (int)(t / (phoneCallTime / CallLines.Length)));
                    if (line >= _callLine && _callLine < CallLines.Length) { Announce(CallLines[_callLine]); _callLine++; }
                    if ((_callNoise -= Time.deltaTime) <= 0f)
                    {
                        _callNoise = 2f;
                        NoiseSystem.Emit(new NoiseEvent(phone.transform.position, 0.45f, p.OwnerClientId, NoiseKind.Chute));
                    }
                    if (t >= phoneCallTime)
                    {
                        CallStart.Value = -1f;
                        Caller.Value = 0;
                        PoliceCalled.Value = true;
                        Announce(GhostCaptured.Value
                            ? "La police est en route. Le fantôme est en cage : il n'a plus qu'à attendre."
                            : "La police est en route ! Il faut que le fantôme soit en cage quand elle arrive.");
                    }
                }
            }

            // La cage qui tombe : le fantôme est-il dessous ?
            if (CageDropAt.Value >= 0f && now - CageDropAt.Value >= cageFallTime)
            {
                CageDropAt.Value = -1f;
                var trap = layout.trapCenter.position;
                bool under = _ghost != null && Flat(_ghost.transform.position, trap) < trapRadius;
                if (under)
                {
                    GhostCaptured.Value = true;
                    _ghost.Capture(trap);
                    SpotOn.Value = true;
                    Announce(PoliceCalled.Value
                        ? "PRIS ! Le fantôme est en cage. Et voilà les sirènes..."
                        : "PRIS ! Le fantôme est en cage ! Vite, appelez la police avec le téléphone du bureau de Valcourt.");
                }
                else Announce("La cage s'écrase sur la scène... vide. Il faut la remonter au treuil.");
                NoiseSystem.Emit(new NoiseEvent(trap, 1f, ulong.MaxValue, NoiseKind.Chute));
            }

            // Le fantôme fonce à travers le piège : la ficelle le fait tomber, les bananes le font glisser.
            if (_ghost != null && !GhostCaptured.Value)
            {
                bool inTrap = Flat(_ghost.transform.position, layout.trapCenter.position) < trapRadius;
                if (!inTrap) _tripped = false;
                else if (!_tripped && _ghost.State.Value == CeremonyState.Course && (RopeTied || BananasPlaced.Value))
                {
                    _tripped = true;
                    float down = (RopeTied ? tripTime : 0f) + (BananasPlaced.Value ? slipBonus : 0f);
                    _ghost.Trip(down);
                    Announce(RopeTied && BananasPlaced.Value
                        ? "Il se prend les pieds dans la ficelle... et glisse sur les peaux de banane ! LA CAGE, MAINTENANT !"
                        : RopeTied ? "Il se prend les pieds dans la ficelle ! La cage, vite !"
                        : "Il glisse sur les peaux de banane ! La cage, vite !");
                }
            }

            // Fantôme en cage et police prévenue : la fin.
            if (GhostCaptured.Value && PoliceCalled.Value && !EndingPlaying && !_endingDone)
            {
                if (_endingAt < 0f) _endingAt = Time.time + endingDelay;
                else if (Time.time >= _endingAt)
                {
                    EndingStart.Value = now;
                    StartCoroutine(FinishTheatre());
                }
            }
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }

        System.Collections.IEnumerator FinishTheatre()
        {
            _endingDone = true;
            yield return new WaitForSeconds(PoliceEnding.Duration);
            if (Phase.Value != GamePhase.Exploration) yield break;
            // Fin de partie : le nouveau disque attend dans la salle serveur de la boutique.
            ServerRoomUnlocked.Value = true;
            SequelDiskUnlocked.Value = true;
            MapPieces.Value = MapPiecesRequired;
            // Tout le monde (et le chariot) revient au hall pour la vente, comme après un départ normal.
            var layout = LevelLayout.Instance;
            foreach (var p in PlayerNetwork.All.Values) if (p.IsDead) p.Revive();
            TeleportAll(layout.playerSpawnPoints);
            if (Cart.Instance != null) Cart.Instance.ResetTo(layout.cartSpawn.position, layout.cartSpawn.rotation);
            yield return new WaitForSeconds(0.5f);
            EndingStart.Value = -1f;
            if (Phase.Value == GamePhase.Exploration) CompleteExtraction();
            Announce("Le Minuit Palace est libéré. Un nouveau disque vous attend dans la salle serveur...");
        }

        // ------------------------------------------------------------------
        // Actions des joueurs (TheatreProp)
        // ------------------------------------------------------------------

        bool TheatreSender(RpcParams rpcParams, out PlayerNetwork player)
        {
            player = null;
            return Phase.Value == GamePhase.Exploration && IsTheatre(LevelLayout.Instance) && !EndingPlaying
                   && PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out player) && !player.IsDead;
        }

        bool Close(PlayerNetwork p, TheatrePropKind kind, float range = 3.5f)
        {
            var prop = TheatreProp.Find(kind);
            return prop != null && Vector3.Distance(p.transform.position, prop.transform.position) <= range;
        }

        [Rpc(SendTo.Server)]
        public void TheatreActionRpc(TheatrePropKind kind, RpcParams rpcParams = default)
        {
            if (!TheatreSender(rpcParams, out var p) || !Close(p, kind)) return;
            ulong id = p.OwnerClientId;
            switch (kind)
            {
                case TheatrePropKind.Treuil:
                    if (CageUp.Value || GhostCaptured.Value || WinchStart.Value >= 0f || CageDropAt.Value >= 0f) return;
                    WinchStart.Value = ServerNow;
                    WinchPlayer.Value = id + 1;
                    _winchNoise = 0f;
                    p.NotifyRpc("Tu tournes la manivelle : ne la lâche pas (reste près du treuil) pendant que la cage monte.");
                    break;

                case TheatrePropKind.Pelote:
                    if (RopeTied || CarriesRope(id)) return;
                    RopeCarriers.Value |= Bit(id);
                    p.NotifyRpc("Pelote de ficelle en main. Tends-la entre les deux crochets de la scène, devant la cage.");
                    break;

                case TheatrePropKind.CrochetJardin:
                case TheatrePropKind.CrochetCour:
                {
                    int bit = kind == TheatrePropKind.CrochetJardin ? 1 : 2;
                    if (!CarriesRope(id) || (RopeHooks.Value & bit) != 0) return;
                    RopeHooks.Value |= (byte)bit;
                    if (RopeTied)
                    {
                        RopeCarriers.Value &= ~Bit(id);
                        Announce($"{p.DisplayName} a tendu la ficelle en travers de la scène, à hauteur de cheville.");
                    }
                    else p.NotifyRpc("Attachée d'un côté. Va à l'autre crochet.");
                    break;
                }

                case TheatrePropKind.Corbeille:
                    if (BananasPlaced.Value || CarriesBananas(id)) return;
                    BananaCarriers.Value |= Bit(id);
                    p.NotifyRpc("Un régime de bananes (un peu noires). Mange-les et jette les peaux devant le piège, sur la scène.");
                    break;

                case TheatrePropKind.Bananes:
                    if (BananasPlaced.Value || !CarriesBananas(id)) return;
                    BananaCarriers.Value = 0;
                    BananasPlaced.Value = true;
                    Announce($"{p.DisplayName} a semé des peaux de banane devant le piège. Classique.");
                    break;

                case TheatrePropKind.CleDiva:
                    if (DivaKeyTaken.Value) return;
                    DivaKeyTaken.Value = true;
                    p.Inventory.Keys.Value++;
                    Announce($"{p.DisplayName} a trouvé sur la coiffeuse de la Diva une clé étiquetée « Loge de M. Valcourt ».");
                    break;

                case TheatrePropKind.Telephone:
                    if (PoliceCalled.Value || CallStart.Value >= 0f) return;
                    CallStart.Value = ServerNow;
                    Caller.Value = id + 1;
                    _callLine = 0;
                    _callNoise = 0f;
                    Announce($"{p.DisplayName} décroche le téléphone d'urgence et compose le 17. Ne t'éloigne pas du combiné !");
                    break;

                case TheatrePropKind.Levier:
                    if (!CageUp.Value || GhostCaptured.Value || CageDropAt.Value >= 0f) return;
                    CageUp.Value = false;
                    CageDropAt.Value = ServerNow;
                    break;

                case TheatrePropKind.Poursuite:
                    SpotOn.Value = !SpotOn.Value;
                    if (SpotOn.Value && _ghost != null && LevelLayout.Instance.ceremonyStart != null) _ghost.CallToStage(LevelLayout.Instance.ceremonyStart);
                    Announce(SpotOn.Value
                        ? "La poursuite s'allume au fond de la scène... Le Maître de Cérémonie ne résiste jamais à la lumière."
                        : "La poursuite s'éteint.");
                    break;
            }
        }
    }
}
