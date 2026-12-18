using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 9 : le Balcon et la Cabine de projection (z + 1050), d'après le plan, la coupe et la planche des objets
        /// de Claude Design (09/12). Repère local : y = 0 au premier rang du balcon (6 m au-dessus du parterre) ;
        /// l'écran est vers +z, à 24 m du bord du balcon. Le balcon est en arc de cercle (centre en x 0, z 20) :
        ///   8 rangs de 0,90 m (+0,38 m chacun), promenoir (1,4 m), puis le couloir circulaire (2,2 m) et ses pièces :
        ///   vestiaire, placard des ouvreuses, cabine de projection (plancher +1,2 m), placard, chambre forte des bobines,
        ///   et aux deux bouts l'arrivée (passerelle du Level 8) et la sortie (console du camion).
        /// Le sol du balcon est une pente invisible (les rangs se montent sans sauter) ; les dossiers des fauteuils
        /// arrêtent les joueurs (on passe par les allées ou en longeant un rang), pas les Spectateurs.
        /// </summary>
        static partial class Level9Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 1050f);
            const float CenterZ = 20f, Front = 20f, RowDepth = 0.9f, RowRise = 0.38f, Half = 27f;
            const float Promenoir = 27.2f, Back = 28.6f, Outer = 30.8f, CorridorEnd = 42f;
            const float Deck = 2.66f, CorridorH = 2.3f, Ceiling = 6.5f, Parterre = -6f;

            static Material _velvet, _gilt, _carpet9, _tapestry, _mahogany, _screenMat, _beamMat, _blackMat, _projGreen,
                _chrome, _tin, _nitrate, _flame, _extRed, _vhsBlack, _label, _faceMat, _suit, _shirt, _dress, _hair, _glove, _skin,
                _ghost, _ghostVisor, _steel9;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            /// <summary>Point (local) au rayon r et à l'angle a (degrés, 0 = axe du balcon, + vers l'est).</summary>
            static Vector3 P(float r, float a, float y)
            {
                float rad = a * Mathf.Deg2Rad;
                return new Vector3(r * Mathf.Sin(rad), y, CenterZ - r * Mathf.Cos(rad));
            }

            /// <summary>Orientation dont l'axe +z part vers l'extérieur de l'arc (dos à l'écran).</summary>
            static float Out(float a) => 180f - a;

            static void CreateMaterials9()
            {
                _velvet = GetMaterial("VeloursBalcon", Color.white, 0.2f);
                DesignTexture(_velvet, "L9_velours", 0.5f);
                _gilt = GetMaterial("DorureBalcon", Color.white, 0.6f);
                DesignTexture(_gilt, "L9_dorure", 0.5f);
                _carpet9 = GetMaterial("MoquetteBalcon", Color.white, 0.1f);
                DesignTexture(_carpet9, "L9_moquette", 1f, new Color(0.8f, 0.8f, 0.8f));
                _tapestry = GetMaterial("TapisserieCouloir", Color.white, 0.15f);
                DesignTexture(_tapestry, "L9_tapisserie", 0.6f);
                _mahogany = GetMaterial("AcajouBalcon", Color.white, 0.45f);
                DesignTexture(_mahogany, "L9_acajou", 1f);
                _screenMat = Level6Builder.Unlit("EcranCinema", Color.white);
                _beamMat = Additive("FaisceauProjecteur", new Color(0.55f, 0.62f, 0.75f, 0.035f));
                _blackMat = GetMaterial("NoirSalle", new Color(0.02f, 0.02f, 0.02f), 0.1f);
                _projGreen = GetMaterial("ProjecteurVert", Level6Builder.Hex("2E3A33"), 0.45f);
                _chrome = GetMaterial("ChromeProjecteur", Level6Builder.Hex("B8BCC0"), 0.85f);
                _tin = GetMaterial("BoiteBobine", Level6Builder.Hex("5C6B5E"), 0.5f);
                _nitrate = GetMaterial("EtiquetteNitrate", Level6Builder.Hex("B03A2E"), 0.3f);
                _flame = GetMaterial("FlammeNitrate", Level6Builder.Hex("FF8A20"), 0.2f, Level6Builder.Hex("FF8A20") * 4f);
                _extRed = GetMaterial("Extincteur1956", Level6Builder.Hex("B3261E"), 0.55f);
                _vhsBlack = GetMaterial("CassetteVHS", Level6Builder.Hex("141414"), 0.5f);
                _label = GetMaterial("EtiquetteVHS", Level6Builder.Hex("EFE8D6"), 0.1f);
                _faceMat = GetMaterial("VisageSpectateur", new Color(0.92f, 0.94f, 1f), 0.9f, new Color(0.6f, 0.65f, 0.8f));
                _suit = GetMaterial("SmokingNoir", Level6Builder.Hex("23242A"), 0.35f);
                _shirt = GetMaterial("PlastronBlanc", Level6Builder.Hex("E8E4DA"), 0.2f);
                _dress = GetMaterial("RobeBordeaux", Level6Builder.Hex("5E1A22"), 0.35f);
                _hair = GetMaterial("CheveuxSpectateur", Level6Builder.Hex("2A2320"), 0.3f);
                _glove = GetMaterial("GantsBlancs", Level6Builder.Hex("ECE9E2"), 0.2f);
                _skin = GetMaterial("PeauPale", Level6Builder.Hex("C9BCA8"), 0.3f);
                _ghost = Level6Builder.Transparent("RefletProjectionniste", new Color(0.45f, 0.45f, 0.42f, 0.38f), 0.2f);
                _ghostVisor = Level6Builder.Transparent("VisiereCelluloid", new Color(0.2f, 0.6f, 0.35f, 0.45f), 0.8f);
                _steel9 = GetMaterial("AcierChambreForte", new Color(0.35f, 0.37f, 0.38f), 0.6f);
            }

            /// <summary>Matériau sans éclairage, transparent et additif (le faisceau du projecteur).</summary>
            internal static Material Additive(string name, Color color)
            {
                string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 2f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_Cull", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            static readonly List<Vector3> Loot = new();

            public static void Build(LevelLayout level1)
            {
                CreateMaterials9();
                Loot.Clear();
                var root = new GameObject("Le Balcon - Level 9").transform;
                root.position = Origin;
                var points = new GameObject("LevelLayout - Level 9 (points)").transform;
                var hall = Group("Salle", root);
                var balcony = Group("Balcon", root);
                var seats = Group("Fauteuils", root);
                var corridor = Group("Couloir et pièces", root);
                var lights = Group("Lumières", root);
                var doors = Group("Portes", root);
                var visuals = root.gameObject.AddComponent<CinemaVisuals>();

                var house = BuildHall(hall, lights, visuals);
                BuildBalcony(balcony, lights);
                var (spectatorSeats, forcedSeats) = BuildSeats(seats, points);
                BuildCorridor(corridor, lights);
                var (projector, cabinBounds, lens) = BuildCabin(corridor, lights, visuals);
                BuildRooms(corridor, lights, visuals);
                BuildProjectionist(root, visuals);
                visuals.houseLights = house.ToArray();

                // Le faisceau : de l'objectif au centre de l'écran.
                var screenCenter = new Vector3(0f, Parterre + 4.5f, 24f); // écran agrandi (11 × 8,25 m) : il doit dominer la vue du balcon
                BuildBeam(hall, lens, screenCenter, visuals);

                // Les appliques du pack ont des collisions qui dépassent du mur à hauteur de tête : on les retire.
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Applique") foreach (var col in t.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);

                DressBalcony(root);

                BuildLayout9(level1, root, doors, points, seats, projector, cabinBounds, root.TransformPoint(lens),
                    root.TransformPoint(screenCenter), spectatorSeats, forcedSeats);
            }

            // ==================================================================
            // La salle (décor vu du balcon) : parterre vide, scène, écran, rideau
            // ==================================================================

            static List<Light> BuildHall(Transform hall, Transform lights, CinemaVisuals visuals)
            {
                var house = new List<Light>();
                // Murs et plafond de la salle.
                var walls = Group("Murs de la salle", hall);
                walls.localPosition = new Vector3(0f, Parterre, 0f);
                _wallMat = _tapestry;
                _wallHeight = 14f;
                // Les murs latéraux croisent le couloir du balcon vers ±30° (z de -7,4 à -2,2), puis le vestiaire et la
                // chambre forte (z de -12 à -7,4) : là, ils s'arrêtent sous le plancher du balcon et reprennent au-dessus
                // du plafond (sinon un mur coupait ces deux pièces). Le mur du fond (z = -12) ne monte
                // que jusqu'au balcon, sinon il coupe l'escalier de la cabine.
                foreach (var x in new[] { -15.2f, 15.2f }) WallZ(walls, x, -2.2f, 34f);
                WallX(walls, 34f, -15.2f, 15.2f);
                var under = Group("Murs sous le balcon", hall);
                under.localPosition = new Vector3(0f, Parterre, 0f);
                _wallHeight = Deck - Parterre - 0.05f;
                WallX(under, -12f, -15.2f, 15.2f);
                foreach (var x in new[] { -15.2f, 15.2f }) WallZ(under, x, -12f, -2.2f);
                var above = Group("Murs au-dessus du couloir", hall);
                above.localPosition = new Vector3(0f, Deck + CorridorH + 0.1f, 0f);
                _wallHeight = Parterre + 14f - (Deck + CorridorH + 0.1f);
                foreach (var x in new[] { -15.2f, 15.2f }) WallZ(above, x, -12f, -2.2f);
                _wallHeight = 14f;
                Box("Plafond de la salle", hall, new Vector3(0f, Parterre + 14.1f, 11f), new Vector3(30.6f, 0.2f, 46f), _blackMat);
                for (float z = -8f; z < 34f; z += 6f)
                    Box("Caisson doré", hall, new Vector3(0f, Parterre + 13.85f, z), new Vector3(30f, 0.3f, 0.4f), _gilt, false);
                // Parterre : 14 rangs vides.
                Box("Parterre", hall, new Vector3(0f, Parterre - 0.1f, 11f), new Vector3(30.4f, 0.2f, 46f), _carpet9);
                for (int i = 0; i < 14; i++)
                {
                    float z = 1.5f + i * 1.45f;
                    foreach (var (x0, x1) in new[] { (-13f, -6.2f), (-5f, 5f), (6.2f, 13f) })
                    {
                        Box("Rang du parterre (assises)", hall, new Vector3((x0 + x1) / 2f, Parterre + 0.42f, z), new Vector3(x1 - x0, 0.1f, 0.45f), _velvet, false);
                        Box("Rang du parterre (dossiers)", hall, new Vector3((x0 + x1) / 2f, Parterre + 0.7f, z - 0.25f), new Vector3(x1 - x0, 0.55f, 0.07f), _velvet, false);
                    }
                }
                // Scène, cadre de scène, rideau fermé, écran.
                Box("Scène", hall, new Vector3(0f, Parterre + 0.5f, 29f), new Vector3(26f, 1f, 10f), _mahogany);
                Box("Rideau fermé", hall, new Vector3(0f, Parterre + 6f, 24.8f), new Vector3(22f, 10f, 0.3f), _velvet, false);
                for (int i = 0; i < 22; i++)
                    Box("Pli du rideau", hall, new Vector3(-10.5f + i, Parterre + 6f, 24.62f), new Vector3(0.35f, 10f, 0.12f), _velvet, false, null, PrimitiveType.Cylinder);
                foreach (var x in new[] { -12.3f, 12.3f })
                    Box("Pilastre doré", hall, new Vector3(x, Parterre + 6f, 24.3f), new Vector3(1.2f, 12f, 0.6f), _gilt, false);
                Box("Fronton doré", hall, new Vector3(0f, Parterre + 11.6f, 24.3f), new Vector3(25.8f, 1.6f, 0.6f), _gilt, false);
                Label3D(hall, "THÉÂTRE VALCOURT", new Vector3(0f, Parterre + 11.6f, 23.95f), 180f, 0.09f, new Color(0.35f, 0.22f, 0.05f));
                foreach (var x in new[] { -8.4f, 8.4f })
                    Box("Tenture", hall, new Vector3(x, Parterre + 5f, 23.6f), new Vector3(4.4f, 10f, 0.25f), _velvet, false);
                Box("Cache noir de l'écran", hall, new Vector3(0f, Parterre + 4.5f, 23.98f), new Vector3(12f, 9.3f, 0.05f), _blackMat, false);
                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screen.name = "Écran (film de 1957)";
                Object.DestroyImmediate(screen.GetComponent<Collider>());
                screen.transform.SetParent(hall, false);
                screen.transform.localPosition = new Vector3(0f, Parterre + 4.5f, 23.94f);
                screen.transform.localScale = new Vector3(11f, 8.25f, 1f);
                screen.GetComponent<Renderer>().sharedMaterial = _screenMat;
                visuals.screen = screen.GetComponent<Renderer>();
                // Les deux ronds blancs de changement de bobine (en haut à droite vu du balcon).
                var dots = new List<GameObject>();
                foreach (var y in new[] { 1.05f })
                {
                    var dot = Visual(PrimitiveType.Sphere, "Rond de changement de bobine", hall, new Vector3(4.75f, Parterre + 4.5f + 3.5f * y / 1.05f, 23.9f), new Vector3(0.3f, 0.3f, 0.01f), Level6Builder.Unlit("RondBlanc", Color.white));
                    dot.SetActive(false);
                    dots.Add(dot);
                }
                visuals.cueDots = dots.ToArray();
                // L'écran éclaire la salle et les visages.
                var spotGo = new GameObject("Lumière de l'écran");
                spotGo.transform.SetParent(lights, false);
                spotGo.transform.localPosition = new Vector3(0f, Parterre + 4.5f, 23f);
                spotGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.1f, -1f));
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(0.78f, 0.84f, 1f);
                spot.intensity = 140f;
                spot.range = 56f;
                spot.spotAngle = 75f;
                visuals.screenLight = spot;
                // Lumières de la salle (éteintes pendant la séance, à moitié quand le film s'arrête).
                foreach (var x in new[] { -14.2f, 14.2f })
                    for (float z = -4f; z <= 22f; z += 6.5f)
                        house.Add(PointLight(lights, "Applique de la salle", new Vector3(x, Parterre + 7f, z), new Color(1f, 0.75f, 0.45f), 5f, 14f, false));
                house.Add(PointLight(lights, "Plafonnier du balcon", P(24f, -12f, Ceiling - 0.4f), new Color(1f, 0.75f, 0.45f), 5f, 12f, false));
                house.Add(PointLight(lights, "Plafonnier du balcon", P(24f, 12f, Ceiling - 0.4f), new Color(1f, 0.75f, 0.45f), 5f, 12f, false));
                // Toujours là : un peu de lumière rasante pour deviner les rangs.
                PointLight(lights, "Veilleuse du balcon (ouest)", P(27.9f, -26f, Deck + 0.4f), new Color(0.9f, 0.55f, 0.3f), 1.2f, 7f, false);
                PointLight(lights, "Veilleuse du balcon (est)", P(27.9f, 26f, Deck + 0.4f), new Color(0.9f, 0.55f, 0.3f), 1.2f, 7f, false);
            // Reflet de l'écran sur le balcon (on devine les rangs et les silhouettes), et la rampe de la scène.
            foreach (var a in new[] { -16f, 0f, 16f })
                PointLight(lights, "Reflet de l'écran", P(21.5f, a, 3.4f), new Color(0.55f, 0.62f, 0.85f), 2.4f, 10f, false);
            foreach (var x in new[] { -9f, 0f, 9f })
                PointLight(lights, "Rampe de la scène", new Vector3(x, Parterre + 1.6f, 22.6f), new Color(1f, 0.55f, 0.35f), 4f, 10f, false);
                return house;
            }

            static void BuildBeam(Transform hall, Vector3 lens, Vector3 screenCenter, CinemaVisuals visuals)
            {
                // Le cône de lumière (maillage tronqué), et le vrai projecteur de lumière (avec ombres : les joueurs
                // debout dans le faisceau projettent leur ombre sur l'écran).
                var beam = new GameObject("Faisceau du projecteur");
                beam.transform.SetParent(hall, false);
                beam.transform.localPosition = lens;
                beam.transform.localRotation = Quaternion.LookRotation(screenCenter - lens);
                float len = Vector3.Distance(lens, screenCenter);
                beam.AddComponent<MeshFilter>().sharedMesh = Frustum(0.08f, 4.1f, len);
                var mr = beam.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _beamMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                visuals.beam = beam;
                // De la poussière qui danse dans la lumière, tout le long du faisceau.
                var motes = new GameObject("Poussière du faisceau");
                motes.transform.SetParent(beam.transform, false);
                var ps = motes.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 10f);
                main.startSpeed = 0.04f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
                main.startColor = new Color(0.75f, 0.83f, 1f, 1f);
                main.maxParticles = 420;
                main.prewarm = true;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                var emission = ps.emission;
                emission.rateOverTime = 55f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.ConeVolume;
                shape.angle = Mathf.Atan2(3.8f, len) * Mathf.Rad2Deg;
                shape.radius = 0.1f;
                shape.length = len * 0.92f;
                var drift = ps.noise;
                drift.enabled = true;
                drift.strength = 0.12f;
                drift.frequency = 0.25f;
                var dustRenderer = motes.GetComponent<ParticleSystemRenderer>();
                dustRenderer.sharedMaterial = Additive("PoussiereFaisceau", new Color(0.75f, 0.83f, 1f, 0.45f));
                dustRenderer.maxParticleSize = 0.0035f; // de près, un grain reste un grain
                dustRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var lightGo = new GameObject("Lumière du projecteur");
                lightGo.transform.SetParent(hall, false);
                lightGo.transform.localPosition = lens;
                lightGo.transform.localRotation = beam.transform.localRotation;
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Spot;
                l.color = new Color(0.85f, 0.9f, 1f);
                l.intensity = 40f;
                l.range = len + 6f;
                l.spotAngle = 16f;
                l.shadows = LightShadows.Soft;
                visuals.beamLight = l;
            }

            static Mesh Frustum(float r0, float r1, float length)
            {
                const string path = "Assets/_HotelDeNuit/Materials/FaisceauProjecteur_Maillage.asset";
                AssetDatabase.DeleteAsset(path);
                const int sides = 20;
                var v = new List<Vector3>();
                var t = new List<int>();
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2f / sides;
                    v.Add(new Vector3(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, 0f));
                    v.Add(new Vector3(Mathf.Cos(a) * r1 * 1.33f, Mathf.Sin(a) * r1, length));
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = i * 2, b = (i + 1) % sides * 2;
                    t.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 });
                }
                var mesh = new Mesh { name = "Faisceau" };
                mesh.SetVertices(v);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            // ==================================================================
            // Le balcon : rangs en arc, pente invisible, garde-corps, promenoir
            // ==================================================================

            /// <summary>Bande en arc (anneau entre r0 et r1, de a0 à a1), dessus à la hauteur y.</summary>
            static void ArcBand(Transform parent, string name, float r0, float r1, float a0, float a1, float top, float thickness, Material mat, bool collider)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 4f));
                float step = (a1 - a0) / n;
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + step * (i + 0.5f);
                    float chord = 2f * r1 * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) + 0.06f;
                    var p = Pivot(parent, name, P((r0 + r1) / 2f, a, top - thickness / 2f), Out(a));
                    Box(name, p, Vector3.zero, new Vector3(chord, thickness, r1 - r0), mat, collider);
                }
            }

            /// <summary>Mur en arc au rayon r (base y0), avec des ouvertures (angle du centre, largeur en m).</summary>
            static void ArcWall(Transform parent, float r, float a0, float a1, float y0, float height, params Vector2[] openings)
            {
                _wallHeight = height;
                var cuts = new List<(float, float)>();
                foreach (var o in openings)
                {
                    float half = o.y / 2f / r * Mathf.Rad2Deg;
                    cuts.Add((o.x - half, o.x + half));
                }
                cuts.Sort((x, y) => x.Item1.CompareTo(y.Item1));
                float cursor = a0;
                foreach (var (c0, c1) in cuts)
                {
                    ArcWallSpan(parent, r, cursor, c0, y0);
                    cursor = c1;
                }
                ArcWallSpan(parent, r, cursor, a1, y0);
            }

            static void ArcWallSpan(Transform parent, float r, float a0, float a1, float y0)
            {
                if (a1 - a0 < 0.1f) return;
                int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / 5f));
                float step = (a1 - a0) / n;
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + step * (i + 0.5f);
                    float chord = 2f * r * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) + 0.04f;
                    WallSegment(parent, P(r, a, y0), chord, Out(a) - 180f);
                }
            }

            static void BuildBalcony(Transform b, Transform lights)
            {
                // Rangs (visuels) : marches recouvertes de moquette.
                for (int i = 0; i < 8; i++)
                {
                    float r0 = Front + i * RowDepth;
                    ArcBand(b, "Rang " + (i + 1), r0, r0 + RowDepth, -Half, Half, i * RowRise, 0.6f, _carpet9, false);
                    ArcBand(b, "Nez de marche", r0 - 0.02f, r0 + 0.04f, -Half, Half, i * RowRise + 0.01f, 0.05f, _gilt, false);
                }
                // Sol réel : bande plate devant le premier rang, pente invisible jusqu'au milieu du 8e rang, puis plat.
                ArcBand(b, "Sol du premier rang", Front, Front + 0.45f, -Half, Half, 0f, 0.3f, _carpet9, true);
                float r0s = Front + 0.45f, r1s = Front + 7.5f * RowDepth - 0.0f, rise = 7f * RowRise;
                float slope = Mathf.Atan2(rise, r1s - r0s) * Mathf.Rad2Deg;
                float len = Mathf.Sqrt(rise * rise + (r1s - r0s) * (r1s - r0s));
                int n = Mathf.CeilToInt(2f * Half / 3f);
                float step = 2f * Half / n;
                for (int i = 0; i < n; i++)
                {
                    float a = -Half + step * (i + 0.5f);
                    float chord = 2f * r1s * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) + 0.08f;
                    var p = Pivot(b, "Pente du balcon", P((r0s + r1s) / 2f, a, rise / 2f), Out(a));
                    var box = Box("Pente (invisible)", p, new Vector3(0f, -0.12f, 0f), new Vector3(chord, 0.2f, len), _carpet9, true, new Vector3(-slope, 0f, 0f));
                    box.GetComponent<Renderer>().enabled = false;
                }
                ArcBand(b, "Promenoir", r1s, Back, -Half, Half, Deck, 0.3f, _carpet9, true);
                // Garde-corps doré à l'avant, et une barrière invisible (on ne saute pas dans la salle).
                ArcBand(b, "Garde-corps du balcon", Front - 0.25f, Front - 0.02f, -Half, Half, 1f, 1.25f, _gilt, true);
                ArcBand(b, "Main courante", Front - 0.3f, Front + 0.03f, -Half, Half, 1.04f, 0.08f, _velvet, false);
                ArcBand(b, "Soubassement du balcon", Front - 0.3f, Front, -Half, Half, -0.25f, 1.1f, _gilt, false);
                for (int i = 0; i < n; i++)
                {
                    float a = -Half + step * (i + 0.5f);
                    var p = Pivot(b, "Barrière invisible", P(Front - 0.15f, a, 2f), Out(a));
                    Box("Barrière", p, Vector3.zero, new Vector3(2f * Front * Mathf.Sin(step * 0.5f * Mathf.Deg2Rad) + 0.1f, 2f, 0.1f), _carpet9).GetComponent<Renderer>().enabled = false;
                }
                // Murs latéraux (le long des rayons) et plafond du balcon.
                _wallMat = _tapestry;
                foreach (var a in new[] { -Half, Half })
                {
                    _wallHeight = Ceiling + 1.2f;
                    WallSegment(b, P((Front + Back) / 2f, a, -1.2f), Back - Front, Out(a) - 90f);
                }
                ArcBand(b, "Plafond du balcon", Front - 0.3f, Back + 0.1f, -Half - 1f, Half + 1f, Ceiling + 0.2f, 0.2f, _blackMat, true);
                ArcBand(b, "Moulure dorée du plafond", Front - 0.35f, Front - 0.05f, -Half, Half, Ceiling, 0.25f, _gilt, false);
                // Mur du fond (vers le couloir) : trois vomitoires fermés par des portières de velours.
                _wallMat = _mahogany;
                ArcWall(b, Back, -Half, Half, Deck, CorridorH, new Vector2(-18f, 1.4f), new Vector2(0f, 1.4f), new Vector2(18f, 1.4f));
                foreach (var a in new[] { -18f, 0f, 18f })
                {
                    float half = 0.7f / Back * Mathf.Rad2Deg;
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var p = Pivot(b, "Portière de velours", P(Back - 0.15f, a + s * half * 0.75f, Deck), Out(a));
                        Box("Portière (repliée)", p, new Vector3(0f, 1.1f, 0f), new Vector3(0.3f, 2.2f, 0.12f), _velvet, false);
                    }
                    Label3D(b, a == 0f ? "COULOIR · CABINE" : "COULOIR", P(Back - 0.12f, a, Deck + 2.15f) , Out(a) - 180f, 0.008f, new Color(0.9f, 0.75f, 0.4f));
                }
                Lamp("Lustre du balcon", b, P(24f, 0f, Ceiling - 0.3f), 0.6f, 6f, false);
            }

            // ==================================================================
            // Les fauteuils, les Spectateurs (36), les fauteuils vides « assis de force » (6)
            // ==================================================================

            static (Transform[], Transform[]) BuildSeats(Transform seats, Transform points)
            {
                float dA = 0.55f / (Front + 0.5f) * Mathf.Rad2Deg;
                float aisle = 1.2f / (Front + 0.5f) * Mathf.Rad2Deg;
                var angles = new List<float>();
                for (int k = 0; k < 10; k++) angles.Add((k - 4.5f) * dA);
                float edge = 5f * dA + aisle;
                for (int j = 0; j < 8; j++) { angles.Add(-(edge + (j + 0.5f) * dA)); angles.Add(edge + (j + 0.5f) * dA); }
                angles.Sort();

                var all = new List<(int row, float a, Transform t)>();
                for (int i = 0; i < 8; i++)
                    foreach (var a in angles)
                    {
                        float r = Front + i * RowDepth + 0.5f;
                        var p = Pivot(seats, "Fauteuil R" + (i + 1), P(r, a, i * RowRise), -a);
                        Seat(p);
                        all.Add((i, a, p));
                    }

                // 36 Spectateurs, surtout au centre et vers le fond ; 6 fauteuils vides au milieu d'eux.
                var rng = new System.Random(1957);
                var spectators = new List<Transform>();
                var forced = new List<Transform>();
                var taken = new HashSet<int>();
                int guard = 0;
                while (spectators.Count < 36 && guard++ < 5000)
                {
                    int idx = rng.Next(all.Count);
                    if (taken.Contains(idx)) continue;
                    var (row, a, t) = all[idx];
                    float w = (Mathf.Abs(a) < 8f ? 0.75f : 0.35f) * (row >= 2 ? 1f : 0.45f);
                    if (rng.NextDouble() > w) continue;
                    taken.Add(idx);
                    spectators.Add(Point(points, "Fauteuil du Spectateur " + spectators.Count, t.position, t.eulerAngles.y));
                }
                guard = 0;
                while (forced.Count < 6 && guard++ < 5000)
                {
                    int idx = rng.Next(all.Count);
                    if (taken.Contains(idx)) continue;
                    var (row, a, t) = all[idx];
                    if (row < 2 || row > 6 || Mathf.Abs(a) > 18f) continue;
                    taken.Add(idx);
                    forced.Add(Point(points, "Fauteuil vide (assis de force) " + forced.Count, t.position + Vector3.up * 0.05f, t.eulerAngles.y));
                }
                return (spectators.ToArray(), forced.ToArray());
            }

            static void Seat(Transform p)
            {
                Box("Assise", p, new Vector3(0f, 0.42f, 0.02f), new Vector3(0.5f, 0.1f, 0.44f), _velvet, false);
                // Sans collision : on passe entre les rangs librement (avec, le passage faisait 73 cm pour un joueur de 70 cm).
                Box("Dossier", p, new Vector3(0f, 0.68f, -0.24f), new Vector3(0.5f, 0.55f, 0.06f), _velvet, false, new Vector3(-8f, 0f, 0f));
                Box("Accoudoir", p, new Vector3(0.27f, 0.58f, -0.02f), new Vector3(0.05f, 0.04f, 0.42f), _mahogany, false);
                Box("Pied", p, new Vector3(0.27f, 0.28f, -0.05f), new Vector3(0.05f, 0.56f, 0.3f), _blackMat, false);
            }

            // ==================================================================
            // Le couloir circulaire
            // ==================================================================

            static void BuildCorridor(Transform c, Transform lights)
            {
                ArcBand(c, "Sol du couloir", Back, Outer, -CorridorEnd, CorridorEnd, Deck, 0.3f, _carpet9, true);
                ArcBand(c, "Plafond du couloir", Back - 0.1f, Outer + 0.1f, -CorridorEnd, CorridorEnd, Deck + CorridorH + 0.2f, 0.2f, _blackMat, true);
                _wallMat = _tapestry;
                // Côté balcon (au-delà des murs du balcon) : mur plein.
                ArcWall(c, Back, -CorridorEnd, -Half, Deck, CorridorH);
                ArcWall(c, Back, Half, CorridorEnd, Deck, CorridorH);
                // Côté extérieur : les portes des pièces ; la cabine a son propre mur (avec la lucarne).
                ArcWall(c, Outer, -CorridorEnd, CorridorEnd, Deck, CorridorH,
                    new Vector2(-31f, 1.2f), new Vector2(-19f, 1f), new Vector2(0f, 6.4f), new Vector2(12f, 1f), new Vector2(25f, 1.6f));
                // Encadrement des portes (sinon on voyait la tranche nue des murs).
                foreach (var (a, w) in new[] { (-31f, 1.2f), (-19f, 1f), (12f, 1f), (25f, 1.6f) })
                {
                    var frame = Pivot(c, "Encadrement", P(Outer, a, Deck), Out(a));
                    foreach (var side in new[] { -1f, 1f })
                        Box("Chambranle", frame, new Vector3(side * (w / 2f + 0.06f), CorridorH / 2f, 0f), new Vector3(0.14f, CorridorH, T + 0.14f), _mahogany, false);
                    Box("Linteau", frame, new Vector3(0f, CorridorH - 0.06f, 0f), new Vector3(w + 0.26f, 0.12f, T + 0.16f), _mahogany, false);
                }
                foreach (var a in new[] { -36f, -24f, -10f, 7f, 20f, 33f })
                    PackSconce(c, P(Outer - 0.12f, a, Deck + 1.9f), Out(a) - 180f, 1, 0.9f, 5f);
                Dressing.Scatter(c, "Ticket déchiré", -1f, 1f, -10f, -9.6f, Deck, 1, new Vector3(0.06f, 0.002f, 0.03f), new[] { _label }, 9);
                Label3D(c, "PLACARD DES OUVREUSES", P(Outer - 0.12f, -19f, Deck + 2.05f), Out(-19f) - 180f, 0.006f, new Color(0.9f, 0.75f, 0.4f));
                Label3D(c, "VESTIAIRE", P(Outer - 0.12f, -31f, Deck + 2.05f), Out(-31f) - 180f, 0.008f, new Color(0.9f, 0.75f, 0.4f));
                Label3D(c, "BOBINES · ACCÈS INTERDIT", P(Outer - 0.12f, 25f, Deck + 2.05f), Out(25f) - 180f, 0.006f, new Color(0.9f, 0.4f, 0.3f));
                Label3D(c, "CABINE DE PROJECTION", P(Outer - 0.12f, 6.5f, Deck + 2.05f), -6.5f, 0.007f, new Color(0.9f, 0.75f, 0.4f));
                // Cachettes et contenants du couloir.
                Wardrobe(c, "l'armoire du couloir", P(Outer - 0.32f, 8f, Deck), Out(8f) - 180f);
                Wardrobe(c, "l'armoire près du vomitoire", P(Outer - 0.32f, 19.5f, Deck), Out(19.5f) - 180f);
                Container(c, ContainerKind.Coffre, P(Outer - 0.35f, -12f, Deck), Out(-12f) - 180f);
                Container(c, ContainerKind.Valise, P(Outer - 0.3f, 15.5f, Deck), Out(15.5f) - 180f);
                Container(c, ContainerKind.Malle, P(Outer - 0.35f, 35f, Deck), Out(35f) - 180f);
                Container(c, ContainerKind.Valise, P(Promenoir + 0.7f, -25.6f, Deck), Out(-25.6f) - 90f); // au bout du promenoir (au milieu, il bouchait le passage)
                Loot.Add(P(28.9f, -36f, Deck)); Loot.Add(P(30.4f, -3.5f, Deck)); Loot.Add(P(30.4f, 19f, Deck)); Loot.Add(P(28.3f, -8f, Deck));
                // Butin contre les murs (au milieu du couloir, il gênait), jamais devant une porte (vestiaire -28°, cabine 5°, chambre forte 25°).
                Loot.Add(P(28.3f, 15f, Deck)); Loot.Add(P(Front + 0.25f, -20f, 0f));
            }

            // ==================================================================
            // La cabine de projection (plancher +1,2 m, 6 × 4 m)
            // ==================================================================

            static (CinemaProp, Bounds, Vector3) BuildCabin(Transform c, Transform lights, CinemaVisuals visuals)
            {
                var cab = Pivot(c, "Cabine de projection", P(Outer, 0f, Deck), Out(0f));
                const float F = 1.2f, H = 2.6f;
                // Marches (à gauche en entrant), puis le plancher.
                var stairs = Pivot(cab, "Marches de la cabine", new Vector3(-2.5f, 0f, 1.2f), 0f);
                float run = 2.4f;
                float ang = Mathf.Atan2(F, run) * Mathf.Rad2Deg;
                Box("Rampe des marches", stairs, new Vector3(0f, F / 2f - 0.1f, 0f), new Vector3(1f, 0.2f, Mathf.Sqrt(run * run + F * F)), _mahogany, true, new Vector3(-ang, 0f, 0f));
                for (int i = 0; i < 6; i++)
                    Box("Marche", stairs, new Vector3(0f, (i + 0.5f) * 0.2f, -run / 2f + (i + 0.5f) * run / 6f), new Vector3(0.98f, 0.05f, 0.06f), _gilt, false);
                Box("Plancher de la cabine", cab, new Vector3(0.5f, F - 0.1f, 2f), new Vector3(5f, 0.2f, 4f), _mahogany);
                Box("Palier", cab, new Vector3(-2.5f, F - 0.1f, 3.2f), new Vector3(1f, 0.2f, 1.6f), _mahogany);
                Box("Soubassement", cab, new Vector3(0.5f, F / 2f - 0.1f, 2f), new Vector3(5f, F - 0.2f, 4f), _blackMat, false);
                Box("Plafond de la cabine", cab, new Vector3(0f, F + H + 0.1f, 2f), new Vector3(6.4f, 0.2f, 4.4f), _blackMat);
                _wallMat = _tapestry;
                _wallHeight = F + H;
                var walls = Group("Murs de la cabine", cab);
                WallX(walls, 4f, -3.1f, 3.1f);
                WallZ(walls, -3.1f, 0f, 4f);
                WallZ(walls, 3.1f, 0f, 4f);
                // Mur côté couloir (z = 0) : porte, lucarne du projecteur, vitre d'observation.
                var front = Group("Mur côté salle", cab);
                float top = F + H, lensY = F + 0.92f, lensX = 0f, hole0 = lensY - 0.15f;
                const float wx0 = 0.35f, wx1 = 1.05f;
                float wy0 = F + 1.15f, wy1 = F + 1.75f;
                void Piece(string n, float x0, float x1, float y0, float y1)
                {
                    if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
                    Box(n, front, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f), new Vector3(x1 - x0, y1 - y0, 0.2f), _tapestry);
                }
                // Bas (hauteur du couloir) : la porte à gauche, la lucarne au milieu.
                Piece("Mur (bas, gauche)", -2f, -0.3f, 0f, CorridorH);
                Piece("Mur (sous la lucarne)", -0.3f, 0.3f, 0f, hole0);
                Piece("Mur (bas, droite)", 0.3f, 3.1f, 0f, CorridorH);
                // Haut (au-dessus du couloir) : la petite vitre d'observation, juste à côté de la lucarne.
                Piece("Mur (au-dessus de la porte)", -3.1f, -2f, CorridorH, top);
                Piece("Mur (haut, gauche)", -2f, wx0, CorridorH, top);
                Piece("Mur (sous la vitre)", wx0, wx1, CorridorH, wy0);
                Piece("Mur (au-dessus de la vitre)", wx0, wx1, wy1, top);
                Piece("Mur (haut, droite)", wx1, 3.1f, CorridorH, top);
                // Vitre sombre et sans éclat : la lampe du joueur l'éblouissait, on ne voyait plus la salle.
                var pane = Level6Builder.Transparent("VitreCabine", new Color(0.05f, 0.06f, 0.08f, 0.14f), 0.9f);
                pane.SetFloat("_SpecularHighlights", 0f);
                pane.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                var glass = Box("Vitre de la cabine", front, new Vector3((wx0 + wx1) / 2f, (wy0 + wy1) / 2f, 0f), new Vector3(wx1 - wx0, wy1 - wy0, 0.02f), pane);
                visuals.cabinWindow = glass.transform;

                // Le projecteur 35 mm (planche des objets : 190 × 70 × 130 cm), objectif dans la lucarne.
                var proj = Pivot(cab, "Projecteur 35 mm", new Vector3(lensX, F, 1.05f), 0f);
                var pcol = proj.gameObject.AddComponent<BoxCollider>();
                pcol.center = new Vector3(0f, 0.95f, 0f);
                pcol.size = new Vector3(0.8f, 1.9f, 1.4f);
                var prop = proj.gameObject.AddComponent<CinemaProp>();
                prop.kind = CinemaPropKind.Projecteur;
                Box("Socle", proj, new Vector3(0f, 0.3f, 0.1f), new Vector3(0.5f, 0.6f, 0.7f), _projGreen, false);
                Box("Corps", proj, new Vector3(0f, 0.85f, -0.05f), new Vector3(0.42f, 0.5f, 0.6f), _projGreen, false);
                Box("Carter de lampe", proj, new Vector3(0f, 0.92f, 0.45f), new Vector3(0.4f, 0.42f, 0.36f), _blackMat, false);
                Box("Cheminée", proj, new Vector3(0f, 1.25f, 0.45f), new Vector3(0.12f, 0.26f, 0.12f), _blackMat, false);
                Box("Voyant", proj, new Vector3(0.21f, 0.8f, 0.55f), Vector3.one * 0.03f, _nitrate, false, null, PrimitiveType.Sphere);
                var lens = Box("Objectif", proj, new Vector3(0f, 0.92f, -0.5f), new Vector3(0.1f, 0.2f, 0.1f), _chrome, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Manivelle", proj, new Vector3(0.26f, 0.7f, -0.2f), new Vector3(0.04f, 0.04f, 0.18f), _blackMat, false);
                Box("Bras avant", proj, new Vector3(0f, 1.3f, -0.2f), new Vector3(0.05f, 0.5f, 0.05f), _projGreen, false);
                Box("Bras arrière", proj, new Vector3(0f, 0.45f, 0.75f), new Vector3(0.05f, 0.4f, 0.05f), _projGreen, false, new Vector3(30f, 0f, 0f));
                var reels = new List<Transform>();
                var front0 = ReelDisc(proj, "Bobine débitrice (avant)", new Vector3(0.05f, 1.6f, -0.2f));
                var rear0 = ReelDisc(proj, "Bobine réceptrice (arrière)", new Vector3(0.05f, 0.4f, 0.95f));
                reels.Add(front0.transform); reels.Add(rear0.transform);
                visuals.projectorReels = reels.ToArray();
                visuals.loadedReel = front0;
                // Les bobines usées, posées près de la lampe (elles chauffent).
                var spent = new List<GameObject>();
                for (int i = 0; i < 3; i++)
                {
                    var s = ReelDisc(proj, "Bobine usée (près de la lampe)", new Vector3(-0.3f - i * 0.05f, 0.95f + i * 0.0f, 0.45f));
                    s.SetActive(false);
                    spent.Add(s);
                }
                visuals.spentReels = spent.ToArray();
                // Le feu de nitrate.
                var fire = new GameObject("Feu de nitrate");
                fire.transform.SetParent(proj, false);
                fire.transform.localPosition = new Vector3(-0.35f, 0.95f, 0.45f);
                for (int i = 0; i < 5; i++)
                    Visual(PrimitiveType.Sphere, "Flamme", fire.transform, new Vector3((i % 3 - 1) * 0.08f, 0.15f + i * 0.06f, (i % 2) * 0.05f), new Vector3(0.18f, 0.32f, 0.18f) * (1f - i * 0.12f), _flame);
                var fl = PointLight(fire.transform, "Lueur du feu", new Vector3(0f, 0.3f, 0f), new Color(1f, 0.55f, 0.2f), 4f, 6f, false);
                fire.SetActive(false);
                visuals.fire = fire;
                SetStaticRecursively(proj, false);
                var pa = proj.gameObject.AddComponent<AudioSource>(); pa.playOnAwake = false; Spatial(pa, 1.5f, 22f); visuals.projectorAudio = pa;
                var fa = fire.transform.parent.gameObject.AddComponent<AudioSource>(); fa.playOnAwake = false; Spatial(fa, 1f, 14f); visuals.fireAudio = fa;

                // L'établi de rembobinage (contre le mur du fond).
                var bench = Pivot(cab, "Établi de rembobinage", new Vector3(2.05f, F, 3.55f), 180f);
                var bcol = bench.gameObject.AddComponent<BoxCollider>();
                bcol.center = new Vector3(0f, 0.6f, 0f);
                bcol.size = new Vector3(1.6f, 1.2f, 0.7f);
                bench.gameObject.AddComponent<CinemaProp>().kind = CinemaPropKind.Rembobineuse;
                Box("Plateau", bench, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 0.06f, 0.6f), _mahogany, false);
                foreach (var x in new[] { -0.68f, 0.68f })
                    Box("Pied", bench, new Vector3(x, 0.42f, 0f), new Vector3(0.06f, 0.84f, 0.5f), _blackMat, false);
                Box("Rembobineuse (axe gauche)", bench, new Vector3(-0.4f, 1.05f, 0f), new Vector3(0.05f, 0.35f, 0.05f), _chrome, false);
                Box("Rembobineuse (axe droit)", bench, new Vector3(0.4f, 1.05f, 0f), new Vector3(0.05f, 0.35f, 0.05f), _chrome, false);
                var benchReel = ReelDisc(bench, "Bobine en rembobinage", new Vector3(0.4f, 1.22f, 0f));
                benchReel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                benchReel.SetActive(false);
                visuals.benchReel = benchReel;
                var crank = Pivot(bench, "Manivelle", new Vector3(-0.4f, 1.22f, 0f), 0f);
                crank.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Box("Bras", crank, new Vector3(0.1f, 0f, 0f), new Vector3(0.2f, 0.03f, 0.03f), _chrome, false);
                visuals.benchCrank = crank;
                SetStaticRecursively(bench, false);
                Lamp("Lampe de l'établi", cab, new Vector3(2.05f, F + H - 0.3f, 3.2f), 1.2f, 5f, false);

                // L'extincteur sur son crochet (à côté de la vitre).
                var ext = Pivot(cab, "Extincteur", new Vector3(2.75f, F, 0.25f), 0f);
                var ecol = ext.gameObject.AddComponent<BoxCollider>();
                ecol.center = new Vector3(0f, 0.6f, 0f);
                ecol.size = new Vector3(0.4f, 0.8f, 0.4f);
                ext.gameObject.AddComponent<CinemaProp>().kind = CinemaPropKind.Extincteur;
                var onHook = new GameObject("Extincteur (sur son crochet)");
                onHook.transform.SetParent(ext, false);
                Box("Bouteille", onHook.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.18f, 0.3f, 0.18f), _extRed, false, null, PrimitiveType.Cylinder);
                Box("Tête", onHook.transform, new Vector3(0f, 0.95f, 0f), new Vector3(0.08f, 0.06f, 0.08f), _gilt, false, null, PrimitiveType.Cylinder);
                Box("Étiquette", onHook.transform, new Vector3(0f, 0.62f, -0.09f), new Vector3(0.12f, 0.14f, 0.005f), _label, false);
                Box("Tuyau", onHook.transform, new Vector3(0.1f, 0.8f, 0f), new Vector3(0.02f, 0.22f, 0.02f), _blackMat, false, new Vector3(0f, 0f, -20f));
                Label3D(ext, "EXTINCTEUR", new Vector3(0f, 1.25f, -0.05f), 180f, 0.004f, new Color(0.9f, 0.85f, 0.75f));
                visuals.extinguisherOnHook = onHook;
                SetStaticRecursively(ext, false);

                // Cachette, contenants (la malle de la cabine contient toujours un morceau de carte).
                Wardrobe(cab, "l'armoire de la cabine", new Vector3(2.7f, F, 1.1f), -90f); // contre le mur de droite : sur le palier ou au fond, elle bouchait le passage
                Container(cab, ContainerKind.Coffre, new Vector3(-1.2f, F, 3.55f), 180f);
                Container(cab, ContainerKind.Malle, new Vector3(2.5f, F, 2.1f), -90f, inPianoRoom: true);
                Box("Boîtes de pellicule vides", cab, new Vector3(-1.6f, F + 0.15f, 2.4f), new Vector3(0.42f, 0.3f, 0.42f), _tin, false);
                Lamp("Ampoule de la cabine", cab, new Vector3(0f, F + H - 0.3f, 2.2f), 1.2f, 6f, true);
                Loot.Add(cab.TransformPoint(new Vector3(0.5f, F, 3.7f)) - c.position);

                var bounds = new Bounds(Vector3.zero, new Vector3(6.2f, 3.2f, 4.2f));
                bounds.center = cab.TransformPoint(new Vector3(0f, F + 1.3f, 2f));
                return (prop, bounds, cab.TransformPoint(new Vector3(lensX, F + 0.92f, 0.45f)) - Origin);
            }

            static GameObject ReelDisc(Transform parent, string name, Vector3 at)
            {
                var r = new GameObject(name);
                r.transform.SetParent(parent, false);
                r.transform.localPosition = at;
                r.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                Visual(PrimitiveType.Cylinder, "Flasque", r.transform, Vector3.zero, new Vector3(0.38f, 0.02f, 0.38f), _chrome);
                Visual(PrimitiveType.Cylinder, "Pellicule", r.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.32f, 0.01f, 0.32f), Level6Builder.Unlit("PelliculeBrune", Level6Builder.Hex("3A2A1C")));
                Visual(PrimitiveType.Cube, "Rayon", r.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.3f, 0.005f, 0.03f), _chrome);
                return r;
            }

            // ==================================================================
            // Les pièces du couloir, l'arrivée et la sortie
            // ==================================================================

            static Transform RoomAt(Transform c, string name, float a, float w, float d)
            {
                var room = Pivot(c, name, P(Outer, a, Deck), Out(a));
                Box("Sol", room, new Vector3(0f, -0.1f, d / 2f + 0.05f), new Vector3(w + 0.2f, 0.2f, d + 0.1f), _carpet9);
                Box("Plafond", room, new Vector3(0f, CorridorH + 0.1f, d / 2f), new Vector3(w + 0.4f, 0.2f, d + 0.2f), _blackMat);
                _wallHeight = CorridorH;
                WallX(room, d, -w / 2f - 0.1f, w / 2f + 0.1f);
                WallZ(room, -w / 2f, 0.1f, d);
                WallZ(room, w / 2f, 0.1f, d);
                // Dans les placards, la lampe pend dans un coin : au milieu, elle cachait l'armoire.
                Lamp("Ampoule", room, d > 2f ? new Vector3(0f, CorridorH - 0.35f, d / 2f) : new Vector3(-w / 2f + 0.38f, CorridorH - 0.3f, 1f), 2.2f, 6f, false);
                return room;
            }

            static void BuildRooms(Transform c, Transform lights, CinemaVisuals visuals)
            {
                _wallMat = _tapestry;
                // Vestiaire (10).
                var v = RoomAt(c, "Vestiaire du balcon", -31f, 4f, 3f);
                Wardrobe(v, "le vestiaire", new Vector3(1.04f, 0f, 2.56f), 180f);
                Container(v, ContainerKind.Valise, new Vector3(-1.4f, 0f, 2.5f), 180f);
                Container(v, ContainerKind.Coffre, new Vector3(1.55f, 0f, 1.0f), -90f);
                // Comptoir raccourci et manteaux décalés : ils cachaient la valise (elle peut contenir un bout de carte).
                Box("Comptoir du vestiaire", v, new Vector3(-1.68f, 0.5f, 0.95f), new Vector3(0.38f, 1f, 1.1f), _mahogany);
                Box("Dessus du comptoir", v, new Vector3(-1.66f, 1.02f, 0.95f), new Vector3(0.46f, 0.05f, 1.18f), _wood, false);
                // Les manteaux pendent à une tringle de laiton fixée au mur du fond.
                Box("Tringle", v, new Vector3(-0.4f, 1.84f, 2.66f), new Vector3(0.03f, 0.55f, 0.03f), _gold, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var x in new[] { -0.92f, 0.12f })
                    Box("Support de tringle", v, new Vector3(x, 1.84f, 2.78f), new Vector3(0.03f, 0.03f, 0.26f), _gold, false);
                for (int i = 0; i < 5; i++)
                {
                    float mx = -0.82f + i * 0.2f;
                    Box("Cintre", v, new Vector3(mx, 1.8f, 2.66f), new Vector3(0.015f, 0.09f, 0.015f), _gold, false);
                    Box("Épaules du manteau", v, new Vector3(mx, 1.72f, 2.66f), new Vector3(0.1f, 0.19f, 0.1f), i % 2 == 0 ? _suit : _dress, false, new Vector3(90f, 0f, 0f), PrimitiveType.Capsule);
                    Box("Manteau oublié", v, new Vector3(mx, 1.28f, 2.66f), new Vector3(0.1f, 0.88f, 0.34f), i % 2 == 0 ? _suit : _dress, false);
                }
                Loot.Add(v.TransformPoint(new Vector3(0f, 0f, 1.8f)) - Origin);
                // Placard des ouvreuses (11).
                var o = RoomAt(c, "Placard des ouvreuses", -19f, 2.2f, 2f);
                Wardrobe(o, "le placard des ouvreuses", new Vector3(0.2f, 0f, 1.65f), 180f);
                Container(o, ContainerKind.Valise, new Vector3(-0.7f, 0f, 0.8f), 90f);
                Box("Étagère des ouvreuses", o, new Vector3(0.86f, 1.2f, 0.62f), new Vector3(0.28f, 0.04f, 0.6f), _mahogany, false);
                foreach (var z in new[] { 0.42f, 0.82f })
                    Box("Équerre", o, new Vector3(0.93f, 1.1f, z), new Vector3(0.12f, 0.16f, 0.03f), _mahogany, false);
                for (int i = 0; i < 3; i++)
                {
                    Box("Lampe de poche d'ouvreuse", o, new Vector3(0.87f, 1.245f, 0.46f + i * 0.16f), new Vector3(0.045f, 0.08f, 0.045f), _chrome, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Tête de lampe", o, new Vector3(0.77f, 1.245f, 0.46f + i * 0.16f), new Vector3(0.065f, 0.025f, 0.065f), _blackMat, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }
                // Placard (C6).
                var p6 = RoomAt(c, "Placard à balais", 12f, 2f, 2f);
                Wardrobe(p6, "le placard à balais", new Vector3(0f, 0f, 1.65f), 180f);
                // Chambre forte des bobines (7) : porte blindée ouverte, étagères, bobines 1 à 4, boîte n° 5.
                var vault = RoomAt(c, "Chambre forte des bobines", 25f, 4f, 3f);
                var door = Pivot(vault, "Porte blindée (ouverte)", new Vector3(-0.8f, 0f, 0.1f), -100f);
                Box("Battant blindé", door, new Vector3(0.8f, 1.05f, 0f), new Vector3(1.6f, 2.1f, 0.14f), _steel9, false);
                Box("Volant", door, new Vector3(1.2f, 1.1f, -0.1f), new Vector3(0.35f, 0.03f, 0.35f), _chrome, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Étagère", vault, new Vector3(0f, 0.9f, 2.75f), new Vector3(3.6f, 0.05f, 0.45f), _steel9);
                Box("Étagère", vault, new Vector3(0f, 1.6f, 2.75f), new Vector3(3.6f, 0.05f, 0.45f), _steel9, false);
                var shelf = Pivot(vault, "Bobines neuves", new Vector3(-0.6f, 0.93f, 2.75f), 180f);
                var scol = shelf.gameObject.AddComponent<BoxCollider>();
                scol.center = new Vector3(0f, 0.22f, 0f);
                scol.size = new Vector3(2.2f, 0.5f, 0.5f);
                shelf.gameObject.AddComponent<CinemaProp>().kind = CinemaPropKind.Bobines;
                var tins = new List<GameObject>();
                for (int i = 0; i < 4; i++)
                {
                    var tin = Box("Boîte de bobine " + (i + 1), shelf, new Vector3(-0.75f + i * 0.5f, 0.21f, 0f), new Vector3(0.41f, 0.41f, 0.05f), _tin, false);
                    Box("Étiquette NITRATE", tin.transform, new Vector3(0f, -0.35f, -0.6f), new Vector3(0.9f, 0.12f, 0.2f), _nitrate, false);
                    Label3D(tin.transform, (i + 1).ToString(), new Vector3(0f, 0.08f, -0.65f), 0f, 0.025f, new Color(0.92f, 0.9f, 0.85f));
                    tins.Add(tin);
                }
                visuals.vaultReels = tins.ToArray();
                SetStaticRecursively(shelf, false);
                var five = Pivot(vault, "Boîte de la bobine n° 5", new Vector3(1.2f, 0.93f, 2.75f), 180f);
                var fcol = five.gameObject.AddComponent<BoxCollider>();
                fcol.center = new Vector3(0f, 0.22f, 0f);
                fcol.size = new Vector3(0.6f, 0.5f, 0.4f);
                five.gameObject.AddComponent<CinemaProp>().kind = CinemaPropKind.BoiteCinq;
                var tin5 = Box("Boîte de bobine 5", five, new Vector3(0f, 0.21f, 0f), new Vector3(0.41f, 0.41f, 0.05f), _tin, false);
                Box("Étiquette NITRATE", tin5.transform, new Vector3(0f, -0.35f, -0.6f), new Vector3(0.9f, 0.12f, 0.2f), _nitrate, false);
                Label3D(tin5.transform, "5", new Vector3(0f, 0.08f, -0.65f), 0f, 0.025f, new Color(0.92f, 0.9f, 0.85f));
                var vhs = new GameObject("Cassette VHS (13/11/57)");
                vhs.transform.SetParent(five, false);
                vhs.transform.localPosition = new Vector3(0f, 0.012f, -0.15f);
                Box("Cassette", vhs.transform, Vector3.zero, new Vector3(0.187f, 0.025f, 0.102f), _vhsBlack, false);
                Box("Étiquette manuscrite", vhs.transform, new Vector3(0f, 0.0135f, 0.01f), new Vector3(0.15f, 0.002f, 0.05f), _label, false);
                visuals.vhs = vhs;
                SetStaticRecursively(five, false);
                // Veilleuse verte au-dessus de la boîte n° 5 : un bout de carte est dedans, dans le noir on passait devant sans la voir.
                Box("Veilleuse de la boîte n° 5", vault, new Vector3(1.2f, 1.56f, 2.6f), new Vector3(0.1f, 0.03f, 0.06f), CouloirTestBuilder.GetMaterial("VeilleuseBoite5", new Color(0.3f, 0.9f, 0.5f), 0.5f, new Color(0.3f, 1f, 0.55f) * 2f), false);
                PointLight(vault, "Lueur de la boîte n° 5", new Vector3(1.2f, 1.45f, 2.3f), new Color(0.45f, 1f, 0.6f), 1.4f, 2.2f, false);
                Container(vault, ContainerKind.CoffreFort, new Vector3(1.5f, 0f, 1.0f), -90f);
                Label3D(vault, "NITRATE — INFLAMMABLE · DÉFENSE DE FUMER", new Vector3(0f, 2.05f, 2.95f), 180f, 0.006f, new Color(0.85f, 0.3f, 0.25f));
                Loot.Add(vault.TransformPoint(new Vector3(-1f, 0f, 1.5f)) - Origin);

                // L'arrivée (1) : le bout ouest du couloir, la passerelle du Level 8.
                var arrive = Pivot(c, "Arrivée (passerelle du Level 8)", P((Back + Outer) / 2f, -CorridorEnd, Deck), -90f + CorridorEnd);
                // Assez grande pour l'équipe ET le chariot (dans le couloir de 2,2 m, il bouchait le passage).
                Box("Sol", arrive, new Vector3(0f, -0.1f, 2.25f), new Vector3(4.1f, 0.2f, 4.6f), _carpet9);
                Box("Plafond", arrive, new Vector3(0f, CorridorH + 0.1f, 2.25f), new Vector3(4.3f, 0.2f, 4.8f), _blackMat);
                _wallHeight = CorridorH;
                WallX(arrive, 4.5f, -2.1f, 2.1f);
                WallZ(arrive, -2f, 0f, 4.5f);
                WallZ(arrive, 2f, 0f, 4.5f);
                // Raccords avec le couloir (plus étroit) : sinon on sortait dans le vide.
                WallX(arrive, 0f, -2.1f, -1.1f);
                WallX(arrive, 0f, 1.1f, 2.1f);
                Box("Porte de la passerelle", arrive, new Vector3(0f, 1.1f, 4.38f), new Vector3(1.2f, 2.2f, 0.06f), _mahogany, false);
                Label3D(arrive, "PASSERELLE · ATELIERS", new Vector3(0f, 2.05f, 4.36f), 180f, 0.007f, new Color(0.9f, 0.75f, 0.4f));
                Lamp("Ampoule de l'arrivée", arrive, new Vector3(0f, CorridorH - 0.35f, 1.8f), 1.2f, 6f, false);
                // La sortie (9) : le bout est du couloir, la console du camion.
                var exit = Pivot(c, "Sortie (console du camion)", P((Back + Outer) / 2f, CorridorEnd, Deck), 90f - CorridorEnd);
                Box("Sol", exit, new Vector3(0f, -0.1f, 2.05f), new Vector3(3.6f, 0.2f, 4.2f), _carpet9);
                Box("Plafond", exit, new Vector3(0f, CorridorH + 0.1f, 2.05f), new Vector3(3.8f, 0.2f, 4.4f), _blackMat);
                WallX(exit, 4.1f, -1.8f, 1.8f);
                WallZ(exit, -1.7f, 0f, 4.1f);
                WallZ(exit, 1.7f, 0f, 4.1f);
                WallX(exit, 0f, -1.8f, -1.1f);
                WallX(exit, 0f, 1.1f, 1.8f);
                DepartureConsole(exit, new Vector3(0f, 0f, 3.2f), 180f, "tous ici + chariot");
                Label3D(exit, "SORTIE · FOYER", new Vector3(0f, 2.05f, 4.0f), 180f, 0.008f, new Color(0.4f, 0.9f, 0.5f));
                Lamp("Ampoule de la sortie", exit, new Vector3(0f, CorridorH - 0.35f, 1.9f), 1.3f, 6f, false);
                Container(exit, ContainerKind.Coffre, new Vector3(-1.3f, 0f, 1.4f), 90f);
                _exit = exit;
                _arrive = arrive;
            }

            static Transform _exit, _arrive;

            // ==================================================================
            // Le Projectionniste (reflet) : blouse grise tachée, visière verte, gants blancs
            // ==================================================================

            static void BuildProjectionist(Transform root, CinemaVisuals visuals)
            {
                var g = new GameObject("Le Projectionniste (reflet)");
                g.transform.SetParent(root, false);
                Visual(PrimitiveType.Capsule, "Blouse", g.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.48f, 0.55f, 0.3f), _ghost);
                Visual(PrimitiveType.Sphere, "Tête", g.transform, new Vector3(0f, 1.6f, 0f), new Vector3(0.2f, 0.24f, 0.21f), _ghost);
                Visual(PrimitiveType.Cylinder, "Visière de celluloïd", g.transform, new Vector3(0f, 1.7f, 0.09f), new Vector3(0.26f, 0.01f, 0.2f), _ghostVisor);
                foreach (var x in new[] { -0.28f, 0.28f })
                {
                    Visual(PrimitiveType.Capsule, "Bras", g.transform, new Vector3(x, 1.1f, 0f), new Vector3(0.1f, 0.3f, 0.1f), _ghost);
                    Visual(PrimitiveType.Sphere, "Gant blanc", g.transform, new Vector3(x, 0.78f, 0.03f), Vector3.one * 0.09f, Level6Builder.Transparent("GantReflet", new Color(0.95f, 0.95f, 0.92f, 0.55f), 0.2f));
                }
                foreach (var x in new[] { -0.1f, 0.1f })
                    Visual(PrimitiveType.Capsule, "Jambe", g.transform, new Vector3(x, 0.4f, 0f), new Vector3(0.12f, 0.4f, 0.12f), _ghost);
                foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                visuals.projectionist = g;
            }

            // ==================================================================
            // Plan de l'étage (LevelLayout)
            // ==================================================================

            static void BuildLayout9(LevelLayout level1, Transform root, Transform doors, Transform points, Transform seats,
                CinemaProp projector, Bounds cabinBounds, Vector3 lens, Vector3 screen, Transform[] spectatorSeats, Transform[] forcedSeats)
            {
                var go = new GameObject("LevelLayout - Level 9");
                var layout = go.AddComponent<LevelLayout>();
                points.SetParent(go.transform, true);
                var t = go.transform;
                layout.levelNumber = GameManager.CinemaLevel;
                layout.levelName = "le Balcon";
                layout.mapPiecesRequired = 4;
                layout.hasPowerCuts = false;
                layout.poweredLights = null;

                var a = _arrive;
                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), a.eulerAngles.y + 180f,
                    a.TransformPoint(new Vector3(-0.7f, 0.05f, 1.0f)), a.TransformPoint(new Vector3(0.7f, 0.05f, 1.0f)),
                    a.TransformPoint(new Vector3(-0.7f, 0.05f, 2.0f)), a.TransformPoint(new Vector3(0.7f, 0.05f, 2.0f)));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", a.TransformPoint(new Vector3(0f, 0.05f, 3.5f)), a.eulerAngles.y + 90f);
                var lootW = new Vector3[Loot.Count];
                for (int i = 0; i < Loot.Count; i++) lootW[i] = Origin + Loot[i];
                layout.lootPoints = Points(Group("Butin", t), 0f, lootW);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);
                layout.laundryBounds = new Bounds(W(0f, -50f, 0f), Vector3.zero);
                layout.laundryKeyPoints = new Transform[0];

                layout.projector = projector;
                layout.cabinBounds = cabinBounds;
                layout.beamStart = lens;
                layout.beamEnd = screen;
                layout.spectatorSeats = spectatorSeats;
                layout.forcedSeats = forcedSeats;
                layout.patrolPoints = Points(Group("Patrouille", t), 0f, W(0f, Deck, -9.7f), W(-12f, Deck, -8.3f), W(12f, Deck, -8.3f), W(0f, 1.5f, -4f));
                layout.hasExitDoor = false;

                layout.rooms = new[]
                {
                    RoomInfo("Balcon", W(0f, 2f, -3.5f), new Vector3(28f, 5f, 10f)),
                    RoomInfo("Couloir", W(0f, Deck + 1.2f, -9.5f), new Vector3(42f, 2.6f, 8f)),
                    RoomInfo("Cabine de projection", cabinBounds.center, cabinBounds.size),
                };
                layout.mapBounds = new Bounds(W(0f, 1f, -4f), new Vector3(46f, 12f, 26f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(a.TransformPoint(new Vector3(0f, 1.5f, 2.2f)), new Vector3(6.2f, 3.2f, 6.2f));
                // Le levier est à l'autre bout du couloir : on part depuis la salle de sortie, pas depuis l'arrivée.
                layout.hasDepartureZone = true;
                layout.departureZone = new Bounds(_exit.TransformPoint(new Vector3(0f, 1.5f, 2.05f)), new Vector3(5.6f, 3.2f, 5.6f));
                layout.navMeshBounds = new Bounds(W(0f, 1f, -6f), new Vector3(50f, 10f, 28f));
                // Les Spectateurs traversent les rangs (ils passent à travers les dossiers, comme des ombres).
                layout.navMeshIgnore = new[] { seats, doors };

                var fogGo = new GameObject("Ambiance du balcon");
                fogGo.transform.SetParent(root, false);
                var fog = fogGo.AddComponent<AmbianceZone>();
                fog.bounds = new Bounds(W(0f, 0f, 8f), new Vector3(34f, 24f, 50f));
                fog.fogColor = new Color(0.02f, 0.02f, 0.03f);
                fog.fogDensity = 0.012f;

                // Le film et le projecteur s'entendent depuis le balcon.
                var filmAudio = new GameObject("Bande-son du film");
                filmAudio.transform.SetParent(root, false);
                filmAudio.transform.localPosition = new Vector3(0f, Parterre + 4f, 22f);
                var fa = filmAudio.AddComponent<AudioSource>();
                fa.playOnAwake = false;
                Spatial(fa, 10f, 60f);
                root.GetComponent<CinemaVisuals>().filmAudio = fa;
            }

            static LevelLayout.RoomInfo RoomInfo(string name, Vector3 center, Vector3 size) => new() { name = name, bounds = new Bounds(center, size) };

            // ==================================================================
            // Prefab : un Spectateur (planche de Claude Design) — deux tenues, assis ou debout
            // ==================================================================

            public static GameObject BuildSpectatorPrefab()
            {
                CreateMaterials9();
                var (root, _) = Level6Builder.Character("Spectateur", 0.28f, 1.75f);
                var m = root.AddComponent<SpectatorMonster>();
                var body = new GameObject("Corps").transform;
                body.SetParent(root.transform, false);
                // Squelette complet (fiche d'animation de Claude Design : 1,80 m, hanches à 0,92 m).
                var rig = body.gameObject.AddComponent<HumanRig>();
                var pelvis = Pivot(body, "Bassin", new Vector3(0f, 0.95f, 0f), 0f);
                var hips = Pivot(pelvis, "Buste", new Vector3(0f, 0.05f, 0f), 0f);
                var smoking = new List<GameObject>();
                var robe = new List<GameObject>();
                GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, List<GameObject> set, Vector3? euler = null)
                {
                    var g = Visual(type, name, parent, pos, scale, mat, euler);
                    set?.Add(g);
                    return g;
                }
                // Buste.
                Part(PrimitiveType.Capsule, "Veste de smoking", hips, new Vector3(0f, 0.25f, 0f), new Vector3(0.39f, 0.29f, 0.25f), _suit, smoking);
                Part(PrimitiveType.Cube, "Plastron", hips, new Vector3(0f, 0.34f, 0.115f), new Vector3(0.12f, 0.24f, 0.02f), _shirt, smoking, new Vector3(0f, 0f, 0f));
                Part(PrimitiveType.Cube, "Nœud papillon", hips, new Vector3(0f, 0.475f, 0.12f), new Vector3(0.09f, 0.03f, 0.02f), _suit, smoking);
                Part(PrimitiveType.Capsule, "Robe (corsage)", hips, new Vector3(0f, 0.25f, 0f), new Vector3(0.35f, 0.28f, 0.23f), _dress, robe);
                Part(PrimitiveType.Sphere, "Épaules", hips, new Vector3(0f, 0.44f, 0f), new Vector3(0.36f, 0.1f, 0.2f), _skin, robe);
                Part(PrimitiveType.Capsule, "Pantalon (taille)", pelvis, new Vector3(0f, 0.01f, 0f), new Vector3(0.33f, 0.15f, 0.23f), _suit, smoking);
                Part(PrimitiveType.Cylinder, "Robe (hanches)", hips, new Vector3(0f, 0.0f, 0f), new Vector3(0.4f, 0.1f, 0.3f), _dress, robe);
                Visual(PrimitiveType.Cylinder, "Cou", hips, new Vector3(0f, 0.53f, 0f), new Vector3(0.08f, 0.05f, 0.08f), _skin);
                // Tête : cheveux derrière, visage blanc lisse devant (il renvoie la lumière du film).
                var head = Pivot(hips, "Tête", new Vector3(0f, 0.56f, 0f), 0f);
                Visual(PrimitiveType.Sphere, "Cheveux", head, new Vector3(0f, 0.14f, -0.015f), new Vector3(0.21f, 0.23f, 0.21f), _hair);
                Part(PrimitiveType.Sphere, "Chignon", head, new Vector3(0f, 0.18f, -0.11f), Vector3.one * 0.1f, _hair, robe);
                var face = Visual(PrimitiveType.Sphere, "Visage (blanc, sans traits)", head, new Vector3(0f, 0.11f, 0.035f), new Vector3(0.18f, 0.22f, 0.17f), _faceMat);
                // Bras : le droit fait « chut ».
                (Transform, Transform) Arm(float side, string name)
                {
                    var a = Pivot(hips, name, new Vector3(side * 0.2f, 0.44f, 0f), 0f);
                    Part(PrimitiveType.Capsule, "Manche", a, new Vector3(0f, -0.14f, 0f), new Vector3(0.095f, 0.17f, 0.095f), _suit, smoking);
                    Part(PrimitiveType.Capsule, "Gant long (haut)", a, new Vector3(0f, -0.14f, 0f), new Vector3(0.075f, 0.17f, 0.075f), _glove, robe);
                    var e = Pivot(a, name + " (coude)", new Vector3(0f, -0.29f, 0f), 0f);
                    Part(PrimitiveType.Capsule, "Avant-bras", e, new Vector3(0f, -0.12f, 0f), new Vector3(0.085f, 0.15f, 0.085f), _suit, smoking);
                    Part(PrimitiveType.Capsule, "Gant long", e, new Vector3(0f, -0.12f, 0f), new Vector3(0.07f, 0.15f, 0.07f), _glove, robe);
                    Visual(PrimitiveType.Sphere, "Main gantée", e, new Vector3(0f, -0.29f, 0.01f), new Vector3(0.07f, 0.09f, 0.06f), _glove);
                    return (a, e);
                }
                (rig.shoulderR, rig.elbowR) = Arm(1f, "Bras droit");
                (rig.shoulderL, rig.elbowL) = Arm(-1f, "Bras gauche");
                Visual(PrimitiveType.Capsule, "Index levé", rig.elbowR, new Vector3(0f, -0.37f, 0.015f), new Vector3(0.02f, 0.04f, 0.02f), _glove);
                // Jambes : cuisse, tibia, cheville.
                (Transform, Transform, Transform) Leg(float side, string name)
                {
                    var thigh = Pivot(pelvis, "Cuisse " + name, new Vector3(side * 0.1f, -0.03f, 0f), 0f);
                    Part(PrimitiveType.Capsule, "Pantalon (cuisse)", thigh, new Vector3(0f, -0.22f, 0f), new Vector3(0.14f, 0.25f, 0.14f), _suit, smoking);
                    // La robe longue : elle suit la cuisse, puis le tibia (assise, elle tombe du genou).
                    Part(PrimitiveType.Capsule, "Robe (cuisse)", thigh, new Vector3(side * -0.02f, -0.22f, 0f), new Vector3(0.21f, 0.27f, 0.2f), _dress, robe);
                    var shin = Pivot(thigh, "Tibia " + name, new Vector3(0f, -0.45f, 0f), 0f);
                    Part(PrimitiveType.Capsule, "Pantalon (tibia)", shin, new Vector3(0f, -0.2f, 0f), new Vector3(0.11f, 0.23f, 0.11f), _suit, smoking);
                    Part(PrimitiveType.Capsule, "Robe (bas)", shin, new Vector3(side * -0.02f, -0.12f, 0f), new Vector3(0.2f, 0.2f, 0.2f), _dress, robe);
                    Part(PrimitiveType.Capsule, "Bas (tibia)", shin, new Vector3(0f, -0.2f, 0f), new Vector3(0.085f, 0.23f, 0.085f), _skin, robe);
                    var ankle = Pivot(shin, "Cheville " + name, new Vector3(0f, -0.42f, 0f), 0f);
                    Visual(PrimitiveType.Cube, "Chaussure vernie", ankle, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.09f, 0.06f, 0.24f), _blackMat);
                    return (thigh, shin, ankle);
                }
                (rig.hipL, rig.kneeL, rig.ankleL) = Leg(-1f, "gauche");
                (rig.hipR, rig.kneeR, rig.ankleR) = Leg(1f, "droite");
                rig.pelvis = pelvis; rig.torso = hips; rig.head = head;
                rig.neutralRest = true;
                rig.neutralPelvis = pelvis.localPosition;
                m.rig = body.gameObject.AddComponent<PosedRig>();
                m.rig.rig = rig;
                m.rig.sheet = "Spectateur";
                m.head = head;
                m.rig.Snapshot("Assis_1", 0f);
                m.smokingParts = smoking.ToArray();
                m.robeParts = robe.ToArray();
                m.face = face.GetComponent<Renderer>();
                m.voice = Level6Builder.Voice(root, 1f, 12f);
                return SavePrefab(root, "Spectateur");
            }
        }
    }
}
