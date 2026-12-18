using System.Linq;
using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>Interface de la Rotonde (planche de Claude Design) : l'objectif du duel et l'écran « Le bal est fini ».</summary>
    public static class DuelScreen
    {
        static readonly Color Yellow = new Color32(0xFF, 0xD1, 0x26, 255), Brown = new Color32(0x2A, 0x1A, 0x08, 255);
        static readonly string[] First = { "Roi de la piste", "Valse avec une épée", "La foule en redemande" };
        static readonly string[] Second = { "Presque invaincu", "À un pas de la gloire", "Belle révérence" };
        static readonly string[] Others = { "Ami des chaises", "A dansé avec le lustre", "Connaît bien le parquet", "Était là pour le buffet", "A compté les étoiles" };

        static Color Suit(PlayerNetwork p) => PlayerNetwork.SuitColors[Mathf.Clamp(p.ColorIndex.Value, 0, PlayerNetwork.SuitColors.Length - 1)];
        static string SuitName(PlayerNetwork p) => PlayerNetwork.SuitColorNames[Mathf.Clamp(p.ColorIndex.Value, 0, PlayerNetwork.SuitColorNames.Length - 1)];

        static void Banner(Rect r, string text, int size)
        {
            UiKit.Panel(r, Yellow, Yellow, 4, 0);
            GUI.Label(r, text, UiKit.Label(size, Brown, TextAnchor.MiddleCenter, true));
        }

        /// <summary>Une seule phrase, en haut : l'objectif (au début et quand on est seul), ou le K.O. en cours.</summary>
        public static void DrawGoal(PlayerNetwork me, float w)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            string text = me.DuelKo ? "K.O. ! Tu reviens sur la piste..."
                : gm.DuelPhase.Value == GameManager.DuelWaiting ? "Entraînement : le duel commence à deux."
                : gm.ServerNow - gm.DuelPhaseAt.Value < 5f ? $"Premier à {GameManager.DuelGoal} K.O. !" : null;
            if (text != null) Banner(new Rect(w / 2f - 240f, 24f, 480f, 46f), text, 22);
        }

        /// <summary>L'écran de fin, dans le repère 1920 × 1080 du menu du camion.</summary>
        public static void Draw(PlayerNetwork me, GameManager gm)
        {
            UiKit.Fill(new Rect(-2000f, -2000f, 6000f, 6000f), new Color(0.03f, 0.02f, 0.015f, 0.6f));
            GUI.Label(new Rect(0f, 64f, 1920f, 36f), UiKit.Spaced("La Rotonde · fin du duel"), UiKit.Label(20, UiKit.Gold, TextAnchor.MiddleCenter));
            GUI.Label(new Rect(0f, 98f, 1920f, 104f), "Le bal est fini", UiKit.Label(76, UiKit.Gold, TextAnchor.MiddleCenter, true, true));

            var ranking = GameManager.DuelRanking();
            if (ranking.Count == 0) return;
            var winner = ranking[0];
            Banner(new Rect(660f, 220f, 600f, 60f), $"{SuitName(winner)} remporte le duel avec {winner.DuelWins.Value} K.O. !", 28);

            // Podium : 2e, 1er, 3e, puis les autres ; tous posés sur la même ligne, le premier plus haut.
            var order = ranking.Count >= 2 ? new[] { ranking[1], ranking[0] }.Concat(ranking.Skip(2)).ToList() : ranking;
            const float W = 270f, Gap = 26f, Bottom = 710f;
            float x = 960f - (order.Count * W + (order.Count - 1) * Gap) / 2f;
            foreach (var p in order)
            {
                int rank = ranking.IndexOf(p) + 1;
                float height = rank == 1 ? 370f : rank == 2 ? 330f : rank == 3 ? 305f : 285f;
                var card = new Rect(x, Bottom - height, W, height);
                UiKit.Panel(card, new Color(0.08f, 0.055f, 0.045f, 0.94f), UiKit.Gold, 6, rank == 1 ? 3 : 2);
                GUI.Label(new Rect(x, card.y + 12f, W, 62f), rank.ToString(), UiKit.Label(52, UiKit.Gold, TextAnchor.MiddleCenter, true, true));
                var dot = new Rect(x + W / 2f - 40f, card.y + 80f, 80f, 80f);
                var keep = GUI.color;
                GUI.color = UiKit.Gold;
                GUI.DrawTexture(dot, UiKit.Circle);
                GUI.color = Suit(p);
                GUI.DrawTexture(new Rect(dot.x + 3f, dot.y + 3f, 74f, 74f), UiKit.Circle);
                GUI.color = keep;
                GUI.Label(new Rect(x + 8f, card.y + 168f, W - 16f, 34f), p.DisplayName, UiKit.Label(23, UiKit.Text, TextAnchor.MiddleCenter, true));
                int wins = p.DuelWins.Value, losses = p.DuelLosses.Value;
                GUI.Label(new Rect(x, card.y + 202f, W, 32f), $"{wins} K.O. donné{(wins > 1 ? "s" : "")} · {losses} subi{(losses > 1 ? "s" : "")}", UiKit.Label(18, Yellow, TextAnchor.MiddleCenter, true));
                // Un petit titre, le même chez tout le monde (il dépend du duel et du joueur).
                var titles = rank == 1 ? First : rank == 2 ? Second : Others;
                int pick = (int)(gm.DuelPhaseAt.Value * 7f) + (int)p.OwnerClientId + rank;
                GUI.Label(new Rect(x, card.y + 236f, W, 30f), $"« {titles[pick % titles.Length]} »", UiKit.Label(16, UiKit.Muted, TextAnchor.MiddleCenter));
                x += W + Gap;
            }

            bool voted = gm.DuelVoted(me.OwnerClientId);
            if (UiKit.Button(new Rect(706f, 744f, 198f, 60f), voted ? "On attend..." : "Revanche", true, 23, !voted)) gm.DuelRematchRpc();
            if (UiKit.Button(new Rect(928f, 744f, 286f, 60f), "Retour au camion", false, 23))
            {
                me.DuelRpc(false);
                LobbyMenu.Hidden = false;
            }
            int left = Mathf.Max(0, Mathf.CeilToInt(GameManager.DuelRematchDelay - (gm.ServerNow - gm.DuelPhaseAt.Value)));
            GUI.Label(new Rect(0f, 820f, 1920f, 34f), $"Revanche automatique dans {left} s  ·  [Échap] pour quitter", UiKit.Label(18, UiKit.Muted, TextAnchor.MiddleCenter));
        }
    }
}
