using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 8 : les Ateliers et la Costumerie (l'arrière du théâtre). Trois étages : la menuiserie des décors (en bas,
    /// le camion), la costumerie et ses mannequins (au milieu), la réserve des accessoires sous les toits (en haut).
    /// - Le chariot ne passe pas par l'escalier : il monte et descend par le monte-charge à contrepoids. Il faut
    ///   équilibrer le chariot avec des sacs de sable (1 sac pour le plateau + 1 par tranche de 20 kg dans le chariot).
    ///   Un sac se porte à deux mains, lentement, et fait du bruit quand on le pose. Contrepoids faux : le monte-charge
    ///   refuse de bouger, ou part d'un coup avec un grand fracas qui attire la Costumière.
    /// - La Costumière se cache parmi les mannequins. Elle enroule ceux qu'elle attrape dans son mètre-ruban : ils ne
    ///   bougent plus jusqu'à ce qu'un coéquipier coupe le ruban à l'épée (ou que le ruban cède, au bout d'un moment).
    /// - Démarrer une machine à coudre l'attire pendant 20 s : elle vient « finir la couture ».
    /// - Dans la réserve : le programme de la Grande Soirée et la clé du balcon (sur le costume du Maître de Cérémonie).
    /// </summary>
    public partial class GameManager
    {
        public const int CostumeLevel = 8;

        [Header("Level 8 : les Ateliers et la Costumerie")]
        public NetworkObject seamstressPrefab;
        public NetworkObject stagehandPrefab;
        [Tooltip("Poids de chariot équilibré par un sac de sable (kg).")]
        public float kgPerSandbag = 20f;
        [Tooltip("Temps d'un étage à l'autre (monte-charge bien équilibré).")]
        public float liftTravelTime = 6f;
        [Tooltip("Le ruban cède tout seul au bout de ce temps (sinon, partie bloquée en solo).")]
        public float ribbonBreakTime = 40f;
        public float sewingLureTime = 20f;

        /// <summary>Étage de départ et d'arrivée du trajet en cours (égaux à l'arrêt).</summary>
        public readonly NetworkVariable<byte> LiftFrom = new(), LiftTo = new();
        /// <summary>Début (heure serveur) et durée du trajet ; un trajet de moins de 2 s = chute ou départ en flèche.</summary>
        public readonly NetworkVariable<float> LiftStart = new(), LiftDuration = new();
        /// <summary>Sacs de sable posés dans le contrepoids.</summary>
        public readonly NetworkVariable<byte> LiftBags = new();
        /// <summary>Joueurs qui portent un sac (un bit par client).</summary>
        public readonly NetworkVariable<ulong> BagCarriers = new();
        /// <summary>Joueurs enroulés dans le ruban de la Costumière (un bit par client).</summary>
        public readonly NetworkVariable<ulong> BoundPlayers = new();
        /// <summary>Machine à coudre qui tourne (-1 = aucune) et jusqu'à quand (heure serveur).</summary>
        public readonly NetworkVariable<int> SewingMachineOn = new(-1);
        public readonly NetworkVariable<float> SewingUntil = new();
        public readonly NetworkVariable<bool> BalconyKeyTaken = new();

        readonly Dictionary<ulong, float> _boundAt = new();
        bool _liftCarriesCart, _liftCrash;
        Vector3 _cartOffset;

        static ulong Bit(ulong clientId) => clientId < 64 ? 1UL << (int)clientId : 0UL;
        public bool CarriesBag(ulong clientId) => (BagCarriers.Value & Bit(clientId)) != 0;
        public bool IsBound(ulong clientId) => (BoundPlayers.Value & Bit(clientId)) != 0;
        public float ServerNow => NetworkManager != null && NetworkManager.IsListening ? NetworkManager.ServerTime.TimeAsFloat : Time.time;
        public bool LiftMoving => LiftFrom.Value != LiftTo.Value && ServerNow < LiftStart.Value + LiftDuration.Value;

        /// <summary>Hauteur du plateau (vue par tout le monde, calculée à partir de l'heure serveur).</summary>
        public float LiftHeight(CostumeLift lift)
        {
            if (lift == null || lift.floorHeights == null || lift.floorHeights.Length == 0) return 0f;
            float a = lift.floorHeights[Mathf.Clamp(LiftFrom.Value, 0, lift.floorHeights.Length - 1)];
            float b = lift.floorHeights[Mathf.Clamp(LiftTo.Value, 0, lift.floorHeights.Length - 1)];
            if (LiftDuration.Value <= 0f) return b;
            float t = Mathf.Clamp01((ServerNow - LiftStart.Value) / LiftDuration.Value);
            // Bien équilibré : départ et arrivée en douceur. Contrepoids faux : ça accélère jusqu'au choc.
            t = LiftDuration.Value < 2f ? t * t : Mathf.SmoothStep(0f, 1f, t);
            return Mathf.Lerp(a, b, t);
        }

        /// <summary>Sacs nécessaires pour équilibrer ce qui est sur le plateau.</summary>
        public int BagsNeeded(CostumeLift lift)
        {
            var cart = Cart.Instance;
            if (lift == null || cart == null || !lift.OnPlatform(cart.transform.position)) return 1;
            return 1 + Mathf.CeilToInt(cart.TotalWeight / kgPerSandbag - 0.001f);
        }

        void ResetCostumerie(LevelLayout layout)
        {
            LiftFrom.Value = LiftTo.Value = 0;
            LiftStart.Value = 0f;
            LiftDuration.Value = 0f;
            LiftBags.Value = 0;
            BagCarriers.Value = 0;
            BoundPlayers.Value = 0;
            SewingMachineOn.Value = -1;
            SewingUntil.Value = 0f;
            BalconyKeyTaken.Value = false;
            _boundAt.Clear();
            _liftCarriesCart = _liftCrash = false;
        }

        void UpdateCostumerie(LevelLayout layout)
        {
            if (layout.lift == null) return;
            // Le chariot suit le plateau pendant le trajet.
            if (_liftCarriesCart && Cart.Instance != null)
            {
                var platform = layout.lift.PlatformPosition(LiftHeight(layout.lift));
                Cart.Instance.ResetTo(platform + _cartOffset, Cart.Instance.transform.rotation);
            }
            if (LiftFrom.Value != LiftTo.Value && ServerNow >= LiftStart.Value + LiftDuration.Value) ArriveLift(layout.lift);

            // Machine à coudre arrêtée.
            if (SewingMachineOn.Value >= 0 && ServerNow > SewingUntil.Value) SewingMachineOn.Value = -1;

            // Le ruban finit par céder (sinon un joueur seul resterait bloqué).
            if (BoundPlayers.Value != 0)
                foreach (var p in PlayerNetwork.All.Values)
                {
                    if (!IsBound(p.OwnerClientId)) continue;
                    if (p.IsDead) { Unbind(p, null); continue; }
                    if (_boundAt.TryGetValue(p.OwnerClientId, out var at) && Time.time - at > ribbonBreakTime)
                    {
                        Unbind(p, null);
                        p.NotifyRpc("À force de tirer, le ruban a cédé. Tu peux bouger.");
                        break;
                    }
                }
        }

        void ArriveLift(CostumeLift lift)
        {
            bool crash = _liftCrash;
            int floor = LiftTo.Value;
            LiftFrom.Value = LiftTo.Value;
            LiftDuration.Value = 0f;
            if (_liftCarriesCart && Cart.Instance != null)
                Cart.Instance.ResetTo(lift.PlatformPosition(lift.floorHeights[floor]) + _cartOffset, Cart.Instance.transform.rotation);
            _liftCarriesCart = false;
            _liftCrash = false;
            if (!crash) return;
            var at = lift.PlatformPosition(lift.floorHeights[floor]);
            LiftCrashRpc(at);
            NoiseSystem.Emit(new NoiseEvent(at, 1f, NetworkManager.ServerClientId, NoiseKind.Chute));
            Monsters.SeamstressMonster.Instance?.Investigate(at);
            Announce("Le contrepoids était faux : le monte-charge s'est écrasé avec un fracas épouvantable.");
        }

        [Rpc(SendTo.Everyone)]
        void LiftCrashRpc(Vector3 at) => AudioSource.PlayClipAtPoint(CostumeSounds.Crash(), at + Vector3.up, 1f);

        /// <summary>Levier du plateau : monter (+1) ou descendre (-1) d'un étage.</summary>
        [Rpc(SendTo.Server)]
        public void MoveLiftRpc(int direction, RpcParams rpcParams = default)
        {
            var lift = LevelLayout.Instance.lift;
            if (Phase.Value != GamePhase.Exploration || lift == null || LiftMoving) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            int from = LiftTo.Value, to = from + (direction > 0 ? 1 : -1);
            if (to < 0 || to >= lift.floorHeights.Length) return;
            int bags = LiftBags.Value, needed = BagsNeeded(lift);
            bool up = to > from;
            // Le contrepoids aide à monter et retient à la descente.
            bool tooHeavy = bags < needed, tooLight = bags > needed;
            if ((up && tooHeavy) || (!up && tooLight))
            {
                // Le treuil force, les cordes grincent... et rien ne bouge.
                LiftStrainRpc(lift.PlatformPosition(lift.floorHeights[from]));
                NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.5f, player.OwnerClientId, NoiseKind.Chute));
                player.NotifyRpc(up
                    ? $"Trop lourd : le monte-charge ne décolle pas. Contrepoids : {bags} sac(s), il en faut {needed}."
                    : $"Trop de contrepoids : le monte-charge refuse de descendre. Contrepoids : {bags} sac(s), il en faut {needed}.");
                return;
            }
            var cart = Cart.Instance;
            _liftCarriesCart = cart != null && lift.OnPlatform(cart.transform.position);
            if (_liftCarriesCart) _cartOffset = cart.transform.position - lift.PlatformPosition(lift.floorHeights[from]);
            _liftCrash = tooHeavy || tooLight;
            LiftFrom.Value = (byte)from;
            LiftTo.Value = (byte)to;
            LiftStart.Value = ServerNow;
            LiftDuration.Value = _liftCrash ? 1.2f : liftTravelTime;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, _liftCrash ? 0.6f : 0.3f, player.OwnerClientId, NoiseKind.Chariot));
        }

        [Rpc(SendTo.Everyone)]
        void LiftStrainRpc(Vector3 at) => AudioSource.PlayClipAtPoint(CostumeSounds.Creak(), at + Vector3.up * 2f, 1f);

        /// <summary>Bouton d'appel d'un étage : le monte-charge vide (sans chariot) vient à cet étage.</summary>
        [Rpc(SendTo.Server)]
        public void CallLiftRpc(int floor, RpcParams rpcParams = default)
        {
            var lift = LevelLayout.Instance.lift;
            if (Phase.Value != GamePhase.Exploration || lift == null || LiftMoving || floor == LiftTo.Value) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (floor < 0 || floor >= lift.floorHeights.Length) return;
            if (Cart.Instance != null && lift.OnPlatform(Cart.Instance.transform.position))
            {
                player.NotifyRpc("Le chariot est sur le plateau : il faut l'accompagner et utiliser le levier du monte-charge.");
                return;
            }
            _liftCarriesCart = _liftCrash = false;
            LiftFrom.Value = LiftTo.Value;
            LiftTo.Value = (byte)floor;
            LiftStart.Value = ServerNow;
            LiftDuration.Value = liftTravelTime * Mathf.Abs(floor - LiftFrom.Value);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.25f, player.OwnerClientId, NoiseKind.Chariot));
        }

        /// <summary>Prendre un sac au tas (on le porte à deux mains, lentement).</summary>
        [Rpc(SendTo.Server)]
        public void TakeSandbagRpc(RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration) return;
            ulong id = rpcParams.Receive.SenderClientId;
            if (!PlayerNetwork.All.TryGetValue(id, out var player) || player.IsDead || CarriesBag(id) || IsBound(id)) return;
            BagCarriers.Value |= Bit(id);
        }

        /// <summary>Poser le sac par terre (il retourne au tas), ou le mettre dans le contrepoids.</summary>
        [Rpc(SendTo.Server)]
        public void DropSandbagRpc(bool intoCounterweight, RpcParams rpcParams = default)
        {
            ulong id = rpcParams.Receive.SenderClientId;
            if (!PlayerNetwork.All.TryGetValue(id, out var player) || !CarriesBag(id)) return;
            var lift = LevelLayout.Instance.lift;
            if (intoCounterweight && (lift == null || LiftMoving)) return;
            BagCarriers.Value &= ~Bit(id);
            SandbagThudRpc(player.transform.position);
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.45f, id, NoiseKind.Chute));
            if (!intoCounterweight) return;
            LiftBags.Value = (byte)Mathf.Min(9, LiftBags.Value + 1);
            player.NotifyRpc($"Contrepoids : {LiftBags.Value} sac(s). Il en faut {BagsNeeded(lift)} pour ce qui est sur le plateau.");
        }

        /// <summary>Retirer un sac du contrepoids (on le porte ensuite).</summary>
        [Rpc(SendTo.Server)]
        public void TakeCounterweightBagRpc(RpcParams rpcParams = default)
        {
            ulong id = rpcParams.Receive.SenderClientId;
            if (Phase.Value != GamePhase.Exploration || LiftBags.Value == 0 || LiftMoving) return;
            if (!PlayerNetwork.All.TryGetValue(id, out var player) || player.IsDead || CarriesBag(id) || IsBound(id)) return;
            LiftBags.Value--;
            BagCarriers.Value |= Bit(id);
        }

        [Rpc(SendTo.Everyone)]
        void SandbagThudRpc(Vector3 at) => AudioSource.PlayClipAtPoint(CostumeSounds.Sandbag(), at + Vector3.up * 0.3f, 0.9f);

        /// <summary>La Costumière enroule un joueur dans son ruban (serveur).</summary>
        public void Bind(PlayerNetwork player)
        {
            if (!IsServer || player == null || IsBound(player.OwnerClientId)) return;
            // Il lâche son sac de sable.
            BagCarriers.Value &= ~Bit(player.OwnerClientId);
            BoundPlayers.Value |= Bit(player.OwnerClientId);
            _boundAt[player.OwnerClientId] = Time.time;
            Announce($"{player.DisplayName} est enroulé dans un mètre-ruban : coupez-le à l'épée !");
        }

        void Unbind(PlayerNetwork player, PlayerNetwork by)
        {
            BoundPlayers.Value &= ~Bit(player.OwnerClientId);
            _boundAt.Remove(player.OwnerClientId);
            if (by != null) Announce($"{by.DisplayName} a coupé le ruban : {player.DisplayName} est libre.");
        }

        /// <summary>Couper le ruban d'un coéquipier : il faut une épée à la main.</summary>
        [Rpc(SendTo.Server)]
        public void CutRibbonRpc(ulong target, RpcParams rpcParams = default)
        {
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (!PlayerNetwork.All.TryGetValue(target, out var bound) || !IsBound(target) || target == player.OwnerClientId) return;
            if ((bound.transform.position - player.transform.position).sqrMagnitude > 4f * 4f) return;
            if (player.Inventory == null || player.Inventory.SelectedItem != ItemType.Epee)
            {
                player.NotifyRpc("Le ruban est trop solide pour les mains : il faut une épée (prends-la en main).");
                return;
            }
            SnipRpc(bound.transform.position);
            Unbind(bound, player);
        }

        [Rpc(SendTo.Everyone)]
        void SnipRpc(Vector3 at)
        {
            if (!ProceduralAudio.PlayMonster("Costumiere_Libere", at + Vector3.up, 1f, 2f, 22f)) AudioSource.PlayClipAtPoint(CostumeSounds.Snip(), at + Vector3.up, 1f);
        }

        /// <summary>Démarrer une machine à coudre : la Costumière vient finir la couture pendant 20 s.</summary>
        [Rpc(SendTo.Server)]
        public void StartSewingRpc(int machine, RpcParams rpcParams = default)
        {
            var machines = LevelLayout.Instance.sewingMachines;
            if (Phase.Value != GamePhase.Exploration || machines == null || machine < 0 || machine >= machines.Length || machines[machine] == null) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            if (SewingMachineOn.Value >= 0) return;
            SewingMachineOn.Value = machine;
            SewingUntil.Value = ServerNow + sewingLureTime;
            NoiseSystem.Emit(new NoiseEvent(machines[machine].transform.position, 0.4f, player.OwnerClientId, NoiseKind.Chute));
            Monsters.SeamstressMonster.Instance?.Lure(machines[machine].SeatPosition, sewingLureTime);
            player.NotifyRpc("La machine s'emballe toute seule. Quelque chose roule vers elle, sans bruit... Profitez-en.");
        }

        /// <summary>La clé du balcon, accrochée au costume du Maître de Cérémonie (réserve du haut).</summary>
        [Rpc(SendTo.Server)]
        public void TakeBalconyKeyRpc(RpcParams rpcParams = default)
        {
            if (Phase.Value != GamePhase.Exploration || BalconyKeyTaken.Value) return;
            if (!PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out var player) || player.IsDead) return;
            BalconyKeyTaken.Value = true;
            player.Inventory.MapPieces.Value++;
            Announce($"{player.DisplayName} a décroché la clé du balcon... et un bout de carte, épinglé au costume.");
        }

        void SpawnCostumeMonsters(LevelLayout layout)
        {
            if (layout.seamstressStart != null && seamstressPrefab != null)
                SpawnMonster(seamstressPrefab, layout.seamstressStart.position, layout.seamstressStart.rotation);
            if (layout.stagehandStart != null && stagehandPrefab != null)
                SpawnMonster(stagehandPrefab, layout.stagehandStart.position, layout.stagehandStart.rotation);
        }
    }
}
