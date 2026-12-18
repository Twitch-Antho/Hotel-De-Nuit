using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le standard du Level 7 (image forte de Claude Design) : quand un téléphone sonne dans l'hôtel, une vague de voyants
    /// orange court de gauche à droite en 0,8 s, et les fils noirs qui partent du panneau se tendent d'un coup.
    /// Elle sait où ça sonne. Entre deux sonneries, quelques voyants clignotent et les fils pendent.
    /// </summary>
    public class SwitchboardWave : MonoBehaviour
    {
        [Tooltip("Tous les voyants, rangés ou non.")]
        public Renderer[] leds;
        [Tooltip("Départ (panneau) et arrivée (murs, plafond) de chaque fil, dans le repère du standard.")]
        public Vector3[] wireFrom, wireTo;
        public Material wireMaterial;
        public float waveTime = 0.8f;
        [Tooltip("Lueur du panneau : elle court avec la vague.")]
        public Light glow;

        const int Segments = 12;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color Amber = new(1f, 0.42f, 0.06f); // #FFAE42 allumé
        LineRenderer[] _wires;
        bool[] _on;
        float _glowBase;
        Vector3 _glowHome, _size;
        MaterialPropertyBlock _block;
        float _next, _wave = -1f, _tight, _min, _max;
        int _rings = -1, _phone = -1;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            int n = leds != null ? leds.Length : 0;
            _on = new bool[n];
            if (n > 0 && leds[0] != null) _size = leds[0].transform.localScale;
            if (glow != null) { _glowBase = glow.intensity; _glowHome = glow.transform.localPosition; }
            _min = float.MaxValue;
            _max = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (leds[i] == null) continue;
                _on[i] = i % 3 == 0;
                leds[i].enabled = _on[i];
                float x = transform.InverseTransformPoint(leds[i].transform.position).x;
                _min = Mathf.Min(_min, x);
                _max = Mathf.Max(_max, x);
            }
            _wires = new LineRenderer[wireFrom != null ? wireFrom.Length : 0];
            for (int i = 0; i < _wires.Length; i++)
            {
                var go = new GameObject("Fil du standard");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = Segments + 1;
                line.widthMultiplier = 0.011f;
                line.sharedMaterial = wireMaterial;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _wires[i] = line;
            }
            Wires(0f);
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 45f * 45f) return;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                int phone = gm.RingingPhone.Value, rings = gm.Rings.Value;
                if (phone >= 0 && (phone != _phone || rings != _rings)) _wave = 0f;
                _phone = phone;
                _rings = rings;
            }

            if (_wave >= 0f)
            {
                _wave += Time.deltaTime / waveTime;
                // Le front de la vague, de gauche à droite pour qui regarde le panneau ; une traîne derrière lui.
                for (int i = 0; i < leds.Length; i++)
                {
                    if (leds[i] == null) continue;
                    float x = 1f - Mathf.InverseLerp(_min, _max, transform.InverseTransformPoint(leds[i].transform.position).x);
                    float behind = _wave * 1.35f - x;
                    float glow = behind is >= 0f and < 0.35f ? 1f - behind / 0.35f : 0f;
                    Show(i, glow);
                }
                if (glow != null)
                {
                    glow.intensity = _glowBase * (1f + 5f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_wave)));
                    var at = _glowHome;
                    at.x = Mathf.Lerp(_max, _min, _wave);
                    glow.transform.localPosition = at;
                }
                if (_wave >= 1f)
                {
                    if (glow != null) { glow.intensity = _glowBase; glow.transform.localPosition = _glowHome; }
                    _wave = -1f;
                    for (int i = 0; i < leds.Length; i++) Show(i, 0f);
                }
            }
            else if (Time.time >= _next)
            {
                _next = Time.time + Random.Range(0.05f, 0.2f);
                int i = Random.Range(0, leds.Length);
                _on[i] = !_on[i] && Random.value < 0.4f;
                Show(i, 0f);
            }

            float tight = Mathf.MoveTowards(_tight, _wave >= 0f ? 1f : 0f, Time.deltaTime * (_wave >= 0f ? 9f : 0.7f));
            if (tight <= 0f && _tight <= 0f) return;
            _tight = tight;
            Wires(tight);
        }

        void Show(int i, float glow)
        {
            var r = leds[i];
            if (r == null) return;
            r.enabled = _on[i] || glow > 0.02f;
            r.transform.localScale = _size * (1f + glow * 0.9f);
            if (glow <= 0.02f) { r.SetPropertyBlock(null); return; }
            _block.SetColor(Emission, Amber * (2f + glow * 7f));
            r.SetPropertyBlock(_block);
        }

        /// <summary>tight : 0 = les fils pendent, 1 = tendus comme des cordes, qui vibrent.</summary>
        void Wires(float tight)
        {
            for (int i = 0; i < _wires.Length; i++)
            {
                Vector3 a = wireFrom[i], b = wireTo[i];
                float sag = Mathf.Lerp(Vector3.Distance(a, b) * 0.16f, 0.02f, tight);
                for (int k = 0; k <= Segments; k++)
                {
                    float t = k / (float)Segments;
                    var p = Vector3.Lerp(a, b, t) + Vector3.down * (4f * t * (1f - t) * sag);
                    if (tight > 0.05f) p += Vector3.up * (Mathf.Sin(Time.time * 70f + i * 1.3f) * 0.008f * tight * Mathf.Sin(Mathf.PI * t));
                    _wires[i].SetPosition(k, p);
                }
            }
        }
    }
}
