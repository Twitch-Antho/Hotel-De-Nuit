using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>
    /// Duel du camion (arène de Claude Design, 18/12) : pendant qu'on attend les amis, ceux qui veulent se retrouvent dans
    /// la Rotonde, la salle de bal ronde du Minuit Palace, avec une épée, un bâton et un pied de biche prêtés.
    /// Personne ne meurt : à zéro on est K.O. 2 s (étoiles, la foule fantôme se lève), puis on revient sur un médaillon.
    /// Le premier à 5 K.O. gagne ; écran de fin, et la revanche part toute seule au bout de 10 s.
    /// Seul dans l'arène, on s'entraîne : le duel commence quand un deuxième joueur arrive.
    /// </summary>
    public partial class GameManager
    {
        public const int DuelGoal = 5;
        public const float DuelKoTime = 2f, DuelRematchDelay = 10f;
        public const byte DuelWaiting = 0, DuelFight = 1, DuelOver = 2;

        /// <summary>0 : pas de duel (ou un joueur seul), 1 : combat, 2 : écran de fin.</summary>
        public readonly NetworkVariable<byte> DuelPhase = new();
        /// <summary>Heure (serveur) du début de la phase.</summary>
        public readonly NetworkVariable<float> DuelPhaseAt = new();
        /// <summary>Joueurs qui ont demandé la revanche (un bit par joueur).</summary>
        public readonly NetworkVariable<ulong> DuelVotes = new();

        public static List<PlayerNetwork> Duellists() =>
            PlayerNetwork.All.Values.Where(p => p != null && p.IsSpawned && p.InDuel.Value).ToList();

        /// <summary>Classement : K.O. donnés, puis le moins de K.O. subis, puis l'ordre d'arrivée (le même chez tous).</summary>
        public static List<PlayerNetwork> DuelRanking() =>
            Duellists().OrderByDescending(p => p.DuelWins.Value).ThenBy(p => p.DuelLosses.Value).ThenBy(p => p.OwnerClientId).ToList();

        public bool DuelVoted(ulong id) => (DuelVotes.Value & Bit(id)) != 0;

        /// <summary>Une des 8 places de l'arène, tournée vers le centre.</summary>
        public static Pose DuelSpot(int index)
        {
            var arena = DuelArena.Instance;
            if (arena != null && arena.spawnPoints != null && arena.spawnPoints.Length > 0)
            {
                var t = arena.spawnPoints[((index % arena.spawnPoints.Length) + arena.spawnPoints.Length) % arena.spawnPoints.Length];
                return new Pose(t.position + Vector3.up * 0.1f, t.rotation);
            }
            return new Pose(Vector3.up * 0.1f, Quaternion.identity);
        }

        /// <summary>La place la plus loin des autres duellistes (on ne se relève pas sous un coup d'épée).</summary>
        static Pose SafestDuelSpot(PlayerNetwork who)
        {
            var others = Duellists().Where(p => p != who).Select(p => p.transform.position).ToList();
            int best = Random.Range(0, 8);
            float bestD = -1f;
            for (int k = 0; k < 8 && others.Count > 0; k++)
            {
                var at = DuelSpot(k).position;
                float d = others.Min(o => (o - at).sqrMagnitude) * Random.Range(0.85f, 1f);
                if (d > bestD) { bestD = d; best = k; }
            }
            return DuelSpot(best);
        }

        void SetDuelPhase(byte phase)
        {
            DuelPhase.Value = phase;
            DuelPhaseAt.Value = ServerNow;
            DuelVotes.Value = 0;
        }

        void StartDuel(List<PlayerNetwork> players)
        {
            SetDuelPhase(DuelFight);
            // Répartis tout autour : deux joueurs sont face à face.
            int step = Mathf.Max(1, 8 / players.Count);
            for (int i = 0; i < players.Count; i++)
            {
                players[i].ResetDuelScore();
                var spot = DuelSpot(i * step);
                players[i].TeleportRpc(spot.position, spot.rotation);
            }
        }

        /// <summary>Serveur, tant qu'on attend dans le camion.</summary>
        void UpdateDuel()
        {
            var players = Duellists();
            foreach (var p in players)
            {
                if (p.DuelKoUntil.Value <= 0f || ServerNow < p.DuelKoUntil.Value || DuelPhase.Value == DuelOver) continue;
                p.DuelKoUntil.Value = 0f;
                p.Health.Value = p.MaxHealth;
                var spot = SafestDuelSpot(p);
                p.TeleportRpc(spot.position, spot.rotation);
            }
            switch (DuelPhase.Value)
            {
                case DuelWaiting:
                    if (players.Count >= 2) StartDuel(players);
                    break;
                case DuelFight:
                    if (players.Count < 2) SetDuelPhase(DuelWaiting);
                    else if (players.Any(p => p.DuelWins.Value >= DuelGoal)) SetDuelPhase(DuelOver);
                    break;
                case DuelOver:
                    if (players.Count == 0) { SetDuelPhase(DuelWaiting); break; }
                    if (!players.All(p => DuelVoted(p.OwnerClientId)) && ServerNow - DuelPhaseAt.Value < DuelRematchDelay) break;
                    if (players.Count >= 2) { StartDuel(players); break; }
                    players[0].ResetDuelScore();
                    SetDuelPhase(DuelWaiting);
                    break;
            }
        }

        [Rpc(SendTo.Server)]
        public void DuelRematchRpc(RpcParams rpcParams = default)
        {
            if (DuelPhase.Value == DuelOver) DuelVotes.Value |= Bit(rpcParams.Receive.SenderClientId);
        }
    }
}
