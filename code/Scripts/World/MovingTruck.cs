using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le camion de « DÉMÉNAGEMENTS NOCTURNES », garé de nuit devant l'hôtel : c'est le lobby (salle d'attente).
    /// Les joueurs y sont assis (4 sièges face à face). Au début, le camion roule encore un peu (secousses, moteur),
    /// l'ampoule grillagée se balance. Quand l'hôte lance la partie : coup de frein, les portes arrière s'ouvrent,
    /// fondu au noir, et les joueurs se retrouvent devant l'hôtel.
    /// Tout est visuel (calculé sur chaque PC) ; le serveur ne fait que donner le top départ (GameManager).
    /// </summary>
    public class MovingTruck : MonoBehaviour
    {
        public static MovingTruck Instance { get; private set; }

        [Header("Sièges (point = position du joueur assis, regard vers l'allée)")]
        public Transform[] seats = new Transform[4];

        [Header("Portes arrière (pivots des charnières)")]
        public Transform doorLeft;
        public Transform doorRight;
        [Tooltip("Angle des portes entrouvertes / grandes ouvertes.")]
        public float ajarAngle = 22f;
        public float openAngle = 105f;

        [Header("Ampoule de chantier")]
        public Transform bulbPivot;
        public Light bulbLight;

        [Header("Sons")]
        public AudioSource engine;

        [Header("Apparition d'un joueur sur son siège")]
        [Tooltip("Colonne de lumière dorée (transparent, émissif).")]
        public Material beamMaterial;
        [Tooltip("Particules dorées.")]
        public Material sparkMaterial;
        [Tooltip("Traits de pluie de la cinématique d'arrivée.")]
        public Material rainMaterial;

        [Header("Arrivée")]
        [Tooltip("Durée pendant laquelle le camion roule encore, au début du lobby.")]
        public float driveDuration = 6f;

        /// <summary>Le joueur assis descend de ce siège quand la partie est lancée (heure de départ, Time.time).</summary>
        public static float DepartureTime { get; private set; } = -100f;
        /// <summary>Durée de la cinématique d'arrivée (TruckCinematic). Le serveur téléporte les joueurs à ce moment-là (ou avant, si on la passe).</summary>
        public static float DepartureDuration { get; private set; } = TruckCinematic.FullDuration;
        public static float DurationFor(bool brief) => TruckCinematic.FullDuration - (brief ? TruckCinematic.BriefFrom : 0f);
        /// <summary>Angle des portes imposé par la cinématique (null : elles vivent leur vie).</summary>
        public static float? DoorsOverride;

        float _arrival = -100f;
        float _doors;
        float _swing, _swingVelocity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            DepartureTime = -100f;
            SkipNextArrivalCinematic = false;
            DoorsOverride = null;
            DepartureDuration = TruckCinematic.FullDuration;
        }

        void Awake()
        {
            Instance = this;
            _cinematic = gameObject.AddComponent<TruckCinematic>();
        }

        TruckCinematic _cinematic;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Le lobby commence (le joueur local vient d'arriver) : le camion roule encore quelques secondes.</summary>
        public void BeginArrival()
        {
            _arrival = Time.time;
            DepartureTime = -100f;
            // On arrive assis dans le camion qui roule ; la cinématique, c'est l'arrivée à l'hôtel, quand l'hôte lance la partie.
            SkipNextArrivalCinematic = false;
        }

        /// <summary>Le menu principal vient de faire entrer la caméra dans le camion : on saute la cinématique d'arrivée.</summary>
        public static bool SkipNextArrivalCinematic;

        /// <summary>L'hôte a lancé la partie (chez tout le monde) : la cinématique d'arrivée, entière ou courte.</summary>
        public void BeginDeparture(bool brief)
        {
            DepartureTime = Time.time;
            DepartureDuration = DurationFor(brief);
            if (_cinematic != null) _cinematic.PlayDeparture(GameManager.Instance != null ? Mathf.Clamp(GameManager.Instance.StartLevel.Value, 1, GameManager.LastLevel) : 1, brief);
        }

        /// <summary>Nid-de-poule : l'ampoule se balance.</summary>
        public void Jolt(float push) => _swingVelocity += push * 0.1f;

        public static bool Departing => Time.time - DepartureTime < DepartureDuration + 1.2f;

        /// <summary>0 → 1 : le camion roule (secousses), puis s'arrête.</summary>
        public float Driving => Mathf.Clamp01(1f - (Time.time - _arrival - driveDuration * 0.7f) / (driveDuration * 0.3f));

        void Update()
        {
            float t = Time.time;
            bool lobby = GameManager.Instance != null && GameManager.Instance.Phase.Value == GamePhase.Attente;

            // Moteur : fort pendant qu'il roule, ralenti ensuite, coupé après le départ.
            if (engine != null)
            {
                if (engine.clip == null)
                {
                    engine.clip = TruckSounds.Engine();
                    engine.loop = true;
                    engine.volume = 0f;
                    engine.Play();
                }
                float drive = lobby ? Driving : 0f;
                float target = lobby ? Mathf.Lerp(0.12f, 0.55f, drive) : 0f;
                engine.volume = Mathf.MoveTowards(engine.volume, target, Time.deltaTime * 0.6f);
                engine.pitch = Mathf.Lerp(0.75f, 1.05f, drive);
            }

            // Secousses de la route (le joueur assis les sent).
            float driving = lobby ? Driving : 0f;
            if (driving > 0.01f && Random.value < Time.deltaTime * 1.4f) CameraShake.Add(0.25f * driving, 0.25f);

            // Ampoule : un pendule amorti, relancé par les secousses et le freinage.
            float push = driving * Mathf.Sin(t * 2.3f) * 1.5f + (Time.time - DepartureTime < 0.4f ? 30f : 0f);
            _swingVelocity += (-_swing * 9f + push) * Time.deltaTime;
            _swingVelocity *= Mathf.Exp(-0.6f * Time.deltaTime);
            _swing += _swingVelocity * Time.deltaTime;
            if (bulbPivot != null) bulbPivot.localRotation = Quaternion.Euler(_swing * 7f + Mathf.Sin(t * 0.9f) * 1.5f, 0f, Mathf.Sin(t * 1.3f) * 2.5f);
            if (bulbLight != null) bulbLight.intensity = 2.2f * (0.94f + 0.06f * Mathf.PerlinNoise(t * 7f, 0.2f));

            // Portes arrière : entrouvertes, grandes ouvertes au départ.
            float since = Time.time - DepartureTime;
            float doorTarget = since >= 0.5f && since < DepartureDuration + 3f ? 1f : 0f;
            _doors = Mathf.MoveTowards(_doors, doorTarget, Time.deltaTime * (doorTarget > _doors ? 1.1f : 0.5f));
            float angle = DoorsOverride ?? Mathf.Lerp(ajarAngle, openAngle, Mathf.SmoothStep(0f, 1f, _doors));
            if (doorLeft != null) doorLeft.localRotation = Quaternion.Euler(0f, -angle, 0f);
            if (doorRight != null) doorRight.localRotation = Quaternion.Euler(0f, angle, 0f);
        }

        /// <summary>Le point où se place un joueur assis sur ce siège (le corps est abaissé pour que les hanches soient sur l'assise).</summary>
        public bool TryGetSeat(int index, out Vector3 position, out Quaternion rotation)
        {
            position = default;
            rotation = Quaternion.identity;
            if (seats == null || index < 0 || index >= seats.Length || seats[index] == null) return false;
            position = seats[index].position + Vector3.down * SeatDrop;
            rotation = seats[index].rotation;
            return true;
        }

        /// <summary>Le squelette a les hanches à 0,95 m ; l'assise est à 0,5 m au-dessus du plancher.</summary>
        public const float SeatDrop = 0.45f;
    }

    /// <summary>Sons du camion, fabriqués par le code (pas de fichier).</summary>
    public static class TruckSounds
    {
        const int Rate = 44100;
        static AudioClip _engine, _brake, _buckle, _beep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _engine = _brake = _buckle = _beep = null; }

        /// <summary>Moteur diesel au ralenti (boucle de 2 s) : grondement grave avec des pulsations de cylindres.</summary>
        public static AudioClip Engine()
        {
            if (_engine != null) return _engine;
            int n = Rate * 2;
            var data = new float[n];
            var rng = new System.Random(7);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.02f;
                float firing = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * 25f * t)), 6f); // 25 explosions/s
                float rumble = Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 75f * t) * 0.15f;
                data[i] = (rumble * (0.6f + 0.4f * firing) + lp * 2.2f + firing * lp * 3f) * 0.5f;
            }
            // Boucle sans clic : fondu croisé du début et de la fin.
            int fade = Rate / 10;
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = data[i] * k + data[n - fade + i] * (1f - k);
            }
            System.Array.Resize(ref data, n - fade);
            _engine = AudioClip.Create("Moteur du camion", data.Length, 1, Rate, false);
            _engine.SetData(data, 0);
            return _engine;
        }

        /// <summary>Bip de recul (0,3 s) : un son carré aigu.</summary>
        public static AudioClip ReverseBeep()
        {
            if (_beep != null) return _beep;
            int n = (int)(Rate * 0.3f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float sq = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 1250f * t)) * 0.35f + Mathf.Sin(2f * Mathf.PI * 2500f * t) * 0.1f;
                data[i] = sq * Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((0.3f - t) / 0.02f);
            }
            _beep = AudioClip.Create("Bip de recul", n, 1, Rate, false);
            _beep.SetData(data, 0);
            return _beep;
        }

        /// <summary>Coup de frein : sifflement des freins à air, puis le « pfff » de la purge.</summary>
        public static AudioClip Brake()
        {
            if (_brake != null) return _brake;
            int n = (int)(Rate * 1.4f);
            var data = new float[n];
            var rng = new System.Random(3);
            float hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                hp = noise - prev;
                prev = noise;
                float squeal = Mathf.Sin(2f * Mathf.PI * (1900f + 140f * Mathf.Sin(t * 13f)) * t) * Mathf.Clamp01(t * 8f) * Mathf.Clamp01((0.55f - t) * 6f) * 0.25f;
                float hiss = hp * (t > 0.6f ? Mathf.Exp(-(t - 0.6f) * 3.5f) : 0f) * 0.6f;
                float thud = t < 0.15f ? Mathf.Sin(2f * Mathf.PI * 60f * t) * (1f - t / 0.15f) * 0.6f : 0f;
                data[i] = squeal + hiss + thud;
            }
            _brake = AudioClip.Create("Frein du camion", n, 1, Rate, false);
            _brake.SetData(data, 0);
            return _brake;
        }

        /// <summary>La ceinture qui se détache : clic métallique sec, puis la sangle qui glisse.</summary>
        public static AudioClip Buckle()
        {
            if (_buckle != null) return _buckle;
            int n = (int)(Rate * 0.6f);
            var data = new float[n];
            var rng = new System.Random(11);
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float hp = noise - prev;
                prev = noise;
                float click = (Mathf.Sin(2f * Mathf.PI * 3200f * t) * 0.5f + hp * 0.5f) * Mathf.Exp(-t * 260f);
                float click2 = t > 0.05f ? (Mathf.Sin(2f * Mathf.PI * 2500f * (t - 0.05f)) * 0.4f + hp * 0.3f) * Mathf.Exp(-(t - 0.05f) * 300f) : 0f;
                float strap = t > 0.12f ? noise * 0.18f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.12f) / 0.45f)) * (0.6f + 0.4f * Mathf.Sin(t * 90f)) : 0f;
                data[i] = click + click2 + strap;
            }
            _buckle = AudioClip.Create("Ceinture", n, 1, Rate, false);
            _buckle.SetData(data, 0);
            return _buckle;
        }
    }
}

