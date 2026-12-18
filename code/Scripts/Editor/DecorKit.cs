using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Petits éléments de décor partagés par les Levels 7 à 10 (16/12). Aucun n'a de collider (sauf les caisses) :
        /// ils se posent contre les murs, sur les meubles ou au plafond sans gêner joueurs, monstres ni chariot.
        /// Convention : « facing » = l'axe +z de l'objet sort du mur vers la pièce.
        /// </summary>
        static partial class Kit
        {
            static Material Mat(string n, float r, float g, float b, float s = 0.2f) => GetMaterial(n, new Color(r, g, b), s);
            internal static Material Paper => Mat("KitPapier", 0.8f, 0.73f, 0.56f, 0.08f);
            internal static Material Rope => Mat("KitCorde", 0.55f, 0.45f, 0.28f, 0.1f);
            internal static Material Iron => Mat("KitFonte", 0.2f, 0.2f, 0.2f, 0.45f);
            internal static Material Enamel => Mat("KitEmail", 0.62f, 0.6f, 0.53f, 0.5f);
            internal static Material Ink => Mat("KitEncre", 0.1f, 0.08f, 0.07f, 0.1f);
            internal static Material Red => Mat("KitRouge", 0.5f, 0.07f, 0.05f, 0.35f);
            internal static Material Cork => Mat("KitLiege", 0.5f, 0.34f, 0.2f, 0.05f);
            internal static Material Porcelain => Mat("KitPorcelaine", 0.85f, 0.83f, 0.78f, 0.7f);
            internal static Material Stain => Mat("KitCoulure", 0.17f, 0.13f, 0.09f, 0.3f);
            internal static Material Glow => GetMaterial("KitLueur", new Color(1f, 0.85f, 0.55f), 0.5f, new Color(2.2f, 1.6f, 0.8f));

            /// <summary>Tube entre deux points (tuyau, câble, perche).</summary>
            internal static void Tube(Transform p, string name, Vector3 a, Vector3 b, float diameter, Material mat)
            {
                var go = Box(name, p, (a + b) / 2f, new Vector3(diameter, Vector3.Distance(a, b) / 2f, diameter), mat, false, null, PrimitiveType.Cylinder);
                go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
            }

            /// <summary>Corde ou câble qui pend entre deux points.</summary>
            internal static void Sag(Transform p, string name, Vector3 a, Vector3 b, float drop, float diameter, Material mat, int parts = 8)
            {
                Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * (drop * 4f * t * (1f - t));
                for (int i = 0; i < parts; i++) Tube(p, name, At(i / (float)parts), At((i + 1f) / parts), diameter, mat);
            }

            internal static void Radiator(Transform p, Vector3 at, float facing, float length)
            {
                var r = Pivot(p, "Radiateur en fonte", at, facing);
                int n = Mathf.RoundToInt(length / 0.11f);
                for (int i = 0; i < n; i++)
                    Box("Élément", r, new Vector3((i - (n - 1) / 2f) * 0.11f, 0.42f, 0.1f), new Vector3(0.08f, 0.62f, 0.15f), Enamel, false);
                foreach (var y in new[] { 0.17f, 0.67f }) Tube(r, "Collecteur", new Vector3(-length / 2f, y, 0.1f), new Vector3(length / 2f, y, 0.1f), 0.07f, Enamel);
                Tube(r, "Tuyau", new Vector3(length / 2f + 0.06f, 0f, 0.1f), new Vector3(length / 2f + 0.06f, 0.2f, 0.1f), 0.04f, Iron);
                Box("Robinet", r, new Vector3(length / 2f + 0.06f, 0.24f, 0.1f), new Vector3(0.06f, 0.02f, 0.06f), Red, false, null, PrimitiveType.Cylinder);
            }

            /// <summary>Pendule murale arrêtée (00:45 par défaut).</summary>
            internal static void Clock(Transform p, Vector3 at, float facing, float size = 0.4f, float hour = 0.75f)
            {
                var r = Pivot(p, "Pendule arrêtée", at, facing);
                var flat = new Vector3(90f, 0f, 0f);
                Box("Boîtier", r, Vector3.zero, new Vector3(size, 0.03f, size), _wood, false, flat, PrimitiveType.Cylinder);
                Box("Lunette", r, new Vector3(0f, 0f, 0.012f), new Vector3(size * 0.9f, 0.025f, size * 0.9f), _brass, false, flat, PrimitiveType.Cylinder);
                Box("Cadran", r, new Vector3(0f, 0f, 0.02f), new Vector3(size * 0.82f, 0.022f, size * 0.82f), Porcelain, false, flat, PrimitiveType.Cylinder);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f * Mathf.Deg2Rad;
                    Box("Heure", r, new Vector3(Mathf.Sin(a) * size * 0.35f, Mathf.Cos(a) * size * 0.35f, 0.044f), new Vector3(0.012f, size * 0.07f, 0.002f), Ink, false, new Vector3(0f, 0f, -i * 30f));
                }
                void Hand(float angle, float len, float w)
                {
                    float a = angle * Mathf.Deg2Rad;
                    Box("Aiguille", r, new Vector3(-Mathf.Sin(a) * len / 2f, Mathf.Cos(a) * len / 2f, 0.048f), new Vector3(w, len, 0.003f), Ink, false, new Vector3(0f, 0f, angle));
                }
                Hand(hour / 12f * 360f, size * 0.22f, 0.018f);
                Hand(hour % 1f * 360f, size * 0.33f, 0.011f);
            }

            /// <summary>Affiche bordée d'un filet, avec un titre et une ligne en dessous.</summary>
            internal static void Poster(Transform p, Vector3 at, float facing, float w, float h, string title, string sub, Material back, Color ink, bool frame = false)
            {
                var r = Pivot(p, "Affiche", at, facing);
                if (frame) Box("Cadre", r, new Vector3(0f, 0f, -0.006f), new Vector3(w + 0.1f, h + 0.1f, 0.03f), _wood, false);
                Box("Feuille", r, Vector3.zero, new Vector3(w, h, 0.024f), back, false);
                foreach (var y in new[] { h * 0.46f, -h * 0.46f }) Box("Filet", r, new Vector3(0f, y, 0.013f), new Vector3(w * 0.9f, 0.012f, 0.003f), Ink, false);
                Label3D(r, title, new Vector3(0f, h * 0.18f, 0.018f), 0f, w * 0.0125f, ink);
                if (!string.IsNullOrEmpty(sub)) Label3D(r, sub, new Vector3(0f, -h * 0.3f, 0.018f), 0f, w * 0.008f, ink);
            }

            /// <summary>Panneau de liège : feuilles punaisées de travers.</summary>
            internal static void Board(Transform p, Vector3 at, float facing, float w, float h, int seed, string title = null)
            {
                var r = Pivot(p, "Panneau d'affichage", at, facing);
                var rng = new System.Random(seed);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                Box("Cadre", r, Vector3.zero, new Vector3(w + 0.1f, h + 0.1f, 0.03f), _wood, false);
                Box("Liège", r, new Vector3(0f, 0f, 0.01f), new Vector3(w, h, 0.03f), Cork, false);
                int n = Mathf.RoundToInt(w * 4f);
                for (int i = 0; i < n; i++)
                {
                    float x = -w / 2f + (i + 0.5f) * w / n, y = (i % 2 == 0 ? 1f : -1f) * h * 0.2f + R(-0.04f, 0.04f), a = R(-7f, 7f);
                    float pw = Mathf.Min(0.2f, w / n * 0.95f), ph = Mathf.Min(0.28f, h * 0.42f);
                    Box("Note", r, new Vector3(x, y, 0.028f + i % 3 * 0.001f), new Vector3(pw, ph, 0.003f), Paper, false, new Vector3(0f, 0f, a));
                    for (int k = 0; k < 4; k++)
                        Box("Ligne", r, new Vector3(x, y + ph * (0.2f - k * 0.14f), 0.032f), new Vector3(pw * R(0.45f, 0.75f), 0.005f, 0.001f), Ink, false, new Vector3(0f, 0f, a));
                    Box("Punaise", r, new Vector3(x, y + ph * 0.42f, 0.035f), Vector3.one * 0.018f, Red, false, null, PrimitiveType.Sphere);
                }
                if (title != null) Label3D(r, title, new Vector3(0f, h / 2f + 0.13f, 0.02f), 0f, 0.008f, new Color(0.85f, 0.75f, 0.45f));
            }

            internal static void CoatStand(Transform p, Vector3 at, params Material[] coats)
            {
                var r = Pivot(p, "Portemanteau", at, 20f);
                Box("Pied", r, new Vector3(0f, 0.03f, 0f), new Vector3(0.42f, 0.03f, 0.42f), _wood, false, null, PrimitiveType.Cylinder);
                Tube(r, "Mât", Vector3.zero, new Vector3(0f, 1.8f, 0f), 0.045f, _wood);
                Box("Boule", r, new Vector3(0f, 1.82f, 0f), Vector3.one * 0.08f, _brass, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 4; i++)
                {
                    var d = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                    Tube(r, "Patère", new Vector3(0f, 1.66f, 0f), new Vector3(0f, 1.74f, 0f) + d * 0.2f, 0.025f, _brass);
                    if (i >= coats.Length) continue;
                    Box("Manteau", r, new Vector3(0f, 1.22f, 0f) + d * 0.17f, new Vector3(0.34f, 0.85f, 0.14f), coats[i], false, new Vector3(0f, i * 90f, 0f), PrimitiveType.Capsule);
                    Box("Épaules", r, new Vector3(0f, 1.6f, 0f) + d * 0.17f, new Vector3(0.4f, 0.18f, 0.16f), coats[i], false, new Vector3(0f, i * 90f, 0f), PrimitiveType.Sphere);
                }
            }

            internal static void UmbrellaStand(Transform p, Vector3 at)
            {
                Box("Porte-parapluies", p, at + new Vector3(0f, 0.28f, 0f), new Vector3(0.28f, 0.28f, 0.28f), _brass, false, null, PrimitiveType.Cylinder);
                foreach (var (x, z) in new[] { (0.06f, 0.02f), (-0.05f, 0.05f), (0f, -0.07f) })
                {
                    Tube(p, "Parapluie", at + new Vector3(x * 0.5f, 0.2f, z * 0.5f), at + new Vector3(x * 2f, 0.82f, z * 2f), 0.055f, Ink);
                    Tube(p, "Poignée", at + new Vector3(x * 2f, 0.82f, z * 2f), at + new Vector3(x * 2.3f, 0.95f, z * 2.3f), 0.025f, _wood);
                }
            }

            internal static void Basket(Transform p, Vector3 at, int seed)
            {
                var rng = new System.Random(seed);
                Box("Corbeille à papier", p, at + new Vector3(0f, 0.17f, 0f), new Vector3(0.28f, 0.17f, 0.28f), Iron, false, null, PrimitiveType.Cylinder);
                for (int i = 0; i < 7; i++)
                {
                    var o = i < 3 ? new Vector3((i - 1) * 0.08f, 0.35f, i % 2 * 0.07f - 0.03f)
                        : new Vector3(Mathf.Lerp(-0.5f, 0.5f, (float)rng.NextDouble()), 0.035f, Mathf.Lerp(-0.4f, 0.4f, (float)rng.NextDouble()));
                    Box("Papier froissé", p, at + o, Vector3.one * 0.085f, Paper, false, new Vector3(i * 40f, i * 70f, 20f));
                }
            }

            internal static void Books(Transform p, Vector3 at, int count, int seed, float yaw = 0f)
            {
                var rng = new System.Random(seed);
                var r = Pivot(p, "Pile de livres", at, yaw);
                float y = 0f;
                for (int i = 0; i < count; i++)
                {
                    float h = Mathf.Lerp(0.03f, 0.06f, (float)rng.NextDouble()), a = Mathf.Lerp(-14f, 14f, (float)rng.NextDouble());
                    Box("Livre", r, new Vector3(0f, y + h / 2f, 0f), new Vector3(0.2f, h, 0.28f), _palette[rng.Next(_palette.Length)], false, new Vector3(0f, a, 0f));
                    Box("Tranche", r, new Vector3(0f, y + h / 2f, 0f), new Vector3(0.202f, h * 0.7f, 0.262f), Paper, false, new Vector3(0f, a, 0f));
                    y += h;
                }
            }

            internal static void Papers(Transform p, Vector3 at, int sheets, int seed)
            {
                var rng = new System.Random(seed);
                for (int i = 0; i < sheets; i++)
                    Box("Feuillet", p, at + new Vector3(0f, 0.004f + i * 0.007f, 0f), new Vector3(0.21f, 0.006f, 0.29f), Paper, false, new Vector3(0f, Mathf.Lerp(-16f, 16f, (float)rng.NextDouble()), 0f));
            }

            internal static void Cup(Transform p, Vector3 at)
            {
                Box("Soucoupe", p, at + new Vector3(0f, 0.006f, 0f), new Vector3(0.14f, 0.006f, 0.14f), Porcelain, false, null, PrimitiveType.Cylinder);
                Box("Tasse", p, at + new Vector3(0f, 0.045f, 0f), new Vector3(0.08f, 0.035f, 0.08f), Porcelain, false, null, PrimitiveType.Cylinder);
                Box("Café froid", p, at + new Vector3(0f, 0.079f, 0f), new Vector3(0.068f, 0.003f, 0.068f), Ink, false, null, PrimitiveType.Cylinder);
            }

            internal static void Inkwell(Transform p, Vector3 at)
            {
                Box("Encrier", p, at + new Vector3(0f, 0.03f, 0f), new Vector3(0.07f, 0.06f, 0.07f), Ink, false);
                Box("Bouchon", p, at + new Vector3(0f, 0.068f, 0f), new Vector3(0.04f, 0.01f, 0.04f), _brass, false, null, PrimitiveType.Cylinder);
                Tube(p, "Porte-plume", at + new Vector3(0.08f, 0.01f, -0.06f), at + new Vector3(0.12f, 0.015f, 0.1f), 0.01f, _wood);
            }

            /// <summary>Ventilateur de plafond arrêté (y = plafond).</summary>
            internal static void CeilingFan(Transform p, Vector3 ceiling, float yaw)
            {
                var r = Pivot(p, "Ventilateur de plafond", ceiling, yaw);
                Tube(r, "Tige", Vector3.zero, new Vector3(0f, -0.34f, 0f), 0.03f, _brass);
                Box("Moteur", r, new Vector3(0f, -0.38f, 0f), new Vector3(0.22f, 0.06f, 0.22f), _brass, false, null, PrimitiveType.Cylinder);
                for (int i = 0; i < 4; i++)
                    Box("Pale", r, new Vector3(0f, -0.38f, 0f) + Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0f, 0.5f), new Vector3(0.15f, 0.012f, 0.75f), _wood, false, new Vector3(0f, i * 90f, 7f));
            }

            /// <summary>Rideau : une rangée de plis arrondis. « at » = milieu du bas.</summary>
            internal static void Drape(Transform p, Vector3 at, float facing, float w, float h, Material mat, float fold = 0.2f)
            {
                var r = Pivot(p, "Rideau", at, facing);
                int n = Mathf.Max(2, Mathf.RoundToInt(w / fold));
                for (int i = 0; i < n; i++)
                    Box("Pli", r, new Vector3(-w / 2f + (i + 0.5f) * w / n, h / 2f, i % 2 * 0.03f), new Vector3(w / n * 1.25f, h / 2f, Mathf.Min(0.14f, fold)), mat, false, null, PrimitiveType.Cylinder);
            }

            /// <summary>Fenêtre sur la nuit : vitre sombre, croisillons, rideaux à moitié tirés. « at » = centre de la vitre.</summary>
            internal static void NightWindow(Transform p, Vector3 at, float facing, float w, float h, Material drape)
            {
                var r = Pivot(p, "Fenêtre (nuit)", at, facing);
                var night = GetMaterial("KitVitreNuit", new Color(0.02f, 0.035f, 0.07f), 0.95f, new Color(0.012f, 0.024f, 0.055f));
                Box("Cadre", r, Vector3.zero, new Vector3(w + 0.16f, h + 0.16f, 0.06f), _wood, false);
                Box("Vitre", r, new Vector3(0f, 0f, 0.012f), new Vector3(w, h, 0.05f), night, false);
                Box("Croisillon", r, new Vector3(0f, 0f, 0.035f), new Vector3(0.05f, h, 0.03f), _wood, false);
                foreach (var y in new[] { -h / 6f, h / 6f }) Box("Croisillon", r, new Vector3(0f, y, 0.035f), new Vector3(w, 0.04f, 0.03f), _wood, false);
                Box("Appui", r, new Vector3(0f, -h / 2f - 0.1f, 0.07f), new Vector3(w + 0.3f, 0.05f, 0.2f), _wood, false);
                Tube(r, "Tringle", new Vector3(-w / 2f - 0.4f, h / 2f + 0.2f, 0.14f), new Vector3(w / 2f + 0.4f, h / 2f + 0.2f, 0.14f), 0.035f, _brass);
                foreach (var s in new[] { -1f, 1f }) Drape(r, new Vector3(s * (w / 2f + 0.12f), -h / 2f - 0.35f, 0.14f), 0f, 0.5f, h + 0.5f, drape, 0.12f);
            }

            internal static void Crate(Transform p, Vector3 at, float yaw, Vector3 size, Material wood, string label = null, bool solid = true)
            {
                var r = Pivot(p, "Caisse", at, yaw);
                Box("Corps", r, new Vector3(0f, size.y / 2f, 0f), size * 0.97f, wood, solid);
                foreach (var y in new[] { 0.05f, size.y - 0.05f })
                foreach (var s in new[] { -1f, 1f })
                    Box("Latte", r, new Vector3(0f, y, s * size.z / 2f), new Vector3(size.x, 0.09f, 0.03f), _wood, false);
                foreach (var x in new[] { -1f, 1f })
                foreach (var s in new[] { -1f, 1f })
                    Box("Montant", r, new Vector3(x * (size.x / 2f - 0.04f), size.y / 2f, s * size.z / 2f), new Vector3(0.09f, size.y, 0.035f), _wood, false);
                if (label != null) Label3D(r, label, new Vector3(0f, size.y / 2f, size.z / 2f + 0.02f), 0f, 0.006f, new Color(0.12f, 0.08f, 0.05f));
            }

            internal static void RopeCoil(Transform p, Vector3 at, float radius = 0.28f)
            {
                for (int k = 0; k < 3; k++)
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 36f * Mathf.Deg2Rad, b = (i + 1) * 36f * Mathf.Deg2Rad, r = radius - k * 0.025f, y = 0.025f + k * 0.045f;
                        Tube(p, "Cordage lové", at + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), at + new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r), 0.05f, Rope);
                    }
            }

            /// <summary>Échelle appuyée contre un mur.</summary>
            internal static void LadderLeaning(Transform p, Vector3 at, float facing, float height, Material wood)
            {
                var r = Pivot(p, "Échelle", at, facing);
                Vector3 top = new(0f, height, 0.05f), foot = new(0f, 0f, 0.45f);
                foreach (var x in new[] { -0.22f, 0.22f }) Tube(r, "Montant", foot + Vector3.right * x, top + Vector3.right * x, 0.05f, wood);
                for (float t = 0.08f; t < 1f; t += 0.3f / height)
                    Tube(r, "Barreau", Vector3.Lerp(foot, top, t) + Vector3.left * 0.22f, Vector3.Lerp(foot, top, t) + Vector3.right * 0.22f, 0.032f, wood);
            }

            /// <summary>Coulures d'humidité sous le plafond, le long d'un mur (de a à b, « facing » vers la pièce).</summary>
            internal static void Stains(Transform p, Vector3 a, Vector3 b, float facing, float top, int count, int seed)
            {
                var rng = new System.Random(seed);
                for (int i = 0; i < count; i++)
                {
                    float h = Mathf.Lerp(0.2f, 0.9f, (float)rng.NextDouble());
                    var at = Vector3.Lerp(a, b, (float)rng.NextDouble());
                    var r = Pivot(p, "Coulure", new Vector3(at.x, top - h / 2f, at.z), facing);
                    Box("Trace", r, Vector3.zero, new Vector3(Mathf.Lerp(0.03f, 0.1f, (float)rng.NextDouble()), h, 0.004f), Stain, false);
                }
            }

            /// <summary>Deux seaux de sable rouges sous leur plaque.</summary>
            internal static void FireBuckets(Transform p, Vector3 at, float facing)
            {
                var r = Pivot(p, "Seaux d'incendie", at, facing);
                Box("Planche", r, new Vector3(0f, 0.2f, 0.01f), new Vector3(0.7f, 0.3f, 0.03f), _wood, false);
                foreach (var x in new[] { -0.18f, 0.18f })
                {
                    Box("Seau", r, new Vector3(x, 0f, 0.16f), new Vector3(0.24f, 0.13f, 0.24f), Red, false, null, PrimitiveType.Cylinder);
                    Box("Sable", r, new Vector3(x, 0.128f, 0.16f), new Vector3(0.21f, 0.006f, 0.21f), Cork, false, null, PrimitiveType.Cylinder);
                    foreach (var s in new[] { -0.11f, 0.11f }) Tube(r, "Anse", new Vector3(x + s, 0.13f, 0.16f), new Vector3(x, 0.27f, 0.05f), 0.015f, Iron);
                }
                Label3D(r, "INCENDIE", new Vector3(0f, 0.3f, 0.03f), 0f, 0.005f, new Color(0.9f, 0.8f, 0.6f));
            }
        }
    }
}
