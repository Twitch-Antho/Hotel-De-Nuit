using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Sons du Level 8 (les Ateliers et la Costumerie), générés par le code : ciseaux (« tchic »), machine à coudre,
    /// sac de sable qu'on pose, cordes qui grincent, fracas du monte-charge, treuil. Un fichier du même nom dans
    /// Resources/Sons les remplace.
    /// </summary>
    public static class CostumeSounds
    {
        const int Rate = 22050;
        static AudioClip _snip, _sewing, _sandbag, _creak, _crash, _winch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _snip = _sewing = _sandbag = _creak = _crash = _winch = null;

        static AudioClip Make(string name, float[] data)
        {
            float peak = 0.0001f;
            foreach (var s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.9f;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise(System.Random rng) => (float)rng.NextDouble() * 2f - 1f;

        /// <summary>Deux lames qui se croisent : « tchic ».</summary>
        public static AudioClip Snip()
        {
            if (_snip != null) return _snip;
            var custom = ProceduralAudio.Custom("Ciseaux");
            if (custom != null) return _snip = custom;
            var data = new float[(int)(Rate * 0.3f)];
            var rng = new System.Random(11);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float slide = x < 0.07f ? Noise(rng) * 0.25f * Mathf.Sin(x / 0.07f * Mathf.PI) : 0f;
                float clack = x >= 0.07f ? (Noise(rng) * 0.9f + Mathf.Sin(2f * Mathf.PI * 3900f * x) * 0.5f) * Mathf.Exp(-(x - 0.07f) * 140f) : 0f;
                float ring = x >= 0.07f ? Mathf.Sin(2f * Mathf.PI * 6200f * x) * Mathf.Exp(-(x - 0.07f) * 30f) * 0.12f : 0f;
                data[i] = slide + clack + ring;
            }
            return _snip = Make("Ciseaux", data);
        }

        /// <summary>Une rafale de machine à coudre à pédale (≈ 2 s) : l'aiguille tape, le volant ronronne.</summary>
        public static AudioClip Sewing()
        {
            if (_sewing != null) return _sewing;
            var custom = ProceduralAudio.Custom("Machine_A_Coudre");
            if (custom != null) return _sewing = custom;
            var data = new float[Rate * 2];
            var rng = new System.Random(23);
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float speed = Mathf.Clamp01(x / 0.3f) * Mathf.Clamp01((2f - x) / 0.25f);
                float rate = 14f * speed + 2f;
                phase += rate / Rate;
                float local = phase - Mathf.Floor(phase);
                float tap = (Noise(rng) * 0.6f + Mathf.Sin(2f * Mathf.PI * 1800f * local / rate)) * Mathf.Exp(-local * 40f) * speed;
                float hum = Mathf.Sin(2f * Mathf.PI * (90f + 60f * speed) * x) * 0.25f * speed;
                data[i] = tap + hum + Noise(rng) * 0.04f * speed;
            }
            return _sewing = Make("MachineACoudre", data);
        }

        /// <summary>Un sac de sable qu'on pose lourdement.</summary>
        public static AudioClip Sandbag()
        {
            if (_sandbag != null) return _sandbag;
            var data = new float[(int)(Rate * 0.6f)];
            var rng = new System.Random(5);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                low += (Noise(rng) - low) * 0.08f;
                float thump = Mathf.Sin(2f * Mathf.PI * 70f * x) * Mathf.Exp(-x * 18f);
                float sand = Noise(rng) * Mathf.Exp(-x * 7f) * 0.25f;
                data[i] = thump + low * 2.5f * Mathf.Exp(-x * 10f) + sand;
            }
            return _sandbag = Make("SacDeSable", data);
        }

        /// <summary>Une corde de chanvre qui grince sur sa poulie.</summary>
        public static AudioClip Creak()
        {
            if (_creak != null) return _creak;
            var data = new float[(int)(Rate * 1.2f)];
            var rng = new System.Random(31);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float f = 320f + 140f * Mathf.Sin(x * 3.1f) + 40f * Mathf.Sin(x * 17f);
                float env = Mathf.Sin(Mathf.Clamp01(x / 1.2f) * Mathf.PI);
                float stick = Mathf.PerlinNoise(x * 30f, 0.3f) > 0.5f ? 1f : 0.35f;
                data[i] = (Mathf.Sign(Mathf.Sin(2f * Mathf.PI * f * x)) * 0.3f + Noise(rng) * 0.1f) * env * stick;
            }
            return _creak = Make("CordeQuiGrince", data);
        }

        /// <summary>Le monte-charge qui tombe d'un coup : bois qui craque, fracas métallique, poussière.</summary>
        public static AudioClip Crash()
        {
            if (_crash != null) return _crash;
            var data = new float[Rate * 3];
            var rng = new System.Random(77);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                low += (Noise(rng) - low) * 0.05f;
                float rush = x < 0.6f ? Noise(rng) * 0.2f * (x / 0.6f) : 0f;
                float impact = x >= 0.6f ? (low * 4f + Noise(rng) * 0.7f) * Mathf.Exp(-(x - 0.6f) * 3.5f) : 0f;
                float metal = x >= 0.6f ? (Mathf.Sin(2f * Mathf.PI * 380f * x) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1130f * x)) * Mathf.Exp(-(x - 0.6f) * 2.2f) * 0.4f : 0f;
                float boom = x >= 0.6f ? Mathf.Sin(2f * Mathf.PI * 45f * x) * Mathf.Exp(-(x - 0.6f) * 5f) * 1.2f : 0f;
                data[i] = rush + impact + metal + boom;
            }
            return _crash = Make("FracasMonteCharge", data);
        }

        /// <summary>Le treuil du monte-charge qui tourne (en boucle pendant la montée).</summary>
        public static AudioClip Winch()
        {
            if (_winch != null) return _winch;
            var data = new float[Rate * 2];
            var rng = new System.Random(41);
            for (int i = 0; i < data.Length; i++)
            {
                float x = i / (float)Rate;
                float teeth = Mathf.Exp(-((x * 12f) % 1f) * 9f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 62f * x) * 0.4f + Noise(rng) * 0.12f + teeth * Noise(rng) * 0.4f;
            }
            return _winch = Make("Treuil", data);
        }
    }
}
