using UnityEngine;
using HotelDeNuit.World;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 10, le Théâtre (16/12) : foyer, grand lustre et loges de la salle, rideaux plissés, ville
        /// peinte en fond de scène, herses et guindes, instruments de la fosse, et un univers par loge d'artiste.
        /// Le piège (trappe, crochets, bananes, levier, treuil) reste dégagé et bien visible.
        /// </summary>
        static partial class Level10Builder
        {
            static readonly Color Gold10 = new(0.95f, 0.82f, 0.5f), Ink10 = new(0.3f, 0.07f, 0.05f);

            static void DressTheatre(Transform root, Transform up)
            {
                var d = Group("Embellissement", root);
                DressFoyer(Group("Décor du hall", d));
                DressHouse(Group("Décor de la salle", d));
                DressOrchestra(Group("Décor de la fosse", d));
                DressScene(Group("Décor de la scène", d));
                GhostLight(Group("La servante", d));
                DressLoges(Group("Décor des loges", up));
                DressValcourt(Group("Décor de chez Valcourt", up));
            }

            static void DressFoyer(Transform d)
            {
                // Guichet : cadre doré, barreaux, rouleau de tickets, tarifs.
                foreach (var z in new[] { -12.45f, -11.5f, -10.5f, -9.55f }) Box("Montant du guichet", d, new Vector3(-6f, 1.65f, z), new Vector3(0.1f, 1.1f, 0.08f), _gilt10, false);
                Box("Fronton du guichet", d, new Vector3(-6f, 2.22f, -11f), new Vector3(0.18f, 0.16f, 3.1f), _gilt10, false);
                Box("Tablette du guichet", d, new Vector3(-5.35f, 1.12f, -11f), new Vector3(0.3f, 0.05f, 3f), _gilt10, false);
                Box("Rouleau de tickets", d, new Vector3(-5.4f, 1.22f, -10.4f), new Vector3(0.14f, 0.04f, 0.14f), Kit.Red, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                for (int i = 0; i < 6; i++) Box("Ticket", d, new Vector3(-5.22f + i * 0.02f, 1.15f - i * 0.06f, -10.4f), new Vector3(0.006f, 0.055f, 0.05f), Kit.Red, false, new Vector3(0f, 0f, i * 4f));
                Kit.Poster(d, new Vector3(-7.88f, 2.1f, -9.4f), 90f, 0.9f, 1.2f, "TARIFS", "Balcon  300 F\nParterre  500 F\nLoges  complet", Kit.Paper, Ink10, true);
                // Rideaux des deux portes de la salle, et entre elles la distribution.
                foreach (var x in new[] { -4f, 4f })
                    foreach (var s in new[] { -1f, 1f })
                    {
                        Kit.Drape(d, new Vector3(x + s * 1.3f, 0f, -8.2f), 180f, 0.55f, 2.95f, _velvet10, 0.11f);
                        Box("Embrasse", d, new Vector3(x + s * 1.3f, 1.2f, -8.28f), new Vector3(0.6f, 0.07f, 0.2f), _gilt10, false);
                    }
                var cast = Pivot(d, "La distribution", new Vector3(0f, 2f, -8.14f), 180f);
                Box("Cadre", cast, Vector3.zero, new Vector3(2.6f, 1.8f, 0.06f), _gilt10, false);
                Box("Feuille", cast, new Vector3(0f, 0f, 0.012f), new Vector3(2.4f, 1.6f, 0.06f), _paper10, false);
                Label3D(cast, "DISTRIBUTION", new Vector3(0f, 0.62f, 0.048f), 0f, 0.016f, Ink10);
                Label3D(cast, "Mlle Rosalie, la Diva\nLes Girls\nM. Félix, magicien\nLes Frères Bolo\nMme Irma, voyante\nLe Dompteur et ses fauves", new Vector3(0f, -0.1f, 0.048f), 0f, 0.0115f, new Color(0.16f, 0.1f, 0.08f));
                Kit.Stanchions(d, new Vector3(-2.4f, 0f, -8.75f), new Vector3(2.4f, 0f, -8.75f), 4);
                // Grands miroirs dorés de part et d'autre des portes de la rue, consoles et vases.
                foreach (var x in new[] { -4.2f, 2.9f })
                {
                    Box("Cadre du miroir", d, new Vector3(x, 2f, -13.87f), new Vector3(1.3f, 2.2f, 0.06f), _gilt10, false);
                    Box("Miroir", d, new Vector3(x, 2f, -13.85f), new Vector3(1.1f, 2f, 0.06f), _mirror, false);
                }
                Kit.Pilaster(d, new Vector3(-2.75f, 0f, -13.88f), 0f, 0.5f, 4.4f, _wood10, _gilt10);
                Kit.Pilaster(d, new Vector3(7.88f, 0f, -11f), -90f, 0.5f, 4.4f, _wood10, _gilt10);
                foreach (var z in new[] { -12.5f, -9.5f }) Box("Cadre d'affiche", d, new Vector3(7.885f, 1.8f, z), new Vector3(0.025f, 1.76f, 1.26f), _gilt10, false);
                Box("Corniche", d, new Vector3(0f, 4.38f, -13.82f), new Vector3(15.8f, 0.24f, 0.2f), _gilt10, false);
                Box("Corniche", d, new Vector3(0f, 4.38f, -8.18f), new Vector3(15.8f, 0.24f, 0.2f), _gilt10, false);
                foreach (var x in new[] { -5f, -1.7f, 1.7f, 5f }) Box("Caisson", d, new Vector3(x, 4.46f, -11f), new Vector3(0.2f, 0.1f, 5.8f), _gilt10, false);
                Kit.Clock(d, new Vector3(-7.87f, 3.1f, -11.2f), 90f, 0.6f);
                Plant(d, new Vector3(7.3f, 0f, -8.7f), 1f);
                foreach (var (x, z) in new[] { (-3.3f, -10.2f), (2.2f, -12.4f), (3.6f, -8.9f) })
                    Box("Programme oublié", d, new Vector3(x, 0.012f, z), new Vector3(0.16f, 0.006f, 0.22f), _paper10, false, new Vector3(0f, x * 70f, 0f));
                PointLight(d, "Lueur sur la distribution", new Vector3(0f, 3f, -9.6f), new Color(1f, 0.8f, 0.5f), 1.6f, 4.5f, false);
            }

            static void DressHouse(Transform d)
            {
                Kit.GreatChandelier(d, new Vector3(0f, Roof, 6.5f), 3f, 2f, true);
                foreach (var s in new[] { 5f, 3.8f, 2f })
                    Box("Rosace du plafond", d, new Vector3(0f, Roof - 0.02f - (5f - s) * 0.01f, 6.5f), new Vector3(s, 0.02f, s), s == 3.8f ? _velvet10 : _gilt10, false, null, PrimitiveType.Cylinder);
                foreach (var z in new[] { -2f, 2.5f, 10.5f, 15f }) Box("Caisson doré", d, new Vector3(0f, Roof - 0.1f, z), new Vector3(27.8f, 0.22f, 0.35f), _gilt10, false);
                foreach (var side in new[] { -1f, 1f })
                {
                    float x = side * 13.89f, facing = side < 0f ? 90f : -90f;
                    foreach (var z in new[] { -2.6f, 4.6f, 11.2f, 17.4f }) Kit.Pilaster(d, new Vector3(x, 0f, z), facing, 0.7f, Roof - 0.1f, _wood10, _gilt10);
                    foreach (var (z, y) in new[] { (0.9f, 6.4f), (6.8f, 6.4f), (9.2f, 6.4f), (13f, 3.4f), (15.5f, 3.4f), (13f, 6.9f), (15.5f, 6.9f) })
                        Kit.TheatreBox(d, new Vector3(x, y, z), facing, 1.8f, 2.4f, _gilt10, _velvet10);
                    foreach (var z in new[] { -2f, 8f }) Kit.Sconce(d, new Vector3(side * 13.86f, 4.1f, z), facing, 1.7f, _gilt10);
                    Box("Soubassement", d, new Vector3(side * 13.86f, 0.55f, 5.5f), new Vector3(0.08f, 1.1f, 26.6f), _wood10, false);
                    Box("Cimaise dorée", d, new Vector3(side * 13.84f, 1.14f, 5.5f), new Vector3(0.12f, 0.08f, 26.6f), _gilt10, false);
                    // Pilier du cadre de scène : base, chapiteau, cannelures.
                    Box("Base du cadre", d, new Vector3(side * 13.55f, 0.3f, 18.75f), new Vector3(1.05f, 0.6f, 0.9f), _gilt10, false);
                    Box("Chapiteau du cadre", d, new Vector3(side * 13.5f, 8.8f, 18.75f), new Vector3(1.2f, 0.6f, 0.9f), _gilt10, false);
                }
                // Le fronton : deux masques géants et une lyre de plâtre.
                foreach (var s in new[] { -1f, 1f }) Kit.Mask(d, new Vector3(s * 5.2f, 10.7f, 18.62f), 180f, _gilt10, s > 0f, 1.6f);
                foreach (var s in new[] { -1f, 1f }) Kit.Sag(d, "Guirlande de plâtre", new Vector3(s * 6.4f, 11.2f, 18.6f), new Vector3(s * 12.6f, 11.2f, 18.6f), 0.9f, 0.22f, _gilt10, 10);
                // La face du balcon et ses cartouches, ses appliques.
                for (int i = 0; i < 7; i++)
                {
                    float x = -12f + i * 4f;
                    Box("Médaillon du balcon", d, new Vector3(x, 6f, -2.9f), new Vector3(0.7f, 0.04f, 0.7f), _velvet10, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Masque du balcon", d, new Vector3(x, 6f, -2.86f), new Vector3(0.34f, 0.44f, 0.2f), _gilt10, false, null, PrimitiveType.Sphere);
                    if (i < 6) Kit.Sag(d, "Guirlande du balcon", new Vector3(x + 0.5f, 6.15f, -2.87f), new Vector3(x + 3.5f, 6.15f, -2.87f), 0.32f, 0.1f, _gilt10, 8);
                }
                foreach (var x in new[] { -9f, 9f }) Kit.Pilaster(d, new Vector3(x, 0f, -7.88f), 0f, 0.6f, 5f, _wood10, _gilt10);
                // Dans les rangs : programmes, jumelles, une étole, numéros de rang.
                var rng = new System.Random(1011);
                for (int i = 0; i < 24; i++)
                {
                    float z = -4f + rng.Next(13) * 1.15f, x = Mathf.Lerp(1.8f, 9.2f, (float)rng.NextDouble()) * (i % 2 == 0 ? 1f : -1f);
                    bool onSeat = i % 3 == 0;
                    Box("Programme oublié", d, new Vector3(x, onSeat ? 0.486f : 0.012f, onSeat ? z - 0.05f : z - 0.4f), new Vector3(0.16f, 0.008f, 0.22f), _paper10, false, new Vector3(0f, (float)rng.NextDouble() * 360f, 0f));
                }
                for (int r = 0; r < 13; r++)
                    foreach (var s in new[] { -1f, 1f })
                        Box("Plaque de rang", d, new Vector3(s * 1.385f, 0.75f, -4f + r * 1.15f + 0.3f), new Vector3(0.012f, 0.1f, 0.1f), _gilt10, false);
                for (int k = 0; k < 5; k++)
                    Box("Étole oubliée", d, new Vector3(-3.4f + k * 0.16f, 0.5f + (k == 4 ? -0.08f : 0f), 4.02f), new Vector3(0.24f, 0.1f, 0.26f), Kit.Porcelain, false, null, PrimitiveType.Sphere);
                Rug(d, new Vector3(0f, 0f, 4f), new Vector2(1.9f, 22f), _velvet10);
                PointLight(d, "Lueur du grand lustre", new Vector3(0f, Roof - 4.6f, 6.5f), new Color(1f, 0.76f, 0.46f), 7f, 17f, false);
                foreach (var s in new[] { -1f, 1f }) PointLight(d, "Lueur des loges d'avant-scène", new Vector3(s * 11.2f, 6.4f, 11.5f), new Color(1f, 0.72f, 0.44f), 3.5f, 7.5f, false);
                foreach (var s in new[] { -1f, 1f }) PointLight(d, "Lueur du cadre de scène", new Vector3(s * 8f, 6.5f, 15.5f), new Color(1f, 0.7f, 0.42f), 3.5f, 9f, false);
            }

            static void DressOrchestra(Transform d)
            {
                // Piano droit, contre le mur côté salle.
                var piano = Pivot(d, "Piano droit", new Vector3(2.4f, Pit, 16.42f), 0f);
                Box("Caisse", piano, new Vector3(0f, 0.62f, 0f), new Vector3(1.5f, 1.24f, 0.42f), _wood10);
                Box("Clavier", piano, new Vector3(0f, 0.72f, 0.3f), new Vector3(1.4f, 0.08f, 0.26f), _wood10, false);
                Box("Touches", piano, new Vector3(0f, 0.765f, 0.32f), new Vector3(1.28f, 0.015f, 0.17f), Kit.Porcelain, false);
                for (int i = 0; i < 22; i++) if (i % 7 is not (2 or 6)) Box("Dièse", piano, new Vector3(-0.6f + i * 0.057f, 0.778f, 0.28f), new Vector3(0.022f, 0.02f, 0.1f), Kit.Ink, false);
                foreach (var x in new[] { -0.45f, 0.45f }) { Kit.Tube(piano, "Chandelier de piano", new Vector3(x, 0.98f, 0.22f), new Vector3(x, 1.02f, 0.36f), 0.02f, _gilt10); Box("Bougie", piano, new Vector3(x, 1.09f, 0.36f), new Vector3(0.03f, 0.07f, 0.03f), Kit.Porcelain, false, null, PrimitiveType.Cylinder); }
                Box("Partition", piano, new Vector3(0f, 1.08f, 0.23f), new Vector3(0.44f, 0.3f, 0.01f), _paper10, false, new Vector3(-8f, 0f, 0f));
                // Timbales et grosse caisse au bout, harpe, violoncelle, cuivres sur les chaises.
                foreach (var (x, z, s) in new[] { (6.5f, 18.55f, 0.75f), (5.75f, 18.6f, 0.62f) })
                {
                    Box("Timbale", d, new Vector3(x, Pit + 0.45f, z), new Vector3(s, s * 0.9f, s), _gilt10, false, null, PrimitiveType.Sphere);
                    Box("Cercle", d, new Vector3(x, Pit + 0.62f, z), new Vector3(s * 1.04f, 0.04f, s * 1.04f), _iron, false, null, PrimitiveType.Cylinder);
                    Box("Peau", d, new Vector3(x, Pit + 0.665f, z), new Vector3(s * 0.97f, 0.006f, s * 0.97f), _paper10, false, null, PrimitiveType.Cylinder);
                    for (int i = 0; i < 3; i++) { var o = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * s * 0.45f; Kit.Tube(d, "Pied", new Vector3(x, Pit, z) + o, new Vector3(x, Pit + 0.55f, z) + o, 0.035f, _iron); }
                }
                var harp = Pivot(d, "Harpe", new Vector3(6.5f, Pit, 16.5f), 35f);
                Kit.Tube(harp, "Colonne", new Vector3(0f, 0.1f, 0.5f), new Vector3(0f, 1.75f, 0.42f), 0.07f, _gilt10);
                Kit.Tube(harp, "Table", new Vector3(0f, 0.1f, 0.48f), new Vector3(0f, 1.35f, -0.3f), 0.13f, _wood10);
                Kit.Sag(harp, "Console", new Vector3(0f, 1.75f, 0.42f), new Vector3(0f, 1.35f, -0.3f), 0.14f, 0.07f, _gilt10, 6);
                for (int i = 1; i < 12; i++)
                {
                    float t = i / 12f;
                    var foot = Vector3.Lerp(new Vector3(0f, 0.1f, 0.48f), new Vector3(0f, 1.35f, -0.3f), t);
                    Kit.Tube(harp, "Corde", foot, new Vector3(0f, Mathf.Lerp(1.75f, 1.35f, t) - 0.56f * t * (1f - t), Mathf.Lerp(0.42f, -0.3f, t)), 0.006f, _hemp);
                }
                Box("Socle", harp, new Vector3(0f, 0.05f, 0.45f), new Vector3(0.36f, 0.1f, 0.42f), _gilt10, false);
                foreach (var x in new[] { -0.8f, 4.3f })
                {
                    var v = Pivot(d, "Violon posé", new Vector3(x, Pit + 0.54f, 18.2f), 30f);
                    foreach (var z in new[] { -0.07f, 0.08f }) Box("Caisse", v, new Vector3(0f, 0f, z), new Vector3(0.19f, 0.05f, 0.2f), _wood10, false, null, PrimitiveType.Sphere);
                    Box("Manche", v, new Vector3(0f, 0.015f, 0.28f), new Vector3(0.025f, 0.02f, 0.26f), Kit.Ink, false);
                    Kit.Tube(v, "Archet", new Vector3(0.16f, 0f, -0.2f), new Vector3(0.1f, 0f, 0.36f), 0.012f, _hemp);
                }
                for (int i = 0; i < 12; i++)
                    Box("Partition tombée", d, new Vector3(-2.6f + i * 0.67f, Pit + 0.006f + i % 3 * 0.001f, 17f + i * 37 % 10 * 0.14f), new Vector3(0.22f, 0.002f, 0.3f), _paper10, false, new Vector3(0f, i * 67f, 0f));
                Box("Applique de la fosse", d, new Vector3(0f, -0.2f, 16.14f), new Vector3(13.8f, 0.05f, 0.05f), _gilt10, false);
            }

            static void DressScene(Transform d)
            {
                // --- Rideaux plissés devant les anciens aplats, lambrequin en festons ---
                foreach (var s in new[] { -1f, 1f })
                {
                    Kit.Drape(d, new Vector3(s * 12.3f, Stage, 19.22f), 180f, 2.5f, 7.6f, _velvet10, 0.24f);
                    Box("Embrasse dorée", d, new Vector3(s * 12.3f, Stage + 1.6f, 19.12f), new Vector3(2.6f, 0.12f, 0.3f), _gilt10, false);
                    Box("Gland", d, new Vector3(s * 11.2f, Stage + 1.25f, 19.02f), new Vector3(0.16f, 0.3f, 0.16f), _gilt10, false, null, PrimitiveType.Capsule);
                }
                for (int i = 0; i < 12; i++)
                {
                    float x = -12.1f + i * 2.2f;
                    Box("Feston de la frise", d, new Vector3(x, 7.9f, 19.2f), new Vector3(2.35f, 1.5f, 0.3f), _velvet10, false, null, PrimitiveType.Sphere);
                    Box("Frange dorée", d, new Vector3(x + 1.1f, 7.75f, 19.1f), new Vector3(0.14f, 0.34f, 0.14f), _gilt10, false, null, PrimitiveType.Capsule);
                }
                // --- La toile de fond : une ville la nuit, la lune et les toits de l'hôtel ---
                var paint = Pivot(d, "Ville peinte", new Vector3(0f, Stage, 29.735f), 180f);
                var night = GetMaterial("CielPeint", new Color(0.08f, 0.12f, 0.26f), 0.05f);
                var haze = GetMaterial("CielPeintBas", new Color(0.34f, 0.28f, 0.46f), 0.05f, new Color(0.05f, 0.04f, 0.09f));
                var roofs = GetMaterial("ToitsPeints", new Color(0.02f, 0.02f, 0.035f), 0.02f);
                var far = GetMaterial("ToitsPeintsLoin", new Color(0.16f, 0.15f, 0.28f), 0.05f);
                var lit = GetMaterial("FenetresPeintes", new Color(0.85f, 0.62f, 0.25f), 0.05f, new Color(0.35f, 0.22f, 0.06f));
                var moon = GetMaterial("LunePeinte", new Color(0.85f, 0.82f, 0.66f), 0.05f, new Color(0.22f, 0.2f, 0.14f));
                Box("Ciel", paint, new Vector3(0f, 5f, 0f), new Vector3(17.6f, 5.8f, 0.012f), night, false);
                Box("Horizon", paint, new Vector3(0f, 1.9f, 0.001f), new Vector3(17.6f, 3.6f, 0.012f), haze, false);
                Box("Lune", paint, new Vector3(5.6f, 5.5f, 0.012f), new Vector3(1.7f, 0.006f, 1.7f), moon, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                foreach (var (x, y, s) in new[] { (5.2f, 5.8f, 0.3f), (5.9f, 5.3f, 0.22f), (5.5f, 5.15f, 0.16f) })
                    Box("Cratère", paint, new Vector3(x, y, 0.02f), new Vector3(s, 0.002f, s), _hemp, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                var rng = new System.Random(1012);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                for (int i = 0; i < 46; i++) { float s = R(0.03f, 0.07f); Box("Étoile", paint, new Vector3(R(-8.6f, 8.6f), R(3.8f, 7.7f), 0.012f), new Vector3(s, s, 0.004f), moon, false, new Vector3(0f, 0f, 45f)); }
                for (int layer = 0; layer < 2; layer++)
                    for (int i = 0; i < 12 + layer * 2; i++)
                    {
                        float w = R(1f, 1.9f), h = layer == 0 ? R(2.2f, 4f) : R(1.1f, 2.5f), x = -8f + i * (16f / (11f + layer * 2f)), z = 0.014f + layer * 0.008f;
                        Box("Immeuble", paint, new Vector3(x, h / 2f + 0.1f, z), new Vector3(w, h, 0.006f), layer == 0 ? far : roofs, false);
                        if (i % 2 == 0) Box("Pignon", paint, new Vector3(x, h + 0.1f, z), new Vector3(w * 0.7f, w * 0.7f, 0.005f), layer == 0 ? far : roofs, false, new Vector3(0f, 0f, 45f));
                        else Box("Cheminée", paint, new Vector3(x + w * 0.25f, h + 0.3f, z), new Vector3(0.16f, 0.5f, 0.005f), layer == 0 ? far : roofs, false);
                        for (int k = 0; k < 5; k++)
                            if (rng.Next(3) == 0) Box("Fenêtre allumée", paint, new Vector3(x - w * 0.3f + k % 3 * w * 0.3f, h * (0.35f + k / 3 * 0.3f), z + 0.005f), new Vector3(0.12f, 0.18f, 0.003f), lit, false);
                    }
                Label3D(paint, "LA DERNIÈRE REVUE", new Vector3(0f, 6.6f, 0.04f), 0f, 0.07f, Gold10);
                PointLight(d, "Lueur sur la toile", new Vector3(-3.5f, Stage + 2.2f, 27.9f), new Color(0.6f, 0.7f, 1f), 3f, 7f, false);
                PointLight(d, "Lueur sur la toile", new Vector3(0f, Stage + 3.8f, 27.9f), new Color(0.7f, 0.75f, 1f), 2f, 6f, false);
                // Escalier de music-hall, en deux morceaux, de part et d'autre du fond (hors du chemin du piège).
                foreach (var s in new[] { -1f, 1f })
                    for (int i = 0; i < 4; i++)
                    {
                        float h = 0.22f * (4 - i);
                        Box("Marche de revue", d, new Vector3(s * 8.2f, Stage + h / 2f, 29.45f - i * 0.34f), new Vector3(2f, h, 0.34f), _gilt10, i == 0);
                        Box("Dessus de marche", d, new Vector3(s * 8.2f, Stage + h + 0.006f, 29.45f - i * 0.34f), new Vector3(1.9f, 0.012f, 0.3f), _velvet10, false);
                    }
                // --- Dans les cintres : herses, guindes, sacs de sable ---
                foreach (var z in new[] { 21.2f, 22.6f, 26.2f })
                    Kit.LightBatten(d, new Vector3(-9.5f, 9.4f, z), new Vector3(9.5f, 9.4f, z), 9, Roof, _iron);
                for (int i = 0; i < 10; i++)
                {
                    float x = (i < 5 ? -1f : 1f) * (10.6f + i % 5 * 0.75f), z = 25.4f + i % 3 * 0.9f, y = 6.2f + i * 13 % 7 * 0.35f;
                    Kit.Tube(d, "Guinde", new Vector3(x, Roof, z), new Vector3(x, y, z), 0.025f, _hemp);
                    Box("Sac de lest", d, new Vector3(x, y - 0.2f, z), new Vector3(0.28f, 0.45f, 0.26f), Kit.Cork, false, null, PrimitiveType.Sphere);
                }
                // --- Coulisses : cheminée de contrepoids, râtelier de guindes, portant de costumes, châssis ---
                foreach (var s in new[] { -1f, 1f })
                {
                    float x = s * 19.86f, facing = s < 0f ? 90f : -90f;
                    var rail = Pivot(d, "Râtelier de guindes", new Vector3(x, Stage, 25.5f), facing);
                    foreach (var y in new[] { 1f, 1.5f }) Box("Lisse", rail, new Vector3(0f, y, 0.16f), new Vector3(3f, 0.1f, 0.1f), _wood10, false);
                    for (int i = 0; i < 9; i++)
                    {
                        float px = -1.35f + i * 0.34f;
                        Kit.Tube(rail, "Cabillot", new Vector3(px, 0.82f, 0.16f), new Vector3(px, 1.2f, 0.16f), 0.035f, _wood10);
                        Kit.Tube(rail, "Guinde", new Vector3(px, 1f, 0.22f), new Vector3(px, 11.5f, 0.1f), 0.03f, _hemp);
                        for (int k = 0; k < 3; k++) Box("Tour de corde", rail, new Vector3(px, 0.9f + k * 0.06f, 0.19f), new Vector3(0.11f, 0.05f, 0.11f), _hemp, false, null, PrimitiveType.Sphere);
                        Box("Écheveau", rail, new Vector3(px, 0.6f, 0.2f), new Vector3(0.14f, 0.4f, 0.1f), _hemp, false, null, PrimitiveType.Capsule);
                    }
                    Kit.Poster(d, new Vector3(x, Stage + 2.2f, 28.2f), facing, 0.8f, 1.1f, "SILENCE\nEN COULISSES", "Le régisseur", Kit.Paper, Ink10, true);
                }
                var flats = new[] { GetMaterial("DecorPeintForet", new Color(0.18f, 0.32f, 0.16f), 0.1f), far, GetMaterial("DecorPeintCiel", new Color(0.32f, 0.42f, 0.62f), 0.1f) };
                for (int i = 0; i < 3; i++)
                    Box("Châssis rangé", d, new Vector3(-14.4f - i * 0.12f, Stage + 1.5f, 30.6f - i * 0.1f), new Vector3(1.9f, 3f, 0.05f), flats[i], false, new Vector3(-6f, 0f, i * 1.5f));
                var rack = Pivot(d, "Portant des artistes", new Vector3(14.1f, Stage, 30.55f), 180f);
                foreach (var x in new[] { -1f, 1f }) Kit.Tube(rack, "Montant", new Vector3(x, 0f, 0f), new Vector3(x, 1.8f, 0f), 0.04f, _iron);
                Kit.Tube(rack, "Barre", new Vector3(-1f, 1.8f, 0f), new Vector3(1f, 1.8f, 0f), 0.035f, _iron);
                for (int i = 0; i < 8; i++)
                    Box("Costume", rack, new Vector3(-0.85f + i * 0.24f, 1.18f, 0f), new Vector3(0.09f, 1.1f, 0.4f), (i % 4) switch { 0 => _velvet10, 1 => _blackStage, 2 => _gilt10, _ => _canvas10 }, false, new Vector3(0f, 0f, i % 3 * 2f - 2f));
                Kit.RopeCoil(d, new Vector3(17.9f, Stage, 22.4f)); Kit.RopeCoil(d, new Vector3(-18.9f, Stage, 23.2f)); Kit.RopeCoil(d, new Vector3(-18.6f, Stage, 26.8f), 0.22f);
                Kit.FireBuckets(d, new Vector3(-17.6f, Stage + 1.2f, 19.13f), 0f); Kit.FireBuckets(d, new Vector3(17.6f, Stage + 1.2f, 19.13f), 0f);
                Kit.Clock(d, new Vector3(-19.86f, Stage + 2.5f, 23.4f), 90f, 0.5f);
                Kit.Papers(d, new Vector3(-16.65f, Stage + 1f, 24.75f), 10, 1013);
                Kit.Cup(d, new Vector3(-16.75f, Stage + 1f, 22.3f));
                // Coulisses jardin et cour : on ne voyait rien contre les murs noirs.
                PointLight(d, "Lampe de la coulisse jardin", new Vector3(-18.2f, Stage + 2.6f, 26.5f), new Color(1f, 0.72f, 0.42f), 1.8f, 6f, false);
                PointLight(d, "Lampe de la coulisse cour", new Vector3(18.2f, Stage + 2.6f, 25f), new Color(1f, 0.72f, 0.42f), 1.8f, 6f, false);
            }

            /// <summary>
            /// Image forte : la « servante », l'ampoule nue qu'on laisse allumée la nuit sur scène. Sur le pan de rideau derrière
            /// elle, l'ombre d'un homme en haut-de-forme... et personne devant.
            /// </summary>
            static void GhostLight(Transform d)
            {
                const float X = 5.4f, Z = 26.2f;
                Box("Tringle du rideau de fond", d, new Vector3(6.2f, Stage + 6.65f, 29.3f), new Vector3(5.4f, 0.07f, 0.07f), _gilt10, false);
                Kit.Drape(d, new Vector3(6.2f, Stage, 29.35f), 180f, 5.2f, 6.6f, _velvet10, 0.14f);
                var lamp = Pivot(d, "Servante", new Vector3(X, Stage, Z), 0f);
                Box("Pied de la servante", lamp, new Vector3(0f, 0.02f, 0f), new Vector3(0.42f, 0.02f, 0.42f), _blackStage, false, null, PrimitiveType.Cylinder);
                Box("Tige", lamp, new Vector3(0f, 0.8f, 0f), new Vector3(0.028f, 0.8f, 0.028f), _blackStage, false, null, PrimitiveType.Cylinder);
                var glass = Box("Ampoule nue", lamp, new Vector3(0f, 1.7f, 0f), Vector3.one * 0.12f, Kit.Glow, false, null, PrimitiveType.Sphere);
                glass.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var beam = PointLight(lamp, "Lumière de la servante", new Vector3(0f, 1.7f, 0f), new Color(1f, 0.816f, 0.54f), 34f, 11f, true);
                beam.type = LightType.Spot;
                beam.spotAngle = 118f;
                beam.innerSpotAngle = 60f;
                beam.shadowNearPlane = 0.2f;
                beam.transform.localRotation = Quaternion.LookRotation(new Vector3(0.5f, 0.25f, 3f));
                PointLight(lamp, "Lueur de la servante", new Vector3(0f, 1.85f, -0.1f), new Color(1f, 0.816f, 0.54f), 2.2f, 7f, false);
                // La silhouette : uniquement de l'ombre.
                var man = Pivot(lamp, "Ombre au haut-de-forme", new Vector3(0.3f, 0f, 1.25f), 8f);
                void Part(string name, PrimitiveType type, Vector3 at, Vector3 size, Vector3? euler = null)
                {
                    var part = Box(name, man, at, size, _blackStage, false, euler, type);
                    part.isStatic = false;
                    part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                }
                Part("Jambes", PrimitiveType.Cube, new Vector3(0f, 0.45f, 0f), new Vector3(0.28f, 0.95f, 0.16f));
                Part("Queue-de-pie", PrimitiveType.Cube, new Vector3(0f, 0.95f, 0f), new Vector3(0.36f, 0.5f, 0.18f));
                Part("Buste", PrimitiveType.Capsule, new Vector3(0f, 1.28f, 0f), new Vector3(0.4f, 0.34f, 0.2f));
                foreach (var s in new[] { -1f, 1f }) Part("Bras", PrimitiveType.Capsule, new Vector3(s * 0.25f, 1.17f, 0f), new Vector3(0.1f, 0.33f, 0.1f), new Vector3(0f, 0f, s * 7f));
                Part("Canne", PrimitiveType.Cube, new Vector3(0.36f, 0.5f, 0f), new Vector3(0.03f, 1f, 0.03f), new Vector3(0f, 0f, 4f));
                Part("Tête", PrimitiveType.Sphere, new Vector3(0f, 1.73f, 0f), new Vector3(0.2f, 0.27f, 0.2f));
                Part("Bord du haut-de-forme", PrimitiveType.Cylinder, new Vector3(0f, 1.84f, 0f), new Vector3(0.36f, 0.012f, 0.36f));
                Part("Haut-de-forme", PrimitiveType.Cylinder, new Vector3(0f, 1.98f, 0f), new Vector3(0.22f, 0.14f, 0.22f));
                SetStaticRecursively(man, false);
                var ghost = lamp.gameObject.AddComponent<TopHatShadow>();
                ghost.silhouette = man.gameObject;
                ghost.bulb = beam;
            }

            /// <summary>Une idée par loge : plumes, magie, roses, jonglage, voyance, fauves.</summary>
            static void DressLoges(Transform d)
            {
                var pink = GetMaterial("PlumesRoses", new Color(0.78f, 0.35f, 0.45f), 0.1f);
                var cream = Kit.Porcelain;
                for (int i = 0; i < 6; i++)
                {
                    float cx = -10f + i * 4f;
                    var r = Pivot(d, "Décor de la loge " + (i + 1), new Vector3(cx, 0f, 35f), 0f);
                    Box("Cadre doré du miroir", r, new Vector3(0f, 1.55f, 1.895f), new Vector3(1.75f, 1.15f, 0.02f), _gilt10, false);
                    foreach (var s in new[] { -1f, 1f })
                        for (int k = 0; k < 3; k++) Box("Ampoule du miroir", r, new Vector3(s * 0.92f, 1.2f + k * 0.34f, 1.85f), Vector3.one * 0.07f, (i * 2 + k) % 5 == 1 ? _mirror : _bulb, false, null, PrimitiveType.Sphere);
                    Box("Tabouret", r, new Vector3(0.1f, 0.46f, 1.05f), new Vector3(0.4f, 0.06f, 0.4f), _velvet10, false, null, PrimitiveType.Cylinder);
                    Kit.Tube(r, "Pied du tabouret", new Vector3(0.1f, 0f, 1.05f), new Vector3(0.1f, 0.44f, 1.05f), 0.07f, _gilt10);
                    Rug(r, new Vector3(0f, 0f, 0.3f), new Vector2(2.2f, 1.8f), i % 2 == 0 ? _velvet10 : _carpet10);
                    // Fards, houppette et photo sur la coiffeuse.
                    for (int k = 0; k < 4; k++) Box("Pot de fard", r, new Vector3(0.3f + k * 0.12f, 0.83f, 1.7f - k % 2 * 0.1f), new Vector3(0.07f, 0.03f, 0.07f), k % 2 == 0 ? Kit.Red : _gilt10, false, null, PrimitiveType.Cylinder);
                    Box("Houppette", r, new Vector3(0.2f, 0.84f, 1.45f), Vector3.one * 0.09f, cream, false, null, PrimitiveType.Sphere);
                    var star = Pivot(r, "Étoile de la porte", new Vector3(0f, 2.25f, -2.13f), 180f);
                    for (int k = 0; k < 5; k++) Box("Branche", star, Quaternion.Euler(0f, 0f, k * 72f) * new Vector3(0f, 0.06f, 0f), new Vector3(0.045f, 0.14f, 0.012f), _gilt10, false, new Vector3(0f, 0f, k * 72f));
                    switch (i)
                    {
                        case 0: // Les Girls : coiffes à plumes et boas
                            for (int k = 0; k < 3; k++)
                            {
                                var h = Pivot(r, "Coiffe à plumes", new Vector3(-1.87f, 1.55f, -0.9f + k * 0.8f), 90f);
                                Box("Bandeau", h, new Vector3(0f, 0f, 0.08f), new Vector3(0.24f, 0.06f, 0.14f), _gilt10, false);
                                for (int p = -3; p <= 3; p++) Box("Plume", h, Quaternion.Euler(0f, 0f, p * 16f) * new Vector3(0f, 0.3f, 0.06f), new Vector3(0.09f, 0.28f, 0.04f), k == 1 ? cream : pink, false, new Vector3(0f, 0f, p * 16f), PrimitiveType.Capsule);
                            }
                            for (int k = 0; k < 9; k++) Box("Boa", r, new Vector3(-0.9f + k * 0.13f, 0.86f + Mathf.Sin(k) * 0.02f, 1.4f + Mathf.Sin(k * 0.8f) * 0.07f), Vector3.one * 0.14f, pink, false, null, PrimitiveType.Sphere);
                            break;
                        case 1: // M. Félix, magicien : haut-de-forme, cartes en l'air, anneaux
                            Box("Bord du haut-de-forme", r, new Vector3(-0.5f, 0.815f, 1.5f), new Vector3(0.36f, 0.012f, 0.32f), _blackStage, false, null, PrimitiveType.Cylinder);
                            Box("Haut-de-forme", r, new Vector3(-0.5f, 0.94f, 1.5f), new Vector3(0.22f, 0.13f, 0.22f), _blackStage, false, null, PrimitiveType.Cylinder);
                            foreach (var s in new[] { -0.04f, 0.04f }) Box("Oreille de lapin", r, new Vector3(-0.5f + s, 1.15f, 1.5f), new Vector3(0.04f, 0.11f, 0.03f), cream, false, new Vector3(0f, 0f, -s * 250f), PrimitiveType.Capsule);
                            for (int k = 0; k < 13; k++) // l'éventail de cartes collé au mur
                            {
                                var c = Pivot(r, "Carte", new Vector3(1.88f, 1.5f, 0.3f), -90f);
                                c.localRotation *= Quaternion.Euler(0f, 0f, -60f + k * 10f);
                                Box("Carte", c, new Vector3(0f, 0.38f, 0.004f + k * 0.0015f), new Vector3(0.13f, 0.19f, 0.003f), _paper10, false);
                                Box("Figure", c, new Vector3(0f, 0.38f, 0.0065f + k * 0.0015f), new Vector3(0.04f, 0.04f, 0.002f), k % 2 == 0 ? Kit.Red : Kit.Ink, false, new Vector3(0f, 0f, 45f));
                            }
                            Kit.BirdCage(r, new Vector3(1.2f, 2.95f, 0.9f), 0.42f, _gilt10);
                            Kit.Poster(r, new Vector3(1.88f, 1.5f, -1f), -90f, 0.7f, 1f, "FÉLIX\nLE GRAND", "Rien dans les mains", _blackStage, Gold10, true);
                            break;
                        case 2: // La Diva : bouquets partout, robe de scène, portrait
                            foreach (var (x, y, z) in new[] { (-1.6f, 0f, 0.9f), (1.55f, 0f, 1.2f), (-1.6f, 0f, 0.2f) })
                            {
                                Box("Vase", r, new Vector3(x, y + 0.2f, z), new Vector3(0.2f, 0.2f, 0.2f), _gilt10, false, null, PrimitiveType.Cylinder);
                                for (int k = 0; k < 9; k++)
                                {
                                    var o = new Vector3(Mathf.Cos(k * 2.4f) * 0.05f * (k % 4 + 1), 0.62f + k % 3 * 0.07f, Mathf.Sin(k * 2.4f) * 0.05f * (k % 4 + 1));
                                    Kit.Tube(r, "Tige", new Vector3(x, y + 0.36f, z), new Vector3(x, y, z) + o, 0.012f, _leaf);
                                    Box("Rose fanée", r, new Vector3(x, y, z) + o, Vector3.one * 0.1f, k % 3 == 0 ? pink : _velvet10, false, null, PrimitiveType.Sphere);
                                }
                            }
                            var gown = Pivot(r, "Robe de scène", new Vector3(1.35f, 0f, 0.35f), -60f);
                            Kit.Tube(gown, "Pied du mannequin", Vector3.zero, new Vector3(0f, 0.9f, 0f), 0.05f, _wood10);
                            Box("Buste", gown, new Vector3(0f, 1.35f, 0f), new Vector3(0.38f, 0.52f, 0.27f), _velvet10, false, null, PrimitiveType.Sphere);
                            Kit.Skirt(gown, new Vector3(0f, 1.14f, 0f), 1.1f, 0.13f, 0.4f, _velvet10, 16);
                            for (int k = 0; k < 9; k++) Box("Perle", gown, new Vector3(Mathf.Sin(k * 0.7f - 2.8f) * 0.11f, 1.5f + Mathf.Cos(k * 0.7f - 2.8f) * 0.05f, 0.11f), Vector3.one * 0.025f, cream, false, null, PrimitiveType.Sphere);
                            break;
                        case 3: // Les Frères Bolo : quilles, balles, chaussures de clown
                            for (int k = 0; k < 5; k++)
                            {
                                var q = new Vector3(-1.65f + k * 0.16f, 0.06f, -1f + k % 2 * 0.14f);
                                Box("Quille", r, q + Vector3.up * 0.2f, new Vector3(0.13f, 0.34f, 0.13f), k % 2 == 0 ? Kit.Red : cream, false, null, PrimitiveType.Sphere);
                                Kit.Tube(r, "Col de la quille", q + Vector3.up * 0.28f, q + Vector3.up * 0.52f, 0.045f, cream);
                            }
                            for (int k = 0; k < 5; k++) Box("Balle", r, new Vector3(-0.9f + k * 0.14f, 0.86f + (k == 2 ? 0.1f : 0f), 1.5f), Vector3.one * 0.12f, _palette[k % _palette.Length], false, null, PrimitiveType.Sphere);
                            foreach (var s in new[] { -0.16f, 0.16f })
                            {
                                Box("Grande chaussure", r, new Vector3(-1.5f + s, 0.08f, 0.5f), new Vector3(0.2f, 0.14f, 0.46f), Kit.Red, false, null, PrimitiveType.Sphere);
                                Box("Talon", r, new Vector3(-1.5f + s, 0.11f, 0.34f), new Vector3(0.14f, 0.18f, 0.16f), Kit.Red, false);
                            }
                            foreach (var z in new[] { -0.4f, 0.4f }) Kit.Mask(r, new Vector3(-1.86f, 1.6f, z), 90f, cream, z > 0f, 0.36f);
                            foreach (var z in new[] { -0.4f, 0.4f }) Box("Nez rouge", r, new Vector3(-1.75f, 1.59f, z), Vector3.one * 0.08f, Kit.Red, false, null, PrimitiveType.Sphere);
                            break;
                        case 4: // Mme Irma : boule de cristal, tarots, main de voyance
                            Box("Nappe", r, new Vector3(0.9f, 0.36f, -0.2f), new Vector3(0.8f, 0.36f, 0.8f), GetMaterial("NappeVoyante", new Color(0.22f, 0.1f, 0.34f), 0.2f), false, null, PrimitiveType.Cylinder);
                            Box("Support", r, new Vector3(0.9f, 0.75f, -0.2f), new Vector3(0.16f, 0.03f, 0.16f), _gilt10, false, null, PrimitiveType.Cylinder);
                            Box("Boule de cristal", r, new Vector3(0.9f, 0.89f, -0.2f), Vector3.one * 0.25f, GetMaterial("BouleCristal", new Color(0.35f, 0.45f, 0.75f), 0.97f, new Color(0.1f, 0.16f, 0.4f)), false, null, PrimitiveType.Sphere);
                            PointLight(r, "Lueur de la boule", new Vector3(0.9f, 1.15f, -0.2f), new Color(0.5f, 0.6f, 1f), 0.9f, 2.6f, false);
                            for (int k = 0; k < 5; k++) Box("Tarot", r, new Vector3(0.62f + k * 0.13f, 0.725f, -0.46f + Mathf.Abs(k - 2) * 0.05f), new Vector3(0.09f, 0.004f, 0.15f), k == 2 ? Kit.Ink : _paper10, false, new Vector3(0f, (k - 2) * 12f, 0f));
                            Kit.Poster(r, new Vector3(-1.88f, 1.6f, 0.6f), 90f, 0.8f, 1.1f, "Mme IRMA\nVOIT TOUT", "même vous", GetMaterial("AfficheViolette", new Color(0.2f, 0.1f, 0.3f), 0.15f), Gold10, true);
                            Kit.Drape(r, new Vector3(1.8f, 0f, -0.6f), -90f, 1.8f, 2.9f, GetMaterial("NappeVoyante", new Color(0.22f, 0.1f, 0.34f), 0.2f), 0.18f);
                            break;
                        default: // Le Dompteur : cerceau, fouet, affiche du lion, tabouret étoilé
                            for (int k = 0; k < 18; k++)
                            {
                                float a = k * 20f * Mathf.Deg2Rad, b = (k + 1) * 20f * Mathf.Deg2Rad;
                                Kit.Tube(r, "Cerceau", new Vector3(-1.84f, 1.5f + Mathf.Sin(a) * 0.5f, -0.4f + Mathf.Cos(a) * 0.5f), new Vector3(-1.84f, 1.5f + Mathf.Sin(b) * 0.5f, -0.4f + Mathf.Cos(b) * 0.5f), 0.04f, _gilt10);
                                if (k % 3 == 0) Box("Flamme de papier", r, new Vector3(-1.82f, 1.5f + Mathf.Sin(a) * 0.6f, -0.4f + Mathf.Cos(a) * 0.6f), new Vector3(0.02f, 0.16f, 0.09f), Kit.Red, false, new Vector3(90f - k * 20f, 0f, 0f), PrimitiveType.Sphere);
                            }
                            Kit.Sag(r, "Fouet", new Vector3(-1.84f, 1.9f, 0.7f), new Vector3(-1.84f, 1.9f, 1.3f), 0.7f, 0.025f, Kit.Ink, 10);
                            Kit.Tube(r, "Manche du fouet", new Vector3(-1.84f, 1.95f, 0.7f), new Vector3(-1.82f, 1.6f, 0.62f), 0.04f, _wood10);
                            Kit.Poster(r, new Vector3(1.88f, 1.7f, -1.1f), -90f, 0.8f, 1.1f, "NÉRON\nLE LION", "Ne pas nourrir", _gilt10, Ink10, true);
                            Box("Socle du fauve", r, new Vector3(-1.4f, 0.22f, -0.9f), new Vector3(0.6f, 0.22f, 0.6f), Kit.Red, false, null, PrimitiveType.Cylinder);
                            Box("Dessus du socle", r, new Vector3(-1.4f, 0.45f, -0.9f), new Vector3(0.64f, 0.02f, 0.64f), _gilt10, false, null, PrimitiveType.Cylinder);
                            break;
                    }
                }
                // Couloir : tapis, affiches sur le mur noir, tableau de service, tuyaux au plafond.
                Rug(d, new Vector3(0f, 0f, 32f), new Vector2(38f, 1.1f), _velvet10);
                var shows = new[] { ("LES GIRLS\nDE MINUIT", "1952"), ("CIRQUE\nVALCOURT", "1950"), ("ROSALIE\nCHANTE", "1956"), ("LE GRAND\nFÉLIX", "1954") };
                int n = 0;
                foreach (var x in new[] { -12f, -6f, 6f, 12f })
                {
                    Kit.Poster(d, new Vector3(x, 1.6f, 31.13f), 0f, 0.95f, 1.35f, shows[n].Item1, "Théâtre Valcourt · " + shows[n].Item2, n % 2 == 0 ? _paper10 : _velvet10, n % 2 == 0 ? Ink10 : Gold10, true);
                    Kit.Sconce(d, new Vector3(x + 2.2f, 1.9f, 31.13f), 0f, 0.9f, _gilt10);
                    PointLight(d, "Lueur d'applique", new Vector3(x + 2.2f, 2.1f, 31.6f), new Color(1f, 0.74f, 0.45f), 1f, 3.6f, false);
                    n++;
                }
                Kit.Board(d, new Vector3(3.4f, 1.6f, 31.13f), 0f, 1.5f, 0.9f, 1014, "ORDRE DES NUMÉROS");
                foreach (var z in new[] { 31.35f, 31.5f }) Kit.Tube(d, "Tuyau du plafond", new Vector3(-19.8f, 2.88f, z), new Vector3(19.8f, 2.88f, z), 0.08f, Kit.Iron);
                // Réserves : têtes de carnaval, caisses.
                foreach (var s in new[] { -1f, 1f })
                {
                    Kit.Crate(d, new Vector3(s * 13f, 0f, 36.2f), 180f, new Vector3(1.2f, 0.8f, 0.8f), _wood10, s < 0f ? "CIRQUE 1950" : "CONFETTIS");
                    Kit.Mask(d, new Vector3(s * 13f, 1.2f, 36.2f), 180f + s * 20f, s < 0f ? cream : _gilt10, s < 0f, 0.8f);
                    PointLight(d, "Veilleuse de la réserve", new Vector3(s * 15.5f, 2.4f, 34.6f), new Color(1f, 0.74f, 0.45f), 1.2f, 4.5f, false);
                }
            }

            static void DressValcourt(Transform d)
            {
                // La loge : cadre du miroir, tapis, affiche, malle aux accessoires de « fantôme » (fil de fer, gaze).
                Box("Cadre doré du miroir", d, new Vector3(22.5f, 1.55f, 23.895f), new Vector3(1.75f, 1.15f, 0.02f), _gilt10, false);
                foreach (var s in new[] { -1f, 1f })
                    for (int k = 0; k < 3; k++) Box("Ampoule du miroir", d, new Vector3(22.5f + s * 0.92f, 1.2f + k * 0.34f, 23.85f), Vector3.one * 0.07f, k == 2 && s > 0f ? _mirror : _bulb, false, null, PrimitiveType.Sphere);
                Rug(d, new Vector3(22.5f, 0f, 21.5f), new Vector2(3.2f, 2.4f), _velvet10);
                Kit.Mask(d, new Vector3(22.95f, 0.92f, 23.45f), 160f, Kit.Porcelain, false, 0.26f);
                for (int i = 0; i < 4; i++) Box("Gant blanc", d, new Vector3(23.05f + i * 0.035f, 0.82f, 23.25f), new Vector3(0.03f, 0.015f, 0.12f), Kit.Porcelain, false);
                Kit.Drape(d, new Vector3(24.77f, 0.45f, 23.2f), -90f, 0.9f, 1.65f, _linen, 0.1f);
                Kit.Tube(d, "Barre à gaze", new Vector3(24.75f, 2.1f, 22.7f), new Vector3(24.75f, 2.1f, 23.7f), 0.03f, _gilt10);
                Kit.Poster(d, new Vector3(22.8f, 1.75f, 19.13f), 0f, 0.9f, 1.2f, "E. VALCOURT\nPRÉSENTE", "depuis 1926", Kit.Paper, Ink10, true);
                // Le bureau : lampe, registres, bibliothèque, rideau, tapis.
                Rug(d, new Vector3(28.2f, 0f, 21.5f), new Vector2(4.2f, 3f), _velvet10);
                Bookshelf(d, new Vector3(29.1f, 0f, 23.68f), 2.6f, 180f);
                Kit.Books(d, new Vector3(27.4f, 0.8f, 21.25f), 4, 1015); Kit.Papers(d, new Vector3(28.1f, 0.815f, 21.75f), 5, 1016); Kit.Inkwell(d, new Vector3(28.55f, 0.8f, 21.15f));
                Box("Pied de lampe", d, new Vector3(27.35f, 0.95f, 21.8f), new Vector3(0.05f, 0.15f, 0.05f), _gilt10, false, null, PrimitiveType.Cylinder);
                Box("Socle de lampe", d, new Vector3(27.35f, 0.815f, 21.8f), new Vector3(0.2f, 0.015f, 0.2f), _gilt10, false, null, PrimitiveType.Cylinder);
                Box("Abat-jour", d, new Vector3(27.35f, 1.16f, 21.8f), new Vector3(0.34f, 0.1f, 0.34f), Kit.Glow, false, null, PrimitiveType.Cylinder);
                PointLight(d, "Lampe du bureau de Valcourt", new Vector3(27.35f, 1.45f, 21.8f), new Color(1f, 0.78f, 0.45f), 1.2f, 4f, false);
                foreach (var s in new[] { -1f, 1f }) Kit.Drape(d, new Vector3(30.85f, 0f, 21.5f + s * 0.95f), -90f, 0.5f, 2.9f, _velvet10, 0.12f);
                for (int i = 0; i < 9; i++) Box("Gravats", d, new Vector3(30.55f - i % 3 * 0.12f, 0.05f, 21f + i * 0.12f), new Vector3(0.16f, 0.08f, 0.09f), _brick, false, new Vector3(i * 9f, i * 40f, 0f));
                for (int r = 0; r < 8; r++) // les joints du mur monté à la va-vite
                    Box("Joint de mortier", d, new Vector3(30.845f, 0.28f + r * 0.28f, 21.5f), new Vector3(0.012f, 0.025f, 1.28f), Kit.Enamel, false);
                Kit.Clock(d, new Vector3(26.2f, 2.35f, 19.13f), 0f, 0.4f);
                var trophies = Pivot(d, "Affiches des premières", new Vector3(25.13f, 1.8f, 19.95f), 90f);
                Box("Cadre", trophies, Vector3.zero, new Vector3(0.7f, 0.9f, 0.04f), _gilt10, false);
                Box("Photo de la troupe", trophies, new Vector3(0f, 0f, 0.01f), new Vector3(0.58f, 0.78f, 0.04f), GetMaterial("PhotoSepia", new Color(0.36f, 0.25f, 0.15f), 0.4f), false);
            }
        }
    }
}
