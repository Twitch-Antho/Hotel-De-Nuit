using System.Collections.Generic;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le style commun des vidéos du jeu (disques de la salle serveur, fin avec la police) : mêmes sous-titres,
    /// mêmes cartons, dessinés à la résolution de l'écran (jamais incrustés dans la petite image filmée).
    /// </summary>
    public static class FilmGui
    {
        static readonly Color Cream = new(0.94f, 0.91f, 0.84f);
        const string Gold = "#D7B46E";

        static GUIStyle Style(float size, TextAnchor anchor, FontStyle font = FontStyle.Normal) => new(GUI.skin.label)
        {
            font = UiKit.Serif, fontSize = Mathf.RoundToInt(size), alignment = anchor, fontStyle = font, wordWrap = true, richText = true,
        };

        static void Draw(Rect r, string rich, string plain, GUIStyle style, Color color, float alpha, float s)
        {
            var old = GUI.color;
            // Ombre douce : plusieurs passes légères.
            GUI.color = new Color(0f, 0f, 0f, alpha * 0.35f);
            foreach (var o in new[] { new Vector2(2f, 3f), new Vector2(-1f, 2f), new Vector2(3f, 1f), new Vector2(0f, 4f) })
                GUI.Label(new Rect(r.x + o.x * s, r.y + o.y * s, r.width, r.height), plain, style);
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.Label(r, rich, style);
            GUI.color = old;
        }

        /// <summary>
        /// Un sous-titre (4,5 % de la hauteur de l'image), « who » en or devant s'il parle. « bottom » = bas du texte.
        /// </summary>
        public static void Subtitle(Rect frame, string who, string text, float t, float from, float to, float bottom = 0.08f)
        {
            if (t < from || t > to) return;
            float a = Mathf.Clamp01((t - from) / 0.15f) * Mathf.Clamp01((to - t) / 0.2f), s = frame.height / 1080f;
            var style = Style(47f * s, TextAnchor.LowerCenter);
            float w = Mathf.Min(frame.width * 0.86f, 1120f * s);
            bool named = !string.IsNullOrEmpty(who);
            Draw(new Rect(frame.center.x - w / 2f, frame.yMax - frame.height * bottom - 190f * s, w, 190f * s),
                named ? $"<color={Gold}>{who} :</color> {text}" : text, named ? $"{who} : {text}" : text, style, Cream, a, s);
        }

        /// <summary>Un carton : petit sur-titre doré en capitales espacées, une ou deux lignes dessous, sur fond assombri.</summary>
        public static void Card(Rect frame, string over, string text, float alpha, float dark = 0.75f)
        {
            if (alpha <= 0f) return;
            float s = frame.height / 1080f;
            var old = GUI.color;
            GUI.color = new Color(0.02f, 0.015f, 0.01f, dark * alpha);
            GUI.DrawTexture(frame, Texture2D.whiteTexture);
            GUI.color = old;
            string head = UiKit.Spaced(over.ToUpperInvariant());
            Draw(new Rect(frame.x, frame.center.y - 120f * s, frame.width, 60f * s), $"<color={Gold}>{head}</color>", head, Style(30f * s, TextAnchor.MiddleCenter), Color.white, alpha, s);
            Draw(new Rect(frame.x + frame.width * 0.1f, frame.center.y - 50f * s, frame.width * 0.8f, 170f * s), text, text, Style(58f * s, TextAnchor.UpperCenter), Cream, alpha, s);
        }

        /// <summary>Le papier à en-tête du contrat : le texte se tape à la machine, la signature arrive à la fin.</summary>
        public static void TypedLetter(Rect frame, string head, string body, string sign, float typed, float signed, float alpha)
        {
            float s = frame.height / 1080f;
            var old = GUI.color;
            GUI.color = new Color(0.04f, 0.035f, 0.03f, alpha);
            GUI.DrawTexture(frame, Texture2D.whiteTexture);
            var page = new Rect(frame.center.x - 620f * s, frame.center.y - 360f * s, 1240f * s, 720f * s);
            GUI.color = new Color(0f, 0f, 0f, 0.5f * alpha);
            GUI.DrawTexture(new Rect(page.x + 14f * s, page.y + 18f * s, page.width, page.height), Texture2D.whiteTexture);
            GUI.color = new Color(0.87f, 0.82f, 0.7f, alpha);
            GUI.DrawTexture(page, Texture2D.whiteTexture);
            var ink = new Color(0.13f, 0.1f, 0.08f, alpha);
            GUI.color = new Color(ink.r, ink.g, ink.b, 0.5f * alpha);
            GUI.DrawTexture(new Rect(page.x + 90f * s, page.y + 150f * s, page.width - 180f * s, 2f * s), Texture2D.whiteTexture);
            GUI.color = ink;
            GUI.Label(new Rect(page.x, page.y + 50f * s, page.width, 90f * s), head, Style(34f * s, TextAnchor.MiddleCenter, FontStyle.Bold));
            if (_machine == null) _machine = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Consolas" }, 40);
            if (_hand == null) _hand = Font.CreateDynamicFontFromOSFont(new[] { "Segoe Script", "Lucida Handwriting", "Georgia" }, 60);
            var type = Style(40f * s, TextAnchor.UpperLeft);
            type.font = _machine;
            type.wordWrap = false;
            GUI.Label(new Rect(page.x + 110f * s, page.y + 205f * s, page.width - 160f * s, 330f * s), body.Substring(0, Mathf.Clamp(Mathf.FloorToInt(typed), 0, body.Length)), type);
            var pen = Style(76f * s, TextAnchor.MiddleLeft);
            pen.font = _hand;
            GUI.color = new Color(0.08f, 0.1f, 0.3f, alpha * Mathf.Clamp01(signed * 4f));
            // La signature se dessine de gauche à droite.
            GUI.BeginGroup(new Rect(page.x + 800f * s, page.y + 540f * s, 380f * s * Mathf.Clamp01(signed), 140f * s));
            GUI.Label(new Rect(0f, 0f, 380f * s, 140f * s), sign, pen);
            GUI.EndGroup();
            GUI.color = old;
        }

        static Font _machine, _hand;
    }

    /// <summary>La bande-son d'une vidéo : des fonds en boucle (fondus tout seuls) et des bruits à un moment précis.</summary>
    public class FilmMix
    {
        class Track { public AudioSource source; public float goal; }
        readonly Dictionary<string, Track> _beds = new();
        readonly GameObject _owner;
        AudioSource _hits;
        float _last = -1f, _now;
        bool _muted;

        public FilmMix(GameObject owner) => _owner = owner;

        AudioSource New(bool loop)
        {
            var a = _owner.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.spatialBlend = 0f;
            a.loop = loop;
            return a;
        }

        /// <summary>À appeler une fois par image, avant les Bed et les Hit.</summary>
        public void Frame(float t, bool muted)
        {
            if (_hits == null) _hits = New(false);
            _last = t < _now ? -1f : _now;
            _now = t;
            if (muted && !_muted) _hits.Stop(); // vidéo fermée chez soi : plus rien
            _muted = muted;
            foreach (var b in _beds.Values)
            {
                b.source.volume = muted ? 0f : Mathf.MoveTowards(b.source.volume, b.goal, Time.unscaledDeltaTime * 1.6f);
                if (b.source.volume <= 0f && b.goal <= 0f && b.source.isPlaying) b.source.Stop();
                b.goal = 0f;
            }
        }

        /// <summary>Un fond sonore, tant qu'on l'appelle.</summary>
        public void Bed(string id, System.Func<AudioClip> clip, float volume, float pitch = 1f)
        {
            if (!_beds.TryGetValue(id, out var b))
            {
                b = new Track { source = New(true) };
                b.source.clip = clip();
                b.source.volume = 0f;
                _beds[id] = b;
            }
            b.goal = volume;
            b.source.pitch = pitch;
            if (!b.source.isPlaying && volume > 0f) b.source.Play();
        }

        /// <summary>Un bruit, une seule fois, quand la vidéo passe « at ».</summary>
        public void Hit(float at, System.Func<AudioClip> clip, float volume)
        {
            if (_muted || _last >= at || _now < at || _now - at > 0.5f) return;
            var c = clip();
            if (c != null) _hits.PlayOneShot(c, volume);
        }

        public void Stop()
        {
            foreach (var b in _beds.Values) { b.source.Stop(); b.source.volume = 0f; b.goal = 0f; }
            if (_hits != null) _hits.Stop();
            _last = _now = -1f;
        }
    }

    /// <summary>
    /// Les ambiances et bruitages des vidéos, générés par le code. Un fichier du même nom dans Resources/Sons les remplace.
    /// Les fonds sont réglés au même volume moyen : 0,3 de volume ≈ −30 LUFS.
    /// </summary>
    public static class FilmSounds
    {
        const int Rate = 22050;
        static readonly Dictionary<string, AudioClip> Clips = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clips.Clear();

        static float Noise(System.Random rng) => (float)rng.NextDouble() * 2f - 1f;
        static float Sin(float f, float x) => Mathf.Sin(2f * Mathf.PI * f * x);

        delegate float Sample(float x, System.Random rng);

        static AudioClip Get(string name, float seconds, bool bed, System.Func<Sample> make)
        {
            if (Clips.TryGetValue(name, out var clip) && clip != null) return clip;
            clip = ProceduralAudio.Custom(name);
            if (clip == null)
            {
                int n = (int)(Rate * seconds), fade = bed ? Rate / 4 : 0;
                var data = new float[n + fade];
                var rng = new System.Random(name.Length * 31 + name[0]);
                var f = make();
                for (int i = 0; i < data.Length; i++) data[i] = f(i / (float)Rate, rng);
                for (int i = 0; i < fade; i++) // boucle sans clic
                {
                    float k = i / (float)fade;
                    data[i] = data[i] * k + data[n + i] * (1f - k);
                }
                if (bed) System.Array.Resize(ref data, n);
                float peak = 0.0001f, sum = 0f;
                foreach (var s in data) { peak = Mathf.Max(peak, Mathf.Abs(s)); sum += s * s; }
                float gain = bed ? Mathf.Min(0.1f / Mathf.Max(0.0001f, Mathf.Sqrt(sum / data.Length)), 0.95f / peak) : 0.9f / peak;
                for (int i = 0; i < data.Length; i++) data[i] *= gain;
                clip = AudioClip.Create(name, data.Length, 1, Rate, false);
                clip.SetData(data, 0);
            }
            Clips[name] = clip;
            return clip;
        }

        /// <summary>Le fond d'une caméra de surveillance : ronflement électrique à 50 Hz et souffle de bande.</summary>
        public static AudioClip Tape() => Get("Film_Bande", 3f, true, () =>
        {
            float lp = 0f;
            return (x, rng) => { lp += (Noise(rng) - lp) * 0.35f; return Sin(50f, x) * 0.5f + Sin(100f, x) * 0.35f + Sin(150f, x) * 0.12f + lp * 0.55f; };
        });

        /// <summary>Le fourgon qui roule, vu de l'intérieur : moteur grave, tôle qui vibre, pneus.</summary>
        public static AudioClip VanInside() => Get("Film_Fourgon_Roule", 4f, true, () =>
        {
            float road = 0f, low = 0f;
            return (x, rng) =>
            {
                float n = Noise(rng);
                road += (n - road) * 0.09f;
                low += (n - low) * 0.015f;
                float bump = Mathf.Exp(-(x % 1.35f) * 14f);
                return Sin(42f, x) * 0.25f + Sin(84f, x) * 0.16f + low * 2.4f + road * 0.8f + bump * (low * 5f + Sin(190f, x) * 0.12f);
            };
        });

        /// <summary>Un tube au néon fatigué.</summary>
        public static AudioClip Neon() => Get("Film_Neon", 4f, true, () => (x, rng) =>
        {
            float buzz = Mathf.Sign(Sin(100f, x)) * 0.25f + Sin(200f, x) * 0.2f + Sin(1200f, x) * 0.04f;
            float flick = Mathf.PerlinNoise(x * 9f, 0.7f) > 0.72f ? 0.35f : 1f;
            return buzz * flick + Noise(rng) * 0.03f;
        });

        /// <summary>Le vent au col : des rafales qui sifflent.</summary>
        public static AudioClip Wind() => Get("Film_Vent", 8f, true, () =>
        {
            float a = 0f, b = 0f;
            return (x, rng) =>
            {
                float gust = 0.45f + 0.55f * Mathf.PerlinNoise(x * 0.8f, 4.2f);
                float f = 2f * Mathf.Sin(Mathf.PI * (260f + 420f * gust) / Rate);
                float n = Noise(rng);
                a += f * b;
                b += f * (n - a - b * 0.35f);
                return (b * 0.7f + a * 0.5f) * gust * gust;
            };
        });

        /// <summary>La galerie en 1911 : des pioches au loin, des gouttes d'eau, la roche qui respire.</summary>
        public static AudioClip MineBed() => Get("Film_Mine_1911", 8f, true, () =>
        {
            float low = 0f;
            var picks = new[] { 0.4f, 1.5f, 2.2f, 3.4f, 4.3f, 5.5f, 6.1f, 7.2f };
            var drops = new[] { 0.9f, 2.7f, 3.9f, 5.1f, 6.8f, 7.5f };
            return (x, rng) =>
            {
                low += (Noise(rng) - low) * 0.02f;
                float s = low * 1.6f;
                foreach (var p in picks)
                    for (int echo = 0; echo < 3; echo++)
                    {
                        float u = x - p - echo * 0.19f;
                        if (u > 0f && u < 0.5f) s += (Sin(930f, u) * 0.5f + Sin(2310f, u) * 0.25f) * Mathf.Exp(-u * 22f) * (0.42f / (1 + echo * 1.6f));
                    }
                foreach (var d in drops)
                {
                    float u = x - d;
                    if (u > 0f && u < 0.25f) s += Mathf.Sin(2f * Mathf.PI * (1300f * u + 1800f * u * u)) * Mathf.Exp(-u * 30f) * 0.5f;
                }
                return s;
            };
        });

        /// <summary>1926 : une valse jouée loin derrière les murs.</summary>
        public static AudioClip Waltz() => Get("Film_Valse_1926", 12f, true, () =>
        {
            // 8 mesures à 3 temps (0,5 s le temps) : basse, deux accords, une mélodie au violon.
            var bass = new[] { 98f, 98f, 73.4f, 73.4f, 110f, 73.4f, 98f, 98f };
            var chords = new[] { new[] { 293.7f, 392f, 493.9f }, new[] { 293.7f, 392f, 493.9f }, new[] { 293.7f, 370f, 440f }, new[] { 293.7f, 370f, 523.3f },
                new[] { 329.6f, 440f, 523.3f }, new[] { 293.7f, 370f, 523.3f }, new[] { 293.7f, 392f, 493.9f }, new[] { 293.7f, 392f, 493.9f } };
            var tune = new[] { 587.3f, 587.3f, 784f, 740f, 740f, 659.3f, 659.3f, 587.3f, 523.3f, 587.3f, 587.3f, 440f, 523.3f, 659.3f, 880f, 784f, 740f, 659.3f, 587.3f, 493.9f, 587.3f, 784f, 784f, 784f };
            float lp = 0f, lp2 = 0f;
            return (x, rng) =>
            {
                float y = x % 12f;
                int beat = Mathf.Min(23, (int)(y / 0.5f)), bar = beat / 3;
                float u = y % 0.5f, env = Mathf.Exp(-u * 5f) * Mathf.Clamp01(u * 80f), s = 0f;
                if (beat % 3 == 0) s += (Sin(bass[bar], y) + 0.4f * Sin(bass[bar] * 2f, y)) * env * 1.1f;
                else foreach (var f in chords[bar]) s += Sin(f, y) * env * 0.3f;
                float vib = 1f + 0.004f * Sin(5.5f, y);
                float hold = Mathf.Clamp01(u * 14f) * Mathf.Clamp01((0.5f - u) * 14f + 0.4f);
                s += (Sin(tune[beat] * vib, y) + 0.35f * Sin(tune[beat] * 2f * vib, y)) * 0.42f * hold;
                lp += (s - lp) * 0.16f; // derrière les murs
                lp2 += (lp - lp2) * 0.22f;
                return lp2 + Noise(rng) * 0.012f;
            };
        });

        /// <summary>Une note très grave qui tient (le démasquage).</summary>
        public static AudioClip Drone() => Get("Film_Note_Grave", 6f, true, () => (x, rng) =>
            Sin(41f, x) * 0.6f + Sin(61.5f, x) * 0.35f + Sin(82.4f, x) * 0.2f * (0.6f + 0.4f * Sin(0.5f, x)) + Noise(rng) * 0.015f);

        /// <summary>La nuit dans la rue : un souffle d'air, la ville au loin.</summary>
        public static AudioClip Night() => Get("Film_Nuit", 6f, true, () =>
        {
            float lp = 0f;
            return (x, rng) => { lp += (Noise(rng) - lp) * 0.03f; return lp * (0.7f + 0.3f * Mathf.PerlinNoise(x * 0.7f, 8f)) + Sin(2600f, x) * 0.004f * Mathf.Max(0f, Sin(3f, x)); };
        });

        /// <summary>Quelqu'un qui respire trop vite, de peur.</summary>
        public static AudioClip Panic() => Get("Film_Respiration", 3.2f, true, () =>
        {
            float lp = 0f, hp = 0f;
            return (x, rng) =>
            {
                float n = Noise(rng);
                lp += (n - lp) * 0.28f;
                hp += (lp - hp) * 0.06f;
                float u = x % 0.8f;
                float env = u < 0.32f ? Mathf.Sin(u / 0.32f * Mathf.PI) * 0.7f : u > 0.38f ? Mathf.Sin((u - 0.38f) / 0.42f * Mathf.PI) : 0f;
                return (lp - hp) * env;
            };
        });

        /// <summary>La bande qui craque : une image saute.</summary>
        public static AudioClip Glitch() => Get("Film_Craquement", 0.45f, false, () => (x, rng) =>
        {
            float gate = Mathf.PerlinNoise(x * 70f, 2.3f) > 0.45f ? 1f : 0.1f;
            return (Noise(rng) * 0.7f + Mathf.Sign(Sin(740f, x)) * 0.3f) * gate * Mathf.Clamp01((0.45f - x) / 0.25f);
        });

        /// <summary>Le lecteur qui démarre : un gros bouton, puis la bande qui se tend.</summary>
        public static AudioClip Play() => Get("Film_Lecture", 0.7f, false, () => (x, rng) =>
            (Noise(rng) * 0.6f + Sin(160f, x)) * Mathf.Exp(-x * 45f)
            + (x > 0.14f ? (Noise(rng) * 0.5f + Sin(95f, x)) * Mathf.Exp(-(x - 0.14f) * 30f) * 0.8f : 0f)
            + (x > 0.2f ? Mathf.Sin(2f * Mathf.PI * (200f + 500f * (x - 0.2f)) * x) * 0.06f * Mathf.Clamp01((0.7f - x) / 0.3f) : 0f));

        /// <summary>Une touche de machine à écrire.</summary>
        public static AudioClip Key() => Get("Film_Touche", 0.12f, false, () => (x, rng) =>
            (Noise(rng) * 0.8f + Sin(2300f, x) * 0.4f) * Mathf.Exp(-x * 130f) + Sin(310f, x) * Mathf.Exp(-x * 60f) * 0.4f);

        /// <summary>Le chariot de la machine qui revient, et sa clochette.</summary>
        public static AudioClip CarriageReturn() => Get("Film_Chariot_Machine", 0.6f, false, () => (x, rng) =>
        {
            float zip = x < 0.32f ? Noise(rng) * 0.35f * Mathf.Exp(-(x * 60f % 1f) * 5f) : 0f;
            float stop = x > 0.32f ? Noise(rng) * Mathf.Exp(-(x - 0.32f) * 70f) : 0f;
            return zip + stop + Sin(2093f, x) * Mathf.Exp(-x * 9f) * 0.3f;
        });

        /// <summary>Une plume qui gratte le papier.</summary>
        public static AudioClip Pen() => Get("Film_Plume", 0.9f, false, () =>
        {
            float lp = 0f;
            return (x, rng) => { float n = Noise(rng); lp += (n - lp) * 0.4f; return (n - lp) * Mathf.Max(0f, Sin(3.6f, x) * 0.7f + 0.3f) * Mathf.Clamp01((0.9f - x) * 6f); };
        });

        /// <summary>Le caoutchouc qui s'étire (1 s)...</summary>
        public static AudioClip Stretch() => Get("Film_Caoutchouc", 1f, false, () =>
        {
            float phase = 0f;
            return (x, rng) =>
            {
                phase += (120f + 260f * x * x + 30f * Mathf.PerlinNoise(x * 25f, 1f)) / Rate;
                float stick = Mathf.PerlinNoise(x * 45f, 6f) > 0.42f ? 1f : 0.15f;
                return ((phase % 1f * 2f - 1f) * 0.5f + Noise(rng) * 0.15f) * stick * Mathf.Clamp01(x * 5f);
            };
        });

        /// <summary>... puis qui claque.</summary>
        public static AudioClip Snap() => Get("Film_Claque", 0.35f, false, () => (x, rng) =>
            Noise(rng) * Mathf.Exp(-x * 55f) + Sin(210f - 180f * x, x) * Mathf.Exp(-x * 18f) * 0.8f);

        /// <summary>Une lettre de néon qui s'allume.</summary>
        public static AudioClip NeonLetter() => Get("Film_Neon_Lettre", 0.3f, false, () => (x, rng) =>
            Noise(rng) * Mathf.Exp(-x * 160f) * 0.8f + Mathf.Sign(Sin(100f, x)) * 0.3f * Mathf.Exp(-x * 9f) + Sin(3100f, x) * Mathf.Exp(-x * 50f) * 0.3f);

        /// <summary>Des briques qui s'écroulent.</summary>
        public static AudioClip Bricks() => Get("Film_Briques", 1.3f, false, () =>
        {
            float low = 0f;
            var hits = new[] { 0f, 0.28f, 0.36f, 0.5f, 0.57f, 0.72f, 0.9f };
            return (x, rng) =>
            {
                float n = Noise(rng), s = 0f;
                low += (n - low) * 0.12f;
                for (int i = 0; i < hits.Length; i++)
                {
                    float u = x - hits[i];
                    if (u > 0f) s += (low * 2f + Sin(150f + i * 37f, u) * 0.6f + n * 0.25f) * Mathf.Exp(-u * 26f) * (i == 0 ? 1.2f : 0.6f);
                }
                return s;
            };
        });
    }
}
