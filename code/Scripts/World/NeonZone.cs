using System.Collections.Generic;
using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Une zone de néons du parking (Level 6). Les néons grésillent un peu ; quand la zone « tombe »
    /// (GameManager.DarkZones), ils clignotent une seconde puis s'éteignent. Le disjoncteur général les rallume.
    /// Une zone éteinte, c'est le territoire du Gardien.
    /// </summary>
    public class NeonZone : MonoBehaviour
    {
        [Tooltip("Numéro de la zone (bit dans GameManager.DarkZones).")]
        public int index;
        [Tooltip("Volume couvert par la zone (en coordonnées du monde).")]
        public Bounds bounds;
        public AudioSource buzz;

        public static readonly List<NeonZone> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        Light[] _lights;
        float[] _base;
        Renderer[] _tubes;
        bool _tubesLit = true;
        float _darkSince = -10f;
        bool _wasDark;

        void Awake()
        {
            _lights = GetComponentsInChildren<Light>(true);
            _base = new float[_lights.Length];
            for (int i = 0; i < _lights.Length; i++) _base[i] = _lights[i].intensity;
            var tubes = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (LampGlow.IsBulb(r)) tubes.Add(r);
            _tubes = tubes.ToArray();
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public bool IsDarkNow
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && (gm.DarkZones.Value & (1 << index)) != 0;
            }
        }

        /// <summary>
        /// Vrai si cette position est dans le noir : une zone éteinte, ou hors des zones de néons
        /// (rampes et escaliers, seulement éclairés par les veilleuses de secours).
        /// </summary>
        public static bool IsDark(Vector3 position)
        {
            foreach (var z in All)
                if (z != null && z.bounds.Contains(position)) return z.IsDarkNow;
            return true;
        }

        /// <summary>La zone qui contient cette position, ou null.</summary>
        public static NeonZone At(Vector3 position)
        {
            foreach (var z in All)
                if (z != null && z.bounds.Contains(position)) return z;
            return null;
        }

        void Update()
        {
            bool dark = IsDarkNow;
            if (dark != _wasDark)
            {
                _wasDark = dark;
                if (dark) _darkSince = Time.time;
                if (buzz != null) buzz.PlayOneShot(ProceduralAudio.LeverDeparture(), dark ? 0.7f : 0.4f);
            }
            float t = Time.time + index * 3.1f;
            bool lit;
            float factor;
            if (dark)
            {
                // Une seconde d'agonie : les tubes clignotent, puis plus rien.
                float since = Time.time - _darkSince;
                lit = since < 1.1f && Mathf.PerlinNoise(Time.time * 18f, index) > 0.5f;
                factor = lit ? 0.6f : 0f;
            }
            else
            {
                // Toutes les 7 s environ, un tube grésille ; le reste du temps, la lumière bourdonne à peine.
                bool stutter = Mathf.Repeat(t, 7f) < 0.35f;
                float n = Mathf.PerlinNoise(Time.time * (stutter ? 25f : 3f), index * 0.7f);
                lit = !stutter || n > 0.35f;
                factor = lit ? 0.9f + n * 0.1f : 0.08f;
            }
            for (int i = 0; i < _lights.Length; i++)
            {
                if (_lights[i] == null) continue;
                _lights[i].enabled = factor > 0.01f;
                _lights[i].intensity = _base[i] * factor;
            }
            if (lit == _tubesLit) return;
            _tubesLit = lit;
            foreach (var r in _tubes) LampGlow.SetLit(r, lit);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 0.9f, 1f, 0.3f);
            Gizmos.DrawWireCube(bounds.center, bounds.size);
        }
    }
}
