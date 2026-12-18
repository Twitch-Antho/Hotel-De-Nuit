using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Vie du décor du menu : la pluie et le tonnerre au loin, l'enseigne dont le « I » de NUIT grésille,
    /// les fenêtres qui vacillent, et de temps en temps (toutes les 30 à 60 s) une silhouette qui apparaît
    /// à une fenêtre puis disparaît. Tous les sons se coupent dès qu'on quitte le menu.
    /// </summary>
    public class MenuBackdrop : MonoBehaviour
    {
        public List<Transform> windows = new();
        public List<Transform> silhouettes = new();
        public Transform crawler;

        [Header("Enseigne")]
        [Tooltip("La lettre « I » de NUIT, qui grésille.")]
        public Renderer flickerLetter;
        public Light signGlow;
        public AudioSource neonBuzz;

        [Header("Ciel et orage")]
        public Material skyMaterial;
        public Light moonLight;

        [Header("Ambiance sonore (2D)")]
        public AudioSource rain;
        public AudioSource thunder;
        public AudioSource music;

        Vector3[] _rest;
        float[] _shown;          // > 0 : la silhouette est à sa fenêtre pour ce temps
        float _nextApparition;
        float[] _flickerUntil;
        Light[] _lights;
        Renderer[] _panels;
        Vector3 _crawlerRest;
        MaterialPropertyBlock _block;
        float _letterState, _nextBurst, _burstEnd, _steadyEnd;
        float _nextThunder, _flash, _moonBase, _glowBase;
        AudioClip[] _thunderClips;
        AudioClip _crackle;
        float _volume = 1f;

        const float Hidden = -1.6f;

        void Start()
        {
            _rest = new Vector3[silhouettes.Count];
            _shown = new float[silhouettes.Count];
            for (int i = 0; i < silhouettes.Count; i++)
            {
                if (silhouettes[i] == null) continue;
                _rest[i] = silhouettes[i].localPosition;
                silhouettes[i].localPosition = _rest[i] + new Vector3(0f, Hidden, 0f); // tout le monde caché au début
            }
            _nextApparition = Time.time + 9f;
            _flickerUntil = new float[windows.Count];
            _lights = new Light[windows.Count];
            _panels = new Renderer[windows.Count];
            for (int i = 0; i < windows.Count; i++)
            {
                _lights[i] = windows[i].GetComponentInChildren<Light>();
                var panel = windows[i].Find("Fond de la pièce");
                if (panel != null) _panels[i] = panel.GetComponent<Renderer>();
            }
            if (crawler != null) _crawlerRest = crawler.localPosition;
            _block = new MaterialPropertyBlock();
            _moonBase = moonLight != null ? moonLight.intensity : 0f;
            _glowBase = signGlow != null ? signGlow.intensity : 0f;
            _nextThunder = Time.time + Random.Range(8f, 16f);

            // Sons fabriqués ici : pas de fichier à fournir.
            if (rain != null) { rain.clip = MenuSounds.Rain(); rain.loop = true; rain.Play(); }
            if (neonBuzz != null) { neonBuzz.clip = MenuSounds.Buzz(); neonBuzz.loop = true; neonBuzz.Play(); }
            _thunderClips = new[] { MenuSounds.Thunder(3), MenuSounds.Thunder(11) };
            _crackle = MenuSounds.Crackle();
            if (music != null && music.clip != null) { music.loop = true; music.Play(); }
            if (Voice.GameMixer.Available)
            {
                if (music != null) music.outputAudioMixerGroup = Voice.GameMixer.MusicGroup;
                foreach (var s in new[] { rain, thunder, neonBuzz })
                    if (s != null) s.outputAudioMixerGroup = Voice.GameMixer.GameGroup;
            }
        }

        void Update()
        {
            float t = Time.time;

            // Les sons ne jouent qu'au menu (fondu rapide quand on part en partie).
            _volume = Mathf.MoveTowards(_volume, MenuCamera.Active ? 1f : 0f, Time.unscaledDeltaTime * 1.5f);
            if (rain != null) rain.volume = 0.55f * _volume;
            if (music != null) music.volume = 0.22f * _volume;

            UpdateSilhouettes(t);
            UpdateWindows(t);
            UpdateSign(t);
            UpdateStorm(t);

            // L'araignée rampe sur la façade, en huit, lentement.
            if (crawler != null)
                crawler.localPosition = _crawlerRest + new Vector3(Mathf.Sin(t * 0.15f) * 4f, Mathf.Sin(t * 0.3f) * 1.2f, 0f);
        }

        /// <summary>Toutes les 30 à 60 s, une silhouette monte à sa fenêtre, reste un peu, puis redescend.</summary>
        void UpdateSilhouettes(float t)
        {
            if (silhouettes.Count == 0) return;
            if (t >= _nextApparition)
            {
                _nextApparition = t + Random.Range(30f, 60f);
                int i = Random.Range(0, silhouettes.Count);
                _shown[i] = Random.Range(4f, 7f);
            }
            for (int i = 0; i < silhouettes.Count; i++)
            {
                var s = silhouettes[i];
                if (s == null) continue;
                _shown[i] = Mathf.Max(0f, _shown[i] - Time.deltaTime);
                float sway = (Mathf.PerlinNoise(t * 0.12f, i * 3.1f) - 0.5f) * 0.2f;
                float target = _shown[i] > 0f ? 0f : Hidden;
                var p = s.localPosition;
                float y = Mathf.MoveTowards(p.y, _rest[i].y + target, Time.deltaTime * 0.8f);
                s.localPosition = new Vector3(_rest[i].x + sway, y, _rest[i].z);
            }
        }

        /// <summary>De brèves coupures, comme une ampoule fatiguée.</summary>
        void UpdateWindows(float t)
        {
            for (int i = 0; i < windows.Count; i++)
            {
                if (_flickerUntil[i] <= t && Random.value < Time.deltaTime * 0.05f) _flickerUntil[i] = t + Random.Range(0.1f, 0.6f);
                bool on = _flickerUntil[i] <= t || Mathf.PerlinNoise(t * 30f, i) > 0.6f;
                if (_lights[i] != null) _lights[i].enabled = on;
                if (_panels[i] != null && _panels[i].enabled != on) _panels[i].enabled = on;
            }
        }

        /// <summary>
        /// Le « I » de NUIT : éteint la plupart du temps. Par moments il grésille (allumages très brefs),
        /// et parfois il tient quelques secondes avant de retomber.
        /// </summary>
        void UpdateSign(float t)
        {
            if (flickerLetter == null) return;
            bool on;
            if (t < _steadyEnd) on = Mathf.PerlinNoise(t * 25f, 7f) > 0.12f;
            else if (t < _burstEnd) on = Mathf.PerlinNoise(t * 45f, 3f) > 0.55f;
            else
            {
                on = false;
                if (t >= _nextBurst)
                {
                    _burstEnd = t + Random.Range(0.15f, 1.1f);
                    if (Random.value < 0.25f) _steadyEnd = _burstEnd + Random.Range(1f, 3f);
                    _nextBurst = Mathf.Max(_burstEnd, _steadyEnd) + Random.Range(1.5f, 6f);
                }
            }
            float target = on ? 1f : 0f;
            if (target != _letterState && neonBuzz != null && _crackle != null && _volume > 0.5f)
                neonBuzz.PlayOneShot(_crackle, on ? 0.5f : 0.25f);
            _letterState = target;

            flickerLetter.GetPropertyBlock(_block);
            _block.SetColor("_Color", on ? new Color(2.8f, 0.16f, 0.1f, 1f) : new Color(0.12f, 0.015f, 0.01f, 1f));
            flickerLetter.SetPropertyBlock(_block);
            if (signGlow != null) signGlow.intensity = _glowBase * (on ? 1.08f : 1f);
            if (neonBuzz != null) neonBuzz.volume = (on ? 0.5f : 0.28f) * _volume;
        }

        /// <summary>Tonnerre au loin, de temps en temps : un éclair dans les nuages, puis le grondement.</summary>
        void UpdateStorm(float t)
        {
            if (t >= _nextThunder)
            {
                _nextThunder = t + Random.Range(18f, 40f);
                _flash = 1f;
                if (thunder != null && _thunderClips != null && MenuCamera.Active)
                {
                    thunder.clip = _thunderClips[Random.Range(0, _thunderClips.Length)];
                    thunder.volume = Random.Range(0.35f, 0.6f);
                    thunder.PlayDelayed(Random.Range(0.6f, 2.2f));
                }
            }
            _flash = Mathf.Max(0f, _flash - Time.deltaTime * 2.2f);
            // Double éclair : deux pics rapides.
            float f = _flash * (_flash > 0.75f || (_flash < 0.55f && _flash > 0.4f) ? 1f : 0.25f);
            if (skyMaterial != null) skyMaterial.SetFloat("_Flash", f * 0.9f);
            if (moonLight != null) moonLight.intensity = _moonBase * (1f + f * 2.5f);
        }

        void OnDestroy()
        {
            if (skyMaterial != null) skyMaterial.SetFloat("_Flash", 0f);
        }
    }

    /// <summary>Sons du menu fabriqués par le code : pluie, tonnerre, néon, interrupteur, porte de camion.</summary>
    public static class MenuSounds
    {
        const int Rate = 44100;
        static AudioClip _rain, _buzz, _crackle, _click, _clac;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _rain = _buzz = _crackle = _click = _clac = null;

        static AudioClip Make(string name, float[] data)
        {
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Pluie : rideau de bruit adouci + milliers de gouttes ; boucle sans couture de 8 s.</summary>
        public static AudioClip Rain()
        {
            if (_rain != null) return _rain;
            int n = Rate * 8, fade = Rate;
            var buf = new float[n + fade];
            var rng = new System.Random(5);
            float lp = 0f, lp2 = 0f, hp = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += 0.35f * (w - lp);
                lp2 += 0.08f * (lp - lp2);
                hp += 0.01f * (lp2 - hp);
                float swell = 0.85f + 0.15f * Mathf.Sin(i / (float)Rate * 0.7f);
                buf[i] = (lp2 - hp) * 0.55f * swell + (lp - lp2) * 0.12f;
            }
            // Gouttes : petits « tic » sur le trottoir, la tôle et les flaques.
            for (int d = 0; d < 2400; d++)
            {
                int at = rng.Next(buf.Length - 2000);
                float f = 1800f + (float)rng.NextDouble() * 3500f, amp = 0.05f + (float)rng.NextDouble() * 0.12f;
                float decay = 250f + (float)rng.NextDouble() * 400f;
                for (int k = 0; k < 1500; k++)
                {
                    float x = k / (float)Rate;
                    buf[at + k] += Mathf.Sin(2f * Mathf.PI * f * x * (1f - x * 2f)) * Mathf.Exp(-x * decay) * amp;
                }
            }
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float v = buf[i];
                if (i < fade) { float u = i / (float)fade; v = buf[i] * u + buf[n + i] * (1f - u); }
                data[i] = v * 0.8f;
            }
            return _rain = Make("Pluie", data);
        }

        /// <summary>Tonnerre lointain : grondement grave qui roule et s'éteint (6 s).</summary>
        public static AudioClip Thunder(int seed)
        {
            int n = Rate * 6;
            var data = new float[n];
            var rng = new System.Random(seed);
            float brown = 0f, lp = 0f, env = 0f;
            float[] bursts = new float[6];
            for (int b = 0; b < bursts.Length; b++) bursts[b] = 0.1f + (float)rng.NextDouble() * 2.5f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                brown = Mathf.Clamp(brown + ((float)rng.NextDouble() * 2f - 1f) * 0.06f, -1f, 1f) * 0.998f;
                lp += 0.02f * (brown - lp);
                float target = Mathf.Exp(-t * 0.7f) * Mathf.Clamp01(t / 0.25f);
                foreach (var b in bursts) target += Mathf.Exp(-Mathf.Abs(t - b) * 4f) * 0.5f * Mathf.Exp(-b * 0.5f);
                env += (target - env) * 0.0008f;
                data[i] = lp * env * 2.4f * Mathf.Clamp01((6f - t) / 1.5f);
            }
            return Make("Tonnerre", data);
        }

        /// <summary>Bourdonnement du néon : 100 Hz et ses harmoniques, un peu rugueux (boucle de 2 s).</summary>
        public static AudioClip Buzz()
        {
            if (_buzz != null) return _buzz;
            int n = Rate * 2;
            var data = new float[n];
            var rng = new System.Random(2);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int h = 1; h <= 9; h++) s += Mathf.Sin(2f * Mathf.PI * 100f * h * t) / (h * (h % 2 == 0 ? 1.6f : 1f));
                s = Mathf.Clamp(s * 0.9f, -0.7f, 0.7f); // un peu saturé : le transformateur fatigué
                data[i] = s * 0.25f + ((float)rng.NextDouble() * 2f - 1f) * 0.015f;
            }
            return _buzz = Make("Neon", data);
        }

        /// <summary>Grésillement d'un tube qui s'allume ou s'éteint.</summary>
        public static AudioClip Crackle()
        {
            if (_crackle != null) return _crackle;
            int n = Rate / 4;
            var data = new float[n];
            var rng = new System.Random(8);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float spark = rng.NextDouble() < 0.02 ? ((float)rng.NextDouble() * 2f - 1f) : 0f;
                data[i] = (spark * 0.8f + ((float)rng.NextDouble() * 2f - 1f) * 0.15f) * Mathf.Exp(-t * 14f);
            }
            return _crackle = Make("Gresillement", data);
        }

        /// <summary>« Clic » d'un vieil interrupteur en bakélite (survol d'un bouton).</summary>
        public static AudioClip Click()
        {
            if (_click != null) return _click;
            int n = Rate / 12;
            var data = new float[n];
            var rng = new System.Random(4);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float body = Mathf.Sin(2f * Mathf.PI * 2300f * t) * Mathf.Exp(-t * 140f) + 0.6f * Mathf.Sin(2f * Mathf.PI * 820f * t) * Mathf.Exp(-t * 90f);
                float snap = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 900f);
                // Deuxième petit contact, 12 ms après.
                float t2 = t - 0.012f;
                float second = t2 > 0f ? Mathf.Sin(2f * Mathf.PI * 3100f * t2) * Mathf.Exp(-t2 * 300f) * 0.4f : 0f;
                data[i] = (body * 0.35f + snap * 0.5f + second) * 0.6f;
            }
            return _click = Make("Clic", data);
        }

        /// <summary>« Clac » : la porte arrière du camion qu'on ouvre (choc de tôle, loquet, résonance).</summary>
        public static AudioClip Clac()
        {
            if (_clac != null) return _clac;
            int n = Rate;
            var data = new float[n];
            var rng = new System.Random(6);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                lp += 0.15f * (((float)rng.NextDouble() * 2f - 1f) - lp);
                float thud = Mathf.Sin(2f * Mathf.PI * 62f * t) * Mathf.Exp(-t * 9f);
                float metal = (Mathf.Sin(2f * Mathf.PI * 410f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1130f * t) + 0.35f * Mathf.Sin(2f * Mathf.PI * 1870f * t)) * Mathf.Exp(-t * 7f);
                float hit = lp * Mathf.Exp(-t * 35f);
                float tl = t - 0.035f; // le loquet
                float latch = tl > 0f ? (Mathf.Sin(2f * Mathf.PI * 2600f * tl) * Mathf.Exp(-tl * 160f) + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-tl * 600f)) * 0.5f : 0f;
                data[i] = (thud * 0.8f + metal * 0.22f + hit * 1.4f + latch) * 0.55f;
            }
            return _clac = Make("Clac", data);
        }
    }
}
