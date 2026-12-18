using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Les fils téléphoniques de la Standardiste (chez chaque joueur, purement visuel) : ils partent de son dos
    /// et filent jusqu'aux murs les plus proches. Assise, ils pendent mollement ; debout, ils se tendent ;
    /// quand elle attrape quelqu'un, une partie des fils s'enroule autour de lui.
    /// </summary>
    public class OperatorWires : MonoBehaviour
    {
        public enum Mode { Hidden, Seated, Taut }

        [Tooltip("Point de départ des fils (milieu du dos).")]
        public Transform origin;
        public Material material;
        public int count = 12;
        public float maxLength = 9f;
        public float width = 0.012f;

        LineRenderer[] _lines;
        Vector3[] _dirs, _ends, _targets;
        Mode _mode = Mode.Seated;
        float _refresh, _wrapUntil;
        Vector3 _wrapAt;
        const int Segments = 10;

        void Awake()
        {
            if (origin == null) origin = transform;
            _lines = new LineRenderer[count];
            _dirs = new Vector3[count];
            _ends = new Vector3[count];
            _targets = new Vector3[count];
            var rng = new System.Random(1957);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Fil " + (i + 1));
                go.transform.SetParent(transform, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = Segments + 1;
                lr.useWorldSpace = true;
                lr.widthMultiplier = width;
                lr.sharedMaterial = material;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                lr.numCapVertices = 0;
                _lines[i] = lr;
                // Vers l'arrière et les côtés, un peu vers le haut ou le bas (local : -z = dos).
                float yaw = 180f + (float)(rng.NextDouble() * 2 - 1) * 110f;
                float pitch = (float)(rng.NextDouble() * 2 - 1) * 45f;
                _dirs[i] = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
            }
        }

        public void SetMode(Mode mode) => _mode = mode;

        /// <summary>Elle attrape quelqu'un : la moitié des fils s'enroule autour de lui un instant.</summary>
        public void Wrap(Vector3 at)
        {
            _wrapAt = at;
            _wrapUntil = Time.time + 1.6f;
            _refresh = 0f;
        }

        void LateUpdate()
        {
            bool visible = _mode != Mode.Hidden;
            foreach (var lr in _lines) if (lr.enabled != visible) lr.enabled = visible;
            if (!visible) return;

            var from = origin.position;
            _refresh -= Time.deltaTime;
            if (_refresh <= 0f)
            {
                _refresh = 0.35f;
                for (int i = 0; i < count; i++)
                {
                    if (Time.time < _wrapUntil && i % 2 == 0)
                    {
                        float a = i * 0.9f;
                        _targets[i] = _wrapAt + new Vector3(Mathf.Cos(a) * 0.25f, 0.5f + (i % 5) * 0.25f, Mathf.Sin(a) * 0.25f);
                        continue;
                    }
                    var dir = transform.rotation * _dirs[i];
                    _targets[i] = Physics.Raycast(from, dir, out var hit, maxLength, ~0, QueryTriggerInteraction.Ignore)
                        ? hit.point
                        : from + dir * 1.1f + Vector3.down * 0.9f; // rien d'assez près : le fil pend
                }
            }

            float sagFactor = _mode == Mode.Seated ? 0.12f : 0.03f;
            for (int i = 0; i < count; i++)
            {
                // Les bouts glissent vers leur nouvel accroche (sauf au premier affichage).
                _ends[i] = _ends[i] == Vector3.zero ? _targets[i] : Vector3.Lerp(_ends[i], _targets[i], 1f - Mathf.Exp(-Time.deltaTime * 8f));
                var to = _ends[i];
                float len = Vector3.Distance(from, to);
                var mid = (from + to) / 2f + Vector3.down * (len * sagFactor + 0.05f);
                var lr = _lines[i];
                for (int k = 0; k <= Segments; k++)
                {
                    float t = k / (float)Segments;
                    // Courbe de Bézier (le fil tombe un peu entre son dos et le mur), légère vibration quand il est tendu.
                    var p = (1 - t) * (1 - t) * from + 2 * (1 - t) * t * mid + t * t * to;
                    if (_mode == Mode.Taut) p += Vector3.up * Mathf.Sin(Time.time * 23f + i + t * 9f) * 0.006f * Mathf.Sin(Mathf.PI * t);
                    lr.SetPosition(k, p);
                }
            }
        }
    }
}
