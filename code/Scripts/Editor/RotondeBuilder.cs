using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// La Rotonde, arène du Mode duel (plan coté et planche d'ambiance de Claude Design, 18/12) : la salle de bal ronde
        /// du Minuit Palace, fermée en 1957. Ø 22 m, piste de parquet Ø 16 m, galerie à 3,4 m, dôme à 14 m percé d'un oculus.
        /// Angles : 0° = nord (+z), sens horaire. Loin des étages (x = -200), elle ne sert qu'au duel du camion.
        /// </summary>
        internal static class RotondeBuilder
        {
            static readonly Vector3 Origin = new(-200f, 0f, 0f);
            const float R = 11f, Track = 8f, WallH = 7f, Gallery = 3.4f, GalleryR = 10.4f;
            static Material _floor, _tiles, _wall, _gold, _brass, _column, _velvet, _black, _dome, _night, _ghost, _crystal, _chair, _doorWood;

            static Vector3 P(float r, float a, float y = 0f) => new(r * Mathf.Sin(a * Mathf.Deg2Rad), y, r * Mathf.Cos(a * Mathf.Deg2Rad));
            static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

            public static void Build()
            {
                Materials();
                var root = new GameObject("La Rotonde (arène du Mode duel)").transform;
                root.position = Origin;
                var arena = root.gameObject.AddComponent<DuelArena>();
                Shell(root);
                ColumnsAndGallery(root);
                Obstacles(root);
                ClosedDoors(root);
                Medals(root, arena);
                PlayerColors(root, arena);

                var live = Group("Vivant (allumé pendant un duel)", root);
                arena.live = live.gameObject;
                Lights(live, arena);
                Crowd(live, arena);
                arena.starMaterial = GetMaterial("RotondeEtoile", Hex(0xFFD126), 0.3f, Hex(0xFFD126).linear * 3f);
            }

            static void Materials()
            {
                _floor = GetMaterial("RotondeParquet", Color.white, 0.55f);
                ProceduralTextures.Apply(_floor, ProceduralTextures.Parquet(), new Color(0.8f, 0.78f, 0.72f));
                _tiles = GetMaterial("RotondeDamier", Color.white, 0.6f);
                ProceduralTextures.Apply(_tiles, ProceduralTextures.BallroomChecker(), Color.white);
                _wall = GetMaterial("RotondePapierPeint", Color.white, 0.2f);
                ProceduralTextures.Apply(_wall, ProceduralTextures.BallroomWallpaper(), Color.white);
                _gold = GetMaterial("RotondeOr", Hex(0xD9B66A), 0.55f);
                _brass = GetMaterial("RotondeLaiton", Hex(0xB08A3A), 0.7f);
                _column = GetMaterial("RotondeColonne", Hex(0xCFBE9F), 0.35f);
                _velvet = GetMaterial("RotondeVelours", Hex(0x7A1E24), 0.12f);
                _black = GetMaterial("RotondeNoir", Hex(0x1C1712), 0.35f);
                _dome = GetMaterial("RotondeDome", Hex(0x1A2030), 0.1f);
                _night = GetMaterial("RotondeNuit", Hex(0x1A2030), 0f, Hex(0x9FB6D8).linear * 0.35f);
                _crystal = GetMaterial("RotondeCristal", Hex(0xD8F0FF), 0.95f, Hex(0xD8F0FF).linear * 0.25f);
                _chair = GetMaterial("RotondeChaise", new Color(0.16f, 0.09f, 0.06f), 0.4f);
                _doorWood = GetMaterial("RotondePorte", new Color(0.2f, 0.1f, 0.06f), 0.45f);
                _ghost = Level6Builder.Transparent("RotondeFoule", new Color(0.75f, 0.85f, 1f, 0.2f), 0f);
                _ghost.EnableKeyword("_EMISSION");
                _ghost.SetColor("_EmissionColor", Hex(0xBFD8FF).linear * 0.18f);
            }

            // ------------------------------------------------------------------
            // Maillages : anneaux, cylindres, et fusion des petites pièces
            // ------------------------------------------------------------------

            static Mesh Save(string name, Mesh mesh)
            {
                mesh.name = name;
                EnsureFolder(Root, "Meshes");
                string path = Root + "/Meshes/" + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null)
                {
                    AssetDatabase.CreateAsset(mesh, path);
                    return mesh;
                }
                EditorUtility.CopySerialized(mesh, existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }

            static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material mat)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.isStatic = true;
                return go;
            }

            /// <summary>Surface de révolution entre deux cercles (r0,y0) → (r1,y1), de a0 à a1. UV au mètre.</summary>
            static GameObject Band(string id, Transform parent, float r0, float y0, float r1, float y1, float a0, float a1, Material mat, float tile, bool flip, bool flatUv = false)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt((a1 - a0) / 3f));
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                float slant = Mathf.Sqrt((r1 - r0) * (r1 - r0) + (y1 - y0) * (y1 - y0));
                for (int i = 0; i <= n; i++)
                {
                    float a = Mathf.Lerp(a0, a1, i / (float)n);
                    Vector3 p = P(r0, a, y0), q = P(r1, a, y1);
                    v.Add(p);
                    v.Add(q);
                    float arc = a * Mathf.Deg2Rad * Mathf.Max(r0, r1);
                    uv.Add(flatUv ? new Vector2(p.x, p.z) / tile : new Vector2(arc, y0) / tile);
                    uv.Add(flatUv ? new Vector2(q.x, q.z) / tile : new Vector2(arc, y0 + slant) / tile);
                    if (i == n) break;
                    int k = i * 2;
                    t.AddRange(flip ? new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 } : new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                }
                var mesh = new Mesh();
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return MeshObject(id, parent, Save("Rotonde_" + id.Replace(' ', '_'), mesh), mat);
            }

            /// <summary>Fusionne les pièces d'un groupe : un seul objet par matériau.</summary>
            static void Bake(Transform group, string id)
            {
                var filters = group.GetComponentsInChildren<MeshFilter>();
                var baked = new List<(Mesh mesh, Material mat)>();
                foreach (var set in filters.GroupBy(f => f.GetComponent<Renderer>().sharedMaterial))
                {
                    var combine = set.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = group.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
                    var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(combine, true, true);
                    baked.Add((Save($"Rotonde_{id}_{baked.Count}", mesh), set.Key));
                }
                foreach (var f in filters) Object.DestroyImmediate(f.gameObject);
                foreach (var (mesh, mat) in baked) MeshObject(id + " " + mat.name, group, mesh, mat);
            }

            static void Part(Transform p, PrimitiveType type, Vector3 at, Vector3 size, Material mat, Vector3? euler = null) =>
                Box("Pièce", p, at, size, mat, false, euler, type);

            static void Solid(Transform parent, string name, Vector3 at, Vector3 size, float yaw)
            {
                var t = Pivot(parent, name, at, yaw);
                t.gameObject.AddComponent<BoxCollider>().size = size;
                t.gameObject.isStatic = true;
            }

            // ------------------------------------------------------------------
            // La salle
            // ------------------------------------------------------------------

            static void Shell(Transform root)
            {
                var g = Group("Salle", root);
                Band("Parquet", g, 0.001f, 0f, Track, 0f, 0f, 360f, _floor, 2.2f, false, true);
                Band("Dallage", g, Track + 0.25f, 0f, R, 0f, 0f, 360f, _tiles, 1.6f, false, true);
                Band("Filet de laiton", g, Track - 0.06f, 0.006f, Track, 0.006f, 0f, 360f, _brass, 1f, false, true);
                ColliderBox("Sol (collision)", g, new Vector3(0f, -0.25f, 0f), new Vector3(24f, 0.5f, 24f));
                Band("Mur", g, R, 0f, R, WallH, 0f, 360f, _wall, 1.6f, false);
                Band("Plinthe", g, R - 0.04f, 0f, R - 0.04f, 0.35f, 0f, 360f, _black, 1f, false);
                Band("Corniche", g, R - 0.12f, WallH - 0.3f, R - 0.12f, WallH, 0f, 360f, _gold, 1f, false);
                for (int i = 0; i < 48; i++) Solid(g, "Mur (collision)", P(R + 0.25f, i * 7.5f, 2.5f), new Vector3(1.6f, 5f, 0.5f), i * 7.5f);

                // Dôme : huit tranches d'ellipse, jusqu'à l'oculus (Ø 4 m, à 14 m).
                float end = Mathf.Acos(2f / R), top = 7f / Mathf.Sin(end);
                for (int i = 0; i < 8; i++)
                {
                    float b0 = end * i / 8f, b1 = end * (i + 1) / 8f;
                    Band("Dome " + i, g, R * Mathf.Cos(b0), WallH + top * Mathf.Sin(b0), R * Mathf.Cos(b1), WallH + top * Mathf.Sin(b1), 0f, 360f, _dome, 3f, false);
                }
                Band("Oculus", g, 2f, 13.9f, 2f, 14.6f, 0f, 360f, _brass, 1f, false);
                Band("Ciel", g, 0.001f, 14.6f, 2.1f, 14.6f, 0f, 360f, _night, 1f, true, true).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var ribs = Group("Nervures", g);
                for (int i = 0; i < 16; i++)
                for (int k = 0; k < 8; k++)
                {
                    float b0 = end * k / 8f, b1 = end * (k + 1) / 8f, a = i * 22.5f;
                    Kit.Tube(ribs, "Nervure", P(R * Mathf.Cos(b0) - 0.06f, a, WallH + top * Mathf.Sin(b0)), P(R * Mathf.Cos(b1) - 0.06f, a, WallH + top * Mathf.Sin(b1)), 0.12f, _gold);
                }
                Bake(ribs, "Nervures");
            }

            static void ColumnsAndGallery(Transform root)
            {
                var g = Group("Galerie et colonnes", root);
                Band("Galerie dessus", g, GalleryR, Gallery, R, Gallery, 0f, 360f, _black, 1f, false, true);
                Band("Galerie dessous", g, GalleryR, Gallery - 0.3f, R, Gallery - 0.3f, 0f, 360f, _black, 1f, true, true);
                Band("Galerie face", g, GalleryR, Gallery - 0.32f, GalleryR, Gallery + 0.03f, 0f, 360f, _gold, 1f, false);
                var rail = Group("Garde-corps", g);
                for (int i = 0; i < 120; i++)
                {
                    float a = i * 3f;
                    Part(rail, PrimitiveType.Cylinder, P(GalleryR + 0.05f, a, Gallery + 0.48f), new Vector3(0.035f, 0.46f, 0.035f), _brass);
                    Kit.Tube(rail, "Main courante", P(GalleryR + 0.05f, a, Gallery + 0.97f), P(GalleryR + 0.05f, a + 3.1f, Gallery + 0.97f), 0.08f, _gold);
                }
                Bake(rail, "GardeCorps");
                var cols = Group("Colonnes", g);
                for (int i = 0; i < 16; i++)
                {
                    float a = 11.25f + i * 22.5f;
                    var at = P(10.2f, a);
                    Part(cols, PrimitiveType.Cylinder, at + Vector3.up * 3f, new Vector3(0.52f, 3f, 0.52f), _column);
                    foreach (var (y, s, h) in new[] { (0.12f, 0.78f, 0.24f), (5.86f, 0.8f, 0.28f) }) Part(cols, PrimitiveType.Cube, at + Vector3.up * y, new Vector3(s, h, s), _column, new Vector3(0f, a, 0f));
                    foreach (var y in new[] { 0.3f, 5.64f }) Part(cols, PrimitiveType.Cylinder, at + Vector3.up * y, new Vector3(0.64f, 0.05f, 0.64f), _gold);
                    var col = Pivot(g, "Colonne (collision)", at, a).gameObject.AddComponent<CapsuleCollider>();
                    col.radius = 0.3f;
                    col.height = 6.4f;
                    col.center = new Vector3(0f, 3f, 0f);
                }
                Bake(cols, "Colonnes");
            }

            // ------------------------------------------------------------------
            // Les obstacles : accroupi on est caché, debout on voit les têtes
            // ------------------------------------------------------------------

            static void Obstacles(Transform root)
            {
                var g = Group("Obstacles", root);

                // Le lustre tombé au centre : deux couronnes de laiton de travers, des bras, du cristal partout.
                var lustre = Group("Lustre tombé", g);
                var tilt = Quaternion.Euler(7f, 0f, 5f);
                void Crown(float radius, float y, float thick, int n)
                {
                    for (int i = 0; i < n; i++) Kit.Tube(lustre, "Couronne", tilt * P(radius, i * 360f / n, y), tilt * P(radius, (i + 1.04f) * 360f / n, y), thick, _brass);
                }
                Crown(1.45f, 0.32f, 0.1f, 28);
                Crown(0.85f, 0.72f, 0.08f, 20);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f;
                    Kit.Tube(lustre, "Bras", tilt * P(1.45f, a, 0.32f), tilt * P(0.85f, a + 12f, 0.72f), 0.045f, _brass);
                    Kit.Tube(lustre, "Bras", tilt * P(0.85f, a, 0.72f), tilt * P(0.06f, a, 1.02f), 0.04f, _brass);
                    Kit.Tube(lustre, "Rayon", tilt * P(1.45f, a, 0.32f), tilt * P(0.05f, a, 0.24f), 0.035f, _brass);
                    Part(lustre, PrimitiveType.Cylinder, tilt * P(1.45f, a + 22f, 0.43f), new Vector3(0.1f, 0.09f, 0.1f), Kit.Porcelain);
                }
                Part(lustre, PrimitiveType.Cylinder, tilt * new Vector3(0f, 0.6f, 0f), new Vector3(0.13f, 0.5f, 0.13f), _brass);
                Part(lustre, PrimitiveType.Sphere, tilt * new Vector3(0f, 0.24f, 0f), Vector3.one * 0.34f, _brass);
                var rng = new System.Random(1957);
                float N(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                for (int i = 0; i < 90; i++)
                {
                    float s = N(0.04f, 0.12f);
                    Part(lustre, PrimitiveType.Cube, P(N(0.3f, 2.9f), N(0f, 360f), s * 0.4f), new Vector3(s * 0.6f, s * 1.5f, s * 0.6f), _crystal, new Vector3(N(0f, 90f), N(0f, 360f), N(0f, 90f)));
                }
                Bake(lustre, "Lustre");
                for (int i = 0; i < 4; i++) Solid(g, "Lustre (collision)", new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1f, 2.9f), i * 45f);

                // Quatre tables rondes renversées, appuyées sur leur pied (1,1 m de haut).
                for (int i = 0; i < 4; i++)
                {
                    var table = Pivot(g, "Table renversée", P(7f, i * 90f), 90f + i * 90f);
                    var center = new Vector3(0f, 0.56f, 0.06f);
                    var axis = Quaternion.Euler(48f, 0f, 0f);
                    Box("Plateau", table, center, new Vector3(1.5f, 0.025f, 1.5f), _column, false, axis.eulerAngles, PrimitiveType.Cylinder);
                    Box("Chant", table, center + axis * Vector3.down * 0.02f, new Vector3(1.53f, 0.012f, 1.53f), _brass, false, axis.eulerAngles, PrimitiveType.Cylinder);
                    Kit.Tube(table, "Pied", center, center + axis * Vector3.down * 0.66f, 0.09f, _black);
                    Box("Embase", table, center + axis * Vector3.down * 0.68f, new Vector3(0.5f, 0.03f, 0.5f), _black, false, axis.eulerAngles, PrimitiveType.Cylinder);
                    Solid(table, "Table (collision)", new Vector3(0f, 0.52f, 0f), new Vector3(1.4f, 1.04f, 0.75f), 0f);
                }

                // Quatre banquettes courbes au bord de la piste.
                for (int i = 0; i < 4; i++)
                {
                    var b = Group("Banquette courbe", g);
                    float mid = 45f + i * 90f, half = 1.3f / 9.2f * Mathf.Rad2Deg;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = mid - half + (k + 0.5f) * half / 3f;
                        var turn = new Vector3(0f, a, 0f);
                        Part(b, PrimitiveType.Cube, P(9.12f, a, 0.22f), new Vector3(0.45f, 0.44f, 0.56f), _velvet, turn);
                        Part(b, PrimitiveType.Cube, P(9.46f, a, 0.45f), new Vector3(0.47f, 0.9f, 0.16f), _velvet, turn);
                        Part(b, PrimitiveType.Cube, P(9.46f, a, 0.91f), new Vector3(0.48f, 0.03f, 0.2f), _gold, turn);
                        Part(b, PrimitiveType.Cube, P(9.12f, a, 0.04f), new Vector3(0.47f, 0.08f, 0.6f), _black, turn);
                    }
                    Bake(b, "Banquette" + i);
                    foreach (var s in new[] { -0.5f, 0.5f }) Solid(g, "Banquette (collision)", P(9.2f, mid + s * half, 0.45f), new Vector3(1.35f, 0.9f, 0.7f), mid + s * half);
                }

                // Quatre piles de chaises de bal.
                for (int i = 0; i < 4; i++)
                {
                    float a = 67.5f + i * 90f;
                    var pile = Pivot(g, "Pile de chaises", P(3.2f, a), a);
                    var parts = Group("Chaises", pile);
                    BallChair(parts, new Vector3(-0.18f, 0f, 0.1f), Quaternion.Euler(0f, 20f, 0f));
                    BallChair(parts, new Vector3(0.2f, 0.4f, -0.12f), Quaternion.Euler(0f, 200f, 12f));
                    BallChair(parts, new Vector3(0.36f, 0.22f, 0.32f), Quaternion.Euler(-84f, 70f, 0f));
                    Bake(parts, "Chaises" + i);
                    Solid(pile, "Chaises (collision)", new Vector3(0f, 0.6f, 0f), new Vector3(1f, 1.2f, 1f), 0f);
                }
            }

            static void BallChair(Transform p, Vector3 at, Quaternion q)
            {
                void Piece(Vector3 c, Vector3 size, Material m) => Part(p, PrimitiveType.Cube, at + q * c, size, m, q.eulerAngles);
                Piece(new Vector3(0f, 0.44f, 0f), new Vector3(0.42f, 0.07f, 0.42f), _velvet);
                foreach (var x in new[] { -0.18f, 0.18f })
                {
                    Piece(new Vector3(x, 0.21f, 0.18f), new Vector3(0.04f, 0.42f, 0.04f), _chair);
                    Piece(new Vector3(x, 0.4f, -0.19f), new Vector3(0.04f, 0.8f, 0.04f), _chair);
                }
                Piece(new Vector3(0f, 0.66f, -0.19f), new Vector3(0.34f, 0.2f, 0.03f), _velvet);
                Piece(new Vector3(0f, 0.8f, -0.19f), new Vector3(0.42f, 0.05f, 0.05f), _chair);
            }

            static void ClosedDoors(Transform root)
            {
                var g = Group("Portes (fermées)", root);
                foreach (var (a, w, h, label) in new[] { (0f, 2.4f, 2.95f, "du hall"), (180f, 1.6f, 2.4f, "de service") })
                {
                    var d = Pivot(g, "Porte " + label, P(R - 0.12f, a), a + 180f);
                    foreach (var s in new[] { -1f, 1f })
                    {
                        Box("Battant", d, new Vector3(s * w / 4f, h / 2f, -0.05f), new Vector3(w / 2f - 0.02f, h, 0.1f), _doorWood);
                        foreach (var y in new[] { 0.27f, 0.72f }) Box("Panneau", d, new Vector3(s * w / 4f, h * y, 0.005f), new Vector3(w / 2f - 0.3f, h * 0.34f, 0.03f), _black, false);
                        Box("Montant", d, new Vector3(s * (w / 2f + 0.09f), h / 2f, 0f), new Vector3(0.18f, h + 0.1f, 0.22f), _gold, false);
                        Box("Poignée", d, new Vector3(s * 0.12f, 1.05f, 0.05f), new Vector3(0.05f, 0.3f, 0.06f), _brass, false);
                    }
                    Box("Linteau", d, new Vector3(0f, h + 0.06f, 0f), new Vector3(w + 0.36f, 0.16f, 0.24f), _gold, false);
                }
            }

            static void Medals(Transform root, DuelArena arena)
            {
                var g = Group("Médaillons d'apparition", root);
                var spawns = new List<Transform>();
                var medals = new List<Renderer>();
                for (int i = 0; i < 8; i++)
                {
                    float a = 22.5f + i * 45f;
                    Box("Cercle", g, P(5f, a, 0.002f), new Vector3(0.7f, 0.004f, 0.7f), _brass, false, null, PrimitiveType.Cylinder);
                    var m = Box("Médaillon", g, P(5f, a, 0.004f), new Vector3(0.54f, 0.004f, 0.54f), GetMaterial("RotondeMedaillon", Hex(0x1C1712), 0.35f, Color.black), false, null, PrimitiveType.Cylinder);
                    m.isStatic = false;
                    medals.Add(m.GetComponent<Renderer>());
                    spawns.Add(Point(g, "Apparition " + (i + 1), Origin + P(5f, a), a + 180f));
                }
                arena.medals = medals.ToArray();
                arena.spawnPoints = spawns.ToArray();
            }

            static void PlayerColors(Transform root, DuelArena arena)
            {
                var g = Group("Couleurs des joueurs", root);
                var rim = new List<Renderer>();
                var cloths = new List<GameObject>();
                var rolls = new List<GameObject>();
                var angles = new[] { 45f, 117f, 189f, 261f, 333f };
                var suits = HotelDeNuit.Player.PlayerNetwork.SuitColors;
                for (int i = 0; i < 5; i++)
                {
                    var glow = GetMaterial("RotondeCouleur" + i, suits[i] * 0.6f, 0.2f, suits[i].linear * 0.35f);
                    var sector = Band("Bord de piste " + i, g, Track, 0.008f, Track + 0.25f, 0.008f, i * 72f + 0.7f, (i + 1) * 72f - 0.7f, glow, 1f, false, true);
                    sector.isStatic = false;
                    rim.Add(sector.GetComponent<Renderer>());

                    var cloth = GetMaterial("RotondeBanniere" + i, suits[i] * 0.75f, 0.1f, suits[i].linear * 0.12f);
                    var b = Pivot(g, "Bannière " + i, P(R - 0.1f, angles[i], 3.6f), angles[i] + 180f);
                    Box("Tringle", b, new Vector3(0f, 3.22f, 0.02f), new Vector3(0.05f, 0.56f, 0.05f), _brass, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    var open = Group("Déroulée", b);
                    Box("Toile", open, new Vector3(0f, 1.7f, 0f), new Vector3(0.9f, 3f, 0.02f), cloth, false);
                    foreach (var s in new[] { -1f, 1f }) Box("Pointe", open, new Vector3(s * 0.225f, 0.2f, 0f), new Vector3(0.318f, 0.318f, 0.019f), cloth, false, new Vector3(0f, 0f, 45f));
                    Box("Médaillon or", open, new Vector3(0f, 1.9f, 0.012f), new Vector3(0.5f, 0.01f, 0.5f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    var roll = Group("Roulée", b);
                    Box("Rouleau", roll, new Vector3(0f, 3.1f, 0.06f), new Vector3(0.2f, 0.45f, 0.2f), cloth, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    SetStaticRecursively(b, false);
                    open.gameObject.SetActive(false);
                    cloths.Add(open.gameObject);
                    rolls.Add(roll.gameObject);
                }
                arena.rim = rim.ToArray();
                arena.banners = cloths.ToArray();
                arena.rolledBanners = rolls.ToArray();
            }

            // ------------------------------------------------------------------
            // Ce qui ne vit que pendant un duel
            // ------------------------------------------------------------------

            static Light Spot(Transform parent, string name, Vector3 at, Vector3 to, Color color, float intensity, float angle, float range)
            {
                var l = PointLight(parent, name, at, color, intensity, range, true);
                l.type = LightType.Spot;
                l.spotAngle = angle;
                l.innerSpotAngle = angle * 0.7f;
                l.transform.localRotation = Quaternion.LookRotation(to - at, Vector3.forward);
                return l;
            }

            /// <summary>Cône du faisceau des poursuites (visible dans la poussière).</summary>
            static Mesh BeamCone(float halfAngle, float length)
            {
                var v = new List<Vector3>();
                var t = new List<int>();
                float r = Mathf.Tan(halfAngle * Mathf.Deg2Rad) * length;
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI / 12f;
                    v.Add(new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0.2f));
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, length));
                    int k = i * 2, m = (i + 1) % 24 * 2;
                    t.AddRange(new[] { k, m, k + 1, m, m + 1, k + 1 });
                }
                var cone = new Mesh();
                cone.SetVertices(v);
                cone.SetTriangles(t, 0);
                cone.RecalculateNormals();
                cone.RecalculateBounds();
                return Save("Rotonde_Faisceau", cone);
            }

            static void Lights(Transform live, DuelArena arena)
            {
                var g = Group("Lumières", live);
                // Les trois seules lumières avec ombres : la lune par l'oculus, et les deux poursuites de la galerie.
                Spot(g, "Lune par l'oculus", new Vector3(1.2f, 14.4f, 1.2f), Vector3.zero, Hex(0x9FB6D8), 150f, 62f, 24f);
                var shaft = Level9Builder.Additive("RotondeFaisceau", new Color(1f, 0.9f, 0.69f, 0.035f));
                var cone = BeamCone(8f, 11f);
                foreach (var first in new[] { true, false })
                {
                    float s = first ? -1f : 1f;
                    var l = Spot(g, first ? "Poursuite du meneur" : "Poursuite des K.O.", new Vector3(s * 6.9f, 6.5f, s * 6.9f), Vector3.zero, Hex(0xFFE6B0), 230f, 17f, 24f);
                    var beam = MeshObject("Faisceau", l.transform, cone, shaft);
                    beam.isStatic = false;
                    beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (first) arena.leaderSpot = l;
                    else arena.koSpot = l;
                }
                // Les appliques entre les colonnes : le globe brille ; huit petites lumières sans ombre suffisent pour la salle.
                var globes = Group("Appliques", g);
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 22.5f;
                    if (i % 8 == 0) continue; // les portes
                    Part(globes, PrimitiveType.Sphere, P(R - 0.2f, a, 2.6f), Vector3.one * 0.16f, Kit.Glow);
                    Part(globes, PrimitiveType.Cylinder, P(R - 0.2f, a, 2.46f), new Vector3(0.1f, 0.05f, 0.1f), _brass);
                    if (i % 2 == 1) PointLight(g, "Applique", P(R - 1f, a, 2.6f), Hex(0xFFCF86), 4f, 8f, false);
                }
                Bake(globes, "Appliques");
                PointLight(g, "Lueur de la salle", new Vector3(0f, 5.2f, 0f), Hex(0xFFCF86), 5f, 14f, false);
            }

            /// <summary>La foule du dernier bal, dans la galerie : des silhouettes pâles (corps fusionné + bras animés).</summary>
            static void Crowd(Transform live, DuelArena arena)
            {
                var g = Group("Foule fantôme", live);
                var sample = Group("Modèle", g);
                Part(sample, PrimitiveType.Capsule, new Vector3(0f, 0.95f, 0f), new Vector3(0.36f, 0.5f, 0.22f), _ghost);
                Part(sample, PrimitiveType.Sphere, new Vector3(0f, 1.62f, 0f), new Vector3(0.21f, 0.27f, 0.22f), _ghost);
                Part(sample, PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(0.42f, 0.35f, 0.28f), _ghost);
                Bake(sample, "Fantome");
                var bodyMesh = sample.GetComponentInChildren<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(sample.gameObject);
                var arms = Group("Bras", g);
                foreach (var s in new[] { -1f, 1f }) Part(arms, PrimitiveType.Capsule, new Vector3(s * 0.23f, -0.27f, 0f), new Vector3(0.09f, 0.3f, 0.09f), _ghost, new Vector3(0f, 0f, s * 10f));
                Bake(arms, "FantomeBras");
                var armMesh = arms.GetComponentInChildren<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(arms.gameObject);

                var bodies = new List<Transform>();
                var armPivots = new List<Transform>();
                var rng = new System.Random(57);
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 9f + (float)rng.NextDouble() * 4f, size = 0.92f + (float)rng.NextDouble() * 0.16f;
                    var one = Pivot(g, "Invité " + (i + 1), P(10.72f, a, Gallery), a + 180f);
                    one.localScale = Vector3.one * size;
                    var body = MeshObject("Corps", one, bodyMesh, _ghost);
                    var armPivot = Pivot(one, "Épaules", new Vector3(0f, 1.38f, 0f), 0f);
                    var arm = MeshObject("Bras", armPivot, armMesh, _ghost);
                    foreach (var r in new[] { body, arm })
                    {
                        r.isStatic = false;
                        r.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    bodies.Add(one);
                    armPivots.Add(armPivot);
                }
                arena.crowd = bodies.ToArray();
                arena.crowdArms = armPivots.ToArray();
            }
        }
    }
}