namespace HotelDeNuit.World
{
    /// <summary>
    /// Secousses de la caméra du joueur local (camion, freinage, gros pas du Chef, coup reçu) :
    /// des impulsions qui s'additionnent et s'éteignent. PlayerNetwork applique la rotation à la caméra.
    /// </summary>
    public static class CameraShake
    {
        static float _strength, _decay;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _strength = 0f; _decay = 1f; }

        /// <summary>« strength » ≈ degrés de secousse, « duration » en secondes.</summary>
        public static void Add(float strength, float duration)
        {
            if (strength < _strength) return;
            _strength = strength;
            _decay = strength / UnityEngine.Mathf.Max(0.05f, duration);
        }

        /// <summary>Rotation à ajouter à la caméra cette image.</summary>
        public static UnityEngine.Quaternion Current()
        {
            _strength = UnityEngine.Mathf.MoveTowards(_strength, 0f, _decay * UnityEngine.Time.deltaTime);
            if (_strength <= 0.001f) return UnityEngine.Quaternion.identity;
            float t = UnityEngine.Time.time * 31f;
            float x = (UnityEngine.Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f;
            float y = (UnityEngine.Mathf.PerlinNoise(5.3f, t) - 0.5f) * 2f;
            float z = (UnityEngine.Mathf.PerlinNoise(t, 9.1f) - 0.5f) * 2f;
            return UnityEngine.Quaternion.Euler(x * _strength, y * _strength * 0.6f, z * _strength * 0.8f);
        }
    }
}

