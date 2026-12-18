using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Sons du Level 9 (le Balcon et la Cabine de projection), générés par le code : « chut » chuchoté, cliquetis du
    /// projecteur, bande-son étouffée du film (orchestre lointain), pellicule qui claque, feu de nitrate, extincteur.
    /// Un fichier du même nom dans Resources/Sons les remplace.
    /// </summary>
    public static class CinemaSounds
    {
        const int Rate = 22050;
        static AudioClip _shush, _projector, _film, _clatter, _fire, _hiss;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _shush = _projector = _film = _clatter = _fire = _hiss = null;

        static AudioClip Make(string name, float[] data, float gain = 0.9f)
        {
            float peak = 0.0001f;
            foreach (var s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * gain;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(System.Random rng) => (float)rng.NextDouble() * 2f - 1f;

        /// <summary>« Chhhut » : un souffle aigu filtré, qui monte puis s'éteint.</summary>
        public static AudioClip Shush()
        {
            if (_shush != null) return _shush;
            var custom = ProceduralAudio.Custom("Chut");
            if (custom != null) return _shush = custom;
            var data = new float[(int)(Rate * 0.9f)];
            var rng = new System.Random(5);
            float lp = 0f, prev = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float env = Mathf.Clamp01(x / 0.12f) * Mathf.Clamp01((0.9f - x) / 0.5f);
                float n = Noise(rng);
                lp += (n - lp) * 0.55f;           // garde les aigus (le « ch »)
                float hp = lp - prev;             // retire les graves
                prev = lp;
                data[i] = hp * env * (x < 0.05f ? x / 0.05f * 0.4f : 1f);
            }
            return _shush = Make("Chut", data, 0.7f);
        }

        /// <summary>Le projecteur 35 mm qui tourne : la griffe qui entraîne la pellicule (24 fois par seconde) et le moteur.</summary>
        public static AudioClip ProjectorLoop()
        {
            if (_projector != null) return _projector;
            var custom = ProceduralAudio.Custom("Projecteur");
            if (custom != null) return _projector = custom;
            var data = new float[Rate * 2];
            var rng = new System.Random(9);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float phase = x * 24f % 1f;
                float tick = (Noise(rng) * 0.7f + Mathf.Sin(2f * Mathf.PI * 1900f * x) * 0.3f) * Mathf.Exp(-phase * 60f);
                float motor = Mathf.Sin(2f * Mathf.PI * 96f * x) * 0.18f + Mathf.Sin(2f * Mathf.PI * 192f * x) * 0.06f;
                data[i] = tick * 0.8f + motor + Noise(rng) * 0.03f;
            }
            return _projector = Make("Projecteur", data, 0.6f);
        }

        /// <summary>La bande-son du film, étouffée par la distance : un accord d'orchestre qui ondule, avec du souffle.</summary>
        public static AudioClip FilmLoop()
        {
            if (_film != null) return _film;
            var custom = ProceduralAudio.Custom("Film1957");
            if (custom != null) return _film = custom;
            var data = new float[Rate * 8];
            var rng = new System.Random(57);
            float[] notes = { 196f, 246.9f, 293.7f, 392f, 220f, 261.6f, 329.6f, 440f };
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                int chord = x < 4f ? 0 : 4;
                float s = 0f;
                for (int k = 0; k < 4; k++)
                {
                    float f = notes[chord + k] * (1f + Mathf.Sin(x * 5f + k) * 0.003f);
                    s += Mathf.Sin(2f * Mathf.PI * f * x) * (0.6f + 0.4f * Mathf.Sin(x * 0.9f + k * 1.3f));
                }
                float swell = 0.6f + 0.4f * Mathf.Sin(x / 8f * Mathf.PI * 2f);
                float fade = Mathf.Clamp01(x / 0.3f) * Mathf.Clamp01((8f - x) / 0.3f);
                lp += (s * swell * fade - lp) * 0.08f; // étouffé (derrière l'écran, très loin)
                data[i] = lp + Noise(rng) * 0.02f;
            }
            return _film = Make("Film1957", data, 0.5f);
        }

        /// <summary>La pellicule qui claque dans le couloir du projecteur.</summary>
        public static AudioClip Clatter()
        {
            if (_clatter != null) return _clatter;
            var custom = ProceduralAudio.Custom("Pellicule");
            if (custom != null) return _clatter = custom;
            var data = new float[(int)(Rate * 1.2f)];
            var rng = new System.Random(31);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float rate = Mathf.Lerp(30f, 6f, x / 1.2f); // le bout de pellicule qui fouette de moins en moins vite
                float phase = x * rate % 1f;
                data[i] = (Noise(rng) * 0.8f + Mathf.Sin(2f * Mathf.PI * 1400f * x) * 0.2f) * Mathf.Exp(-phase * 40f) * Mathf.Clamp01((1.2f - x) / 0.4f);
            }
            return _clatter = Make("Pellicule", data);
        }

        /// <summary>Pellicule au nitrate qui brûle : crépitements et souffle.</summary>
        public static AudioClip FireLoop()
        {
            if (_fire != null) return _fire;
            var custom = ProceduralAudio.Custom("FeuNitrate");
            if (custom != null) return _fire = custom;
            var data = new float[Rate * 3];
            var rng = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float n = Noise(rng);
                lp += (n - lp) * 0.05f;
                float crack = rng.NextDouble() < 0.0015 ? Noise(rng) * 3f : 0f;
                data[i] = lp * 1.5f + crack + n * 0.05f;
            }
            for (int i = 1; i < data.Length; i++) if (Mathf.Abs(data[i]) > 1f) data[i] *= 0.6f;
            return _fire = Make("FeuNitrate", data, 0.7f);
        }

        /// <summary>L'extincteur à eau : un long « pschhh ».</summary>
        public static AudioClip Hiss()
        {
            if (_hiss != null) return _hiss;
            var custom = ProceduralAudio.Custom("Extincteur");
            if (custom != null) return _hiss = custom;
            var data = new float[Rate * 2];
            var rng = new System.Random(13);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / 2f / Rate;
                data[i] = Noise(rng) * Mathf.Clamp01(x / 0.05f) * Mathf.Clamp01((1f - x) / 0.4f);
            }
            return _hiss = Make("Extincteur", data, 0.6f);
        }
    }
}
