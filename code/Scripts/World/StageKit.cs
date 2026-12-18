using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Petits décors construits à la volée pour les cinématiques de la fin (Level 10) : le fourgon de police,
    /// Edmond Valcourt démasqué (le « fantôme »), des agents de police. Rien n'est enregistré dans la scène.
    /// </summary>
    public static class StageKit
    {
        static readonly Dictionary<string, Material> Mats = new();
        static Font _font;
        static Material _textMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Mats.Clear(); _textMat = null; }

        public static Material Mat(string name, Color color, float smooth = 0.3f, Color? emission = null)
        {
            if (Mats.TryGetValue(name, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            Mats[name] = m;
            return m;
        }

        public static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 size, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        public static Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        public static TextMesh Text(Transform parent, string text, Vector3 pos, float yaw, float size, Color color)
        {
            if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Texte « " + text + " »");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = _font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            if (_textMat == null)
            {
                // Le shader du projet qui respecte la profondeur (le texte ne se voit pas à travers la carrosserie).
                var shader = Shader.Find("HotelDeNuit/Texte3D");
                _textMat = shader != null ? new Material(shader) { mainTexture = _font.material.mainTexture } : _font.material;
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = _textMat;
            return tm;
        }

        // ------------------------------------------------------------------
        // Le fourgon de police (5 m, de profil le long de +x ; portes arrière vers -x)
        // ------------------------------------------------------------------

        public class Van
        {
            public Transform root, doorLeft, doorRight;
            public Transform frontDoorLeft, frontDoorRight;
            public Light[] beacons;
            public Renderer[] beaconBulbs;
            public Transform[] wheels;
        }

        public static Van PoliceVan(Transform parent)
            // Portières avant articulées.
van.frontDoorLeft = Pivot(
    root,
    "Portière avant gauche",
    new Vector3(1.95f, 0f, -1.02f)
);

Part(
    PrimitiveType.Cube,
    "Panneau portière avant gauche",
    van.frontDoorLeft,
    new Vector3(0f, 1.15f, 0f),
    new Vector3(0.85f, 1.35f, 0.08f),
    white
);

van.frontDoorRight = Pivot(
    root,
    "Portière avant droite",
    new Vector3(1.95f, 0f, 1.02f)
);

Part(
    PrimitiveType.Cube,
    "Panneau portière avant droite",
    van.frontDoorRight,
    new Vector3(0f, 1.15f, 0f),
    new Vector3(0.85f, 1.35f, 0.08f),
    white
);
        {
            var van = new Van();
            var root = new GameObject("Fourgon de police").transform;
            root.SetParent(parent, false);
            van.root = root;
            var white = Mat("FourgonBlanc", new Color(0.86f, 0.87f, 0.88f), 0.55f);
            var blue = Mat("FourgonBleu", new Color(0.08f, 0.14f, 0.42f), 0.5f);
            var glass = Mat("FourgonVitre", new Color(0.05f, 0.07f, 0.1f), 0.9f);
            var black = Mat("FourgonPneu", new Color(0.03f, 0.03f, 0.03f), 0.2f);
            var chrome = Mat("FourgonChrome", new Color(0.7f, 0.72f, 0.75f), 0.85f);
            var headlight = Mat("FourgonPhare", new Color(1f, 0.95f, 0.8f), 0.9f, new Color(3f, 2.8f, 2.2f));
            var rear = Mat("FourgonFeuArriere", new Color(0.6f, 0.05f, 0.05f), 0.6f, new Color(1.6f, 0.1f, 0.05f));
            // Caisse creuse (ouverte à l'arrière, derrière les deux portes).
            Part(PrimitiveType.Cube, "Caisse (plancher)", root, new Vector3(-0.4f, 0.45f, 0f), new Vector3(3.6f, 0.1f, 2.1f), white);
            Part(PrimitiveType.Cube, "Caisse (toit)", root, new Vector3(-0.4f, 2.45f, 0f), new Vector3(3.6f, 0.1f, 2.1f), white);
            foreach (var z in new[] { -1f, 1f })
                Part(PrimitiveType.Cube, "Caisse (flanc)", root, new Vector3(-0.4f, 1.45f, z), new Vector3(3.6f, 2.1f, 0.1f), white);
            Part(PrimitiveType.Cube, "Caisse (cloison)", root, new Vector3(1.35f, 1.45f, 0f), new Vector3(0.1f, 2.1f, 2.1f), white);
            Part(PrimitiveType.Cube, "Cabine", root, new Vector3(1.9f, 1.2f, 0f), new Vector3(1.2f, 1.6f, 2.0f), white);
            Part(PrimitiveType.Cube, "Capot", root, new Vector3(2.65f, 0.85f, 0f), new Vector3(0.5f, 0.9f, 1.95f), white);
            Part(PrimitiveType.Cube, "Pare-brise", root, new Vector3(2.47f, 1.55f, 0f), new Vector3(0.05f, 0.62f, 1.8f), glass, new Vector3(0f, 0f, -18f));
            foreach (var z in new[] { -1.01f, 1.01f })
            {
                Part(PrimitiveType.Cube, "Vitre de portière", root, new Vector3(1.95f, 1.6f, z), new Vector3(0.8f, 0.5f, 0.03f), glass);
                Part(PrimitiveType.Cube, "Bande bleue", root, new Vector3(0.3f, 1.05f, z * 1.06f), new Vector3(5f, 0.32f, 0.02f), blue);
                var label = Text(root, "POLICE", new Vector3(-0.4f, 1.75f, z * 1.08f), z > 0 ? 180f : 0f, 0.07f, new Color(0.08f, 0.14f, 0.42f));
                label.transform.localScale = Vector3.one;
            }
            // Détails : passages de roue, bas de caisse, rétroviseurs, calandre, vitres des portes arrière, numéro.
            foreach (var x in new[] { -1.4f, 1.9f })
                foreach (var z in new[] { -1.02f, 1.02f })
                    Part(PrimitiveType.Cylinder, "Passage de roue", root, new Vector3(x, 0.5f, z), new Vector3(0.95f, 0.02f, 0.95f), black, new Vector3(90f, 0f, 0f));
            Part(PrimitiveType.Cube, "Bas de caisse", root, new Vector3(0.3f, 0.42f, 0f), new Vector3(5.05f, 0.14f, 2.08f), Mat("FourgonGris", new Color(0.25f, 0.26f, 0.28f), 0.4f));
            foreach (var z in new[] { -1.12f, 1.12f })
                Part(PrimitiveType.Cube, "Rétroviseur", root, new Vector3(2.35f, 1.55f, z), new Vector3(0.06f, 0.22f, 0.14f), black);
            Part(PrimitiveType.Cube, "Calandre", root, new Vector3(2.91f, 0.62f, 0f), new Vector3(0.03f, 0.18f, 1.1f), black);
            Text(root, "17", new Vector3(-0.4f, 2.53f, 0f), 0f, 0.09f, new Color(0.08f, 0.14f, 0.42f)).transform.localRotation = Quaternion.Euler(90f, 90f, 0f);
            Part(PrimitiveType.Cube, "Pare-chocs avant", root, new Vector3(2.93f, 0.45f, 0f), new Vector3(0.12f, 0.22f, 2.05f), chrome);
            Part(PrimitiveType.Cube, "Pare-chocs arrière", root, new Vector3(-2.25f, 0.45f, 0f), new Vector3(0.12f, 0.22f, 2.05f), chrome);
            foreach (var z in new[] { -0.75f, 0.75f })
            {
                Part(PrimitiveType.Cube, "Phare", root, new Vector3(2.91f, 0.82f, z), new Vector3(0.04f, 0.2f, 0.3f), headlight);
                Part(PrimitiveType.Cube, "Feu arrière", root, new Vector3(-2.23f, 0.85f, z * 1.2f), new Vector3(0.04f, 0.3f, 0.14f), rear);
            }
            var wheels = new List<Transform>();
            foreach (var x in new[] { -1.4f, 1.9f })
                foreach (var z in new[] { -0.95f, 0.95f })
                {
                    var w = Pivot(root, "Roue", new Vector3(x, 0.38f, z));
                    Part(PrimitiveType.Cylinder, "Pneu", w, Vector3.zero, new Vector3(0.76f, 0.13f, 0.76f), black, new Vector3(90f, 0f, 0f));
                    Part(PrimitiveType.Cylinder, "Enjoliveur", w, new Vector3(0f, 0f, z > 0 ? 0.13f : -0.13f), new Vector3(0.4f, 0.02f, 0.4f), chrome, new Vector3(90f, 0f, 0f));
                    wheels.Add(w);
                }
            van.wheels = wheels.ToArray();
            // Portes arrière (gonds sur les côtés, elles s'ouvrent vers l'extérieur).
            van.doorLeft = Pivot(root, "Porte arrière gauche", new Vector3(-2.22f, 0f, -1.03f));
            Part(PrimitiveType.Cube, "Battant", van.doorLeft, new Vector3(0f, 1.45f, 0.52f), new Vector3(0.05f, 2.0f, 1.02f), white);
            van.doorRight = Pivot(root, "Porte arrière droite", new Vector3(-2.22f, 0f, 1.03f));
            Part(PrimitiveType.Cube, "Battant", van.doorRight, new Vector3(0f, 1.45f, -0.52f), new Vector3(0.05f, 2.0f, 1.02f), white);
            var inside = Mat("FourgonInterieur", new Color(0.07f, 0.075f, 0.085f), 0.2f);
            foreach (var z in new[] { -0.94f, 0.94f })
            {
                Part(PrimitiveType.Cube, "Intérieur (paroi)", root, new Vector3(-0.4f, 1.45f, z), new Vector3(3.5f, 1.9f, 0.02f), inside);
                Part(PrimitiveType.Cube, "Banquette", root, new Vector3(-0.3f, 0.9f, z * 0.72f), new Vector3(2.6f, 0.08f, 0.4f), inside);
            }
            Part(PrimitiveType.Cube, "Intérieur (plafond)", root, new Vector3(-0.4f, 2.39f, 0f), new Vector3(3.5f, 0.02f, 1.9f), inside);
            Part(PrimitiveType.Cube, "Intérieur (fond)", root, new Vector3(1.29f, 1.45f, 0f), new Vector3(0.02f, 1.9f, 1.9f), inside);
            Part(PrimitiveType.Cube, "Intérieur (sol)", root, new Vector3(-0.4f, 0.51f, 0f), new Vector3(3.5f, 0.02f, 1.9f), inside);
            Part(PrimitiveType.Cube, "Vitre de porte", van.doorLeft, new Vector3(-0.03f, 1.95f, 0.52f), new Vector3(0.01f, 0.4f, 0.6f), glass);
            Part(PrimitiveType.Cube, "Vitre de porte", van.doorRight, new Vector3(-0.03f, 1.95f, -0.52f), new Vector3(0.01f, 0.4f, 0.6f), glass);
            // Gyrophares bleus.
            Part(PrimitiveType.Cube, "Rampe lumineuse", root, new Vector3(1.9f, 2.06f, 0f), new Vector3(0.35f, 0.1f, 1.5f), black);
            var bulbs = new List<Renderer>();
            var beacons = new List<Light>();
            foreach (var z in new[] { -0.5f, 0.5f })
            {
                var bulb = Part(PrimitiveType.Cube, "Gyrophare", root, new Vector3(1.9f, 2.16f, z), new Vector3(0.3f, 0.14f, 0.4f),
                    Mat("Gyrophare" + (z < 0 ? "A" : "B"), new Color(0.1f, 0.25f, 1f), 0.8f, new Color(0.2f, 0.4f, 4f)));
                bulbs.Add(bulb.GetComponent<Renderer>());
                var lightGo = new GameObject("Lueur du gyrophare");
                lightGo.transform.SetParent(root, false);
                lightGo.transform.localPosition = new Vector3(1.9f, 2.5f, z * 2f);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(0.2f, 0.35f, 1f);
                l.range = 22f;
                l.intensity = 0f;
                beacons.Add(l);
            }
            van.beacons = beacons.ToArray();
            van.beaconBulbs = bulbs.ToArray();
            var beam = new GameObject("Phares (lumière)").AddComponent<Light>();
            beam.transform.SetParent(root, false);
            beam.transform.localPosition = new Vector3(3.1f, 0.9f, 0f);
            beam.transform.localRotation = Quaternion.Euler(8f, 90f, 0f);
            beam.type = LightType.Spot;
            beam.spotAngle = 70f;
            beam.range = 25f;
            beam.intensity = 18f;
            beam.color = new Color(1f, 0.93f, 0.8f);
            return van;
        }

        /// <summary>Gyrophares : les deux lampes alternent (« pin-pon » bleu).</summary>
        public static void Flash(Van van, float t, bool on)
        {
            for (int i = 0; i < van.beacons.Length; i++)
            {
                bool lit = on && Mathf.Repeat(t * 2.2f + i * 0.5f, 1f) < 0.5f;
                van.beacons[i].intensity = lit ? 16f : 0f;
                van.beaconBulbs[i].enabled = lit || !on;
            }
        }

        // ------------------------------------------------------------------
        // Edmond Valcourt, démasqué : vieux monsieur en habit noir, cheveux blancs, mains liées devant lui
        // ------------------------------------------------------------------

        public class Figure
        {
            public Transform root, head, legLeft, legRight, armLeft, armRight, elbowLeft, elbowRight;
            public readonly List<Transform> eyes = new();
        }

        public static Figure Valcourt(Transform parent, bool tiedHands)
        {
            var coat = Mat("HabitValcourt", new Color(0.07f, 0.07f, 0.08f), 0.35f);
            var shirt = Mat("ChemiseValcourt", new Color(0.88f, 0.86f, 0.8f), 0.2f);
            var skin = Mat("PeauValcourt", new Color(0.78f, 0.66f, 0.56f), 0.3f);
            var hair = Mat("CheveuxBlancsValcourt", new Color(0.86f, 0.86f, 0.84f), 0.2f);
            var rope = Mat("CordeMains", new Color(0.6f, 0.5f, 0.32f), 0.1f);
            var f = Body(parent, "Edmond Valcourt", coat, coat, skin, 1f);
            Part(PrimitiveType.Cube, "Plastron", f.root.Find("Buste"), new Vector3(0f, 0.05f, 0.14f), new Vector3(0.14f, 0.35f, 0.02f), shirt);
            Part(PrimitiveType.Cube, "Nœud papillon", f.root.Find("Buste"), new Vector3(0f, 0.22f, 0.155f), new Vector3(0.12f, 0.04f, 0.02f), coat);
            Part(PrimitiveType.Sphere, "Cheveux blancs", f.head, new Vector3(0f, 0.05f, -0.03f), new Vector3(0.23f, 0.2f, 0.23f), hair);
            Part(PrimitiveType.Cube, "Moustache", f.head, new Vector3(0f, -0.04f, 0.105f), new Vector3(0.09f, 0.02f, 0.02f), hair);
            if (tiedHands)
            {
                // Les bras ramenés devant, poignets liés par une corde.
                var torso = f.root.Find("Buste");
                foreach (bool right in new[] { false, true }) Reach(f, right, torso.TransformPoint(new Vector3(right ? 0.045f : -0.045f, -0.16f, 0.32f)));
                Part(PrimitiveType.Cylinder, "Corde aux poignets", f.elbowRight, new Vector3(-0.045f, -0.25f, 0f), new Vector3(0.1f, 0.06f, 0.1f), rope, new Vector3(0f, 0f, 90f));
            }
            return f;
        }

        /// <summary>Un agent de police de 1957... ou d'aujourd'hui : uniforme bleu nuit, casquette.</summary>
        public static Figure Policeman(Transform parent, int index)
        {
            var uniform = Mat("UniformePolice", new Color(0.07f, 0.09f, 0.2f), 0.3f);
            var trousers = Mat("PantalonPolice", new Color(0.05f, 0.06f, 0.12f), 0.3f);
            var skin = Mat("PeauAgent" + index % 2, index % 2 == 0 ? new Color(0.8f, 0.64f, 0.52f) : new Color(0.45f, 0.32f, 0.24f), 0.3f);
            var silver = Mat("InsigneAgent", new Color(0.8f, 0.8f, 0.82f), 0.8f);
            var f = Body(parent, "Agent de police " + (index + 1), uniform, trousers, skin, 1.03f);
            Part(PrimitiveType.Cylinder, "Casquette", f.head, new Vector3(0f, 0.1f, 0f), new Vector3(0.24f, 0.05f, 0.24f), uniform);
            Part(PrimitiveType.Cube, "Visière", f.head, new Vector3(0f, 0.07f, 0.12f), new Vector3(0.2f, 0.015f, 0.08f), trousers);
            Part(PrimitiveType.Cube, "Insigne", f.root.Find("Buste"), new Vector3(-0.1f, 0.12f, 0.15f), new Vector3(0.05f, 0.06f, 0.01f), silver);
            return f;
        }

        /// <summary>Un mineur de 1911 : toile de travail, chapeau de cuir bouilli, moustache ou barbe, lampe à la main droite.</summary>
        public static Figure Miner(Transform parent, int index, out Light lamp, out Renderer flame)
        {
            var cloth = Mat("ToileMineur" + index % 3, index % 3 == 0 ? new Color(0.3f, 0.27f, 0.22f) : index % 3 == 1 ? new Color(0.22f, 0.24f, 0.27f) : new Color(0.36f, 0.3f, 0.2f), 0.1f);
            var trousers = Mat("PantalonMineur", new Color(0.13f, 0.12f, 0.11f), 0.1f);
            var skin = Mat("PeauMineur", new Color(0.62f, 0.5f, 0.4f), 0.2f);
            var leather = Mat("CuirMineur", new Color(0.12f, 0.09f, 0.06f), 0.4f);
            var brass = Mat("LaitonLampeMineur", new Color(0.65f, 0.48f, 0.2f), 0.7f);
            var f = Body(parent, "Mineur " + (index + 1), cloth, trousers, skin, 0.97f + index % 3 * 0.03f);
            Part(PrimitiveType.Sphere, "Chapeau de cuir", f.head, new Vector3(0f, 0.09f, 0f), new Vector3(0.25f, 0.17f, 0.26f), leather);
            Part(PrimitiveType.Cylinder, "Bord du chapeau", f.head, new Vector3(0f, 0.065f, 0.01f), new Vector3(0.31f, 0.008f, 0.33f), leather);
            if (index % 3 == 0) Part(PrimitiveType.Cube, "Moustache", f.head, new Vector3(0f, -0.045f, 0.1f), new Vector3(0.11f, 0.025f, 0.02f), leather);
            if (index % 3 == 1) Part(PrimitiveType.Sphere, "Barbe", f.head, new Vector3(0f, -0.075f, 0.045f), new Vector3(0.16f, 0.13f, 0.12f), leather);
            foreach (var x in new[] { -0.09f, 0.09f })
                Part(PrimitiveType.Cube, "Bretelle", f.root.Find("Buste"), new Vector3(x, 0.08f, 0.125f), new Vector3(0.03f, 0.42f, 0.02f), leather);
            var hand = Pivot(f.elbowRight, "Lampe de mineur", new Vector3(0f, -0.46f, 0.02f));
            Part(PrimitiveType.Cylinder, "Réservoir", hand, new Vector3(0f, -0.06f, 0f), new Vector3(0.1f, 0.035f, 0.1f), brass);
            Part(PrimitiveType.Cylinder, "Chapiteau", hand, new Vector3(0f, 0.09f, 0f), new Vector3(0.09f, 0.025f, 0.09f), brass);
            flame = Part(PrimitiveType.Cylinder, "Verre allumé", hand, new Vector3(0f, 0.02f, 0f), new Vector3(0.075f, 0.045f, 0.075f),
                Mat("FlammeMineur", new Color(1f, 0.8f, 0.45f), 0.3f, new Color(4f, 2.6f, 1f))).GetComponent<Renderer>();
            lamp = new GameObject("Lueur de la lampe").AddComponent<Light>();
            lamp.transform.SetParent(hand, false);
            lamp.transform.localPosition = new Vector3(0f, 0.05f, 0.14f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.75f, 0.42f);
            lamp.range = 6f;
            lamp.intensity = 2.2f;
            return f;
        }

        const float UpperArm = 0.28f, ForeArm = 0.3f;

        /// <summary>Amène la main sur un point du monde (épaule et coude calculés), coude vers le bas et l'extérieur.</summary>
        public static void Reach(Figure f, bool right, Vector3 target, float amount = 1f)
        {
            if (amount <= 0f) return;
            Transform arm = right ? f.armRight : f.armLeft, elbow = right ? f.elbowRight : f.elbowLeft;
            Quaternion arm0 = arm.localRotation, elbow0 = elbow.localRotation;
            float s = f.root.lossyScale.x, a = UpperArm * s, b = ForeArm * s;
            var to = target - arm.position;
            float d = Mathf.Clamp(to.magnitude, 0.08f * s, (a + b) * 0.998f);
            to.Normalize();
            float along = (a * a + d * d - b * b) / (2f * d), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            var pole = Vector3.ProjectOnPlane(Vector3.down + f.root.right * (right ? 0.7f : -0.7f) - f.root.forward * 0.3f, to).normalized;
            var joint = to * along + pole * off;
            var rest = arm.parent.rotation;
            arm.rotation = Quaternion.FromToRotation(rest * Vector3.down, joint) * rest;
            elbow.rotation = Quaternion.FromToRotation(arm.rotation * Vector3.down, to * d - joint) * arm.rotation;
            if (amount >= 1f) return;
            arm.localRotation = Quaternion.Slerp(arm0, arm.localRotation, amount);
            elbow.localRotation = Quaternion.Slerp(elbow0, elbow.localRotation, amount);
        }

        /// <summary>Tourne la tête vers un point du monde, à partir d'une pose de départ.</summary>
        public static void Look(Figure f, Vector3 target, float amount, Vector3 restEuler = default)
        {
            var rest = f.head.parent.rotation * Quaternion.Euler(restEuler);
            f.head.rotation = Quaternion.Slerp(rest, Quaternion.LookRotation(target - f.head.position, f.root.up), amount);
        }

        /// <summary>Un humain cligne des yeux toutes les 3 à 5 s (un monstre, jamais).</summary>
        public static void Blink(Figure f, float t, float seed = 0f)
        {
            float u = Mathf.Repeat(t + seed * 1.7f, 3.4f + seed % 1.5f);
            foreach (var e in f.eyes) e.localScale = new Vector3(1f, u < 0.15f ? 0.1f : 1f, 1f);
        }

        static Figure Body(Transform parent, string name, Material top, Material legs, Material skin, float scale)
        {
            var f = new Figure();
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localScale = Vector3.one * scale;
            f.root = root;
            var torso = Pivot(root, "Buste", new Vector3(0f, 1.25f, 0f));
            Part(PrimitiveType.Capsule, "Veste", torso, Vector3.zero, new Vector3(0.42f, 0.36f, 0.26f), top);
            f.head = Pivot(torso, "Tête", new Vector3(0f, 0.5f, 0f));
            Part(PrimitiveType.Sphere, "Visage", f.head, Vector3.zero, new Vector3(0.2f, 0.24f, 0.21f), skin);
            // Un relief simple : arcade, nez et orbites. Éclairé de côté, le visage a des ombres (sinon : un œuf).
            Part(PrimitiveType.Cube, "Arcade", f.head, new Vector3(0f, 0.046f, 0.089f), new Vector3(0.125f, 0.02f, 0.034f), skin);
            Part(PrimitiveType.Cube, "Nez", f.head, new Vector3(0f, -0.004f, 0.105f), new Vector3(0.026f, 0.052f, 0.036f), skin, new Vector3(-14f, 0f, 0f));
            var socket = Mat("OrbiteSombre", new Color(0.16f, 0.1f, 0.08f), 0.05f);
            var iris = Mat("OeilNoirActeur", new Color(0.015f, 0.015f, 0.02f), 0.9f);
            var glint = Mat("RefletOeil", Color.white, 0.5f, new Color(1.2f, 1.2f, 1.2f));
            foreach (var x in new[] { -0.043f, 0.043f })
            {
                Part(PrimitiveType.Sphere, "Orbite", f.head, new Vector3(x, 0.019f, 0.083f), new Vector3(0.05f, 0.036f, 0.026f), socket);
                var eye = Pivot(f.head, "Œil", new Vector3(x, 0.019f, 0.094f));
                Part(PrimitiveType.Sphere, "Globe", eye, Vector3.zero, Vector3.one * 0.021f, iris);
                Part(PrimitiveType.Sphere, "Reflet", eye, new Vector3(0.004f, 0.005f, 0.009f), Vector3.one * 0.005f, glint);
                f.eyes.Add(eye);
            }
            Part(PrimitiveType.Cylinder, "Cou", torso, new Vector3(0f, 0.36f, 0f), new Vector3(0.09f, 0.06f, 0.09f), skin);
            Transform Arm(float side)
            {
                var a = Pivot(torso, side < 0 ? "Bras gauche" : "Bras droit", new Vector3(side * 0.24f, 0.28f, 0f));
                Part(PrimitiveType.Capsule, "Manche (bras)", a, new Vector3(0f, -UpperArm / 2f, 0f), new Vector3(0.1f, 0.17f, 0.1f), top);
                var e = Pivot(a, "Coude", new Vector3(0f, -UpperArm, 0f));
                e.localRotation = Quaternion.Euler(-12f, 0f, 0f); // jamais raide
                Part(PrimitiveType.Capsule, "Manche (avant-bras)", e, new Vector3(0f, -0.12f, 0f), new Vector3(0.085f, 0.15f, 0.085f), top);
                // Une moufle et un pouce.
                Part(PrimitiveType.Capsule, "Main", e, new Vector3(0f, -0.31f, 0.005f), new Vector3(0.05f, 0.062f, 0.08f), skin);
                Part(PrimitiveType.Capsule, "Pouce", e, new Vector3(-side * 0.02f, -0.285f, 0.045f), new Vector3(0.024f, 0.032f, 0.024f), skin, new Vector3(-32f, 0f, 0f));
                return a;
            }
            f.armLeft = Arm(-1f);
            f.armRight = Arm(1f);
            f.elbowLeft = f.armLeft.Find("Coude");
            f.elbowRight = f.armRight.Find("Coude");
            Transform Leg(float side)
            {
                var l = Pivot(root, side < 0 ? "Jambe gauche" : "Jambe droite", new Vector3(side * 0.11f, 0.9f, 0f));
                Part(PrimitiveType.Capsule, "Pantalon", l, new Vector3(0f, -0.44f, 0f), new Vector3(0.14f, 0.45f, 0.14f), legs);
                Part(PrimitiveType.Cube, "Chaussure", l, new Vector3(0f, -0.87f, 0.05f), new Vector3(0.11f, 0.07f, 0.26f), Mat("ChaussureNoire", new Color(0.03f, 0.03f, 0.03f), 0.6f));
                return l;
            }
            f.legLeft = Leg(-1f);
            f.legRight = Leg(1f);
            return f;
        }

        /// <summary>Marche (ou arrêt) : balancement des jambes et un peu des bras, selon la distance parcourue.</summary>
        public static void Walk(Figure f, float phase, bool walking, bool armsFree = true)
        {
            float swing = walking ? Mathf.Sin(phase) * 28f : 0f;
            f.legLeft.localRotation = Quaternion.Euler(swing, 0f, 0f);
            f.legRight.localRotation = Quaternion.Euler(-swing, 0f, 0f);
            if (armsFree)
            {
                f.armLeft.localRotation = Quaternion.Euler(-swing * 0.6f, 0f, 0f);
                f.armRight.localRotation = Quaternion.Euler(swing * 0.6f, 0f, 0f);
            }
        }

        /// <summary>Sirène deux tons (« pin-pon »), 435 / 580 Hz, 2 s, en boucle.</summary>
        public static AudioClip Siren()
        {
            const int rate = 22050;
            int n = rate * 2;
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float f = i < n / 2 ? 435f : 580f;
                phase += f / rate;
                float s = Mathf.Sin(phase * Mathf.PI * 2f);
                s = Mathf.Clamp(s * 1.6f, -1f, 1f); // un peu carré, comme un vieux klaxon
                data[i] = s * 0.35f;
            }
            var clip = AudioClip.Create("Sirène de police", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
