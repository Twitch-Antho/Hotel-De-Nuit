using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>Décor de théâtre (Levels 8 à 10) : lustre, loges d'avant-scène, potelets, marionnettes, herses...</summary>
        static partial class Kit
        {
            /// <summary>Potelets de laiton reliés par une corde de velours. Sans collider.</summary>
            internal static void Stanchions(Transform p, Vector3 a, Vector3 b, int posts)
            {
                for (int i = 0; i < posts; i++)
                {
                    var at = Vector3.Lerp(a, b, i / (posts - 1f));
                    Box("Pied de potelet", p, at + new Vector3(0f, 0.015f, 0f), new Vector3(0.28f, 0.015f, 0.28f), _brass, false, null, PrimitiveType.Cylinder);
                    Tube(p, "Potelet", at, at + Vector3.up * 0.95f, 0.045f, _brass);
                    Box("Boule", p, at + Vector3.up * 0.98f, Vector3.one * 0.085f, _brass, false, null, PrimitiveType.Sphere);
                    if (i > 0) Sag(p, "Corde de velours", Vector3.Lerp(a, b, (i - 1) / (posts - 1f)) + Vector3.up * 0.88f, at + Vector3.up * 0.88f, 0.2f, 0.045f, _velvet, 6);
                }
            }

            /// <summary>Grand lustre de théâtre : trois couronnes, pampilles, ampoules (éteintes ou non). « top » = point d'accroche.</summary>
            internal static void GreatChandelier(Transform p, Vector3 top, float drop, float radius, bool lit)
            {
                var r = Pivot(p, "Grand lustre", top, 0f);
                var crystal = GetMaterial("KitCristal", new Color(0.75f, 0.78f, 0.8f), 0.95f);
                Tube(r, "Chaîne", Vector3.zero, new Vector3(0f, -drop, 0f), 0.07f, _gold);
                for (int c = 0; c < 3; c++)
                {
                    float rad = radius * (1f - c * 0.3f), y = -drop + c * radius * 0.36f;
                    int n = 16 - c * 4;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                        var at = new Vector3(Mathf.Cos(a) * rad, y, Mathf.Sin(a) * rad);
                        Tube(r, "Couronne", at, new Vector3(Mathf.Cos(b) * rad, y, Mathf.Sin(b) * rad), 0.06f, _gold);
                        Tube(r, "Bougeoir", at, at + Vector3.up * 0.16f, 0.04f, _gold);
                        Box("Ampoule", r, at + Vector3.up * 0.21f, new Vector3(0.11f, 0.18f, 0.11f), lit ? Glow : crystal, false, null, PrimitiveType.Sphere);
                        Box("Pampille", r, at + Vector3.down * 0.14f, new Vector3(0.05f, 0.2f, 0.05f), crystal, false, new Vector3(0f, a * 57f, 0f));
                        if (i % 4 == 0) Tube(r, "Bras", at, new Vector3(0f, y + radius * 0.3f, 0f), 0.035f, _gold);
                    }
                }
                Box("Boule de cristal", r, new Vector3(0f, -drop - 0.1f, 0f), Vector3.one * radius * 0.3f, crystal, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 12; i++) // les chaînettes de cristal, de la couronne du haut à celle du bas
                {
                    float a = i * Mathf.PI / 6f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Sag(r, "Guirlande de cristal", dir * radius * 0.4f + Vector3.up * (-drop + radius * 0.72f), dir * radius + Vector3.up * -drop, 0.12f, 0.025f, crystal, 4);
                }
            }

            /// <summary>Loge d'avant-scène dans un mur : fond noir, rideaux, balustrade dorée. « at » = milieu du bas.</summary>
            internal static void TheatreBox(Transform p, Vector3 at, float facing, float w, float h, Material gilt, Material velvet)
            {
                var r = Pivot(p, "Loge d'avant-scène", at, facing);
                Box("Ombre", r, new Vector3(0f, h / 2f, 0.02f), new Vector3(w, h, 0.04f), _black, false);
                Box("Balustrade", r, new Vector3(0f, 0.3f, 0.35f), new Vector3(w + 0.2f, 0.6f, 0.1f), gilt, false);
                Box("Plancher", r, new Vector3(0f, -0.04f, 0.2f), new Vector3(w + 0.2f, 0.12f, 0.45f), gilt, false);
                Box("Main courante", r, new Vector3(0f, 0.63f, 0.35f), new Vector3(w + 0.26f, 0.07f, 0.16f), velvet, false);
                Box("Console", r, new Vector3(0f, -0.24f, 0.14f), new Vector3(w * 0.6f, 0.3f, 0.26f), gilt, false);
                foreach (var s in new[] { -1f, 1f })
                {
                    Box("Colonnette", r, new Vector3(s * (w / 2f + 0.06f), h / 2f, 0.18f), new Vector3(0.14f, h / 2f, 0.14f), gilt, false, null, PrimitiveType.Cylinder);
                    Drape(r, new Vector3(s * (w / 2f - 0.22f), 0f, 0.14f), 0f, 0.42f, h, velvet, 0.1f);
                    Box("Dossier de fauteuil", r, new Vector3(s * w * 0.17f, 0.75f, 0.16f), new Vector3(0.42f, 0.6f, 0.06f), velvet, false);
                }
                Box("Fronton", r, new Vector3(0f, h + 0.08f, 0.2f), new Vector3(w + 0.4f, 0.2f, 0.4f), gilt, false);
                for (int i = 0; i < 4; i++) // lambrequin en festons
                    Box("Feston", r, new Vector3(-w / 2f + (i + 0.5f) * w / 4f, h - 0.1f, 0.2f), new Vector3(w / 4f * 1.05f, 0.4f, 0.1f), velvet, false, null, PrimitiveType.Sphere);
            }

            /// <summary>Pilastre cannelé avec base et chapiteau. « at » = milieu du bas, contre le mur.</summary>
            internal static void Pilaster(Transform p, Vector3 at, float facing, float w, float h, Material body, Material gilt)
            {
                var r = Pivot(p, "Pilastre", at, facing);
                Box("Fût", r, new Vector3(0f, h / 2f, 0.06f), new Vector3(w, h, 0.14f), body, false);
                foreach (var x in new[] { -0.3f, 0f, 0.3f }) Box("Cannelure", r, new Vector3(x * w, h / 2f, 0.135f), new Vector3(w * 0.1f, h * 0.84f, 0.02f), gilt, false);
                Box("Base", r, new Vector3(0f, 0.15f, 0.08f), new Vector3(w + 0.14f, 0.3f, 0.22f), gilt, false);
                Box("Chapiteau", r, new Vector3(0f, h - 0.18f, 0.1f), new Vector3(w + 0.16f, 0.36f, 0.26f), gilt, false);
                foreach (var x in new[] { -1f, 1f }) Box("Volute", r, new Vector3(x * (w / 2f), h - 0.24f, 0.22f), new Vector3(0.2f, 0.06f, 0.2f), gilt, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            }

            /// <summary>Applique de salle : bras de laiton et trois petites bougies électriques (la lumière est ailleurs).</summary>
            internal static void Sconce(Transform p, Vector3 at, float facing, float size, Material gilt)
            {
                var r = Pivot(p, "Applique dorée", at, facing);
                Box("Platine", r, Vector3.zero, new Vector3(0.22f, 0.5f, 0.06f) * size, gilt, false);
                for (int i = -1; i <= 1; i++)
                {
                    var end = new Vector3(i * 0.26f, 0.06f + (i == 0 ? 0.1f : 0f), 0.24f) * size;
                    Tube(r, "Bras", new Vector3(0f, -0.1f, 0.02f) * size, end, 0.035f * size, gilt);
                    Tube(r, "Bougie", end, end + Vector3.up * 0.14f * size, 0.045f * size, Porcelain);
                    Box("Ampoule", r, end + Vector3.up * 0.19f * size, new Vector3(0.05f, 0.1f, 0.05f) * size, Glow, false, null, PrimitiveType.Sphere);
                }
            }

            /// <summary>Marionnette à fils qui pend d'une poutre.</summary>
            internal static void Puppet(Transform p, Vector3 hook, float drop, float yaw, Material cloth, int seed)
            {
                var r = Pivot(p, "Marionnette", hook, yaw);
                var rng = new System.Random(seed);
                float R() => (float)rng.NextDouble() * 24f - 12f;
                foreach (var a in new[] { 45f, -45f }) Box("Croisillon", r, Vector3.zero, new Vector3(0.36f, 0.025f, 0.04f), _wood, false, new Vector3(0f, a, 0f));
                var b = Pivot(r, "Pantin", new Vector3(0f, -drop, 0f), 0f);
                b.localRotation = Quaternion.Euler(R() * 0.5f, 0f, R());
                foreach (var x in new[] { -0.12f, 0.12f })
                {
                    Tube(r, "Fil", new Vector3(x, 0f, x), new Vector3(x * 0.6f, -drop + 0.3f, 0f), 0.006f, Ink);
                    Tube(r, "Fil", new Vector3(x, 0f, -x), new Vector3(x * 2f, -drop + 0.02f, 0.1f), 0.006f, Ink);
                    Tube(b, "Bras", new Vector3(x * 0.9f, 0.2f, 0f), new Vector3(x * 2f, 0.02f, 0.1f), 0.045f, cloth);
                    Box("Main", b, new Vector3(x * 2f, 0f, 0.11f), Vector3.one * 0.06f, Porcelain, false, null, PrimitiveType.Sphere);
                    Tube(b, "Jambe", new Vector3(x * 0.5f, -0.1f, 0f), new Vector3(x * 0.7f, -0.42f, 0.02f), 0.05f, cloth);
                    Box("Chausson", b, new Vector3(x * 0.7f, -0.44f, 0.05f), new Vector3(0.06f, 0.05f, 0.13f), Ink, false);
                }
                Box("Corps", b, new Vector3(0f, 0.06f, 0f), new Vector3(0.19f, 0.18f, 0.13f), cloth, false, null, PrimitiveType.Capsule);
                Box("Collerette", b, new Vector3(0f, 0.25f, 0f), new Vector3(0.22f, 0.015f, 0.2f), Paper, false, null, PrimitiveType.Cylinder);
                Box("Tête", b, new Vector3(0f, 0.36f, 0f), new Vector3(0.17f, 0.2f, 0.17f), Porcelain, false, null, PrimitiveType.Sphere);
                foreach (var x in new[] { -0.035f, 0.035f }) Box("Œil", b, new Vector3(x, 0.38f, 0.075f), Vector3.one * 0.026f, Ink, false, null, PrimitiveType.Sphere);
                Box("Bouche", b, new Vector3(0f, 0.31f, 0.078f), new Vector3(0.06f, 0.012f, 0.01f), Red, false);
                Box("Bonnet", b, new Vector3(0f, 0.45f, -0.01f), new Vector3(0.17f, 0.08f, 0.17f), cloth, false, null, PrimitiveType.Sphere);
            }

            /// <summary>Jupe froncée : des plis qui s'évasent de la taille à l'ourlet.</summary>
            internal static void Skirt(Transform p, Vector3 waist, float length, float top, float hem, Material cloth, int folds = 14)
            {
                for (int i = 0; i < folds; i++)
                {
                    var d = Quaternion.Euler(0f, i * 360f / folds, 0f) * Vector3.forward;
                    float r = hem * (i % 2 == 0 ? 1f : 0.86f);
                    Tube(p, "Pli de jupe", waist + d * top, waist + d * r + Vector3.down * length, 2.6f * hem * 2f / folds, cloth);
                }
                Box("Doublure", p, waist + Vector3.down * length * 0.5f, new Vector3((top + hem) * 0.9f, length * 0.5f, (top + hem) * 0.9f), cloth, false, null, PrimitiveType.Cylinder);
                Box("Ceinture", p, waist, new Vector3(top * 2.5f, 0.03f, top * 2.2f), Ink, false, null, PrimitiveType.Cylinder);
            }

            /// <summary>Masque de théâtre accroché (comique ou tragique).</summary>
            internal static void Mask(Transform p, Vector3 at, float facing, Material mat, bool sad, float size = 0.3f)
            {
                var r = Pivot(p, "Masque de théâtre", at, facing);
                Box("Visage", r, Vector3.zero, new Vector3(size * 0.85f, size, size * 0.4f), mat, false, null, PrimitiveType.Sphere);
                foreach (var s in new[] { -1f, 1f })
                {
                    Box("Œil", r, new Vector3(s * size * 0.19f, size * 0.1f, size * 0.175f), new Vector3(size * 0.2f, size * 0.1f, size * 0.06f), Ink, false, new Vector3(0f, 0f, s * (sad ? -20f : 20f)), PrimitiveType.Sphere);
                    Box("Bouche", r, new Vector3(s * size * 0.09f, -size * 0.22f, size * 0.165f), new Vector3(size * 0.22f, size * 0.07f, size * 0.06f), Ink, false, new Vector3(0f, 0f, s * (sad ? -28f : 28f)), PrimitiveType.Sphere);
                    Tube(r, "Ruban", new Vector3(s * size * 0.4f, 0f, 0f), new Vector3(s * size * 0.55f, -size * 0.9f, 0.01f), 0.018f, Red);
                }
            }

            /// <summary>Boîtes de film empilées à plat.</summary>
            internal static void FilmCans(Transform p, Vector3 at, int count, int seed, float diameter = 0.38f)
            {
                var rng = new System.Random(seed);
                var tin = GetMaterial("KitFerBlanc", new Color(0.4f, 0.42f, 0.4f), 0.65f);
                for (int i = 0; i < count; i++)
                {
                    var o = at + new Vector3((float)rng.NextDouble() * 0.03f - 0.015f, 0.025f + i * 0.052f, (float)rng.NextDouble() * 0.03f - 0.015f);
                    Box("Boîte de film", p, o, new Vector3(diameter, 0.024f, diameter), tin, false, null, PrimitiveType.Cylinder);
                    Box("Étiquette", p, o + new Vector3(0f, 0f, -diameter / 2f), new Vector3(0.12f, 0.032f, 0.012f), Paper, false);
                }
            }

            /// <summary>Cage à oiseaux vide. « top » = crochet.</summary>
            internal static void BirdCage(Transform p, Vector3 top, float size, Material mat)
            {
                var r = Pivot(p, "Cage à oiseaux", top, 0f);
                Tube(r, "Chaînette", Vector3.zero, new Vector3(0f, -0.3f, 0f), 0.015f, mat);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * size * 0.45f;
                    Tube(r, "Barreau", d + Vector3.down * (0.3f + size * 1.3f), d + Vector3.down * (0.3f + size * 0.45f), 0.01f, mat);
                    Tube(r, "Dôme", d + Vector3.down * (0.3f + size * 0.45f), new Vector3(0f, -0.3f, 0f), 0.01f, mat);
                }
                Box("Fond", r, new Vector3(0f, -0.3f - size * 1.3f, 0f), new Vector3(size * 0.95f, 0.02f, size * 0.95f), mat, false, null, PrimitiveType.Cylinder);
                Tube(r, "Perchoir", new Vector3(-size * 0.4f, -0.3f - size * 0.9f, 0f), new Vector3(size * 0.4f, -0.3f - size * 0.9f, 0f), 0.02f, _wood);
            }

            /// <summary>Herse de projecteurs : une perche et ses lampes éteintes tournées vers le bas.</summary>
            internal static void LightBatten(Transform p, Vector3 a, Vector3 b, int lamps, float ceiling, Material mat)
            {
                Tube(p, "Perche", a, b, 0.06f, mat);
                for (int i = 0; i < lamps; i++)
                {
                    var at = Vector3.Lerp(a, b, (i + 0.5f) / lamps);
                    Tube(p, "Crochet", at, at + Vector3.down * 0.2f, 0.03f, mat);
                    var r = Pivot(p, "Projecteur", at + Vector3.down * 0.34f, i * 37f % 40f - 20f);
                    Box("Corps", r, Vector3.zero, new Vector3(0.26f, 0.2f, 0.26f), mat, false, new Vector3(i % 2 == 0 ? 35f : -30f, 0f, 0f), PrimitiveType.Cylinder);
                }
                foreach (var t in new[] { 0.1f, 0.5f, 0.9f }) { var at = Vector3.Lerp(a, b, t); Tube(p, "Guinde", at, new Vector3(at.x, ceiling, at.z), 0.02f, Rope); }
            }

            /// <summary>Guirlande de fanions entre deux points.</summary>
            internal static void Bunting(Transform p, Vector3 a, Vector3 b, float drop, int flags, params Material[] cloth)
            {
                Sag(p, "Ficelle", a, b, drop, 0.012f, Rope, 10);
                float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg + 90f;
                for (int i = 0; i < flags; i++)
                {
                    float t = (i + 0.5f) / flags;
                    var at = Vector3.Lerp(a, b, t) + Vector3.down * (drop * 4f * t * (1f - t) + 0.07f);
                    Box("Fanion", p, at, new Vector3(0.13f, 0.13f, 0.006f), cloth[i % cloth.Length], false, new Vector3(0f, yaw, 45f));
                }
            }
        }
    }
}
