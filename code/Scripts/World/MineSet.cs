using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Les décors du film « Sainte-Barbe, 1911 » (disque du Level 8), construits à la volée loin de tout (x = -900) :
    /// la colline la nuit avec l'entrée de la mine (puis l'hôtel exactement à sa place), la galerie et son filon,
    /// le mur que Valcourt perce en 1957. Sert aussi à la photo des trois mineurs cachée au Level 7.
    /// </summary>
    public class MineSet : MonoBehaviour
    {
        static MineSet _instance;
        static Texture2D _photo;
        public static bool Exists => _instance != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _instance = null; _photo = null; }

        /// <summary>Les coups de pioche de Valcourt (secondes après le début du plan) : des briques tombent à chaque coup.</summary>
        public static readonly float[] Blows = { 0.9f, 1.9f, 2.9f };

        class Miner
        {
            public StageKit.Figure f;
            public Light lamp;
            public Renderer flame;
            public Transform hand; // la lampe : elle balance au bout du bras
            public Vector3 home;
            public float outAt;
        }

        readonly List<(Renderer r, float at)> _windows = new();
        readonly List<(Transform t, Vector3 size, float seed)> _nuggets = new();
        Transform _dancers, _signCam;
        Material _windowLit, _windowDark;

        readonly List<Miner> _walkers = new(), _crew = new(), _portrait = new();
        readonly List<(Transform t, Vector3 home, int blow, Vector3 fly)> _bricks = new();
        readonly List<(Transform t, Vector3 home, float at)> _rocks = new();
        GameObject _hillStage, _galleryStage, _wallStage, _photoStage, _mineEntrance, _hotel, _veinLit;
        Light _veinGlow, _wallGlow, _faceLight;
        Transform _hillCam, _galleryCam, _wallCam, _photoCam, _pick;
        StageKit.Figure _valcourt;
        GameObject _smile;

        public static MineSet Get()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("Décor du disque de la mine (Sainte-Barbe)");
            go.transform.position = new Vector3(-900f, 0f, 0f);
            _instance = go.AddComponent<MineSet>();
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
            BuildHill();
            BuildGallery();
            BuildWall();
            BuildPhoto();
        }

        static Light AddLight(Transform parent, string name, Vector3 at, Color color, float range, float intensity)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            return l;
        }

        static Miner NewMiner(Transform parent, int index, Vector3 at, float yaw)
        {
            var m = new Miner { f = StageKit.Miner(parent, index, out var lamp, out var flame), lamp = lamp, flame = flame, home = at, outAt = 1000f };
            m.f.root.localPosition = at;
            m.f.root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            m.f.armRight.localRotation = Quaternion.Euler(-35f, 0f, 8f);
            m.hand = lamp.transform.parent;
            return m;
        }

        static void Swing(Miner m, float t, float seed, float amount)
            => m.hand.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.4f + seed) * 14f * amount, 0f, Mathf.Sin(t * 2.7f + seed * 2f) * 10f * amount);

        /// <summary>
        /// Un filon dans la roche : une veine fine (2 à 6 cm) qui se brise et se ramifie, et quelques pépites.
        /// « along » = direction générale, « face » = vers l'observateur.
        /// </summary>
        void Vein(Transform parent, Vector3 from, Vector3 along, Vector3 face, float length, float thick, System.Random rng, Material mat, int depth = 0)
        {
            float R() => (float)rng.NextDouble();
            var across = Vector3.Cross(along, face).normalized;
            float bend = (R() - 0.5f) * 0.6f, done = 0f;
            var p = from;
            while (done < length)
            {
                float step = 0.1f + R() * 0.16f, w = thick * Mathf.Lerp(1f, 0.35f, done / length) * (0.75f + R() * 0.5f);
                bend = Mathf.Clamp(bend + (R() - 0.5f) * 1.1f, -0.9f, 0.9f);
                var dir = (along + across * bend).normalized;
                var next = p + dir * step;
                var seg = StageKit.Part(PrimitiveType.Cube, "Veine d'or", parent, (p + next) / 2f, new Vector3(w, 0.05f, step * 1.12f), mat);
                seg.transform.localRotation = Quaternion.LookRotation(dir, face) * Quaternion.Euler(0f, 0f, (R() - 0.5f) * 50f);
                if (R() < 0.45f)
                {
                    var size = Vector3.one * (0.012f + R() * 0.024f);
                    var n = StageKit.Part(PrimitiveType.Sphere, "Pépite", parent, p + across * ((R() - 0.5f) * 0.22f) + face * 0.03f, size, GoldNugget);
                    _nuggets.Add((n.transform, size, R() * 50f));
                }
                if (depth < 2 && R() < 0.22f)
                    Vein(parent, next, (along * 0.75f + across * (R() < 0.5f ? -0.8f : 0.8f)).normalized, face, length * (0.16f + R() * 0.16f), w * 0.65f, rng, mat, depth + 1);
                p = next;
                done += step;
            }
        }

        static Material Metal(Material m) { m.SetFloat("_Metallic", 0.55f); return m; }
        static Material GoldVein => Metal(StageKit.Mat("OrDansLaRoche", new Color(0.9f, 0.7f, 0.27f), 0.55f, new Color(0.34f, 0.24f, 0.07f)));
        static Material GoldNugget => Metal(StageKit.Mat("Pepite", new Color(0.95f, 0.78f, 0.36f), 0.85f, new Color(0.7f, 0.5f, 0.17f)));

        /// <summary>Les pépites accrochent la lumière par moments.</summary>
        void Glitter(float t, float shine)
        {
            foreach (var (n, size, seed) in _nuggets)
                n.localScale = size * (0.5f + shine * 1.4f * Mathf.Pow(Mathf.PerlinNoise(t * 1.6f, seed), 2f));
        }

        // --- La colline : la mine, puis l'hôtel, au même endroit et dans le même cadre ---

        void BuildHill()
        {
            _hillStage = StageKit.Pivot(transform, "La colline", Vector3.zero).gameObject;
            var t = _hillStage.transform;
            var grass = StageKit.Mat("HerbeCollineNuit", new Color(0.15f, 0.17f, 0.11f), 0.05f);
            var path = StageKit.Mat("CheminCollineNuit", new Color(0.34f, 0.3f, 0.23f), 0.05f);
            var timber = StageKit.Mat("BoisDeMine", new Color(0.3f, 0.21f, 0.13f), 0.1f);
            var black = StageKit.Mat("NoirDeMine", new Color(0.005f, 0.005f, 0.005f), 0f);
            var rock = StageKit.Mat("RocheDeMine", new Color(0.22f, 0.2f, 0.18f), 0.1f);
            var pine = StageKit.Mat("SapinCollineNuit", new Color(0.07f, 0.1f, 0.06f), 0.05f);
            StageKit.Part(PrimitiveType.Cube, "Sol", t, new Vector3(0f, -0.1f, 40f), new Vector3(200f, 0.2f, 160f), grass);
            StageKit.Part(PrimitiveType.Sphere, "Colline", t, new Vector3(0f, -18f, 62f), new Vector3(130f, 64f, 84f), grass);
            StageKit.Part(PrimitiveType.Cube, "Chemin", t, new Vector3(0f, 0.01f, 12f), new Vector3(2.6f, 0.02f, 32f), path);
            var rng = new System.Random(1911);
            for (int i = 0; i < 26; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f, x = side * (14f + (float)rng.NextDouble() * 30f), z = 16f + (float)rng.NextDouble() * 24f;
                float h = 5f + (float)rng.NextDouble() * 5f;
                for (int k = 0; k < 3; k++) // un sapin : trois étages de branches
                    StageKit.Part(PrimitiveType.Sphere, "Sapin", t, new Vector3(x, h * (0.3f + k * 0.26f), z), new Vector3(h * (0.5f - k * 0.13f), h * 0.36f, h * (0.5f - k * 0.13f)), pine);
            }
            var moonGo = new GameObject("Clair de lune").AddComponent<Light>();
            moonGo.transform.SetParent(t, false);
            moonGo.transform.localPosition = new Vector3(-30f, 42f, -20f);
            moonGo.transform.rotation = Quaternion.LookRotation(new Vector3(30f, -36f, 48f));
            moonGo.type = LightType.Spot;
            moonGo.spotAngle = 110f;
            moonGo.range = 150f;
            moonGo.intensity = 1500f;
            moonGo.color = new Color(0.62f, 0.7f, 0.9f);

            // L'entrée de la mine.
            _mineEntrance = StageKit.Pivot(t, "Entrée de la mine", new Vector3(0f, 0f, 27f)).gameObject;
            var m = _mineEntrance.transform;
            StageKit.Part(PrimitiveType.Cube, "Le noir de la galerie", m, new Vector3(0f, 1.5f, 0.3f), new Vector3(3f, 3f, 0.2f), black);
            foreach (var x in new[] { -1.6f, 1.6f })
                StageKit.Part(PrimitiveType.Cube, "Montant", m, new Vector3(x, 1.6f, 0f), new Vector3(0.35f, 3.2f, 0.35f), timber);
            StageKit.Part(PrimitiveType.Cube, "Linteau", m, new Vector3(0f, 3.3f, 0f), new Vector3(4.2f, 0.4f, 0.45f), timber);
            StageKit.Part(PrimitiveType.Cube, "Écriteau (cadre)", m, new Vector3(0f, 4.95f, 0.04f), new Vector3(9.4f, 2.3f, 0.1f), timber);
            StageKit.Part(PrimitiveType.Cube, "Écriteau", m, new Vector3(0f, 4.95f, 0f), new Vector3(9f, 1.9f, 0.1f), StageKit.Mat("EcriteauSombre", new Color(0.06f, 0.045f, 0.03f), 0.1f));
            StageKit.Text(m, "SAINTE-BARBE", new Vector3(0f, 5.1f, -0.07f), 0f, 0.17f, new Color(0.95f, 0.9f, 0.75f));
            StageKit.Text(m, "MINE D'OR · 1911", new Vector3(0f, 4.3f, -0.07f), 0f, 0.055f, new Color(0.85f, 0.78f, 0.6f));
            AddLight(m, "Lanterne de l'écriteau", new Vector3(2.2f, 4.4f, -2f), new Color(1f, 0.76f, 0.46f), 8f, 8f);
            _signCam = StageKit.Pivot(t, "Caméra de l'écriteau", new Vector3(2.2f, 2.5f, 18.4f));
            _signCam.rotation = Quaternion.LookRotation(t.TransformPoint(new Vector3(0f, 4.6f, 27f)) - _signCam.position);
            for (int i = 0; i < 16; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float size = 0.8f + (float)rng.NextDouble() * 1.4f;
                StageKit.Part(PrimitiveType.Sphere, "Rocher", m, new Vector3(side * (2.4f + (float)rng.NextDouble() * 2.6f), (i / 2) * 0.5f, 0.4f + (float)rng.NextDouble()), Vector3.one * size, rock);
            }
            AddLight(m, "Lanterne de l'entrée", new Vector3(0f, 2.9f, -0.8f), new Color(1f, 0.72f, 0.4f), 12f, 9f);

            // Six mineurs en file, de dos.
            for (int i = 0; i < 6; i++) _walkers.Add(NewMiner(t, i, new Vector3((i % 2 - 0.5f) * 0.9f, 0f, 7f + i * 2.1f), 0f));

            // 1926 : l'hôtel, posé exactement là.
            _hotel = StageKit.Pivot(t, "Le Minuit Palace", new Vector3(0f, 0f, 27f)).gameObject;
            var hotel = _hotel.transform;
            var facade = StageKit.Mat("FacadeMinuitPalace", new Color(0.42f, 0.36f, 0.3f), 0.2f);
            var roof = StageKit.Mat("ToitMinuitPalace", new Color(0.12f, 0.12f, 0.14f), 0.3f);
            var lit = StageKit.Mat("FenetreMinuitPalace", new Color(1f, 0.8f, 0.45f), 0.5f, new Color(2.6f, 1.7f, 0.75f));
            var dark = StageKit.Mat("FenetreEteinteMinuitPalace", new Color(0.03f, 0.03f, 0.05f), 0.8f);
            StageKit.Part(PrimitiveType.Cube, "Façade", hotel, new Vector3(0f, 5.2f, 4f), new Vector3(24f, 10.4f, 8f), facade);
            StageKit.Part(PrimitiveType.Cube, "Corniche", hotel, new Vector3(0f, 10.6f, 4f), new Vector3(25f, 0.6f, 9f), roof);
            StageKit.Part(PrimitiveType.Cube, "Toit", hotel, new Vector3(0f, 11.8f, 4.5f), new Vector3(20f, 2.2f, 6f), roof);
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 9; col++)
            {
                if (row == 0 && col == 4) continue; // la porte
                // Le deuxième étage est plus haut : l'enseigne a son bandeau, sans fenêtre.
                var window = StageKit.Part(PrimitiveType.Cube, "Fenêtre", hotel, new Vector3(-10.4f + col * 2.6f, row == 0 ? 2.1f : row == 1 ? 4.95f : 9.15f, -0.02f), new Vector3(1.2f, row == 2 ? 1.7f : 1.9f, 0.1f), dark);
                if ((row * 5 + col * 3) % 4 != 0) _windows.Add((window.GetComponent<Renderer>(), 0.3f + (row * 7 + col * 5) % 11 * 0.36f)); // elles s'allument une à une
            }
            _windowLit = lit;
            _windowDark = dark;
            // Un couple qui danse derrière une vitre du premier étage.
            _dancers = StageKit.Pivot(hotel, "Couple qui danse", new Vector3(5.2f, 4.95f, -0.09f));
            var shade = StageKit.Mat("OmbreChinoise", new Color(0.02f, 0.012f, 0.01f), 0f);
            foreach (var (x, h) in new[] { (-0.15f, 1f), (0.15f, 0.9f) })
            {
                StageKit.Part(PrimitiveType.Capsule, "Danseur", _dancers, new Vector3(x, -0.4f, 0f), new Vector3(0.27f, 0.5f * h, 0.03f), shade);
                StageKit.Part(PrimitiveType.Sphere, "Tête du danseur", _dancers, new Vector3(x * 0.8f, 0.24f * h, 0f), new Vector3(0.19f, 0.23f, 0.03f), shade);
            }
            StageKit.Part(PrimitiveType.Cube, "Porte", hotel, new Vector3(0f, 1.5f, -0.04f), new Vector3(2.4f, 3f, 0.1f), lit);
            StageKit.Part(PrimitiveType.Cube, "Marquise", hotel, new Vector3(0f, 3.4f, -1f), new Vector3(4.6f, 0.25f, 2.2f), roof);
            StageKit.Part(PrimitiveType.Cube, "Bandeau de l'enseigne", hotel, new Vector3(0f, 7.1f, -0.08f), new Vector3(15f, 1.9f, 0.2f), StageKit.Mat("BandeauMinuitPalace", new Color(0.04f, 0.03f, 0.03f), 0.4f));
            StageKit.Text(hotel, "MINUIT PALACE", new Vector3(0f, 7.1f, -0.24f), 0f, 0.225f, new Color(1f, 0.88f, 0.55f));
            AddLight(hotel, "Lueur de l'enseigne", new Vector3(0f, 7.1f, -2.6f), new Color(1f, 0.75f, 0.4f), 11f, 10f);
            AddLight(hotel, "Lumière de la porte", new Vector3(0f, 2.6f, -2.4f), new Color(1f, 0.78f, 0.5f), 14f, 10f);

            _hillCam = StageKit.Pivot(t, "Caméra de la colline", new Vector3(1.4f, 2.1f, 1.5f));
            _hillCam.rotation = Quaternion.LookRotation(t.TransformPoint(new Vector3(0f, 4.6f, 27f)) - _hillCam.position);
        }

        // --- La galerie : le filon brille quand une lampe s'approche, puis tout s'effondre ---

        void BuildGallery()
        {
            _galleryStage = StageKit.Pivot(transform, "La galerie", new Vector3(0f, 0f, 250f)).gameObject;
            var t = _galleryStage.transform;
            var rock = StageKit.Mat("RocheDeGalerie", new Color(0.24f, 0.21f, 0.18f), 0.15f);
            var rockDark = StageKit.Mat("RocheSombreDeGalerie", new Color(0.16f, 0.14f, 0.13f), 0.15f);
            var timber = StageKit.Mat("BoisDeMine", new Color(0.3f, 0.21f, 0.13f), 0.1f);
            var ore = StageKit.Mat("FilonEteint", new Color(0.5f, 0.38f, 0.14f), 0.5f);
            var rail = StageKit.Mat("RailDeMine", new Color(0.3f, 0.3f, 0.32f), 0.6f);
            var rng = new System.Random(57);
            float R() => (float)rng.NextDouble();
            StageKit.Part(PrimitiveType.Cube, "Sol", t, new Vector3(0f, -0.1f, 9f), new Vector3(4f, 0.2f, 22f), rockDark);
            StageKit.Part(PrimitiveType.Cube, "Fond", t, new Vector3(0f, 1.5f, 19f), new Vector3(5f, 4f, 0.5f), rockDark);
            // Parois et plafond : des blocs de biais, jamais alignés.
            for (float z = -1.5f; z < 19f; z += 0.85f)
            {
                foreach (var side in new[] { -1f, 1f })
                    for (int k = 0; k < 3; k++)
                        StageKit.Part(PrimitiveType.Cube, "Roche", t, new Vector3(side * (1.95f + R() * 0.2f), 0.45f + k * 0.95f, z), new Vector3(0.9f, 1.15f, 1.1f), R() < 0.5f ? rock : rockDark,
                            new Vector3(R() * 24f - 12f, R() * 24f - 12f, R() * 24f - 12f));
                for (int k = 0; k < 3; k++)
                    StageKit.Part(PrimitiveType.Cube, "Roche du plafond", t, new Vector3(-1.2f + k * 1.2f, 3.05f + R() * 0.15f, z), new Vector3(1.35f, 0.8f, 1.1f), R() < 0.5f ? rock : rockDark,
                        new Vector3(R() * 20f - 10f, R() * 20f - 10f, R() * 16f - 8f));
            }
            for (float z = 1f; z < 18f; z += 3.2f)
            {
                foreach (var x in new[] { -1.42f, 1.42f }) StageKit.Part(PrimitiveType.Cube, "Étai", t, new Vector3(x, 1.3f, z), new Vector3(0.18f, 2.6f, 0.2f), timber, new Vector3(0f, 0f, x * 2f));
                StageKit.Part(PrimitiveType.Cube, "Chapeau de l'étai", t, new Vector3(0f, 2.55f, z), new Vector3(3.1f, 0.2f, 0.22f), timber);
            }
            foreach (var x in new[] { -0.35f, 0.35f }) StageKit.Part(PrimitiveType.Cube, "Rail", t, new Vector3(x, 0.04f, 9f), new Vector3(0.05f, 0.07f, 20f), rail);
            for (float z = 0f; z < 18f; z += 0.7f) StageKit.Part(PrimitiveType.Cube, "Traverse", t, new Vector3(0f, 0.015f, z), new Vector3(1.1f, 0.04f, 0.16f), timber);

            // Le filon, sur la paroi gauche : une veine brisée qui file vers le fond.
            var dull = StageKit.Pivot(t, "Filon", Vector3.zero);
            var bright = StageKit.Pivot(t, "Filon qui brille", Vector3.zero);
            _veinLit = bright.gameObject;
            // Éteinte, elle se devine ; la même s'allume quand une lampe s'approche.
            foreach (var (root, mat, off) in new[] { (dull, ore, 0f), (bright, GoldVein, 0.012f) })
            {
                var same = new System.Random(1911);
                Vein(root, new Vector3(-1.4f + off, 1.15f, 3.1f), new Vector3(0f, 0.06f, 1f), Vector3.right, 9.5f, 0.03f, same, mat);
                Vein(root, new Vector3(-1.4f + off, 1.75f, 4f), new Vector3(0f, -0.05f, 1f), Vector3.right, 4f, 0.02f, same, mat);
            }
            _veinGlow = AddLight(t, "Reflet de l'or", new Vector3(-0.6f, 1.5f, 5.5f), new Color(1f, 0.72f, 0.25f), 7f, 0f);

            // Quatre mineurs. Le premier approche sa lampe du mur.
            _crew.Add(NewMiner(t, 0, new Vector3(-0.45f, 0f, 4.4f), -75f));
            _crew.Add(NewMiner(t, 1, new Vector3(0.75f, 0f, 6.4f), -110f));
            _crew.Add(NewMiner(t, 2, new Vector3(-0.3f, 0f, 8.6f), 200f));
            _crew.Add(NewMiner(t, 3, new Vector3(0.6f, 0f, 11.5f), 175f));
            for (int i = 0; i < _crew.Count; i++) _crew[i].outAt = 4.6f - i * 1f; // du fond vers nous
            for (int i = 0; i < 34; i++)
            {
                float size = 0.12f + R() * 0.4f;
                var home = new Vector3(R() * 2.6f - 1.3f, 0f, 1.5f + R() * 13f);
                var r = StageKit.Part(PrimitiveType.Cube, "Pierre qui tombe", t, home + Vector3.up * 5f, Vector3.one * size, R() < 0.5f ? rock : rockDark, new Vector3(R() * 90f, R() * 90f, R() * 90f));
                _rocks.Add((r.transform, home, 0.6f + R() * 4f));
            }
            _galleryCam = StageKit.Pivot(t, "Caméra de la galerie", new Vector3(0.95f, 1.75f, 0.9f));
            _galleryCam.rotation = Quaternion.LookRotation(t.TransformPoint(new Vector3(-0.75f, 1.35f, 6.5f)) - _galleryCam.position);
        }

        // --- 1957 : le mur ---

        void BuildWall()
        {
            _wallStage = StageKit.Pivot(transform, "Le mur de 1957", new Vector3(0f, 0f, 320f)).gameObject;
            var t = _wallStage.transform;
            var brickA = StageKit.Mat("BriqueA", new Color(0.36f, 0.2f, 0.15f), 0.1f);
            var brickB = StageKit.Mat("BriqueB", new Color(0.29f, 0.17f, 0.13f), 0.1f);
            var floor = StageKit.Mat("SolDeCave", new Color(0.14f, 0.13f, 0.12f), 0.15f);
            var rng = new System.Random(1957);
            float R() => (float)rng.NextDouble();
            StageKit.Part(PrimitiveType.Cube, "Sol", t, new Vector3(0f, -0.1f, 0f), new Vector3(9f, 0.2f, 10f), floor);
            StageKit.Part(PrimitiveType.Cube, "Plafond", t, new Vector3(0f, 3.1f, 0f), new Vector3(9f, 0.2f, 10f), floor);
            foreach (var x in new[] { -3.4f, 3.4f }) StageKit.Part(PrimitiveType.Cube, "Mur de côté", t, new Vector3(x, 1.5f, 0f), new Vector3(0.2f, 3f, 10f), brickB);
            for (int row = 0; row < 15; row++)
            for (int col = -8; col <= 8; col++)
            {
                float x = col * 0.42f + (row % 2) * 0.21f, y = 0.1f + row * 0.2f;
                float d = new Vector2((x - 0.05f) / 1.05f, (y - 1.55f) / 1.15f).magnitude + R() * 0.18f;
                int blow = d < 0.45f ? 0 : d < 0.72f ? 1 : d < 1f ? 2 : -1;
                var b = StageKit.Part(PrimitiveType.Cube, "Brique", t, new Vector3(x, y, 2f), new Vector3(0.405f, 0.188f, 0.24f), (row * 7 + col * 3) % 3 == 0 ? brickA : brickB);
                if (blow >= 0) _bricks.Add((b.transform, b.transform.localPosition, blow, new Vector3(R() * 1.4f - 0.7f, 0.5f + R(), -1.2f - R() * 1.4f)));
            }
            // Derrière : la vieille galerie, et l'or.
            var rockBack = StageKit.Mat("RocheDeGalerie", new Color(0.24f, 0.21f, 0.18f), 0.15f);
            StageKit.Part(PrimitiveType.Cube, "Roche", t, new Vector3(0f, 1.5f, 4.8f), new Vector3(7f, 4f, 0.4f), floor);
            for (int i = 0; i < 26; i++)
                StageKit.Part(PrimitiveType.Cube, "Roche", t, new Vector3(R() * 4.4f - 2.2f, R() * 2.8f, 4.55f), new Vector3(0.9f, 0.7f, 0.5f), rockBack, new Vector3(R() * 24f - 12f, R() * 24f - 12f, R() * 60f - 30f));
            foreach (var y in new[] { 0.75f, 1.3f, 1.8f, 2.25f })
                Vein(t, new Vector3(-1.9f, y, 4.22f), new Vector3(1f, (R() - 0.4f) * 0.35f, 0f), Vector3.back, 3.8f, 0.034f, rng, GoldVein);
            _wallGlow = AddLight(t, "Lueur dorée", new Vector3(0f, 1.6f, 2.5f), new Color(1f, 0.72f, 0.28f), 9f, 0f);
            AddLight(t, "Lanterne posée au sol", new Vector3(-1.6f, 0.5f, -0.4f), new Color(1f, 0.7f, 0.4f), 6f, 4f);

            // Quand il se retourne, son visage n'est éclairé que par le reflet de l'or, par-dessous.
            _faceLight = AddLight(t, "Reflet de l'or sur le visage", new Vector3(0.62f, 1.28f, 0.42f), new Color(1f, 0.76f, 0.36f), 1.6f, 0f);
            _valcourt = StageKit.Valcourt(t, false);
            _valcourt.root.localPosition = new Vector3(0.1f, 0f, 0.75f);
            var wood = StageKit.Mat("BoisDeMine", new Color(0.3f, 0.21f, 0.13f), 0.1f);
            var iron = StageKit.Mat("RailDeMine", new Color(0.3f, 0.3f, 0.32f), 0.6f);
            _pick = StageKit.Pivot(_valcourt.elbowRight, "Pioche", new Vector3(0f, -0.3f, 0.02f));
            StageKit.Part(PrimitiveType.Cylinder, "Manche", _pick, new Vector3(0f, 0f, 0.3f), new Vector3(0.035f, 0.42f, 0.035f), wood, new Vector3(90f, 0f, 0f));
            StageKit.Part(PrimitiveType.Cube, "Fer", _pick, new Vector3(0f, 0f, 0.68f), new Vector3(0.035f, 0.5f, 0.05f), iron);
            // Le sourire : caché sous la moustache tant qu'il creuse.
            _smile = StageKit.Pivot(_valcourt.head, "Sourire", new Vector3(0f, -0.072f, 0.092f)).gameObject;
            var teeth = StageKit.Mat("DentsValcourt", new Color(0.93f, 0.9f, 0.8f), 0.6f);
            var mouth = StageKit.Mat("BoucheValcourt", new Color(0.05f, 0.015f, 0.015f), 0.1f);
            foreach (var (x, dy, roll) in new[] { (0f, -0.004f, 0f), (-0.032f, 0.006f, -28f), (0.032f, 0.006f, 28f) })
            {
                // Une bouche sombre, large, et les dents au milieu : lisible même sur la petite image du film.
                var at = new Vector3(x, dy, -Mathf.Abs(x) * 0.35f);
                StageKit.Part(PrimitiveType.Cube, "Bouche", _smile.transform, at, new Vector3(0.042f, 0.034f, 0.012f), mouth, new Vector3(0f, 0f, roll));
                StageKit.Part(PrimitiveType.Cube, "Dents", _smile.transform, at + new Vector3(0f, 0f, 0.005f), new Vector3(0.034f, 0.016f, 0.012f), teeth, new Vector3(0f, 0f, roll));
            }

            _wallCam = StageKit.Pivot(t, "Caméra du mur", new Vector3(1.15f, 1.75f, -1.75f));
            _wallCam.rotation = Quaternion.LookRotation(t.TransformPoint(new Vector3(0.05f, 1.55f, 1.2f)) - _wallCam.position);
        }

        // --- La photo des trois mineurs (Level 7) ---

        void BuildPhoto()
        {
            _photoStage = StageKit.Pivot(transform, "La photo", new Vector3(0f, 0f, 380f)).gameObject;
            var t = _photoStage.transform;
            var timber = StageKit.Mat("BoisDeMine", new Color(0.3f, 0.21f, 0.13f), 0.1f);
            var rock = StageKit.Mat("RocheDeMine", new Color(0.22f, 0.2f, 0.18f), 0.1f);
            var black = StageKit.Mat("NoirDeMine", new Color(0.005f, 0.005f, 0.005f), 0f);
            StageKit.Part(PrimitiveType.Cube, "Sol", t, new Vector3(0f, -0.1f, 0f), new Vector3(14f, 0.2f, 10f), rock);
            StageKit.Part(PrimitiveType.Cube, "Paroi", t, new Vector3(0f, 3f, 2.6f), new Vector3(14f, 7f, 0.6f), rock);
            StageKit.Part(PrimitiveType.Cube, "Entrée", t, new Vector3(0f, 1.4f, 2.25f), new Vector3(2.8f, 2.8f, 0.2f), black);
            foreach (var x in new[] { -1.5f, 1.5f }) StageKit.Part(PrimitiveType.Cube, "Montant", t, new Vector3(x, 1.5f, 2.1f), new Vector3(0.3f, 3f, 0.3f), timber);
            StageKit.Part(PrimitiveType.Cube, "Linteau", t, new Vector3(0f, 2.95f, 2.1f), new Vector3(3.8f, 0.35f, 0.35f), timber);
            for (int i = 0; i < 3; i++)
            {
                var m = NewMiner(t, i, new Vector3((i - 1) * 1.15f, 0f, 0f), 180f);
                m.f.armRight.localRotation = Quaternion.Euler(-28f, 0f, 14f);
                m.lamp.intensity = 0.5f;
                _portrait.Add(m);
            }
            AddLight(t, "Éclair de magnésium", new Vector3(-1.2f, 2.8f, -3.4f), new Color(1f, 0.97f, 0.9f), 13f, 14f);
            _photoCam = StageKit.Pivot(t, "Appareil photo", new Vector3(0f, 1.35f, -4f));
            _photoCam.localRotation = Quaternion.Euler(1f, 0f, 0f);
        }

        /// <summary>
        /// La photo, prise une seule fois avec le décor (pas de fichier à livrer), puis passée en sépia.
        /// À appeler d'abord hors de OnGUI : une caméra ne peut pas dessiner pendant l'affichage de l'interface.
        /// </summary>
        public static Texture Photo()
        {
            if (_photo != null) return _photo;
            var set = Get();
            bool was = set.gameObject.activeSelf;
            set.Show(true);
            set.Stage(set._photoStage);
            const int w = 960, h = 620;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var go = new GameObject("Appareil photo (1911)");
            var cam = go.AddComponent<UnityEngine.Camera>();
            cam.enabled = false;
            cam.transform.SetPositionAndRotation(set._photoCam.position, set._photoCam.rotation);
            cam.fieldOfView = 34f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.4f, 0.38f, 0.34f);
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            cam.Render();
            RenderSettings.fog = fog;
            cam.targetTexture = null;
            _photo = new Texture2D(w, h, TextureFormat.RGB24, false) { name = "Photo des mineurs (1911)" };
            var active = RenderTexture.active;
            RenderTexture.active = rt;
            _photo.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = _photo.GetPixels32();
            var rng = new System.Random(1911);
            for (int i = 0; i < pixels.Length; i++)
            {
                // Sépia délavé, grain, coins mangés par le temps.
                float u = i % w / (float)w - 0.5f, v = i / w / (float)h - 0.5f;
                float l = (pixels[i].r * 0.3f + pixels[i].g * 0.59f + pixels[i].b * 0.11f) / 255f;
                l = 0.1f + Mathf.Pow(l, 0.8f) * 0.85f + ((float)rng.NextDouble() - 0.5f) * 0.07f;
                float worn = Mathf.Clamp01((u * u + v * v - 0.26f) * 4f);
                pixels[i] = Color.Lerp(new Color(l, l * 0.83f, l * 0.6f), new Color(0.86f, 0.78f, 0.6f), worn);
            }
            _photo.SetPixels32(pixels);
            _photo.Apply();
            Destroy(go);
            set.Show(was);
            return _photo;
        }

        void Stage(GameObject stage)
        {
            foreach (var s in new[] { _hillStage, _galleryStage, _wallStage, _photoStage })
                if (s.activeSelf != (s == stage)) s.SetActive(s == stage);
        }

        // ------------------------------------------------------------------
        // Le film
        // ------------------------------------------------------------------

        float _t, _gallery, _collapse, _hotelAt, _wallAt, _hillAt;
        /// <summary>Début du gros plan sur l'écriteau (réglé par le lecteur).</summary>
        public float SignAt;

        public void Animate(float t, float hill, float gallery, float collapse, float hotel, float wall)
        {
            _t = t;
            _hillAt = hill;
            _gallery = gallery;
            _collapse = collapse;
            _hotelAt = hotel;
            _wallAt = wall;
            if (t < gallery || t >= hotel && t < wall)
            {
                Stage(_hillStage);
                bool later = t >= hotel;
                _mineEntrance.SetActive(!later);
                _hotel.SetActive(later);
                foreach (var m in _walkers)
                {
                    // Ils marchent vers l'entrée et disparaissent dans le noir.
                    var at = m.home + Vector3.forward * Mathf.Max(0f, t - hill) * 1.15f;
                    m.f.root.gameObject.SetActive(!later && at.z < 26.9f);
                    m.f.root.localPosition = at;
                    StageKit.Walk(m.f, at.z * 3.6f + m.home.z, true, false);
                    Swing(m, t, m.home.z, 1f);
                    m.f.armLeft.localRotation = Quaternion.Euler(Mathf.Sin(at.z * 3.6f) * 16f, 0f, 0f);
                }
                // 1926 : les fenêtres s'allument une à une ; derrière l'une d'elles, on danse.
                foreach (var (r, at) in _windows) r.sharedMaterial = t - hotel > at ? _windowLit : _windowDark;
                float beat = (t - hotel) * 2.1f;
                _dancers.localPosition = new Vector3(5.2f + Mathf.Sin(beat) * 0.2f, 4.95f + Mathf.Abs(Mathf.Sin(beat * 1.5f)) * 0.05f, -0.09f);
                _dancers.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(beat) * 7f);
                _dancers.localScale = new Vector3(Mathf.Cos(beat * 0.5f) > 0f ? 1f : -1f, 1f, 1f);
            }
            else if (t < hotel) AnimateGallery(t);
            else AnimateWall(t - wall);
        }

        void AnimateGallery(float t)
        {
            Stage(_galleryStage);
            // Le premier lève sa lampe vers la paroi : l'or s'allume.
            float raise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - _gallery - 1.2f) / 1.4f));
            float c = t - _collapse;
            bool falling = c > 0f;
            _crew[0].f.armRight.localRotation = Quaternion.Euler(Mathf.Lerp(-35f, -88f, raise), 0f, 8f);
            _crew[0].f.head.localRotation = Quaternion.Euler(-10f * raise, 0f, 0f);
            float shine = raise * (falling ? Mathf.Clamp01(1f - c / 4.2f) : 1f);
            _veinLit.SetActive(shine > 0.35f && (!falling || Mathf.Repeat(c * 5f, 1f) < 0.8f));
            _veinGlow.intensity = 5f * shine;
            Glitter(t, shine);
            for (int i = 0; i < _crew.Count; i++)
            {
                var m = _crew[i];
                bool lit = c < m.outAt && !(falling && m.outAt - c < 0.5f && Mathf.Repeat(c * 9f, 1f) < 0.5f); // elle vacille avant de mourir
                m.lamp.enabled = m.flame.enabled = lit;
                Swing(m, t, i * 1.9f, falling ? 2.2f : 0.7f);
                if (i > 0) m.f.head.localRotation = Quaternion.Euler(falling ? -25f : 0f, falling ? 0f : 18f * Mathf.Clamp01(raise) * (i % 2 == 0 ? 1f : -1f), 0f);
                if (falling)
                {
                    // Ils se protègent la tête.
                    float duck = Mathf.Clamp01(c * 2f);
                    m.f.armLeft.localRotation = Quaternion.Euler(-150f * duck, 0f, 10f);
                    m.f.root.localPosition = m.home + Vector3.down * (0.22f * duck);
                    StageKit.Walk(m.f, 0f, false, false);
                }
                else { m.f.armLeft.localRotation = Quaternion.identity; m.f.root.localPosition = m.home; }
            }
            foreach (var (r, home, at) in _rocks)
            {
                float fall = Mathf.Clamp(c - at, 0f, 1f);
                r.gameObject.SetActive(falling && c > at);
                r.localPosition = new Vector3(home.x, Mathf.Max(r.localScale.y * 0.4f, 3f - 9.8f * 0.5f * fall * fall), home.z);
            }
        }

        void AnimateWall(float t)
        {
            Stage(_wallStage);
            // Trois coups de pioche ; à chaque coup un cercle de briques tombe et la lueur grandit.
            int struck = 0;
            foreach (var b in Blows) if (t >= b) struck++;
            foreach (var (b, home, blow, fly) in _bricks)
            {
                float u = t - Blows[blow];
                bool gone = u > 0f;
                if (!gone) { b.localPosition = home; b.localRotation = Quaternion.identity; continue; }
                float f = Mathf.Min(u, 0.9f);
                var p = home + new Vector3(fly.x * f, fly.y * f - 4.9f * f * f, fly.z * f);
                p.y = Mathf.Max(0.08f, p.y);
                b.localPosition = p;
                b.localRotation = Quaternion.Euler(fly.x * 400f * f, fly.y * 200f * f, 0f);
            }
            float last = Blows[^1];
            float glow = struck == 0 ? 0f : Mathf.Lerp(0.25f, 1f, (struck - 1) / 2f);
            _wallGlow.intensity = Mathf.Lerp(_wallGlow.intensity, glow * 9f, 0.2f) * (0.96f + 0.04f * Mathf.Sin(_t * 7f));

            // L'élan : le bras monte avant chaque coup, puis s'abat.
            float arm = -15f;
            foreach (var b in Blows)
            {
                float u = t - b;
                if (u > -0.7f && u <= -0.15f) arm = Mathf.Lerp(-15f, -165f, Mathf.SmoothStep(0f, 1f, (u + 0.7f) / 0.55f));
                else if (u > -0.15f && u <= 0f) arm = Mathf.Lerp(-165f, -70f, (u + 0.15f) / 0.15f);
                else if (u > 0f && u < 0.3f) arm = Mathf.Lerp(-70f, -15f, u / 0.3f);
            }
            _valcourt.armRight.localRotation = Quaternion.Euler(arm, 0f, 0f);
            _valcourt.armLeft.localRotation = Quaternion.identity;
            // Il baisse la pioche, se penche vers la lumière... puis tourne la tête vers nous, et sourit.
            float turn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - last - 1.8f) / 1.1f));
            _valcourt.root.localRotation = Quaternion.Euler(0f, 98f * turn, 0f);
            _valcourt.head.localRotation = Quaternion.Euler(0f, 62f * turn, 0f);
            Glitter(_t, glow);
            _faceLight.intensity = 1.3f * turn * (0.9f + 0.1f * Mathf.Sin(_t * 6f));
            _smile.SetActive(t > last + 2.9f);
        }

        /// <summary>Où est la caméra, et son champ.</summary>
        public (Vector3 position, Quaternion rotation) Camera(float t, out float fov)
        {
            if (t >= _wallAt)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - _wallAt - 4.2f) / 2.5f));
                fov = Mathf.Lerp(Mathf.Lerp(46f, 42f, (t - _wallAt) / 4f), 22f, k);
                var look = Vector3.Lerp(_wallStage.transform.TransformPoint(new Vector3(0.05f, 1.55f, 1.2f)), _valcourt.head.position, k);
                return (_wallCam.position, Quaternion.LookRotation(look - _wallCam.position));
            }
            if (t >= _gallery && t < _hotelAt)
            {
                float c = t - _collapse, shake = c > 0f ? 0.05f * Mathf.Clamp01(c * 3f) : 0.004f;
                var off = new Vector3(Mathf.PerlinNoise(t * 22f, 1f) - 0.5f, Mathf.PerlinNoise(2f, t * 25f) - 0.5f, 0f) * (shake * 2f);
                fov = 56f;
                off += _galleryCam.forward * (0.3f * Mathf.Min(t - _gallery, 7f)); // on avance dans la galerie
                return (_galleryCam.position + off, _galleryCam.rotation * Quaternion.Euler(off.y * 40f, off.x * 40f, off.x * 30f));
            }
            if (t >= SignAt && t < _gallery)
            {
                fov = Mathf.Lerp(42f, 39f, (t - SignAt) / 1.5f);
                return (_signCam.position, _signCam.rotation);
            }
            // La colline : exactement le même cadre et la même avancée en 1911 et en 1926.
            fov = 44f;
            float walk = t >= _hotelAt ? t - _hotelAt : Mathf.Max(0f, t - _hillAt);
            return (_hillCam.position + _hillCam.forward * (0.55f * walk), _hillCam.rotation);
        }
    }
}
