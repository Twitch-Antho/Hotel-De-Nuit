using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Ce qu'on voit et entend quand un coup porte (monstre ou joueur), joué chez tout le monde
    /// (GameManager.HitEffectRpc, envoyé par le serveur) :
    /// le corps entier rougit (0,85 → 0 en 0,25 s), 20 à 40 gouttes rouges jaillissent du point d'impact (0,4 s),
    /// et un son d'impact (chair pour le bâton et le poing, coupure pour l'épée).
    /// Les monstres ne meurent jamais : c'est juste pour que chaque coup se voie et se sente.
    /// </summary>
    public static class HitFeedback
    {
        static Material _blood;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _blood = null;

        public static void Play(GameObject target, Vector3 point, Vector3 direction, ItemType weapon)
        {
            if (target == null) return;

            // Les statues de chevalier sont en pierre : pas de rouge ni de sang, mais des étincelles et un son de pierre
            // frappée (l'extinction des fissures est faite par KnightStatueRig, via KnightMonster.Frozen).
            if (target.GetComponent<Monsters.KnightMonster>() != null)
            {
                StoneSparks(point, direction);
                PlayAt(point, HitSounds.Stone(), weapon == ItemType.Epee ? 1f : 0.85f);
                return;
            }

            // Le corps rougit (le joueur local ne voit pas son propre corps : pas de flash pour lui).
            var player = target.GetComponent<PlayerNetwork>();
            Renderer[] renderers = player != null ? player.bodyRenderers : target.GetComponentsInChildren<Renderer>();
            if (player == null || !player.IsOwner) HitFlash.Begin(target, renderers);

            Blood(point, direction);

            var clip = weapon == ItemType.Epee ? HitSounds.Slash() : weapon == ItemType.Baton ? HitSounds.Flesh() : HitSounds.Punch();
            var go = new GameObject("Son d'impact");
            go.transform.position = point;
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 25f;
            source.pitch = Random.Range(0.92f, 1.08f);
            source.PlayOneShot(clip, 0.9f);
            Object.Destroy(go, clip.length + 0.2f);
        }

        static void PlayAt(Vector3 point, AudioClip clip, float volume)
        {
            var go = new GameObject("Son d'impact (pierre)");
            go.transform.position = point;
            var source = go.AddComponent<AudioSource>();
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = 28f;
            source.pitch = Random.Range(0.9f, 1.1f);
            source.PlayOneShot(clip, volume);
            Object.Destroy(go, clip.length + 0.2f);
        }

        static Material _spark;

        /// <summary>
        /// Gerbe d'étincelles orange et d'éclats de pierre au point d'impact (coup sur une statue). Renvoie l'objet
        /// (détruit tout seul en jeu ; dans l'éditeur, c'est l'appelant qui le détruit).
        /// </summary>
        public static ParticleSystem StoneSparks(Vector3 point, Vector3 direction)
        {
            if (_spark == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader != null)
                {
                    _spark = new Material(shader) { name = "Étincelles" };
                    _spark.SetColor("_BaseColor", new Color(1f, 0.55f, 0.15f));
                    _spark.SetFloat("_Surface", 1f);
                    _spark.SetFloat("_Blend", 2f); // additif
                    _spark.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    _spark.EnableKeyword("_BLENDMODE_ADD");
                    _spark.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    _spark.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
                    _spark.SetFloat("_ZWrite", 0f);
                    _spark.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
            }
            var go = new GameObject("Impact (étincelles)");
            go.transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction.sqrMagnitude > 0.01f ? -direction : Vector3.back));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.42f, 0.1f));
            main.gravityModifier = 1.2f;
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)30, (short)50) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.03f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.03f;
            renderer.lengthScale = 1f;
            if (_spark != null) renderer.sharedMaterial = _spark;
            ps.Play();
            if (Application.isPlaying) Object.Destroy(go, 1f);
            return ps;
        }

        /// <summary>20 à 40 gouttes rouges sombres projetées dans le sens du coup, qui retombent (0,4 s).</summary>
        static void Blood(Vector3 point, Vector3 direction)
        {
            if (_blood == null) _blood = Resources.Load<Material>("SangImpact");
            var go = new GameObject("Impact (sang)");
            go.transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction.sqrMagnitude > 0.01f ? direction : Vector3.forward));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.1f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.02f, 0.02f), new Color(0.85f, 0.05f, 0.04f));
            main.gravityModifier = 1.6f;
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)20, (short)40) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.04f;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (_blood != null) renderer.sharedMaterial = _blood;
            ps.Play();
            Object.Destroy(go, 1f);
        }

        /// <summary>Le flash rouge sur tout le corps (via MaterialPropertyBlock, sans toucher aux matériaux).</summary>
        public class HitFlash : MonoBehaviour
        {
            const float Duration = 0.25f, Peak = 0.85f;
            static readonly Color Red = new Color32(0xFF, 0x10, 0x10, 0xFF);

            Renderer[] _renderers;
            Color[] _base;
            bool[] _hadBase;
            float _start;
            MaterialPropertyBlock _block;

            public static void Begin(GameObject target, Renderer[] renderers)
            {
                if (renderers == null || renderers.Length == 0) return;
                var flash = target.GetComponent<HitFlash>();
                if (flash != null) { flash._start = Time.time; return; } // coup pendant un flash : on repart du rouge
                flash = target.AddComponent<HitFlash>();
                flash._renderers = renderers;
                flash._start = Time.time;
                flash._block = new MaterialPropertyBlock();
                flash._base = new Color[renderers.Length];
                flash._hadBase = new bool[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null || r is ParticleSystemRenderer) continue;
                    r.GetPropertyBlock(flash._block);
                    flash._hadBase[i] = flash._block.HasColor(BaseColor);
                    var m = r.sharedMaterial;
                    flash._base[i] = flash._hadBase[i] ? flash._block.GetColor(BaseColor)
                        : m != null && m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white;
                }
                flash.Apply(Peak);
            }

            void Apply(float k)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    var r = _renderers[i];
                    if (r == null || r is ParticleSystemRenderer) continue;
                    r.GetPropertyBlock(_block);
                    var c = Color.Lerp(_base[i], Red, k);
                    c.a = _base[i].a;
                    _block.SetColor(BaseColor, c);
                    _block.SetColor(EmissionColor, Red * (k * 1.5f)); // brille si le matériau a de l'émission
                    r.SetPropertyBlock(_block);
                }
            }

            void Restore()
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    var r = _renderers[i];
                    if (r == null || r is ParticleSystemRenderer) continue;
                    r.GetPropertyBlock(_block);
                    if (_hadBase[i]) _block.SetColor(BaseColor, _base[i]);
                    else _block.Clear();
                    if (_hadBase[i]) _block.SetColor(EmissionColor, Color.black);
                    r.SetPropertyBlock(_block);
                }
            }

            void Update()
            {
                float t = (Time.time - _start) / Duration;
                if (t >= 1f) { Destroy(this); return; }
                Apply(Peak * (1f - t));
            }

            void OnDestroy() => Restore();
        }
    }

    /// <summary>Sons d'impact et de souffle coupé, fabriqués par le code (pas de fichier).</summary>
    public static class HitSounds
    {
        const int Rate = 44100;
        static AudioClip _flesh, _slash, _punch, _breath, _stone;

        /// <summary>Pierre frappée : un claquement sec et minéral, un tintement bref, du gravier qui retombe.</summary>
        public static AudioClip Stone() => _stone ??= Make("Pierre frappée", 0.6f, 15, (t, noise, lp) =>
            (noise - lp) * Mathf.Exp(-t * 60f) * 0.9f
            + Mathf.Sin(2f * Mathf.PI * 1850f * t) * Mathf.Exp(-t * 28f) * 0.25f
            + Mathf.Sin(2f * Mathf.PI * 2730f * t) * Mathf.Exp(-t * 35f) * 0.15f
            + lp * Mathf.Exp(-t * 22f) * 1.4f
            + (noise > 0.985f ? noise : 0f) * Mathf.Exp(-t * 6f) * 0.5f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _flesh = _slash = _punch = _breath = null; }

        /// <summary>Coup de bâton dans la chair : choc sourd et grave, un peu de « claque ».</summary>
        public static AudioClip Flesh() => _flesh ??= Make("Impact chair", 0.32f, 11, (t, noise, lp) =>
            Mathf.Sin(2f * Mathf.PI * (95f - 60f * t) * t) * Mathf.Exp(-t * 16f) * 0.9f + lp * Mathf.Exp(-t * 30f) * 2.5f + noise * Mathf.Exp(-t * 90f) * 0.35f);

        /// <summary>Coupure d'épée : sifflement aigu qui descend, puis entaille humide.</summary>
        public static AudioClip Slash() => _slash ??= Make("Impact coupure", 0.38f, 12, (t, noise, lp) =>
            (noise - lp) * Mathf.Exp(-t * 14f) * 0.7f * Mathf.Clamp01(t * 60f) + Mathf.Sin(2f * Mathf.PI * (1800f - 2600f * t) * t) * Mathf.Exp(-t * 25f) * 0.12f
            + lp * Mathf.Exp(-Mathf.Abs(t - 0.06f) * 40f) * 1.8f);

        /// <summary>Coup de poing : claque courte et mate.</summary>
        public static AudioClip Punch() => _punch ??= Make("Coup de poing", 0.22f, 13, (t, noise, lp) =>
            Mathf.Sin(2f * Mathf.PI * (140f - 80f * t) * t) * Mathf.Exp(-t * 28f) * 0.7f + lp * Mathf.Exp(-t * 45f) * 2.2f);

        /// <summary>Souffle coupé (le joueur touché) : expiration brusque, grave et voilée.</summary>
        public static AudioClip Breath() => _breath ??= Make("Souffle coupé", 0.45f, 14, (t, noise, lp) =>
            lp * 2.4f * Mathf.Clamp01(t * 30f) * Mathf.Exp(-t * 7f) * (1f + 0.4f * Mathf.Sin(2f * Mathf.PI * 120f * t))
            + Mathf.Sin(2f * Mathf.PI * (180f - 60f * t) * t) * 0.18f * Mathf.Clamp01(t * 20f) * Mathf.Exp(-t * 9f));

        static AudioClip Make(string name, float seconds, int seed, System.Func<float, float, float, float> sample)
        {
            int n = Mathf.RoundToInt(Rate * seconds);
            var data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.08f;
                data[i] = Mathf.Clamp(sample(t, noise, lp), -1f, 1f) * Mathf.Clamp01((seconds - t) * 40f);
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
