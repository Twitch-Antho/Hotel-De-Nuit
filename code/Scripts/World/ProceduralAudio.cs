using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Sons générés par le code (en attendant les vrais sons) :
    /// musique du piano, pattes de l'araignée, grincement du chariot, cris.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;

        /// <summary>
        /// Tes propres sons : un fichier (wav, mp3, ogg) déposé dans Assets/_HotelDeNuit/Resources/Sons
        /// avec le bon nom remplace automatiquement le son généré (voir LISEZ-MOI.txt dans ce dossier).
        /// </summary>
        public static AudioClip Custom(string name) => Resources.Load<AudioClip>("Sons/" + name);

        static readonly System.Collections.Generic.Dictionary<string, AudioClip[]> _variants = new();

        /// <summary>Variantes « nom_1 », « nom_2 »... (Resources/Sons), une au hasard ; null s'il n'y en a aucune.</summary>
        public static AudioClip CustomVariant(string baseName)
        {
            if (!_variants.TryGetValue(baseName, out var clips))
            {
                var list = new System.Collections.Generic.List<AudioClip>();
                for (int i = 1; i <= 12; i++)
                {
                    var c = Custom(baseName + "_" + i);
                    if (c == null) break;
                    list.Add(c);
                }
                clips = list.ToArray();
                _variants[baseName] = clips;
            }
            return clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
        }

        static readonly System.Collections.Generic.Dictionary<string, int> _lastVariant = new();

        /// <summary>
        /// Son d'un monstre (packs de Claude Design, 14/12) : « nom_1… » au hasard sans rejouer le même deux fois de suite,
        /// sinon « nom » seul ; null s'il n'existe pas.
        /// </summary>
        public static AudioClip MonsterClip(string baseName)
        {
            CustomVariant(baseName); // remplit le cache des variantes
            var clips = _variants[baseName];
            if (clips.Length == 0) return Custom(baseName);
            if (clips.Length == 1) return clips[0];
            _lastVariant.TryGetValue(baseName, out int last);
            int pick = Random.Range(0, clips.Length - 1);
            if (pick >= last) pick++;
            _lastVariant[baseName] = pick;
            return clips[pick];
        }

        /// <summary>
        /// Joue un son de monstre en 3D (atténuation logarithmique, hauteur 0,95 à 1,05) sur une source jetable.
        /// Renvoie faux si le fichier n'existe pas (l'appelant garde alors son ancien son).
        /// « delay » : attendre avant de le jouer ; « skip » : sauter le début (pour que l'impact tombe avec l'image).
        /// </summary>
        public static bool PlayMonster(string baseName, Vector3 position, float volume, float minDistance, float maxDistance, float delay = 0f, float skip = 0f)
        {
            var clip = MonsterClip(baseName);
            if (clip == null) return false;
            var go = new GameObject("Son " + clip.name);
            go.transform.position = position;
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDistance;
            s.maxDistance = maxDistance;
            Fade(s);
            s.dopplerLevel = 0f;
            s.pitch = Random.Range(0.95f, 1.05f);
            s.clip = clip;
            s.volume = volume;
            if (skip > 0f) s.time = Mathf.Min(skip, clip.length * 0.9f);
            s.PlayDelayed(delay);
            Object.Destroy(go, delay + clip.length / s.pitch + 0.2f);
            return true;
        }

        /// <summary>Joue un son de monstre sans spatialisation (dans l'oreille du joueur : talkie, stinger).</summary>
        public static bool PlayMonster2D(string baseName, float volume, float pitch = 1f)
        {
            var clip = MonsterClip(baseName);
            if (clip == null) return false;
            var go = new GameObject("Son " + clip.name);
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 0f;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
            Object.DontDestroyOnLoad(go);
            Object.Destroy(go, clip.length / Mathf.Max(0.1f, pitch) + 0.2f);
            return true;
        }

        /// <summary>
        /// Boucle d'un monstre (souffle, berceuse, sommeil...) : une source enfant, en lecture, volume 0 ;
        /// null si le fichier n'existe pas. On règle ensuite son volume à chaque image.
        /// </summary>
        /// <summary>
        /// Atténuation « naturelle » (forte de près) qui tombe VRAIMENT à zéro à la distance max. L'atténuation
        /// logarithmique d'Unity, elle, ne s'arrête jamais : une boucle de monstre s'entendait dans tout l'étage.
        /// </summary>
        public static void Fade(AudioSource s)
        {
            if (s == null || s.maxDistance <= 0f) return;
            float min = Mathf.Clamp(s.minDistance / s.maxDistance, 0.01f, 0.9f);
            var keys = new Keyframe[12];
            for (int i = 0; i < keys.Length; i++)
            {
                float t = i / (keys.Length - 1f);
                float v = t <= min ? 1f : min / t;
                v *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
                keys[i] = new Keyframe(t, v);
            }
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            s.rolloffMode = AudioRolloffMode.Custom;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
        }

        public static AudioSource MonsterLoop(Transform owner, string name, float minDistance, float maxDistance)
        {
            var clip = Custom(name);
            if (clip == null || owner == null) return null;
            var go = new GameObject("Boucle " + name);
            go.transform.SetParent(owner, false);
            go.transform.localPosition = Vector3.up * 1.4f;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = minDistance;
            s.maxDistance = maxDistance;
            Fade(s);
            s.dopplerLevel = 0f;
            s.volume = 0f;
            s.time = Random.Range(0f, clip.length * 0.9f);
            s.Play();
            return s;
        }

        /// <summary>Cri d'un résident réveillé (Level 4) : « Cri_Resident_n », sinon le cri généré.</summary>
        public static AudioClip ResidentScream() => CustomVariant("Cri_Resident") ?? Scream();

        /// <summary>Joue un son avec une légère variation de hauteur (0,94 à 1,06), sur une source jetable.</summary>
        public static void PlayVaried(AudioClip clip, Vector3 position, float volume, float minDistance, float maxDistance, bool logarithmic = false)
        {
            if (clip == null) return;
            var go = new GameObject("Son " + clip.name);
            go.transform.position = position;
            var s = go.AddComponent<AudioSource>();
            s.spatialBlend = 1f;
            s.rolloffMode = logarithmic ? AudioRolloffMode.Logarithmic : AudioRolloffMode.Linear;
            s.minDistance = minDistance;
            s.maxDistance = maxDistance;
            if (logarithmic) Fade(s);
            s.pitch = Random.Range(0.94f, 1.06f);
            s.PlayOneShot(clip, volume);
            Object.Destroy(go, clip.length / s.pitch + 0.2f);
        }

        /// <summary>Porte qui se ferme : « Porte_Fermeture » si tu l'as mis, sinon le même son qu'à l'ouverture.</summary>
        public static AudioClip DoorClose() => Custom("Porte_Fermeture") ?? DoorCreak();

        /// <summary>Musique de fond pendant une coupure de courant (seulement si tu as mis « Musique_Coupure »).</summary>
        public static AudioClip PowerCutMusic() => Custom("Musique_Coupure");

        // À chaque Play, on oublie les sons en mémoire : un fichier ajouté entre-temps est pris en compte.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _variants.Clear();
            _gasp = null;
            _piano = _skitter = _squeak = _stinger = _scream = null;
            _steps = null;
            _jump = _land = _door = _chase = _clang = _elevator = _lever = _growl = _stoneStep = _siren = _hum = null;
        }

        static AudioClip _piano, _skitter, _squeak, _stinger, _scream;

        static float Frequency(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        /// <summary>Petite valse lugubre en la mineur, qui boucle (environ 20 secondes).</summary>
        public static AudioClip PianoMelody()
        {
            if (_piano != null) return _piano;
            if ((_piano = Custom("Musique_Piano")) != null) return _piano;

            const float beat = 60f / 70f; // 70 battements par minute, 3 temps par mesure
            int[] bass = { 45, 45, 41, 40, 38, 45, 40, 45 };
            int[][] chords =
            {
                new[] { 57, 60, 64 }, new[] { 57, 60, 64 }, new[] { 57, 60, 65 }, new[] { 56, 59, 64 },
                new[] { 57, 62, 65 }, new[] { 57, 60, 64 }, new[] { 56, 59, 62 }, new[] { 57, 60, 63 },
            };
            int[][] melody =
            {
                new[] { 76, 74 }, new[] { 72, 71 }, new[] { 69, 72 }, new[] { 71, 0 },
                new[] { 74, 77 }, new[] { 76, 72 }, new[] { 71, 68 }, new[] { 69, 0 },
            };

            int bars = bass.Length;
            int length = Mathf.RoundToInt(bars * 3 * beat * Rate);
            var data = new float[length];

            for (int bar = 0; bar < bars; bar++)
            {
                float barStart = bar * 3 * beat;
                AddPianoNote(data, Frequency(bass[bar]), barStart, 0.55f);
                foreach (int n in chords[bar])
                {
                    AddPianoNote(data, Frequency(n), barStart + beat, 0.18f);
                    AddPianoNote(data, Frequency(n), barStart + 2 * beat, 0.15f);
                }
                if (melody[bar][0] > 0) AddPianoNote(data, Frequency(melody[bar][0]), barStart, 0.35f);
                if (melody[bar][1] > 0) AddPianoNote(data, Frequency(melody[bar][1]), barStart + 2 * beat, 0.3f);
            }

            Normalize(data, 0.8f);
            data = Loopify(data);
            _piano = AudioClip.Create("Piano", data.Length, 1, Rate, false);
            _piano.SetData(data, 0);
            return _piano;
        }

        static void AddPianoNote(float[] data, float frequency, float startTime, float velocity)
        {
            int start = Mathf.RoundToInt(startTime * Rate);
            int duration = Rate * 3;
            float detune = 1.003f; // légèrement désaccordé, plus inquiétant
            for (int i = 0; i < duration; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 2.2f) * Mathf.Min(1f, t * 200f);
                float s = Mathf.Sin(2f * Mathf.PI * frequency * t)
                          + 0.5f * Mathf.Exp(-t * 3f) * Mathf.Sin(2f * Mathf.PI * frequency * 2f * t)
                          + 0.25f * Mathf.Exp(-t * 5f) * Mathf.Sin(2f * Mathf.PI * frequency * 3f * t)
                          + 0.3f * Mathf.Sin(2f * Mathf.PI * frequency * detune * t);
                // La fin de la note revient au début du clip : la boucle est sans coupure.
                data[(start + i) % data.Length] += s * env * velocity;
            }
        }

        /// <summary>Accord dissonant : la musique s'arrête net.</summary>
        public static AudioClip Stinger()
        {
            var custom = CustomVariant("Coup_Tension") ?? Custom("Coup_Tension");
            if (custom != null) return custom;
            if (_stinger != null) return _stinger;
            var data = new float[Rate * 3];
            foreach (int n in new[] { 36, 37, 48, 49, 61, 66 })
                AddPianoNote(data, Frequency(n), 0f, 0.5f);
            Normalize(data, 0.9f);
            Finish(data);
            _stinger = AudioClip.Create("Stinger", data.Length, 1, Rate, false);
            _stinger.SetData(data, 0);
            return _stinger;
        }

        /// <summary>Cri du monstre quand il se lève pour chasser.</summary>
        public static AudioClip Scream()
        {
            if (_scream != null) return _scream;
            int length = Mathf.RoundToInt(Rate * 1.6f);
            var data = new float[length];
            float phase = 0f;
            var rng = new System.Random(7);
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float freq = Mathf.Lerp(950f, 180f, t / 1.6f) * (1f + 0.04f * Mathf.Sin(t * 60f));
                phase += freq / Rate;
                float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float env = Mathf.Min(1f, t * 20f) * Mathf.Clamp01((1.6f - t) * 2f);
                data[i] = (saw * 0.6f + noise * 0.4f) * env;
            }
            Normalize(data, 0.9f);
            Finish(data);
            _scream = AudioClip.Create("Cri", length, 1, Rate, false);
            _scream.SetData(data, 0);
            return _scream;
        }

        /// <summary>Petits cliquetis de pattes (boucle d'une seconde).</summary>
        public static AudioClip Skitter()
        {
            if (_skitter != null) return _skitter;
            if ((_skitter = Custom("Araignee_Pattes")) != null) return _skitter;
            var data = new float[Rate];
            var rng = new System.Random(3);
            for (int c = 0; c < 26; c++)
            {
                int start = rng.Next(0, Rate);
                int len = Rate / 300;
                for (int i = 0; i < len; i++)
                {
                    float env = 1f - i / (float)len;
                    data[(start + i) % Rate] += ((float)rng.NextDouble() * 2f - 1f) * env * env;
                }
            }
            Normalize(data, 0.7f);
            data = Loopify(data);
            _skitter = AudioClip.Create("Pattes", data.Length, 1, Rate, false);
            _skitter.SetData(data, 0);
            return _skitter;
        }

        /// <summary>
        /// Chariot qui roule (boucle de 2 s) : simple roulement doux et régulier des roues sur la moquette.
        /// </summary>
        public static AudioClip Squeak()
        {
            if (_squeak != null) return _squeak;
            if ((_squeak = Custom("Chariot")) != null) return _squeak;
            const float duration = 2f;
            int length = Mathf.RoundToInt(Rate * duration);
            var data = new float[length];
            var rng = new System.Random(11);

            // Roulement : bruit filtré grave (deux passes-bas), légèrement modulé par la rotation des roues.
            float a = 0f, b = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                a += ((float)rng.NextDouble() * 2f - 1f - a) * 0.08f;
                b += (a - b) * 0.08f;
                float wheel = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4f * t); // 4 tours par seconde : boucle parfaite sur 2 s
                data[i] = b * wheel;
            }

            // Raccord sans « clic » entre la fin et le début de la boucle.
            int fade = Rate / 10;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = data[i] * k + data[length - fade + i] * (1f - k);
            }
            System.Array.Resize(ref data, length - fade);

            Normalize(data, 0.7f);
            data = Loopify(data);
            _squeak = AudioClip.Create("Chariot qui roule", data.Length, 1, Rate, false);
            _squeak.SetData(data, 0);
            return _squeak;
        }

        static AudioClip[] _steps;
        static AudioClip _jump, _land;

        /// <summary>
        /// 8 variantes de pas de chaussure sur plancher : talon (claquement court, bruit filtré + résonance
        /// boisée du plancher), puis la pointe quelques centièmes plus tard, un frottement de semelle,
        /// et un léger écho de couloir. Pas de note « pure » : que du bruit mis en forme, comme un vrai pas.
        /// </summary>
        public static AudioClip[] RunSteps()
        {
            if (_steps != null && _steps[0] != null) return _steps;
            // Tes pas : « Pas_Course_1 », « Pas_Course_2 »... (toutes les variantes), ou un seul « Pas_Course ».
            var customSteps = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 12; i++) { var c = Custom("Pas_Course_" + i); if (c == null) break; customSteps.Add(c); }
            if (customSteps.Count == 0 && Custom("Pas_Course") is AudioClip single) customSteps.Add(single);
            if (customSteps.Count > 0) return _steps = customSteps.ToArray();
            _steps = new AudioClip[8];
            for (int v = 0; v < _steps.Length; v++)
            {
                var rng = new System.Random(100 + v * 7);
                float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
                int length = Mathf.RoundToInt(Rate * 0.4f);
                var data = new float[length];
                float toeAt = Rand(0.055f, 0.085f), toeGain = Rand(0.35f, 0.6f);
                float woodA = Rand(140f, 210f), woodB = Rand(320f, 520f);
                float heelCut = Rand(0.18f, 0.3f), toeCut = Rand(0.3f, 0.45f);
                float lpHeel = 0f, lpToe = 0f, bpLow = 0f, bpHigh = 0f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)Rate;
                    float n = (float)rng.NextDouble() * 2f - 1f;
                    // Talon : bruit grave et étouffé, attaque très sèche.
                    lpHeel += (n - lpHeel) * heelCut;
                    float heel = lpHeel * Mathf.Min(1f, t * 900f) * Mathf.Exp(-t * 55f);
                    heel += (Mathf.Sin(2f * Mathf.PI * woodA * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * woodB * t + 1.3f) * 0.25f) * Mathf.Exp(-t * 38f) * 0.35f;
                    // Pointe du pied : plus courte, plus claire.
                    float tt = t - toeAt, toe = 0f;
                    lpToe += (n - lpToe) * toeCut;
                    if (tt > 0f)
                        toe = (lpToe * Mathf.Min(1f, tt * 1200f) * Mathf.Exp(-tt * 80f)
                               + Mathf.Sin(2f * Mathf.PI * woodB * 1.3f * tt) * Mathf.Exp(-tt * 60f) * 0.2f) * toeGain;
                    // Frottement de semelle (bruit en bande moyenne).
                    bpLow += (n - bpLow) * 0.08f;
                    bpHigh += (n - bpHigh) * 0.35f;
                    float scuffEnv = Mathf.Clamp01((t - 0.02f) * 25f) * Mathf.Exp(-Mathf.Max(0f, t - 0.06f) * 30f);
                    float scuff = (bpHigh - bpLow) * scuffEnv * 0.12f;
                    data[i] = heel + toe + scuff;
                }
                // Petit écho de couloir (deux réflexions qui s'éteignent).
                int d1 = Mathf.RoundToInt(Rate * 0.023f), d2 = Mathf.RoundToInt(Rate * 0.041f);
                for (int i = length - 1; i >= 0; i--)
                {
                    if (i >= d1) data[i] += data[i - d1] * 0.22f;
                    if (i >= d2) data[i] += data[i - d2] * 0.12f;
                }
                // Fondu final pour ne pas couper net.
                int fade = Rate / 20;
                for (int i = 0; i < fade; i++) data[length - 1 - i] *= i / (float)fade;
                Normalize(data, 0.75f);
                Finish(data);
                _steps[v] = AudioClip.Create("Pas " + v, length, 1, Rate, false);
                _steps[v].SetData(data, 0);
            }
            return _steps;
        }

        /// <summary>Impulsion du saut : petit souffle + frottement de vêtements.</summary>
        public static AudioClip Jump()
        {
            if (_jump != null) return _jump;
            var customJump = CustomVariant("Saut") ?? Custom("Saut"); if (customJump != null) return customJump;
            var rng = new System.Random(200);
            int length = Mathf.RoundToInt(Rate * 0.3f);
            var data = new float[length];
            float a = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                a += ((float)rng.NextDouble() * 2f - 1f - a) * 0.35f;
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-t * 10f);
                data[i] = a * env + Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 50f) * 0.5f;
            }
            Normalize(data, 0.5f);
            Finish(data);
            _jump = AudioClip.Create("Saut", length, 1, Rate, false);
            _jump.SetData(data, 0);
            return _jump;
        }

        /// <summary>Réception du saut : choc sourd plus fort qu'un pas.</summary>
        public static AudioClip Land()
        {
            if (_land != null) return _land;
            var customLand = CustomVariant("Reception") ?? Custom("Reception"); if (customLand != null) return customLand;
            var rng = new System.Random(300);
            int length = Mathf.RoundToInt(Rate * 0.35f);
            var data = new float[length];
            float low = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.2f;
                data[i] = Mathf.Sin(2f * Mathf.PI * (65f - t * 40f) * t) * Mathf.Exp(-t * 18f) + low * Mathf.Exp(-t * 20f) * 0.7f;
            }
            Normalize(data, 0.9f);
            Finish(data);
            _land = AudioClip.Create("Réception", length, 1, Rate, false);
            _land.SetData(data, 0);
            return _land;
        }

        static AudioClip _door, _chase;

        /// <summary>
        /// Ouverture de porte : déclic métallique du loquet, puis lent gémissement grave du bois et des gonds,
        /// et un léger souffle d'air.
        /// </summary>
        public static AudioClip DoorCreak()
        {
            if (_door != null) return _door;
            if ((_door = Custom("Porte")) != null) return _door;
            int length = Mathf.RoundToInt(Rate * 1.4f);
            var data = new float[length];
            var rng = new System.Random(21);

            // Déclic du loquet (deux petits clics métalliques).
            foreach (var at in new[] { 0f, 0.05f })
            {
                int s = Mathf.RoundToInt(at * Rate);
                for (int i = 0; i < Rate / 40; i++)
                {
                    float t = i / (float)Rate;
                    data[s + i] += (Mathf.Sin(2f * Mathf.PI * 2600f * t) * 0.5f + ((float)rng.NextDouble() * 2f - 1f) * 0.5f) * Mathf.Exp(-t * 250f) * 0.6f;
                }
            }

            // Gémissement grave et doux : la fréquence glisse lentement, avec un léger frottement.
            float phase = 0f, low = 0f;
            for (int i = Mathf.RoundToInt(0.12f * Rate); i < length; i++)
            {
                float t = i / (float)Rate - 0.12f;
                float freq = 210f - 70f * t + 12f * Mathf.Sin(t * 2f * Mathf.PI * 3f);
                phase += freq / Rate;
                float tone = Mathf.Sin(2f * Mathf.PI * phase) * 0.6f + Mathf.Sin(4f * Mathf.PI * phase) * 0.25f + Mathf.Sin(6f * Mathf.PI * phase) * 0.1f;
                float grit = 0.8f + 0.2f * Mathf.Sin(t * 2f * Mathf.PI * 47f);
                float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((1.25f - t) / 0.5f);
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.05f; // souffle d'air
                data[i] += (tone * grit * 0.5f + low * 0.6f) * env;
            }

            Normalize(data, 0.45f);
            Finish(data);
            _door = AudioClip.Create("Porte qui s'ouvre", length, 1, Rate, false);
            _door.SetData(data, 0);
            return _door;
        }

        /// <summary>
        /// Musique de course-poursuite (boucle de ~6,9 s à 140 BPM) : basse grave pulsée,
        /// battements de cœur, cordes dissonantes en trémolo et coups métalliques.
        /// </summary>
        public static AudioClip ChaseMusic()
        {
            if (_chase != null) return _chase;
            if ((_chase = Custom("Musique_Poursuite")) != null) return _chase;
            const float bpm = 140f;
            float beat = 60f / bpm;
            int bars = 4;
            int length = Mathf.RoundToInt(bars * 4 * beat * Rate);
            var data = new float[length];
            var rng = new System.Random(66);

            // Basse en croches : la, la, la, si bémol... (motif oppressant).
            int[] bassPattern = { 33, 33, 33, 34, 33, 33, 36, 34 };
            int eighths = bars * 8;
            for (int n = 0; n < eighths; n++)
            {
                float f = Frequency(bassPattern[n % bassPattern.Length]);
                int start = Mathf.RoundToInt(n * beat / 2f * Rate);
                int len = Mathf.RoundToInt(beat / 2f * Rate);
                float accent = n % 4 == 0 ? 1f : 0.65f;
                float ph = 0f;
                for (int i = 0; i < len; i++)
                {
                    float t = i / (float)Rate;
                    ph += f / Rate;
                    float saw = 2f * (ph - Mathf.Floor(ph + 0.5f));
                    data[(start + i) % length] += saw * Mathf.Exp(-t * 6f) * 0.35f * accent;
                }
            }

            // Battements de cœur : « boum-boum » sur chaque temps fort.
            for (int b = 0; b < bars * 4; b++)
            {
                foreach (var offset in new[] { 0f, 0.18f })
                {
                    int start = Mathf.RoundToInt((b * beat + offset) * Rate);
                    for (int i = 0; i < Rate / 6; i++)
                    {
                        float t = i / (float)Rate;
                        float f = 55f - t * 60f;
                        data[(start + i) % length] += Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 18f) * (offset == 0f ? 0.9f : 0.6f);
                    }
                }
            }

            // Cordes dissonantes en trémolo (seconde mineure aiguë qui monte à la fin).
            int[] cluster = { 76, 77, 70 };
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float rise = t / (length / (float)Rate);
                float tremolo = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 13f * t);
                float s = 0f;
                foreach (int m in cluster)
                    s += Mathf.Sin(2f * Mathf.PI * Frequency(m) * (1f + rise * 0.03f) * t);
                data[i] += s * tremolo * (0.05f + 0.07f * rise);
            }

            // Coups métalliques en début de mesure.
            for (int b = 0; b < bars; b++)
            {
                int start = Mathf.RoundToInt(b * 4 * beat * Rate);
                for (int i = 0; i < Rate; i++)
                {
                    float t = i / (float)Rate;
                    float hit = (Mathf.Sin(2f * Mathf.PI * 523f * t) + Mathf.Sin(2f * Mathf.PI * 741f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 1187f * t))
                                * Mathf.Exp(-t * 4f) * 0.12f;
                    hit += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 40f) * 0.3f;
                    data[(start + i) % length] += hit;
                }
            }

            Normalize(data, 0.9f);
            data = Loopify(data);
            _chase = AudioClip.Create("Course-poursuite", data.Length, 1, Rate, false);
            _chase.SetData(data, 0);
            return _chase;
        }

        static AudioClip _siren, _hum;

        /// <summary>Sirène d'alarme à deux tons (2 s, en boucle). « Sirene » dans Resources/Sons la remplace.</summary>
        public static AudioClip Siren()
        {
            var custom = Custom("Sirene");
            if (custom != null) return custom;
            if (_siren != null) return _siren;
            int length = Rate * 2;
            var data = new float[length];
            float phase = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float f = t < 1f ? 880f : 660f;
                phase += 2f * Mathf.PI * f / Rate;
                // Onde un peu carrée (son de klaxon), adoucie aux changements de ton.
                float s = Mathf.Sin(phase) + 0.3f * Mathf.Sin(3f * phase) + 0.15f * Mathf.Sin(5f * phase);
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Abs(t - 1f), Mathf.Min(t, 2f - t)) * 40f);
                data[i] = s * edge;
            }
            Normalize(data, 0.45f);
            data = Loopify(data);
            _siren = AudioClip.Create("Sirène", data.Length, 1, Rate, false);
            _siren.SetData(data, 0);
            return _siren;
        }

        /// <summary>Ronronnement de générateur (moteur grave qui vibre), en boucle.</summary>
        public static AudioClip GeneratorHum()
        {
            var custom = Custom("Groupe_Electrogene");
            if (custom != null) return custom;
            if (_hum != null) return _hum;
            var rng = new System.Random(5);
            int length = Rate * 2;
            var data = new float[length];
            float noise = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                noise = Mathf.Lerp(noise, (float)rng.NextDouble() * 2f - 1f, 0.05f);
                data[i] = Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.3f
                          + Mathf.Sin(2f * Mathf.PI * 150f * t) * 0.12f + noise * 0.4f;
            }
            Normalize(data, 0.6f);
            data = Loopify(data);
            _hum = AudioClip.Create("Générateur", data.Length, 1, Rate, false);
            _hum.SetData(data, 0);
            return _hum;
        }

        static AudioClip _clang, _elevator, _stoneStep;

        /// <summary>Pas lourd d'une statue de pierre : choc sourd + raclement. « Pas_Statue » le remplace.</summary>
        public static AudioClip StoneStep()
        {
            var custom = CustomVariant("Pas_Statue") ?? Custom("Pas_Statue");
            if (custom != null) return custom;
            if (_stoneStep != null) return _stoneStep;
            var rng = new System.Random(31);
            int length = Mathf.RoundToInt(Rate * 0.55f);
            var data = new float[length];
            float lowNoise = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                lowNoise = Mathf.Lerp(lowNoise, (float)rng.NextDouble() * 2f - 1f, 0.08f);
                float thud = Mathf.Sin(2f * Mathf.PI * (55f - t * 30f) * t) * Mathf.Exp(-t * 14f);
                float grind = lowNoise * Mathf.Exp(-Mathf.Pow((t - 0.12f) * 9f, 2f)) * 0.9f;
                float crack = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 90f) * 0.4f;
                data[i] = thud + grind + crack;
            }
            Normalize(data, 0.95f);
            Finish(data);
            _stoneStep = AudioClip.Create("Pas de statue", length, 1, Rate, false);
            _stoneStep.SetData(data, 0);
            return _stoneStep;
        }

        /// <summary>Couperet du Chef qui frappe un mur ou une table : choc métallique sec.</summary>
        public static AudioClip Clang()
        {
            var custom = CustomVariant("Choc_Metal") ?? Custom("Choc_Metal");
            if (custom != null) return custom;
            if (_clang != null) return _clang;
            var rng = new System.Random(77);
            int length = Mathf.RoundToInt(Rate * 0.6f);
            var data = new float[length];
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float ring = Mathf.Sin(2f * Mathf.PI * 1240f * t) + 0.7f * Mathf.Sin(2f * Mathf.PI * 1870f * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * 2930f * t);
                data[i] = ring * Mathf.Exp(-t * 9f) * 0.3f
                          + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 70f) * 0.8f
                          + Mathf.Sin(2f * Mathf.PI * 110f * t) * Mathf.Exp(-t * 30f) * 0.5f;
            }
            Normalize(data, 0.9f);
            Finish(data);
            _clang = AudioClip.Create("Couperet", length, 1, Rate, false);
            _clang.SetData(data, 0);
            return _clang;
        }

        static AudioClip _heartbeat;

        /// <summary>Cœur qui cogne (boum-boum, trois fois, de plus en plus vite) sur un grondement sourd.</summary>
        public static AudioClip Heartbeat()
        {
            var custom = Custom("Battement_Coeur");
            if (custom != null) return custom;
            if (_heartbeat != null) return _heartbeat;
            var rng = new System.Random(13);
            int length = Mathf.RoundToInt(Rate * 3f);
            var data = new float[length];
            float[] beats = { 0.15f, 1.05f, 1.8f, 2.4f };
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float s = Mathf.Sin(2f * Mathf.PI * 38f * t) * 0.15f * Mathf.Min(1f, t) + ((float)rng.NextDouble() * 2f - 1f) * 0.02f;
                foreach (float b in beats)
                    for (int k = 0; k < 2; k++)
                    {
                        float dt = t - b - k * 0.22f;
                        if (dt < 0f || dt > 0.3f) continue;
                        s += Mathf.Sin(2f * Mathf.PI * (55f - dt * 60f) * dt) * Mathf.Exp(-dt * 18f) * (k == 0 ? 1f : 0.7f);
                    }
                data[i] = s;
            }
            Normalize(data, 0.9f);
            Finish(data);
            _heartbeat = AudioClip.Create("Coeur", length, 1, Rate, false);
            _heartbeat.SetData(data, 0);
            return _heartbeat;
        }

        static AudioClip _growl;

        /// <summary>
        /// Le Chef : grognement grave et rauque (voix qui vibre), puis respiration lourde.
        /// Joué de temps en temps : on l'entend approcher avant de le voir.
        /// </summary>
        public static AudioClip ChefGrowl()
        {
            if (_growl != null) return _growl;
            if ((_growl = Custom("Chef_Grognement")) != null) return _growl;
            var rng = new System.Random(99);
            int length = Mathf.RoundToInt(Rate * 2.2f);
            var data = new float[length];
            float phase = 0f, rasp = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                // Grognement : voix très grave qui vibre et descend.
                float freq = 70f - t * 12f + Mathf.Sin(t * 2f * Mathf.PI * 9f) * 6f;
                phase += freq / Rate;
                float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
                rasp += ((float)rng.NextDouble() * 2f - 1f - rasp) * 0.3f;
                float growlEnv = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((1.3f - t) / 0.4f);
                float roughness = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 23f);
                float growl = (saw * 0.7f + rasp * 0.6f) * roughness * growlEnv;

                // Respiration lourde (souffle filtré) après le grognement.
                float breathEnv = t > 1.3f ? Mathf.Sin(Mathf.Clamp01((t - 1.3f) / 0.9f) * Mathf.PI) : 0f;
                float breath = rasp * breathEnv * 0.5f;
                data[i] = growl + breath;
            }
            Normalize(data, 0.85f);
            data = Loopify(data);
            _growl = AudioClip.Create("Grognement du Chef", data.Length, 1, Rate, false);
            _growl.SetData(data, 0);
            return _growl;
        }

        /// <summary>Ascenseur : « ding », câbles, ronronnement du moteur qui descend.</summary>
        public static AudioClip Elevator()
        {
            if (_elevator != null) return _elevator;
            if ((_elevator = Custom("Ascenseur")) != null) return _elevator;
            var rng = new System.Random(88);
            int length = Mathf.RoundToInt(Rate * 3f);
            var data = new float[length];
            float low = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                // Ding (deux notes).
                if (t < 1.2f) data[i] += Mathf.Sin(2f * Mathf.PI * Frequency(84) * t) * Mathf.Exp(-t * 4f) * 0.35f;
                if (t > 0.25f && t < 1.5f) data[i] += Mathf.Sin(2f * Mathf.PI * Frequency(79) * (t - 0.25f)) * Mathf.Exp(-(t - 0.25f) * 4f) * 0.35f;
                // Moteur et câbles.
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.04f;
                float env = Mathf.Clamp01((t - 0.6f) / 0.6f) * Mathf.Clamp01((3f - t) / 0.6f);
                data[i] += (low * 3f + Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.1f) * env;
            }
            Normalize(data, 0.8f);
            Finish(data);
            _elevator = AudioClip.Create("Ascenseur", length, 1, Rate, false);
            _elevator.SetData(data, 0);
            return _elevator;
        }

        static AudioClip _lever;

        /// <summary>Levier de départ : « clac » métallique, cliquetis de crémaillère, puis grondement de machinerie.</summary>
        public static AudioClip LeverDeparture()
        {
            if (_lever != null) return _lever;
            if ((_lever = Custom("Levier_Depart")) != null) return _lever;
            int length = Mathf.RoundToInt(Rate * 3f);
            var data = new float[length];
            var rng = new System.Random(5);

            // Clac : choc grave + résonance métallique.
            for (int i = 0; i < Rate / 3; i++)
            {
                float t = i / (float)Rate;
                data[i] += Mathf.Sin(2f * Mathf.PI * 90f * t) * Mathf.Exp(-t * 25f) * 0.9f;
                data[i] += (Mathf.Sin(2f * Mathf.PI * 880f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * 1310f * t)) * Mathf.Exp(-t * 9f) * 0.25f;
                data[i] += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 80f) * 0.5f;
            }

            // Cliquetis de crémaillère.
            for (int c = 0; c < 10; c++)
            {
                int s = Mathf.RoundToInt((0.25f + c * 0.07f) * Rate);
                for (int i = 0; i < Rate / 80; i++)
                {
                    float t = i / (float)Rate;
                    data[s + i] += Mathf.Sin(2f * Mathf.PI * 2200f * t) * Mathf.Exp(-t * 400f) * 0.3f;
                }
            }

            // Grondement de machinerie qui monte puis s'éteint.
            float low = 0f;
            for (int i = Mathf.RoundToInt(0.4f * Rate); i < length; i++)
            {
                float t = i / (float)Rate;
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.03f;
                float env = Mathf.Clamp01((t - 0.4f) / 0.8f) * Mathf.Clamp01((3f - t) / 0.8f);
                data[i] += (low * 4f + Mathf.Sin(2f * Mathf.PI * 48f * t) * 0.4f) * env;
            }

            Normalize(data, 0.85f);
            Finish(data);
            _lever = AudioClip.Create("Levier de départ", length, 1, Rate, false);
            _lever.SetData(data, 0);
            return _lever;
        }


        static AudioClip _keys, _knock, _crack, _mumble;

        /// <summary>Trousseau de clés qui tinte à chaque pas (gardes du Level 4) : petites notes métalliques aiguës.</summary>
        public static AudioClip KeyJingle()
        {
            var custom = CustomVariant("Trousseau"); if (custom != null) return custom;
            if (_keys != null) return _keys;
            var rng = new System.Random(41);
            int length = Mathf.RoundToInt(Rate * 0.35f);
            var data = new float[length];
            for (int k = 0; k < 6; k++)
            {
                int start = Mathf.RoundToInt(Rate * (float)rng.NextDouble() * 0.12f);
                float f = 2600f + (float)rng.NextDouble() * 2600f;
                for (int i = start; i < length; i++)
                {
                    float t = (i - start) / (float)Rate;
                    data[i] += (Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 2.7f * t)) * Mathf.Exp(-t * 28f) * 0.3f;
                }
            }
            Normalize(data, 0.7f);
            Finish(data);
            _keys = AudioClip.Create("Trousseau", length, 1, Rate, false);
            _keys.SetData(data, 0);
            return _keys;
        }

        /// <summary>Deux coups secs frappés sur une porte en bois.</summary>
        public static AudioClip Knock()
        {
            var custom = CustomVariant("Coups_Porte"); if (custom != null) return custom;
            if (_knock != null) return _knock;
            var rng = new System.Random(5);
            int length = Mathf.RoundToInt(Rate * 0.9f);
            var data = new float[length];
            foreach (float at in new[] { 0f, 0.34f })
            {
                int start = Mathf.RoundToInt(Rate * at);
                for (int i = start; i < length; i++)
                {
                    float t = (i - start) / (float)Rate;
                    data[i] += (Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.9f + Mathf.Sin(2f * Mathf.PI * 410f * t) * 0.4f) * Mathf.Exp(-t * 38f)
                             + ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 160f) * 0.6f;
                }
            }
            Normalize(data, 0.95f);
            Finish(data);
            _knock = AudioClip.Create("Coups à la porte", length, 1, Rate, false);
            _knock.SetData(data, 0);
            return _knock;
        }

        /// <summary>Craquement de nuque : une rafale de petits clics secs.</summary>
        public static AudioClip NeckCrack()
        {
            var custom = CustomVariant("Craquement_Nuque"); if (custom != null) return custom;
            if (_crack != null) return _crack;
            var rng = new System.Random(99);
            int length = Mathf.RoundToInt(Rate * 0.4f);
            var data = new float[length];
            for (int k = 0; k < 7; k++)
            {
                int start = Mathf.RoundToInt(Rate * (0.02f + k * 0.04f + (float)rng.NextDouble() * 0.02f));
                for (int i = start; i < Mathf.Min(length, start + 400); i++)
                {
                    float t = (i - start) / (float)Rate;
                    data[i] += ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 900f) + Mathf.Sin(2f * Mathf.PI * 900f * t) * Mathf.Exp(-t * 300f) * 0.4f;
                }
            }
            Normalize(data, 0.8f);
            Finish(data);
            _crack = AudioClip.Create("Craquement de nuque", length, 1, Rate, false);
            _crack.SetData(data, 0);
            return _crack;
        }

        /// <summary>Marmonnement endormi : une voix sourde et indistincte (« mmh... qui est là... »).</summary>
        public static AudioClip Mumble()
        {
            var custom = CustomVariant("Marmonnement"); if (custom != null) return custom;
            if (_mumble != null) return _mumble;
            var rng = new System.Random(23);
            int length = Mathf.RoundToInt(Rate * 1.6f);
            var data = new float[length];
            float phase = 0f, noise = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float pitch = 105f + Mathf.Sin(t * 5.3f) * 18f + Mathf.Sin(t * 1.7f) * 10f;
                phase += 2f * Mathf.PI * pitch / Rate;
                noise = noise * 0.97f + ((float)rng.NextDouble() * 2f - 1f) * 0.03f;
                float syllables = Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 3.1f)) * Mathf.Clamp01(t * 4f) * Mathf.Clamp01((1.6f - t) * 3f);
                data[i] = (Mathf.Sin(phase) + 0.5f * Mathf.Sin(phase * 2f) + 0.25f * Mathf.Sin(phase * 3f) + noise * 3f) * syllables * 0.3f;
            }
            // Bouche fermée : on étouffe les aigus.
            float lp = 0f;
            for (int i = 0; i < length; i++) { lp += (data[i] - lp) * 0.12f; data[i] = lp; }
            Normalize(data, 0.6f);
            Finish(data);
            _mumble = AudioClip.Create("Marmonnement", length, 1, Rate, false);
            _mumble.SetData(data, 0);
            return _mumble;
        }

        static AudioClip _gasp;

        /// <summary>
        /// Le résident se redresse d'un coup : une inspiration brusque, haletante, la bouche ouverte (« Souffle_Resident_n »
        /// si tu en mets, sinon généré). Bruit filtré sur deux formants de voyelle « a », attaque raide, fin étranglée.
        /// </summary>
        public static AudioClip Gasp()
        {
            var custom = CustomVariant("Souffle_Resident"); if (custom != null) return custom;
            if (_gasp != null) return _gasp;
            var rng = new System.Random(77);
            int length = Mathf.RoundToInt(Rate * 0.75f);
            var data = new float[length];
            // Deux résonateurs (formants ~ 800 Hz et ~ 1 250 Hz) excités par du bruit : un souffle « voisé ».
            float f1 = 800f, f2 = 1250f, r = 0.985f;
            float a1 = 2f * r * Mathf.Cos(2f * Mathf.PI * f1 / Rate), a2 = 2f * r * Mathf.Cos(2f * Mathf.PI * f2 / Rate);
            float y1 = 0f, y1b = 0f, y2 = 0f, y2b = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                // Enveloppe : monte en 60 ms, tient, s'étrangle vers 0,5 s ; petit tremblement (gorge serrée).
                float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((0.62f - t) / 0.14f) * (0.85f + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 23f));
                // La « voyelle » se ferme un peu pendant l'inspiration (les formants descendent).
                float k = 1f - 0.25f * Mathf.Clamp01(t / 0.6f);
                a1 = 2f * r * Mathf.Cos(2f * Mathf.PI * f1 * k / Rate);
                a2 = 2f * r * Mathf.Cos(2f * Mathf.PI * f2 * k / Rate);
                float v1 = n + a1 * y1 - r * r * y1b; y1b = y1; y1 = v1;
                float v2 = n + a2 * y2 - r * r * y2b; y2b = y2; y2 = v2;
                float s = (v1 * 0.6f + v2 * 0.4f) * 0.02f + n * 0.12f; // résonance + souffle d'air
                hp = 0.97f * (hp + s - prev); prev = s; // coupe le grave (pas de grondement)
                data[i] = hp * env;
            }
            Normalize(data, 0.8f);
            Finish(data);
            _gasp = AudioClip.Create("Souffle du résident", length, 1, Rate, false);
            _gasp.SetData(data, 0);
            return _gasp;
        }

        /// <summary>
        /// Son joué une fois : enlève le décalage continu et adoucit le tout début (2,5 ms) et la toute fin (8 ms),
        /// sinon le haut-parleur fait « clic » (mesuré au banc d'essai : jusqu'à 0,48 au premier échantillon).
        /// </summary>
        static void Finish(float[] data)
        {
            int n = data.Length;
            if (n == 0) return;
            double mean = 0;
            foreach (var s in data) mean += s;
            float dc = (float)(mean / n);
            for (int i = 0; i < n; i++) data[i] -= dc;
            int fin = Mathf.Min(n / 4, Rate * 25 / 10000), fout = Mathf.Min(n / 4, Rate * 8 / 1000);
            for (int i = 0; i < fin; i++) data[i] *= i / (float)fin;
            for (int i = 0; i < fout; i++) data[n - 1 - i] *= i / (float)fout;
        }

        /// <summary>
        /// Son en boucle : la fin est fondue dans le début (fondu enchaîné de 150 ms max), puis raccourcie d'autant :
        /// la boucle repart sans claquement.
        /// </summary>
        static float[] Loopify(float[] data)
        {
            int n = data.Length;
            if (n < 64) return data;
            double mean = 0;
            foreach (var s in data) mean += s;
            float dc = (float)(mean / n);
            int x = Mathf.Min(n / 4, Rate * 15 / 100);
            var output = new float[n - x];
            for (int i = 0; i < output.Length; i++) output[i] = data[i] - dc;
            for (int i = 0; i < x; i++)
            {
                float w = i / (float)x; // 0 : la fin, 1 : le début
                float a = Mathf.Sqrt(1f - w), b = Mathf.Sqrt(w); // puissance constante
                output[i] = (data[n - x + i] - dc) * a + (data[i] - dc) * b;
            }
            return output;
        }

        static void Normalize(float[] data, float peak)
        {
            float max = 0.0001f;
            foreach (var s in data) max = Mathf.Max(max, Mathf.Abs(s));
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] *= k;
        }
    }
}
