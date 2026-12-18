using System.Collections.Generic;
using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Carte en haut à gauche (Levels 1 à 4), façon plan d'architecte : fond encre avec un quadrillage qui défile,
    /// pièces découvertes en papier crème avec leurs murs, portes en pointillé doré, la pièce actuelle en surbrillance,
    /// une flèche qui montre où regarde le joueur, les coéquipiers en pastilles de couleur, un bord qui s'estompe,
    /// la boussole et le nom de l'étage et de la pièce dans le bandeau.
    /// Les pièces restent noires tant qu'aucun joueur n'y est entré.
    /// </summary>
    public static class MiniMap
    {
        public const float Size = 320f;
        const float Header = 34f;
        const float Scale = 10f; // pixels par mètre

        static Texture2D _rounded, _arrow, _dot, _fadeH, _fadeV;
        static GUIStyle _frame, _title, _room, _roomLabel, _compass;

        static readonly Color Ink = new(0.05f, 0.06f, 0.08f);
        static readonly Color Grid = new(0.35f, 0.45f, 0.55f, 0.08f);
        static readonly Color Paper = new(0.72f, 0.66f, 0.54f);
        static readonly Color PaperDark = new(0.2f, 0.18f, 0.15f);
        static readonly Color Current = new(0.42f, 0.32f, 0.17f);
        static readonly Color Gold = new(1f, 0.82f, 0.42f);

        static void Ensure()
        {
            if (_rounded != null) return;
            _rounded = RoundedRect(64, 14);
            _arrow = Arrow(64);
            _dot = Disc(32);
            _fadeH = Fade(64, true);
            _fadeV = Fade(64, false);
            _frame = new GUIStyle { border = new RectOffset(16, 16, 16, 16) };
            _frame.normal.background = _rounded;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, richText = true };
            _title.normal.textColor = Gold;
            _room = new GUIStyle(_title) { fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleRight };
            _room.normal.textColor = new Color(0.92f, 0.88f, 0.8f);
            _roomLabel = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
            _roomLabel.normal.textColor = new Color(0.95f, 0.9f, 0.78f, 0.85f);
            _compass = new GUIStyle(_roomLabel) { fontSize = 13 };
            _compass.normal.textColor = Gold;
        }

        /// <summary>Dessine la carte dans « panel » (coordonnées de l'écran virtuel du HUD).</summary>
        public static void Draw(Rect panel, PlayerNetwork me, LevelLayout layout, HashSet<int> discovered)
        {
            Ensure();
            var old = GUI.color;

            // Cadre arrondi, ombre portée.
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.Box(new Rect(panel.x + 4f, panel.y + 5f, panel.width, panel.height), GUIContent.none, _frame);
            GUI.color = new Color(0.11f, 0.1f, 0.09f, 0.96f);
            GUI.Box(panel, GUIContent.none, _frame);
            GUI.color = new Color(Gold.r, Gold.g, Gold.b, 0.5f);
            GUI.DrawTexture(new Rect(panel.x + 12f, panel.y + Header, panel.width - 24f, 1f), Texture2D.whiteTexture);

            // Bandeau : étage et pièce actuelle.
            int current = layout.RoomAt(me.transform.position);
            GUI.color = Color.white;
            GUI.Label(new Rect(panel.x + 14f, panel.y + 4f, 140f, Header - 6f), "ÉTAGE " + layout.levelNumber, _title);
            string roomName = current >= 0 ? layout.rooms[current].name : "";
            GUI.Label(new Rect(panel.x + 120f, panel.y + 4f, panel.width - 134f, Header - 6f), roomName, _room);

            // Zone de la carte.
            var view = new Rect(panel.x + 8f, panel.y + Header + 6f, panel.width - 16f, panel.height - Header - 14f);
            GUI.BeginGroup(view);
            var local = new Rect(0f, 0f, view.width, view.height);
            GUI.color = Ink;
            GUI.DrawTexture(local, Texture2D.whiteTexture);

            var center = me.transform.position;
            float cx = view.width / 2f, cy = view.height / 2f;
            Vector2 ToMap(Vector3 p) => new(cx + (p.x - center.x) * Scale, cy + (center.z - p.z) * Scale);
            Rect RectOf(Bounds b) => new(cx + (b.min.x - center.x) * Scale, cy + (center.z - b.max.z) * Scale, b.size.x * Scale, b.size.z * Scale);

            // Quadrillage de 2 m, accroché au monde : il défile quand on marche.
            GUI.color = Grid;
            const float step = 2f * Scale;
            float ox = Mathf.Repeat(cx - center.x * Scale, step), oy = Mathf.Repeat(cy + center.z * Scale, step);
            for (float x = ox; x < view.width; x += step) GUI.DrawTexture(new Rect(x, 0f, 1f, view.height), Texture2D.whiteTexture);
            for (float y = oy; y < view.height; y += step) GUI.DrawTexture(new Rect(0f, y, view.width, 1f), Texture2D.whiteTexture);

            // Pièces : d'abord les murs (bord clair), puis le sol.
            // Grandes pièces d'abord (les petites par-dessus) ; au parking, seulement le niveau du joueur.
            var order = new List<int>();
            for (int k = 0; k < layout.rooms.Length; k++) order.Add(k);
            order.Sort((a, b) => (layout.rooms[b].bounds.size.x * layout.rooms[b].bounds.size.z).CompareTo(layout.rooms[a].bounds.size.x * layout.rooms[a].bounds.size.z));
            foreach (int i in order)
            {
                if (!discovered.Contains(layout.levelNumber * 1000 + i)) continue;
                var rb = layout.rooms[i].bounds;
                if (Mathf.Abs(rb.center.y - center.y) > rb.extents.y + 1.5f) continue;
                var r = RectOf(rb);
                if (!r.Overlaps(local)) continue;
                GUI.color = i == current ? Gold : Paper;
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = i == current ? Current : PaperDark;
                GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), Texture2D.whiteTexture);
                // Petit motif de sol : une diagonale de points, discrète.
                GUI.color = new Color(1f, 1f, 1f, i == current ? 0.06f : 0.03f);
                for (float d = 6f; d < r.width - 4f; d += 12f)
                    GUI.DrawTexture(new Rect(r.x + d, r.y + 4f, 1f, r.height - 8f), Texture2D.whiteTexture);
                if (r.width >= 34f && r.height >= 16f)
                {
                    GUI.color = Color.white;
                    GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), layout.rooms[i].name.ToUpperInvariant(), _roomLabel);
                }
            }

            // Portes : un petit trait doré là où on passe (si une pièce voisine est découverte).
            if (layout.doors != null)
                foreach (var door in layout.doors)
                {
                    if (door == null) continue;
                    int room = layout.RoomAt(door.Center);
                    if (room >= 0 && !discovered.Contains(layout.levelNumber * 1000 + room)) continue;
                    var p = ToMap(door.Center);
                    if (!local.Contains(p)) continue;
                    GUI.color = door.IsOpen ? new Color(Gold.r, Gold.g, Gold.b, 0.9f) : new Color(0.55f, 0.35f, 0.2f, 0.95f);
                    GUI.DrawTexture(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), _dot);
                }

            // Coéquipiers : pastilles de couleur cerclées de noir.
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p == me) continue;
                var pos = ToMap(p.transform.position);
                if (!local.Contains(pos)) continue;
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(pos.x - 7f, pos.y - 7f, 14f, 14f), _dot);
                GUI.color = p.PlayerColor;
                GUI.DrawTexture(new Rect(pos.x - 5f, pos.y - 5f, 10f, 10f), _dot);
            }

            // Bords qui s'estompent dans le noir.
            GUI.color = Ink;
            const float fade = 26f;
            GUI.DrawTexture(new Rect(0f, 0f, view.width, fade), _fadeV);
            GUI.DrawTextureWithTexCoords(new Rect(0f, view.height - fade, view.width, fade), _fadeV, new Rect(0f, 1f, 1f, -1f));
            GUI.DrawTexture(new Rect(0f, 0f, fade, view.height), _fadeH);
            GUI.DrawTextureWithTexCoords(new Rect(view.width - fade, 0f, fade, view.height), _fadeH, new Rect(1f, 0f, -1f, 1f));

            // Boussole.
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(view.width - 30f, 6f, 22f, 22f), _dot);
            GUI.color = Color.white;
            GUI.Label(new Rect(view.width - 30f, 6f, 22f, 22f), "N", _compass);
            GUI.EndGroup();

            // Moi : un halo et une flèche tournée dans la direction du regard, au centre de la carte.
            // (Rotation calculée dans l'espace du HUD : GUIUtility.RotateAroundPivot se trompe de pivot
            // quand le HUD est mis à l'échelle de l'écran.)
            var pivot = new Vector2(view.x + cx, view.y + cy);
            GUI.color = new Color(Gold.r, Gold.g, Gold.b, 0.18f + 0.08f * Mathf.Sin(Time.time * 3f));
            GUI.DrawTexture(new Rect(pivot.x - 16f, pivot.y - 16f, 32f, 32f), _dot);
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, me.transform.eulerAngles.y), Vector3.one)
                                * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(pivot.x - 11f, pivot.y - 12f, 22f, 24f), _arrow);
            GUI.color = new Color(1f, 0.95f, 0.55f);
            GUI.DrawTexture(new Rect(pivot.x - 8f, pivot.y - 9f, 16f, 18f), _arrow);
            GUI.matrix = matrix;
            GUI.color = old;
        }

        // ------------------------------------------------------------------
        // Textures générées une fois
        // ------------------------------------------------------------------

        static Texture2D NewTexture(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            return t;
        }

        static Texture2D RoundedRect(int size, float radius)
        {
            var t = NewTexture(size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                float a = Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        static Texture2D Disc(int size)
        {
            var t = NewTexture(size, size);
            float r = size / 2f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d)));
            }
            t.Apply();
            return t;
        }

        /// <summary>Flèche pointant vers le haut (pointe en haut, encoche en bas).</summary>
        static Texture2D Arrow(int size)
        {
            var t = NewTexture(size, size);
            var tip = new Vector2(0.5f, 0.97f);
            var left = new Vector2(0.08f, 0.05f);
            var right = new Vector2(0.92f, 0.05f);
            var notch = new Vector2(0.5f, 0.3f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                bool inside = InTriangle(p, tip, left, notch) || InTriangle(p, tip, notch, right);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, inside ? 1f : 0f));
            }
            t.Apply();
            return t;
        }

        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Side(Vector2 p1, Vector2 p2, Vector2 p3) => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
            float d1 = Side(p, a, b), d2 = Side(p, b, c), d3 = Side(p, c, a);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>Dégradé opaque → transparent (horizontal : de gauche à droite ; vertical : de haut en bas).</summary>
        static Texture2D Fade(int size, bool horizontal)
        {
            var t = NewTexture(horizontal ? size : 1, horizontal ? 1 : size);
            for (int i = 0; i < size; i++)
            {
                float a = 1f - i / (size - 1f);
                a *= a;
                if (horizontal) t.SetPixel(i, 0, new Color(1f, 1f, 1f, a));
                else t.SetPixel(0, size - 1 - i, new Color(1f, 1f, 1f, a)); // y=0 en bas dans la texture
            }
            t.Apply();
            return t;
        }
    }
}