namespace HotelDeNuit.World
{
    using UnityEngine;
    using UnityEngine.Rendering;

    /// <summary>
    /// Un joueur arrive dans le camion : colonne de lumière dorée sur son siège, particules qui montent,
    /// son corps apparaît en fondu (0,8 s) et on entend sa ceinture se détacher.
    /// </summary>
    public class SeatArrival : MonoBehaviour
    {
        const float FadeTime = 0.8f, Life = 2.2f;

        Renderer[] _renderers;
        Material[][] _originals;
        Color[] _colors;
        Light _light;
        Transform _beam;
        Material _beamMat;
        float _start;
        PlayerNetwork _player;

        public static void Play(PlayerNetwork player, Vector3 position, Quaternion rotation)
        {
            var truck = MovingTruck.Instance;
            var go = new GameObject("Arrivée de " + player.DisplayName);
            go.transform.SetPositionAndRotation(position + Vector3.up * MovingTruck.SeatDrop, rotation);
            // Accrochée au camion : il recule encore pendant la cinématique d'arrivée (sinon la colonne reste dans la rue).
            if (truck != null) go.transform.SetParent(truck.transform, true);
            var arrival = go.AddComponent<SeatArrival>();
            arrival._player = player;
            arrival._start = Time.time;

            // Colonne de lumière.
            arrival._light = new GameObject("Lumière dorée").AddComponent<Light>();
            arrival._light.transform.SetParent(go.transform, false);
            arrival._light.transform.localPosition = new Vector3(0f, 0.9f, 0.2f);
            arrival._light.type = LightType.Point;
            arrival._light.color = new Color(1f, 0.78f, 0.38f);
            arrival._light.range = 3.5f;
            arrival._light.intensity = 0f;
            arrival._light.shadows = LightShadows.None;
            if (truck != null && truck.beamMaterial != null)
            {
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(beam.GetComponent<Collider>());
                beam.name = "Colonne de lumière";
                beam.transform.SetParent(go.transform, false);
                beam.transform.localPosition = new Vector3(0f, 0.75f, 0.15f);
                beam.transform.localScale = new Vector3(0.75f, 1.5f, 0.75f);
                arrival._beamMat = new Material(truck.beamMaterial);
                beam.GetComponent<Renderer>().sharedMaterial = arrival._beamMat;
                beam.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                arrival._beam = beam.transform;
            }
            if (truck != null && truck.sparkMaterial != null) Sparks(go.transform, truck.sparkMaterial);

            // Le corps en fondu (pas pour le joueur local : il ne voit pas son propre corps).
            if (!player.IsOwner) arrival.BeginFade(player.bodyRenderers);

            var audio = go.AddComponent<AudioSource>();
            audio.spatialBlend = player.IsOwner ? 0f : 1f;
            audio.minDistance = 1.5f;
            audio.maxDistance = 15f;
            audio.PlayOneShot(TruckSounds.Buckle(), 0.8f);
            Destroy(go, Life);
        }

