using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Level 8, l'aile cachée (plan validé par Antho le 15/12) : derrière la toile peinte de la montagne, au fond de la
    /// menuiserie, l'aile du conseil. On y cherche 3 lampes de mineur (2 aux archives, sous l'Araignée, 1 à la lingerie),
    /// on accroche chacune sous le portrait de son porteur, et la bibliothèque glisse : le cabinet secret (dossier de la
    /// concession, disque de la mine, lingot, bout de carte).
    /// L'ordre des lampes change à chaque partie : une vieille photo le donne au Level 7, et le compte rendu posé sur la
    /// table du conseil aussi. La Femme de Ménage fait les pièces de l'aile ; le fantôme du directeur apparaît trois fois.
    /// </summary>
    public partial class GameManager
    {
        public static readonly int[] MinerLampNumbers = { 3, 7, 12 };
        public static readonly string[] MinerNames = { "Mercier", "Roche", "Brunel" };
        /// <summary>Pour chaque ordre possible : la lampe (0 à 2) de chaque portrait (de gauche à droite).</summary>
        static readonly int[][] MinerOrders =
        {
            new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 1, 0, 2 }, new[] { 2, 1, 0 }, new[] { 0, 2, 1 },
        };

        [Header("Level 8 : l'aile cachée")]
        [Tooltip("Seul dans la lingerie de l'aile, la porte finit par s'ouvrir au bout de ce temps.")]
        public float wingPrisonTime = 45f;
        /// <summary>Durée d'une apparition du fantôme du directeur.</summary>
        public const float GhostDuration = 3f;

        /// <summary>L'ordre des lampes, tiré au début de la partie (le même au Level 7 et au Level 8).</summary>
        public readonly NetworkVariable<byte> MinerOrder = new();
        public readonly NetworkVariable<bool> WingOpen = new();
        public readonly NetworkVariable<bool> BookcaseOpen = new();
        public readonly NetworkVariable<bool> CabinetPieceTaken = new();
        public readonly NetworkVariable<bool> MineDiskTaken = new();
        /// <summary>Le disque de la mine a été rapporté : il attend dans la salle serveur de la boutique.</summary>
        public readonly NetworkVariable<bool> MineDiskUnlocked = new();
        public readonly NetworkVariable<bool> MineDiskInserted = new();
        /// <summary>Meubles fouillés (un bit par cachette de l'aile).</summary>
        public readonly NetworkVariable<int> WingSearched = new();
        /// <summary>Cachette de chaque lampe (8 bits par lampe).</summary>
        public readonly NetworkVariable<int> LampSpots = new();
        /// <summary>État de chaque lampe : 0 cachée, 1 visible dans son meuble, 2 à 4 sur un crochet, 100 + joueur = portée.</summary>
        public readonly NetworkVariable<int> LampA = new(), LampB = new(), LampC = new();
        /// <summary>Apparition du fantôme du directeur (1 à 3, 0 = aucune) et son heure (serveur).</summary>
        public readonly NetworkVariable<byte> GhostShow = new();
        public readonly NetworkVariable<float> GhostAt = new(-100f);

        /// <summary>Indices de plus en plus clairs quand l'équipe cherche trop longtemps (0 = aucun). L'entrée n'est jamais dite :
        /// la toile bouge plus fort (1), une corde grince (2), puis la corde se voit mieux (3).</summary>
        public readonly NetworkVariable<byte> WingHint = new();

        static readonly float[] WingHintTimes = { 90f, 180f, 300f };
        static readonly float[] LampHintTimes = { 120f, 240f, 420f };
        float _wingStuck, _lampStuck;
        int _lampHint;
        bool _onlySpecialLeft;

        float _lastSearch, _prisonFor;
        int _ghostsSeen, _pieceHintAt;

        NetworkVariable<int> Lamp(int i) => i == 0 ? LampA : i == 1 ? LampB : LampC;
        public int LampState(int i) => Lamp(i).Value;
        public int LampSpot(int i) => (LampSpots.Value >> (i * 8)) & 255;
        /// <summary>La lampe (0 à 2) qui va sous le portrait « portrait ».</summary>
        public int LampFor(int portrait) => MinerOrders[MinerOrder.Value % MinerOrders.Length][portrait];
        public int LampOnHook(int hook)
        {
            for (int i = 0; i < 3; i++) if (LampState(i) == 2 + hook) return i;
            return -1;
        }

        /// <summary>La lampe que ce joueur accrocherait maintenant (-1 : il n'en porte pas).</summary>
        public int CarriedLamp(ulong clientId)
        {
            for (int i = 0; i < 3; i++) if (LampState(i) == 100 + (int)clientId) return i;
            return -1;
        }

        /// <summary>Nouvelle partie : nouvel ordre des lampes, et plus de disque de la mine.</summary>
        void NewGameMineWing()
        {
            MinerOrder.Value = (byte)Random.Range(0, MinerOrders.Length);
            MineDiskUnlocked.Value = false;
            MineDiskInserted.Value = false;
        }

        void ResetMineWing(LevelLayout layout)
        {
            WingOpen.Value = BookcaseOpen.Value = CabinetPieceTaken.Value = MineDiskTaken.Value = false;
            WingSearched.Value = 0;
            GhostShow.Value = 0;
            GhostAt.Value = -100f;
            _ghostsSeen = 0;
            _prisonFor = 0f;
            _lastSearch = -100f;
            _pieceHintAt = 99;
            WingHint.Value = 0;
            _wingStuck = _lampStuck = 0f;
            _lampHint = 0;
            _onlySpecialLeft = false;
            for (int i = 0; i < 3; i++) Lamp(i).Value = 0;
            var wing = layout.wing;
            if (wing == null) return;
            // Deux lampes aux archives (loin l'une de l'autre dans la liste), une à la lingerie.
            var archives = Enumerable.Range(0, wing.spots.Length).Where(i => !wing.spots[i].laundry).OrderBy(_ => Random.value).ToList();
            var laundry = Enumerable.Range(0, wing.spots.Length).Where(i => wing.spots[i].laundry).OrderBy(_ => Random.value).ToList();
            var chosen = new[] { archives[0], archives[1], laundry[0] }.OrderBy(_ => Random.value).ToArray();
            LampSpots.Value = chosen[0] | chosen[1] << 8 | chosen[2] << 16;
        }

        void UpdateMineWing(LevelLayout layout)
        {
            var wing = layout.wing;
            if (wing == null) return;

            // Une lampe portée par un joueur mort ou parti retourne dans son meuble.
            for (int i = 0; i < 3; i++)
            {
                int state = LampState(i);
                if (state < 100) continue;
                if (!PlayerNetwork.All.TryGetValue((ulong)(state - 100), out var holder) || holder.IsDead) Lamp(i).Value = 1;
            }

            // La lingerie : au bout de 45 s, la porte s'ouvre d'elle-même.
            if (!LaundryLocked.Value) _prisonFor = 0f;
            else if ((_prisonFor += Time.deltaTime) > wingPrisonTime)
            {
                LaundryLocked.Value = false;
                LaundryDoorOpen.Value = true;
                Announce("La porte de la lingerie s'est ouverte toute seule.");
            }

            UpdateWingHints(layout);

            // Le fantôme : d'abord au bout du couloir, puis derrière la vitre du conseil.
            if (!WingOpen.Value || ServerNow - GhostAt.Value < GhostDuration + 4f) return;
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).Select(p => p.transform.position);
            if ((_ghostsSeen & 1) == 0 && alive.Any(p => wing.corridor.Contains(p))) ShowGhost(1);
            else if ((_ghostsSeen & 2) == 0 && (LampA.Value > 1 || LampB.Value > 1 || LampC.Value > 1) && alive.Any(p => wing.council.Contains(p))) ShowGhost(2);
        }

        /// <summary>
        /// Le bout de carte de l'aile est obligatoire : personne ne doit rester bloqué. Le temps ne compte que lorsqu'il ne
        /// reste plus rien dans les coffres (avant, on cherche normalement), puis une fois l'aile ouverte, pour les lampes.
        /// </summary>
        void UpdateWingHints(LevelLayout layout)
        {
            if (Phase.Value != GamePhase.Exploration || CabinetPieceTaken.Value) return;
            if (!WingOpen.Value)
            {
                int missing = MapPiecesRequired - MapPiecesFound;
                if (missing > 0 && missing <= MissingSpecialPieces(layout)) _onlySpecialLeft = true;
                if (!_onlySpecialLeft) return;
                _wingStuck += Time.deltaTime;
                int stage = WingHint.Value;
                if (stage >= WingHintTimes.Length || _wingStuck < WingHintTimes[stage]) return;
                WingHint.Value = (byte)(stage + 1);
                Announce(stage switch
                {
                    0 => "Il y a un courant d'air à l'atelier, en bas : d'où vient-il ?",
                    1 => "Une corde grince, quelque part dans la menuiserie.",
                    _ => "Au théâtre, une corde sert toujours à lever quelque chose.",
                });
                return;
            }
            if (BookcaseOpen.Value) return;
            _lampStuck += Time.deltaTime;
            if (_lampHint >= LampHintTimes.Length || _lampStuck < LampHintTimes[_lampHint]) return;
            _lampHint++;
            Announce(_lampHint switch
            {
                1 => "Trois portraits, trois lampes de mineur : deux sont aux archives, une à la lingerie.",
                2 => "L'ordre des lampes est dans le compte rendu, sur la table du conseil.",
                _ => $"Sous le portrait de {MinerNames[0]}, il faut la lampe n° {MinerLampNumbers[LampFor(0)]}.",
            });
        }

        void ShowGhost(int apparition)
        {
            _ghostsSeen |= 1 << (apparition - 1);
            GhostAt.Value = ServerNow;
            GhostShow.Value = (byte)apparition;
        }

        /// <summary>Le joueur qui demande, s'il est vivant, en pleine fouille, dans l'aile (ou devant) et assez près.</summary>
        bool WingPlayer(RpcParams rpcParams, Vector3 at, out PlayerNetwork player)
        {
            player = null;
            if (Phase.Value != GamePhase.Exploration || LevelLayout.Instance.wing == null) return false;
            return PlayerNetwork.All.TryGetValue(rpcParams.Receive.SenderClientId, out player) && !player.IsDead
                   && Vector3.Distance(player.transform.position, at) < 5f;
        }

        /// <summary>La corde du contrepoids : la toile de la montagne s'enroule, le couloir apparaît.</summary>
        [Rpc(SendTo.Server)]
        public void RaisePaintedDropRpc(RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || WingOpen.Value || !WingPlayer(rpcParams, wing.rope.transform.position, out var player)) return;
            WingOpen.Value = true;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.4f, player.OwnerClientId, NoiseKind.Chariot));
            Announce($"{player.DisplayName} a levé la toile : il y a un couloir derrière la montagne.");
        }

        /// <summary>Fouiller un meuble. Deux tiroirs trop vite l'un après l'autre : ça claque, et l'Araignée entend.</summary>
        [Rpc(SendTo.Server)]
        public void SearchWingSpotRpc(int spot, RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || spot < 0 || spot >= wing.spots.Length || (WingSearched.Value & (1 << spot)) != 0) return;
            if (!WingPlayer(rpcParams, wing.spots[spot].transform.position, out var player)) return;
            bool slam = Time.time - _lastSearch < 2.5f;
            _lastSearch = Time.time;
            WingSearched.Value |= 1 << spot;
            NoiseSystem.Emit(new NoiseEvent(wing.spots[spot].transform.position, slam ? 0.7f : 0.2f, player.OwnerClientId, NoiseKind.Chute));
            for (int i = 0; i < 3; i++)
                if (LampSpot(i) == spot && LampState(i) == 0) { Lamp(i).Value = 1; return; }
            player.NotifyRpc(slam ? "Vide... et le tiroir a claqué." : "Vide...");
        }

        [Rpc(SendTo.Server)]
        public void TakeLampRpc(int spot, RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || spot < 0 || spot >= wing.spots.Length) return;
            if (!WingPlayer(rpcParams, wing.spots[spot].transform.position, out var player)) return;
            for (int i = 0; i < 3; i++)
            {
                if (LampSpot(i) != spot || LampState(i) != 1) continue;
                Lamp(i).Value = 100 + (int)player.OwnerClientId;
                player.NotifyRpc($"Lampe de mineur n° {MinerLampNumbers[i]}.");
                return;
            }
        }

        /// <summary>Crochet sous un portrait : accrocher la lampe qu'on porte, ou reprendre celle qui y est.</summary>
        [Rpc(SendTo.Server)]
        public void UseLampHookRpc(int hook, RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || BookcaseOpen.Value || hook < 0 || hook > 2) return;
            if (!WingPlayer(rpcParams, wing.hooks[hook].transform.position, out var player)) return;
            int there = LampOnHook(hook);
            if (there >= 0) { Lamp(there).Value = 100 + (int)player.OwnerClientId; return; }
            int mine = CarriedLamp(player.OwnerClientId);
            if (mine < 0) { player.NotifyRpc("Il manque une lampe."); return; }
            Lamp(mine).Value = 2 + hook;
            NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.2f, player.OwnerClientId, NoiseKind.Chute));

            if (LampOnHook(0) < 0 || LampOnHook(1) < 0 || LampOnHook(2) < 0) return;
            if (Enumerable.Range(0, 3).All(h => LampOnHook(h) == LampFor(h)))
            {
                BookcaseOpen.Value = true;
                NoiseSystem.Emit(new NoiseEvent(player.transform.position, 0.5f, player.OwnerClientId, NoiseKind.Chute));
                Announce("Les trois lampes s'allument... et la bibliothèque glisse.");
            }
            else Announce("Trois lampes, trois portraits, mais rien ne s'allume : ce n'est pas le bon ordre.");
        }

        [Rpc(SendTo.Server)]
        public void TakeCabinetPieceRpc(RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || CabinetPieceTaken.Value || !BookcaseOpen.Value) return;
            if (!WingPlayer(rpcParams, wing.cabinetPiece.transform.position, out var player)) return;
            CabinetPieceTaken.Value = true;
            player.Inventory.MapPieces.Value++;
            Announce($"{player.DisplayName} a trouvé un bout de carte dans le cabinet secret.");
        }

        /// <summary>Le disque de la mine : les lampes de l'aile faiblissent, la Femme de Ménage se met à chercher.</summary>
        [Rpc(SendTo.Server)]
        public void TakeMineDiskRpc(RpcParams rpcParams = default)
        {
            var wing = LevelLayout.Instance.wing;
            if (wing == null || MineDiskTaken.Value || !BookcaseOpen.Value) return;
            if (!WingPlayer(rpcParams, wing.mineDisk.transform.position, out var player)) return;
            MineDiskTaken.Value = true;
            MineDiskUnlocked.Value = true;
            ShowGhost(3);
            Announce($"{player.DisplayName} a pris le disque « Sainte-Barbe, 1911 » : il se lit dans la salle serveur.");
        }

        /// <summary>Bouts de carte du Level 8 qui ne sont pas dans un coffre : la clé du balcon et le cabinet secret.</summary>
        int MissingSpecialPieces(LevelLayout layout) =>
            layout.levelNumber != CostumeLevel ? 0 : (BalconyKeyTaken.Value ? 0 : 1) + (layout.wing != null && !CabinetPieceTaken.Value ? 1 : 0);

        /// <summary>Il ne reste que des bouts de carte hors des coffres : on dit où chercher.</summary>
        void HintSpecialPieces(LevelLayout layout)
        {
            int missing = MapPiecesRequired - MapPiecesFound;
            if (layout.levelNumber != CostumeLevel || missing <= 0 || missing >= _pieceHintAt || missing != MissingSpecialPieces(layout)) return;
            _pieceHintAt = missing;
            string key = "avec la clé du balcon", wing = WingOpen.Value ? "derrière les trois portraits" : "derrière un décor qui bouge tout seul, à l'atelier";
            Announce(missing == 2 ? $"Il manque 2 bouts de carte : {key}, et {wing}."
                : $"Il manque un bout de carte. Il est {(BalconyKeyTaken.Value ? wing : key)}.");
        }

        void SpawnWingMonsters(LevelLayout layout)
        {
            var wing = layout.wing;
            if (wing == null) return;
            if (spiderPrefab != null && wing.spiderNests.Length > 0)
                SpawnMonster(spiderPrefab, wing.spiderNests[0].position, Quaternion.identity);
            if (wing.ingotPoint != null) SpawnLootAt(wing.ingotPoint.position, LootCatalog.GoldIngotId);
        }
    }
}
