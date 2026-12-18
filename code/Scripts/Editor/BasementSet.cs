using System.Collections.Generic;
using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Level 4 : ce qu'il y a derrière la porte du sous-sol, vu seulement dans la cinématique de 3 secondes.
    /// Un vide noir, une mare de sang qui brille sous une ampoule nue, des chaînes qui tombent de nulle part,
    /// et au centre un homme ligoté sur une chaise, la tête basse... qui la relève d'un coup.
    /// Le décor est loin de tout (x 300, z -600) ; sa caméra ne tourne que pendant la cinématique.
    /// </summary>
    public static partial class Level1Builder
    {
        static readonly Vector3 BasementSetOrigin = new(300f, 0f, -600f);

        static void BuildBasementCinematic()
        {
            var root = new GameObject("Sous-sol (cinématique)").transform;
            root.position = BasementSetOrigin;
            var blood = GetMaterial("SangFrais", new Color(0.42f, 0.01f, 0.02f), 0.88f);
            var bloodDark = GetMaterial("SangCaille", new Color(0.16f, 0.005f, 0.01f), 0.7f);
            var bloodDrip = GetMaterial("GoutteDeSang", new Color(0.35f, 0.01f, 0.02f), 0.95f, new Color(0.04f, 0f, 0f));
            var paleSkin = GetMaterial("PeauLivide", new Color(0.62f, 0.55f, 0.5f), 0.35f);
            var bruise = GetMaterial("Ecchymose", new Color(0.3f, 0.2f, 0.28f), 0.3f);
            var stainedShirt = GetMaterial("ChemiseTachee", new Color(0.68f, 0.62f, 0.55f), 0.2f);
            var rope = GetMaterial("Corde", new Color(0.45f, 0.36f, 0.22f), 0.05f);
            var tape = GetMaterial("Scotch", new Color(0.3f, 0.3f, 0.32f), 0.55f);
            var rust = GetMaterial("ChaineRouillee", new Color(0.2f, 0.13f, 0.09f), 0.6f);
            var trousers = GetMaterial("PantalonSouille", new Color(0.1f, 0.09f, 0.1f), 0.25f);
            var oldWood =GetMaterial("BoisPourri", new Color(0.18f, 0.12f, 0.08f), 0.2f);
            var bulbGlow = GetMaterial("AmpouleNue", new Color(1f, 0.85f, 0.6f), 0.9f, new Color(6f, 4.5f, 2.6f));

            // Le sol : une immense mare de sang, brillante, qui se perd dans le noir ; caillots plus sombres par-dessus.
            Box("Mare de sang", root, new Vector3(0f, 0f, 0f), new Vector3(16f, 0.005f, 16f), blood, false, null, PrimitiveType.Cylinder);
            var rng = new System.Random(66);
            for (int i = 0; i < 18; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = 0.6f + (float)rng.NextDouble() * 4f, s = 0.3f + (float)rng.NextDouble() * 1.1f;
                Box("Caillot", root, new Vector3(Mathf.Cos(a) * d, 0.006f, Mathf.Sin(a) * d), new Vector3(s, 0.002f, s * (0.5f + (float)rng.NextDouble() * 0.6f)), bloodDark,
                    false, new Vector3(0f, (float)rng.NextDouble() * 180f, 0f), PrimitiveType.Cylinder);
            }
            // Ronds dans le sang, là où tombent les gouttes.
            foreach (var r in new[] { 0.25f, 0.45f, 0.7f })
                Box("Onde", root, new Vector3(0.05f, 0.007f, 0.32f), new Vector3(r, 0.001f, r), bloodDrip, false, null, PrimitiveType.Cylinder);

            // La chaise : vieux bois, face à la caméra.
            var chair = Pivot(root, "Chaise", Vector3.zero, 0f);
            Visual(PrimitiveType.Cube, "Assise", chair, new Vector3(0f, 0.46f, 0f), new Vector3(0.5f, 0.06f, 0.48f), oldWood);
            Visual(PrimitiveType.Cube, "Dossier", chair, new Vector3(0f, 0.95f, -0.22f), new Vector3(0.5f, 0.9f, 0.05f), oldWood);
            foreach (var x in new[] { -0.22f, 0.22f })
            foreach (var z in new[] { -0.21f, 0.21f })
                Visual(PrimitiveType.Cube, "Pied", chair, new Vector3(x, 0.23f, z), new Vector3(0.05f, 0.46f, 0.05f), oldWood);
            Visual(PrimitiveType.Cube, "Coulée sur l'assise", chair, new Vector3(0.05f, 0.4f, 0.24f), new Vector3(0.18f, 0.12f, 0.01f), bloodDrip);

            // Le prisonnier, assis. Le « Corps » se débat ; la « Tête » pivote au niveau du cou.
            var body = Pivot(chair, "Corps", new Vector3(0f, 0.5f, 0f), 0f);
            foreach (var x in new[] { -0.1f, 0.1f })
            {
                Visual(PrimitiveType.Cube, "Cuisse", body, new Vector3(x, 0.06f, 0.17f), new Vector3(0.15f, 0.14f, 0.4f), trousers);
                Visual(PrimitiveType.Cube, "Tibia", chair, new Vector3(x * 1.8f, 0.25f, 0.33f), new Vector3(0.13f, 0.48f, 0.14f), trousers);
                Visual(PrimitiveType.Cube, "Pied nu", chair, new Vector3(x * 1.8f, 0.03f, 0.39f), new Vector3(0.11f, 0.06f, 0.22f), paleSkin);
                // Chevilles attachées aux pieds de la chaise.
                Visual(PrimitiveType.Cylinder, "Corde (cheville)", chair, new Vector3(x * 1.8f, 0.14f, 0.33f), new Vector3(0.18f, 0.025f, 0.18f), rope);
            }
            Visual(PrimitiveType.Capsule, "Buste", body, new Vector3(0f, 0.38f, -0.05f), new Vector3(0.42f, 0.32f, 0.26f), stainedShirt);
            // Chemise trempée de sang (taches sur le devant).
            Visual(PrimitiveType.Sphere, "Tache de sang", body, new Vector3(-0.06f, 0.42f, 0.075f), new Vector3(0.22f, 0.26f, 0.04f), blood);
            Visual(PrimitiveType.Sphere, "Tache de sang", body, new Vector3(0.09f, 0.22f, 0.08f), new Vector3(0.14f, 0.16f, 0.03f), bloodDark);
            Visual(PrimitiveType.Cube, "Coulée", body, new Vector3(0.0f, 0.55f, 0.09f), new Vector3(0.05f, 0.2f, 0.02f), blood);
            // Bras tirés derrière le dossier, poignets liés.
            foreach (var s in new[] { -1f, 1f })
            {
                Visual(PrimitiveType.Cube, "Bras", body, new Vector3(s * 0.25f, 0.4f, -0.15f), new Vector3(0.1f, 0.42f, 0.12f), stainedShirt, new Vector3(-28f, 0f, s * -8f));
                Visual(PrimitiveType.Cube, "Avant-bras", body, new Vector3(s * 0.14f, 0.18f, -0.33f), new Vector3(0.09f, 0.09f, 0.3f), paleSkin, new Vector3(0f, s * 35f, 0f));
            }
            Visual(PrimitiveType.Cylinder, "Corde (poignets)", body, new Vector3(0f, 0.18f, -0.4f), new Vector3(0.16f, 0.04f, 0.16f), rope, new Vector3(0f, 0f, 90f));
            // Corde enroulée autour du buste et du dossier (trois tours).
            foreach (var y in new[] { 0.24f, 0.4f, 0.54f })
                Visual(PrimitiveType.Cylinder, "Corde (buste)", body, new Vector3(0f, y, -0.1f), new Vector3(0.5f, 0.018f, 0.42f), rope);

            Visual(PrimitiveType.Cylinder, "Cou", body, new Vector3(0f, 0.7f, -0.04f), new Vector3(0.1f, 0.06f, 0.1f), paleSkin);
            var head = Pivot(body, "Tête", new Vector3(0f, 0.74f, -0.04f), 0f);
            Visual(PrimitiveType.Sphere, "Crâne", head, new Vector3(0f, 0.13f, 0.02f), new Vector3(0.22f, 0.27f, 0.24f), paleSkin);
            Visual(PrimitiveType.Sphere, "Cheveux collés", head, new Vector3(0f, 0.2f, -0.01f), new Vector3(0.235f, 0.18f, 0.24f), GetMaterial("CheveuxSales", new Color(0.06f, 0.04f, 0.03f), 0.6f));
            Visual(PrimitiveType.Sphere, "Bleu", head, new Vector3(0.07f, 0.16f, 0.1f), new Vector3(0.07f, 0.06f, 0.05f), bruise);
            foreach (var x in new[] { -0.045f, 0.045f })
            {
                // Yeux creux, noirs, et le sang qui en coule.
                Visual(PrimitiveType.Sphere, "Orbite", head, new Vector3(x, 0.15f, 0.118f), new Vector3(0.05f, 0.04f, 0.02f), _eyeBlack);
                Visual(PrimitiveType.Sphere, "Pupille", head, new Vector3(x, 0.15f, 0.128f), Vector3.one * 0.008f, GetMaterial("LueurRouge", Color.red, 0.9f, new Color(4f, 0.1f, 0.05f)));
                Visual(PrimitiveType.Cube, "Larme de sang", head, new Vector3(x * 1.05f, 0.09f, 0.122f), new Vector3(0.01f, 0.1f, 0.01f), blood);
            }
            Visual(PrimitiveType.Cube, "Scotch sur la bouche", head, new Vector3(0f, 0.06f, 0.115f), new Vector3(0.12f, 0.04f, 0.02f), tape, new Vector3(0f, 0f, -6f));
            Visual(PrimitiveType.Cube, "Sang au menton", head, new Vector3(0.02f, 0.02f, 0.11f), new Vector3(0.03f, 0.06f, 0.015f), blood);

            // Gouttes qui tombent du menton et de l'assise, en boucle.
            var drops = new List<Transform>();
            foreach (var p in new[] { new Vector3(0.05f, 1.2f, 0.32f), new Vector3(0.05f, 0.42f, 0.27f), new Vector3(-0.12f, 0.4f, 0.26f) })
                drops.Add(Visual(PrimitiveType.Sphere, "Goutte", root, p, new Vector3(0.018f, 0.04f, 0.018f), bloodDrip).transform);

            // Chaînes rouillées qui descendent du noir : deux jusqu'aux poignets, d'autres pendent tout autour.
            void Chain(Vector3 bottom, float length)
            {
                var c = Pivot(root, "Chaîne", bottom, 0f);
                for (int k = 0; k * 0.085f < length; k++)
                    Visual(PrimitiveType.Capsule, "Maillon", c, new Vector3(0f, k * 0.085f, 0f), new Vector3(0.04f, 0.055f, 0.014f), rust, new Vector3(0f, k % 2 == 0 ? 0f : 90f, 0f));
            }
            Chain(new Vector3(-0.2f, 0.75f, -0.42f), 4f);
            Chain(new Vector3(0.2f, 0.75f, -0.42f), 4f);
            foreach (var p in new[] { new Vector3(-1.6f, 1.3f, -1.4f), new Vector3(1.3f, 0.9f, -2.2f), new Vector3(2.1f, 1.7f, 0.4f), new Vector3(-2.4f, 0.6f, 0.9f), new Vector3(0.6f, 2.0f, -3f) })
            {
                Chain(p, 4f);
                Box("Crochet", root, p + new Vector3(0f, -0.06f, 0f), new Vector3(0.05f, 0.12f, 0.05f), rust, false, new Vector3(0f, 0f, 25f));
            }

            // L'ampoule nue au bout de son fil, juste au-dessus de lui : le seul éclairage, dur, qui grésille.
            Box("Fil", root, new Vector3(0f, 3.6f, 0.15f), new Vector3(0.01f, 1.6f, 0.01f), _black, false);
            Box("Ampoule", root, new Vector3(0f, 2.75f, 0.15f), new Vector3(0.1f, 0.13f, 0.1f), bulbGlow, false, null, PrimitiveType.Sphere);
            var spot = new GameObject("Projecteur (ampoule)").AddComponent<Light>();
            spot.transform.SetParent(root, false);
            spot.transform.localPosition = new Vector3(0f, 2.68f, 0.15f);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.type = LightType.Spot;
            spot.spotAngle = 110f;
            spot.innerSpotAngle = 40f;
            spot.range = 8f;
            spot.intensity = 14f;
            spot.color = new Color(1f, 0.78f, 0.55f);
            spot.shadows = LightShadows.Soft;
            // Contre-jour rouge : la silhouette se découpe sur le noir, le sang luit au loin.
            var rim = new GameObject("Contre-jour rouge").AddComponent<Light>();
            rim.transform.SetParent(root, false);
            rim.transform.localPosition = new Vector3(0f, 1.6f, -2.8f);
            rim.type = LightType.Point;
            rim.range = 7f;
            rim.intensity = 5f;
            rim.color = new Color(1f, 0.05f, 0.03f);
            // Lumière de face, basse et sale : on voit le visage, la chemise, les cordes.
            var key = new GameObject("Lumière de face").AddComponent<Light>();
            key.transform.SetParent(root, false);
            key.transform.localPosition = new Vector3(0.6f, 1.9f, 2.4f);
            key.transform.LookAt(root.TransformPoint(new Vector3(0f, 1.1f, 0f)));
            key.type = LightType.Spot;
            key.spotAngle = 50f;
            key.innerSpotAngle = 20f;
            key.range = 6f;
            key.intensity = 6f;
            key.color = new Color(1f, 0.55f, 0.45f);
            key.shadows = LightShadows.Soft;

            // Caméra : travelling lent depuis l'entrée du noir jusqu'au visage.
            var camStart = Point(root, "Caméra (départ)", BasementSetOrigin + new Vector3(0.25f, 1.55f, 4.4f), 180f);
            var camEnd = Point(root, "Caméra (arrivée)", BasementSetOrigin + new Vector3(0.05f, 1.32f, 1.25f), 180f);
            var camGo = new GameObject("Caméra de la cinématique");
            camGo.transform.SetParent(root, false);
            camGo.transform.SetPositionAndRotation(camStart.position, camStart.rotation);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 25f;
            cam.depth = 50f;
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.volumeLayerMask = (1 << 0) | (1 << 2);
            camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cam.enabled = false;

            var audioGo = new GameObject("Son de la cinématique");
            audioGo.transform.SetParent(root, false);
            var audio = audioGo.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            var cinematic = root.gameObject.AddComponent<BasementCinematic>();
            cinematic.cinematicCamera = cam;
            cinematic.cameraStart = camStart;
            cinematic.cameraEnd = camEnd;
            cinematic.lookTarget = Marker(head, "Regard", new Vector3(0f, 0.12f, 0.05f));
            cinematic.head = head;
            cinematic.body = body;
            cinematic.spotlight = spot;
            cinematic.audioSource = audio;
            cinematic.drops = drops.ToArray();
            cinematic.ambience = HorrorSound("Ambient/Amb_Deep_impacts_stress");
            cinematic.breath = HorrorSound("Misc/Misc_breath");
            cinematic.impact = HorrorSound("Hits/Hit_Dark");
            cinematic.scream = HorrorSound("Misc/Misc_horrific");

            GraphicsQuality.CreateBasementZone(new Bounds(BasementSetOrigin + new Vector3(0f, 2f, 0f), new Vector3(30f, 10f, 30f)));
        }

        /// <summary>Un son du pack « Horror Elements » (null s'il manque : le son généré prend le relais).</summary>
        static AudioClip HorrorSound(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Horror Elements/" + path + ".wav");
    }
}
