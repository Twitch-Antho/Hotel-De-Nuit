using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Boutique, mur ouest : la salle serveur de la fin de la V1.
    /// Côté boutique, une vieille porte de réserve condamnée ; après une fuite réussie du Level 5, une porte blindée
    /// « SALLE TECHNIQUE » la remplace (ServerRoomDoor). Derrière : baies de serveurs qui clignotent, câbles partout,
    /// chemin de câbles au plafond, mur d'écrans qui neigent, caméra au plafond, bureau avec un grand écran et
    /// un lecteur de disques, et un meuble à 4 tiroirs : le disque « CAM 03 – 13/11 » est dans le 3e (SecurityFootage).
    /// </summary>
    public static partial class Level1Builder
    {
        // En coordonnées locales de la boutique : x -21.5..-15, z -6.5..0.5, porte au milieu du mur ouest.
        const float ServerX0 = -21.5f, ServerX1 = -15f, ServerZ0 = -6.5f, ServerZ1 = 0.5f, ServerDoorZ = -3f, ServerCeiling = 3f;

        static Material ScreenMaterial(string name, float snow)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("HotelDeNuit/Videosurveillance");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetFloat("_Static", snow);
            mat.SetFloat("_Emission", 1.5f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void BuildServerRoom(Transform shop)
        {
            var room = Group("Salle serveur (fin de la V1)", shop);
            var concrete = GetMaterial("BetonPeint", new Color(0.36f, 0.38f, 0.4f), 0.15f);
            var tileA = GetMaterial("SolTechniqueClair", new Color(0.42f, 0.43f, 0.44f), 0.3f);
            var tileB = GetMaterial("SolTechniqueFonce", new Color(0.3f, 0.31f, 0.32f), 0.3f);
            var rack = GetMaterial("BaieServeur", new Color(0.05f, 0.055f, 0.06f), 0.45f);
            var rackFace = GetMaterial("FaceServeur", new Color(0.12f, 0.13f, 0.14f), 0.5f);
            var cable = GetMaterial("Cable", new Color(0.03f, 0.03f, 0.03f), 0.3f);
            var cableBlue = GetMaterial("CableBleu", new Color(0.08f, 0.18f, 0.45f), 0.3f);
            var cableYellow = GetMaterial("CableJaune", new Color(0.7f, 0.55f, 0.08f), 0.3f);
            var ledGreen = GetMaterial("LedVerte", new Color(0.1f, 0.9f, 0.25f), 0.6f, new Color(0.2f, 3f, 0.6f));
            var ledAmber = GetMaterial("LedOrange", new Color(1f, 0.55f, 0.05f), 0.6f, new Color(3f, 1.4f, 0.1f));
            var ledRed = GetMaterial("LedRouge", new Color(1f, 0.08f, 0.05f), 0.6f, new Color(3.5f, 0.2f, 0.1f));
            var armor = GetMaterial("AcierBlinde", new Color(0.32f, 0.34f, 0.37f), 0.55f);
            var glass = GetMaterial("VitreSombre", new Color(0.03f, 0.035f, 0.04f), 0.35f);
            var caution = GetMaterial("JauneDanger", new Color(0.85f, 0.65f, 0.05f), 0.3f);
            var plastic = GetMaterial("PlastiqueBeige", new Color(0.7f, 0.66f, 0.56f), 0.25f);
            var oldPaper = GetMaterial("FeuilleJaunie", new Color(0.82f, 0.74f, 0.55f), 0.1f);
            var screen = ScreenMaterial("Videosurveillance", 0f);
            var snowScreen = ScreenMaterial("VideosurveillanceNeige", 1f);

            float cx = (ServerX0 + ServerX1) / 2f, cz = (ServerZ0 + ServerZ1) / 2f;
            float w = ServerX1 - ServerX0, d = ServerZ1 - ServerZ0;

            // --- Coque : sol technique, faux plafond bas, murs en béton peint (jusqu'au plafond de la boutique) ---
            Box("Sol de la salle serveur", room, new Vector3(cx, -0.1f, cz), new Vector3(w + 0.4f, 0.2f, d + 0.4f), tileB);
            Checker(room, ServerX0, ServerX1, ServerZ0, ServerZ1, 0.6f, tileA, tileB);
            Box("Faux plafond", room, new Vector3(cx, ServerCeiling + 0.05f, cz), new Vector3(w + 0.4f, 0.1f, d + 0.4f), concrete);
            Box("Mur nord", room, new Vector3(cx, ShopH / 2f, ServerZ1 + T / 2f), new Vector3(w + 0.4f, ShopH, T), concrete);
            Box("Mur sud", room, new Vector3(cx, ShopH / 2f, ServerZ0 - T / 2f), new Vector3(w + 0.4f, ShopH, T), concrete);
            Box("Mur ouest", room, new Vector3(ServerX0 - T / 2f, ShopH / 2f, cz), new Vector3(T, ShopH, d + 0.4f), concrete);
            // Le revers du mur de la boutique (côté salle) : béton aussi, autour de la porte.
            foreach (var (z0, z1) in new[] { (ServerZ0, ServerDoorZ - Door / 2f), (ServerDoorZ + Door / 2f, ServerZ1) })
                Box("Revers du mur", room, new Vector3(ServerX1 - T / 2f - 0.02f, ServerCeiling / 2f, (z0 + z1) / 2f), new Vector3(0.04f, ServerCeiling, z1 - z0), concrete, false);
            Box("Revers du linteau", room, new Vector3(ServerX1 - T / 2f - 0.02f, (2.4f + ServerCeiling) / 2f, ServerDoorZ), new Vector3(0.04f, ServerCeiling - 2.4f, Door), concrete, false);
            Box("Linteau (salle serveur)", shop, new Vector3(ServerX1, (2.4f + ShopH) / 2f, ServerDoorZ), new Vector3(T, ShopH - 2.4f, Door + 0.3f), _shopWall);

            // --- Les deux portes ---
            BuildServerDoors(shop, armor, glass, caution);

            // --- Baies de serveurs : 3 contre le mur nord, 2 contre le mur sud ---
            var leds = new List<Renderer>();
            foreach (var x in new[] { -20.6f, -19.6f, -18.6f })
                ServerRack(room, new Vector3(x, 0f, ServerZ1 - 0.55f), 180f, rack, rackFace, ledGreen, ledAmber, leds);
            foreach (var x in new[] { -20.6f, -19.6f })
                ServerRack(room, new Vector3(x, 0f, ServerZ0 + 0.55f), 0f, rack, rackFace, ledGreen, ledAmber, leds);
            room.gameObject.AddComponent<BlinkingLeds>().leds = leds.ToArray();

            // --- Câbles : chemin de câbles au plafond, câbles qui pendent, câbles au sol ---
            const float trayZ = ServerZ1 - 1.6f; // au-dessus des baies du mur nord, pas du passage
            Box("Chemin de câbles", room, new Vector3(cx, ServerCeiling - 0.25f, trayZ), new Vector3(w - 0.4f, 0.06f, 0.4f), _metal, false);
            for (int i = 0; i < 9; i++)
            {
                float x = ServerX0 + 0.5f + i * 0.7f;
                var mat = i % 3 == 0 ? cableBlue : i % 4 == 1 ? cableYellow : cable;
                float drop = 0.25f + (i * 37 % 10) * 0.06f;
                Box("Câble qui pend", room, new Vector3(x, ServerCeiling - 0.25f - drop / 2f, trayZ + ((i % 2) - 0.5f) * 0.25f), new Vector3(0.025f, drop, 0.025f), mat, false, new Vector3(0f, 0f, (i % 3 - 1) * 8f), PrimitiveType.Cylinder);
            }
            foreach (var (from, to, mat) in new[]
            {
                (new Vector3(-20.1f, 0.02f, -0.2f), new Vector3(-20.4f, 0.02f, -3.2f), cable),
                (new Vector3(-19.1f, 0.02f, -0.2f), new Vector3(-20.3f, 0.02f, -2.6f), cableBlue),
                (new Vector3(-20.2f, 0.02f, -6f), new Vector3(-20.5f, 0.02f, -3.6f), cable),
                (new Vector3(-18.1f, 0.02f, -0.3f), new Vector3(-16.2f, 0.02f, -1.2f), cableYellow),
                (new Vector3(-19.4f, 0.02f, -5.9f), new Vector3(-17.4f, 0.02f, -4.2f), cable),
            })
            {
                var mid = (from + to) / 2f;
                var dir = to - from;
                Box("Câble au sol", room, mid, new Vector3(0.03f, dir.magnitude / 2f, 0.03f), mat, false,
                    Quaternion.LookRotation(dir).eulerAngles + new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            }

            // --- Bureau contre le mur ouest : grand écran (l'enregistrement), lecteur de disques, chaise ---
            Box("Bureau technique", room, new Vector3(-20.95f, 0.75f, ServerDoorZ), new Vector3(0.8f, 0.06f, 2f), _metal);
            foreach (var z in new[] { -0.9f, 0.9f })
                Box("Pied du bureau", room, new Vector3(-20.95f, 0.36f, ServerDoorZ + z), new Vector3(0.7f, 0.72f, 0.05f), _metal, false);
            Box("Caisson du grand écran", room, new Vector3(-21.15f, 1.35f, ServerDoorZ), new Vector3(0.14f, 0.78f, 1.25f), rack, false);
            var monitor = Box("Grand écran", room, new Vector3(-21.07f, 1.35f, ServerDoorZ), new Vector3(1.12f, 0.64f, 1f), screen, false, new Vector3(0f, -90f, 0f), PrimitiveType.Quad);
            Box("Pied du grand écran", room, new Vector3(-21.15f, 0.88f, ServerDoorZ), new Vector3(0.12f, 0.2f, 0.2f), rack, false);
            Box("Clavier", room, new Vector3(-20.7f, 0.79f, ServerDoorZ), new Vector3(0.18f, 0.02f, 0.5f), plastic, false);
            // Lecteur de disques (à gauche de l'écran) : sa fente, et le disque qui y arrivera.
            var reader = Box("Lecteur de disques", room, new Vector3(-20.85f, 0.86f, ServerDoorZ + 0.75f), new Vector3(0.45f, 0.16f, 0.36f), plastic);
            reader.GetComponent<BoxCollider>().size = new Vector3(1.6f, 3f, 1.6f); // facile à viser
            Box("Fente", reader.transform, new Vector3(0.5f, 0.15f, 0f), new Vector3(0.02f, 0.12f, 0.75f), _black, false);
            Box("Voyant du lecteur", reader.transform, new Vector3(0.5f, -0.2f, 0.38f), new Vector3(0.02f, 0.12f, 0.06f), ledRed, false);
            var slot = Marker(room, "Fente du lecteur (disque inséré)", new Vector3(-20.62f, 0.89f, ServerDoorZ + 0.75f));
            slot.localRotation = Quaternion.Euler(0f, 0f, 90f);
            var readerUse = reader.AddComponent<ServerDisk>();
            readerUse.isReader = true;
            Label3D(room, "INSÉRER LE DISQUE", new Vector3(-20.62f, 0.97f, ServerDoorZ + 0.75f), 90f, 0.006f, new Color(0.8f, 0.8f, 0.75f));
            Chair(room, new Vector3(-20.1f, 0f, ServerDoorZ), -90f);
            // Le disque de la mine (cabinet secret du Level 8) : posé sur le bureau, à droite de l'écran. Invisible avant.
            var mineDisk = Box("Disque « SAINTE-BARBE – 1911 »", room, new Vector3(-20.8f, 0.79f, ServerDoorZ - 0.72f), new Vector3(0.18f, 0.006f, 0.18f), _black, true, null, PrimitiveType.Cylinder);
            Box("Étiquette du disque", mineDisk.transform, new Vector3(0f, 1f, 0f), new Vector3(0.5f, 0.2f, 0.5f), _gold, false, null, PrimitiveType.Cylinder);
            Label3D(room, "SAINTE-BARBE · 1911", new Vector3(-20.62f, 0.83f, ServerDoorZ - 0.72f), 90f, 0.005f, new Color(0.9f, 0.75f, 0.35f));
            Object.DestroyImmediate(mineDisk.GetComponent<Collider>());
            mineDisk.AddComponent<BoxCollider>().size = new Vector3(2.2f, 25f, 2.2f); // facile à viser
            var takeMine = mineDisk.AddComponent<ServerDisk>();
            takeMine.diskNumber = 3;
            takeMine.disk = mineDisk.transform;
            takeMine.slot = slot;
            var mineAudio = mineDisk.AddComponent<AudioSource>();
            mineAudio.playOnAwake = false;
            Spatial(mineAudio, 1f, 10f);
            takeMine.audioSource = mineAudio;
            SetStaticRecursively(mineDisk.transform, false);

            // Mur d'écrans au-dessus du bureau : 2 × 3 vieux moniteurs qui neigent.
            for (int r = 0; r < 2; r++)
            for (int c = 0; c < 3; c++)
            {
                float z = ServerDoorZ + (c - 1) * 0.62f, y = 2.0f + r * 0.48f;
                if (r == 0 && c == 1) continue; // la place du grand écran
                Box("Petit moniteur", room, new Vector3(-21.2f, y, z), new Vector3(0.36f, 0.42f, 0.56f), plastic, false);
                Box("Écran qui neige", room, new Vector3(-21.015f, y, z), new Vector3(0.46f, 0.34f, 1f), snowScreen, false, new Vector3(0f, -90f, 0f), PrimitiveType.Quad);
            }

            // --- Meuble à 4 tiroirs (mur sud, près de la porte) : le disque est dans le 3e ---
            BuildDiskCabinet(room, rack, _metal, oldPaper, cable, plastic, slot);

            // --- Caméra au plafond (voyant rouge), panneau, lumière froide qui bourdonne ---
            var camPivot = Pivot(room, "Caméra de surveillance", new Vector3(ServerX1 - 0.4f, ServerCeiling - 0.2f, ServerZ1 - 0.4f), 225f);
            Box("Boîtier", camPivot, new Vector3(0f, 0f, 0.12f), new Vector3(0.14f, 0.12f, 0.3f), plastic, false, new Vector3(20f, 0f, 0f));
            Box("Objectif", camPivot, new Vector3(0f, -0.05f, 0.28f), new Vector3(0.07f, 0.03f, 0.07f), glass, false, new Vector3(110f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Voyant", camPivot, new Vector3(0.05f, 0.03f, 0.27f), new Vector3(0.025f, 0.025f, 0.025f), ledRed, false);
            Label3D(room, "ACCÈS RESTREINT · DÉMÉNAGEMENTS NOCTURNES", new Vector3(ServerX0 + 0.12f, 2.75f, ServerDoorZ), 90f, 0.008f, new Color(0.85f, 0.2f, 0.15f));
            Box("Néon", room, new Vector3(cx, ServerCeiling - 0.04f, cz), new Vector3(1.4f, 0.04f, 0.14f), _bulb, false);
            PointLight(room, "Néon de la salle serveur", new Vector3(cx, ServerCeiling - 0.3f, cz), new Color(0.75f, 0.85f, 1f), 1.4f, 7.5f, true);
            PointLight(room, "Lueur des serveurs", new Vector3(-19.6f, 1.2f, -3f), new Color(0.3f, 1f, 0.5f), 0.5f, 4f, false);
            PointLight(room, "Lueur des écrans", new Vector3(-20.3f, 1.8f, ServerDoorZ), new Color(0.6f, 0.9f, 0.8f), 0.6f, 3f, false);

            // --- L'enregistrement ---
            var center = Marker(room, "Centre de la salle serveur", new Vector3(cx, 1f, cz));
            var footage = room.gameObject.AddComponent<SecurityFootage>();
            footage.screenMaterial = screen;
            footage.mainMonitor = monitor.GetComponent<Renderer>();
            footage.roomCenter = center;
            footage.roomHalfExtents = new Vector3(w / 2f, 2f, d / 2f);
            SetStaticRecursively(reader.transform, false);
        }

        static void ServerRack(Transform parent, Vector3 position, float facing, Material body, Material face, Material ledA, Material ledB, List<Renderer> leds)
        {
            var root = Pivot(parent, "Baie de serveurs", position, facing);
            Box("Caisson", root, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 2.1f, 0.95f), body);
            for (int u = 0; u < 9; u++)
            {
                float y = 0.25f + u * 0.2f;
                Box("Serveur", root, new Vector3(0f, y, 0.48f), new Vector3(0.54f, 0.16f, 0.02f), face, false);
                for (int l = 0; l < 4; l++)
                {
                    var led = Box("LED", root, new Vector3(-0.2f + l * 0.05f, y + 0.03f, 0.495f), new Vector3(0.018f, 0.018f, 0.01f), (u + l) % 3 == 0 ? ledB : ledA, false);
                    if ((u * 7 + l * 3) % 4 == 0) leds.Add(led.GetComponent<Renderer>());
                }
                Box("Grille d'aération", root, new Vector3(0.14f, y - 0.02f, 0.492f), new Vector3(0.2f, 0.07f, 0.01f), body, false);
            }
            SetStaticRecursively(root, false);
        }

        static void BuildDiskCabinet(Transform room, Material body, Material metal, Material paper, Material cable, Material plastic, Transform slot)
        {
            // Façade vers +z (vers le milieu de la salle) ; les tiroirs glissent vers +z.
            var cabinet = Pivot(room, "Meuble à tiroirs", new Vector3(-16.4f, 0f, ServerZ0 + 0.35f), 0f);
            Box("Caisson", cabinet, new Vector3(0f, 0.65f, 0f), new Vector3(0.7f, 1.3f, 0.6f), metal);
            for (int i = 0; i < 4; i++)
            {
                float y = 1.12f - i * 0.3f;
                var drawer = Group("Tiroir " + (i + 1), cabinet);
                drawer.localPosition = new Vector3(0f, y, 0.02f);
                var front = Box("Façade du tiroir", drawer, new Vector3(0f, 0f, 0.3f), new Vector3(0.64f, 0.26f, 0.03f), metal);
                Box("Poignée", drawer, new Vector3(0f, 0.04f, 0.33f), new Vector3(0.22f, 0.03f, 0.03f), _steel, false);
                Box("Étiquette", drawer, new Vector3(0f, -0.06f, 0.318f), new Vector3(0.12f, 0.05f, 0.005f), paper, false);
                Box("Fond du tiroir", drawer, new Vector3(0f, -0.1f, 0f), new Vector3(0.6f, 0.02f, 0.56f), metal, false);
                var use = front.AddComponent<ServerDrawer>();
                use.index = i;
                use.drawer = drawer;
                use.openOffset = new Vector3(0f, 0f, 0.42f);
                var audio = front.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1f, 10f);
                use.audioSource = audio;

                switch (i)
                {
                    case 0: // des feuilles
                        for (int k = 0; k < 4; k++)
                            Box("Feuille", drawer, new Vector3(0.02f * k - 0.03f, -0.085f + k * 0.006f, 0.02f * k), new Vector3(0.21f, 0.004f, 0.3f), paper, false, new Vector3(0f, k * 11f, 0f));
                    {
                        // Le disque n° 2, rangé là par quelqu'un après la fin du Level 10 (invisible avant).
                        var disk2 = Box("Disque « FOURGON 2 – 14/11 »", drawer, new Vector3(0.12f, -0.06f, -0.06f), new Vector3(0.16f, 0.006f, 0.16f), plastic, true, null, PrimitiveType.Cylinder);
                        Box("Étiquette du disque", disk2.transform, new Vector3(0f, 1f, 0f), new Vector3(0.5f, 0.2f, 0.5f), GetMaterial("EtiquetteDisque2", new Color(0.85f, 0.25f, 0.2f), 0.2f), false, null, PrimitiveType.Cylinder);
                        Label3D(drawer, "FOURGON 2 · 14/11", new Vector3(0.12f, -0.05f, 0.08f), 0f, 0.004f, new Color(0.6f, 0.08f, 0.06f));
                        Object.DestroyImmediate(disk2.GetComponent<Collider>());
                        var col2 = disk2.AddComponent<BoxCollider>();
                        col2.size = new Vector3(2.2f, 25f, 2.2f);
                        var take2 = disk2.AddComponent<ServerDisk>();
                        take2.diskNumber = 2;
                        take2.disk = disk2.transform;
                        take2.slot = slot;
                        var audio3 = disk2.AddComponent<AudioSource>();
                        audio3.playOnAwake = false;
                        Spatial(audio3, 1f, 10f);
                        take2.audioSource = audio3;
                    }
                        break;
                    case 1: // un nœud de câbles
                        for (int k = 0; k < 5; k++)
                            Box("Câble emmêlé", drawer, new Vector3(-0.1f + k * 0.05f, -0.07f, 0.02f * (k % 3)), new Vector3(0.02f, 0.16f, 0.02f), cable, false, new Vector3(90f, k * 37f, 0f), PrimitiveType.Cylinder);
                        break;
                    case GameManager.DiskDrawer: // le disque
                    {
                        var disk = Box("Disque « CAM 03 – 13/11 »", drawer, new Vector3(0f, -0.08f, 0.05f), new Vector3(0.16f, 0.006f, 0.16f), plastic, true, null, PrimitiveType.Cylinder);
                        var sleeve = Box("Pochette", drawer, new Vector3(0.14f, -0.086f, -0.08f), new Vector3(0.18f, 0.004f, 0.18f), paper, false, new Vector3(0f, 14f, 0f));
                        Label3D(drawer, "CAM 03 · 13/11", new Vector3(0.14f, -0.08f, -0.08f), 0f, 0.004f, new Color(0.15f, 0.1f, 0.08f));
                        sleeve.isStatic = false;
                        Box("Étiquette du disque", disk.transform, new Vector3(0f, 1f, 0f), new Vector3(0.5f, 0.2f, 0.5f), paper, false, null, PrimitiveType.Cylinder);
                        Object.DestroyImmediate(disk.GetComponent<Collider>());
                        var col = disk.AddComponent<BoxCollider>();
                        col.size = new Vector3(2.2f, 25f, 2.2f); // facile à viser
                        var take = disk.AddComponent<ServerDisk>();
                        take.disk = disk.transform;
                        take.slot = slot;
                        var audio2 = disk.AddComponent<AudioSource>();
                        audio2.playOnAwake = false;
                        Spatial(audio2, 1f, 10f);
                        take.audioSource = audio2;
                        break;
                    }
                    default: // le badge du chef de l'équipe précédente
                        Box("Badge", drawer, new Vector3(0f, -0.085f, 0f), new Vector3(0.14f, 0.004f, 0.09f), paper, false, new Vector3(0f, -12f, 0f));
                        Label3D(drawer, "DÉMÉNAGEMENTS NOCTURNES\nCHEF D'ÉQUIPE", new Vector3(0f, -0.08f, 0f), 0f, 0.0022f, new Color(0.5f, 0.08f, 0.06f));
                        break;
                }
                // Les textes posés à plat dans le tiroir.
                foreach (var tm in drawer.GetComponentsInChildren<TextMesh>())
                    tm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            SetStaticRecursively(cabinet, false);
        }

        static void BuildServerDoors(Transform shop, Material armor, Material glass, Material caution)
        {
            var root = Group("Porte de la salle serveur", shop);
            var door = root.gameObject.AddComponent<ServerRoomDoor>();
            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Spatial(audio, 1.5f, 15f);
            root.localPosition = Vector3.zero;
            door.audioSource = audio;

            // La vieille porte de la réserve, condamnée (côté boutique).
            var old = Group("Vieille porte de la réserve (condamnée)", root);
            Box("Battant fermé", old, new Vector3(ServerX1, 1.2f, ServerDoorZ), new Vector3(0.08f, 2.4f, Door - 0.04f), _wood);
            foreach (var y in new[] { 0.65f, 1.7f })
                Box("Panneau mouluré", old, new Vector3(ServerX1 + 0.05f, y, ServerDoorZ), new Vector3(0.03f, 0.8f, Door - 0.45f), _wainscot, false);
            foreach (var (y, angle) in new[] { (0.75f, 18f), (1.55f, -14f), (2.0f, 9f) })
                Box("Planche clouée", old, new Vector3(ServerX1 + 0.1f, y, ServerDoorZ), new Vector3(0.04f, 0.18f, Door + 0.2f), _wood, false, new Vector3(angle, 0f, 0f));
            Box("Plaque", old, new Vector3(ServerX1 + 0.12f, 2.72f, ServerDoorZ), new Vector3(0.02f, 0.22f, 1f), _black, false);
            Label3D(old, "RÉSERVE", new Vector3(ServerX1 + 0.14f, 2.72f, ServerDoorZ), 90f, 0.014f, new Color(0.8f, 0.7f, 0.5f));
            ColliderBox("Vieille porte (collision)", old, new Vector3(ServerX1, 1.2f, ServerDoorZ), new Vector3(0.3f, 2.4f, Door));

            // La porte blindée qui la remplace (s'ouvre vers la salle).
            var fresh = Group("Porte blindée « SALLE TECHNIQUE »", root);
            const float width = Door - 0.04f, height = 2.35f;
            var leaf = Pivot(fresh, "Battant blindé", new Vector3(ServerX1, 0f, ServerDoorZ - Door / 2f + 0.02f), 0f);
            Box("Tôle", leaf, new Vector3(0f, height / 2f, width / 2f), new Vector3(0.09f, height, width), armor);
            Box("Hublot", leaf, new Vector3(0f, 1.6f, width / 2f), new Vector3(0.11f, 0.32f, 0.32f), glass, false);
            foreach (var s in new[] { -1f, 1f })
            {
                Box("Barre anti-panique", leaf, new Vector3(s * 0.08f, 1.05f, width / 2f), new Vector3(0.05f, 0.06f, width - 0.3f), _steel, false);
                Box("Bande de danger", leaf, new Vector3(s * 0.048f, 0.12f, width / 2f), new Vector3(0.005f, 0.12f, width - 0.1f), caution, false);
            }
            Box("Plaque", fresh, new Vector3(ServerX1 + 0.12f, 2.75f, ServerDoorZ), new Vector3(0.02f, 0.4f, 1.5f), caution, false);
            Label3D(fresh, "SALLE TECHNIQUE\nACCÈS RESTREINT", new Vector3(ServerX1 + 0.14f, 2.75f, ServerDoorZ), 90f, 0.011f, new Color(0.08f, 0.06f, 0.04f));
            Box("Lecteur de badge", fresh, new Vector3(ServerX1 + 0.12f, 1.3f, ServerDoorZ + Door / 2f + 0.25f), new Vector3(0.04f, 0.16f, 0.1f), _black, false);

            door.oldDoor = old.gameObject;
            door.newDoor = fresh.gameObject;
            door.leaf = leaf;
            door.openEuler = new Vector3(0f, -100f, 0f);
            SetStaticRecursively(root, false);
            fresh.gameObject.SetActive(false);
        }
    }
}
