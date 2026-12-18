using System;
using System.Collections.Generic;
using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Icônes des objets de la boutique, dessinées par code (formes lissées, ombre portée, reflets).
    /// En attendant de vraies images : générées une fois, puis gardées en mémoire.
    /// </summary>
    public static class ShopIcons
    {
        const int Size = 128;
        static readonly Dictionary<ShopOffer, Texture2D> Cache = new();
        static Texture2D _radial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Cache.Clear();
            UpgradeCache.Clear();
            _radial = null;
            _padlock = null;
        }

        public static Texture2D For(ItemType item) => item switch
        {
            ItemType.LampeTorche => For(ShopOffer.LampeTorche),
            ItemType.TalkieWalkie => For(ShopOffer.TalkieWalkie),
            ItemType.Epee => For(ShopOffer.Epee),
            ItemType.Baton => For(ShopOffer.Baton),
            ItemType.PiedDeBiche => For(ShopOffer.PiedDeBiche),
            _ => null,
        };

        public static Texture2D For(ShopOffer offer)
        {
            if (Cache.TryGetValue(offer, out var tex) && tex != null) return tex;
            var c = new Canvas();
            switch (offer)
            {
                case ShopOffer.LampeTorche: Flashlight(c); break;
                case ShopOffer.Piles: Batteries(c); break;
                case ShopOffer.TalkieWalkie: Talkie(c); break;
                case ShopOffer.Epee: Sword(c); break;
                case ShopOffer.Baton: Bat(c); break;
                case ShopOffer.PiedDeBiche: Crowbar(c); break;
            }
            tex = c.ToTexture();
            Cache[offer] = tex;
            return tex;
        }

        static readonly Dictionary<UpgradeType, Texture2D> UpgradeCache = new();

        /// <summary>Icônes des améliorations : éclair (endurance), fiole rouge (vie), plan déplié (chambres en plus).</summary>
        public static Texture2D For(UpgradeType upgrade)
        {
            if (UpgradeCache.TryGetValue(upgrade, out var tex) && tex != null) return tex;
            var c = new Canvas();
            switch (upgrade)
            {
                case UpgradeType.Endurance:
                    c.Shape(p => Circle(p, new Vector2(64f, 64f), 50f), new Color(0.12f, 0.3f, 0.18f));
                    c.Shape(p => Tri(p, new Vector2(74f, 110f), new Vector2(42f, 58f), new Vector2(66f, 60f)), new Color(0.55f, 0.95f, 0.45f), false);
                    c.Shape(p => Tri(p, new Vector2(54f, 18f), new Vector2(86f, 70f), new Vector2(62f, 68f)), new Color(0.55f, 0.95f, 0.45f), false);
                    break;
                case UpgradeType.Vie:
                    c.Shape(p => Circle(p, new Vector2(64f, 48f), 34f), new Color(0.75f, 0.1f, 0.12f));
                    c.Shape(p => Box(p, new Vector2(64f, 90f), new Vector2(11f, 16f), 3f), new Color(0.75f, 0.1f, 0.12f));
                    c.Shape(p => Box(p, new Vector2(64f, 110f), new Vector2(13f, 7f), 3f), Wood);
                    c.Shape(p => Box(p, new Vector2(64f, 48f), new Vector2(16f, 5f), 1f), Color.white, false);
                    c.Shape(p => Box(p, new Vector2(64f, 48f), new Vector2(5f, 16f), 1f), Color.white, false);
                    c.Shape(p => Circle(p, new Vector2(50f, 62f), 7f), new Color(1f, 1f, 1f, 0.35f), false);
                    break;
                default:
                    c.Shape(p => Box(Rot(p, new Vector2(64f, 64f), 6f), Vector2.zero, new Vector2(48f, 38f), 3f), new Color(0.93f, 0.86f, 0.62f));
                    foreach (var x in new[] { -16f, 16f })
                        c.Shape(p => Box(Rot(p, new Vector2(64f, 64f), 6f), new Vector2(x, 0f), new Vector2(1f, 38f), 0f), new Color(0.6f, 0.5f, 0.32f), false);
                    c.Shape(p => Box(Rot(p, new Vector2(64f, 64f), 6f), new Vector2(-30f, 10f), new Vector2(10f, 14f), 0f), new Color(0.35f, 0.25f, 0.15f, 0.5f), false);
                    c.Shape(p => Box(Rot(p, new Vector2(64f, 64f), 6f), new Vector2(0f, -12f), new Vector2(10f, 12f), 0f), new Color(0.35f, 0.25f, 0.15f, 0.5f), false);
                    c.Shape(p => Circle(p, new Vector2(96f, 96f), 20f), Gold);
                    c.Shape(p => Box(p, new Vector2(96f, 96f), new Vector2(11f, 3f), 1f), new Color(0.3f, 0.18f, 0.05f), false);
                    c.Shape(p => Box(p, new Vector2(96f, 96f), new Vector2(3f, 11f), 1f), new Color(0.3f, 0.18f, 0.05f), false);
                    break;
            }
            tex = c.ToTexture();
            UpgradeCache[upgrade] = tex;
            return tex;
        }

        static Texture2D _padlock;

        /// <summary>Cadenas doré (pages verrouillées du carnet).</summary>
        public static Texture2D Padlock()
        {
            if (_padlock != null) return _padlock;
            var c = new Canvas();
            c.Shape(p => Mathf.Abs(Box(p, new Vector2(64f, 84f), new Vector2(24f, 26f), 22f)) - 6f, Steel);
            c.Shape(p => Box(p, new Vector2(64f, 46f), new Vector2(36f, 30f), 7f), Gold);
            c.Shape(p => Box(p, new Vector2(64f, 62f), new Vector2(32f, 2f), 1f), new Color(1f, 1f, 1f, 0.3f), false);
            c.Shape(p => Circle(p, new Vector2(64f, 50f), 7f), new Color(0.2f, 0.13f, 0.05f), false);
            c.Shape(p => Box(p, new Vector2(64f, 38f), new Vector2(3f, 9f), 1f), new Color(0.2f, 0.13f, 0.05f), false);
            _padlock = c.ToTexture();
            return _padlock;
        }

        /// <summary>Halo doré flou derrière les icônes.</summary>
        public static Texture2D Radial()
        {
            if (_radial != null) return _radial;
            const int s = 64;
            _radial = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                float a = Mathf.Clamp01(1f - d);
                _radial.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            _radial.Apply();
            return _radial;
        }

        // ------------------------------------------------------------------
        // Dessins (repère : 0..128, y vers le haut)
        // ------------------------------------------------------------------

        static readonly Color Black = new(0.12f, 0.12f, 0.14f), Steel = new(0.72f, 0.75f, 0.8f), Gold = new(0.95f, 0.75f, 0.3f),
            Wood = new(0.55f, 0.33f, 0.16f), Red = new(0.85f, 0.15f, 0.12f), Warm = new(1f, 0.93f, 0.7f);

        static void Flashlight(Canvas c)
        {
            var o = new Vector2(58f, 58f);
            const float a = 30f;
            // Faisceau.
            c.Shape(p => Tri(Rot(p, o, a), new Vector2(46f, 0f), new Vector2(84f, 26f), new Vector2(84f, -26f)), new Color(1f, 0.92f, 0.6f, 0.35f), false);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(-12f, 0f), new Vector2(32f, 10f), 4f), Black);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(-12f, 5f), new Vector2(30f, 2f), 2f), new Color(0.3f, 0.3f, 0.34f), false);
            for (int i = 0; i < 4; i++)
                c.Shape(p => Box(Rot(p, o, a), new Vector2(-36f + i * 7f, 0f), new Vector2(1.5f, 10.5f), 0f), new Color(0.05f, 0.05f, 0.06f), false);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(29f, 0f), new Vector2(11f, 16f), 3f), new Color(0.2f, 0.2f, 0.23f));
            c.Shape(p => Box(Rot(p, o, a), new Vector2(41f, 0f), new Vector2(3f, 14f), 2f), Warm, false);
            c.Shape(p => Circle(Rot(p, o, a), new Vector2(0f, 11f), 3.5f), Red, false);
        }

        static void Batteries(Canvas c)
        {
            foreach (var (x, tilt) in new[] { (46f, -8f), (82f, 8f) })
            {
                var o = new Vector2(x, 60f);
                c.Shape(p => Box(Rot(p, o, tilt), Vector2.zero, new Vector2(15f, 34f), 6f), new Color(0.15f, 0.55f, 0.3f));
                c.Shape(p => Box(Rot(p, o, tilt), new Vector2(0f, -20f), new Vector2(15f, 14f), 6f), Black, false);
                c.Shape(p => Box(Rot(p, o, tilt), new Vector2(0f, 38f), new Vector2(6f, 4f), 2f), Steel);
                c.Shape(p => Box(Rot(p, o, tilt), new Vector2(-8f, 6f), new Vector2(3f, 24f), 2f), new Color(1f, 1f, 1f, 0.25f), false);
                c.Shape(p => Box(Rot(p, o, tilt), new Vector2(0f, 14f), new Vector2(6f, 1.6f), 0f), Gold, false);
                c.Shape(p => Box(Rot(p, o, tilt), new Vector2(0f, 14f), new Vector2(1.6f, 6f), 0f), Gold, false);
            }
            // Éclair de charge.
            c.Shape(p => Tri(p, new Vector2(66f, 112f), new Vector2(58f, 94f), new Vector2(68f, 96f)), Gold, false);
            c.Shape(p => Tri(p, new Vector2(62f, 86f), new Vector2(70f, 104f), new Vector2(60f, 102f)), Gold, false);
        }

        static void Talkie(Canvas c)
        {
            c.Shape(p => Box(p, new Vector2(78f, 100f), new Vector2(3.5f, 18f), 2f), Black);
            c.Shape(p => Circle(p, new Vector2(78f, 119f), 4.5f), Red, false);
            c.Shape(p => Box(p, new Vector2(64f, 56f), new Vector2(24f, 42f), 8f), new Color(0.18f, 0.19f, 0.22f));
            c.Shape(p => Box(p, new Vector2(64f, 76f), new Vector2(16f, 11f), 3f), new Color(0.35f, 0.75f, 0.45f), false);
            c.Shape(p => Box(p, new Vector2(60f, 79f), new Vector2(9f, 2f), 0f), new Color(0.1f, 0.3f, 0.15f), false);
            for (int i = 0; i < 5; i++)
                c.Shape(p => Box(p, new Vector2(64f, 46f - i * 6f), new Vector2(15f, 1.5f), 1f), new Color(0.06f, 0.06f, 0.07f), false);
            c.Shape(p => Box(p, new Vector2(39f, 62f), new Vector2(2.5f, 9f), 1f), Gold, false);
            c.Shape(p => Box(p, new Vector2(56f, 90f), new Vector2(3f, 4f), 1f), new Color(1f, 1f, 1f, 0.15f), false);
        }

        static void Sword(Canvas c)
        {
            var o = new Vector2(64f, 64f);
            const float a = -45f;
            c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, 14f), new Vector2(7f, 38f), 1f), Steel);
            c.Shape(p => Tri(Rot(p, o, a), new Vector2(-7f, 52f), new Vector2(7f, 52f), new Vector2(0f, 66f)), Steel);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, 14f), new Vector2(1.2f, 36f), 0f), new Color(1f, 1f, 1f, 0.7f), false);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, -26f), new Vector2(20f, 4f), 2f), Gold);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, -40f), new Vector2(4.5f, 11f), 2f), Wood);
            c.Shape(p => Circle(Rot(p, o, a), new Vector2(0f, -55f), 6f), Gold);
        }

        static void Bat(Canvas c)
        {
            var o = new Vector2(64f, 64f);
            const float a = -40f;
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(0f, -46f), new Vector2(0f, 46f), y => Mathf.Lerp(4f, 11f, Mathf.InverseLerp(-20f, 46f, y))), Wood);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, -32f), new Vector2(4.8f, 14f), 2f), Black, false);
            for (int i = 0; i < 4; i++)
                c.Shape(p => Box(Rot(p, o, a), new Vector2(0f, -42f + i * 7f), new Vector2(5f, 0.8f), 0f), new Color(0.3f, 0.3f, 0.3f), false);
            c.Shape(p => Circle(Rot(p, o, a), new Vector2(0f, -50f), 6f), Black);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(-5f, 22f), new Vector2(1.6f, 20f), 1f), new Color(1f, 1f, 1f, 0.2f), false);
            // Clous plantés : bâton de fortune.
            foreach (var y in new[] { 30f, 38f })
                c.Shape(p => Box(Rot(p, o, a), new Vector2(12f, y), new Vector2(4f, 1f), 0f), Steel, false);
        }

        /// <summary>Pied de biche peint en rouge : barre en diagonale, crochet en haut, griffe fendue en bas.</summary>
        static void Crowbar(Canvas c)
        {
            var o = new Vector2(64f, 64f);
            const float a = 35f;
            var red = new Color(0.72f, 0.12f, 0.1f);
            // Barre.
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(0f, -44f), new Vector2(0f, 34f), _ => 5f), red);
            // Crochet (arc approché par trois segments) au bout de la barre.
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(0f, 34f), new Vector2(-6f, 46f), _ => 5f), red);
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(-6f, 46f), new Vector2(-18f, 50f), _ => 5f), red);
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(-18f, 50f), new Vector2(-26f, 42f), _ => 4.5f), Steel);
            // Griffe fendue, en acier nu.
            c.Shape(p => Capsule(Rot(p, o, a), new Vector2(0f, -44f), new Vector2(7f, -54f), _ => 4.5f), Steel);
            c.Shape(p => Box(Rot(p, o, a), new Vector2(5f, -52f), new Vector2(0.9f, 5f), 0f), Black, false);
            // Reflet.
            c.Shape(p => Box(Rot(p, o, a), new Vector2(-2.2f, -4f), new Vector2(1.2f, 30f), 1f), new Color(1f, 1f, 1f, 0.25f), false);
        }

        // ------------------------------------------------------------------
        // Distances signées (négatif = dedans)
        // ------------------------------------------------------------------

        static Vector2 Rot(Vector2 p, Vector2 origin, float degrees)
        {
            float r = -degrees * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            var d = p - origin;
            return new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
        }

        static float Circle(Vector2 p, Vector2 c, float r) => Vector2.Distance(p, c) - r;

        static float Box(Vector2 p, Vector2 c, Vector2 half, float round)
        {
            var q = new Vector2(Mathf.Abs(p.x - c.x) - half.x + round, Mathf.Abs(p.y - c.y) - half.y + round);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        static float Capsule(Vector2 p, Vector2 a, Vector2 b, Func<float, float> radius)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            var closest = a + ab * t;
            return Vector2.Distance(p, closest) - radius(closest.y);
        }

        static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Edge(Vector2 u, Vector2 v)
            {
                var e = v - u;
                var n = new Vector2(e.y, -e.x).normalized;
                return Vector2.Dot(p - u, n);
            }
            float s = Mathf.Sign((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
            // Normale (e.y, -e.x) = côté droit de l'arête : l'extérieur pour un triangle dans le sens trigo.
            return Mathf.Max(Edge(a, b) * s, Mathf.Max(Edge(b, c) * s, Edge(c, a) * s));
        }

        /// <summary>Petite toile : chaque forme est lissée, avec une ombre portée et un dégradé de lumière.</summary>
        class Canvas
        {
            readonly Color[] _px = new Color[Size * Size];

            public void Shape(Func<Vector2, float> sdf, Color color, bool shadow = true)
            {
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    int i = y * Size + x;
                    if (shadow)
                    {
                        float ds = sdf(p + new Vector2(-3f, 4f));
                        float sa = Mathf.Clamp01(1f - ds / 5f) * 0.35f;
                        if (sa > 0f) Blend(i, new Color(0f, 0f, 0f, sa));
                    }
                    float d = sdf(p);
                    float cover = Mathf.Clamp01(0.5f - d);
                    if (cover <= 0f) continue;
                    // Lumière venant d'en haut à gauche + liseré sombre sur le bord.
                    float shade = 0.85f + 0.3f * ((p.y - p.x) / Size + 0.5f);
                    var col = new Color(color.r * shade, color.g * shade, color.b * shade, color.a);
                    if (d > -1.5f) col = Color.Lerp(col, col * 0.55f, 0.6f);
                    col.a = color.a * cover;
                    Blend(i, col);
                }
            }

            void Blend(int i, Color c)
            {
                var dst = _px[i];
                float a = c.a + dst.a * (1f - c.a);
                if (a <= 0f) return;
                _px[i] = new Color(
                    (c.r * c.a + dst.r * dst.a * (1f - c.a)) / a,
                    (c.g * c.a + dst.g * dst.a * (1f - c.a)) / a,
                    (c.b * c.a + dst.b * dst.a * (1f - c.a)) / a, a);
            }

            public Texture2D ToTexture()
            {
                var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
                tex.SetPixels(_px);
                tex.Apply();
                return tex;
            }
        }
    }
}
