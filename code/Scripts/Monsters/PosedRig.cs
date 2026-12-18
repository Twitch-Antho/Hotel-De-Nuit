using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Joue les fiches d'animation de Claude Design (PoseLibrary) sur un corps articulé (HumanRig).
    /// En marche, les pieds restent posés au sol par HumanRig ; la fiche tient le haut du corps (plateau, main dans le dos...).
    /// À l'arrêt ou pour un geste, la fiche donne tout le corps. Chaque changement se fait en fondu.
    /// Le monstre appelle Drive à chaque frame, et Play pour un geste (coup, sursaut...).
    /// </summary>
    [DefaultExecutionOrder(210)] // après HumanRig : on passe par-dessus sa pose
    public class PosedRig : MonoBehaviour
    {
        public HumanRig rig;
        [Tooltip("Nom de la fiche : Resources/Animations/<nom>_poses.json")]
        public string sheet;
        [Tooltip("Reste horizontal quoi que fasse la main (plateau du Maître d'hôtel et du Serveur).")]
        public Transform level;
        [Tooltip("La tête suit le buste en retard et ballotte (sac de sable du Machiniste).")]
        public bool looseHead;

        /// <summary>Vitesse au sol mesurée (m/s).</summary>
        public float Speed { get; private set; }
        /// <summary>Geste en cours (null : aucun) et depuis combien de temps.</summary>
        public string Gesture => (_queued ?? _gesture)?.name;
        public float GestureTime => _queued == null && _gesture != null ? _time : 0f;

        /// <summary>À redonner à chaque frame : rotation de la tête par rapport au corps, par-dessus tout le reste.</summary>
        public Quaternion? HeadLook { get; set; }

        PoseLibrary _library;
        PoseLibrary.Clip _gesture, _queued, _idle, _overlay;
        PoseLibrary.Walk _walk;
        float _time, _idleTime, _overlayTime, _overlayWeight, _overlayClock = -1f;
        bool _overlayOn;

        readonly Quaternion[] _pose = new Quaternion[PoseLibrary.Count], _shown = new Quaternion[PoseLibrary.Count],
            _from = new Quaternion[PoseLibrary.Count], _sample = new Quaternion[PoseLibrary.Count];
        Transform[] _bones;
        Vector3 _pelvisShown, _pelvisFrom;
        float _fade = 1f, _fadeTime = 0.2f;
        object _source;
        bool _hasShown, _tracked;
        Vector3 _last;
        Vector2 _sack, _sackSpeed;
        int _stepsHeard;

        float Scale => Mathf.Max(0.01f, transform.lossyScale.y);

        void Awake() => Init();

        void Init()
        {
            if (_bones != null || rig == null) return;
            _library = PoseLibrary.Load(sheet);
            _bones = new[] { rig.pelvis, rig.torso, rig.head, rig.hipL, rig.hipR, rig.kneeL, rig.kneeR, rig.ankleL, rig.ankleR, rig.shoulderL, rig.shoulderR, rig.elbowL, rig.elbowR };
        }

        PoseLibrary.Clip Find(string clip) => clip != null && _library != null && _library.clips.TryGetValue(clip, out var c) ? c : null;

        /// <summary>Moment de l'impact d'un geste (s), pour que le serveur frappe en même temps que l'image.</summary>
        public float Impact(string clip) { Init(); return Find(clip)?.impact ?? 0f; }

        /// <summary>
        /// À appeler à chaque frame. « walk » : style de marche quand il avance. « idle » : pose ou boucle à l'arrêt
        /// (null = debout, il respire). « still » : il ne marche pas même s'il se déplace (assis, figé).
        /// </summary>
        public void Drive(string walk, string idle, bool still = false, float fade = 0.25f)
        {
            Init();
            if (_bones == null) return;
            float dt = Time.deltaTime;
            var delta = transform.position - _last;
            delta.y = 0f;
            if (!_tracked) { delta = Vector3.zero; _tracked = true; }
            _last = transform.position;
            float speed = dt > 0f ? delta.magnitude / dt : 0f;
            if (speed > 20f) { speed = 0f; delta = Vector3.zero; } // téléportation
            Speed = Mathf.Lerp(Speed, speed, 1f - Mathf.Exp(-dt * 10f));

            if (_library != null && walk != null && _library.walks.TryGetValue(walk, out var style) && style != _walk) SetWalk(style);
            bool moving = !still && Speed > 0.15f;
            var clip = Find(idle);
            if (clip != _idle) { _idle = clip; _idleTime = 0f; }
            else _idleTime += dt;
            bool restart = _queued != null;
            if (restart) { _gesture = _queued; _queued = null; _time = 0f; }
            else if (_gesture != null)
            {
                _time += dt;
                if (!_gesture.loop && _time >= _gesture.duration) _gesture = null;
            }
            _overlayTime += dt;
            _overlayWeight = Mathf.MoveTowards(_overlayWeight, _overlayOn ? 1f : 0f, dt * 5f);

            // Assis ou figé : pas besoin de calculer les pieds.
            var full = _gesture ?? (moving ? null : _idle);
            if (full == null || !full.legs || _fade < 1f)
                rig.Animate(moving && _gesture == null ? RigPose.Marche : RigPose.Debout, Speed / Scale, delta.magnitude / Scale);
            object source = full != null ? full : "marche";
            if (source == _source && !restart) return;
            _source = source;
            System.Array.Copy(_shown, _from, _shown.Length);
            _pelvisFrom = _pelvisShown;
            _fadeTime = _gesture != null ? 0.08f : fade;
            _fade = _hasShown && _fadeTime > 0f ? 0f : 1f;
        }

        void SetWalk(PoseLibrary.Walk style)
        {
            _walk = style;
            rig.stepLength = style.step / Scale;
            rig.footLift = style.lift / Scale;
            rig.pelvisMotion = style.hipRoll <= 0f && style.bounce <= 0f ? 0f : 1f;
            rig.runLimit = style.stiffness >= 0.5f ? 0f : 1f; // raide : il ne court pas, ses jambes vont plus vite
            rig.glances = false;
        }

        /// <summary>Un geste du début à la fin (« Coup », « Sert »...).</summary>
        public void Play(string clip)
        {
            Init();
            _queued = Find(clip); // il commence au prochain Drive, en fondu depuis la pose affichée
        }

        public void StopGesture() => _gesture = _queued = null;

        /// <summary>Un geste du haut du corps par-dessus (« Chut », « Applaudit »). « clock » ≥ 0 : heure commune à tous.</summary>
        public void Overlay(string clip, bool on, float clock = -1f)
        {
            Init();
            var c = Find(clip);
            if (on && (!_overlayOn || c != _overlay)) { _overlay = c; _overlayTime = 0f; }
            _overlayOn = on && c != null;
            _overlayClock = clock;
        }

        /// <summary>Vrai à l'instant où un pied se pose (bruit de pas).</summary>
        public bool StepNow()
        {
            bool landed = rig != null && rig.StepCount != _stepsHeard;
            if (rig != null) _stepsHeard = rig.StepCount;
            return landed && Speed > 0.3f;
        }

        void LateUpdate()
        {
            if (_bones == null || _source == null) return;
            float dt = Time.deltaTime;
            var clip = _source as PoseLibrary.Clip;
            Compose(clip, clip != null && clip == _gesture ? _time : _idleTime, out var pelvis);

            if (_overlay != null && _overlayWeight > 0f)
            {
                _overlay.Sample(_overlayClock >= 0f ? _overlayClock : _overlayTime, _sample, out _);
                float k = Mathf.SmoothStep(0f, 1f, _overlayWeight);
                for (int j = 0; j < _pose.Length; j++) if (_overlay.has[j]) _pose[j] = Quaternion.Slerp(_pose[j], _sample[j], k);
            }

            if (_fade < 1f)
            {
                _fade = Mathf.Min(1f, _fade + dt / Mathf.Max(0.01f, _fadeTime));
                float k = Mathf.SmoothStep(0f, 1f, _fade);
                for (int j = 0; j < _pose.Length; j++) _pose[j] = Quaternion.Slerp(_from[j], _pose[j], k);
                pelvis = Vector3.Lerp(_pelvisFrom, pelvis, k);
            }
            System.Array.Copy(_pose, _shown, _pose.Length);
            _pelvisShown = pelvis;
            _hasShown = true;

            if (looseHead) _pose[2] = LooseHead(dt);
            if (HeadLook.HasValue) _pose[2] = HeadLook.Value;
            HeadLook = null;
            Apply(pelvis);
        }

        /// <summary>La pose voulue, avant les fondus : geste ou pose de la fiche, sinon la marche de HumanRig avec le haut du corps de la fiche.</summary>
        void Compose(PoseLibrary.Clip clip, float time, out Vector3 pelvis)
        {
            // Ce que HumanRig vient de poser.
            for (int j = 0; j < _pose.Length; j++) _pose[j] = _bones[j] != null ? _bones[j].localRotation : Quaternion.identity;
            pelvis = rig.pelvis.localPosition;
            if (clip != null)
            {
                clip.Sample(time, _sample, out var offset);
                for (int j = 0; j < _pose.Length; j++) if (clip.has[j]) _pose[j] = _sample[j];
                if (clip.legs)
                {
                    pelvis = rig.neutralPelvis + offset / Scale;
                    // Pieds à plat sur le sol, quels que soient la hanche et le genou.
                    if (!clip.has[7]) _pose[7] = Flat(3, 5, -6f);
                    if (!clip.has[8]) _pose[8] = Flat(4, 6, 6f);
                }
                return;
            }
            if (_walk == null) return;
            float w = rig.Walking, swing = Mathf.Sin(rig.Phase - 0.22f) * _walk.armSwing * w;
            for (int j = 1; j <= 2; j++) if (_walk.pose[j].HasValue) _pose[j] = Quaternion.Euler(_walk.pose[j].Value);
            if (!_walk.pose[1].HasValue) _pose[1] = Quaternion.Euler(_walk.lean, 0f, 0f) * Quaternion.Slerp(Quaternion.identity, _pose[1], 0.5f);
            else if (_walk.hipRoll > 0f) _pose[1] *= Quaternion.Euler(0f, -Mathf.Sin(rig.Phase) * _walk.hipRoll * w, 0f);
            ArmPose(9, 11, -1f, swing, _walk.freeArm != "R");
            ArmPose(10, 12, 1f, -swing, _walk.freeArm != "L");
        }

        void ArmPose(int shoulder, int elbow, float side, float swing, bool free)
        {
            var s = _walk.pose[shoulder] ?? new Vector3(0f, 0f, side * 4f);
            var e = _walk.pose[elbow] ?? new Vector3(-14f, 0f, 0f);
            if (free) { s.x += swing; e.x -= Mathf.Abs(swing) * 0.4f; }
            _pose[shoulder] = Quaternion.Euler(s);
            _pose[elbow] = Quaternion.Euler(e);
        }

        Quaternion Flat(int hip, int knee, float yaw) =>
            Quaternion.Inverse(_pose[0] * _pose[hip] * _pose[knee]) * Quaternion.Euler(0f, yaw, 0f);

        /// <summary>Tête-sac : un ressort amorti (raideur 6, amortissement 0,35) la ramène vers sa place avec du retard.</summary>
        Quaternion LooseHead(float dt)
        {
            var torso = _pose[0] * _pose[1];
            var up = torso * Vector3.up;
            var goal = new Vector2(Mathf.Asin(Mathf.Clamp(up.z, -1f, 1f)), -Mathf.Asin(Mathf.Clamp(up.x, -1f, 1f))) * Mathf.Rad2Deg;
            goal.y += Mathf.Sin(rig.Phase) * 7f * rig.Walking; // chaque pas le secoue
            const float stiffness = 6f, damping = 0.35f;
            dt = Mathf.Min(dt, 0.04f);
            _sackSpeed += (stiffness * stiffness * (goal - _sack) - 2f * damping * stiffness * _sackSpeed) * dt;
            _sack += _sackSpeed * dt;
            var late = _sack - goal;
            return Quaternion.Euler(Mathf.Clamp(late.x, -40f, 40f), 0f, Mathf.Clamp(late.y, -40f, 40f)) * _pose[2];
        }

        void Apply(Vector3 pelvis)
        {
            for (int j = 0; j < _bones.Length; j++) if (_bones[j] != null) _bones[j].localRotation = _pose[j];
            if (rig.pelvis != null) rig.pelvis.localPosition = pelvis;
            // Entre deux poses clés, un pied peut passer sous le plancher : on remonte le bassin d'autant.
            if (rig.pelvis != null && rig.ankleL != null && rig.ankleR != null)
            {
                float low = Mathf.Min(transform.InverseTransformPoint(rig.ankleL.position).y, transform.InverseTransformPoint(rig.ankleR.position).y);
                if (low < 0.045f) rig.pelvis.localPosition += Vector3.up * (0.045f - low);
            }
            if (level != null) level.rotation = transform.rotation;
        }

        /// <summary>Éditeur : met le corps dans une pose de la fiche (photo du carnet, décor du menu, banc d'essai).</summary>
        public void Snapshot(string clip, float time)
        {
            _bones = null;
            Init();
            var c = Find(clip);
            if (c == null) return;
            Compose(c, time, out var pelvis);
            Apply(pelvis);
        }
    }
}
