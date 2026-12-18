using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Sons du Level 7 (la Direction), générés par le code : sonnerie de téléphone à cloches de 1957,
    /// combiné qu'on décroche, fiche du standard, fils qui sifflent dans les murs, machine à écrire,
    /// tube pneumatique. Un fichier du même nom dans Resources/Sons les remplace.
    /// </summary>
    public static class DirectionSounds
    {
        const int Rate = 22050;
        static AudioClip _ring, _pickup, _plug, _wires, _typewriter, _pneumatic, _breath, _clock;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _ring = _pickup = _plug = _wires = _typewriter = _pneumatic = _breath = _clock = null;

        static AudioClip Make(string name, float[] data)
        {
            float peak = 0.0001f;
            foreach (var s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.9f;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Une sonnerie : deux cloches frappées très vite par le marteau (≈ 1,4 s).</summary>
        public static AudioClip Ring()
        {
            if (_ring != null) return _ring;
            var custom = ProceduralAudio.Custom("Telephone_Sonnerie");
            if (custom != null) return _ring = custom;
            var data = new float[(int)(Rate * 1.5f)];
            var rng = new System.Random(57);
            // Le marteau frappe ~22 fois par seconde, alternativement les deux cloches.
            for (int hit = 0; hit < 30; hit++)
            {
                int at = (int)(hit / 22f * Rate);
                float f = hit % 2 == 0 ? 1180f : 1420f;
                float amp = 0.7f + (float)rng.NextDouble() * 0.3f;
                for (int k = 0; k < Rate / 3 && at + k < data.Length; k++)
                {
                    float x = k / (float)Rate;
                    float env = Mathf.Exp(-x * 9f) * amp;
                    data[at + k] += (Mathf.Sin(2f * Mathf.PI * f * x) + 0.45f * Mathf.Sin(2f * Mathf.PI * f * 2.76f * x) + 0.2f * Mathf.Sin(2f * Mathf.PI * f * 5.4f * x)) * env;
                }
            }
            // Fin de la sonnerie : les cloches résonnent.
            for (int i = (int)(Rate * 1.36f); i < data.Length; i++) data[i] *= Mathf.Clamp01(1f - (i - Rate * 1.36f) / (Rate * 0.14f));
            return _ring = Make("Sonnerie", data);
        }

        /// <summary>Le combiné qu'on soulève : déclic de la fourche, petite cloche étouffée.</summary>
        public static AudioClip Pickup()
        {
            if (_pickup != null) return _pickup;
            var data = new float[Rate / 2];
            var rng = new System.Random(3);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                data[i] = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-x * 90f) * 0.8f
                          + Mathf.Sin(2f * Mathf.PI * 1300f * x) * Mathf.Exp(-x * 30f) * 0.15f;
            }
            return _pickup = Make("Combine", data);
        }

        /// <summary>Une fiche qu'on enfonce (ou qu'on retire) dans le standard.</summary>
        public static AudioClip Plug()
        {
            if (_plug != null) return _plug;
            var data = new float[Rate / 4];
            var rng = new System.Random(8);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float click = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-x * 160f);
                float second = x > 0.04f ? ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-(x - 0.04f) * 220f) * 0.6f : 0f;
                data[i] = click + second + Mathf.Sin(2f * Mathf.PI * 2400f * x) * Mathf.Exp(-x * 80f) * 0.2f;
            }
            return _plug = Make("Fiche", data);
        }

        /// <summary>Les fils qui glissent dans les murs : sifflement rêche et crépitement (≈ 2 s).</summary>
        public static AudioClip Wires()
        {
            if (_wires != null) return _wires;
            var data = new float[Rate * 2];
            var rng = new System.Random(13);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)data.Length;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += 0.25f * (w - lp);
                float env = Mathf.Sin(Mathf.PI * x);
                data[i] = (w - lp) * 0.5f * env;
                if (rng.NextDouble() < 0.004) data[i] += ((float)rng.NextDouble() * 2f - 1f) * 0.9f * env;
            }
            return _wires = Make("Fils", data);
        }

        /// <summary>Une rafale de frappes de machine à écrire, puis la cloche de fin de ligne.</summary>
        public static AudioClip Typewriter()
        {
            if (_typewriter != null) return _typewriter;
            var data = new float[Rate * 3];
            var rng = new System.Random(21);
            float t = 0.05f;
            while (t < 2.4f)
            {
                int at = (int)(t * Rate);
                float amp = 0.5f + (float)rng.NextDouble() * 0.5f;
                for (int k = 0; k < 900 && at + k < data.Length; k++)
                {
                    float x = k / (float)Rate;
                    data[at + k] += (((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-x * 260f) + Mathf.Sin(2f * Mathf.PI * 380f * x) * Mathf.Exp(-x * 120f) * 0.4f) * amp;
                }
                t += 0.07f + (float)rng.NextDouble() * 0.12f + (rng.NextDouble() < 0.12 ? 0.3f : 0f);
            }
            int bell = (int)(2.55f * Rate);
            for (int k = 0; k + bell < data.Length; k++)
            {
                float x = k / (float)Rate;
                data[bell + k] += Mathf.Sin(2f * Mathf.PI * 2100f * x) * Mathf.Exp(-x * 6f) * 0.35f;
            }
            return _typewriter = Make("MachineAEcrire", data);
        }

        /// <summary>Une cartouche qui file dans le tube pneumatique : aspiration, roulement, choc.</summary>
        public static AudioClip Pneumatic()
        {
            if (_pneumatic != null) return _pneumatic;
            var data = new float[(int)(Rate * 1.8f)];
            var rng = new System.Random(31);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += 0.06f * (w - lp);
                float env = x < 1.4f ? Mathf.Sin(Mathf.PI * x / 1.4f) : 0f;
                data[i] = lp * 2.2f * env;
                if (x > 1.45f) data[i] += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-(x - 1.45f) * 40f) * 0.8f;
            }
            return _pneumatic = Make("TubePneumatique", data);
        }

        /// <summary>Tic-tac de l'horloge pointeuse (2 s, en boucle).</summary>
        public static AudioClip Clock()
        {
            if (_clock != null) return _clock;
            var data = new float[Rate * 2];
            var rng = new System.Random(4);
            foreach (var (at, f) in new[] { (0.02f, 3100f), (1.02f, 2500f) })
                for (int k = 0; k < 1200; k++)
                {
                    float x = k / (float)Rate;
                    data[(int)(at * Rate) + k] += (Mathf.Sin(2f * Mathf.PI * f * x) * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.4f) * Mathf.Exp(-x * 140f);
                }
            return _clock = Make("Horloge", data);
        }

        /// <summary>Une respiration lente dans le combiné.</summary>
        public static AudioClip Breath()
        {
            if (_breath != null) return _breath;
            var data = new float[Rate * 3];
            var rng = new System.Random(77);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += 0.12f * (w - lp);
                float phase = x % 1.5f;
                float env = phase < 0.9f ? Mathf.Sin(Mathf.PI * phase / 0.9f) : 0f;
                data[i] = lp * env;
            }
            return _breath = Make("Respiration", data);
        }
    }
}
