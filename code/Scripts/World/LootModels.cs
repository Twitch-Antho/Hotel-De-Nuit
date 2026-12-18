using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Construit la forme 3D de chaque objet avec des formes simples (en attendant de vrais modèles 3D).
    /// Le pivot est en bas au centre. Les parties « lueur » utilisent un matériau émissif.
    /// </summary>
    public static class LootModels
    {
        static readonly Color Gold = new(0.9f, 0.7f, 0.3f);
        static readonly Color Dark = new(0.06f, 0.05f, 0.05f);
        static readonly Color White = new(0.92f, 0.9f, 0.86f);
        static readonly Color Wood = new(0.35f, 0.2f, 0.1f);
        static readonly Color Glass = new(0.7f, 0.85f, 0.9f);

        static Material _base, _glow;
        static MaterialPropertyBlock _block;

        /// <summary>Supprime l'ancien modèle et construit celui de l'objet demandé sous « parent ».</summary>
        public static void Build(int lootId, Transform parent, Material baseMaterial, Material glowMaterial)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);

            _base = baseMaterial;
            _glow = glowMaterial != null ? glowMaterial : baseMaterial;
            _block ??= new MaterialPropertyBlock();
            var def = LootCatalog.Get(lootId);
            var c = def.color;
            var t = parent;

            switch (def.shape)
            {
                case LootShape.Chandelier:
                    Cyl(t, 0f, 0.02f, 0f, 0.22f, 0.02f, c);
                    Cyl(t, 0f, 0.2f, 0f, 0.04f, 0.18f, c);
                    Cube(t, 0f, 0.36f, 0f, 0.34f, 0.025f, 0.025f, c);
                    foreach (var x in new[] { -0.15f, 0f, 0.15f })
                    {
                        float y = x == 0f ? 0.42f : 0.39f;
                        Cyl(t, x, y, 0f, 0.05f, 0.03f, c);
                        Cyl(t, x, y + 0.07f, 0f, 0.035f, 0.05f, White);
                        Sphere(t, x, y + 0.13f, 0f, 0.025f, 0.04f, 0.025f, new Color(1f, 0.7f, 0.3f), true);
                    }
                    break;

                case LootShape.Montre:
                    Cyl(t, 0f, 0.012f, 0f, 0.13f, 0.012f, c);
                    Cyl(t, 0f, 0.026f, 0f, 0.11f, 0.003f, White);
                    Cube(t, 0f, 0.03f, 0.02f, 0.004f, 0.002f, 0.04f, Dark);
                    Cube(t, 0.015f, 0.03f, 0f, 0.03f, 0.002f, 0.004f, Dark);
                    Cyl(t, 0f, 0.012f, 0.075f, 0.025f, 0.012f, c);
                    for (int i = 0; i < 4; i++) Cube(t, 0.02f * i, 0.008f, 0.1f + 0.02f * i, 0.012f, 0.008f, 0.012f, c);
                    break;

                case LootShape.Vase:
                    Cyl(t, 0f, 0.02f, 0f, 0.14f, 0.02f, White);
                    Sphere(t, 0f, 0.2f, 0f, 0.28f, 0.32f, 0.28f, c);
                    Cyl(t, 0f, 0.2f, 0f, 0.285f, 0.02f, White);
                    Cyl(t, 0f, 0.4f, 0f, 0.1f, 0.08f, c);
                    Cyl(t, 0f, 0.49f, 0f, 0.15f, 0.015f, White);
                    break;

                case LootShape.Tableau:
                    Cube(t, 0f, 0.3f, 0f, 0.8f, 0.6f, 0.06f, Gold);
                    Cube(t, 0f, 0.3f, 0.005f, 0.68f, 0.48f, 0.062f, c);
                    Sphere(t, 0.1f, 0.33f, 0.035f, 0.22f, 0.22f, 0.02f, new Color(0.85f, 0.75f, 0.55f));
                    Cube(t, 0f, 0.18f, 0.036f, 0.6f, 0.12f, 0.01f, new Color(0.15f, 0.3f, 0.15f));
                    break;

                case LootShape.BoiteBijoux:
                    Cube(t, 0f, 0.06f, 0f, 0.28f, 0.12f, 0.2f, c);
                    Cube(t, 0f, 0.14f, 0f, 0.29f, 0.04f, 0.21f, c * 0.7f);
                    Cube(t, 0f, 0.09f, 0.105f, 0.04f, 0.05f, 0.01f, Gold);
                    Sphere(t, 0f, 0.17f, 0f, 0.05f, 0.05f, 0.05f, new Color(0.9f, 0.1f, 0.2f), true);
                    break;

                case LootShape.Statuette:
                    Cube(t, 0f, 0.03f, 0f, 0.2f, 0.06f, 0.2f, Dark);
                    Capsule(t, 0f, 0.22f, 0f, 0.12f, 0.15f, 0.1f, c);
                    Sphere(t, 0f, 0.42f, 0f, 0.09f, 0.09f, 0.09f, c);
                    Cube(t, 0.08f, 0.32f, 0f, 0.03f, 0.14f, 0.03f, c, new Vector3(0f, 0f, -40f));
                    break;

                case LootShape.Telephone:
                    Cube(t, 0f, 0.05f, 0f, 0.26f, 0.1f, 0.22f, c);
                    Cyl(t, 0f, 0.07f, 0.112f, 0.13f, 0.005f, White, new Vector3(90f, 0f, 0f));
                    Cube(t, 0f, 0.15f, 0f, 0.05f, 0.04f, 0.26f, c);
                    Sphere(t, 0f, 0.15f, 0.12f, 0.08f, 0.06f, 0.08f, c);
                    Sphere(t, 0f, 0.15f, -0.12f, 0.08f, 0.06f, 0.08f, c);
                    break;

                case LootShape.Gramophone:
                    Cube(t, 0f, 0.07f, 0f, 0.32f, 0.14f, 0.32f, Wood);
                    Cyl(t, 0f, 0.145f, 0f, 0.28f, 0.005f, Dark);
                    Cube(t, 0.1f, 0.2f, -0.08f, 0.02f, 0.1f, 0.02f, Gold);
                    for (int i = 0; i < 4; i++)
                        Cyl(t, 0.1f, 0.27f + i * 0.08f, -0.1f - i * 0.03f, 0.06f + i * 0.08f, 0.04f, Gold, new Vector3(-20f, 0f, 0f));
                    break;

                case LootShape.Cuivre:
                    for (int i = 0; i < 3; i++)
                        Cyl(t, 0f, 0.035f + (i == 2 ? 0.06f : 0f), -0.07f + i * 0.07f - (i == 2 ? 0.035f : 0f), 0.06f, 0.3f, c, new Vector3(0f, 0f, 90f));
                    break;

                case LootShape.Bois:
                    for (int i = 0; i < 3; i++)
                        Cube(t, 0f, 0.025f + i * 0.05f, (i - 1) * 0.02f, 0.8f, 0.05f, 0.12f, i % 2 == 0 ? c : c * 1.2f);
                    break;

                case LootShape.Tissu:
                    Cyl(t, 0f, 0.09f, 0f, 0.18f, 0.3f, c, new Vector3(0f, 0f, 90f));
                    foreach (var x in new[] { -0.3f, 0.3f })
                        Cyl(t, x, 0.09f, 0f, 0.12f, 0.005f, c * 1.4f, new Vector3(0f, 0f, 90f));
                    break;

                case LootShape.Verre:
                    for (int i = 0; i < 3; i++)
                        Cube(t, 0f, 0.2f, -0.03f + i * 0.03f, 0.42f, 0.38f, 0.012f, c, new Vector3(-8f, 0f, 0f));
                    break;

                case LootShape.BoiteMusique:
                    Cube(t, 0f, 0.08f, 0f, 0.26f, 0.16f, 0.18f, c);
                    Cube(t, 0f, 0.24f, -0.1f, 0.26f, 0.18f, 0.015f, c * 0.8f, new Vector3(-15f, 0f, 0f));
                    Cyl(t, 0f, 0.165f, 0f, 0.06f, 0.005f, Gold);
                    Capsule(t, 0f, 0.21f, 0f, 0.035f, 0.04f, 0.035f, White);
                    Sphere(t, 0f, 0.26f, 0f, 0.03f, 0.03f, 0.03f, White);
                    Sphere(t, 0f, 0.23f, 0f, 0.09f, 0.09f, 0.09f, new Color(0.7f, 0.4f, 1f), true);
                    break;

                case LootShape.OeilBocal:
                    Cyl(t, 0f, 0.13f, 0f, 0.2f, 0.11f, new Color(0.3f, 0.9f, 0.4f), true, null);
                    Cyl(t, 0f, 0.15f, 0f, 0.22f, 0.15f, Glass);
                    Cyl(t, 0f, 0.31f, 0f, 0.23f, 0.02f, Dark);
                    Sphere(t, 0f, 0.15f, 0f, 0.12f, 0.12f, 0.12f, White);
                    Sphere(t, 0f, 0.15f, 0.055f, 0.05f, 0.05f, 0.02f, Dark);
                    break;

                case LootShape.Poupee:
                    Capsule(t, 0f, 0.14f, 0f, 0.14f, 0.13f, 0.1f, new Color(0.55f, 0.1f, 0.25f));
                    Sphere(t, 0f, 0.33f, 0f, 0.13f, 0.13f, 0.13f, c);
                    Sphere(t, 0f, 0.36f, -0.015f, 0.14f, 0.1f, 0.13f, new Color(0.25f, 0.12f, 0.05f));
                    foreach (var x in new[] { -0.03f, 0.03f })
                        Sphere(t, x, 0.34f, 0.06f, 0.025f, 0.025f, 0.01f, Dark);
                    foreach (var x in new[] { -0.08f, 0.08f })
                        Cube(t, x, 0.18f, 0f, 0.025f, 0.12f, 0.025f, c, new Vector3(0f, 0f, x * 200f));
                    break;

                case LootShape.Horloge:
                    Cube(t, 0f, 0.28f, 0f, 0.3f, 0.56f, 0.18f, c);
                    Cyl(t, 0f, 0.43f, 0.092f, 0.22f, 0.006f, White, new Vector3(90f, 0f, 0f));
                    Cube(t, 0f, 0.2f, 0.092f, 0.04f, 0.14f, 0.01f, Gold);
                    Sphere(t, 0f, 0.12f, 0.095f, 0.06f, 0.06f, 0.015f, new Color(1f, 0.6f, 0.2f), true);
                    break;

                case LootShape.Masque:
                    Sphere(t, 0f, 0.17f, 0f, 0.25f, 0.32f, 0.08f, c);
                    foreach (var x in new[] { -0.055f, 0.055f })
                    {
                        Sphere(t, x, 0.21f, 0.035f, 0.06f, 0.035f, 0.02f, Dark);
                        Cube(t, x, 0.12f, 0.038f, 0.012f, 0.1f, 0.01f, new Color(0.3f, 0.6f, 1f), true);
                    }
                    Cube(t, 0f, 0.08f, 0.035f, 0.08f, 0.012f, 0.01f, Dark);
                    break;

                case LootShape.Crane:
                    Sphere(t, 0f, 0.15f, 0f, 0.22f, 0.2f, 0.24f, c);
                    Cube(t, 0f, 0.04f, 0.06f, 0.15f, 0.06f, 0.12f, c);
                    foreach (var x in new[] { -0.05f, 0.05f })
                        Sphere(t, x, 0.16f, 0.1f, 0.06f, 0.06f, 0.04f, Dark);
                    Sphere(t, 0f, 0.11f, 0.115f, 0.03f, 0.03f, 0.02f, Dark);
                    break;

                case LootShape.Lanterne:
                    Cube(t, 0f, 0.015f, 0f, 0.2f, 0.03f, 0.2f, Dark);
                    Cube(t, 0f, 0.155f, 0f, 0.16f, 0.25f, 0.16f, Glass);
                    Sphere(t, 0f, 0.155f, 0f, 0.1f, 0.14f, 0.1f, c, true);
                    Cube(t, 0f, 0.29f, 0f, 0.2f, 0.03f, 0.2f, Dark);
                    Cube(t, 0f, 0.36f, 0f, 0.1f, 0.1f, 0.015f, Dark);
                    break;

                case LootShape.Bouteille:
                    Cyl(t, 0f, 0.12f, 0f, 0.09f, 0.12f, c);
                    Sphere(t, 0f, 0.24f, 0f, 0.09f, 0.06f, 0.09f, c);
                    Cyl(t, 0f, 0.3f, 0f, 0.035f, 0.05f, c);
                    Cyl(t, 0f, 0.35f, 0f, 0.04f, 0.015f, Gold);
                    Cyl(t, 0f, 0.12f, 0f, 0.092f, 0.05f, new Color(0.9f, 0.85f, 0.7f));
                    break;

                case LootShape.Cloche:
                    Cyl(t, 0f, 0.01f, 0f, 0.4f, 0.01f, c);
                    Sphere(t, 0f, 0.02f, 0f, 0.34f, 0.5f, 0.34f, c);
                    Sphere(t, 0f, 0.27f, 0f, 0.06f, 0.05f, 0.06f, c);
                    break;

                case LootShape.Argenterie:
                    Cube(t, 0f, 0.04f, 0f, 0.34f, 0.08f, 0.24f, Wood);
                    for (int i = 0; i < 5; i++)
                        Cube(t, -0.12f + i * 0.06f, 0.085f, 0f, 0.02f, 0.01f, 0.2f, c);
                    break;

                case LootShape.Porcelaine:
                    for (int i = 0; i < 4; i++)
                        Cyl(t, 0f, 0.01f + i * 0.025f, 0f, 0.3f - i * 0.01f, 0.01f, c);
                    Cyl(t, 0.05f, 0.15f, 0.05f, 0.1f, 0.04f, c);
                    Cyl(t, -0.05f, 0.15f, -0.04f, 0.1f, 0.04f, new Color(0.2f, 0.3f, 0.7f));
                    break;

                case LootShape.Cle:
                    Cyl(t, -0.05f, 0.01f, 0f, 0.06f, 0.008f, c);
                    Cube(t, 0.02f, 0.01f, 0f, 0.1f, 0.015f, 0.015f, c);
                    Cube(t, 0.06f, 0.01f, 0.015f, 0.015f, 0.015f, 0.025f, c);
                    Sphere(t, -0.05f, 0.03f, 0f, 0.04f, 0.04f, 0.04f, c, true);
                    break;

                case LootShape.Fusible:
                    // Gros fusible à cartouche, avec un filament bleu lumineux.
                    Cyl(t, 0f, 0.15f, 0f, 0.1f, 0.1f, Glass);
                    Cyl(t, 0f, 0.03f, 0f, 0.12f, 0.03f, Gold);
                    Cyl(t, 0f, 0.27f, 0f, 0.12f, 0.03f, Gold);
                    Cyl(t, 0f, 0.15f, 0f, 0.035f, 0.1f, c, true, null);
                    break;

                case LootShape.CleLingerie:
                    // Grosse clé ancienne rouge, avec une étiquette « LINGERIE ».
                    Cyl(t, -0.07f, 0.012f, 0f, 0.08f, 0.01f, c);
                    Cube(t, 0.03f, 0.012f, 0f, 0.15f, 0.02f, 0.02f, c);
                    Cube(t, 0.09f, 0.012f, 0.02f, 0.02f, 0.02f, 0.035f, c);
                    Cube(t, -0.07f, 0.01f, 0.06f, 0.08f, 0.005f, 0.05f, White);
                    Sphere(t, -0.07f, 0.04f, 0f, 0.05f, 0.05f, 0.05f, c, true);
                    break;

                case LootShape.LampeTorche:
                    // Lampe torche couchée : corps noir, tête évasée, vitre qui brille, bouton rouge.
                    Cyl(t, -0.03f, 0.03f, 0f, 0.05f, 0.08f, c, new Vector3(0f, 0f, 90f));
                    Cyl(t, 0.075f, 0.035f, 0f, 0.07f, 0.03f, c * 1.3f, new Vector3(0f, 0f, 90f));
                    Cyl(t, 0.107f, 0.035f, 0f, 0.06f, 0.003f, new Color(1f, 0.95f, 0.8f), true, new Vector3(0f, 0f, 90f));
                    Cube(t, 0.0f, 0.057f, 0f, 0.02f, 0.008f, 0.015f, new Color(0.8f, 0.1f, 0.1f));
                    for (int i = 0; i < 4; i++)
                        Cyl(t, -0.09f + i * 0.025f, 0.03f, 0f, 0.053f, 0.004f, c * 0.6f, new Vector3(0f, 0f, 90f));
                    break;

                case LootShape.PiedDeBiche:
                    // Pied de biche couché : barre rouge, crochet au bout, griffe en acier de l'autre côté.
                    Cube(t, 0f, 0.015f, 0f, 0.6f, 0.025f, 0.025f, c);
                    Cube(t, 0.32f, 0.03f, 0.02f, 0.07f, 0.025f, 0.025f, c, false, new Vector3(0f, -35f, 40f));
                    Cube(t, 0.35f, 0.06f, 0.055f, 0.06f, 0.025f, 0.025f, new Color(0.55f, 0.56f, 0.58f), false, new Vector3(0f, -80f, 60f));
                    Cube(t, -0.32f, 0.02f, 0f, 0.06f, 0.012f, 0.035f, new Color(0.55f, 0.56f, 0.58f), false, new Vector3(0f, 0f, 12f));
                    break;

                case LootShape.Lingot:
                    // Lingot : deux étages pour le flanc incliné, un poinçon sur le dessus.
                    Cube(t, 0f, 0.025f, 0f, 0.26f, 0.05f, 0.11f, c);
                    Cube(t, 0f, 0.065f, 0f, 0.235f, 0.035f, 0.085f, c * 1.1f);
                    Cube(t, 0f, 0.083f, 0f, 0.1f, 0.002f, 0.035f, c * 0.6f);
                    break;

                case LootShape.Carte:
                    Cube(t, 0f, 0.006f, 0f, 0.3f, 0.012f, 0.22f, c);
                    Cube(t, 0f, 0.0125f, 0f, 0.29f, 0.002f, 0.004f, c * 0.8f);
                    Cube(t, 0.06f, 0.014f, 0.03f, 0.07f, 0.003f, 0.012f, new Color(0.8f, 0.1f, 0.1f), false, new Vector3(0f, 45f, 0f));
                    Cube(t, 0.06f, 0.014f, 0.03f, 0.07f, 0.003f, 0.012f, new Color(0.8f, 0.1f, 0.1f), false, new Vector3(0f, -45f, 0f));
                    Cube(t, -0.07f, 0.013f, -0.04f, 0.1f, 0.002f, 0.008f, new Color(0.4f, 0.3f, 0.2f));
                    break;
            }
        }

        static void Cube(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, bool glow = false, Vector3? euler = null) =>
            Part(PrimitiveType.Cube, p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, glow, euler);

        static void Cube(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, Vector3 euler) =>
            Part(PrimitiveType.Cube, p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, false, euler);

        static void Sphere(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, bool glow = false) =>
            Part(PrimitiveType.Sphere, p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, glow, null);

        static void Capsule(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c) =>
            Part(PrimitiveType.Capsule, p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, false, null);

        /// <summary>Cylindre : diamètre d, demi-hauteur h (comme l'échelle Unity d'un cylindre).</summary>
        static void Cyl(Transform p, float x, float y, float z, float d, float h, Color c, Vector3? euler = null) =>
            Part(PrimitiveType.Cylinder, p, new Vector3(x, y, z), new Vector3(d, h, d), c, false, euler);

        static void Cyl(Transform p, float x, float y, float z, float d, float h, Color c, bool glow, Vector3? euler) =>
            Part(PrimitiveType.Cylinder, p, new Vector3(x, y, z), new Vector3(d, h, d), c, glow, euler);

        static void Part(PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color, bool glow, Vector3? euler)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = glow ? _glow : _base;
            _block.Clear();
            _block.SetColor("_BaseColor", color);
            if (glow) _block.SetColor("_EmissionColor", color * 2.5f);
            r.SetPropertyBlock(_block);
        }
    }
}
