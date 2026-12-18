using System;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Animation procédurale du Chef (purement visuelle, calculée sur chaque PC), poses mélangées selon l'état :
    ///  - Errance : marche lourde et lente, pieds qui traînent (raclements), main gauche tendue qui tâte les murs
    ///              et les plans de travail (IK sur la surface la plus proche), couperet ballant dans la main droite
    ///              qui tinte parfois contre l'acier.
    ///  - Ecoute  : il s'arrête, penche la tête (~25°), renifle (les épaules montent), tourne lentement la tête
    ///              vers le dernier bruit.
    ///  - Alerte  : la tête claque vers le bruit (0,15 s), il se fige.
    ///  - Chasse  : buste penché (~30°), couperet levé au-dessus de la tête, main gauche en avant, pas lourds qui
    ///              secouent la caméra des joueurs proches, cri rauque au départ.
    ///  - Frappe  : rien trouvé : il plante son couperet dans le décor.
    ///  - Etourdi : il recule en se tenant la tête.
    /// Bras et jambes sont placés par IK à deux segments.
    /// </summary>
    public class ChefRig : MonoBehaviour
    {
        [Serializable]
        public class Limb
        {
            [Tooltip("Épaule ou hanche (point d'attache, enfant du buste ou du bassin).")]
            public Transform root;
            public Transform upper;
            public Transform lower;
            [Tooltip("Sphère de l'articulation (coude ou genou).")]
            public Transform joint;
            [Tooltip("Main ou pied.")]
            public Transform end;
            [Tooltip("-1 = gauche, +1 = droite.")]
            public float side = 1f;
            [NonSerialized] public Vector3 target; // dans l'espace local du Chef
        }

        [Header("Références")]
        public ChefMonster monster;
        [Tooltip("Hanches : monte et descend avec les pas.")]
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Limb leftArm = new() { side = -1f };
        public Limb rightArm = new() { side = 1f };
        public Limb leftLeg = new() { side = -1f };
        public Limb rightLeg = new() { side = 1f };
        public AudioSource voice;

        [Header("Proportions")]
        public float upperArm = 0.4f, foreArm = 0.38f, armThickness = 0.15f, foreThickness = 0.13f;
        public float thigh = 0.5f, shin = 0.47f, legThickness = 0.2f, shinThickness = 0.16f;
        public float hipHeight = 1.0f;

        [Header("Douceur")]
        public float poseSharpness = 6f;

        struct Pose
        {
            public float lean, roll, yaw;        // buste (degrés)
            public float headPitch, headRoll;    // tête (le lacet vient du regard)
            public float shoulders;              // épaules qui montent (reniflement)
            public Vector3 leftHand, rightHand;
            public float stride, lift;           // pas : longueur et hauteur du pied
        }

        float _phase, _speed, _headYaw, _swingTimer = 3f, _tapTime = -10f, _stateTime;
        Vector3 _lastPosition;
        ChefState _state;
        bool _initialized;
        float _hipY;
        Vector3 _leftFoot, _rightFoot;

        void Start()
        {
            _lastPosition = transform.position;
            _hipY = hips != null ? hips.localPosition.y : hipHeight;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            var state = monster != null && monster.IsSpawned ? monster.State.Value : ChefState.Errance;
            if (state != _state) OnStateChanged(_state, state);
            _state = state;
            _stateTime += dt;

            // Vitesse réelle (la position vient du réseau chez les clients).
            var delta = transform.position - _lastPosition;
            delta.y = 0f;
            _lastPosition = transform.position;
            float distance = delta.magnitude;
            if (distance > 2f) distance = 0f;
            float speed = Mathf.Min(distance / Mathf.Max(dt, 0.0001f), 7f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));

            var pose = GetPose(state, Time.time);
            Apply(pose, _initialized ? dt : -1f, distance);
            _initialized = true;
        }

        /// <summary>Pose immédiate (constructeur du niveau : prefab et photo du carnet).</summary>
        public void ApplyPoseInstant(ChefState state)
        {
            _state = state;
            _stateTime = 0.5f;
            if (hips != null) _hipY = hips.localPosition.y;
            Apply(GetPose(state, 0.3f), -1f, 0f);
        }

        // ------------------------------------------------------------------
        // Poses
        // ------------------------------------------------------------------

        Pose GetPose(ChefState state, float t)
        {
            var p = new Pose { stride = 0.42f, lift = 0.03f };
            float gait = Mathf.Sin(_phase);
            switch (state)
            {
                case ChefState.Ecoute:
                    p.lean = 14f;
                    p.headPitch = -4f;
                    p.headRoll = 25f;
                    // Il renifle : trois petites inspirations, les épaules montent.
                    float sniff = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 9f)), 4f) * (Mathf.Sin(t * 1.3f) > -0.2f ? 1f : 0f);
                    p.shoulders = 0.04f * sniff;
                    p.leftHand = new Vector3(-0.34f, 1.25f, 0.42f);
                    p.rightHand = new Vector3(0.46f, 0.92f, 0.12f);
                    break;

                case ChefState.Alerte:
                    p.lean = 18f;
                    p.headPitch = -6f;
                    p.headRoll = 6f;
                    p.shoulders = 0.05f;
                    p.leftHand = new Vector3(-0.38f, 1.3f, 0.5f);
                    p.rightHand = new Vector3(0.5f, 1.25f, 0.05f);
                    break;

                case ChefState.Chasse:
                    p.lean = 30f;
                    p.headPitch = -12f + Mathf.Sin(t * 14f) * 3f;
                    p.headRoll = Mathf.Sin(t * 9f) * 4f;
                    p.roll = gait * 5f;
                    p.leftHand = new Vector3(-0.3f, 1.45f, 0.85f + gait * 0.08f);
                    p.rightHand = new Vector3(0.32f, 2.35f, 0.15f); // couperet levé au-dessus de la tête
                    p.stride = 1.25f;
                    p.lift = 0.2f;
                    break;

                case ChefState.Frappe:
                {
                    // Il lève le couperet, l'abat dans le décor, le laisse planté un instant, puis l'arrache.
                    float k = _stateTime;
                    p.lean = k < 0.45f ? 22f : 42f;
                    p.headPitch = 18f;
                    p.leftHand = new Vector3(-0.35f, 1.05f, 0.55f);
                    p.rightHand = k < 0.45f ? new Vector3(0.3f, 2.3f, 0.1f) : new Vector3(0.18f, 0.95f, 0.95f);
                    break;
                }

                case ChefState.Etourdi:
                    // Il recule en se tenant la tête, chancelant.
                    p.lean = 30f + Mathf.Sin(t * 3f) * 6f;
                    p.roll = Mathf.Sin(t * 2.3f) * 10f;
                    p.headPitch = 30f;
                    p.headRoll = Mathf.Sin(t * 2.3f) * 15f;
                    p.leftHand = new Vector3(-0.17f, 1.92f, 0.38f);
                    p.rightHand = new Vector3(0.2f, 1.9f, 0.36f);
                    p.stride = 0.35f;
                    p.lift = 0.06f;
                    break;

                case ChefState.Enquete:
                    p.lean = 24f;
                    p.headPitch = -6f;
                    p.leftHand = new Vector3(-0.32f, 1.35f, 0.75f + gait * 0.06f);
                    p.rightHand = new Vector3(0.46f, 0.98f + Mathf.Max(0f, -gait) * 0.05f, 0.05f + gait * 0.12f);
                    p.stride = 0.75f;
                    p.lift = 0.06f;
                    break;

                default: // Errance
                    p.lean = 22f;
                    p.roll = gait * 4f;
                    p.headPitch = -8f + Mathf.Sin(t * 0.7f) * 4f;
                    p.headRoll = Mathf.Sin(t * 0.4f) * 6f;
                    p.leftHand = FeelForSurface(new Vector3(-0.42f, 1.3f, 0.62f), t);
                    // Couperet ballant, qui se balance avec la marche ; de temps en temps il le lève pour tinter.
                    float tap = Mathf.Clamp01(1f - Mathf.Abs(Time.time - _tapTime - 0.25f) / 0.25f);
                    p.rightHand = new Vector3(0.48f, 0.92f + tap * 0.35f, 0.06f + gait * 0.1f + tap * 0.2f);
                    p.stride = 0.42f;
                    p.lift = 0.025f; // il traîne les pieds
                    break;
            }
            return p;
        }

        /// <summary>La main gauche tâte : si un mur ou un plan de travail est à portée, elle s'y pose (IK).</summary>
        Vector3 FeelForSurface(Vector3 rest, float t)
        {
            var desired = rest + new Vector3(Mathf.Sin(t * 1.1f) * 0.08f, Mathf.Sin(t * 1.7f) * 0.05f, 0f);
            if (leftArm.root == null) return desired;
            var origin = leftArm.root.position;
            float best = 0.95f;
            Vector3 hitPoint = Vector3.zero;
            bool found = false;
            foreach (var local in new[] { new Vector3(-0.6f, -0.35f, 0.75f), new Vector3(-1f, -0.25f, 0.2f), new Vector3(0f, -0.6f, 0.8f), new Vector3(-0.5f, -0.9f, 0.4f) })
            {
                var dir = transform.TransformDirection(local.normalized);
                if (Physics.Raycast(origin, dir, out var hit, best, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))
                {
                    best = hit.distance;
                    hitPoint = hit.point + hit.normal * 0.04f;
                    found = true;
                }
            }
            if (!found) return desired;
            var onSurface = transform.InverseTransformPoint(hitPoint);
            onSurface += new Vector3(0f, 0f, Mathf.Sin(t * 1.5f) * 0.05f); // la main glisse sur la surface
            return onSurface;
        }

        // ------------------------------------------------------------------
        // Application (buste, tête, bras, jambes)
        // ------------------------------------------------------------------

        void Apply(Pose p, float dt, float distance)
        {
            if (float.IsNaN(_torsoBase) && torso != null) _torsoBase = torso.localPosition.y;
            float k = dt < 0f ? 1f : 1f - Mathf.Exp(-poseSharpness * dt);
            float kHead = dt < 0f ? 1f : 1f - Mathf.Exp((_state == ChefState.Alerte ? -30f : -5f) * dt); // claque en 0,15 s

            // Pas : la phase avance avec la distance parcourue.
            float stride = Mathf.Max(0.2f, p.stride);
            float before = _phase;
            _phase += distance / stride * Mathf.PI;
            bool moving = _speed > 0.15f;
            if (moving && Mathf.FloorToInt(before / Mathf.PI) != Mathf.FloorToInt(_phase / Mathf.PI)) Footstep();
            float walk = Mathf.Clamp01(_speed / 0.6f);

            // Hanches : montent et descendent, plus bas en chargeant.
            if (hips != null)
            {
                float bob = Mathf.Abs(Mathf.Cos(_phase)) * (p.lift > 0.1f ? 0.08f : 0.03f) * walk;
                float crouch = _state == ChefState.Chasse ? -0.06f : 0f;
                var hp = hips.localPosition;
                hp.y = Mathf.Lerp(hp.y, _hipY + bob + crouch, k);
                hips.localPosition = hp;
            }

            if (torso != null)
            {
                var target = Quaternion.Euler(p.lean, p.yaw, p.roll);
                torso.localRotation = Quaternion.Slerp(torso.localRotation, target, k);
                var tp = torso.localPosition;
                tp.y = Mathf.Lerp(tp.y, _torsoBase + p.shoulders, k);
                torso.localPosition = tp;
            }

            // Tête : lacet vers le dernier bruit (écoute / alerte), sinon devant.
            float yaw = 0f;
            if (monster != null && (_state == ChefState.Ecoute || _state == ChefState.Alerte || _state == ChefState.Enquete))
            {
                var to = transform.InverseTransformPoint(monster.Heard.Value);
                if (to.sqrMagnitude > 0.25f) yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -75f, 75f);
            }
            _headYaw = Mathf.Lerp(_headYaw, yaw, _state == ChefState.Ecoute ? 1f - Mathf.Exp(-1.5f * Mathf.Max(dt, 0f)) : kHead);
            if (dt < 0f) _headYaw = yaw;
            if (head != null)
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(p.headPitch - p.lean * 0.6f, _headYaw, p.headRoll), kHead);

            // Bras.
            leftArm.target = dt < 0f ? p.leftHand : Vector3.Lerp(leftArm.target, p.leftHand, 1f - Mathf.Exp(-(_state == ChefState.Frappe ? 20f : 9f) * dt));
            rightArm.target = dt < 0f ? p.rightHand : Vector3.Lerp(rightArm.target, p.rightHand, 1f - Mathf.Exp(-(_state == ChefState.Frappe ? 22f : 9f) * dt));
            Solve(leftArm, upperArm, foreArm, armThickness, foreThickness, new Vector3(leftArm.side, -0.5f, -0.6f), true);
            Solve(rightArm, upperArm, foreArm, armThickness, foreThickness, new Vector3(rightArm.side, -0.5f, -0.6f), true);

            // Jambes : pieds posés au sol, l'un devant l'autre ; ils glissent à peine du sol en errance (pieds qui traînent).
            float s = Mathf.Sin(_phase), c = Mathf.Cos(_phase);
            float reach = stride * 0.5f * walk;
            var lf = new Vector3(-0.2f, 0.07f + Mathf.Max(0f, s) * p.lift * walk, c * reach);
            var rf = new Vector3(0.2f, 0.07f + Mathf.Max(0f, -s) * p.lift * walk, -c * reach);
            if (_state == ChefState.Etourdi) { lf.z -= 0.1f; rf.z -= 0.1f; }
            _leftFoot = dt < 0f ? lf : Vector3.Lerp(_leftFoot, lf, 1f - Mathf.Exp(-25f * dt));
            _rightFoot = dt < 0f ? rf : Vector3.Lerp(_rightFoot, rf, 1f - Mathf.Exp(-25f * dt));
            leftLeg.target = _leftFoot;
            rightLeg.target = _rightFoot;
            Solve(leftLeg, thigh, shin, legThickness, shinThickness, new Vector3(0f, 0f, 1f), false);
            Solve(rightLeg, thigh, shin, legThickness, shinThickness, new Vector3(0f, 0f, 1f), false);
        }

        float _torsoBase = float.NaN;

        void Awake()
        {
            if (torso != null) _torsoBase = torso.localPosition.y;
        }

        void Solve(Limb limb, float a, float b, float t0, float t1, Vector3 poleLocal, bool arm)
        {
            if (limb.root == null) return;
            if (float.IsNaN(_torsoBase) && torso != null) _torsoBase = torso.localPosition.y;
            Vector3 s = limb.root.position;
            Vector3 goal = transform.TransformPoint(limb.target);
            Vector3 toGoal = goal - s;
            float d = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.001f);
            Vector3 dir = toGoal.sqrMagnitude > 1e-6f ? toGoal.normalized : -transform.up;
            Vector3 end = s + dir * d;
            Vector3 pole = transform.TransformDirection(poleLocal);
            float along = (a * a - b * b + d * d) / (2f * d);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-4f) bend = Vector3.ProjectOnPlane(transform.forward, dir);
            Vector3 joint = s + dir * along + bend.normalized * height;

            Place(limb.upper, s, joint, t0);
            Place(limb.lower, joint, end, t1);
            if (limb.joint != null) limb.joint.position = joint;
            if (limb.end != null)
            {
                if (arm)
                {
                    Vector3 forward = end - joint;
                    if (forward.sqrMagnitude < 1e-6f) forward = -transform.up;
                    limb.end.SetPositionAndRotation(end, Quaternion.LookRotation(forward.normalized, transform.forward));
                }
                else limb.end.SetPositionAndRotation(end, transform.rotation); // pied à plat
            }
        }

        static void Place(Transform segment, Vector3 from, Vector3 to, float thickness)
        {
            if (segment == null) return;
            Vector3 d = to - from;
            float length = Mathf.Max(d.magnitude, 0.001f);
            segment.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / length));
            segment.localScale = new Vector3(thickness, length * 0.5f, thickness);
        }

        // ------------------------------------------------------------------
        // Sons et secousses
        // ------------------------------------------------------------------

        void OnStateChanged(ChefState from, ChefState to)
        {
            _stateTime = 0f;
            if (!Application.isPlaying || voice == null) return;
            switch (to)
            {
                case ChefState.Chasse when from != ChefState.Chasse:
                    voice.PlayOneShot(ChefSounds.Scream(), 1f);
                    break;
                case ChefState.Ecoute:
                    voice.PlayOneShot(ChefSounds.Sniff(), 0.7f);
                    break;
                case ChefState.Frappe:
                    Invoke(nameof(Chop), 0.5f);
                    break;
                case ChefState.Etourdi:
                    voice.PlayOneShot(ChefSounds.Groan(), 0.9f);
                    break;
            }
        }

        void Chop()
        {
            if (voice != null) voice.PlayOneShot(ChefSounds.Chop(), 1f);
            ShakeNearby(0.5f, 6f);
        }

        void Update()
        {
            if (!Application.isPlaying || voice == null || _state != ChefState.Errance) return;
            // De temps en temps, il tapote son couperet contre l'acier (« tink »).
            _swingTimer -= Time.deltaTime;
            if (_swingTimer <= 0f)
            {
                _swingTimer = Random.Range(4f, 9f);
                _tapTime = Time.time;
                voice.PlayOneShot(ChefSounds.Tink(), 0.55f);
            }
        }

        void Footstep()
        {
            if (!Application.isPlaying || voice == null) return;
            if (_state == ChefState.Chasse)
            {
                voice.PlayOneShot(ChefSounds.Stomp(), 1f);
                ShakeNearby(0.45f, 9f);
            }
            else voice.PlayOneShot(ChefSounds.Scrape(), _state == ChefState.Etourdi ? 0.35f : 0.5f);
        }

        void ShakeNearby(float strength, float radius)
        {
            var local = PlayerNetwork.Local;
            if (local == null || local.IsDead) return;
            float d = Vector3.Distance(local.transform.position, transform.position);
            if (d < radius) CameraShake.Add(strength * (1f - d / radius), 0.18f);
        }
    }

    /// <summary>Sons du Chef fabriqués par le code : raclement de pied, pas lourd, tintement, couperet planté, cri, reniflement.</summary>
    public static class ChefSounds
    {
        const int Rate = 44100;
        static AudioClip _scrape, _stomp, _tink, _chop, _scream, _sniff, _groan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _scrape = _stomp = _tink = _chop = _scream = _sniff = _groan = null; }

        public static AudioClip Scrape() => _scrape ??= Make("Pied qui racle", 0.5f, 21, (t, n, lp) =>
            (n - lp) * 0.35f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.5f)) * (0.7f + 0.3f * Mathf.Sin(t * 90f)));

        public static AudioClip Stomp() => _stomp ??= Make("Pas lourd", 0.35f, 22, (t, n, lp) =>
            Mathf.Sin(2f * Mathf.PI * (60f - 30f * t) * t) * Mathf.Exp(-t * 12f) * 1.1f + lp * Mathf.Exp(-t * 25f) * 2f);

        public static AudioClip Tink() => _tink ??= Make("Couperet qui tinte", 0.7f, 23, (t, n, lp) =>
            (Mathf.Sin(2f * Mathf.PI * 2350f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 3710f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 5230f * t) * 0.15f)
            * Mathf.Exp(-t * 7f) * 0.5f + n * Mathf.Exp(-t * 300f) * 0.3f);

        public static AudioClip Chop() => _chop ??= Make("Couperet planté", 0.5f, 24, (t, n, lp) =>
            lp * Mathf.Exp(-t * 18f) * 3f + Mathf.Sin(2f * Mathf.PI * (180f - 120f * t) * t) * Mathf.Exp(-t * 14f) * 0.8f
            + Mathf.Sin(2f * Mathf.PI * 1900f * t) * Mathf.Exp(-t * 20f) * 0.15f);

        /// <summary>Cri rauque : voix grave saturée, qui monte puis se casse.</summary>
        public static AudioClip Scream() => _scream ??= Make("Cri du Chef", 1.3f, 25, (t, n, lp) =>
        {
            float f = 110f + 70f * Mathf.Sin(Mathf.Clamp01(t / 1.3f) * Mathf.PI) + Mathf.Sin(t * 37f) * 6f;
            float saw = Mathf.Repeat(f * t, 1f) * 2f - 1f;
            float env = Mathf.Clamp01(t * 8f) * Mathf.Clamp01((1.3f - t) * 2.5f);
            return Mathf.Clamp((saw * 0.6f + lp * 1.6f) * 1.8f, -1f, 1f) * env * 0.75f;
        });

        public static AudioClip Sniff() => _sniff ??= Make("Reniflement", 0.9f, 26, (t, n, lp) =>
        {
            float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 3.3f)), 3f);
            return (n - lp) * 0.5f * pulse * Mathf.Clamp01((0.9f - t) * 4f);
        });

        public static AudioClip Groan() => _groan ??= Make("Grognement de douleur", 0.9f, 27, (t, n, lp) =>
        {
            float f = 85f - 25f * t;
            float saw = Mathf.Repeat(f * t, 1f) * 2f - 1f;
            return (saw * 0.45f + lp * 1.2f) * Mathf.Clamp01(t * 10f) * Mathf.Exp(-t * 2.5f) * 0.8f;
        });

        static AudioClip Make(string name, float seconds, int seed, Func<float, float, float, float> sample)
        {
            int count = Mathf.RoundToInt(Rate * seconds);
            var data = new float[count];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp += (n - lp) * 0.06f;
                data[i] = Mathf.Clamp(sample(t, n, lp), -1f, 1f) * Mathf.Clamp01((seconds - t) * 50f);
            }
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
