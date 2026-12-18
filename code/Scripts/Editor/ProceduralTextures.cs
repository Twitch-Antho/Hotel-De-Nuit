using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Génère les textures de l'hôtel (images PNG dans Assets/_HotelDeNuit/Textures) :
    /// bois, parquet, lambris, papier peint damassé, moquette, marbre, pierre, plafond, haie.
    /// Une texture déjà créée n'est pas refaite (supprime le PNG pour la régénérer).
    /// Plus tard, on pourra les remplacer par de vraies textures photo.
    /// </summary>
    public static class ProceduralTextures
    {
        const string Folder = "Assets/_HotelDeNuit/Textures";
        const int Size = 512;

        public static Texture2D Wood() => Get("Bois", (x, y) =>
        {
            float grain = Fbm(x * 0.01f, y * 0.12f, 4);
            float rings = Mathf.Sin((y / (float)Size * 18f + grain * 6f) * Mathf.PI) * 0.5f + 0.5f;
            return Color.Lerp(new Color(0.36f, 0.2f, 0.1f), new Color(0.55f, 0.33f, 0.17f), rings * 0.7f + grain * 0.3f);
        });

        public static Texture2D Parquet() => Get("Parquet", (x, y) =>
        {
            const int plankW = 64, plankL = 256;
            int column = x / plankW;
            int offset = column % 2 == 0 ? 0 : plankL / 2;
            int row = (y + offset) / plankL;
            float tint = Hash(column, row) * 0.25f;
            float grain = Fbm(x * 0.15f, y * 0.012f + row * 7f, 3);
            bool seam = x % plankW < 2 || (y + offset) % plankL < 2;
            var c = Color.Lerp(new Color(0.42f, 0.24f, 0.12f), new Color(0.62f, 0.38f, 0.2f), grain * 0.6f + tint);
            return seam ? c * 0.45f : c;
        });

        /// <summary>Damier de marbre de la Rotonde (2 × 2 carreaux par texture).</summary>
        public static Texture2D BallroomChecker() => Get("RotondeDamier", (x, y) =>
        {
            int half = Size / 2;
            bool light = x / half == y / half;
            float vein = Mathf.Abs(Fbm(x * 0.012f, y * 0.012f, 4) - 0.5f);
            var c = light ? new Color(0.8f, 0.74f, 0.62f) : new Color(0.11f, 0.09f, 0.07f);
            c *= light ? 0.86f + vein * 0.5f : 1f + vein * 1.4f;
            return x % half < 2 || y % half < 2 ? c * 0.55f : c;
        });

        /// <summary>Papier peint de la Rotonde : grenat, avec un motif doré en étoile de bal (en quinconce).</summary>
        public static Texture2D BallroomWallpaper() => Get("RotondePapierPeint", (x, y) =>
        {
            float Motif(float cx, float cy)
            {
                float dx = x / (float)Size - cx, dy = y / (float)Size - cy;
                dx -= Mathf.Round(dx);
                dy -= Mathf.Round(dy);
                float d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                float petals = 0.1f + 0.05f * Mathf.Cos(a * 8f);
                return d < 0.035f ? 1f : d > 0.05f && d < petals ? 0.75f : 0f;
            }
            float noise = Fbm(x * 0.03f, y * 0.03f, 3);
            var red = new Color(0.353f, 0.078f, 0.094f) * (0.85f + noise * 0.3f);
            if (x % (Size / 4) < 2) red *= 0.8f;
            return Color.Lerp(red, new Color(0.62f, 0.42f, 0.2f), Mathf.Max(Motif(0.25f, 0.25f), Motif(0.75f, 0.75f)) * (0.55f + noise * 0.3f));
        });

        public static Texture2D Wainscot() => Get("Lambris", (x, y) =>
        {
            float grain = Fbm(x * 0.012f, y * 0.1f, 3);
            var c = Color.Lerp(new Color(0.2f, 0.1f, 0.05f), new Color(0.32f, 0.17f, 0.09f), grain);
            // Panneaux moulurés : cadre plus clair, ombre en bas à droite.
            int px = x % 256, py = y % 256;
            bool frame = (px > 24 && px < 232 && py > 24 && py < 232) && !(px > 40 && px < 216 && py > 40 && py < 216);
            if (frame) c *= (px > 200 || py < 56) ? 0.7f : 1.3f;
            return c;
        });

        public static Texture2D Wallpaper() => Get("PapierPeint", (x, y) =>
        {
            var baseColor = new Color(0.42f, 0.1f, 0.12f);
            var motif = new Color(0.62f, 0.42f, 0.22f);
            // Motif damassé : losanges et médaillons répétés, rayures fines.
            float u = (x % 128) / 128f - 0.5f, v = (y % 128) / 128f - 0.5f;
            float diamond = Mathf.Abs(u) + Mathf.Abs(v);
            float medallion = Mathf.Sqrt(u * u * 2.2f + v * v);
            bool line = Mathf.Abs(diamond - 0.42f) < 0.025f || Mathf.Abs(medallion - 0.18f) < 0.03f || medallion < 0.06f;
            bool stripe = x % 64 < 2;
            float noise = Fbm(x * 0.05f, y * 0.05f, 2) * 0.12f;
            return (line ? motif : stripe ? baseColor * 1.25f : baseColor) * (0.94f + noise);
        });

        public static Texture2D Carpet() => Get("Moquette", (x, y) =>
        {
            var red = new Color(0.42f, 0.05f, 0.07f);
            var gold = new Color(0.7f, 0.5f, 0.2f);
            var dark = new Color(0.18f, 0.03f, 0.05f);
            float u = (x % 96) / 96f - 0.5f, v = (y % 96) / 96f - 0.5f;
            float d = Mathf.Abs(u) + Mathf.Abs(v);
            float speckle = Hash(x, y) * 0.12f;
            Color c = d < 0.12f ? gold : (Mathf.Abs(d - 0.32f) < 0.04f ? dark : red);
            if (Mathf.Abs(d - 0.5f) < 0.02f) c = gold * 0.8f;
            return c * (0.92f + speckle);
        });

        public static Texture2D Marble() => Get("Marbre", (x, y) =>
        {
            float turbulence = Fbm(x * 0.008f, y * 0.008f, 5);
            float vein = Mathf.Abs(Mathf.Sin((x * 0.012f + y * 0.006f + turbulence * 6f) * Mathf.PI));
            float v = Mathf.Pow(vein, 0.25f);
            return Color.Lerp(new Color(0.45f, 0.44f, 0.42f), new Color(0.95f, 0.94f, 0.9f), v) * (0.95f + Hash(x, y) * 0.05f);
        });

        public static Texture2D Stone() => Get("Pierre", (x, y) =>
        {
            int row = y / 128;
            int sx = (x + (row % 2) * 64) % 128, sy = y % 128;
            bool mortar = sx < 5 || sy < 5;
            float tint = Hash((x + (row % 2) * 64) / 128, row) * 0.2f;
            float n = Fbm(x * 0.03f, y * 0.03f, 4);
            var c = Color.Lerp(new Color(0.38f, 0.36f, 0.34f), new Color(0.58f, 0.55f, 0.5f), n * 0.7f + tint);
            return mortar ? new Color(0.2f, 0.19f, 0.18f) : c;
        });

        public static Texture2D Ceiling() => Get("Plafond", (x, y) =>
        {
            int px = x % 256, py = y % 256;
            bool groove = px < 6 || py < 6 || (px > 28 && px < 32) || (py > 28 && py < 32);
            float n = Fbm(x * 0.02f, y * 0.02f, 2) * 0.08f;
            var c = new Color(0.72f, 0.66f, 0.55f) * (0.95f + n);
            return groove ? c * 0.72f : c;
        });

        public static Texture2D Hedge() => Get("Haie", (x, y) =>
        {
            float n = Fbm(x * 0.06f, y * 0.06f, 4);
            float leaves = Hash(x / 6, y / 6);
            return Color.Lerp(new Color(0.05f, 0.18f, 0.06f), new Color(0.2f, 0.45f, 0.18f), n * 0.6f + leaves * 0.4f);
        });

        public static Texture2D Facade() => Get("Facade", (x, y) =>
        {
            bool joint = y % 64 < 2 || (x + (y / 64 % 2) * 64) % 128 < 2;
            float n = Fbm(x * 0.03f, y * 0.03f, 3) * 0.12f;
            var c = new Color(0.86f, 0.79f, 0.64f) * (0.92f + n);
            return joint ? c * 0.8f : c;
        });

        /// <summary>Tôle ondulée (ondes verticales), un peu rouillée et salie dans les creux.</summary>
        public static Texture2D Corrugated() => Get("ToleOndulee", (x, y) =>
        {
            float wave = Mathf.Sin(x / (float)Size * Mathf.PI * 2f * 16f);
            float shade = 0.72f + 0.28f * wave;
            float dirt = Fbm(x * 0.015f, y * 0.015f, 4);
            float rust = Mathf.Clamp01((Fbm(x * 0.04f + 7f, y * 0.04f, 3) - 0.62f) * 4f) * Mathf.Clamp01(-wave + 0.3f);
            var c = new Color(0.78f, 0.8f, 0.8f) * shade * (1f - dirt * 0.25f);
            return Color.Lerp(c, new Color(0.42f, 0.24f, 0.12f), rust * 0.7f);
        });

        // ---------------------------------------------------------------
        // Le Chef (Level 2)
        // ---------------------------------------------------------------

        static float Blob(int x, int y, int cell, float threshold, int seed)
        {
            // Taches irrégulières : bruit + seuil.
            float n = Fbm(x * (1f / cell) + seed * 3.1f, y * (1f / cell) + seed * 1.7f, 4);
            return Mathf.Clamp01((n - threshold) * 6f);
        }

        /// <summary>Peau brûlée : chair rouge-brun marbrée, croûtes noires craquelées, plaques à vif rosées, cloques.</summary>
        public static Texture2D BurnedSkin() => Get("PeauBrulee", (x, y) =>
        {
            float n = Fbm(x * 0.012f, y * 0.012f, 5);
            var flesh = Color.Lerp(new Color(0.42f, 0.2f, 0.15f), new Color(0.62f, 0.36f, 0.28f), n);
            float raw = Blob(x, y, 70, 0.58f, 1);
            flesh = Color.Lerp(flesh, new Color(0.72f, 0.26f, 0.24f), raw * 0.8f);
            float char_ = Blob(x, y, 55, 0.6f, 2);
            float crack = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.03f, y * 0.03f, 3) - 0.5f) * 30f);
            flesh = Color.Lerp(flesh, new Color(0.07f, 0.05f, 0.04f), Mathf.Max(char_ * 0.9f, crack * char_ * 0.6f + crack * 0.35f));
            float blister = Hash(x / 24, y / 24) > 0.93f ? Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x % 24, y % 24), new Vector2(12f, 12f)) / 7f) : 0f;
            return Color.Lerp(flesh, new Color(0.85f, 0.62f, 0.5f), blister * 0.7f);
        });

        /// <summary>Calcaire gris des statues : grain fin, veines sombres, taches de lichen et de mousse verte dans les creux.</summary>
        public static Texture2D Limestone() => Get("Calcaire", (x, y) =>
        {
            float n = Fbm(x * 0.02f, y * 0.02f, 5);
            var c = Color.Lerp(new Color(0.42f, 0.41f, 0.38f), new Color(0.66f, 0.64f, 0.6f), n);
            c *= 0.93f + Hash(x, y) * 0.07f; // grain
            float vein = Mathf.Clamp01(1f - Mathf.Abs(Fbm(x * 0.012f, y * 0.04f, 3) - 0.5f) * 40f);
            c = Color.Lerp(c, new Color(0.25f, 0.24f, 0.22f), vein * 0.6f);
            float moss = Blob(x, y, 60, 0.66f, 7);
            return Color.Lerp(c, new Color(0.26f, 0.34f, 0.14f), moss * 0.75f);
        });

        /// <summary>Linge amidonné : blanc crème, fibres, taches jaunies.</summary>
        public static Texture2D StainedLinen() => Get("LingeTache", (x, y) =>
        {
            float weave = (Mathf.Sin(x * 0.9f) * Mathf.Sin(y * 0.9f)) * 0.02f;
            var c = new Color(0.93f, 0.91f, 0.85f) * (0.97f + weave + Hash(x, y) * 0.03f);
            float stain = Blob(x, y, 45, 0.64f, 3);
            return Color.Lerp(c, new Color(0.8f, 0.72f, 0.48f), stain * 0.8f);
        });

        /// <summary>Porcelaine : blanc ivoire lisse, léger dégradé.</summary>
        public static Texture2D Porcelain() => Get("Porcelaine", (x, y) =>
        {
            float n = Fbm(x * 0.006f, y * 0.006f, 3);
            return Color.Lerp(new Color(0.86f, 0.84f, 0.79f), new Color(0.97f, 0.96f, 0.93f), n);
        });

        /// <summary>Veste de chef : blanc cassé, plis, suie et éclaboussures de sang séché.</summary>
        public static Texture2D ChefJacket() => Get("VesteChef", (x, y) =>
        {
            float fold = Fbm(x * 0.006f, y * 0.02f, 3);
            var c = new Color(0.82f, 0.8f, 0.72f) * (0.85f + fold * 0.2f);
            float soot = Mathf.Clamp01((Fbm(x * 0.01f + 9f, y * 0.01f, 5) - 0.5f) * 2.5f);
            c = Color.Lerp(c, new Color(0.18f, 0.16f, 0.14f), soot * 0.75f);
            float splat = Blob(x, y, 18, 0.7f, 3) * Mathf.Clamp01((Fbm(x * 0.008f, y * 0.008f + 5f, 3) - 0.45f) * 4f);
            c = Color.Lerp(c, new Color(0.3f, 0.04f, 0.03f), splat);
            float grease = Blob(x, y, 40, 0.62f, 4);
            return Color.Lerp(c, new Color(0.55f, 0.45f, 0.3f), grease * 0.4f);
        });

        /// <summary>Tablier gris taché, avec des coulures de sang verticales (du haut vers le bas).</summary>
        public static Texture2D ChefApron() => Get("TablierChef", (x, y) =>
        {
            float weave = ((x + y) % 6 < 3 ? 0.96f : 1.02f) * (0.88f + Fbm(x * 0.01f, y * 0.01f, 3) * 0.2f);
            var c = new Color(0.42f, 0.42f, 0.4f) * weave;
            // Coulures : colonnes aléatoires, longueur aléatoire depuis le haut (v = 1 en haut).
            int col = x / 22;
            float h = Hash(col, 7);
            float len = 0.25f + Hash(col, 11) * 0.6f;
            float cx = col * 22 + 11 + Mathf.Sin(y * 0.03f + col) * 3f;
            float width = 3.5f * (1f - Mathf.Clamp01((1f - y / (float)Size) / len) * 0.6f);
            bool inDrip = h > 0.45f && Mathf.Abs(x - cx) < width && (1f - y / (float)Size) < len;
            float drop = h > 0.45f ? Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(cx, Size * (1f - len))) / 6f) : 0f;
            float stain = Blob(x, y, 30, 0.6f, 5);
            float blood = Mathf.Max(inDrip ? 0.9f : 0f, Mathf.Max(drop, stain * 0.8f));
            return Color.Lerp(c, new Color(0.28f, 0.03f, 0.03f), blood);
        });

        /// <summary>Gaze du bandeau : trame claire, auréoles de sang (sous les yeux) et de pus jaunâtre.</summary>
        public static Texture2D Gauze() => Get("Gaze", (x, y) =>
        {
            bool thread = x % 8 < 2 || y % 8 < 2;
            var c = new Color(0.86f, 0.82f, 0.72f) * (thread ? 1f : 0.82f) * (0.9f + Fbm(x * 0.02f, y * 0.02f, 3) * 0.15f);
            float pus = Blob(x, y, 45, 0.55f, 6);
            c = Color.Lerp(c, new Color(0.7f, 0.6f, 0.3f), pus * 0.5f);
            // Deux grosses auréoles sombres (à u ~ 0,43 et 0,57 sur le cylindre : devant).
            float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(Size * 0.43f, Size * 0.5f));
            float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(Size * 0.57f, Size * 0.5f));
            float ring = Mathf.Clamp01(1f - Mathf.Min(d1, d2) / (Size * 0.09f + Fbm(x * 0.05f, y * 0.05f, 2) * 30f));
            return Color.Lerp(c, new Color(0.35f, 0.04f, 0.03f), Mathf.Clamp01(ring * 1.6f + Blob(x, y, 20, 0.72f, 7) * 0.7f));
        });

        /// <summary>Toque noircie : linge blanc cassé, suie qui monte depuis le bas, brûlures.</summary>
        public static Texture2D SootLinen() => Get("ToqueNoircie", (x, y) =>
        {
            float fold = 0.88f + 0.12f * Mathf.Sin(x / (float)Size * Mathf.PI * 2f * 12f);
            var c = new Color(0.78f, 0.76f, 0.7f) * fold;
            float v = y / (float)Size;
            float soot = Mathf.Clamp01(Fbm(x * 0.012f, y * 0.012f, 5) * 1.4f - v * 0.6f);
            c = Color.Lerp(c, new Color(0.08f, 0.07f, 0.06f), soot);
            float burn = Blob(x, y, 35, 0.66f, 8);
            return Color.Lerp(c, new Color(0.25f, 0.13f, 0.05f), burn * 0.8f);
        });

        /// <summary>Lame du couperet : acier rayé, rouille, sang séché sur le tranchant (v bas).</summary>
        public static Texture2D BloodySteel() => Get("LameRougie", (x, y) =>
        {
            float scratch = Hash(x / 2, y / 40) > 0.9f ? 0.12f : 0f;
            var c = new Color(0.55f, 0.56f, 0.58f) * (0.85f + Fbm(x * 0.01f, y * 0.04f, 3) * 0.25f + scratch);
            float rust = Blob(x, y, 25, 0.64f, 9);
            c = Color.Lerp(c, new Color(0.4f, 0.2f, 0.1f), rust * 0.6f);
            float edge = Mathf.Clamp01(1.2f - y / (float)Size * 2f + Fbm(x * 0.03f, y * 0.03f, 3) * 0.5f);
            return Color.Lerp(c, new Color(0.38f, 0.03f, 0.02f), Mathf.Clamp01(edge));
        });

        /// <summary>Pantalon pied-de-poule sombre, sale.</summary>
        public static Texture2D Houndstooth() => Get("PiedDePoule", (x, y) =>
        {
            int cx = x % 16, cy = y % 16;
            bool dark = (cx < 8) ^ (cy < 8) ^ ((cx + cy) % 8 < 2);
            var c = dark ? new Color(0.09f, 0.09f, 0.1f) : new Color(0.32f, 0.31f, 0.3f);
            return c * (0.85f + Fbm(x * 0.01f, y * 0.01f, 3) * 0.25f);
        });

        /// <summary>
        /// Toiles peintes des tableaux de l'hôtel (14/12) : 0 paysage au crépuscule, 1 mer sous la lune,
        /// 2 bouquet dans un vase, 3 l'hôtel la nuit. Coups de pinceau, vernis jauni et bords assombris.
        /// </summary>
        public static Texture2D Painting(int variant) => Get("Tableau_" + variant, (x, y) =>
        {
            float u = x / (float)Size, v = y / (float)Size;
            Color c;
            switch (variant)
            {
                case 0: // Paysage au crépuscule : ciel orangé, collines, lac.
                {
                    c = Color.Lerp(new Color(0.85f, 0.45f, 0.18f), new Color(0.12f, 0.14f, 0.3f), Mathf.Pow(Mathf.Clamp01((v - 0.35f) / 0.65f), 0.7f));
                    float far = 0.5f + Fbm(u * 3f, 1.3f, 3) * 0.18f;
                    float near = 0.36f + Fbm(u * 5f, 7.1f, 3) * 0.16f;
                    if (v < far) c = new Color(0.22f, 0.2f, 0.28f);
                    if (v < near) c = new Color(0.1f, 0.13f, 0.08f);
                    if (v < 0.22f) c = Color.Lerp(new Color(0.5f, 0.3f, 0.18f), new Color(0.08f, 0.1f, 0.16f), (0.22f - v) * 4f);
                    if (v < 0.12f) c = new Color(0.08f, 0.09f, 0.05f);
                    break;
                }
                case 1: // Mer la nuit : lune, reflet, falaise sombre à gauche.
                {
                    c = Color.Lerp(new Color(0.16f, 0.2f, 0.3f), new Color(0.03f, 0.04f, 0.09f), v);
                    float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.68f, 0.74f));
                    c += new Color(0.5f, 0.5f, 0.42f) * Mathf.Clamp01(0.12f - d) * 5f;
                    if (d < 0.07f) c = new Color(0.9f, 0.88f, 0.75f);
                    if (v < 0.42f)
                    {
                        float wave = Mathf.Sin(v * 140f + Fbm(u * 8f, v * 30f, 2) * 6f) * 0.5f + 0.5f;
                        c = Color.Lerp(new Color(0.03f, 0.06f, 0.1f), new Color(0.1f, 0.16f, 0.22f), wave * 0.6f);
                        float glint = Mathf.Clamp01(1f - Mathf.Abs(u - 0.68f) * (9f + (0.42f - v) * 30f)) * wave;
                        c += new Color(0.6f, 0.58f, 0.45f) * glint * 0.8f;
                    }
                    if (u < 0.28f + Fbm(v * 4f, 3.3f, 3) * 0.12f - v * 0.15f && v < 0.7f) c = new Color(0.04f, 0.04f, 0.05f);
                    break;
                }
                case 2: // Bouquet : fond brun sombre, vase de laiton, fleurs rouges et blanches.
                {
                    c = Color.Lerp(new Color(0.12f, 0.08f, 0.05f), new Color(0.22f, 0.15f, 0.08f), Fbm(u * 2f, v * 2f, 3));
                    if (v < 0.18f) c = new Color(0.25f, 0.13f, 0.07f) * (0.8f + Fbm(u * 20f, v * 2f, 2) * 0.4f);
                    float vx = (u - 0.5f) / (0.13f + Mathf.Sin(Mathf.Clamp01((v - 0.18f) / 0.3f) * Mathf.PI) * 0.06f);
                    if (v > 0.18f && v < 0.48f && Mathf.Abs(vx) < 1f) c = new Color(0.7f, 0.5f, 0.2f) * (0.6f + (1f - Mathf.Abs(vx + 0.4f)) * 0.5f);
                    for (int i = 0; i < 9; i++)
                    {
                        var p = new Vector2(0.5f + Mathf.Sin(i * 2.4f) * 0.2f, 0.62f + Mathf.Cos(i * 1.7f) * 0.13f);
                        float r = 0.055f + Hash(i, 3) * 0.03f;
                        float dist = Vector2.Distance(new Vector2(u, v), p);
                        if (dist < r * 1.6f && v > 0.47f && Fbm(u * 30f, v * 30f, 1) > 0.45f) c = new Color(0.1f, 0.25f, 0.08f);
                        if (dist < r)
                            c = (i % 3 == 0 ? new Color(0.88f, 0.84f, 0.75f) : new Color(0.6f, 0.06f, 0.08f)) * (0.7f + (1f - dist / r) * 0.5f);
                    }
                    break;
                }
                default: // L'hôtel la nuit : façade sombre, fenêtres allumées, ciel étoilé.
                {
                    c = Color.Lerp(new Color(0.08f, 0.1f, 0.2f), new Color(0.02f, 0.02f, 0.05f), v);
                    if (Hash(x / 3, y / 3) > 0.995f && v > 0.6f) c = new Color(0.8f, 0.8f, 0.7f);
                    bool building = u > 0.18f && u < 0.82f && v < 0.68f + (Mathf.Abs(u - 0.5f) < 0.08f ? 0.08f : 0f);
                    if (building)
                    {
                        c = new Color(0.16f, 0.1f, 0.08f);
                        int col = Mathf.FloorToInt((u - 0.18f) / 0.064f), row = Mathf.FloorToInt((v - 0.14f) / 0.1f);
                        float fu = (u - 0.18f) / 0.064f - col, fv = (v - 0.14f) / 0.1f - row;
                        if (row >= 0 && row < 5 && fu > 0.25f && fu < 0.75f && fv > 0.2f && fv < 0.75f)
                            c = Hash(col, row) > 0.45f ? new Color(0.95f, 0.72f, 0.35f) : new Color(0.05f, 0.05f, 0.08f);
                    }
                    if (v < 0.12f) c = new Color(0.07f, 0.06f, 0.05f);
                    break;
                }
            }
            // Coups de pinceau (bruit étiré), vernis jauni, bords assombris.
            float stroke = Fbm(u * 60f + v * 9f, v * 12f, 2) - 0.5f;
            c *= 1f + stroke * 0.18f;
            c = new Color(c.r * 1.02f, c.g * 0.95f, c.b * 0.78f);
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            return c * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(edge * 8f));
        });

        /// <summary>Globe terrestre ancien : océans vert-bleu passés, continents ocre, méridiens fins.</summary>
        public static Texture2D Globe() => Get("Globe", (x, y) =>
        {
            float u = x / (float)Size, v = y / (float)Size;
            float land = Fbm(u * 6f, v * 3f, 4);
            var c = land > 0.55f ? Color.Lerp(new Color(0.62f, 0.48f, 0.26f), new Color(0.45f, 0.32f, 0.16f), (land - 0.55f) * 4f)
                                 : Color.Lerp(new Color(0.18f, 0.32f, 0.3f), new Color(0.26f, 0.4f, 0.36f), land);
            if (x % 43 < 1 || y % 43 < 1) c *= 0.7f;
            return c * (0.9f + Fbm(u * 30f, v * 30f, 2) * 0.15f);
        });

        public static Texture2D Tiles() => Get("Carrelage", (x, y) =>
        {
            // Carreaux blancs de cuisine (16 par texture) avec joints gris et petites salissures.
            bool joint = x % 128 < 4 || y % 128 < 4;
            float dirt = Fbm(x * 0.02f, y * 0.02f, 3);
            var c = new Color(0.88f, 0.88f, 0.84f) * (0.9f + Hash(x / 128, y / 128) * 0.08f) * (1f - dirt * 0.18f);
            return joint ? new Color(0.45f, 0.44f, 0.4f) : c;
        });
        /// <summary>Applique une texture sur un matériau URP (couleur blanche = couleurs de la texture).</summary>
        /// <summary>
        /// Toile d'araignée (transparente) : rayons depuis le centre, spirale qui pend entre les rayons,
        /// quelques fils cassés. Le centre est un peu décalé vers le haut (u 0,5 ; v 0,62).
        /// </summary>
        public static Texture2D Cobweb()
        {
            const string path = Folder + "/ToileAraignee.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            var rng = new System.Random(7);
            var alpha = new float[Size * Size];
            var center = new Vector2(0.5f, 0.62f) * Size;
            const int spokes = 17;
            var angles = new float[spokes];
            for (int i = 0; i < spokes; i++) angles[i] = (i + (float)rng.NextDouble() * 0.5f) / spokes * Mathf.PI * 2f;

            // Rayons.
            foreach (var a in angles)
            {
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                DrawLine(alpha, center, center + dir * Size, 0.9f);
            }
            // Spirale : segments entre rayons voisins, qui pendent légèrement (fils lâches).
            for (float r = 14f; r < Size * 0.62f; r += 11f + r * 0.035f)
            {
                for (int i = 0; i < spokes; i++)
                {
                    if (rng.NextDouble() < 0.07) continue; // fil cassé
                    float a0 = angles[i], a1 = angles[(i + 1) % spokes] + (i == spokes - 1 ? Mathf.PI * 2f : 0f);
                    float r0 = r + (float)rng.NextDouble() * 4f, r1 = r + (float)rng.NextDouble() * 4f;
                    var p0 = center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * r0;
                    var p1 = center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * r1;
                    var mid = (p0 + p1) / 2f + Vector2.down * (2f + r * 0.03f);
                    DrawLine(alpha, p0, mid, 0.75f);
                    DrawLine(alpha, mid, p1, 0.75f);
                }
            }
            // Quelques longs fils qui pendent.
            for (int i = 0; i < 5; i++)
            {
                var start = center + new Vector2((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * Size * 0.6f;
                DrawLine(alpha, start, start + new Vector2(((float)rng.NextDouble() - 0.5f) * 30f, -60f - (float)rng.NextDouble() * 120f), 0.6f);
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true);
            var pixels = new Color[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                // Poussière accrochée : la toile s'épaissit un peu près du centre.
                int x = i % Size, y = i / Size;
                float dist = Vector2.Distance(new Vector2(x, y), center) / Size;
                float haze = Mathf.Clamp01(0.25f - dist) * 0.5f * Fbm(x * 0.05f, y * 0.05f, 3);
                pixels[i] = new Color(0.9f, 0.9f, 0.88f, Mathf.Clamp01(alpha[i] + haze));
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Forme du faisceau de la lampe torche (cookie) : point chaud au centre, anneau du réflecteur,
        /// halo extérieur plus faible, petites traces sur la vitre. Bord noir (obligatoire pour un spot).
        /// </summary>
        public static Texture2D FlashlightCookie()
        {
            const string path = Folder + "/FaisceauLampe.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGB24, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float hotspot = Mathf.Exp(-r * r * 9f);                                  // centre intense
                float ring = Mathf.Exp(-Mathf.Pow((r - 0.42f) * 9f, 2f)) * 0.35f;        // anneau du réflecteur
                float dip = 1f - Mathf.Exp(-Mathf.Pow((r - 0.55f) * 12f, 2f)) * 0.25f;   // creux entre l'anneau et le halo
                float halo = Mathf.Clamp01(1f - r / 0.95f) * 0.38f;                      // halo large et faible
                float smudge = 0.88f + 0.12f * Fbm(x * 0.04f, y * 0.04f, 3);             // vitre pas très propre
                float value = Mathf.Clamp01((hotspot * 0.75f + ring + halo) * dip * smudge);
                if (r > 0.96f) value = 0f;
                pixels[y * size + x] = new Color(value, value, value);
            }
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Cookie;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Trait anti-crénelé de ~2 px dans un tableau d'alpha.</summary>
        static void DrawLine(float[] alpha, Vector2 a, Vector2 b, float strength)
        {
            float length = Vector2.Distance(a, b);
            int steps = Mathf.CeilToInt(length * 2f);
            for (int s = 0; s <= steps; s++)
            {
                var p = Vector2.Lerp(a, b, s / (float)Mathf.Max(1, steps));
                int px = Mathf.FloorToInt(p.x), py = Mathf.FloorToInt(p.y);
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int x = px + ox, y = py + oy;
                    if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), p);
                    float v = Mathf.Clamp01(1.4f - d) * strength;
                    if (v > alpha[y * Size + x]) alpha[y * Size + x] = v;
                }
            }
        }

        public static void Apply(Material material, Texture2D texture, Color tint)
        {
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(material);
        }

        /// <summary>La toile peinte du Level 8 : une montagne au crépuscule, et tout en bas une petite entrée de mine éclairée.</summary>
        public static Texture2D PaintedMountain() => Get("Toile_montagne", (x, y) =>
        {
            float u = x / (float)Size, v = y / (float)Size;
            float brush = Fbm(u * 18f, v * 60f, 2) - 0.5f; // coups de pinceau horizontaux
            Color c = Color.Lerp(new Color(0.86f, 0.5f, 0.26f), new Color(0.16f, 0.17f, 0.36f), Mathf.Pow(Mathf.Clamp01((v - 0.3f) / 0.7f), 0.75f));
            float cloud = Fbm(u * 3f + 5f, v * 9f, 4);
            if (cloud > 0.56f) c = Color.Lerp(c, new Color(0.95f, 0.62f, 0.42f), (cloud - 0.56f) * 2.5f);
            // La montagne : un grand pic, deux épaules, l'ombre à droite.
            float peak = 0.84f - Mathf.Abs(u - 0.53f) * 1.05f + (Fbm(u * 9f, 3.1f, 4) - 0.5f) * 0.16f;
            float side = Mathf.Max(0.5f - Mathf.Abs(u - 0.12f) * 0.7f, 0.56f - Mathf.Abs(u - 0.92f) * 0.8f) + (Fbm(u * 8f, 9.4f, 4) - 0.5f) * 0.14f;
            if (v < side) c = new Color(0.3f, 0.26f, 0.38f);
            if (v < peak)
            {
                float ridge = u - 0.53f + (Fbm(v * 10f, 2f, 3) - 0.5f) * 0.22f;
                c = ridge > 0f ? new Color(0.2f, 0.18f, 0.27f) : new Color(0.46f, 0.36f, 0.36f);
                c *= 0.75f + Fbm(u * 14f, v * 14f, 3) * 0.5f;
                if (v > 0.66f + (Fbm(u * 16f, 1f, 3) - 0.5f) * 0.16f) c = ridge > 0f ? new Color(0.5f, 0.52f, 0.66f) : new Color(0.93f, 0.86f, 0.82f);
            }
            // Les sapins, puis le pré et le chemin qui monte vers la mine.
            float trees = 0.27f - Mathf.Abs(Mathf.Repeat(u * 19f, 1f) - 0.5f) * 0.12f + Fbm(u * 6f, 6f, 2) * 0.1f;
            if (v < trees) c = new Color(0.1f, 0.14f, 0.12f);
            float meadow = 0.17f + (Fbm(u * 4f, 12f, 3) - 0.5f) * 0.06f;
            if (v < meadow) c = new Color(0.24f, 0.25f, 0.13f);
            float road = 0.5f + Mathf.Sin(v * 22f) * 0.06f * (1f - v * 4f);
            if (v < 0.2f && Mathf.Abs(u - road) < 0.012f + (0.2f - v) * 0.22f) c = new Color(0.52f, 0.42f, 0.27f);
            float ax = (u - 0.5f) / 0.034f, ay = (v - 0.2f) / 0.058f;
            if (ay > 0f && ax * ax + ay * ay * ay < 1f) c = Color.Lerp(new Color(1f, 0.66f, 0.22f), new Color(0.05f, 0.03f, 0.02f), Mathf.Clamp01(ay * 1.6f));
            else if (ay > -0.05f && ax * ax * 0.62f + ay * ay * ay * 0.7f < 1f) c = new Color(0.24f, 0.15f, 0.09f);
            c *= 1f + brush * 0.28f;
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            return Color.Lerp(new Color(0.5f, 0.42f, 0.3f), c, Mathf.Clamp01(edge * 45f));
        });

        /// <summary>Portraits à l'huile : 0 à 2 = les trois chefs d'équipe de la mine (Mercier, Roche, Brunel), 3 à 6 = les notables, 7 = Valcourt père.</summary>
        public static Texture2D Portrait(int variant) => Get("Portrait_" + variant, (x, y) =>
        {
            float u = x / (float)Size - 0.5f, v = y / (float)Size;
            float n = Fbm(x * 0.02f + variant * 3f, y * 0.02f, 4);
            bool miner = variant < 3;
            Color back = miner ? new Color(0.17f, 0.12f, 0.08f) : variant % 2 == 0 ? new Color(0.1f, 0.14f, 0.12f) : new Color(0.2f, 0.09f, 0.08f);
            Color c = back * ((0.6f + n * 0.9f) * (1.25f - Mathf.Abs(u + 0.1f) * 1.2f));
            float In(float cx, float cy, float rx, float ry) => Mathf.Sqrt((u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry));
            Color coat = variant == 0 ? new Color(0.33f, 0.28f, 0.2f) : variant == 1 ? new Color(0.2f, 0.24f, 0.3f) : variant == 2 ? new Color(0.42f, 0.32f, 0.18f) : new Color(0.07f, 0.07f, 0.09f);
            float light = Mathf.Clamp01(0.75f - u * 1.5f); // éclairé par la gauche
            float width = variant == 1 ? 0.4f : variant == 2 ? 0.33f : 0.36f;
            if (In(0f, 0.02f, width, 0.36f) < 1f) c = coat * (0.45f + light * 0.75f + n * 0.2f);
            if (!miner && Mathf.Abs(u) < (0.36f - v) * 0.3f && v > 0.1f) c = new Color(0.78f, 0.74f, 0.64f) * (0.6f + light * 0.4f);
            if (miner && Mathf.Abs(Mathf.Abs(u) - 0.17f) < 0.022f && v < 0.31f) c = new Color(0.1f, 0.07f, 0.05f);
            Color skin = new Color(0.78f, 0.57f, 0.42f);
            if (Mathf.Abs(u) < 0.07f && v > 0.3f && v < 0.45f) c = skin * 0.55f;
            float fw = variant == 1 ? 0.15f : variant == 2 ? 0.122f : 0.135f;
            float face = In(0f, 0.55f, fw, 0.18f);
            if (face < 1f)
            {
                c = skin * ((0.4f + light * 0.7f) * (1.08f - face * 0.22f));
                if (miner) c *= 0.86f + Fbm(u * 30f, v * 30f, 2) * 0.22f; // poussière de charbon
                foreach (float s in new[] { -1f, 1f })
                {
                    float socket = In(s * 0.055f, 0.585f, 0.04f, 0.026f);
                    if (socket < 1f) c = Color.Lerp(c * 0.55f, c, socket);
                    if (In(s * 0.055f, 0.582f, 0.022f, 0.0105f) < 1f) c = new Color(0.8f, 0.76f, 0.68f);
                    if (In(s * 0.055f, 0.583f, 0.0105f, 0.0105f) < 1f) c = new Color(0.06f, 0.05f, 0.04f);
                    if (In(s * 0.055f, 0.618f, 0.037f, 0.0075f) < 1f) c = new Color(0.14f, 0.1f, 0.07f);
                }
                if (u > 0.004f && u < 0.026f && v > 0.505f && v < 0.585f) c *= 0.72f;
                if (In(0f, 0.452f, 0.04f, 0.0075f) < 1f) c = new Color(0.42f, 0.2f, 0.17f);
            }
            Color hair = variant == 7 ? new Color(0.62f, 0.6f, 0.56f) : variant == 1 ? new Color(0.3f, 0.15f, 0.07f) : variant == 5 ? new Color(0.5f, 0.48f, 0.45f) : new Color(0.1f, 0.07f, 0.05f);
            float strand = 0.7f + Fbm(u * 60f, v * 14f, 2) * 0.6f;
            if (variant is 0 or 3 or 7 && Mathf.Abs(u) < 0.085f && Mathf.Abs(v - 0.474f + Mathf.Abs(u) * 0.22f) < 0.0165f) c = hair * strand;
            if (variant is 1 or 5 && (face < 1.12f && v < 0.5f && In(0f, 0.462f, 0.045f, 0.013f) > 1f || In(0f, 0.4f, 0.1f, 0.095f) < 1f && v < 0.44f)) c = hair * strand;
            float skull = In(0f, 0.6f, fw + 0.022f, 0.165f);
            if (miner)
            {
                // Chapeau de cuir bouilli.
                if (In(0f, 0.69f, fw + 0.02f, 0.135f) < 1f && v > 0.665f) c = new Color(0.2f, 0.13f, 0.07f) * (0.5f + light * 0.9f);
                if (In(0f, 0.672f, fw + 0.075f, 0.02f) < 1f) c = new Color(0.14f, 0.09f, 0.05f) * (0.6f + light * 0.9f);
            }
            else if (variant is 3 or 7)
            {
                // Haut-de-forme.
                if (Mathf.Abs(u) < 0.125f && v > 0.68f && v < 0.93f) c = new Color(0.07f, 0.07f, 0.08f) * (0.6f + light * 1.1f);
                if (Mathf.Abs(u) < 0.126f && v > 0.7f && v < 0.725f) c = new Color(0.4f, 0.05f, 0.06f) * (0.5f + light * 0.7f);
                if (In(0f, 0.682f, 0.2f, 0.018f) < 1f) c = new Color(0.05f, 0.05f, 0.06f) * (0.8f + light);
            }
            else if (skull < 1f && (v > 0.67f || face > 0.86f && v > 0.58f) || variant == 4 && In(0f, 0.785f, 0.065f, 0.055f) < 1f) c = hair * (strand * (0.6f + light * 0.6f));
            // Vernis craquelé, coins sombres.
            if (Mathf.Abs(Fbm(u * 45f + variant + 20f, v * 45f, 2) - 0.5f) < 0.006f) c *= 0.72f;
            return c * Mathf.Lerp(1f, 0.45f, Mathf.Clamp01((u * u + (v - 0.5f) * (v - 0.5f)) * 2.6f));
        });

        static Texture2D Get(string name, Func<int, int, Color> pixel)
        {
            string path = Folder + "/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            Directory.CreateDirectory(Folder);
            var tex = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = pixel(x, y);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Bruit fractal (plusieurs couches de bruit de Perlin).
        static float Fbm(float x, float y, int octaves)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Mathf.PerlinNoise(x * freq + 17.3f * i, y * freq + 41.7f * i);
                amp *= 0.5f;
                freq *= 2f;
            }
            return Mathf.Clamp01(sum / (1f - Mathf.Pow(0.5f, octaves)));
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // ------------------------------------------------------------------
        // Cubes avec UV « au mètre » : la texture se répète au lieu d'être étirée.
        // ------------------------------------------------------------------

        static readonly Dictionary<(Vector3Int, int), Mesh> Meshes = new();

        public static void ClearMeshCache() => Meshes.Clear();

        /// <summary>Cube unité dont les UV correspondent à une texture de « tile » mètres pour un objet de taille « size ».</summary>
        public static Mesh TiledCube(Vector3 size, float tile)
        {
            var key = (Vector3Int.RoundToInt(size * 100f), Mathf.RoundToInt(tile * 100f));
            if (Meshes.TryGetValue(key, out var cached) && cached != null) return cached;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                var up = Mathf.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up;
                var u = Vector3.Cross(n, up);
                var center = n * 0.5f;
                float su = Mathf.Abs(Vector3.Dot(u, size)) / tile;
                float sv = Mathf.Abs(Vector3.Dot(up, size)) / tile;
                int start = vertices.Count;
                vertices.Add(center - u * 0.5f - up * 0.5f); uvs.Add(new Vector2(0f, 0f));
                vertices.Add(center - u * 0.5f + up * 0.5f); uvs.Add(new Vector2(0f, sv));
                vertices.Add(center + u * 0.5f + up * 0.5f); uvs.Add(new Vector2(su, sv));
                vertices.Add(center + u * 0.5f - up * 0.5f); uvs.Add(new Vector2(su, 0f));
                for (int i = 0; i < 4; i++) normals.Add(n);
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = $"Cube {size.x:0.##}x{size.y:0.##}x{size.z:0.##}" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            Meshes[key] = mesh;
            return mesh;
        }
    }
}
