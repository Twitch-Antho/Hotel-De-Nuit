using System.IO;
using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Boutique : le bureau des archives derrière la porte « ARCHIVES – PRIVÉ » (mur est).
    /// Feuilles et dossiers partout, table renversée, classeurs éventrés, tableau d'enquête,
    /// le contrat de démolition sur le bureau et le carnet de l'équipe de nuit sur un pupitre.
    /// Plus les photos des monstres du carnet, prises par une caméra au moment de la construction.
    /// </summary>
    public static partial class Level1Builder
    {
        // Le bureau, en coordonnées locales de la boutique : x 15..22, z -2..8.
        const float OfficeX0 = 15f, OfficeX1 = 22f, OfficeZ0 = -2f, OfficeZ1 = 8f, OfficeDoorZ = 3f;

        static void BuildBackOffice(Transform shop)
        {
            var room = Group("Bureau des archives", shop);
            var fadedWall = GetMaterial("BureauPapierPeint", Color.white, 0.1f);
            ApplyTexture(fadedWall, ProceduralTextures.Wallpaper(), new Color(0.45f, 0.42f, 0.36f), 1.2f);
            var paper = GetMaterial("Feuille", new Color(0.92f, 0.9f, 0.84f), 0.1f);
            var oldPaper = GetMaterial("FeuilleJaunie", new Color(0.82f, 0.74f, 0.55f), 0.1f);
            var cork = GetMaterial("Liege", new Color(0.58f, 0.42f, 0.26f), 0.05f);
            var redString = GetMaterial("FilRouge", new Color(0.75f, 0.05f, 0.05f), 0.3f);
            Material[] folders =
            {
                GetMaterial("DossierBeige", new Color(0.78f, 0.66f, 0.42f), 0.1f), GetMaterial("DossierRouge", new Color(0.55f, 0.12f, 0.1f), 0.1f),
                GetMaterial("DossierVert", new Color(0.2f, 0.35f, 0.22f), 0.1f), GetMaterial("DossierBleu", new Color(0.18f, 0.25f, 0.42f), 0.1f),
            };
            float cx = (OfficeX0 + OfficeX1) / 2f, cz = (OfficeZ0 + OfficeZ1) / 2f;

            // Sol, plafond, murs (même hauteur que la boutique), linteau au-dessus de la porte.
            Box("Sol du bureau", room, new Vector3(cx, -0.1f, cz), new Vector3(OfficeX1 - OfficeX0 + 0.4f, 0.2f, OfficeZ1 - OfficeZ0 + 0.4f), _parquet);
            Box("Plafond du bureau", room, new Vector3(cx, ShopH + 0.1f, cz), new Vector3(OfficeX1 - OfficeX0 + 0.4f, 0.2f, OfficeZ1 - OfficeZ0 + 0.4f), _molding);
            _wallMat = fadedWall;
            WallX(room, OfficeZ0, OfficeX0, OfficeX1);
            WallX(room, OfficeZ1, OfficeX0, OfficeX1);
            WallZ(room, OfficeX1, OfficeZ0, OfficeZ1);
            _wallMat = _shopWall;
            Box("Linteau", shop, new Vector3(OfficeX0, (2.4f + ShopH) / 2f, OfficeDoorZ), new Vector3(T, ShopH - 2.4f, Door + 0.3f), _shopWall);
            Label3D(shop, "ARCHIVES – PRIVÉ", new Vector3(OfficeX0 - 0.12f, 2.75f, OfficeDoorZ), -90f, 0.014f, new Color(1f, 0.85f, 0.45f));
            Box("Plaque", shop, new Vector3(OfficeX0 - 0.11f, 2.75f, OfficeDoorZ), new Vector3(0.02f, 0.22f, 1.3f), _black, false);
            OfficeDoor(shop, new Vector3(OfficeX0, 0f, OfficeDoorZ - Door / 2f + 0.02f));

            // Bureau du propriétaire, le contrat dessus, lampe de bureau.
            Box("Bureau", room, new Vector3(20.6f, 0.4f, 5.2f), new Vector3(1.0f, 0.8f, 2.2f), _wood);
            Box("Sous-main", room, new Vector3(20.6f, 0.81f, 5.2f), new Vector3(0.7f, 0.01f, 1.0f), _velvet, false);
            var contract = Box("Contrat de démolition", room, new Vector3(20.45f, 0.83f, 5.0f), new Vector3(0.3f, 0.01f, 0.42f), oldPaper, true, new Vector3(0f, 12f, 0f));
            contract.AddComponent<LoreDocument>().kind = LoreKind.Contrat;
            contract.GetComponent<BoxCollider>().size = new Vector3(1.4f, 6f, 1.3f); // facile à viser
            Box("Tampon rouge", room, new Vector3(20.5f, 0.835f, 4.9f), new Vector3(0.08f, 0.004f, 0.05f), redString, false, new Vector3(0f, -10f, 0f));
            Box("Stylo plume", room, new Vector3(20.3f, 0.84f, 5.35f), new Vector3(0.012f, 0.012f, 0.16f), _black, false, new Vector3(0f, 35f, 90f), PrimitiveType.Cylinder);
            PackTableLamp(room, new Vector3(20.75f, 0.81f, 6.0f), -90f, 1, 2, 0.9f, 4f);
            Chair(room, new Vector3(21.3f, 0f, 5.2f), -90f);

            // Table renversée sur le côté, chaise couchée.
            var table = Pivot(room, "Table renversée", new Vector3(17.6f, 0f, 0.6f), 25f);
            Box("Plateau", table, new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 1.1f, 0.06f), _wood);
            foreach (var x in new[] { -0.75f, 0.75f })
            foreach (var y in new[] { 0.15f, 1.05f })
                Box("Pied", table, new Vector3(x, y, 0.38f), new Vector3(0.06f, 0.06f, 0.75f), _wood, false);
            var chair = Pivot(room, "Chaise renversée", new Vector3(18.8f, 0.22f, 2.4f), 70f);
            Box("Assise", chair, Vector3.zero, new Vector3(0.45f, 0.45f, 0.06f), _velvet, true, new Vector3(0f, 0f, 0f));
            Box("Dossier", chair, new Vector3(0f, 0.2f, -0.25f), new Vector3(0.45f, 0.06f, 0.5f), _wood, false);

            // Classeurs métalliques, un tiroir arraché, dossiers qui débordent.
            foreach (var z in new[] { -1.3f, -0.6f })
            {
                Box("Classeur", room, new Vector3(21.6f, 0.7f, z), new Vector3(0.6f, 1.4f, 0.65f), _metal);
                for (int d = 0; d < 3; d++)
                    Box("Poignée de tiroir", room, new Vector3(21.28f, 0.3f + d * 0.45f, z), new Vector3(0.02f, 0.03f, 0.14f), _steel, false);
            }
            Box("Tiroir arraché", room, new Vector3(20.6f, 0.12f, -0.9f), new Vector3(0.55f, 0.24f, 0.62f), _metal, true, new Vector3(0f, 20f, 8f));
            for (int i = 0; i < 6; i++)
                Box("Dossier", room, new Vector3(20.6f, 0.27f + i * 0.012f, -0.9f), new Vector3(0.32f, 0.01f, 0.24f), folders[i % folders.Length], false, new Vector3(0f, 20f + i * 9f, 8f));
            // Cartons d'archives empilés.
            for (int i = 0; i < 5; i++)
                Box("Carton d'archives", room, new Vector3(15.9f + (i % 3) * 0.5f, 0.2f + (i / 3) * 0.4f, 7.5f), new Vector3(0.45f, 0.4f, 0.55f), oldPaper);
            Label3D(room, "1957", new Vector3(15.9f, 0.22f, 7.21f), 180f, 0.008f, Color.black);

            // Tableau d'enquête au mur : photos du personnel disparu reliées par des fils rouges.
            Box("Tableau en liège", room, new Vector3(OfficeX1 - 0.12f, 1.8f, 2.2f), new Vector3(0.04f, 1.2f, 2.0f), cork, false);
            var pins = new[] { new Vector2(1.3f, 1.6f), new Vector2(2.1f, 2.1f), new Vector2(2.2f, 2.9f), new Vector2(1.5f, 2.7f), new Vector2(1.9f, 1.4f), new Vector2(2.3f, 1.9f) };
            for (int i = 0; i < pins.Length; i++)
            {
                var pos = new Vector3(OfficeX1 - 0.15f, pins[i].y * 0.75f + 0.2f, pins[i].x + (i % 2 == 0 ? 0.3f : 0.6f));
                Box("Photo du personnel", room, pos, new Vector3(0.01f, 0.22f, 0.17f), i % 2 == 0 ? paper : oldPaper, false, new Vector3(0f, 0f, (i - 2) * 4f));
                Box("Punaise", room, pos + new Vector3(-0.01f, 0.09f, 0f), Vector3.one * 0.02f, redString, false, null, PrimitiveType.Sphere);
                if (i > 0)
                {
                    var prev = new Vector3(OfficeX1 - 0.16f, pins[i - 1].y * 0.75f + 0.29f, pins[i - 1].x + ((i - 1) % 2 == 0 ? 0.3f : 0.6f));
                    Limb(room, "Fil rouge", prev, pos + new Vector3(-0.01f, 0.09f, 0f), 0.006f, redString);
                }
            }
            Label3D(room, "DISPARUS – 13 NOV. 1957", new Vector3(OfficeX1 - 0.15f, 2.5f, 2.2f), -90f, 0.008f, new Color(0.15f, 0.05f, 0.02f));

            // Pupitre avec le carnet de l'équipe de nuit, éclairé par une bougie.
            var lectern = Pivot(room, "Pupitre", new Vector3(16.6f, 0f, 5.6f), 90f);
            Box("Pied du pupitre", lectern, new Vector3(0f, 0.5f, 0f), new Vector3(0.12f, 1f, 0.12f), _wood);
            Box("Plateau incliné", lectern, new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 0.04f, 0.45f), _wood, true, new Vector3(-18f, 0f, 0f));
            var book = Box("Carnet de l'équipe de nuit", lectern, new Vector3(0f, 1.1f, 0f), new Vector3(0.5f, 0.05f, 0.35f), _velvet, true, new Vector3(-18f, 0f, 0f));
            book.AddComponent<LoreDocument>().kind = LoreKind.Carnet;
            book.GetComponent<BoxCollider>().size = new Vector3(2.4f, 8f, 3f);
            Box("Pages ouvertes", lectern, new Vector3(0f, 1.135f, 0.01f), new Vector3(0.46f, 0.02f, 0.31f), paper, false, new Vector3(-18f, 0f, 0f));
            Box("Signet doré", lectern, new Vector3(0.05f, 1.08f, -0.2f), new Vector3(0.02f, 0.12f, 0.005f), _gold, false);
            Candle(room, new Vector3(17.1f, 1.15f, 6.1f));
            Box("Bougie", room, new Vector3(17.1f, 1.02f, 6.1f), new Vector3(0.05f, 0.08f, 0.05f), _linen, false, null, PrimitiveType.Cylinder);
            Box("Tabouret", room, new Vector3(17.1f, 0.5f, 6.1f), new Vector3(0.35f, 1f, 0.35f), _wood, true, null, PrimitiveType.Cylinder);

            // Feuilles et dossiers éparpillés partout.
            var rng = new System.Random(57);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 70; i++)
            {
                var p = new Vector3(R(OfficeX0 + 0.3f, OfficeX1 - 0.3f), 0.004f + i * 0.0004f, R(OfficeZ0 + 0.3f, OfficeZ1 - 0.3f));
                bool folder = i % 6 == 0;
                Box(folder ? "Dossier" : "Feuille", room, p, folder ? new Vector3(0.32f, 0.012f, 0.24f) : new Vector3(0.21f, 0.002f, 0.297f),
                    folder ? folders[i % folders.Length] : (i % 3 == 0 ? oldPaper : paper), false, new Vector3(R(-3f, 3f), R(0f, 360f), R(-3f, 3f)));
            }
            for (int i = 0; i < 8; i++)
                Box("Feuille", room, new Vector3(R(20.3f, 20.9f), 0.815f + i * 0.002f, R(4.3f, 6.1f)), new Vector3(0.21f, 0.002f, 0.297f), i % 2 == 0 ? paper : oldPaper, false, new Vector3(0f, R(0f, 360f), 0f));

            // Éclairé comme la boutique : deux lustres (et le même rendu clair, voir BuildAmbience).
            foreach (var z in new[] { OfficeZ0 + 2.5f, OfficeZ1 - 2.5f })
                Lustre(room, new Vector3(cx, ShopH - 0.7f, z), 4f, 14f);
        }

        /// <summary>Porte du bureau (pivot aux gonds, s'ouvre vers le bureau).</summary>
        static void OfficeDoor(Transform parent, Vector3 hinge)
        {
            const float width = Door - 0.04f, height = 2.3f;
            var pivot = Pivot(parent, "Porte - archives", hinge, 0f);
            Box("Battant", pivot, new Vector3(0f, height / 2f, width / 2f), new Vector3(0.07f, height, width), _wood);
            foreach (var y in new[] { 0.65f, 1.65f })
                Box("Panneau mouluré", pivot, new Vector3(0f, y, width / 2f), new Vector3(0.09f, 0.75f, width - 0.4f), _wainscot, false);
            foreach (var s in new[] { -1f, 1f })
                Box("Poignée", pivot, new Vector3(s * 0.07f, 1.05f, width - 0.15f), new Vector3(0.05f, 0.05f, 0.12f), _gold, false);
            SetStaticRecursively(pivot, false);
            var door = pivot.gameObject.AddComponent<BackOfficeDoor>();
            door.openEuler = new Vector3(0f, 95f, 0f);
            var audio = pivot.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Spatial(audio, 1.5f, 15f);
            door.audioSource = audio;
        }

        // ======================================================================
        // Photos des monstres (carnet de l'équipe de nuit)
        // ======================================================================

        /// <summary>
        /// Photographie chaque monstre (vue de trois quarts, éclairage de studio sombre) et enregistre
        /// l'image dans Resources/Bestiaire, lue par le carnet en jeu.
        /// </summary>
        static void RenderMonsterPortraits(params (GameObject prefab, string name)[] monsters)
        {
            const string folder = Root + "/Resources/Bestiaire";
            EnsureFolder(Root + "/Resources", "Bestiaire");
            var studio = new GameObject("Studio photo (temporaire)").transform;
            studio.position = new Vector3(0f, -500f, 0f);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            var rt = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                foreach (var (prefab, name) in monsters)
                {
                    if (prefab == null) continue;
                    var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, studio);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    var renderers = model.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) { Object.DestroyImmediate(model); continue; }
                    var b = renderers[0].bounds;
                    foreach (var r in renderers) b.Encapsulate(r.bounds);

                    var camGo = new GameObject("Appareil photo");
                    camGo.transform.SetParent(studio, false);
                    var cam = camGo.AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.1f, 0.08f, 0.07f);
                    cam.fieldOfView = 30f;
                    cam.nearClipPlane = 0.05f;
                    cam.farClipPlane = 100f;
                    cam.targetTexture = rt;
                    float radius = Mathf.Max(b.extents.x, b.extents.y, b.extents.z) * 1.15f;
                    float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    var dir = Quaternion.Euler(-8f, 28f, 0f) * Vector3.forward;
                    cam.transform.position = b.center + dir * dist;
                    cam.transform.LookAt(b.center);

                    // Lumière de studio : principale chaude, contre-jour froid, débouchage faible.
                    var key = PointLight(studio, "Lumière principale", Vector3.zero, new Color(1f, 0.85f, 0.65f), 3f * radius, dist * 3f, false);
                    key.transform.position = b.center + Quaternion.Euler(-30f, 60f, 0f) * Vector3.forward * dist;
                    var rim = PointLight(studio, "Contre-jour", Vector3.zero, new Color(0.55f, 0.65f, 1f), 3.5f * radius, dist * 3f, false);
                    rim.transform.position = b.center + Quaternion.Euler(-20f, 200f, 0f) * Vector3.forward * radius * 2f;
                    var fill = PointLight(studio, "Débouchage", Vector3.zero, new Color(1f, 0.9f, 0.8f), 0.8f * radius, dist * 3f, false);
                    fill.transform.position = b.center + Quaternion.Euler(0f, -40f, 0f) * Vector3.forward * dist;

                    cam.Render();
                    cam.Render(); // le tout premier rendu de la session sort vide : on en fait deux
                    var previous = RenderTexture.active;
                    RenderTexture.active = rt;
                    var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = previous;
                    string path = folder + "/" + name + ".png";
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);

                    Object.DestroyImmediate(camGo);
                    Object.DestroyImmediate(key.gameObject);
                    Object.DestroyImmediate(rim.gameObject);
                    Object.DestroyImmediate(fill.gameObject);
                    Object.DestroyImmediate(model);
                    AssetDatabase.ImportAsset(path);
                }
            }
            finally
            {
                RenderSettings.fog = fog;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(studio.gameObject);
            }
        }
    }
}
