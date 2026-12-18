using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{

    /// <summary>
    /// L'aile cachée du Level 8 : ses zones, ses accessoires, et tout ce qui se voit et s'entend sur chaque PC
    /// (la toile qui ondule puis s'enroule, les lampes de mineur, la bibliothèque, la lumière qui baisse, le fantôme).
    /// </summary>
    public class MineWing : MonoBehaviour
    {
        [Header("Zones")]
        public Bounds bounds;
        public Bounds corridor, council, archives;

        [Header("Accessoires")]
        public WingProp rope;
        public WingProp[] spots, hooks;
        public WingProp cabinetPiece, mineDisk;
        public Transform ingotPoint;
        public Transform[] spiderNests;

        [Header("La toile de la montagne")]
        [Tooltip("La toile (accrochée par le haut) : un quad de 1 m mis à l'échelle.")]
        public Transform canvas;
        public Transform roller;
        public Collider canvasCollider;
        public Vector2 canvasSize = new(3.4f, 3.5f);

        [Header("Les lampes et la bibliothèque")]
        public Transform[] lamps;
        public GameObject[] flames;
        public Transform bookcase;
        public Vector3 bookcaseOffset = new(1.85f, 0f, 0f);

        [Header("Le fantôme du directeur")]
        public HumanRig ghost;
        public Light ghostLight;
        public Transform[] ghostFrom, ghostTo;

        Mesh _mesh;
        Vector3[] _vertices;
        Material _canvasMat;
        float _rolled, _slide, _dim = 1f;
        Vector3 _bookcaseHome;
        bool _wasOpen, _wasBookcase;
        readonly List<(Light light, FlickeringLight flicker, float intensity)> _lights = new();
        Renderer[] _ghostRenderers;
        MaterialPropertyBlock _block;
        Color[] _ghostColors;
        float _ghostSeen = -100f;
        Vector3 _ghostLast;

        const int Cells = 16;

        void Awake()
        {
            BuildCanvas();
            _bookcaseHome = bookcase.localPosition;
            _ghostRenderers = ghost.GetComponentsInChildren<Renderer>(true);
            _block = new MaterialPropertyBlock();
            _ghostColors = System.Array.ConvertAll(_ghostRenderers, r => r.sharedMaterial.GetColor("_BaseColor"));
            ghost.gameObject.SetActive(false);
            ghostLight.enabled = false;
            foreach (var f in flames) f.SetActive(false);
        }

        void Start()
        {
            foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include))
                if (l != ghostLight && bounds.Contains(l.transform.position))
                    _lights.Add((l, l.GetComponent<FlickeringLight>(), l.intensity));
        }

        void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_canvasMat != null) Destroy(_canvasMat);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool here = gm != null && gm.Phase.Value == GamePhase.Exploration && LevelLayout.Instance != null && LevelLayout.Instance.wing == this;
            UpdateHints(here && !gm.WingOpen.Value ? gm.WingHint.Value : 0);
            UpdateCanvas(here && gm.WingOpen.Value);
            UpdateLamps(gm, here);
            UpdateBookcase(here && gm.BookcaseOpen.Value);
            UpdateLights(here && gm.MineDiskTaken.Value);
            UpdateGhost(gm, here);
        }

        // --- Les indices, quand l'équipe cherche depuis trop longtemps ---

        float _gustBoost = 1f, _nextCreak;
        Light _ropeGlow;

        /// <summary>1 : la toile bouge plus fort ; 2 : la corde grince de temps en temps ; 3 : une petite lueur sur la corde.</summary>
        void UpdateHints(int hint)
        {
            _gustBoost = Mathf.MoveTowards(_gustBoost, hint >= 1 ? 1.9f : 1f, Time.deltaTime * 0.5f);
            if (hint >= 2 && Time.time >= _nextCreak)
            {
                _nextCreak = Time.time + Random.Range(9f, 14f);
                ProceduralAudio.PlayVaried(CostumeSounds.Creak(), rope.transform.position + Vector3.up, 0.6f, 2f, 18f);
            }
            if (hint >= 3 && _ropeGlow == null)
            {
                _ropeGlow = new GameObject("Lueur de la corde").AddComponent<Light>();
                _ropeGlow.transform.SetParent(transform, false);
                _ropeGlow.transform.position = rope.transform.position + Vector3.up * 1.5f + Vector3.back * 0.4f;
                _ropeGlow.type = LightType.Point;
                _ropeGlow.color = new Color(1f, 0.8f, 0.5f);
                _ropeGlow.range = 2.6f;
                _ropeGlow.shadows = LightShadows.None;
            }
            if (_ropeGlow == null) return;
            _ropeGlow.enabled = hint >= 3;
            _ropeGlow.intensity = 1.1f + 0.5f * Mathf.Sin(Time.time * 1.7f);
        }

        // --- La toile : une grille qu'un courant d'air fait onduler ; levée, elle s'enroule sur sa barre ---

        void BuildCanvas()
        {
            _vertices = new Vector3[(Cells + 1) * (Cells + 1)];
            var uv = new Vector2[_vertices.Length];
            var tris = new List<int>();
            for (int y = 0; y <= Cells; y++)
            for (int x = 0; x <= Cells; x++)
            {
                int i = y * (Cells + 1) + x;
                uv[i] = new Vector2(x / (float)Cells, y / (float)Cells);
                if (x == Cells || y == Cells) continue;
                tris.AddRange(new[] { i, i + Cells + 1, i + 1, i + 1, i + Cells + 1, i + Cells + 2 });
            }
            _mesh = new Mesh { name = "Toile de la montagne" };
            WaveCanvas();
            _mesh.uv = uv;
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateNormals();
            canvas.localScale = Vector3.one;
            canvas.localPosition -= Vector3.up * (canvasSize.y / 2f);
            canvas.GetComponent<MeshFilter>().sharedMesh = _mesh;
            var r = canvas.GetComponent<MeshRenderer>();
            _canvasMat = new Material(r.sharedMaterial);
            r.sharedMaterial = _canvasMat;
        }

        void WaveCanvas()
        {
            float height = canvasSize.y * (1f - 0.9f * _rolled), t = Time.time;
            // Le courant d'air arrive par bouffées.
            float gust = 0.35f + 0.65f * Mathf.PerlinNoise(t * 0.35f, 4.2f);
            gust *= _gustBoost;
            for (int y = 0; y <= Cells; y++)
            for (int x = 0; x <= Cells; x++)
            {
                float u = x / (float)Cells, v = y / (float)Cells, loose = 1f - v;
                float wave = Mathf.Sin(u * 7f + t * 2.1f + v * 3f) * 0.05f + Mathf.Sin(u * 3f - t * 1.4f) * 0.06f;
                _vertices[y * (Cells + 1) + x] = new Vector3((u - 0.5f) * canvasSize.x, canvasSize.y - height * loose, -0.08f * gust * loose * (1f - _rolled) + wave * gust * loose);
            }
            _mesh.vertices = _vertices;
        }

        void UpdateCanvas(bool open)
        {
            if (open && !_wasOpen) AudioSource.PlayClipAtPoint(CostumeSounds.Winch(), canvas.position + Vector3.up * 2f, 0.8f);
            _wasOpen = open;
            _rolled = Mathf.MoveTowards(_rolled, open ? 1f : 0f, Time.deltaTime * 0.4f);
            WaveCanvas();
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            // La toile s'enroule par le bas : on ne voit plus que le haut du décor.
            float shown = 1f - 0.9f * _rolled;
            _canvasMat.SetTextureScale("_BaseMap", new Vector2(1f, shown));
            _canvasMat.SetTextureOffset("_BaseMap", new Vector2(0f, 1f - shown));
            roller.localPosition = new Vector3(0f, canvasSize.y * (1f - shown), -0.02f);
            float thick = 0.07f + 0.14f * _rolled;
            roller.localScale = new Vector3(thick, roller.localScale.y, thick);
            canvasCollider.enabled = _rolled < 0.6f;
        }

        void UpdateLamps(GameManager gm, bool here)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                int state = here ? gm.LampState(i) : 0;
                Transform at = null;
                if (state == 1 && gm.LampSpot(i) < spots.Length) at = spots[gm.LampSpot(i)].lampPoint;
                else if (state >= 2 && state <= 4) at = hooks[state - 2].lampPoint;
                if (lamps[i].gameObject.activeSelf != (at != null)) lamps[i].gameObject.SetActive(at != null);
                if (at != null) lamps[i].SetPositionAndRotation(at.position, at.rotation);
                bool lit = here && gm.BookcaseOpen.Value;
                if (flames[i].activeSelf != lit) flames[i].SetActive(lit);
            }
        }

        void UpdateBookcase(bool open)
        {
            if (open && !_wasBookcase) AudioSource.PlayClipAtPoint(CostumeSounds.Creak(), bookcase.position + Vector3.up, 1f);
            _wasBookcase = open;
            _slide = Mathf.MoveTowards(_slide, open ? 1f : 0f, Time.deltaTime * 0.45f);
            bookcase.localPosition = _bookcaseHome + bookcaseOffset * Mathf.SmoothStep(0f, 1f, _slide);
        }

        void UpdateLights(bool dark)
        {
            float target = dark ? 0.3f : 1f;
            if (Mathf.Approximately(_dim, target)) return;
            _dim = Mathf.MoveTowards(_dim, target, Time.deltaTime * 0.5f);
            foreach (var (light, flicker, intensity) in _lights)
            {
                if (light == null) continue;
                if (flicker != null) flicker.baseIntensity = intensity * _dim;
                else light.intensity = intensity * _dim;
            }
        }

        // --- Le fantôme du directeur : trois apparitions de trois secondes, il ne touche personne ---

        void UpdateGhost(GameManager gm, bool here)
        {
            int show = here ? gm.GhostShow.Value : 0;
            float t = here ? gm.ServerNow - gm.GhostAt.Value : 100f;
            bool on = show > 0 && show <= ghostFrom.Length && t >= 0f && t < GameManager.GhostDuration;
            if (ghost.gameObject.activeSelf != on) ghost.gameObject.SetActive(on);
            ghostLight.enabled = on;
            if (!on) return;

            Vector3 from = ghostFrom[show - 1].position, to = ghostTo[show - 1].position;
            float k = t / GameManager.GhostDuration;
            var at = Vector3.Lerp(from, to, k);
            bool walks = (to - from).sqrMagnitude > 0.1f;
            if (!Mathf.Approximately(_ghostSeen, gm.GhostAt.Value))
            {
                _ghostSeen = gm.GhostAt.Value;
                _ghostLast = at;
                ProceduralAudio.PlayVaried(ProceduralAudio.Gasp(), at + Vector3.up * 1.6f, 0.9f, 3f, 25f);
            }
            ghost.transform.SetPositionAndRotation(at, ghostFrom[show - 1].rotation);
            float dist = Vector3.Distance(at, _ghostLast);
            _ghostLast = at;
            ghost.Animate(walks ? RigPose.Marche : RigPose.Debout, walks ? Vector3.Distance(from, to) / GameManager.GhostDuration : 0f, walks ? dist : 0f);
            // Il se forme, tremble un peu, et se dissout.
            float alpha = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((GameManager.GhostDuration - t) / 0.8f) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 12f, 1f));
            for (int i = 0; i < _ghostRenderers.Length; i++)
            {
                var c = _ghostColors[i];
                c.a *= alpha;
                _block.SetColor("_BaseColor", c);
                _ghostRenderers[i].SetPropertyBlock(_block);
            }
            ghostLight.transform.position = at + Vector3.up * 1.3f + ghost.transform.forward * 0.5f;
            ghostLight.intensity = 1.6f * alpha;
        }
    }
}
