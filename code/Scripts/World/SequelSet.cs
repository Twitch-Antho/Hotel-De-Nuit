using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le décor filmé par le disque n° 2 (« FOURGON 2 – 14/11 »), construit à la volée loin de tout (x = 900) :
    /// l'arrière du fourgon de police (deux banquettes, « Valcourt » menotté), la salle d'interrogatoire du commissariat
    /// (où l'on découvre que c'était un comédien sous un masque), une route de montagne sous la neige et, au bout
    /// des traces de pas, le vrai Valcourt qui monte vers un grand hôtel éclairé : l'Hôtel des Cimes.
    /// Visible seulement pendant la lecture (SecurityFootage).
    /// </summary>
    public class SequelSet : MonoBehaviour
    {
        static SequelSet _instance;
        public static bool Exists => _instance != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _instance = null;

        public Transform insideCam, outsideCam, stationCam;
        // Le minutage du disque (secondes), partagé avec SecurityFootage : le storyboard de Claude Design.
        public const float SignalAt = 1f, ZoomAt = 5.5f, Station = 7.8f, Grab = 12.5f, SnapAt = 14.5f, Face = 16.5f, Talk = 19f, Second = 22.5f,
            Road = 25.8f, Turn = 32.5f, SnowAt = 34.5f, Letter = 35.3f, End = 41.5f;

        Transform _doorL, _doorR, _mask, _under, _maskEdge, _limpMask, _limpCloth, _bulbCord, _hat, _hatRest;
        StageKit.Figure _prisoner, _comedian, _agentBack, _walker;
        Light _lamp, _street, _stationLamp, _roadLight;
        readonly List<TextMesh> _letters = new();
        readonly List<Transform> _comedianEyes = new();

        /// <summary>Ce que la caméra vise quand elle zoome.</summary>
        public Vector3 PrisonerFace => _prisoner.head.position;
        public Vector3 ComedianFace => _under.position;
        public Vector3 WalkerChest => _walker.head.position - Vector3.up * 0.22f;
        Renderer _lateWindow;
        readonly List<Transform> _snow = new();

        public static SequelSet Get()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("Décor du disque n° 2 (Hôtel des Cimes)");
            go.transform.position = new Vector3(900f, 0f, 0f);
            _instance = go.AddComponent<SequelSet>();
            _instance.Build();
            go.SetActive(false);
            return _instance;
        }

        public void Show(bool on)
        {
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Build()
        {
            var t = transform;
            var metal = StageKit.Mat("TolerieFourgon", new Color(0.55f, 0.57f, 0.6f), 0.4f);
            var floor = StageKit.Mat("PlancherFourgon", new Color(0.12f, 0.12f, 0.13f), 0.2f);
            var seat = StageKit.Mat("BanquetteFourgon", new Color(0.16f, 0.18f, 0.24f), 0.3f);
            var snow = StageKit.Mat("NeigeCimes", new Color(0.82f, 0.86f, 0.92f), 0.15f);
            var rock = StageKit.Mat("RocheCimes", new Color(0.12f, 0.13f, 0.16f), 0.1f);
            var pine = StageKit.Mat("SapinCimes", new Color(0.04f, 0.09f, 0.07f), 0.1f);
            var steel = StageKit.Mat("MenottesAcier", new Color(0.75f, 0.76f, 0.8f), 0.9f);
            var facade = StageKit.Mat("FacadeCimes", new Color(0.24f, 0.2f, 0.18f), 0.2f);
            var roof = StageKit.Mat("ToitCimes", new Color(0.1f, 0.1f, 0.12f), 0.3f);
            var lit = StageKit.Mat("FenetreAllumeeCimes", new Color(1f, 0.8f, 0.45f), 0.5f, new Color(2.4f, 1.6f, 0.7f));
            var dark = StageKit.Mat("FenetreNoireCimes", new Color(0.03f, 0.03f, 0.05f), 0.8f);

            // --- L'arrière du fourgon : 3,6 × 2 m, portes vers -x ---
            var van = StageKit.Pivot(t, "Arrière du fourgon", new Vector3(0f, 0.6f, 0f));
            StageKit.Part(PrimitiveType.Cube, "Plancher", van, new Vector3(0f, -0.05f, 0f), new Vector3(3.6f, 0.1f, 2f), floor);
            StageKit.Part(PrimitiveType.Cube, "Toit", van, new Vector3(0f, 1.95f, 0f), new Vector3(3.6f, 0.1f, 2f), metal);
            foreach (var z in new[] { -1.02f, 1.02f })
                StageKit.Part(PrimitiveType.Cube, "Paroi", van, new Vector3(0f, 0.95f, z), new Vector3(3.6f, 1.9f, 0.05f), metal);
            StageKit.Part(PrimitiveType.Cube, "Cloison de la cabine", van, new Vector3(1.8f, 0.95f, 0f), new Vector3(0.05f, 1.9f, 2f), metal);
            StageKit.Part(PrimitiveType.Cube, "Grille de la cloison", van, new Vector3(1.77f, 1.45f, 0f), new Vector3(0.02f, 0.3f, 0.6f), floor);
            foreach (var z in new[] { -0.7f, 0.7f })
            {
                StageKit.Part(PrimitiveType.Cube, "Banquette", van, new Vector3(-0.1f, 0.42f, z), new Vector3(2.8f, 0.1f, 0.45f), seat);
                StageKit.Part(PrimitiveType.Cube, "Dossier", van, new Vector3(-0.1f, 0.8f, z * 1.36f), new Vector3(2.8f, 0.6f, 0.06f), seat);
                StageKit.Part(PrimitiveType.Cube, "Pied de banquette", van, new Vector3(-0.1f, 0.2f, z), new Vector3(2.7f, 0.38f, 0.38f), floor);
            }
            _doorL = StageKit.Pivot(van, "Porte arrière gauche", new Vector3(-1.8f, 0f, -1.0f));
            StageKit.Part(PrimitiveType.Cube, "Battant", _doorL, new Vector3(0f, 0.95f, 0.5f), new Vector3(0.05f, 1.9f, 1f), metal);
            _doorR = StageKit.Pivot(van, "Porte arrière droite", new Vector3(-1.8f, 0f, 1.0f));
            StageKit.Part(PrimitiveType.Cube, "Battant", _doorR, new Vector3(0f, 0.95f, -0.5f), new Vector3(0.05f, 1.9f, 1f), metal);
            var lampGo = new GameObject("Plafonnier");
            lampGo.transform.SetParent(van, false);
            lampGo.transform.localPosition = new Vector3(0.3f, 1.8f, 0f);
            _lamp = lampGo.AddComponent<Light>();
            _lamp.type = LightType.Point;
            _lamp.color = new Color(0.85f, 0.9f, 1f);
            _lamp.range = 5f;
            _lamp.intensity = 1.4f;
            // Les lampadaires de la rue qui défilent.
            _street = new GameObject("Lampadaire qui passe").AddComponent<Light>();
            _street.transform.SetParent(van, false);
            _street.type = LightType.Point;
            _street.color = new Color(1f, 0.72f, 0.4f);
            _street.range = 2.6f;

            // Valcourt, assis, menotté, face à la caméra.
            var v = StageKit.Valcourt(van, true);
            v.root.localPosition = new Vector3(-0.3f, -0.36f, 0.68f);
            v.root.localRotation = Quaternion.Euler(0f, 180f, 0f);
            v.legLeft.localRotation = v.legRight.localRotation = Quaternion.Euler(-85f, 0f, 0f);
            _prisoner = v;
            foreach (var e in new[] { v.elbowLeft, v.elbowRight })
                StageKit.Part(PrimitiveType.Cylinder, "Bracelet", e, new Vector3(0f, -0.25f, 0f), new Vector3(0.1f, 0.012f, 0.1f), steel);
            // Le bord du masque, sous la mâchoire : il se décolle d'un centimètre.
            _maskEdge = StageKit.Pivot(v.head, "Bord du masque", new Vector3(0.045f, -0.055f, 0.083f));
            StageKit.Part(PrimitiveType.Cube, "Peau décollée", _maskEdge, new Vector3(0f, -0.025f, 0f), new Vector3(0.075f, 0.055f, 0.006f), StageKit.Mat("PeauValcourt", Color.white), new Vector3(28f, 22f, 0f));
            StageKit.Part(PrimitiveType.Cube, "Dessous du masque", v.head, new Vector3(0.045f, -0.077f, 0.068f), new Vector3(0.07f, 0.05f, 0.012f), StageKit.Mat("DessousDuMasque", new Color(0.03f, 0.02f, 0.02f), 0f), new Vector3(28f, 22f, 0f));

            insideCam = StageKit.Pivot(van, "Caméra arrière", new Vector3(1.6f, 1.78f, -0.85f));
            insideCam.rotation = Quaternion.LookRotation(van.TransformPoint(new Vector3(-1.3f, 0.6f, 0.45f)) - insideCam.position);

            // --- La route de montagne, la neige, les sapins ---
            StageKit.Part(PrimitiveType.Cube, "Neige", t, new Vector3(20f, -0.05f, 0f), new Vector3(220f, 0.1f, 160f), snow);
            StageKit.Part(PrimitiveType.Cube, "Route damée", t, new Vector3(0f, 0.005f, 0f), new Vector3(8f, 0.02f, 160f), StageKit.Mat("RouteCimes", new Color(0.55f, 0.58f, 0.63f), 0.3f));
            var rng = new System.Random(57);
            for (int i = 0; i < 46; i++)
            {
                float x = -8f - (float)rng.NextDouble() * 40f, z = -40f + (float)rng.NextDouble() * 80f;
                if (i % 2 == 0) x = 8f + (float)rng.NextDouble() * 50f;
                if (x > 0f && Mathf.Abs(z) < 9f) z += z < 0 ? -9f : 9f; // garder libre la vue sur l'hôtel
                float h = 4f + (float)rng.NextDouble() * 5f;
                var tree = StageKit.Pivot(t, "Sapin", new Vector3(x, 0f, z));
                StageKit.Part(PrimitiveType.Capsule, "Feuillage", tree, new Vector3(0f, h * 0.5f, 0f), new Vector3(h * 0.35f, h * 0.5f, h * 0.35f), pine);
                StageKit.Part(PrimitiveType.Sphere, "Neige sur le sapin", tree, new Vector3(0f, h * 0.82f, 0f), new Vector3(h * 0.25f, h * 0.15f, h * 0.25f), snow);
            }
            // Montagnes.
            for (int i = 0; i < 7; i++)
            {
                float z = -150f + i * 50f, h = 60f + (i % 3) * 25f;
                StageKit.Part(PrimitiveType.Sphere, "Montagne", t, new Vector3(190f, -10f, z), new Vector3(110f, h * 2f, 90f), rock);
                StageKit.Part(PrimitiveType.Sphere, "Sommet enneigé", t, new Vector3(185f, h * 0.72f, z), new Vector3(50f, h * 0.6f, 40f), snow);
            }

            // --- La colline et l'Hôtel des Cimes ---
            StageKit.Part(PrimitiveType.Sphere, "Colline", t, new Vector3(85f, -14f, 0f), new Vector3(90f, 44f, 110f), snow);
            var hotel = StageKit.Pivot(t, "Hôtel des Cimes", new Vector3(78f, 7f, 0f));
            hotel.localRotation = Quaternion.Euler(0f, 90f, 0f); // façade (côté -z local) vers le fourgon (-x)
            StageKit.Part(PrimitiveType.Cube, "Façade", hotel, new Vector3(0f, 7f, 0f), new Vector3(36f, 14f, 8f), facade);
            StageKit.Part(PrimitiveType.Cube, "Toit", hotel, new Vector3(0f, 14.6f, 0f), new Vector3(37f, 1.2f, 9f), roof);
            foreach (var x in new[] { -17f, 17f })
            {
                StageKit.Part(PrimitiveType.Cylinder, "Tourelle", hotel, new Vector3(x, 9f, -3f), new Vector3(5f, 9f, 5f), facade);
                StageKit.Part(PrimitiveType.Capsule, "Toit de la tourelle", hotel, new Vector3(x, 19f, -3f), new Vector3(5.6f, 3.2f, 5.6f), roof);
            }
            for (int row = 0; row < 3; row++) // au-dessus : le bandeau de l'enseigne
                for (int col = 0; col < 10; col++)
                {
                    bool on = (row * 7 + col * 3) % 5 == 0;
                    var w = StageKit.Part(PrimitiveType.Cube, "Fenêtre", hotel, new Vector3(-14f + col * 3.1f, 2f + row * 3.2f, -4.02f), new Vector3(1.3f, 1.8f, 0.05f), on ? lit : dark);
                    if (row == 2 && col == 5) _lateWindow = w.GetComponent<Renderer>();
                }
            StageKit.Part(PrimitiveType.Cube, "Porte", hotel, new Vector3(0f, 1.5f, -4.05f), new Vector3(3f, 3f, 0.05f), lit);
            // L'enseigne fait partie du bâtiment : un bandeau sombre, et des lettres de néon qui s'allument une à une.
            StageKit.Part(PrimitiveType.Cube, "Bandeau de l'enseigne", hotel, new Vector3(0f, 11.9f, -4.05f), new Vector3(33f, 3.6f, 0.2f), StageKit.Mat("BandeauCimes", new Color(0.03f, 0.03f, 0.04f), 0.4f));
            const string sign = "HÔTEL DES CIMES";
            for (int i = 0; i < sign.Length; i++)
                if (sign[i] != ' ') _letters.Add(StageKit.Text(hotel, sign[i].ToString(), new Vector3((i - (sign.Length - 1) / 2f) * 2.15f, 11.9f, -4.3f), 0f, 0.46f, Color.black));
            var signLight = new GameObject("Néon de l'enseigne").AddComponent<Light>();
            signLight.transform.SetParent(hotel, false);
            signLight.transform.localPosition = new Vector3(0f, 16f, -7f);
            signLight.type = LightType.Point;
            signLight.color = new Color(1f, 0.35f, 0.25f);
            signLight.range = 30f;
            signLight.intensity = 25f;
            var moon = new GameObject("Clair de lune").AddComponent<Light>();
            moon.transform.SetParent(t, false);
            moon.transform.localPosition = new Vector3(30f, 45f, -35f);
            moon.transform.rotation = Quaternion.LookRotation(new Vector3(30f, -45f, 35f));
            moon.type = LightType.Spot;
            moon.spotAngle = 120f;
            moon.range = 160f;
            moon.intensity = 260f;
            moon.color = new Color(0.55f, 0.65f, 0.9f);

            // Des pas dans la neige : de la porte du fourgon, le long du flanc, jusqu'à l'hôtel.
            var steps = StageKit.Mat("TracesDePas", new Color(0.45f, 0.5f, 0.6f), 0.1f);
            var path = new[] { new Vector3(-2.4f, 0f, 0.3f), new Vector3(-2.2f, 0f, 1.7f), new Vector3(3.2f, 0f, 1.7f), new Vector3(40f, 0f, 0.6f) };
            for (int seg = 0; seg < path.Length - 1; seg++)
            {
                float len = Vector3.Distance(path[seg], path[seg + 1]);
                var dir = (path[seg + 1] - path[seg]).normalized;
                var side = Vector3.Cross(Vector3.up, dir);
                for (float d = 0f; d < len; d += 0.65f)
                {
                    int n = Mathf.RoundToInt(d / 0.65f);
                    var p = path[seg] + dir * d + side * (n % 2 == 0 ? 0.14f : -0.14f) + Vector3.up * 0.012f;
                    StageKit.Part(PrimitiveType.Cube, "Trace de pas", t, p, new Vector3(0.12f, 0.01f, 0.28f), steps, new Vector3(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f));
                }
            }

            outsideCam = StageKit.Pivot(t, "Caméra de route", new Vector3(3.3f, 2.3f, 0.2f));
            outsideCam.rotation = Quaternion.LookRotation(t.TransformPoint(new Vector3(60f, 7.2f, 5.5f)) - outsideCam.position);

            // Flocons.
            var flake = StageKit.Mat("Flocon", Color.white, 0.1f, new Color(0.4f, 0.4f, 0.45f));
            for (int i = 0; i < 160; i++)
            {
                var p = new Vector3(-8f + (float)rng.NextDouble() * 22f, (float)rng.NextDouble() * 7f, -7f + (float)rng.NextDouble() * 14f);
                _snow.Add(StageKit.Part(PrimitiveType.Sphere, "Flocon", t, p, Vector3.one * 0.035f, flake).transform);
            }

            BuildStation(t);
            BuildWalker(t);
        }

        // --- Le commissariat : salle d'interrogatoire, loin de la neige (z + 120) ---
        void BuildStation(Transform t)
        {
            var room = StageKit.Pivot(t, "Commissariat (salle d'interrogatoire)", new Vector3(-30f, 0f, 120f));
            var wall = StageKit.Mat("MurCommissariat", new Color(0.36f, 0.4f, 0.37f), 0.25f);
            var tile = StageKit.Mat("SolCommissariat", new Color(0.16f, 0.16f, 0.17f), 0.35f);
            var wood = StageKit.Mat("TableCommissariat", new Color(0.3f, 0.22f, 0.15f), 0.3f);
            var steelChair = StageKit.Mat("ChaiseCommissariat", new Color(0.35f, 0.36f, 0.38f), 0.6f);
            var glass = StageKit.Mat("MiroirSansTain", new Color(0.04f, 0.05f, 0.06f), 0.95f);
            StageKit.Part(PrimitiveType.Cube, "Sol", room, new Vector3(0f, -0.05f, 0f), new Vector3(6f, 0.1f, 5f), tile);
            StageKit.Part(PrimitiveType.Cube, "Plafond", room, new Vector3(0f, 2.85f, 0f), new Vector3(6f, 0.1f, 5f), wall);
            StageKit.Part(PrimitiveType.Cube, "Mur du fond", room, new Vector3(0f, 1.4f, -2.5f), new Vector3(6f, 2.8f, 0.1f), wall);
            StageKit.Part(PrimitiveType.Cube, "Mur de la porte", room, new Vector3(0f, 1.4f, 2.5f), new Vector3(6f, 2.8f, 0.1f), wall);
            StageKit.Part(PrimitiveType.Cube, "Mur gauche", room, new Vector3(-3f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 5f), wall);
            StageKit.Part(PrimitiveType.Cube, "Mur droit", room, new Vector3(3f, 1.4f, 0f), new Vector3(0.1f, 2.8f, 5f), wall);
            StageKit.Part(PrimitiveType.Cube, "Miroir sans tain", room, new Vector3(-2.94f, 1.5f, -0.3f), new Vector3(0.02f, 1f, 2.2f), glass);
            StageKit.Part(PrimitiveType.Cube, "Porte", room, new Vector3(-1.6f, 1.05f, 2.44f), new Vector3(1f, 2.1f, 0.04f), StageKit.Mat("PorteCommissariat", new Color(0.2f, 0.24f, 0.3f), 0.4f));
            StageKit.Part(PrimitiveType.Cube, "Table", room, new Vector3(0f, 0.76f, 0.15f), new Vector3(1.5f, 0.06f, 0.85f), wood);
            foreach (var x in new[] { -0.68f, 0.68f })
                foreach (var z in new[] { -0.2f, 0.5f })
                    StageKit.Part(PrimitiveType.Cube, "Pied de table", room, new Vector3(x, 0.37f, z), new Vector3(0.05f, 0.74f, 0.05f), steelChair);
            StageKit.Part(PrimitiveType.Cube, "Chaise (assise)", room, new Vector3(0f, 0.46f, -0.62f), new Vector3(0.45f, 0.05f, 0.45f), steelChair);
            StageKit.Part(PrimitiveType.Cube, "Chaise (dossier)", room, new Vector3(0f, 0.75f, -0.86f), new Vector3(0.45f, 0.55f, 0.04f), steelChair);
            StageKit.Part(PrimitiveType.Cube, "Dossier de l'affaire", room, new Vector3(0.35f, 0.8f, 0.3f), new Vector3(0.3f, 0.02f, 0.22f), StageKit.Mat("ChemiseCartonnee", new Color(0.75f, 0.62f, 0.38f), 0.2f), new Vector3(0f, 12f, 0f));
            // L'ampoule nue, au bout de son fil : elle balance, et les ombres avec elle.
            _bulbCord = StageKit.Pivot(room, "Fil de l'ampoule", new Vector3(0.1f, 2.8f, 0.25f));
            StageKit.Part(PrimitiveType.Cylinder, "Fil", _bulbCord, new Vector3(0f, -0.2f, 0f), new Vector3(0.012f, 0.2f, 0.012f), steelChair);
            var globe = StageKit.Part(PrimitiveType.Sphere, "Ampoule nue", _bulbCord, new Vector3(0f, -0.45f, 0f), Vector3.one * 0.08f, StageKit.Mat("AmpouleNue", Color.white, 0.5f, new Color(4f, 3.6f, 2.8f)));
            globe.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lampGo = new GameObject("Lampe de la salle");
            lampGo.transform.SetParent(_bulbCord, false);
            lampGo.transform.localPosition = new Vector3(0f, -0.48f, 0f);
            _stationLamp = lampGo.AddComponent<Light>();
            _stationLamp.type = LightType.Point;
            _stationLamp.color = new Color(1f, 0.93f, 0.8f);
            _stationLamp.range = 7f;
            _stationLamp.intensity = 5f;
            _stationLamp.shadows = LightShadows.Soft;
            // Un contre-jour froid, derrière eux, pour les détacher du mur.
            var rim = new GameObject("Contre-jour").AddComponent<Light>();
            rim.transform.SetParent(room, false);
            rim.transform.localPosition = new Vector3(-1.6f, 2.2f, -2.1f);
            rim.type = LightType.Point;
            rim.color = new Color(0.7f, 0.8f, 1f);
            rim.range = 4f;
            rim.intensity = 3f;

            // Le « Valcourt » assis, menotté. Sa tête est un masque : dessous, le vrai visage d'un inconnu.
            var fake = StageKit.Valcourt(room, true);
            fake.root.localPosition = new Vector3(0f, -0.31f, -0.62f);
            fake.legLeft.localRotation = fake.legRight.localRotation = Quaternion.Euler(-85f, 0f, 0f);
            _comedian = fake;
            _mask = fake.head;
            var under = StageKit.Pivot(_mask.parent, "Vrai visage (le comédien)", _mask.localPosition);
            _under = under;
            var skin = StageKit.Mat("PeauComedien", new Color(0.86f, 0.7f, 0.58f), 0.3f);
            var hair = StageKit.Mat("CheveuxComedien", new Color(0.12f, 0.08f, 0.05f), 0.25f);
            var eye = StageKit.Mat("YeuxComedien", new Color(0.05f, 0.05f, 0.06f), 0.6f);
            StageKit.Part(PrimitiveType.Sphere, "Visage", under, Vector3.zero, new Vector3(0.185f, 0.22f, 0.195f), skin);
            StageKit.Part(PrimitiveType.Sphere, "Cheveux bruns", under, new Vector3(0f, 0.06f, -0.025f), new Vector3(0.19f, 0.12f, 0.19f), hair);
            StageKit.Part(PrimitiveType.Cube, "Nez", under, new Vector3(0f, -0.008f, 0.099f), new Vector3(0.022f, 0.045f, 0.03f), skin, new Vector3(-14f, 0f, 0f));
            foreach (var x in new[] { -0.042f, 0.042f })
            {
                StageKit.Part(PrimitiveType.Cube, "Sourcil levé", under, new Vector3(x, 0.056f, 0.088f), new Vector3(0.045f, 0.01f, 0.014f), hair, new Vector3(0f, 0f, x > 0f ? -12f : 12f));
                var ball = StageKit.Pivot(under, "Œil du comédien", new Vector3(x, 0.02f, 0.086f));
                StageKit.Part(PrimitiveType.Sphere, "Œil écarquillé", ball, Vector3.zero, Vector3.one * 0.032f, StageKit.Mat("BlancDesYeux", new Color(0.95f, 0.95f, 0.92f), 0.5f));
                StageKit.Part(PrimitiveType.Sphere, "Pupille", ball, new Vector3(0f, 0f, 0.012f), Vector3.one * 0.014f, eye);
                _comedianEyes.Add(ball);
            }
            StageKit.Part(PrimitiveType.Sphere, "Bouche ouverte", under, new Vector3(0f, -0.058f, 0.086f), new Vector3(0.036f, 0.034f, 0.016f), eye);

            // L'agent derrière lui (qui tire le masque) et celui de la porte.
            _agentBack = StageKit.Policeman(room, 0);
            // Le masque, une fois arraché : mou, plié, il pend au bout de son bras. Les trous des yeux sont vides.
            _limpMask = StageKit.Pivot(room, "Masque arraché", Vector3.zero);
            _limpCloth = StageKit.Pivot(_limpMask, "Caoutchouc", Vector3.zero);
            var rubber = StageKit.Mat("PeauValcourt", Color.white);
            var hole = StageKit.Mat("TrouDuMasque", new Color(0.004f, 0.004f, 0.004f), 0f);
            StageKit.Part(PrimitiveType.Sphere, "Cheveux blancs (aplatis)", _limpCloth, new Vector3(0f, -0.05f, -0.005f), new Vector3(0.16f, 0.12f, 0.05f), StageKit.Mat("CheveuxBlancsValcourt", Color.white));
            StageKit.Part(PrimitiveType.Sphere, "Peau (aplatie)", _limpCloth, new Vector3(0f, -0.15f, 0.004f), new Vector3(0.17f, 0.22f, 0.036f), rubber);
            StageKit.Part(PrimitiveType.Sphere, "Cou (plié)", _limpCloth, new Vector3(0.02f, -0.27f, 0f), new Vector3(0.13f, 0.1f, 0.03f), rubber, new Vector3(0f, 0f, 24f));
            foreach (var x in new[] { -0.036f, 0.036f })
                StageKit.Part(PrimitiveType.Sphere, "Trou de l'œil", _limpCloth, new Vector3(x, -0.13f, 0.02f), new Vector3(0.036f, 0.028f, 0.016f), hole);
            StageKit.Part(PrimitiveType.Sphere, "Trou de la bouche", _limpCloth, new Vector3(0.004f, -0.215f, 0.016f), new Vector3(0.055f, 0.02f, 0.016f), hole, new Vector3(0f, 0f, 9f));
            _limpMask.gameObject.SetActive(false);
            var door = StageKit.Policeman(room, 1);
            door.root.localPosition = new Vector3(-1.9f, 0f, 1.7f);
            door.root.localRotation = Quaternion.Euler(0f, 135f, 0f);
            door.armLeft.localRotation = Quaternion.Euler(-30f, 0f, 30f);
            door.armRight.localRotation = Quaternion.Euler(-30f, 0f, -30f);

            door.elbowLeft.localRotation = door.elbowRight.localRotation = Quaternion.Euler(-70f, 0f, 0f);
            stationCam = StageKit.Pivot(room, "Caméra de la salle", new Vector3(1.55f, 2.3f, 1.35f));
            stationCam.rotation = Quaternion.LookRotation(room.TransformPoint(new Vector3(-0.05f, 1.3f, -0.7f)) - stationCam.position);
        }

        // --- Le vrai Valcourt, qui monte vers l'Hôtel des Cimes en suivant les traces ---
        void BuildWalker(Transform t)
        {
            _walker = StageKit.Valcourt(t, false);
            var cloth = StageKit.Mat("ManteauValcourt", new Color(0.045f, 0.045f, 0.05f), 0.15f);
            StageKit.Part(PrimitiveType.Capsule, "Long manteau", _walker.root, new Vector3(0f, 0.84f, -0.01f), new Vector3(0.46f, 0.44f, 0.36f), cloth);
            _hatRest = StageKit.Pivot(_walker.head, "Place du chapeau", new Vector3(0f, 0.095f, -0.01f));
            _hat = StageKit.Pivot(t, "Chapeau", Vector3.zero);
            StageKit.Part(PrimitiveType.Cylinder, "Bord", _hat, Vector3.zero, new Vector3(0.34f, 0.008f, 0.36f), cloth);
            StageKit.Part(PrimitiveType.Cylinder, "Calotte", _hat, new Vector3(0f, 0.085f, 0f), new Vector3(0.21f, 0.085f, 0.22f), cloth);
            StageKit.Part(PrimitiveType.Cylinder, "Ruban", _hat, new Vector3(0f, 0.025f, 0f), new Vector3(0.217f, 0.018f, 0.227f), StageKit.Mat("RubanChapeau", new Color(0.3f, 0.05f, 0.05f), 0.4f));
            _walker.root.localPosition = new Vector3(22f, 0f, 0.9f);
            _walker.root.localRotation = Quaternion.Euler(0f, 90f, 0f);
            // La lanterne du chemin, sous laquelle il s'arrête.
            var post = StageKit.Mat("LanterneCimes", new Color(0.08f, 0.08f, 0.09f), 0.5f);
            StageKit.Part(PrimitiveType.Cylinder, "Poteau de la lanterne", t, new Vector3(13.2f, 1.4f, 3.1f), new Vector3(0.08f, 1.4f, 0.08f), post);
            StageKit.Part(PrimitiveType.Cube, "Lanterne", t, new Vector3(13.2f, 2.9f, 3.1f), new Vector3(0.25f, 0.35f, 0.25f), StageKit.Mat("VerreLanterneCimes", new Color(1f, 0.85f, 0.55f), 0.5f, new Color(2.2f, 1.6f, 0.8f)));
            var lantern = new GameObject("Lumière de la lanterne").AddComponent<Light>();
            lantern.transform.SetParent(t, false);
            lantern.transform.localPosition = new Vector3(13f, 2.7f, 2.8f);
            lantern.type = LightType.Point;
            lantern.color = new Color(1f, 0.82f, 0.55f);
            lantern.range = 9f;
            lantern.intensity = 9f;
            // Le projecteur de la caméra de route : de côté, pour que le visage ait des ombres.
            _roadLight = new GameObject("Projecteur de la caméra de route").AddComponent<Light>();
            _roadLight.transform.SetParent(t, false);
            _roadLight.transform.localPosition = new Vector3(5.5f, 3.2f, -2.2f);
            _roadLight.type = LightType.Point;
            _roadLight.color = new Color(0.8f, 0.88f, 1f);
            _roadLight.range = 12f;
            _roadLight.intensity = 9f;
        }

        static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>
        /// Tout le disque : le fourgon qui roule (il lève les yeux, puis recolle le bord de son visage), le commissariat
        /// (l'agent tourne autour de la table et arrache le masque : dessous, un comédien terrifié), puis la route du col
        /// où le vrai Valcourt monte vers l'Hôtel des Cimes, se retourne et soulève son chapeau.
        /// </summary>
        public void Animate(float t)
        {
            if (t < Station) AnimateVan(t);
            else if (t < Road) AnimateStation(t);
            else AnimateRoad(t);
        }

        void AnimateVan(float t)
        {
            _doorL.localRotation = _doorR.localRotation = Quaternion.identity;
            float pass = Mathf.Repeat(t, 1.2f) / 1.2f;
            _street.transform.localPosition = new Vector3(Mathf.Lerp(2.4f, -2.4f, pass), 1.5f, -0.35f);
            _street.intensity = 5.5f * Mathf.Sin(pass * Mathf.PI);
            _lamp.intensity = 1.5f * (Mathf.PerlinNoise(t * 5f, 3f) > 0.3f ? 1f : 0.75f);

            // Tête basse ; il la relève lentement vers nous ; puis il passe la main sous sa mâchoire.
            var v = _prisoner;
            float up = Ease(4.1f, 5.3f, t), down = Ease(6.9f, 7.5f, t) * 0.5f;
            var sway = new Vector3(26f + Mathf.Sin(t * 5.2f) * 1.6f, Mathf.Sin(t * 1.7f) * 3f, Mathf.Sin(t * 2.3f) * 2f);
            StageKit.Look(v, insideCam.position, up * 0.92f - down * 0.3f, sway);
            float hand = Ease(5.5f, 5.95f, t) * (1f - Ease(7f, 7.6f, t));
            float press = Ease(6.45f, 6.8f, t);
            var torso = v.head.parent;
            foreach (bool right in new[] { false, true })
            {
                float side = right ? 0.045f : -0.045f;
                var lap = torso.TransformPoint(new Vector3(side, -0.16f + Mathf.Sin(t * 5.2f) * 0.006f, 0.32f));
                var chin = v.head.TransformPoint(new Vector3(side + 0.1f, -0.17f + press * 0.03f, 0.13f));
                StageKit.Reach(v, right, Vector3.Lerp(lap, chin, hand));
            }
            // Le bord du masque se soulève d'un centimètre... et il le recolle.
            float lift = Ease(5.9f, 6.3f, t) * (1f - press);
            _maskEdge.localRotation = Quaternion.Euler(-62f * lift, 0f, 0f);
            StageKit.Blink(v, t, 0.6f);
        }

        void AnimateStation(float t)
        {
            // L'ampoule balance.
            float swing = Mathf.Lerp(1f, 0.55f, (t - Station) / 16f);
            _bulbCord.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.6f + 1f) * 9f * swing, 0f, Mathf.Sin(t * 2.6f) * 22f * swing);
            _stationLamp.intensity = 5f * (Mathf.PerlinNoise(t * 7f, 1f) > 0.24f ? 1f : 0.55f);

            // L'agent tourne autour de la table, s'arrête derrière lui ; après, il fait un pas de côté.
            var a = _agentBack;
            var path = new[] { new Vector3(-1.15f, 0f, 0.9f), new Vector3(-1.25f, 0f, -0.75f), new Vector3(0.02f, 0f, -1.12f) };
            float d = Mathf.Max(0f, t - Station) * 0.82f, first = Vector3.Distance(path[0], path[1]), second = Vector3.Distance(path[1], path[2]);
            bool walking = d < first + second;
            var at = d < first ? Vector3.Lerp(path[0], path[1], d / first) : Vector3.Lerp(path[1], path[2], (d - first) / second);
            float along = Mathf.Atan2(path[2].x - path[1].x, path[2].z - path[1].z) * Mathf.Rad2Deg; // ~106°
            float yaw = d < first ? 184f : Mathf.Lerp(184f, along, Mathf.Clamp01((d - first) / 0.35f));
            yaw = Mathf.Lerp(yaw, 0f, Ease(first + second - 0.45f, first + second + 0.15f, d));
            float aside = Ease(SnapAt + 0.4f, SnapAt + 1.5f, t);
            a.root.localPosition = at + new Vector3(0.62f, 0f, 0.02f) * aside;
            a.root.localRotation = Quaternion.Euler(0f, yaw - 8f * aside, 0f);
            StageKit.Walk(a, d * 5.2f, walking || (aside > 0.02f && aside < 0.98f));
            a.elbowLeft.localRotation = a.elbowRight.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            a.head.localRotation = Quaternion.identity;

            // Le prisonnier suit l'agent des yeux, puis se crispe.
            var c = _comedian;
            StageKit.Blink(c, t, 1.1f);
            var torso = c.head.parent;

            // L'arrachage en trois temps : il attrape, le caoutchouc s'étire, il claque — puis le masque pend, mou.
            float grab = Ease(Grab, Grab + 0.8f, t), pull = Ease(Grab + 0.9f, SnapAt, t);
            bool off = t >= SnapAt;
            if (!off)
            {
                StageKit.Look(c, a.head.position, 0.45f * (1f - Ease(Station + 1.6f, Station + 2.6f, t)), new Vector3(16f * (1f - grab), 0f, 0f));
                _mask.localScale = new Vector3(1f - 0.12f * pull, 1f + 0.22f * pull, 1f + 0.5f * pull);
                _mask.localPosition = new Vector3(0f, 0.5f + 0.05f * pull, -0.1f * pull);
                if (pull > 0f) _mask.localRotation = Quaternion.Euler(-22f * pull + Mathf.Sin(t * 30f) * 1.5f * pull, 0f, 0f);
                foreach (bool right in new[] { false, true })
                    StageKit.Reach(a, right, _mask.TransformPoint(new Vector3(right ? 0.1f : -0.1f, -0.02f, 0.03f)), grab);
            }
            _mask.gameObject.SetActive(!off);
            _under.gameObject.SetActive(off || pull > 0.5f);
            _limpMask.gameObject.SetActive(off);
            if (off)
            {
                float u = t - SnapAt;
                // Le bras redescend le long du corps, loin des têtes.
                var high = a.root.TransformPoint(new Vector3(0.3f, 1.5f, 0.3f));
                var low = a.root.TransformPoint(new Vector3(0.4f, 0.98f, 0.2f));
                StageKit.Reach(a, true, Vector3.Lerp(high, low, Ease(0f, 0.8f, u)));
                var hand = a.elbowRight.TransformPoint(new Vector3(0f, -0.36f, 0f));
                _limpMask.position = hand;
                var toCam = stationCam.position - hand;
                toCam.y = 0f;
                _limpMask.rotation = Quaternion.LookRotation(toCam) * Quaternion.Euler(0f, 18f, Mathf.Sin(u * 7f) * 26f * Mathf.Exp(-u * 1.1f));
                float flop = Mathf.Exp(-u * 3f);
                _limpCloth.localScale = new Vector3(1f - 0.15f * flop, 1f + 0.4f * flop * Mathf.Cos(u * 14f), 1f);
                // Il regarde le masque... le comédien... et, sur la deuxième phrase, la caméra.
                var what = Vector3.Lerp(_limpMask.position, _under.position, Ease(Face - 0.5f, Face + 0.2f, t));
                StageKit.Look(a, Vector3.Lerp(what, stationCam.position, Ease(Second + 0.2f, Second + 1.5f, t)), 0.95f);
                StageKit.Blink(a, t, 0.3f);
            }

            // Démasqué : les mains levées, il cligne des yeux, nous regarde, puis parle à l'agent.
            float scare = off ? Ease(SnapAt + 0.1f, SnapAt + 0.7f, t) : 0f;
            foreach (bool right in new[] { false, true })
            {
                float side = right ? 1f : -1f;
                var lap = torso.TransformPoint(new Vector3(side * 0.045f, -0.16f, 0.32f));
                var raised = torso.TransformPoint(new Vector3(side * 0.2f, 0.36f + Mathf.Sin(t * 11f + side) * 0.008f, 0.24f));
                StageKit.Reach(c, right, Vector3.Lerp(lap, raised, scare));
            }
            var us = torso.InverseTransformPoint(stationCam.position) - _under.localPosition;
            float yawUs = Mathf.Atan2(us.x, us.z) * Mathf.Rad2Deg, pitchUs = -Mathf.Atan2(us.y, new Vector2(us.x, us.z).magnitude) * Mathf.Rad2Deg;
            float aloof = Ease(Talk - 0.1f, Talk + 0.5f, t); // il se tourne un peu plus, vers l'agent à sa droite
            _under.localRotation = Quaternion.Euler(pitchUs * scare * (1f - 0.4f * aloof), (yawUs + 18f * aloof) * scare + Mathf.Sin(t * 13f) * 1.6f * scare, 0f);
            float blink = Mathf.Repeat(t, 1.3f) < 0.15f ? 0.1f : 1f;
            foreach (var e in _comedianEyes) e.localScale = new Vector3(1f, blink, 1f);
        }

        void AnimateRoad(float t)
        {
            // Il monte en suivant les traces, s'arrête sous la lanterne, se retourne et soulève son chapeau.
            float walk = Mathf.Clamp01((t - Road) / (Turn - 0.7f - Road));
            var w = _walker;
            float x = Mathf.Lerp(6.6f, 11.4f, walk);
            w.root.localPosition = new Vector3(x, 0f, 1.5f);
            StageKit.Walk(w, x * 4.6f, walk < 1f);
            w.elbowLeft.localRotation = w.elbowRight.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            float head = Ease(Turn - 0.35f, Turn + 0.25f, t), turn = Ease(Turn - 0.1f, Turn + 0.8f, t);
            var toCam = outsideCam.localPosition - w.root.localPosition;
            float facing = Mathf.Atan2(toCam.x, toCam.z) * Mathf.Rad2Deg; // vers nous (entre 90° et 270°, par la droite)
            if (facing < 90f) facing += 360f;
            w.root.localRotation = Quaternion.Euler(0f, Mathf.Lerp(90f, facing, turn), 0f);
            // La tête d'abord, le corps ensuite. Lui ne cligne jamais des yeux.
            if (turn > 0.4f) StageKit.Look(w, outsideCam.position, 1f);
            else w.head.localRotation = Quaternion.Euler(0f, 75f * head, 0f);
            float take = Ease(Turn + 0.5f, Turn + 1f, t), tip = Ease(Turn + 1f, Turn + 1.5f, t);
            _hat.SetPositionAndRotation(_hatRest.position + w.root.up * (0.16f * tip) + w.root.right * (0.05f * tip), _hatRest.rotation * Quaternion.Euler(-18f * tip, 0f, -14f * tip));
            if (take > 0f) StageKit.Reach(w, true, _hat.TransformPoint(new Vector3(0.15f, 0f, 0.06f)), take);

            // Les lettres de l'enseigne, une par une.
            for (int i = 0; i < _letters.Count; i++)
            {
                float u = t - LetterOn(i);
                bool on = u > 0f && !(u < 0.25f && Mathf.Repeat(u * 22f, 1f) < 0.4f);
                _letters[i].color = on ? new Color(1f, 0.42f, 0.32f) : new Color(0.09f, 0.07f, 0.07f);
            }
            if (_lateWindow != null && t > Turn - 1f) _lateWindow.sharedMaterial = StageKit.Mat("FenetreAllumeeCimes", Color.white);
            float gust = t > Turn ? 0.35f : 1f, dt = Time.deltaTime; // le vent tombe d'un coup
            foreach (var f in _snow)
            {
                var p = f.localPosition;
                p.y -= dt * 1.1f;
                p.x += dt * 0.6f * gust;
                p.z -= dt * 1.1f * gust;
                if (p.y < 0f) p.y += 7f;
                if (p.x > 14f) p.x -= 22f;
                if (p.z < -7f) p.z += 14f;
                f.localPosition = p;
            }
        }

        /// <summary>Moment où la lettre numéro i s'allume.</summary>
        public static float LetterOn(int i) => Road + 1.2f + i * 0.28f;
        public const int LetterCount = 13;
    }
}
