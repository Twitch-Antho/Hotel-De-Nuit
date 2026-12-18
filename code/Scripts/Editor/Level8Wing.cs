using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// L'aile cachée du Level 8 (plan validé le 15/12), derrière la toile de la montagne, au nord de la menuiserie :
        ///   couloir aux portraits (x -1,5..1,5, z 24..42) ; à l'ouest la salle du conseil (z 27..34) et, derrière sa
        ///   bibliothèque, le cabinet secret (z 34..39) ; à l'est les archives (z 26..34, l'Araignée) et la lingerie
        ///   (z 34..39, la prison de la Femme de Ménage).
        /// La toile est fermée quand le maillage de navigation se calcule : les monstres de l'aile n'en sortent pas,
        /// ceux des Ateliers n'y entrent pas.
        /// </summary>
        static partial class Level8Builder
        {
            static MineWing _wing;
            static readonly float[] PortraitX = { -3.4f, -6f, -8.6f }; // de gauche à droite quand on les regarde
            static readonly Color GoldInk = new(0.9f, 0.75f, 0.38f);

            static void BuildWing(Transform root, Transform roof, Transform doors)
            {
                // Le hasard du décor est partagé entre les étages : on ne décale pas celui des Levels 9 et 10.
                var rng = _rng;
                _rng = new System.Random(1911);
                var (wall, height) = (_wallMat, _wallHeight);
                _wallMat = _wallpaper;
                _wallHeight = H;

                var w = Group("Aile cachée", root);
                _wing = w.gameObject.AddComponent<MineWing>();
                _wing.bounds = new Bounds(W(0f, 1.6f, 33f), new Vector3(21.4f, 4f, 17.8f));
                _wing.corridor = new Bounds(W(0f, 1.6f, 34f), new Vector3(3f, 4f, 15f));
                _wing.council = new Bounds(W(-6f, 1.6f, 30.5f), new Vector3(9f, 4f, 7f));
                _wing.archives = new Bounds(W(6f, 1.6f, 30f), new Vector3(9f, 4f, 8f));

                WingShell(w, roof);
                PaintedDrop(w);
                Corridor(w);
                Council(w, doors);
                Cabinet(w);
                var spots = new List<WingProp>();
                Archives(w, spots);
                Laundry(w, doors, spots);
                for (int i = 0; i < spots.Count; i++) spots[i].index = i;
                _wing.spots = spots.ToArray();
                MinerLamps(w);
                DirectorGhost(w);

                Loot.Add(new Vector3(-9.5f, 0f, 28f)); Loot.Add(new Vector3(9.4f, 0f, 27f));
                Loot.Add(new Vector3(0.9f, 0f, 40.8f)); Loot.Add(new Vector3(4.2f, 0f, 38.2f));
                _rng = rng;
                (_wallMat, _wallHeight) = (wall, height);
            }

            /// <summary>Les points de l'aile dans le LevelLayout (Femme de Ménage, prison).</summary>
            static void LayoutWing(LevelLayout layout, Transform t)
            {
                layout.wing = _wing;
                layout.maidSpawn = Point(t, "Apparition de la Femme de Ménage", W(0f, 0f, 39.5f), 180f);
                layout.maidRoomPoints = Points(Group("Pièces à nettoyer", t), 0f, W(-3.2f, 0f, 32.2f), W(0f, 0f, 40f), W(3.2f, 0f, 29f), W(0f, 0f, 27f));
                layout.maidRoomBounds = new[]
                {
                    _wing.council, new Bounds(W(0f, 1.6f, 39.5f), new Vector3(3f, 4f, 5f)), _wing.archives, new Bounds(W(0f, 1.6f, 27f), new Vector3(3f, 4f, 5f)),
                };
                layout.laundryBounds = new Bounds(W(5.1f, 1.5f, 36.5f), new Vector3(6.8f, 4f, 4.8f));
                layout.laundryPrisonPoint = Point(t, "Prison (lingerie de l'aile)", W(5.2f, 0f, 36.5f), -90f);
                layout.laundryDropPoint = Point(t, "Dépôt du linge", W(6.3f, 0f, 35.6f), 90f);
                layout.laundryDoorPoint = Point(t, "Devant la lingerie", W(0f, 0f, 36.5f), 90f);
                layout.prisonOpensFromOutside = true;
                layout.prisonName = "la lingerie";
            }

            // ------------------------------------------------------------------
            // Murs, sols, plafonds
            // ------------------------------------------------------------------

            static void WingShell(Transform w, Transform roof)
            {
                Slab(w, -1.5f, 1.5f, 24f, 42f, _parquet, "Sol du couloir");
                Slab(w, -10.5f, -1.5f, 27f, 39f, _parquet, "Sol du conseil et du cabinet");
                Slab(w, 1.5f, 10.5f, 26f, 34f, _parquet, "Sol des archives");
                Slab(w, 1.5f, 8.5f, 34f, 39f, _parquet, "Sol de la lingerie");
                Box("Plafond de l'aile", roof, new Vector3(0f, H + 0.1f, 33.1f), new Vector3(21.4f, 0.2f, 18f), _ceiling);

                WallZ(w, -1.5f, 24.1f, 42f, new Vector2(30f, Door), new Vector2(32.6f, 1.2f));
                WallZ(w, 1.5f, 24.1f, 42f, new Vector2(29f, Door), new Vector2(36.5f, Door));
                WallX(w, 42f, -1.6f, 1.6f);
                WallZ(w, -10.5f, 27f, 39f);
                WallX(w, 27f, -10.5f, -1.5f);
                WallX(w, 34f, -10.5f, -1.5f, new Vector2(-6f, Door));
                WallX(w, 39f, -10.5f, -1.5f);
                WallX(w, 26f, 1.5f, 10.5f);
                WallX(w, 34f, 1.5f, 10.5f);
                WallZ(w, 10.5f, 26f, 34f);
                WallX(w, 39f, 1.5f, 8.5f);
                WallZ(w, 8.5f, 34f, 39f);
                foreach (var (x, z, turned) in new[] { (-1.5f, 30f, true), (1.5f, 29f, true), (1.5f, 36.5f, true), (-6f, 34f, false) })
                    Box("Linteau", w, new Vector3(x, (2.3f + H) / 2f, z), turned ? new Vector3(T, H - 2.3f, Door + 0.1f) : new Vector3(Door + 0.1f, H - 2.3f, T), _wallpaper);

                // La vitre du conseil, sur le couloir : le deuxième fantôme passe derrière.
                Box("Allège", w, new Vector3(-1.5f, 0.5f, 32.6f), new Vector3(T, 1f, 1.2f), _wainscot);
                Box("Imposte", w, new Vector3(-1.5f, (2.3f + H) / 2f, 32.6f), new Vector3(T, H - 2.3f, 1.2f), _wallpaper);
                Box("Vitre du conseil", w, new Vector3(-1.5f, 1.65f, 32.6f), new Vector3(0.03f, 1.3f, 1.2f), Level6Builder.Transparent("VitreConseil", new Color(0.55f, 0.62f, 0.58f, 0.16f), 0.95f));
                Box("Croisillon", w, new Vector3(-1.5f, 1.65f, 32.6f), new Vector3(0.05f, 1.3f, 0.04f), _wood, false);
                Box("Croisillon", w, new Vector3(-1.5f, 1.75f, 32.6f), new Vector3(0.05f, 0.04f, 1.2f), _wood, false);

                // Personne n'est venu depuis 1957 : des toiles partout, de la poussière au sol.
                Dressing.CornerWebs(w, -1.38f, 1.38f, 24.2f, 41.88f, H - 0.02f, 0.8f);
                Dressing.CornerWebs(w, -10.38f, -1.62f, 27.12f, 33.88f, H - 0.02f, 0.9f);
                Dressing.CornerWebs(w, 1.62f, 10.38f, 26.12f, 33.88f, H - 0.02f, 1.2f);
                Dressing.CornerWebs(w, 1.62f, 8.38f, 34.12f, 38.88f, H - 0.02f, 0.7f);
                Dressing.CornerWebs(w, -10.38f, -1.62f, 34.12f, 38.88f, H - 0.02f, 0.9f);
                Dressing.Scatter(w, "Poussière", -10f, -2f, 27.5f, 33.5f, 0f, 8, new Vector3(0.7f, 0.003f, 0.5f), new[] { _canvas }, 831, PrimitiveType.Cylinder);
                Dressing.Scatter(w, "Feuille tombée", 2f, 10f, 26.6f, 33.4f, 0f, 18, new Vector3(0.2f, 0.003f, 0.28f), new[] { _paper, _canvas }, 832);

                // Peu de lumière : c'est l'aile la plus sombre de l'étage.
                Lamp("Suspension du couloir", w, new Vector3(0f, H - 0.4f, 27.4f), 1.5f, 7f, true);
                Lamp("Suspension du couloir", w, new Vector3(0f, H - 0.4f, 37f), 1.3f, 7f, false);
                PointLight(w, "Lumière d'appoint", new Vector3(0f, 2f, 33f), new Color(1f, 0.76f, 0.52f), 1.3f, 9f, false);
                PointLight(w, "Lumière d'appoint", new Vector3(-6f, 2f, 30.5f), new Color(1f, 0.78f, 0.52f), 2.2f, 9f, false);
                PointLight(w, "Lumière d'appoint", new Vector3(6f, 1.9f, 30f), new Color(0.75f, 0.82f, 0.9f), 1.4f, 9f, false);
                Lamp("Suspension des archives", w, new Vector3(6f, H - 0.4f, 28f), 1.1f, 7f, true);
                Lamp("Suspension de la lingerie", w, new Vector3(5f, H - 0.4f, 36.5f), 1.5f, 7f, false);
            }

            // ------------------------------------------------------------------
            // La toile de la montagne et sa corde (côté menuiserie)
            // ------------------------------------------------------------------

            static void PaintedDrop(Transform w)
            {
                var mat = GetMaterial("ToileMontagne", Color.white, 0.08f);
                ProceduralTextures.Apply(mat, ProceduralTextures.PaintedMountain(), Color.white);
                var hempRope = GetMaterial("CordeChanvre", new Color(0.6f, 0.5f, 0.32f), 0.1f);
                var size = new Vector2(3.4f, 3.5f);
                var drop = Pivot(w, "Toile de la montagne", new Vector3(0f, 0.12f, 23.68f), 0f);
                var solid = new GameObject("Toile tendue (obstacle)");
                solid.transform.SetParent(drop, false);
                solid.transform.localPosition = new Vector3(0f, 1.7f, 0.06f);
                var box = solid.AddComponent<BoxCollider>();
                box.size = new Vector3(size.x, 3.7f, 0.12f);
                var canvas = GameObject.CreatePrimitive(PrimitiveType.Quad);
                canvas.name = "Toile peinte";
                Object.DestroyImmediate(canvas.GetComponent<Collider>());
                canvas.transform.SetParent(drop, false);
                canvas.transform.localPosition = new Vector3(0f, size.y / 2f, 0f);
                canvas.transform.localScale = new Vector3(size.x, size.y, 1f);
                canvas.GetComponent<Renderer>().sharedMaterial = mat;
                var roller = Box("Barre basse", drop, new Vector3(0f, 0f, -0.02f), new Vector3(0.07f, size.x / 2f + 0.06f, 0.07f), _rawWood, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Perche", drop, new Vector3(0f, size.y + 0.03f, 0f), new Vector3(0.09f, size.x / 2f + 0.15f, 0.09f), _rawWood, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var x in new[] { -1.5f, 1.5f })
                    Box("Suspente", drop, new Vector3(x, size.y + 0.45f, 0f), new Vector3(0.03f, 0.42f, 0.03f), hempRope, false, null, PrimitiveType.Cylinder);

                // Une lampe d'atelier oubliée devant la toile : on remarque qu'elle bouge, sans qu'aucun texte ne le dise.
                PointLight(w, "Lampe devant la toile", new Vector3(0.3f, 2.6f, 21.6f), new Color(1f, 0.8f, 0.55f), 2.2f, 4.5f, false);

                // Le contrepoids : un sac de sable au bout de la corde, à droite de la toile.
                Box("Poulie", w, new Vector3(1.95f, FH - 0.25f, 23.1f), new Vector3(0.28f, 0.04f, 0.28f), _iron, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                var rope = Pivot(w, "Corde du contrepoids", new Vector3(1.95f, 0f, 23f), 0f);
                Box("Corde", rope, new Vector3(0f, 3.05f, 0f), new Vector3(0.045f, 1.35f, 0.045f), hempRope, false, null, PrimitiveType.Cylinder);
                Box("Sac de sable", rope, new Vector3(0f, 1.45f, 0f), new Vector3(0.3f, 0.48f, 0.28f), _burlap8, false, null, PrimitiveType.Sphere);
                Box("Nœud du sac", rope, new Vector3(0f, 1.7f, 0f), new Vector3(0.12f, 0.05f, 0.12f), hempRope, false, null, PrimitiveType.Cylinder);
                Box("Bout de corde rouge", rope, new Vector3(0f, 1.95f, 0f), new Vector3(0.07f, 0.1f, 0.07f), _velvetRed, false, null, PrimitiveType.Cylinder);
                var grab = rope.gameObject.AddComponent<BoxCollider>();
                grab.center = new Vector3(0f, 1.6f, 0f);
                grab.size = new Vector3(0.4f, 1f, 0.35f);
                _wing.rope = Use(rope.gameObject, WingUse.Corde, "Tirer la corde du contrepoids");
                _wing.rope.moving = rope;
                _wing.rope.openOffset = new Vector3(0f, -0.9f, 0f);

                SetStaticRecursively(drop, false);
                SetStaticRecursively(rope, false);
                _wing.canvas = canvas.transform;
                _wing.roller = roller.transform;
                _wing.canvasCollider = box;
                _wing.canvasSize = size;
            }

            static WingProp Use(GameObject go, WingUse use, string prompt)
            {
                var p = go.AddComponent<WingProp>();
                p.use = use;
                p.prompt = prompt;
                return p;
            }

            // ------------------------------------------------------------------
            // Couloir aux portraits
            // ------------------------------------------------------------------

            /// <summary>Un vrai portrait à l'huile dans un cadre doré.</summary>
            static void Portrait(Transform parent, Vector3 position, float facing, float width, float height, int who, string plate = null)
            {
                var mat = GetMaterial("Portrait " + who, Color.white, 0.4f);
                ProceduralTextures.Apply(mat, ProceduralTextures.Portrait(who), Color.white);
                var root = Pivot(parent, "Portrait", position, facing);
                Box("Cadre", root, Vector3.zero, new Vector3(width + 0.2f, height + 0.2f, 0.06f), _gold, false);
                Box("Baguette", root, new Vector3(0f, 0f, 0.008f), new Vector3(width + 0.06f, height + 0.06f, 0.06f), _wood, false);
                var face = GameObject.CreatePrimitive(PrimitiveType.Quad); // un quad : le visage n'est pas retourné
                face.name = "Toile";
                Object.DestroyImmediate(face.GetComponent<Collider>());
                face.transform.SetParent(root, false);
                face.transform.localPosition = new Vector3(0f, 0f, 0.042f);
                face.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                face.transform.localScale = new Vector3(width, height, 1f);
                face.GetComponent<Renderer>().sharedMaterial = mat;
                face.isStatic = true;
                if (plate == null) return;
                Box("Plaque", root, new Vector3(0f, -height / 2f - 0.17f, 0.005f), new Vector3(0.5f, 0.1f, 0.02f), _brass, false);
                Label3D(root, plate, new Vector3(0f, -height / 2f - 0.17f, 0.02f), 0f, 0.0062f, new Color(0.1f, 0.07f, 0.03f));
            }

            static void Corridor(Transform w)
            {
                Rug(w, new Vector3(0f, 0f, 33f), new Vector2(1.7f, 17f), _redCarpet);
                int n = 0;
                foreach (var z in new[] { 25.6f, 27.6f, 34.6f, 36.6f, 38.6f }) Portrait(w, new Vector3(-1.36f, 1.9f, z), 90f, 0.72f, 0.95f, 3 + n++ % 4);
                foreach (var z in new[] { 26.4f, 31.5f, 33.6f, 39.2f }) Portrait(w, new Vector3(1.36f, 1.9f, z), -90f, 0.72f, 0.95f, 3 + n++ % 4);
                Portrait(w, new Vector3(0f, 1.95f, 41.86f), 180f, 1f, 1.3f, 7, "VALCOURT PÈRE · 1926");
                foreach (var (x, z) in new[] { (-1.1f, 41.4f), (1.1f, 24.7f) })
                {
                    Box("Guéridon", w, new Vector3(x, 0.4f, z), new Vector3(0.4f, 0.4f, 0.4f), _wood, true, null, PrimitiveType.Cylinder);
                    Box("Vase poussiéreux", w, new Vector3(x, 0.95f, z), new Vector3(0.16f, 0.15f, 0.16f), _marbleDark, false, null, PrimitiveType.Cylinder);
                }
                Label3D(w, "SALLE DU CONSEIL", new Vector3(-1.36f, 2.55f, 30f), 90f, 0.014f, GoldInk);
                Label3D(w, "ARCHIVES", new Vector3(1.36f, 2.55f, 29f), -90f, 0.014f, GoldInk);
                Label3D(w, "LINGERIE", new Vector3(1.36f, 2.55f, 36.5f), -90f, 0.014f, GoldInk);
            }

            // ------------------------------------------------------------------
            // Salle du conseil : la table, les trois portraits et leurs crochets, la bibliothèque qui glisse
            // ------------------------------------------------------------------

            static void Council(Transform w, Transform doors)
            {
                Rug(w, new Vector3(-6f, 0f, 30.4f), new Vector2(6.4f, 3.4f), _redCarpet);
                var table = Pivot(w, "Table du conseil", new Vector3(-6f, 0f, 30.4f), 0f);
                Box("Plateau", table, new Vector3(0f, 0.76f, 0f), new Vector3(4.6f, 0.07f, 1.25f), _wood);
                Box("Tapis de table", table, new Vector3(0f, 0.798f, 0f), new Vector3(4.2f, 0.006f, 0.85f), _velvet, false);
                foreach (var x in new[] { -1.8f, 1.8f }) Box("Pied", table, new Vector3(x, 0.37f, 0f), new Vector3(0.35f, 0.74f, 0.8f), _wood);
                foreach (var x in new[] { -7.7f, -6.55f, -5.4f, -4.25f })
                {
                    Chair(w, new Vector3(x, 0f, 29.35f), 0f);
                    if (x != -5.4f) Chair(w, new Vector3(x, 0f, 31.45f), 180f);
                }
                Chair(w, new Vector3(-5.1f, 0f, 32.1f), 130f); // une chaise repoussée : quelqu'un s'est levé vite
                for (int i = 0; i < 6; i++)
                    Box("Sous-main", table, new Vector3(-1.7f + (i % 3) * 1.15f, 0.804f, i < 3 ? -0.33f : 0.33f), new Vector3(0.4f, 0.006f, 0.28f), _black8, false);
                Candle(table, new Vector3(-1.2f, 0.8f, 0f));
                Candle(table, new Vector3(1.6f, 0.8f, 0f));
                Lustre(w, new Vector3(-6f, H - 0.75f, 30.4f), 1.5f, 8f);
                var minutes = Box("Compte rendu du conseil", w, new Vector3(-5.55f, 0.815f, 30.2f), new Vector3(0.3f, 0.02f, 0.4f), _paper, true, new Vector3(0f, 14f, 0f));
                minutes.AddComponent<LoreDocument>().kind = LoreKind.CompteRendu;
                Box("Ligne d'encre", w, new Vector3(-5.55f, 0.827f, 30.3f), new Vector3(0.2f, 0.002f, 0.02f), _black8, false, new Vector3(0f, 14f, 0f));

                // Les trois chefs d'équipe de 1911, et sous chacun un crochet vide.
                _wing.hooks = new WingProp[3];
                for (int i = 0; i < 3; i++)
                {
                    Portrait(w, new Vector3(PortraitX[i], 2.1f, 27.14f), 0f, 0.8f, 1f, i, GameManager.MinerNames[i].ToUpperInvariant());
                    PointLight(w, "Lampe de portrait", new Vector3(PortraitX[i], 2.75f, 27.75f), new Color(1f, 0.8f, 0.55f), 0.7f, 2.4f, false);
                    var hook = Pivot(w, "Crochet sous " + GameManager.MinerNames[i], new Vector3(PortraitX[i], 1.28f, 27.12f), 0f);
                    Box("Platine", hook, new Vector3(0f, 0f, 0.01f), new Vector3(0.09f, 0.14f, 0.03f), _brass, false);
                    Box("Bras du crochet", hook, new Vector3(0f, 0.02f, 0.09f), new Vector3(0.02f, 0.02f, 0.16f), _iron, false);
                    Box("Bout du crochet", hook, new Vector3(0f, 0.045f, 0.165f), new Vector3(0.02f, 0.06f, 0.02f), _iron, false);
                    var col = hook.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, -0.05f, 0.1f);
                    col.size = new Vector3(0.42f, 0.5f, 0.24f);
                    var use = Use(hook.gameObject, WingUse.Crochet, null);
                    use.index = i;
                    use.lampPoint = Marker(hook, "Lampe", new Vector3(0f, 0.03f, 0.14f));
                    _wing.hooks[i] = use;
                }

                // Le mur nord : des livres, et une bibliothèque un peu trop mal alignée, avec un rail au sol.
                Bookshelf(w, new Vector3(-8.75f, 0f, 33.66f), 2.4f, 180f);
                var sliding = Group("Bibliothèque qui glisse", doors);
                Bookshelf(sliding, new Vector3(-6f, 0f, 33.64f), 1.9f, 180f);
                SetStaticRecursively(sliding, false);
                _wing.bookcase = sliding;
                _wing.bookcaseOffset = new Vector3(1.9f, 0f, 0f);
                Box("Rail", w, new Vector3(-5f, 0.012f, 33.36f), new Vector3(4f, 0.02f, 0.05f), _iron, false);
                Wardrobe(w, "l'armoire du conseil", new Vector3(-10.08f, 0f, 31.2f), 90f);
                Plant(w, new Vector3(-2.1f, 0f, 27.6f), 0.9f);
            }

            // ------------------------------------------------------------------
            // Le cabinet secret
            // ------------------------------------------------------------------

            static void Cabinet(Transform w)
            {
                Rug(w, new Vector3(-6f, 0f, 36.6f), new Vector2(4.4f, 2.8f), _velvet);
                var desk = Pivot(w, "Bureau caché", new Vector3(-8.4f, 0f, 37.4f), 0f);
                Box("Plateau", desk, new Vector3(0f, 0.78f, 0f), new Vector3(1.9f, 0.06f, 0.9f), _wood);
                foreach (var x in new[] { -0.7f, 0.7f }) Box("Caisson", desk, new Vector3(x, 0.38f, 0f), new Vector3(0.42f, 0.76f, 0.82f), _wood);
                Chair(w, new Vector3(-8.4f, 0f, 38.35f), 180f);
                // Le dossier n° 12.
                var folder = GetMaterial("ChemiseDossier", new Color(0.55f, 0.42f, 0.22f), 0.2f);
                var file = Box("Dossier n° 12", desk, new Vector3(-0.35f, 0.83f, -0.1f), new Vector3(0.32f, 0.035f, 0.42f), folder, true, new Vector3(0f, -9f, 0f));
                file.AddComponent<LoreDocument>().kind = LoreKind.DossierConcession;
                Box("Étiquette", desk, new Vector3(-0.35f, 0.849f, -0.1f), new Vector3(0.18f, 0.003f, 0.09f), _paper, false, new Vector3(0f, -9f, 0f));
                // Le disque, sur un petit chevalet de laiton.
                var stand = Pivot(desk, "Disque Sainte-Barbe", new Vector3(0.45f, 0.81f, -0.12f), 180f);
                Box("Chevalet", stand, new Vector3(0f, 0.02f, 0f), new Vector3(0.2f, 0.03f, 0.12f), _brass, false);
                var disk = Pivot(stand, "Disque", new Vector3(0f, 0.14f, 0.02f), 0f);
                Box("Galette", disk, Vector3.zero, new Vector3(0.24f, 0.005f, 0.24f), _black8, false, new Vector3(80f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Étiquette dorée", disk, new Vector3(0f, 0.001f, 0.006f), new Vector3(0.11f, 0.004f, 0.11f), _gold, false, new Vector3(80f, 0f, 0f), PrimitiveType.Cylinder);
                var dcol = stand.gameObject.AddComponent<BoxCollider>();
                dcol.center = new Vector3(0f, 0.14f, 0.02f);
                dcol.size = new Vector3(0.34f, 0.34f, 0.2f);
                _wing.mineDisk = Use(stand.gameObject, WingUse.Disque, "Prendre le disque « Sainte-Barbe, 1911 »");
                _wing.mineDisk.visual = disk.gameObject;
                SetStaticRecursively(stand, false);
                Box("Pied de lampe", desk, new Vector3(0f, 0.97f, 0.25f), new Vector3(0.03f, 0.16f, 0.03f), _brass, false, null, PrimitiveType.Cylinder);
                Box("Abat-jour vert", desk, new Vector3(0f, 1.15f, 0.2f), new Vector3(0.34f, 0.08f, 0.16f), GetMaterial("AbatJourVert", new Color(0.05f, 0.35f, 0.18f), 0.8f, new Color(0.05f, 0.5f, 0.2f)), false);
                PointLight(w, "Lampe du cabinet", new Vector3(-8.4f, 1.35f, 37.2f), new Color(1f, 0.86f, 0.55f), 1.5f, 5f, false);

                // Le lingot, sous sa lumière.
                Box("Piédestal", w, new Vector3(-3.1f, 0.45f, 37.7f), new Vector3(0.5f, 0.9f, 0.5f), _marbleDark);
                Box("Coussin", w, new Vector3(-3.1f, 0.92f, 37.7f), new Vector3(0.42f, 0.05f, 0.3f), _velvet, false);
                _wing.ingotPoint = Marker(w, "Lingot", new Vector3(-3.1f, 0.96f, 37.7f));
                PointLight(w, "Lueur du lingot", new Vector3(-3.1f, 1.7f, 37.4f), new Color(1f, 0.78f, 0.35f), 0.9f, 2.6f, false);

                // Le plan de la galerie, punaisé au mur ; le bout de carte est épinglé dessus.
                var plan = Pivot(w, "Plan de la galerie", new Vector3(-5.6f, 1.7f, 38.86f), 180f);
                Box("Feuille", plan, Vector3.zero, new Vector3(2f, 1.2f, 0.02f), _paper, false);
                Box("Baguette", plan, new Vector3(0f, 0.62f, 0f), new Vector3(2.1f, 0.05f, 0.04f), _wood, false);
                var ink = GetMaterial("EncrePlan", new Color(0.16f, 0.12f, 0.2f), 0.1f);
                var red = GetMaterial("EncreRouge", new Color(0.6f, 0.06f, 0.04f), 0.2f);
                foreach (var (x, y, len, a) in new[] { (-0.55f, 0.2f, 0.8f, -14f), (0.1f, 0.0f, 0.7f, -20f), (0.5f, -0.2f, 0.5f, -35f), (-0.1f, 0.22f, 0.5f, 40f), (-0.45f, -0.1f, 0.6f, 62f), (0.3f, -0.32f, 0.5f, 8f) })
                    Box("Galerie", plan, new Vector3(x, y, 0.012f), new Vector3(len, 0.035f, 0.003f), ink, false, new Vector3(0f, 0f, a));
                foreach (var a in new[] { 45f, -45f }) Box("Croix rouge", plan, new Vector3(0.62f, -0.36f, 0.015f), new Vector3(0.2f, 0.025f, 0.003f), red, false, new Vector3(0f, 0f, a));
                Label3D(plan, "SAINTE-BARBE · GALERIE PRINCIPALE", new Vector3(0f, 0.5f, 0.016f), 0f, 0.0075f, new Color(0.15f, 0.1f, 0.06f));
                var piece = Pivot(w, "Bout de carte épinglé", new Vector3(-4.85f, 1.45f, 38.82f), 180f);
                var pieceVisual = Pivot(piece, "Feuille", Vector3.zero, 0f);
                Box("Bout de carte", pieceVisual, new Vector3(0f, 0f, 0.012f), new Vector3(0.3f, 0.24f, 0.012f), GetMaterial("BoutDeCarteCabinet", new Color(0.9f, 0.78f, 0.45f), 0.2f, new Color(0.3f, 0.22f, 0.08f)), false, new Vector3(0f, 0f, 7f));
                Box("Épingle", pieceVisual, new Vector3(0f, 0.09f, 0.03f), Vector3.one * 0.03f, red, false, null, PrimitiveType.Sphere);
                var pcol = piece.gameObject.AddComponent<BoxCollider>();
                pcol.size = new Vector3(0.45f, 0.4f, 0.16f);
                _wing.cabinetPiece = Use(piece.gameObject, WingUse.BoutDeCarte, "Décrocher le bout de carte");
                _wing.cabinetPiece.visual = pieceVisual.gameObject;
                SetStaticRecursively(piece, false);
                PointLight(w, "Lueur du plan", new Vector3(-5.3f, 2.5f, 38f), new Color(1f, 0.84f, 0.6f), 0.9f, 3.2f, false);

                // La pioche de 1956 et des pierres qui brillent encore un peu.
                var pick = Pivot(w, "Pioche usée", new Vector3(-10.15f, 0f, 35.2f), 90f);
                Box("Manche", pick, new Vector3(0f, 0.6f, 0.03f), new Vector3(0.045f, 0.6f, 0.045f), _rawWood, false, new Vector3(-7f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Fer", pick, new Vector3(0f, 1.16f, -0.04f), new Vector3(0.6f, 0.05f, 0.06f), _iron, false);
                for (int i = 0; i < 7; i++)
                {
                    var at = new Vector3(-9.9f + (i % 3) * 0.28f, 0.12f, 34.7f + i * 0.13f);
                    Box("Minerai", w, at, Vector3.one * (0.2f + i % 3 * 0.06f), _marbleDark, false, new Vector3(i * 31f, i * 47f, 0f));
                    Box("Paillette", w, at + new Vector3(0.05f, 0.1f, 0f), Vector3.one * 0.05f, _gold, false, new Vector3(i * 20f, i * 15f, 40f));
                }
                Bookshelf(w, new Vector3(-2.4f, 0f, 34.34f), 1.5f, 0f);
            }

            // ------------------------------------------------------------------
            // Archives : des classeurs à ouvrir un par un, l'Araignée au plafond
            // ------------------------------------------------------------------

            static void Archives(Transform w, List<WingProp> spots)
            {
                foreach (var (x, z, facing) in new[]
                         {
                             (3.4f, 33.55f, 180f), (6.3f, 33.55f, 180f), (9.2f, 33.55f, 180f), (10.05f, 31f, -90f), (10.05f, 28.4f, -90f), (7.8f, 26.45f, 0f), (4.7f, 26.45f, 0f),
                         })
                    spots.Add(FilingCabinet(w, new Vector3(x, 0f, z), facing));
                // Un rayonnage au milieu : on tourne autour, l'Araignée passe au-dessus.
                var rack = Pivot(w, "Rayonnage", new Vector3(6.3f, 0f, 30.2f), 0f);
                foreach (var x in new[] { -1.7f, 0f, 1.7f }) Box("Montant", rack, new Vector3(x, 1.05f, 0f), new Vector3(0.06f, 2.1f, 0.6f), _iron);
                foreach (var y in new[] { 0.2f, 0.85f, 1.5f, 2.1f })
                {
                    Box("Tablette", rack, new Vector3(0f, y, 0f), new Vector3(3.46f, 0.04f, 0.6f), _iron);
                    if (y > 2f) continue;
                    for (int i = 0; i < 8; i++)
                        if (_rng.NextDouble() < 0.82)
                            Box("Carton d'archives", rack, new Vector3(-1.5f + i * 0.43f, y + 0.19f, (float)_rng.NextDouble() * 0.08f - 0.04f), new Vector3(0.36f, 0.34f, 0.46f), _rng.Next(3) == 0 ? _paper : _burlap8, false, new Vector3(0f, (float)_rng.NextDouble() * 10f - 5f, 0f));
                }
                Wardrobe(w, "le placard des archives", new Vector3(2.6f, 0f, 26.45f), 0f);
                // Le nid, en hauteur : la pièce annonce l'Araignée sans la montrer.
                foreach (var (x, z) in new[] { (3.2f, 32f), (9.4f, 30f), (6f, 27.4f) })
                    Dressing.PillarWeb(w, new Vector3(x, H - 0.1f, z), x * 40f, 1.1f);
                _wing.spiderNests = Points(Group("Nids de l'Araignée", w), 0f, W(8.6f, 0f, 32.3f), W(3.2f, 0f, 32.1f), W(8.8f, 0f, 27.6f), W(5.8f, 0f, 27.9f));
            }

            static WingProp FilingCabinet(Transform w, Vector3 at, float facing)
            {
                var steel = GetMaterial("ClasseurArchives", new Color(0.25f, 0.29f, 0.26f), 0.45f);
                var root = Pivot(w, "Classeur", at, facing);
                Box("Caisse", root, new Vector3(0f, 0.68f, -0.02f), new Vector3(0.56f, 1.36f, 0.6f), steel);
                foreach (var y in new[] { 0.2f, 0.53f, 1.19f })
                {
                    Box("Façade de tiroir", root, new Vector3(0f, y, 0.285f), new Vector3(0.5f, 0.3f, 0.02f), steel, false);
                    Box("Poignée", root, new Vector3(0f, y + 0.02f, 0.305f), new Vector3(0.16f, 0.025f, 0.03f), _brass, false);
                }
                // Le tiroir qu'on ouvre : entrebâillé, son étiquette claire le fait remarquer.
                var drawer = Pivot(root, "Tiroir entrebâillé", new Vector3(0f, 0.86f, 0.32f), 0f);
                Box("Façade", drawer, Vector3.zero, new Vector3(0.5f, 0.3f, 0.025f), steel, false);
                Box("Poignée", drawer, new Vector3(0f, 0.0f, 0.025f), new Vector3(0.16f, 0.025f, 0.03f), _brass, false);
                Box("Étiquette", drawer, new Vector3(0f, 0.08f, 0.015f), new Vector3(0.18f, 0.06f, 0.006f), _paper, false);
                Box("Fond", drawer, new Vector3(0f, -0.13f, -0.22f), new Vector3(0.46f, 0.015f, 0.44f), steel, false);
                foreach (var x in new[] { -0.225f, 0.225f }) Box("Côté", drawer, new Vector3(x, -0.06f, -0.22f), new Vector3(0.015f, 0.15f, 0.44f), steel, false);
                for (int i = 0; i < 4; i++) Box("Dossier", drawer, new Vector3(0f, -0.03f, -0.3f - i * 0.035f), new Vector3(0.4f, 0.19f, 0.012f), _paper, false, new Vector3(6f, 0f, 0f));
                var col = drawer.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.02f, -0.12f);
                col.size = new Vector3(0.5f, 0.4f, 0.36f);
                var use = Use(drawer.gameObject, WingUse.Fouille, "Ouvrir le tiroir doucement");
                use.moving = drawer;
                use.openOffset = new Vector3(0f, 0f, 0.36f); // (en repère du classeur)
                use.lampPoint = Marker(drawer, "Lampe", new Vector3(0f, 0.15f, -0.13f));
                SetStaticRecursively(drawer, false);
                return use;
            }

            // ------------------------------------------------------------------
            // Lingerie : trois paniers, et la porte qui se ferme de l'extérieur
            // ------------------------------------------------------------------

            static void Laundry(Transform w, Transform doors, List<WingProp> spots)
            {
                foreach (var (x, z) in new[] { (3.9f, 34.8f), (7.8f, 36.8f), (5.6f, 38.3f) }) spots.Add(Basket(w, new Vector3(x, 0f, z)));
                // Étagères de draps, linge qui sèche.
                foreach (var y in new[] { 0.5f, 1.1f, 1.7f })
                {
                    Box("Étagère", w, new Vector3(6.2f, y, 34.35f), new Vector3(2.8f, 0.04f, 0.45f), _wood, y < 0.6f);
                    for (int i = 0; i < 6; i++)
                        if (_rng.NextDouble() < 0.8)
                            Box("Draps pliés", w, new Vector3(5.05f + i * 0.46f, y + 0.12f, 34.35f), new Vector3(0.38f, 0.2f, 0.34f), _rng.Next(4) == 0 ? _palette[2] : _linen, false);
                }
                Box("Corde à linge", w, new Vector3(5f, 2.45f, 37.6f), new Vector3(0.015f, 3.4f, 0.015f), _canvas, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var x in new[] { 2.6f, 4f, 6.8f })
                    Box("Drap qui sèche", w, new Vector3(x, 1.65f, 37.6f), new Vector3(1.1f, 1.6f, 0.02f), _linen, false, new Vector3(0f, x * 3f - 12f, 0f));

                const float width = Door - 0.04f, height = 2.3f;
                var pivot = Pivot(doors, "Porte de la lingerie (aile)", new Vector3(1.5f, 0f, 36.5f - Door / 2f + 0.02f), 0f);
                Box("Battant", pivot, new Vector3(0f, height / 2f, width / 2f), new Vector3(0.07f, height, width), _wood);
                Box("Panneau", pivot, new Vector3(0f, 1.2f, width / 2f), new Vector3(0.09f, 1.6f, width - 0.4f), _wainscot, false);
                foreach (var s in new[] { -1f, 1f })
                    Box("Poignée", pivot, new Vector3(s * 0.07f, 1.05f, width - 0.15f), new Vector3(0.05f, 0.05f, 0.12f), _gold, false);
                var lockLamp = Box("Verrou", pivot, new Vector3(-0.07f, 1.25f, width - 0.15f), new Vector3(0.05f, 0.08f, 0.08f), _glow, false);
                SetStaticRecursively(pivot, false);
                var door = pivot.gameObject.AddComponent<LaundryDoor>();
                door.openEuler = new Vector3(0f, 95f, 0f); // vers l'intérieur : le couloir reste libre
                door.lockLamp = lockLamp.GetComponent<Renderer>();
                var audio = pivot.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1.5f, 15f);
                door.audioSource = audio;
            }

            static WingProp Basket(Transform w, Vector3 at)
            {
                var root = Pivot(w, "Panier à linge", at, 0f);
                Box("Osier", root, new Vector3(0f, 0.33f, 0f), new Vector3(0.75f, 0.33f, 0.75f), _wicker, false, null, PrimitiveType.Cylinder);
                Box("Bord", root, new Vector3(0f, 0.66f, 0f), new Vector3(0.8f, 0.025f, 0.8f), _wood, false, null, PrimitiveType.Cylinder);
                var col = root.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.48f, 0f);
                col.size = new Vector3(0.76f, 0.96f, 0.76f);
                Box("Linge", root, new Vector3(0f, 0.68f, 0f), new Vector3(0.66f, 0.12f, 0.66f), _linen, false, null, PrimitiveType.Sphere);
                var sheet = Pivot(root, "Drap en boule", new Vector3(0f, 0.76f, 0f), 0f);
                Box("Drap", sheet, Vector3.zero, new Vector3(0.55f, 0.3f, 0.5f), _linen, false, new Vector3(0f, 20f, 6f), PrimitiveType.Sphere);
                Box("Pli", sheet, new Vector3(0.12f, 0.06f, 0.08f), new Vector3(0.34f, 0.22f, 0.3f), _linen, false, new Vector3(10f, 0f, 24f), PrimitiveType.Sphere);
                var use = Use(root.gameObject, WingUse.Fouille, "Fouiller le panier");
                use.laundry = true;
                use.moving = sheet;
                use.openOffset = new Vector3(0.62f, -0.6f, 0.1f); // le drap tombe à côté
                use.openEuler = new Vector3(0f, 40f, -50f);
                use.lampPoint = Marker(root, "Lampe", new Vector3(0f, 0.95f, 0f));
                use.lampPoint.localRotation = Quaternion.Euler(0f, 180f, 0f);
                SetStaticRecursively(sheet, false);
                return use;
            }

            // ------------------------------------------------------------------
            // Les trois lampes de mineur, le fantôme du directeur
            // ------------------------------------------------------------------

            static void MinerLamps(Transform w)
            {
                _wing.lamps = new Transform[3];
                _wing.flames = new GameObject[3];
                var flameMat = GetMaterial("FlammeLampeMineur", new Color(1f, 0.8f, 0.45f), 0.3f, new Color(4f, 2.5f, 0.9f));
                var glass = Level6Builder.Transparent("VerreLampeMineur", new Color(0.75f, 0.78f, 0.7f, 0.22f), 0.95f);
                for (int i = 0; i < 3; i++)
                {
                    // Accrochée par le haut (y 0 = l'anneau).
                    var lamp = Pivot(w, "Lampe de mineur n° " + GameManager.MinerLampNumbers[i], new Vector3(0f, -10f, 33f), 0f);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k / 8f * Mathf.PI * 2f;
                        Box("Anneau", lamp, new Vector3(Mathf.Cos(a) * 0.028f, -0.02f + Mathf.Sin(a) * 0.028f, 0f), new Vector3(0.007f, 0.013f, 0.007f), _iron, false, new Vector3(0f, 0f, a * Mathf.Rad2Deg), PrimitiveType.Cylinder);
                    }
                    Box("Chapiteau", lamp, new Vector3(0f, -0.075f, 0f), new Vector3(0.085f, 0.025f, 0.085f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Couronne", lamp, new Vector3(0f, -0.1f, 0f), new Vector3(0.115f, 0.008f, 0.115f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Verre", lamp, new Vector3(0f, -0.155f, 0f), new Vector3(0.085f, 0.05f, 0.085f), glass, false, null, PrimitiveType.Cylinder);
                    for (int k = 0; k < 4; k++)
                    {
                        float a = (k + 0.5f) * Mathf.PI / 2f;
                        Box("Tige", lamp, new Vector3(Mathf.Cos(a) * 0.05f, -0.155f, Mathf.Sin(a) * 0.05f), new Vector3(0.007f, 0.055f, 0.007f), _brass, false, null, PrimitiveType.Cylinder);
                    }
                    Box("Réservoir", lamp, new Vector3(0f, -0.245f, 0f), new Vector3(0.12f, 0.04f, 0.12f), _brass, false, null, PrimitiveType.Cylinder);
                    // Le numéro, gros et net : c'est la clé de l'énigme.
                    Box("Jeton", lamp, new Vector3(0f, -0.245f, 0.061f), new Vector3(0.1f, 0.066f, 0.008f), _paper, false);
                    Label3D(lamp, "N° " + GameManager.MinerLampNumbers[i], new Vector3(0f, -0.245f, 0.067f), 0f, 0.0056f, new Color(0.12f, 0.06f, 0.03f));
                    var flame = Pivot(lamp, "Flamme", new Vector3(0f, -0.155f, 0f), 0f);
                    Box("Flamme", flame, Vector3.zero, new Vector3(0.035f, 0.07f, 0.035f), flameMat, false, null, PrimitiveType.Sphere);
                    var light = PointLight(flame, "Lueur de la lampe", new Vector3(0f, 0.02f, 0.2f), new Color(1f, 0.72f, 0.38f), 1.3f, 4f, false);
                    var flicker = light.gameObject.AddComponent<FlickeringLight>();
                    flicker.baseIntensity = light.intensity;
                    flicker.flickerAmount = 0.15f;
                    flicker.flickerSpeed = 4f;
                    flicker.blackoutChance = 0f;
                    SetStaticRecursively(lamp, false);
                    _wing.lamps[i] = lamp;
                    _wing.flames[i] = flame.gameObject;
                }
            }

            static Material Ghostly(string name, Color color, Color glow)
            {
                var m = Level6Builder.Transparent(name, color, 0.3f);
                m.SetFloat("_ZWrite", 1f); // une seule silhouette : on ne voit pas ses membres les uns à travers les autres
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", glow);
                return m;
            }

            static void DirectorGhost(Transform w)
            {
                var pale = Ghostly("FantomeDirecteurPale", new Color(0.72f, 0.85f, 0.86f, 0.6f), new Color(0.12f, 0.2f, 0.21f));
                var suit = Ghostly("FantomeDirecteurCostume", new Color(0.2f, 0.28f, 0.34f, 0.55f), new Color(0.02f, 0.045f, 0.06f));
                var go = new GameObject("Fantôme du directeur");
                go.transform.SetParent(w, false);
                go.transform.localPosition = new Vector3(0f, -10f, 33f);
                var rig = Level4Builder.BuildFigure(go.transform, suit, suit, pale, suit, suit);
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    if (t != null && t.name is "Haut (nœud)" or "Haut (ceinture nouée)" or "Haut (pan du peignoir)") t.gameObject.SetActive(false);
                // Plastron, nœud papillon, moustache, haut-de-forme : la silhouette du portrait.
                Visual(PrimitiveType.Cube, "Plastron", rig.torso, new Vector3(0f, 0.28f, 0.112f), new Vector3(0.11f, 0.3f, 0.02f), pale);
                Visual(PrimitiveType.Cube, "Nœud papillon", rig.torso, new Vector3(0f, 0.43f, 0.12f), new Vector3(0.1f, 0.035f, 0.02f), suit);
                foreach (var x in new[] { -0.03f, 0.03f })
                    Visual(PrimitiveType.Capsule, "Moustache", rig.head, new Vector3(x, 0.074f, 0.112f), new Vector3(0.018f, 0.032f, 0.016f), suit, new Vector3(0f, 0f, x < 0f ? -68f : 68f));
                Visual(PrimitiveType.Cylinder, "Haut-de-forme", rig.head, new Vector3(0f, 0.31f, -0.005f), new Vector3(0.2f, 0.12f, 0.21f), suit);
                Visual(PrimitiveType.Cylinder, "Bord du chapeau", rig.head, new Vector3(0f, 0.2f, 0f), new Vector3(0.31f, 0.01f, 0.32f), suit);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial != pale && r.sharedMaterial != suit) r.sharedMaterial = r.name.StartsWith("Blanc") ? pale : suit;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                SetStaticRecursively(go.transform, false);
                _wing.ghost = rig;
                _wing.ghostLight = PointLight(w, "Lueur du fantôme", new Vector3(0f, -10f, 33f), new Color(0.6f, 0.85f, 0.9f), 1.6f, 4.5f, false);
                var g = Group("Apparitions du fantôme", w);
                _wing.ghostFrom = new[] { Haunt(g, "Au fond du couloir", -1.25f, 40.6f, 90f), Haunt(g, "Derrière la vitre", -0.75f, 32.6f, -90f), Haunt(g, "Devant le cabinet", -6f, 32.7f, 0f) };
                _wing.ghostTo = new[] { Haunt(g, "Au fond (arrivée)", 1.25f, 40.6f, 90f), _wing.ghostFrom[1], _wing.ghostFrom[2] };
            }

            static Transform Haunt(Transform parent, string name, float x, float z, float yaw)
            {
                var m = Marker(parent, name, new Vector3(x, 0f, z));
                m.localRotation = Quaternion.Euler(0f, yaw, 0f);
                return m;
            }
        }
    }
}