        static void Sparks(Transform parent, Material material)
        {
            var go = new GameObject("Particules dorées");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0.15f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.9f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new Color(1f, 0.82f, 0.45f);
            main.gravityModifier = -0.05f;
            main.maxParticles = 80;
            var emission = ps.emission;
            emission.rateOverTime = 70f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.35f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            ps.Play();
        }

        void BeginFade(Renderer[] renderers)
        {
            _renderers = renderers;
            _originals = new Material[renderers.Length][];
            _colors = new Color[renderers.Length];
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                _originals[i] = r.sharedMaterials;
                r.GetPropertyBlock(block);
                var source = r.sharedMaterial;
                _colors[i] = block.HasColor("_BaseColor") ? block.GetColor("_BaseColor") : source != null && source.HasProperty("_BaseColor") ? source.GetColor("_BaseColor") : Color.white;
                var faded = new Material[_originals[i].Length];
                for (int m = 0; m < faded.Length; m++) faded[m] = Transparent(_originals[i][m]);
                r.sharedMaterials = faded;
            }
            Apply(0f);
        }

        static Material Transparent(Material source)
        {
            if (source == null) return null;
            var m = new Material(source) { name = source.name + " (fondu)" };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        void Apply(float alpha)
        {
            if (_renderers == null) return;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(block);
                var c = _colors[i];
                c.a = alpha;
                block.SetColor("_BaseColor", c);
                r.SetPropertyBlock(block);
            }
        }

        void EndFade()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null) continue;
                foreach (var m in r.sharedMaterials) if (m != null) Destroy(m);
                r.sharedMaterials = _originals[i];
                r.SetPropertyBlock(null);
            }
            _renderers = null;
            if (_player != null) _player.ApplySuitColor(); // la couleur de la combinaison passe par le même bloc
        }

        void Update()
        {
            float t = Time.time - _start;
            Apply(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / FadeTime)));
            if (t >= FadeTime) EndFade();
            float glow = Mathf.Clamp01(t / 0.2f) * Mathf.Clamp01((Life - 0.3f - t) / 1.2f);
            if (_light != null) _light.intensity = 3.5f * glow;
            if (_beam != null)
            {
                _beam.localScale = new Vector3(0.75f * (1f - 0.4f * Mathf.Clamp01(t / Life)), 1.5f, 0.75f * (1f - 0.4f * Mathf.Clamp01(t / Life)));
                var c = _beamMat.GetColor("_BaseColor");
                c.a = 0.35f * glow;
                _beamMat.SetColor("_BaseColor", c);
            }
        }

        void OnDestroy()
        {
            EndFade();
            if (_beamMat != null) Destroy(_beamMat);
        }
    }
}
