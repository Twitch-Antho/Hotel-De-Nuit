using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 10 : le Théâtre Valcourt (z + 1200). Pas de bouts de carte : il faut capturer le « fantôme »,
        /// le Maître de Cérémonie, avec un piège à l'ancienne (voir GameManager.Theatre) :
        ///   - la cage du dompteur, hissée au treuil (coulisses cour) et lâchée au levier de la régie (coulisses jardin),
        ///     tombe sur la trappe au milieu de la scène ;
        ///   - la ficelle (pelote dans la fosse d'orchestre) tendue entre deux crochets de part et d'autre de la trappe,
        ///     et les bananes (corbeille de la Diva, loge 3) jetées devant : le Maître trébuche et glisse ;
        ///   - la clé de la loge de M. Valcourt est chez la Diva ; derrière la loge, son bureau et le téléphone d'urgence :
        ///     il faut appeler la police (12 s sans lâcher le combiné).
        /// Repère local : y = 0 au parterre ; la scène est à +1,2 m, vers +z. Hall (spawn) en z -14..-8, parterre
        /// z -8..16 (x ±14), fosse z 16..19 (−1,2 m), scène et coulisses z 19..31 (x ±20), couloir et loges z 31..37,
        /// loge et bureau de Valcourt côté cour (x 20..31, z 19..24).
        /// </summary>
        static partial class Level10Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 1200f);
            const float Stage = 1.2f, Pit = -1.2f, Roof = 14f;
            static readonly Vector3 Trap = new(0f, Stage, 24f);

            static Material _velvet10, _gilt10, _carpet10, _boards, _blackStage, _plaster10, _wallLoge, _iron, _hemp, _canvas10,
                _brick, _banana, _bulb, _mirror, _paper10, _phoneRed, _lampOff, _trapMat, _wood10, _beam10;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);
            static readonly List<Vector3> Loot = new();

            static void CreateMaterials10()
            {
                _velvet10 = GetMaterial("VeloursTheatre", Color.white, 0.2f);
                DesignTexture(_velvet10, "L9_velours", 0.6f);
                _gilt10 = GetMaterial("DorureTheatre", Color.white, 0.6f);
                DesignTexture(_gilt10, "L9_dorure", 0.5f);
                _carpet10 = GetMaterial("MoquetteTheatre", Color.white, 0.1f);
                DesignTexture(_carpet10, "L9_moquette", 1f, new Color(0.75f, 0.75f, 0.75f));
                _boards = GetMaterial("PlancherScene", Color.white, 0.05f);
                _boards.SetFloat("_EnvironmentReflections", 0f);
                _boards.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                DesignTexture(_boards, "L7_bois_verni", 1.2f, new Color(0.55f, 0.45f, 0.38f));
                _wood10 = GetMaterial("BoisTheatre", Color.white, 0.4f);
                DesignTexture(_wood10, "L9_acajou", 1f);
                _blackStage = GetMaterial("NoirCoulisses", new Color(0.035f, 0.035f, 0.04f), 0.1f);
                _plaster10 = GetMaterial("PlatreTheatre", Color.white, 0.15f);
                DesignTexture(_plaster10, "L8_platre_ecaille", 2f, new Color(0.7f, 0.66f, 0.6f));
                _wallLoge = GetMaterial("PapierLoges", Color.white, 0.15f);
                DesignTexture(_wallLoge, "L9_tapisserie", 0.6f, new Color(0.85f, 0.8f, 0.8f));
                _iron = GetMaterial("FerCage", new Color(0.16f, 0.15f, 0.14f), 0.55f);
                _hemp = GetMaterial("ChanvreCordage", new Color(0.62f, 0.52f, 0.34f), 0.1f);
                _canvas10 = GetMaterial("ToileDecorTheatre", Color.white, 0.1f);
                DesignTexture(_canvas10, "L8_toile_mannequin", 3f, new Color(0.45f, 0.55f, 0.6f));
                _brick = GetMaterial("BriquesMurees", new Color(0.42f, 0.24f, 0.18f), 0.1f);
                _banana = GetMaterial("PeauBanane", Level6Builder.Hex("E8C23A"), 0.3f);
                _bulb = GetMaterial("AmpouleLoge", new Color(1f, 0.9f, 0.7f), 0.8f, new Color(2.2f, 1.8f, 1.1f));
                _mirror = GetMaterial("MiroirLoge", new Color(0.55f, 0.6f, 0.62f), 0.95f);
                _paper10 = GetMaterial("PapierTheatre", Level6Builder.Hex("EFE8D6"), 0.1f);
                _phoneRed = GetMaterial("TelephoneRouge", Level6Builder.Hex("9E1B16"), 0.6f);
                _lampOff = GetMaterial("VoyantTelephone", new Color(0.5f, 0.05f, 0.04f), 0.6f, new Color(0.5f, 0.05f, 0.04f));
                _trapMat = GetMaterial("TrappeScene", new Color(0.14f, 0.1f, 0.08f), 0.3f);
                _beam10 = Level6Builder.Transparent("FaisceauPoursuite", new Color(1f, 0.95f, 0.8f, 0.06f), 0f);
            }

            public static void Build(LevelLayout level1)
            {
                CreateMaterials10();
                Loot.Clear();
                var root = new GameObject("Le Théâtre - Level 10").transform;
                root.position = Origin;
                var up = Pivot(root, "Niveau de la scène (+1,2 m)", new Vector3(0f, Stage, 0f), 0f);
                var lights = Group("Lumières", root);
                var doors = Group("Portes", root);
                var seats = Group("Fauteuils", root);
                var visuals = root.gameObject.AddComponent<TheatreVisuals>();

                BuildHall(root, lights);
                BuildHouse(root, seats, lights);
                BuildPit(root, lights, visuals);
                BuildStage(root, up, lights, visuals);
                BuildLoges(up, lights, visuals);
                BuildValcourt(up, doors, lights, visuals);

                // La fin (cinématique de la police devant l'hôtel) : un objet toujours actif dans la scène.
                var ending = new GameObject("Fin du Level 10 (police)").AddComponent<PoliceEnding>();
                BuildEndingActors(ending);

                DressTheatre(root, up);

                BuildLayout10(level1, root, doors, seats);
            }

            // ==================================================================
            // Hall d'entrée (spawn)
            // ==================================================================

            static void BuildHall(Transform root, Transform lights)
            {
                var hall = Group("Hall", root);
                Box("Sol du hall", hall, new Vector3(0f, -0.1f, -11f), new Vector3(16f, 0.2f, 6f), _carpet10);
                Box("Plafond du hall", hall, new Vector3(0f, 4.6f, -11f), new Vector3(16f, 0.2f, 6f), _plaster10);
                _wallMat = _wallLoge;
                _wallHeight = 4.5f;
                WallX(hall, -14f, -8f, 8f);
                WallZ(hall, -8f, -14f, -8f);
                WallZ(hall, 8f, -14f, -8f);
                // Les portes de la rue, condamnées (on est arrivé par la passerelle du balcon).
                foreach (var x in new[] { -1.1f, 1.1f })
                {
                    Box("Porte de la rue (condamnée)", hall, new Vector3(x, 1.4f, -13.85f), new Vector3(2f, 2.8f, 0.1f), _wood10, false);
                    Box("Planche clouée", hall, new Vector3(x, 1.5f, -13.78f), new Vector3(2.3f, 0.18f, 0.05f), _wood10, false, new Vector3(0f, 0f, x * 12f));
                }
                Box("Guichet", hall, new Vector3(-6f, 0.55f, -11f), new Vector3(1.2f, 1.1f, 3f), _wood10);
                Box("Vitre du guichet", hall, new Vector3(-6f, 1.6f, -11f), new Vector3(0.05f, 1f, 2.8f), _mirror, false);
                Label3D(hall, "BILLETTERIE", new Vector3(-5.35f, 2.3f, -11f), 90f, 0.02f, new Color(1f, 0.8f, 0.35f));
                Label3D(hall, "THÉÂTRE VALCOURT", new Vector3(0f, 3.7f, -13.85f), 0f, 0.045f, new Color(1f, 0.8f, 0.35f));
                Label3D(hall, "Ce soir : « LA DERNIÈRE REVUE » — 13 novembre 1957", new Vector3(0f, 3.1f, -13.85f), 0f, 0.016f, new Color(0.92f, 0.86f, 0.74f));
                // Affiches.
                foreach (var z in new[] { -12.5f, -9.5f })
                {
                    Box("Affiche", hall, new Vector3(7.88f, 1.8f, z), new Vector3(0.03f, 1.6f, 1.1f), _paper10, false);
                    Label3D(hall, "LA DERNIÈRE\nREVUE", new Vector3(7.85f, 2.1f, z), -90f, 0.012f, new Color(0.55f, 0.1f, 0.08f));
                }
                Lamp("Lustre du hall", hall, new Vector3(0f, 4.3f, -11f), 3f, 10f, true);
                Lamp("Applique du hall", hall, new Vector3(-6f, 3.9f, -9f), 0.9f, 6f, false);
                DepartureConsole(hall, new Vector3(5f, 0f, -12.6f), 180f);
                Wardrobe(hall, "Vestiaire du hall", new Vector3(-7.5f, 0f, -13f), 90f);
                Loot.Add(new Vector3(-6f, 1.15f, -11.8f));
            }

            // ==================================================================
            // La salle : parterre, balcon (décor), rangées de fauteuils
            // ==================================================================

            static void BuildHouse(Transform root, Transform seats, Transform lights)
            {
                var house = Group("Salle", root);
                Box("Sol du parterre", house, new Vector3(0f, -0.65f, 4f), new Vector3(28f, 1.3f, 24f), _carpet10);
                Box("Sol à côté de la fosse (jardin)", house, new Vector3(-10.5f, -0.65f, 17.5f), new Vector3(7f, 1.3f, 3f), _carpet10);
                Box("Sol à côté de la fosse (cour)", house, new Vector3(10.5f, -0.65f, 17.5f), new Vector3(7f, 1.3f, 3f), _carpet10);
                Box("Plafond de la salle", house, new Vector3(0f, Roof + 0.1f, 14.5f), new Vector3(40f, 0.2f, 45f), _plaster10, false);

                _wallMat = _velvet10;
                _wallHeight = Roof;
                WallX(house, -8f, -14f, 14f, new Vector2(-4f, 2.2f), new Vector2(4f, 2.2f));
                foreach (var x in new[] { -4f, 4f })
                    Box("Linteau", house, new Vector3(x, (2.8f + Roof) / 2f, -8f), new Vector3(2.2f, Roof - 2.8f, 0.2f), _velvet10, false);
                WallZ(house, -14f, -8f, 19f);
                WallZ(house, 14f, -8f, 19f);
                // Le cadre de scène doré.
                Box("Cadre de scène (fronton)", house, new Vector3(0f, 11.5f, 19f), new Vector3(28f, 5f, 0.6f), _gilt10, false);
                foreach (var x in new[] { -13.6f, 13.6f })
                    Box("Cadre de scène (pilier)", house, new Vector3(x, 4.5f, 19f), new Vector3(0.8f, 9f, 0.6f), _gilt10, false);
                Label3D(house, "VALCOURT", new Vector3(0f, 10.6f, 18.65f), 180f, 0.09f, new Color(0.25f, 0.15f, 0.05f));

                // Balcon (décor) : il surplombe le fond du parterre ; la passerelle du Level 9 y arrivait.
                Box("Balcon (dalle)", house, new Vector3(0f, 5.3f, -5.5f), new Vector3(28f, 0.4f, 5f), _plaster10, false);
                Box("Balcon (garde-corps)", house, new Vector3(0f, 6f, -3f), new Vector3(28f, 1f, 0.15f), _gilt10, false);
                for (int i = 0; i < 14; i++)
                    Box("Fauteuil vide du balcon", house, new Vector3(-12f + i * 1.85f, 5.9f, -4.4f), new Vector3(1.4f, 0.8f, 0.5f), _velvet10, false);

                // Les rangées (dossier = obstacle, on passe par les allées : centre et côtés).
                for (int r = 0; r < 13; r++)
                {
                    float z = -4f + r * 1.15f;
                    foreach (var side in new[] { -1f, 1f })
                    {
                        float cx = side * 5.4f;
                        Box("Rang " + (r + 1) + " (dossier)", seats, new Vector3(cx, 0.5f, z + 0.3f), new Vector3(8f, 1f, 0.12f), _velvet10);
                        Box("Rang " + (r + 1) + " (assises)", seats, new Vector3(cx, 0.42f, z), new Vector3(8f, 0.12f, 0.5f), _velvet10, false);
                        for (int k = 0; k <= 13; k++)
                            Box("Accoudoir", seats, new Vector3(cx - 4f + k * (8f / 13f), 0.6f, z + 0.05f), new Vector3(0.05f, 0.08f, 0.45f), _wood10, false);
                    }
                }
                Loot.Add(new Vector3(-5f, 0.55f, 1.75f));
                Loot.Add(new Vector3(6.4f, 0.55f, 8.65f));
                Loot.Add(new Vector3(-12.5f, 0.05f, 12f));

                foreach (var x in new[] { -13.8f, 13.8f })
                    foreach (var z in new[] { -2f, 8f })
                        PointLight(lights, "Applique de la salle", new Vector3(x * 0.98f, 4.5f, z), new Color(1f, 0.7f, 0.42f), 5f, 14f, false);
                Lamp("Lustre de la salle", house, new Vector3(0f, Roof - 1.2f, 4f), 3f, 20f, true);
                PointLight(lights, "Veilleuse de l'entrée de la salle", new Vector3(0f, 3f, -7f), new Color(0.9f, 0.55f, 0.3f), 1.5f, 8f, false);

                // La poursuite, accrochée au balcon, pointée sur le fond de scène.
                var spotRig = Pivot(house, "Poursuite (projecteur du balcon)", new Vector3(0f, 6.7f, -3.2f), 0f);
                Box("Corps de la poursuite", spotRig, Vector3.zero, new Vector3(0.4f, 0.4f, 0.9f), _blackStage, false);
                var target = new Vector3(0f, Stage + 1.5f, 27.5f);
                spotRig.localRotation = Quaternion.LookRotation(target - spotRig.localPosition);
            }

            // ==================================================================
            // La fosse d'orchestre (la pelote de ficelle)
            // ==================================================================

            static void BuildPit(Transform root, Transform lights, TheatreVisuals visuals)
            {
                var pit = Group("Fosse d'orchestre", root);
                Box("Fond de la fosse", pit, new Vector3(0f, Pit - 0.1f, 17.5f), new Vector3(14f, 0.2f, 3f), _boards);
                float run = 3.5f, angle = Mathf.Atan2(-Pit, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(run * run + Pit * Pit);
                Box("Rampe de la fosse", pit, new Vector3(-7f + run / 2f, Pit / 2f - 0.04f, 17.5f), new Vector3(len, 0.1f, 3f), _boards, true, new Vector3(0f, 0f, -angle));
                Box("Garde-corps de la fosse", pit, new Vector3(0f, 0.45f, 16.05f), new Vector3(14f, 0.9f, 0.1f), _wood10);
                Box("Main courante", pit, new Vector3(0f, 0.92f, 16.05f), new Vector3(14.1f, 0.06f, 0.16f), _gilt10, false);
                // Pupitres et chaises des musiciens (décor).
                for (int i = 0; i < 6; i++)
                {
                    float x = -2.5f + i * 1.7f;
                    Box("Chaise de musicien", pit, new Vector3(x, Pit + 0.25f, 18.2f), new Vector3(0.45f, 0.5f, 0.45f), _wood10, false);
                    Box("Pupitre", pit, new Vector3(x, Pit + 0.6f, 17.3f), new Vector3(0.5f, 0.04f, 0.35f), _blackStage, false, new Vector3(-30f, 0f, 0f));
                    Box("Pied de pupitre", pit, new Vector3(x, Pit + 0.3f, 17.35f), new Vector3(0.03f, 0.6f, 0.03f), _blackStage, false);
                    Box("Partition", pit, new Vector3(x, Pit + 0.63f, 17.28f), new Vector3(0.4f, 0.01f, 0.28f), _paper10, false, new Vector3(-30f, 0f, 0f));
                }
                Box("Contrebasse couchée", pit, new Vector3(-1f, Pit + 0.2f, 16.8f), new Vector3(0.6f, 0.25f, 1.6f), _wood10, false, new Vector3(0f, 70f, 0f));

                // La pelote, sur la chaise du chef d'orchestre.
                var pelote = Pivot(pit, "Pelote de ficelle", new Vector3(5.6f, Pit, 17.6f), 0f);
                Box("Tabouret du chef", pelote, new Vector3(0f, 0.3f, 0f), new Vector3(0.45f, 0.6f, 0.45f), _wood10, false);
                var ball = Box("Pelote", pelote, new Vector3(0f, 0.72f, 0f), Vector3.one * 0.26f, _hemp, false, null, PrimitiveType.Sphere);
                ball.isStatic = false;
                Prop(pelote.gameObject, TheatrePropKind.Pelote, new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 1.2f, 0.6f));
                visuals.pelote = ball;
                Label3D(pelote, "FICELLE — RÉGIE", new Vector3(0f, 0.62f, -0.24f), 180f, 0.005f, new Color(0.2f, 0.15f, 0.1f));
                PointLight(lights, "Lampe de pupitre", new Vector3(5f, Pit + 1f, 17.3f), new Color(1f, 0.85f, 0.55f), 2.5f, 5f, false);
                PointLight(lights, "Lampe de pupitre", new Vector3(-2f, Pit + 1f, 17.3f), new Color(1f, 0.85f, 0.55f), 2f, 5f, false);
                Loot.Add(new Vector3(2f, Pit + 0.05f, 18.4f));
            }

            // ==================================================================
            // La scène, les coulisses jardin (régie) et cour (treuil), la cage
            // ==================================================================

            static void BuildStage(Transform root, Transform up, Transform lights, TheatreVisuals visuals)
            {
                var stage = Group("Scène", root);
                Box("Plateau (scène et coulisses)", stage, new Vector3(0f, Stage / 2f, 25f), new Vector3(40f, Stage, 12f), _boards);
                Box("Plateau (couloir des loges)", stage, new Vector3(0f, Stage / 2f, 34f), new Vector3(40f, Stage, 6f), _boards);
                Box("Plateau (loge de Valcourt)", stage, new Vector3(25.5f, Stage / 2f, 21.5f), new Vector3(11f, Stage, 5f), _boards);
                Box("Nez de scène", stage, new Vector3(0f, Stage / 2f, 18.98f), new Vector3(28f, Stage, 0.06f), _gilt10, false);
                // Les rampes d'accès, de part et d'autre de la fosse.
                float run = 6f, angle = Mathf.Atan2(Stage, run) * Mathf.Rad2Deg, len = Mathf.Sqrt(run * run + Stage * Stage);
                foreach (var x in new[] { -12f, 12f })
                {
                    Box("Rampe d'accès à la scène", stage, new Vector3(x, Stage / 2f - 0.04f, 16f), new Vector3(3f, 0.1f, len), _boards, true, new Vector3(-angle, 0f, 0f));
                    Box("Rambarde de la rampe", stage, new Vector3(x - Mathf.Sign(x) * -1.55f, 0.9f, 16f), new Vector3(0.06f, 0.06f, len), _gilt10, false, new Vector3(-angle, 0f, 0f));
                }

                _wallMat = _blackStage;
                _wallHeight = Roof;
                WallX(stage, 19f, -20f, -14f);
                WallX(stage, 19f, 14f, 20f);
                WallZ(stage, -20f, 19f, 37f);
                WallZ(stage, 20f, 19f, 37f, new Vector2(21.5f, 1.6f));
                Box("Linteau (loge de Valcourt)", stage, new Vector3(20f, (Stage + 2.4f + Roof) / 2f, 21.5f), new Vector3(0.2f, Roof - Stage - 2.4f, 1.6f), _blackStage, false);
                WallX(stage, 37f, -20f, 20f);
                WallX(stage, 31f, -20f, 20f, new Vector2(-16f, 2f), new Vector2(0f, 2f), new Vector2(16f, 2f));
                foreach (var x in new[] { -16f, 0f, 16f })
                    Box("Linteau", stage, new Vector3(x, (Stage + 2.6f + Roof) / 2f, 31f), new Vector3(2f, Roof - Stage - 2.6f, 0.2f), _blackStage, false);

                // Rideaux, frise, toile de fond.
                foreach (var x in new[] { -12.3f, 12.3f })
                    Box("Rideau rouge (ouvert)", stage, new Vector3(x, Stage + 4f, 19.4f), new Vector3(2.4f, 8f, 0.25f), _velvet10, false);
                Box("Frise", stage, new Vector3(0f, 8.4f, 19.4f), new Vector3(27f, 1.6f, 0.25f), _velvet10, false);
                Box("Toile de fond", stage, new Vector3(0f, Stage + 4f, 29.8f), new Vector3(18f, 8f, 0.1f), _canvas10);
                foreach (var x in new[] { -14.5f, 14.5f })
                    for (int k = 0; k < 3; k++)
                        Box("Pendrillon", stage, new Vector3(x, Stage + 4.5f, 21f + k * 3.5f), new Vector3(3f, 9f, 0.1f), _blackStage, false);
                // Rampe de la scène (petites lampes au bord).
                for (int i = 0; i < 12; i++)
                    Box("Lampe de rampe", stage, new Vector3(-10f + i * (20f / 11f), Stage + 0.06f, 19.3f), new Vector3(0.25f, 0.1f, 0.15f), _bulb, false);
                foreach (var x in new[] { -6f, 0f, 6f })
                    PointLight(lights, "Rampe de la scène", new Vector3(x, Stage + 0.5f, 19.6f), new Color(1f, 0.6f, 0.35f), 3f, 9f, false);
                PointLight(lights, "Service de scène", new Vector3(0f, Stage + 7f, 25f), new Color(0.75f, 0.8f, 1f), 3.5f, 18f, true); // assez faible pour laisser vivre la servante
                foreach (var x in new[] { -16.5f, 16.5f })
                    foreach (var z in new[] { 21f, 28.5f })
                        PointLight(lights, "Lampe bleue de coulisse", new Vector3(x, Stage + 3.5f, z), new Color(0.45f, 0.55f, 1f), 3f, 9f, false);

                // La trappe et le piège.
                var trap = Pivot(stage, "Trappe (le piège)", Trap, 0f);
                Box("Trappe", trap, new Vector3(0f, 0.005f, 0f), new Vector3(2.4f, 0.01f, 2.4f), _trapMat, false);
                foreach (var s in new[] { -1f, 1f })
                {
                    Box("Liseré de la trappe", trap, new Vector3(s * 1.2f, 0.012f, 0f), new Vector3(0.05f, 0.01f, 2.45f), _paper10, false);
                    Box("Liseré de la trappe", trap, new Vector3(0f, 0.012f, s * 1.2f), new Vector3(2.45f, 0.01f, 0.05f), _paper10, false);
                }
                Label3D(trap, "X", new Vector3(0f, 0.02f, 0f), 0f, 0.05f, new Color(0.9f, 0.85f, 0.7f));
                foreach (var tm in trap.GetComponentsInChildren<TextMesh>()) tm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

                // Crochets de la ficelle (jardin à x -3, cour à x +3).
                foreach (var (x, kind) in new[] { (-3f, TheatrePropKind.CrochetJardin), (3f, TheatrePropKind.CrochetCour) })
                {
                    var hook = Pivot(stage, kind == TheatrePropKind.CrochetJardin ? "Crochet jardin" : "Crochet cour", Trap + new Vector3(x, 0f, 0f), 0f);
                    Box("Taquet", hook, new Vector3(0f, 0.12f, 0f), new Vector3(0.12f, 0.24f, 0.12f), _iron, false);
                    Box("Anneau", hook, new Vector3(0f, 0.27f, 0f), new Vector3(0.12f, 0.02f, 0.12f), _iron, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Prop(hook.gameObject, kind, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.5f));
                    var half = Box("Ficelle (un bout)", hook, new Vector3(-Mathf.Sign(x) * 0.5f, 0.1f, 0.25f), new Vector3(0.02f, 0.5f, 0.02f), _hemp, false, new Vector3(0f, -Mathf.Sign(x) * 30f, 90f), PrimitiveType.Cylinder);
                    half.isStatic = false;
                    half.SetActive(false);
                    if (kind == TheatrePropKind.CrochetJardin) visuals.ropeHalfJardin = half; else visuals.ropeHalfCour = half;
                }
                var rope = Box("Ficelle tendue", stage, Trap + new Vector3(0f, 0.22f, 0f), new Vector3(0.025f, 3f, 0.025f), _hemp, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                rope.isStatic = false;
                rope.SetActive(false);
                visuals.rope = rope;
                // L'endroit où jeter les bananes (devant la trappe, côté salle) et les peaux.
                var bananaSpot = Pivot(stage, "Bananes (devant le piège)", Trap + new Vector3(0f, 0f, -1.9f), 0f);
                Box("Repère au scotch", bananaSpot, new Vector3(0f, 0.004f, 0f), new Vector3(1.2f, 0.008f, 0.08f), _paper10, false, new Vector3(0f, 45f, 0f));
                Box("Repère au scotch", bananaSpot, new Vector3(0f, 0.004f, 0f), new Vector3(1.2f, 0.008f, 0.08f), _paper10, false, new Vector3(0f, -45f, 0f));
                Prop(bananaSpot.gameObject, TheatrePropKind.Bananes, new Vector3(0f, 0.05f, 0f), new Vector3(1.4f, 0.1f, 1.4f));
                var peels = Group("Peaux de banane", bananaSpot);
                var rng = new System.Random(10);
                for (int i = 0; i < 7; i++)
                {
                    var p = new Vector3((float)rng.NextDouble() * 2.2f - 1.1f, 0.025f, (float)rng.NextDouble() * 1.4f - 0.3f);
                    Box("Peau de banane", peels, p, new Vector3(0.22f, 0.03f, 0.07f), _banana, false, new Vector3(0f, (float)rng.NextDouble() * 180f, 0f), PrimitiveType.Capsule);
                }
                peels.gameObject.SetActive(false);
                visuals.peels = peels.gameObject;

                // La cage du dompteur (posée sur la trappe au début ; pas de collision : on passe au travers des barreaux).
                var cage = Pivot(root, "Cage du dompteur", Trap, 0f);
                const float cs = 2.4f, ch = 2.5f;
                foreach (var y in new[] { 0.03f, ch })
                    foreach (var s in new[] { -1f, 1f })
                    {
                        Box("Cadre", cage, new Vector3(s * cs / 2f, y, 0f), new Vector3(0.07f, 0.07f, cs), _iron, false);
                        Box("Cadre", cage, new Vector3(0f, y, s * cs / 2f), new Vector3(cs, 0.07f, 0.07f), _iron, false);
                    }
                for (int i = 0; i <= 8; i++)
                {
                    float o = -cs / 2f + i * cs / 8f;
                    foreach (var s in new[] { -1f, 1f })
                    {
                        Box("Barreau", cage, new Vector3(o, ch / 2f, s * cs / 2f), new Vector3(0.035f, ch / 2f, 0.035f), _iron, false, null, PrimitiveType.Cylinder);
                        Box("Barreau", cage, new Vector3(s * cs / 2f, ch / 2f, o), new Vector3(0.035f, ch / 2f, 0.035f), _iron, false, null, PrimitiveType.Cylinder);
                    }
                }
                Box("Dôme", cage, new Vector3(0f, ch + 0.2f, 0f), new Vector3(cs * 0.9f, 0.5f, cs * 0.9f), _iron, false, null, PrimitiveType.Sphere);
                Box("Câble de la cage", cage, new Vector3(0f, ch + 6f, 0f), new Vector3(0.05f, 6f, 0.05f), _iron, false, null, PrimitiveType.Cylinder);
                Label3D(cage, "CIRQUE VALCOURT — DANGER", new Vector3(0f, ch - 0.3f, -cs / 2f - 0.05f), 0f, 0.008f, new Color(0.85f, 0.2f, 0.1f));
                SetStaticRecursively(cage, false);
                visuals.cage = cage;
                visuals.cageDownY = Stage;
                visuals.cageUpY = 9.2f;
                var cageAudio = cage.gameObject.AddComponent<AudioSource>();
                cageAudio.playOnAwake = false;
                Spatial(cageAudio, 4f, 45f);
                visuals.cageAudio = cageAudio;
                Box("Poulie des cintres", stage, new Vector3(0f, Roof - 0.4f, 24f), new Vector3(0.5f, 0.12f, 0.5f), _iron, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Passerelle des cintres", stage, new Vector3(0f, Roof - 1f, 27f), new Vector3(30f, 0.1f, 1.2f), _iron, false);

                // --- Coulisses cour : le treuil de la cage ---
                var winch = Pivot(stage, "Treuil de la cage", new Vector3(16f, Stage, 24f), -90f);
                Box("Bâti", winch, new Vector3(0f, 0.55f, 0f), new Vector3(1.2f, 1.1f, 0.7f), _iron);
                Box("Tambour", winch, new Vector3(0f, 1.25f, 0f), new Vector3(0.5f, 0.55f, 0.5f), _hemp, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Manivelle", winch, new Vector3(0.7f, 1.25f, 0f), new Vector3(0.05f, 0.35f, 0.05f), _iron, false);
                Box("Poignée", winch, new Vector3(0.75f, 1.55f, 0f), new Vector3(0.18f, 0.05f, 0.05f), _wood10, false);
                Box("Câble vers les cintres", stage, new Vector3(16f, Stage + 7f, 24f), new Vector3(0.03f, 6f, 0.03f), _hemp, false, null, PrimitiveType.Cylinder);
                Label3D(winch, "CAGE — TREUIL", new Vector3(0f, 0.8f, -0.36f), 0f, 0.008f, new Color(0.9f, 0.85f, 0.7f));
                var winchProp = Prop(winch.gameObject, TheatrePropKind.Treuil, new Vector3(0f, 0.9f, 0f), new Vector3(1.6f, 1.8f, 1f));
                var winchAudio = winch.gameObject.AddComponent<AudioSource>();
                winchAudio.playOnAwake = false;
                Spatial(winchAudio, 2f, 30f);
                visuals.winchAudio = winchAudio;
                Lamp("Lampe de service (cour)", stage, new Vector3(16f, Stage + 3.2f, 25.5f), 2.5f, 8f, false);
                // Malles de tournée et accessoires (cour).
                Container(stage, ContainerKind.Malle, new Vector3(18.6f, Stage, 28f), -90f);
                Box("Caisse de décor", stage, new Vector3(18.6f, Stage + 0.6f, 26f), new Vector3(1.6f, 1.2f, 1.6f), _wood10);
                Wardrobe(stage, "Coulisses cour", new Vector3(19.3f, Stage, 29.8f), -90f);
                Loot.Add(new Vector3(17.5f, Stage + 0.05f, 30f));

                // --- Coulisses jardin : la régie (levier de la cage, poursuite) ---
                var desk = Pivot(stage, "Régie", new Vector3(-16.5f, Stage, 23.5f), 90f);
                Box("Pupitre de la régie", desk, new Vector3(0f, 0.5f, 0f), new Vector3(3f, 1f, 0.8f), _wood10);
                Box("Jeu d'orgue", desk, new Vector3(0f, 1.05f, 0f), new Vector3(2.6f, 0.1f, 0.6f), _blackStage, false, new Vector3(-12f, 0f, 0f));
                for (int i = 0; i < 12; i++)
                    Box("Manette", desk, new Vector3(-1.1f + i * 0.2f, 1.14f, 0f), new Vector3(0.04f, 0.1f, 0.04f), _gilt10, false);
                Label3D(desk, "RÉGIE", new Vector3(0f, 0.6f, 0.41f), 0f, 0.012f, new Color(0.9f, 0.85f, 0.7f));
                var lever = Pivot(stage, "Levier de la cage", new Vector3(-15.6f, Stage, 22f), 90f);
                Box("Socle du levier", lever, new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 0.4f), _iron);
                Box("Levier", lever, new Vector3(0f, 1.2f, 0f), new Vector3(0.06f, 0.6f, 0.06f), _iron, false, new Vector3(-20f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Pommeau rouge", lever, new Vector3(0f, 1.75f, 0.2f), Vector3.one * 0.13f, _phoneRed, false, null, PrimitiveType.Sphere);
                Label3D(lever, "CAGE — LARGAGE", new Vector3(0f, 0.7f, 0.21f), 0f, 0.007f, new Color(0.9f, 0.3f, 0.2f));
                Prop(lever.gameObject, TheatrePropKind.Levier, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.9f, 0.7f));
                var spotSwitch = Pivot(stage, "Commande de la poursuite", new Vector3(-15.6f, Stage, 25.2f), 90f);
                Box("Boîtier", spotSwitch, new Vector3(0f, 1.1f, 0f), new Vector3(0.4f, 0.5f, 0.2f), _blackStage);
                Box("Pied", spotSwitch, new Vector3(0f, 0.45f, 0f), new Vector3(0.08f, 0.9f, 0.08f), _iron, false);
                Box("Interrupteur", spotSwitch, new Vector3(0f, 1.15f, 0.11f), new Vector3(0.08f, 0.14f, 0.04f), _gilt10, false);
                Label3D(spotSwitch, "POURSUITE", new Vector3(0f, 1.42f, 0.11f), 0f, 0.006f, new Color(0.9f, 0.85f, 0.7f));
                Prop(spotSwitch.gameObject, TheatrePropKind.Poursuite, new Vector3(0f, 1f, 0f), new Vector3(0.6f, 1.6f, 0.5f));
                Lamp("Lampe de la régie", stage, new Vector3(-16.5f, Stage + 3f, 23.5f), 2.5f, 8f, true);
                Container(stage, ContainerKind.Coffre, new Vector3(-18.8f, Stage, 28.5f), 90f);
                Wardrobe(stage, "Coulisses jardin", new Vector3(-19.3f, Stage, 20.8f), 90f);
                Loot.Add(new Vector3(-17.5f, Stage + 0.05f, 30f));
                Loot.Add(new Vector3(-6f, Stage + 0.05f, 28.5f));
                Loot.Add(new Vector3(7f, Stage + 0.05f, 21f));

                // La lumière de la poursuite (allumée par la régie).
                var spot = PointLight(lights, "Lumière de la poursuite", new Vector3(0f, 6.7f, -3f), new Color(1f, 0.95f, 0.82f), 0f, 45f, true);
                spot.type = LightType.Spot;
                spot.spotAngle = 9f;
                spot.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, Stage + 1.3f, 27.5f) - new Vector3(0f, 6.7f, -3f));
                spot.enabled = false;
                spot.gameObject.isStatic = false;
                visuals.followSpot = spot;
                var beamDir = new Vector3(0f, Stage + 1.3f, 27.5f) - new Vector3(0f, 6.7f, -3.2f);
                var beam = Visual(PrimitiveType.Cylinder, "Faisceau de la poursuite", root, new Vector3(0f, 6.7f, -3.2f) + beamDir / 2f,
                    new Vector3(1.6f, beamDir.magnitude / 2f, 1.6f), _beam10);
                beam.transform.localRotation = Quaternion.FromToRotation(Vector3.up, beamDir.normalized);
                beam.SetActive(false);
                visuals.followSpotBeam = beam;
            }

            // ==================================================================
            // Le couloir des loges (loge 3 : la Diva, la corbeille de fruits et la clé)
            // ==================================================================

            static readonly string[] LogeNames = { "Loge 1 — LES GIRLS", "Loge 2 — M. FÉLIX, MAGICIEN", "Loge 3 — Mlle ROSALIE, DIVA",
                "Loge 4 — LES FRÈRES BOLO", "Loge 5 — Mme IRMA, VOYANTE", "Loge 6 — LE DOMPTEUR" };

            static void BuildLoges(Transform up, Transform lights, TheatreVisuals visuals)
            {
                var loges = Group("Couloir des loges", up);
                _wallMat = _wallLoge;
                _wallHeight = 3f;
                WallX(loges, 33f, -20f, 20f, new Vector2(-16f, 1.6f), new Vector2(-10f, 1.6f), new Vector2(-6f, 1.6f), new Vector2(-2f, 1.6f),
                    new Vector2(2f, 1.6f), new Vector2(6f, 1.6f), new Vector2(10f, 1.6f), new Vector2(16f, 1.6f));
                foreach (var x in new[] { -12f, -8f, -4f, 0f, 4f, 8f, 12f }) WallZ(loges, x, 33f, 37f);
                Box("Plafond des loges", loges, new Vector3(0f, 3.1f, 34f), new Vector3(40f, 0.2f, 6f), _plaster10, false);
                for (int i = 0; i < 6; i++)
                {
                    float cx = -10f + i * 4f;
                    Label3D(loges, LogeNames[i], new Vector3(cx, 2.55f, 32.88f), 180f, 0.006f, new Color(0.95f, 0.85f, 0.6f));
                    // Coiffeuse et miroir à ampoules contre le mur du fond.
                    Box("Coiffeuse", loges, new Vector3(cx, 0.4f, 36.55f), new Vector3(2.2f, 0.8f, 0.7f), _wood10);
                    Box("Miroir", loges, new Vector3(cx, 1.55f, 36.88f), new Vector3(1.6f, 1f, 0.03f), _mirror, false);
                    for (int k = 0; k < 6; k++)
                        Box("Ampoule du miroir", loges, new Vector3(cx - 0.85f + k * 0.34f, 2.1f, 36.85f), Vector3.one * 0.07f, _bulb, false, null, PrimitiveType.Sphere);
                    PointLight(lights, "Miroir de la loge " + (i + 1), new Vector3(cx, Stage + 2f, 36.2f), new Color(1f, 0.8f, 0.55f), i == 2 ? 3f : 1.8f, 5f, false);
                    if (i == 0 || i == 3 || i == 5) Wardrobe(loges, LogeNames[i], new Vector3(cx + 1.35f, 0f, 34.3f), -90f);
                    if (i == 1 || i == 4) Container(loges, ContainerKind.Malle, new Vector3(cx - 1.3f, 0f, 34.6f), 90f);
                    Loot.Add(new Vector3(cx + (i % 2 == 0 ? -1.2f : 1.2f), Stage + 0.85f, 36.5f));
                }
                Lamp("Ampoule du couloir des loges", loges, new Vector3(-8f, 2.8f, 32f), 2f, 8f, true);
                Lamp("Ampoule du couloir des loges", loges, new Vector3(8f, 2.8f, 32f), 2f, 8f, false);
                Lamp("Ampoule du couloir des loges", loges, new Vector3(-16f, 2.8f, 32f), 1.5f, 7f, false);
                Lamp("Ampoule du couloir des loges", loges, new Vector3(16f, 2.8f, 32f), 1.5f, 7f, false);

                // Loge 3 : la Diva (bouquets, corbeille de fruits, clé).
                Box("Bouquet fané", loges, new Vector3(-3.3f, 1f, 36.5f), new Vector3(0.3f, 0.4f, 0.3f), _banana, false, null, PrimitiveType.Sphere);
                Box("Paravent", loges, new Vector3(-0.7f, 0.9f, 34.2f), new Vector3(0.05f, 1.8f, 1.5f), _velvet10, false, new Vector3(0f, 20f, 0f));
                var basket = Pivot(loges, "Corbeille de fruits de la Diva", new Vector3(-2.7f, 0.8f, 36.45f), 180f);
                Box("Corbeille", basket, new Vector3(0f, 0.07f, 0f), new Vector3(0.45f, 0.14f, 0.32f), _hemp, false, null, PrimitiveType.Cylinder);
                var bunch = Group("Bananes", basket);
                for (int k = 0; k < 4; k++)
                    Box("Banane", bunch, new Vector3(-0.1f + k * 0.07f, 0.18f, 0f), new Vector3(0.06f, 0.12f, 0.06f), _banana, false, new Vector3(0f, 0f, 70f + k * 8f), PrimitiveType.Capsule);
                Box("Pomme", basket, new Vector3(0.12f, 0.16f, 0.08f), Vector3.one * 0.08f, _phoneRed, false, null, PrimitiveType.Sphere);
                SetStaticRecursively(basket, false);
                Prop(basket.gameObject, TheatrePropKind.Corbeille, new Vector3(0f, 0.15f, 0f), new Vector3(0.6f, 0.35f, 0.5f));
                visuals.basketBananas = bunch.gameObject;
                Label3D(loges, "« Pour ma Rosalie. E.V. »", new Vector3(-2.7f, 0.82f, 36.2f), 180f, 0.003f, new Color(0.2f, 0.15f, 0.1f));
                var key = Pivot(loges, "Clé de la loge de M. Valcourt", new Vector3(-1.4f, 0.8f, 36.4f), 0f);
                var keyVisual = Group("Clé", key);
                Box("Anneau de la clé", keyVisual, new Vector3(0f, 0.012f, 0f), new Vector3(0.06f, 0.01f, 0.06f), _gilt10, false, null, PrimitiveType.Cylinder);
                Box("Tige de la clé", keyVisual, new Vector3(0.08f, 0.012f, 0f), new Vector3(0.12f, 0.012f, 0.015f), _gilt10, false);
                Box("Étiquette", keyVisual, new Vector3(-0.07f, 0.008f, 0.04f), new Vector3(0.08f, 0.004f, 0.05f), _paper10, false);
                SetStaticRecursively(key, false);
                Prop(key.gameObject, TheatrePropKind.CleDiva, new Vector3(0f, 0.08f, 0f), new Vector3(0.35f, 0.2f, 0.3f));
                visuals.divaKey = keyVisual.gameObject;

                // Les réserves (au bout du couloir).
                foreach (var s in new[] { -1f, 1f })
                {
                    Container(loges, ContainerKind.Coffre, new Vector3(s * 18.6f, 0f, 35.8f), s < 0 ? 90f : -90f);
                    Box("Toile roulée", loges, new Vector3(s * 15f, 0.25f, 36.4f), new Vector3(0.5f, 2f, 0.5f), _canvas10, true, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Label3D(loges, "RÉSERVE", new Vector3(s * 16f, 2.55f, 32.88f), 180f, 0.008f, new Color(0.95f, 0.85f, 0.6f));
                    Loot.Add(new Vector3(s * 17f, Stage + 0.05f, 34.2f));
                }
            }

            // ==================================================================
            // La loge et le bureau de M. Valcourt (le téléphone d'urgence)
            // ==================================================================

            static void BuildValcourt(Transform up, Transform doors, Transform lights, TheatreVisuals visuals)
            {
                var v = Group("Loge et bureau de M. Valcourt", up);
                _wallMat = _wallLoge;
                _wallHeight = 3f;
                WallX(v, 19f, 20f, 31f);
                WallX(v, 24f, 20f, 31f);
                WallZ(v, 31f, 19f, 24f);
                WallZ(v, 25f, 19f, 24f, new Vector2(21.5f, 1.6f));
                Box("Plafond", v, new Vector3(25.5f, 3.1f, 21.5f), new Vector3(11f, 0.2f, 5f), _plaster10, false);
                AnyDoor(doors, new Vector3(20f, Stage, 20.7f), 0f, 90f, "la loge de M. Valcourt", true);
                Label3D(v, "M. E. VALCOURT — DIRECTION", new Vector3(19.88f, 2.55f, 21.5f), -90f, 0.006f, new Color(0.95f, 0.85f, 0.6f));

                // La loge : le secret du « fantôme ».
                Box("Coiffeuse", v, new Vector3(22.5f, 0.4f, 23.55f), new Vector3(2.2f, 0.8f, 0.7f), _wood10);
                Box("Miroir", v, new Vector3(22.5f, 1.55f, 23.88f), new Vector3(1.6f, 1f, 0.03f), _mirror, false);
                Box("Pot de maquillage blanc", v, new Vector3(22f, 0.86f, 23.5f), new Vector3(0.1f, 0.08f, 0.1f), _paper10, false, null, PrimitiveType.Cylinder);
                Box("Mannequin (habit de cérémonie de rechange)", v, new Vector3(24.2f, 1.1f, 19.6f), new Vector3(0.45f, 0.75f, 0.3f), _blackStage, false, null, PrimitiveType.Capsule);
                Box("Haut-de-forme", v, new Vector3(24.2f, 2.05f, 19.6f), new Vector3(0.3f, 0.2f, 0.3f), _blackStage, false, null, PrimitiveType.Cylinder);
                Box("Lampe-projecteur démontée", v, new Vector3(21.3f, 0.92f, 23.5f), new Vector3(0.26f, 0.22f, 0.3f), _gilt10, false);
                Label3D(v, "Ne pas oublier : ressortir par le dessous de scène.", new Vector3(22.5f, 0.82f, 23.3f), 180f, 0.003f, new Color(0.2f, 0.15f, 0.1f));
                foreach (var tm in v.GetComponentsInChildren<TextMesh>())
                    if (tm.text.StartsWith("Ne pas")) tm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                PointLight(lights, "Lampe de la loge de Valcourt", new Vector3(22.5f, Stage + 2.3f, 22.5f), new Color(1f, 0.75f, 0.5f), 2.5f, 6f, false);
                Wardrobe(v, "Loge de M. Valcourt", new Vector3(20.9f, 0f, 19.6f), 0f);
                Loot.Add(new Vector3(23.4f, Stage + 0.85f, 23.5f));

                // Le bureau : le téléphone d'urgence (à fil), un mur muré.
                Box("Bureau", v, new Vector3(28f, 0.4f, 21.5f), new Vector3(1.8f, 0.8f, 0.9f), _wood10);
                Box("Fauteuil", v, new Vector3(29.4f, 0.5f, 21.5f), new Vector3(0.6f, 1f, 0.6f), _velvet10);
                Box("Sous-main", v, new Vector3(28f, 0.81f, 21.5f), new Vector3(0.8f, 0.01f, 0.5f), _velvet10, false);
                var phone = Pivot(v, "Téléphone d'urgence", new Vector3(26.2f, 0f, 23.6f), 180f);
                Box("Console murale", phone, new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.6f, 0.2f), _phoneRed);
                Box("Combiné", phone, new Vector3(0f, 1.42f, 0.13f), new Vector3(0.08f, 0.32f, 0.08f), _blackStage, false, new Vector3(0f, 0f, 0f), PrimitiveType.Capsule);
                Box("Cadran", phone, new Vector3(0f, 1.2f, 0.11f), new Vector3(0.18f, 0.01f, 0.18f), _paper10, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Fil en spirale", phone, new Vector3(0.12f, 1.05f, 0.1f), new Vector3(0.04f, 0.25f, 0.04f), _blackStage, false, null, PrimitiveType.Cylinder);
                var lamp = Box("Voyant", phone, new Vector3(0f, 1.66f, 0.1f), Vector3.one * 0.06f, _lampOff, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                visuals.phoneLamp = lamp.GetComponent<Renderer>();
                Label3D(phone, "URGENCE — POLICE : 17", new Vector3(0f, 1.82f, 0.1f), 0f, 0.006f, new Color(0.95f, 0.9f, 0.8f));
                Prop(phone.gameObject, TheatrePropKind.Telephone, new Vector3(0f, 1.3f, 0.1f), new Vector3(0.7f, 0.9f, 0.5f));
                Box("Porte murée", v, new Vector3(30.9f, 1.15f, 21.5f), new Vector3(0.1f, 2.3f, 1.3f), _brick, false);
                Label3D(v, "Muré après la soirée du 13/11/1957 — E.V.", new Vector3(30.82f, 2.5f, 21.5f), 90f, 0.004f, new Color(0.95f, 0.9f, 0.8f));
                Box("Portrait de M. Valcourt", v, new Vector3(28f, 1.8f, 19.12f), new Vector3(0.9f, 1.1f, 0.04f), _gilt10, false);
                Box("Toile du portrait", v, new Vector3(28f, 1.8f, 19.15f), new Vector3(0.75f, 0.95f, 0.02f), _blackStage, false);
                Lamp("Lampe du bureau", v, new Vector3(28f, 2.8f, 21.5f), 2.5f, 7f, true);
                Container(v, ContainerKind.CoffreFort, new Vector3(30.4f, 0f, 19.6f), 0f);
                Loot.Add(new Vector3(28.4f, Stage + 0.85f, 21.4f));
            }

            /// <summary>
            /// Les acteurs de la cinématique de fin (modèles inactifs, copiés par PoliceEnding) : Edmond Valcourt démasqué
            /// (habit noir, plastron, nœud papillon, cheveux blancs, moustache) et deux agents de police (uniforme, casquette).
            /// Même corps articulé que les clients du Level 4, avec visage.
            /// </summary>
            static void BuildEndingActors(PoliceEnding ending)
            {
                var parent = ending.transform;
                var black = GetMaterial("HabitValcourt", Level6Builder.Hex("15151A"), 0.35f);
                var white = GetMaterial("PlastronValcourt", Level6Builder.Hex("E9E4D8"), 0.25f);
                var shoes = GetMaterial("VernisNoir", Level6Builder.Hex("0A0A0A"), 0.8f);
                var oldSkin = GetMaterial("PeauValcourt", Level6Builder.Hex("C9A48C"), 0.35f);
                var whiteHair = GetMaterial("CheveuxBlancs", Level6Builder.Hex("D8D6D0"), 0.3f);
                var body = new GameObject("Modèle - Edmond Valcourt").transform;
                body.SetParent(parent, false);
                var v = Level4Builder.BuildFigure(body, black, black, oldSkin, whiteHair, shoes);
                Visual(PrimitiveType.Cube, "Plastron", v.torso, new Vector3(0f, 0.3f, 0.117f), new Vector3(0.1f, 0.22f, 0.015f), white);
                Visual(PrimitiveType.Cube, "Nœud papillon", v.torso, new Vector3(0f, 0.42f, 0.122f), new Vector3(0.09f, 0.035f, 0.02f), black);
                Visual(PrimitiveType.Cube, "Moustache", v.head, new Vector3(0f, 0.075f, 0.113f), new Vector3(0.075f, 0.016f, 0.02f), whiteHair);
                ending.valcourtModel = v;
                body.gameObject.SetActive(false);

                var navy = GetMaterial("UniformeAgent", Level6Builder.Hex("141B33"), 0.3f);
                var navyDark = GetMaterial("PantalonAgent", Level6Builder.Hex("0D1120"), 0.3f);
                var badge = GetMaterial("InsigneAgentOr", Level6Builder.Hex("C9A34A"), 0.8f);
                var skins = new[] { GetMaterial("PeauAgentA", Level6Builder.Hex("D7AE92"), 0.35f), GetMaterial("PeauAgentB", Level6Builder.Hex("7A5340"), 0.35f) };
                var hairs = new[] { GetMaterial("CheveuxAgentA", Level6Builder.Hex("3B2A1E"), 0.3f), GetMaterial("CheveuxAgentB", Level6Builder.Hex("15110E"), 0.3f) };
                var agents = new HotelDeNuit.Monsters.HumanRig[2];
                for (int i = 0; i < 2; i++)
                {
                    var ab = new GameObject("Modèle - Agent de police " + (i + 1)).transform;
                    ab.SetParent(parent, false);
                    var a = Level4Builder.BuildFigure(ab, navy, navyDark, skins[i], hairs[i], shoes);
                    Visual(PrimitiveType.Cylinder, "Casquette", a.head, new Vector3(0f, 0.26f, -0.01f), new Vector3(0.235f, 0.045f, 0.245f), navy);
                    Visual(PrimitiveType.Cylinder, "Bandeau de la casquette", a.head, new Vector3(0f, 0.225f, -0.01f), new Vector3(0.225f, 0.02f, 0.235f), navyDark);
                    Visual(PrimitiveType.Cube, "Visière", a.head, new Vector3(0f, 0.215f, 0.12f), new Vector3(0.19f, 0.012f, 0.09f), shoes, new Vector3(12f, 0f, 0f));
                    Visual(PrimitiveType.Cube, "Plaque de casquette", a.head, new Vector3(0f, 0.245f, 0.118f), new Vector3(0.04f, 0.035f, 0.01f), badge);
                    Visual(PrimitiveType.Cube, "Insigne", a.torso, new Vector3(-0.09f, 0.33f, 0.118f), new Vector3(0.05f, 0.06f, 0.01f), badge);
                    Visual(PrimitiveType.Cube, "Ceinturon", a.pelvis, new Vector3(0f, 0.02f, 0f), new Vector3(0.4f, 0.06f, 0.28f), shoes);
                    Visual(PrimitiveType.Cube, "Talkie", a.torso, new Vector3(0.1f, 0.36f, 0.12f), new Vector3(0.04f, 0.08f, 0.025f), shoes);
                    agents[i] = a;
                    ab.gameObject.SetActive(false);
                }
                ending.agentModels = agents;
            }

            static TheatreProp Prop(GameObject go, TheatrePropKind kind, Vector3 center, Vector3 size)
            {
                var col = go.AddComponent<BoxCollider>();
                col.center = center;
                col.size = size;
                var prop = go.AddComponent<TheatreProp>();
                prop.kind = kind;
                go.isStatic = false;
                return prop;
            }

            // ==================================================================
            // LevelLayout
            // ==================================================================

            static void BuildLayout10(LevelLayout level1, Transform root, Transform doors, Transform seats)
            {
                var go = new GameObject("LevelLayout - Level 10");
                var layout = go.AddComponent<LevelLayout>();
                var t = go.transform;
                layout.levelNumber = GameManager.TheatreLevel;
                layout.levelName = "le Théâtre";
                layout.mapPiecesRequired = 1; // donné par la fin (capture + police)
                layout.hasPowerCuts = false;
                layout.poweredLights = null;
                layout.exitHint = "Capturez le fantôme : cage, ficelle, bananes... et la police.";

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f,
                    W(-1.2f, 0.05f, -11.5f), W(1.2f, 0.05f, -11.5f), W(-1.2f, 0.05f, -10f), W(1.2f, 0.05f, -10f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(3f, 0.05f, -10f), 90f);
                var lootW = new Vector3[Loot.Count];
                for (int i = 0; i < Loot.Count; i++) lootW[i] = Origin + Loot[i];
                layout.lootPoints = Points(Group("Butin", t), 0f, lootW);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);
                layout.laundryBounds = new Bounds(W(0f, -50f, 0f), Vector3.zero);
                layout.laundryKeyPoints = new Transform[0];
                layout.hasExitDoor = false;

                layout.trapCenter = Point(t, "Centre du piège", Origin + Trap, 0f);
                layout.ceremonyStart = Point(t, "Le Maître : fond de scène", W(0f, Stage + 0.05f, 27.5f), 180f);
                layout.ceremonyPoints = Points(Group("Le Maître : apparitions", t), 180f,
                    W(0f, Stage + 0.05f, 27.5f), W(0f, 0.05f, 6f), W(-8f, Stage + 0.05f, 32f), W(8f, Stage + 0.05f, 32f),
                    W(17f, Stage + 0.05f, 27f), W(-17f, Stage + 0.05f, 28f), W(0f, Pit + 0.05f, 18f), W(22.5f, Stage + 0.05f, 21.5f));
                layout.patrolPoints = layout.ceremonyPoints;

                layout.rooms = new[]
                {
                    RoomInfo10("Hall", W(0f, 2f, -11f), new Vector3(16f, 4.5f, 6f)),
                    RoomInfo10("Parterre", W(0f, 3f, 4f), new Vector3(28f, 8f, 24f)),
                    RoomInfo10("Fosse d'orchestre", W(0f, -0.4f, 17.5f), new Vector3(14f, 2f, 3f)),
                    RoomInfo10("Scène", W(0f, Stage + 3f, 25f), new Vector3(28f, 7f, 12f)),
                    RoomInfo10("Coulisses jardin (régie)", W(-17f, Stage + 3f, 25f), new Vector3(6f, 7f, 12f)),
                    RoomInfo10("Coulisses cour (treuil)", W(17f, Stage + 3f, 25f), new Vector3(6f, 7f, 12f)),
                    RoomInfo10("Couloir des loges", W(0f, Stage + 1.5f, 32f), new Vector3(40f, 3f, 2f)),
                    RoomInfo10("Loge de la Diva", W(-2f, Stage + 1.5f, 35f), new Vector3(4f, 3f, 4f)),
                    RoomInfo10("Loges", W(0f, Stage + 1.5f, 35f), new Vector3(40f, 3f, 4f)),
                    RoomInfo10("Loge de M. Valcourt", W(22.5f, Stage + 1.5f, 21.5f), new Vector3(5f, 3f, 5f)),
                    RoomInfo10("Bureau de M. Valcourt", W(28f, Stage + 1.5f, 21.5f), new Vector3(6f, 3f, 5f)),
                };
                layout.mapBounds = new Bounds(W(5f, 2f, 11.5f), new Vector3(54f, 12f, 54f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(W(0f, 1.5f, -11f), new Vector3(16f, 3f, 6f));
                layout.navMeshBounds = new Bounds(W(5f, 1f, 11.5f), new Vector3(56f, 10f, 56f));
                layout.navMeshIgnore = new[] { doors };

                var fogGo = new GameObject("Ambiance du théâtre");
                fogGo.transform.SetParent(root, false);
                var fog = fogGo.AddComponent<AmbianceZone>();
                fog.bounds = new Bounds(W(5f, 5f, 11.5f), new Vector3(56f, 20f, 56f));
                fog.fogColor = new Color(0.03f, 0.02f, 0.025f);
                fog.fogDensity = 0.016f;
            }

            static LevelLayout.RoomInfo RoomInfo10(string name, Vector3 center, Vector3 size) => new() { name = name, bounds = new Bounds(center, size) };
        }
    }
}
