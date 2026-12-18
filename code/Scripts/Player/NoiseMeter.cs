using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// L'indicateur de bruit (en bas à droite du HUD, et sur la page « L'écran de jeu » du tutoriel) :
    /// un panneau sombre arrondi avec une icône de haut-parleur, 6 barres qui s'allument du vert au rouge
    /// selon le bruit qu'on fait, et l'état en toutes lettres (SILENCE, DISCRET, BRUYANT, TRÈS BRUYANT).
    /// Au-delà de « bruyant », le contour pulse en rouge. Tout est proportionnel au rectangle donné
    /// (taille de référence : 230 × 62).
    /// </summary>
    public static class NoiseMeter
    {
        public const float Width = 230f, Height = 62f;
        const int Bars = 6;

        static readonly Color[] BarColors =
        {
            new(0.42f, 0.85f, 0.5f), new(0.62f, 0.88f, 0.42f), new(0.92f, 0.86f, 0.3f),
            new(1f, 0.65f, 0.22f), new(1f, 0.42f, 0.18f), new(1f, 0.2f, 0.16f),
        };

        static Texture2D _panel, _speaker, _bar;
        static GUIStyle _panelStyle, _borderStyle, _label, _state;

        /// <summary>Le nom de l'état pour un niveau de bruit (0 → 1) et sa couleur.</summary>
        public static (string text, Color color) State(float level) => level switch
        {
            < 0.05f => ("SILENCE", new Color(0.7f, 0.75f, 0.72f)),
            < 0.35f => ("DISCRET", BarColors[1]),
            < 0.7f => ("BRUYANT", BarColors[3]),
            _ => ("TRÈS BRUYANT", BarColors[5]),
        };

        /// <summary>Dessine l'indicateur dans « r » pour un niveau de bruit 0 → 1.</summary>
        public static void Draw(Rect r, float level)
        {
            Ensure();
            float k = r.height / Height;
            level = Mathf.Clamp01(level);
            var old = GUI.color;

            // Panneau et contour (qui pulse en rouge quand on fait beaucoup de bruit).
            GUI.color = new Color(0.03f, 0.025f, 0.025f, 0.78f);
            GUI.Box(r, GUIContent.none, _panelStyle);
            float alarm = Mathf.InverseLerp(0.6f, 0.85f, level) * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 12f));
            GUI.color = Color.Lerp(new Color(1f, 0.85f, 0.55f, 0.28f), new Color(1f, 0.2f, 0.15f, 0.95f), alarm);
            GUI.Box(r, GUIContent.none, _borderStyle);

            // Icône : le haut-parleur, de la couleur du niveau actuel.
            var (text, color) = State(level);
            var icon = new Rect(r.x + 12f * k, r.y + (Height - 34f) / 2f * k, 34f * k, 34f * k);
            GUI.color = level < 0.05f ? new Color(0.75f, 0.75f, 0.72f, 0.85f) : color;
            GUI.DrawTexture(icon, _speaker);

            // Titre et état.
            _label.fontSize = Mathf.Max(8, Mathf.RoundToInt(12f * k));
            _state.fontSize = Mathf.Max(8, Mathf.RoundToInt(13f * k));
            GUI.color = new Color(0.85f, 0.8f, 0.7f, 0.85f);
            GUI.Label(new Rect(r.x + 56f * k, r.y + 4f * k, 80f * k, 18f * k), "BRUIT", _label);
            GUI.color = color;
            GUI.Label(new Rect(r.x + 56f * k, r.y + 4f * k, r.width - 66f * k, 18f * k), text, _state);

            // Barres : de plus en plus hautes, allumées selon le niveau (la dernière allumée à moitié si besoin).
            float lit = level * Bars;
            float x = r.x + 58f * k, bottom = r.y + (Height - 8f) * k;
            float barW = 18f * k, gap = 9f * k;
            for (int i = 0; i < Bars; i++)
            {
                float h = Mathf.Lerp(9f, 30f, i / (float)(Bars - 1)) * k;
                var bar = new Rect(x + i * (barW + gap), bottom - h, barW, h);
                GUI.color = new Color(1f, 1f, 1f, 0.1f);
                GUI.DrawTexture(bar, _bar);
                float fill = Mathf.Clamp01(lit - i);
                if (fill <= 0f) continue;
                var c = BarColors[i];
                GUI.color = new Color(c.r, c.g, c.b, 0.35f + 0.65f * fill);
                GUI.DrawTexture(bar, _bar);
            }
            GUI.color = old;
        }

        static void Ensure()
        {
            if (_panelStyle != null && _panel != null) return;
            _panel = RoundedRect(32, 9, false);
            _panelStyle = new GUIStyle { normal = { background = _panel }, border = new RectOffset(10, 10, 10, 10) };
            _borderStyle = new GUIStyle { normal = { background = RoundedRect(32, 9, true) }, border = new RectOffset(10, 10, 10, 10) };
            _bar = RoundedRect(16, 3, false);
            _speaker = Speaker(64);
            _label = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, padding = new RectOffset() };
            _label.normal.textColor = Color.white;
            _state = new GUIStyle(_label) { alignment = TextAnchor.MiddleRight };
        }

        /// <summary>Rectangle arrondi blanc (plein, ou seulement le contour), lissé.</summary>
        static Texture2D RoundedRect(int size, float radius, bool outline)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance signée à un rectangle arrondi qui remplit la texture.
                float qx = Mathf.Abs(x + 0.5f - half) - (half - radius), qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                float a = Mathf.Clamp01(0.5f - d);
                if (outline) a *= Mathf.Clamp01(d + 2.5f); // un liseré de 2 px sur le bord
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return tex;
        }

        /// <summary>Icône de haut-parleur (corps + pavillon), avec deux ondes, en blanc sur transparent.</summary>
        static Texture2D Speaker(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            const int ss = 4; // sur-échantillonnage pour des bords lisses
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = (x + (sx + 0.5f) / ss) / size, v = (y + (sy + 0.5f) / ss) / size;
                    if (InSpeaker(u, v)) inside++;
                }
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, inside / (float)(ss * ss)));
            }
            tex.Apply();
            return tex;
        }

        static bool InSpeaker(float u, float v)
        {
            float dv = Mathf.Abs(v - 0.5f);
            if (u >= 0.06f && u <= 0.24f && dv <= 0.13f) return true;                          // corps
            if (u > 0.24f && u <= 0.5f && dv <= 0.13f + (u - 0.24f) / 0.26f * 0.24f) return true; // pavillon
            // Deux ondes (arcs centrés sur le pavillon), ouvertes à ±45°.
            float dx = u - 0.5f, dy = v - 0.5f, dist = Mathf.Sqrt(dx * dx + dy * dy);
            if (dx <= 0f || Mathf.Abs(dy) > dx) return false;
            return (dist > 0.14f && dist < 0.2f) || (dist > 0.29f && dist < 0.35f);
        }
    }
}
