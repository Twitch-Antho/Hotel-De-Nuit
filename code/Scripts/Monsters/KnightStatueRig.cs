using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Le corps des chevaliers en statue (pierre grise, mousse, fissures, braises dans la fente du heaume), chez tout le monde.
    /// « veil » (0 à 1) règle la lueur des fissures et des yeux, d'après l'état réseau de KnightMonster :
    ///  - Statue : veil = 0 (fissures noires, aucune lueur), sur son socle, mains sur la garde de l'épée plantée ;
    ///  - Réveil : craquement, la tête tourne d'abord seule, puis le corps descend du socle dans un nuage de poussière ;
    ///  - Chasse : veil = 1 (fissures qui pulsent, yeux plus forts quand elle voit un joueur), marche lente et lourde,
    ///    jambes presque raides, tête qui pivote par saccades ; à chaque pas : choc sourd, éclats de pierre, secousse
    ///    de caméra pour les joueurs à moins de 8 m ;
    ///  - Figée par un coup (Frozen) : veil = 0 d'un coup, pose gelée (même au milieu d'un pas), animation en pause ;
    ///  - Capture : coup d'épée vers le bas (KnightMonster.Struck) ;
    ///  - Retour au socle : elle remonte, reprend la pose, les fissures s'éteignent une à une en 2 s.
    /// Modèle provisoire (pivots) ou Mixamo (animator : paramètres Speed, Etat, déclencheur Frappe).
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class KnightStatueRig : MonoBehaviour
    {
        public KnightMonster monster;
        [Tooltip("Modèle Mixamo (optionnel).")]
        public Animator animator;

        [Header("Pivots du modèle provisoire")]
        [Tooltip("Tout le corps : il est monté sur le socle (+plinthHeight) quand c'est une statue.")]
        public Transform model;
        public Transform pelvis, torso, head;
        public Transform hipL, hipR, kneeL, kneeR;
        public Transform shoulderL, shoulderR, elbowL, elbowR;
        public Transform handL, handR;
        public Transform sword;
        public float plinthHeight = 0.3f;

        [Header("Lueur")]
        [Tooltip("Fissures émissives (allumées / éteintes une à une).")]
        public Renderer[] cracks;
        public Renderer[] eyes;
        public Light eyeLight;
        [ColorUsage(false, true)] public Color ember = new(1f, 0.416f, 0.102f) ; // #FF6A1A

        [Header("Effets")]
        public ParticleSystem dust;
        public ParticleSystem chips;
        public float shakeRadius = 8f;
        public float stepLength = 0.62f;

        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int EtatId = Animator.StringToHash("Etat");
        public static readonly int StrikeId = Animator.StringToHash("Frappe");
        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        /// <summary>Coup d'épée (fiche « Epee ») : la lame touche à 1,0 s, le geste finit à 1,3 s.</summary>
        public const float StrikeImpact = 1f, StrikeTime = 1.3f;

        /// <summary>Lueur actuelle (0 = statue, 1 = chasse).</summary>
        public float Veil { get; private set; }

        Quaternion[] _rest;
        Transform[] _bones;
        float[] _crackLevel;
        float[] _crackOrder;
        MaterialPropertyBlock _block;
        bool _ready;

        KnightState _state;
        bool _frozen, _sees;
        float _stateTime = 10f, _strikeTime = 10f, _lift = 1f, _phase, _speed, _saccadeTimer, _headYaw, _headTarget, _pulseSeed;
        int _lastHalf;
        Vector3 _last;
        Transform _boneHead;

        // Aperçu (captures dans l'éditeur).
        bool _preview;

        const int Pelvis = 0, Torso = 1, Head = 2, HipL = 3, HipR = 4, KneeL = 5, KneeR = 6, ShL = 7, ShR = 8, ElL = 9, ElR = 10;

        void Init()
        {
            if (_ready) return;
            _ready = true;
            _bones = new[] { pelvis, torso, head, hipL, hipR, kneeL, kneeR, shoulderL, shoulderR, elbowL, elbowR };
            _rest = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) _rest[i] = _bones[i] != null ? _bones[i].localRotation : Quaternion.identity;
            if (pelvis != null) _pelvisRest = pelvis.localPosition;
            // La fiche de Claude Design (Resources/Animations/Chevalier_poses).
            _sheet = PoseLibrary.Load("Chevalier");
            if (_sheet != null && _sheet.walks.TryGetValue("Marche", out _walk)) stepLength = _walk.step;
            _block = new MaterialPropertyBlock();
            int n = cracks != null ? cracks.Length : 0;
            _crackLevel = new float[n];
            _crackOrder = new float[n];
            var rng = new System.Random(n * 31 + 7);
            for (int i = 0; i < n; i++) _crackOrder[i] = (float)rng.NextDouble(); // ordre d'allumage / d'extinction
            if (animator != null && animator.isHuman) _boneHead = animator.GetBoneTransform(HumanBodyBones.Head);
            _pulseSeed = Random.value * 10f;
            _last = transform.position;
        }

        void Awake() => Init();

        void OnEnable()
        {
            if (monster != null) monster.Struck += OnStruck;
        }

        void OnDisable()
        {
            if (monster != null) monster.Struck -= OnStruck;
        }

        void OnStruck()
        {
            _strikeTime = 0f;
            // Dans le son, la lame touche à 0,45 s.
            ProceduralAudio.PlayMonster("Chevalier_Epee", transform.position + Vector3.up * 1.2f, 1f, 2f, 26f, StrikeImpact - 0.45f);
            if (animator != null) animator.SetTrigger(StrikeId);
        }

        void Update()
        {
            if (_preview) return;
            float dt = Time.deltaTime;
            var state = monster != null && monster.IsSpawned ? monster.State.Value : KnightState.Statue;
            bool frozen = monster != null && monster.IsSpawned && monster.Frozen.Value;
            _sees = monster != null && monster.IsSpawned && monster.SeesPlayer.Value;
            if (state != _state)
            {
                if (_state == KnightState.Statue && state == KnightState.Chasse) Wake();
                // De retour sur son socle : la pierre se ressoude.
                if (_state == KnightState.Retour && state == KnightState.Statue)
                    ProceduralAudio.PlayMonster("Chevalier_Socle", transform.position + Vector3.up * 0.5f, 0.9f, 2f, 24f);
                _state = state;
                _stateTime = 0f;
            }
            _stateTime += dt;
            _strikeTime += dt;
            if (frozen && !_frozen)
            {
                ProceduralAudio.PlayMonster("Chevalier_Fige", transform.position + Vector3.up * 1.2f, 1f, 2f, 22f);
                _strikeTime = 10f;
            }
            _frozen = frozen;

            if (!_frozen)
            {
                var delta = transform.position - _last;
                delta.y = 0f;
                float speed = delta.magnitude > 3f ? 0f : delta.magnitude / Mathf.Max(dt, 0.0001f);
                _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));
                _phase += delta.magnitude / (stepLength * 2f) * Mathf.PI * 2f;
                // Un pied touche le sol quand les jambes sont le plus écartées.
                int half = Mathf.FloorToInt(_phase / Mathf.PI - 0.5f);
                if (half != _lastHalf && _speed > 0.2f) Footstep(half % 2 == 0);
                _lastHalf = half;
            }
            _last = transform.position;

            UpdateVeil(dt);
            if (animator != null)
            {
                animator.speed = _frozen || _state == KnightState.Statue ? 0f : 1f; // figée : pause dans sa pose actuelle
                animator.SetFloat(SpeedId, _speed, 0.1f, dt);
                animator.SetInteger(EtatId, (int)_state);
            }
            if (!_frozen) Saccades(dt);
        }

        void LateUpdate()
        {
            if (_preview || _frozen) return; // figée : on ne touche plus aux os, la pose reste celle du moment
            Pose(Time.deltaTime);
        }

        // ------------------------------------------------------------------
        // Lueur
        // ------------------------------------------------------------------

        void UpdateVeil(float dt)
        {
            bool lit = _state != KnightState.Statue && !_frozen;
            int n = _crackLevel.Length;
            for (int i = 0; i < n; i++)
            {
                float level = _crackLevel[i];
                if (_frozen) level = 0f; // d'un coup
                else if (lit) { if (_state != KnightState.Chasse || _stateTime > 0.4f + _crackOrder[i] * 0.6f) level = Mathf.MoveTowards(level, 1f, dt / 0.15f); } // une à une au réveil
                else if (_state == KnightState.Statue && _stateTime > _crackOrder[i] * 2f) level = Mathf.MoveTowards(level, 0f, dt / 0.12f); // une à une en 2 s
                _crackLevel[i] = level;
            }
            float target = lit ? 1f : 0f;
            Veil = _frozen ? 0f : Mathf.MoveTowards(Veil, target, dt / (lit ? 0.6f : 2f));
            ApplyGlow(_preview ? 0f : Time.time);
        }

        void ApplyGlow(float time)
        {
            if (_block == null) return;
            int n = cracks != null ? cracks.Length : 0;
            for (int i = 0; i < n; i++)
            {
                var r = cracks[i];
                if (r == null) continue;
                float pulse = 0.78f + 0.22f * Mathf.Sin(time * 2.6f + i * 1.7f + _pulseSeed);
                r.GetPropertyBlock(_block);
                _block.SetColor(EmissionId, ember * (_crackLevel[i] * pulse * 1.7f));
                r.SetPropertyBlock(_block);
            }
            float eye = Veil * (_sees ? 4.5f : 2.2f) * (0.9f + 0.1f * Mathf.Sin(time * 9f));
            if (eyes != null)
                foreach (var r in eyes)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_block);
                    _block.SetColor(EmissionId, ember * eye);
                    r.SetPropertyBlock(_block);
                }
            if (eyeLight != null)
            {
                eyeLight.enabled = Veil > 0.02f;
                eyeLight.intensity = Veil * (_sees ? 1.2f : 0.5f);
            }
        }

        // ------------------------------------------------------------------
        // Réveil, pas, saccades
        // ------------------------------------------------------------------

        void Wake()
        {
            var src = monster != null ? monster.stepSource : null;
            if (!ProceduralAudio.PlayMonster("Chevalier_Reveil", transform.position + Vector3.up * 1.3f, 1f, 3f, 32f) && src != null)
                src.PlayOneShot(StatueSounds.Crack(), 0.9f);
            if (dust != null) { dust.Clear(); dust.Play(); }
        }

        void Footstep(bool left)
        {
            if (monster != null) monster.PlayStep();
            if (chips != null)
            {
                var foot = left ? kneeL : kneeR;
                if (foot != null) chips.transform.position = new Vector3(foot.position.x, transform.position.y + 0.05f, foot.position.z);
                chips.Emit(Random.Range(5, 9));
            }
            var cam = Camera.main;
            if (cam != null)
            {
                float d = Vector3.Distance(cam.transform.position, transform.position);
                if (d < shakeRadius) CameraShake.Add(1.1f * (1f - d / shakeRadius), 0.28f);
            }
        }

        void Saccades(float dt)
        {
            if (_state != KnightState.Chasse) { _headTarget = 0f; _headYaw = Mathf.MoveTowards(_headYaw, 0f, dt * 60f); return; }
            _saccadeTimer -= dt;
            if (_saccadeTimer <= 0f)
            {
                _saccadeTimer = Random.Range(0.6f, 1.3f);
                _headTarget = _sees ? Random.Range(-8f, 8f) : Random.Range(-55f, 55f);
            }
            _headYaw = Mathf.MoveTowards(_headYaw, _headTarget, dt * 600f); // par à-coups (très vite, puis immobile)
        }

        // ------------------------------------------------------------------
        // Pose
        // ------------------------------------------------------------------

        void Set(int i, float pitch, float yaw = 0f, float roll = 0f)
        {
            var b = _bones[i];
            if (b != null) b.localRotation = _rest[i] * Quaternion.Euler(pitch, yaw, roll);
        }

        void Pose(float dt)
        {
            // Sur le socle : statue, et pendant la descente (réveil) / la remontée (retour).
            float liftTarget = _state == KnightState.Statue ? 1f : _state == KnightState.Chasse && _stateTime < KnightMonster.WakeTime ? 1f : 0f;
            _lift = Mathf.MoveTowards(_lift, liftTarget, dt / 0.55f);
            if (model != null) model.localPosition = new Vector3(0f, plinthHeight * Mathf.SmoothStep(0f, 1f, _lift), 0f);

            // Réveil : la tête tourne d'abord seule (0 → 0,7 s), le corps reste figé dans la pose de statue.
            float wake = _state == KnightState.Chasse ? Mathf.Clamp01((_stateTime - 0.7f) / 0.6f) : 0f;
            float statue = _state == KnightState.Statue ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_stateTime / 0.8f)) : _state == KnightState.Retour ? 0f : 1f - wake;
            float wakeHead = _state == KnightState.Chasse && _stateTime < 1.3f ? Mathf.Sin(Mathf.Clamp01(_stateTime / 0.7f) * Mathf.PI * 0.5f) * 40f : 0f;

            if (animator != null && _boneHead != null)
            {
                _boneHead.rotation = Quaternion.AngleAxis(_headYaw + wakeHead, transform.up) * _boneHead.rotation;
                PlaceSword(statue);
                return;
            }
            if (_sheet != null && _sheet.clips.Count > 0) { SheetPose(dt); return; }
            if (_bones == null) return;

            float walk = Mathf.Clamp01(_speed / 0.6f) * (1f - statue);
            float s = Mathf.Sin(_phase);
            // Jambes presque raides : la cuisse balance, le genou plie à peine.
            Set(HipL, -s * 15f * walk);
            Set(HipR, s * 15f * walk);
            Set(KneeL, Mathf.Max(0f, Mathf.Sin(_phase + 1.2f)) * 9f * walk);
            Set(KneeR, Mathf.Max(0f, Mathf.Sin(_phase + Mathf.PI + 1.2f)) * 9f * walk);
            // Poids lourd : le bassin roule d'un côté à l'autre, le buste penche un peu.
            Set(Pelvis, 0f, s * 4f * walk, Mathf.Cos(_phase) * 3.5f * walk);
            Set(Torso, 5f * (1f - statue), -s * 3f * walk, 0f);
            Set(Head, 0f, _headYaw * (1f - statue) + wakeHead, 0f);

            // Bras. Statue : mains sur la garde de l'épée plantée devant les pieds.
            // Chasse : épée levée dans la main droite, bras gauche qui balance raide. Frappe : l'épée s'abat.
            float strike = _strikeTime < 0.6f ? _strikeTime / 0.6f : 1f;
            float raise = strike < 1f ? (strike < 0.35f ? Mathf.SmoothStep(0f, 1f, strike / 0.35f) : 1f - Mathf.SmoothStep(0f, 1f, (strike - 0.35f) / 0.2f)) : 0f;
            float strikeDown = strike < 1f && strike > 0.35f ? Mathf.Clamp01((strike - 0.35f) / 0.2f) : 0f;
            float huntShR = Mathf.Lerp(-150f, -165f, raise);
            huntShR = Mathf.Lerp(huntShR, -35f, strikeDown);
            float shRp = Mathf.Lerp(huntShR, -24f, statue);
            float shLp = Mathf.Lerp(s * 12f * walk - 8f, -24f, statue);
            Set(ShL, shLp, 0f, Mathf.Lerp(-6f, 24f, statue));
            Set(ShR, shRp, 0f, Mathf.Lerp(8f, -24f, statue));
            Set(ElL, Mathf.Lerp(-10f, -58f, statue));
            Set(ElR, Mathf.Lerp(Mathf.Lerp(-25f, -5f, strikeDown), -58f, statue));
            PlaceSword(statue, raise, strikeDown);
        }

        // ------------------------------------------------------------------
        // Fiche d'animation (Claude Design) : la pierre ne bouge qu'un morceau à la fois, jamais en douceur.
        // ------------------------------------------------------------------

        PoseLibrary _sheet;
        PoseLibrary.Walk _walk;
        Vector3 _pelvisRest;
        readonly Quaternion[] _sample = new Quaternion[PoseLibrary.Count], _shown = new Quaternion[PoseLibrary.Count], _from = new Quaternion[PoseLibrary.Count];
        Vector3 _pelvisShown, _pelvisFrom;
        float _swordShown, _swordFrom, _fade = 1f, _lag;
        string _source;
        bool _hasShown;
        /// <summary>Rang, dans PoseLibrary.Joints, de chaque os de ce squelette (pas de chevilles).</summary>
        static readonly int[] Joint = { 0, 1, 2, 3, 4, 5, 6, 9, 10, 11, 12 };

        void SheetPose(float dt)
        {
            string name;
            float time;
            bool moving = _speed > 0.15f;
            if (_strikeTime < StrikeTime) { name = "Epee"; time = _strikeTime; }
            else if (_state == KnightState.Statue)
            {
                name = _stateTime < 2f ? "Retour" : "Statue";
                time = _stateTime;
            }
            else if (_state == KnightState.Chasse && _stateTime < KnightMonster.WakeTime) { name = "Reveil"; time = _stateTime; }
            else if (moving) { name = "Marche"; time = 0f; }
            else { name = "Cherche"; time = _stateTime; }

            if (name != _source)
            {
                // Le réveil et le retour partent exactement de la pose affichée ; le reste passe en 0,2 s.
                _fade = _hasShown && !(name == "Statue" && _source == "Retour") ? 0f : 1f;
                System.Array.Copy(_shown, _from, _shown.Length);
                _pelvisFrom = _pelvisShown;
                _swordFrom = _swordShown;
                _source = name;
            }

            Vector3 pelvisOffset;
            float angle, hands = 0f, lag = 0f;
            if (name == "Marche" && _walk != null) WalkPose(out pelvisOffset, out angle, out lag);
            else if (_sheet.clips.TryGetValue(name == "Marche" ? "Cherche" : name, out var clip))
            {
                clip.Sample(time, _sample, out pelvisOffset);
                angle = clip.At("sword", time);
                // Le socle la monte déjà de 30 cm : on ne garde qu'un peu de l'élan de la fiche.
                if (name == "Retour") pelvisOffset *= 0.15f;
                // Les deux mains sur la garde de l'épée plantée.
                hands = name switch
                {
                    "Statue" => 1f,
                    "Reveil" => 1f - Mathf.Clamp01((time - 1.55f) / 0.3f),
                    "Retour" => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - 1.2f) / 0.65f)),
                    _ => 0f,
                };
            }
            else return;

            if (_fade < 1f)
            {
                _fade = dt <= 0f ? 1f : Mathf.Min(1f, _fade + dt / 0.2f);
                for (int j = 0; j < _sample.Length; j++) _sample[j] = Quaternion.Slerp(_from[j], _sample[j], _fade);
                pelvisOffset = Vector3.Lerp(_pelvisFrom, pelvisOffset, _fade);
                angle = Mathf.LerpAngle(_swordFrom, angle, _fade);
            }
            System.Array.Copy(_sample, _shown, _shown.Length);
            _pelvisShown = pelvisOffset;
            _swordShown = angle;
            _hasShown = true;

            for (int i = 0; i < _bones.Length; i++)
                if (_bones[i] != null) _bones[i].localRotation = _rest[i] * _sample[Joint[i]];
            if (hands > 0f)
            {
                // Les bras se rejoignent sur le pommeau.
                _bones[ShL].localRotation = Quaternion.Slerp(_bones[ShL].localRotation, _rest[ShL] * Quaternion.Euler(-24f, 0f, 24f), hands);
                _bones[ShR].localRotation = Quaternion.Slerp(_bones[ShR].localRotation, _rest[ShR] * Quaternion.Euler(-24f, 0f, -24f), hands);
            }
            if (name == "Marche" && head != null) head.localRotation *= Quaternion.Euler(0f, _headYaw, 0f);
            if (pelvis != null) pelvis.localPosition = _pelvisRest + pelvisOffset;
            _lag = name == "Marche" ? lag : Mathf.MoveTowards(_lag, 0f, dt);
            if (model != null) model.localPosition += Vector3.forward * _lag;

            if (sword == null) return;
            Vector3 grip = handR != null ? handR.position : transform.position + transform.up * 1.1f;
            if (hands > 0f && handL != null && handR != null) grip = Vector3.Lerp(grip, (handL.position + handR.position) * 0.5f, hands);
            sword.SetPositionAndRotation(grip, transform.rotation * Quaternion.Euler(angle, 0f, 0f));
        }

        /// <summary>
        /// La marche de pierre : à chaque appui, le bassin tombe de 4 cm et tout s'arrête 0,18 s, puis elle repart.
        /// Le monstre, lui, avance régulièrement : le corps prend un peu de retard pendant l'arrêt, puis le rattrape.
        /// </summary>
        void WalkPose(out Vector3 pelvisOffset, out float angle, out float lag)
        {
            float cycle = _phase / Mathf.PI - 0.5f, step = Mathf.Floor(cycle), u = cycle - step;
            float stop = Mathf.Min(0.45f, _walk.hold * Mathf.Max(_speed, 0.1f) / stepLength);
            float eased = u < stop ? 0f : (u - stop) / (1f - stop);
            lag = (eased - u) * stepLength;
            float phase = (step + eased + 0.5f) * Mathf.PI, s = Mathf.Sin(phase);
            float swing = Mathf.Asin(Mathf.Clamp(stepLength * 0.5f / 0.95f, 0f, 0.6f)) * Mathf.Rad2Deg;
            float bend = 60f * (1f - _walk.stiffness);
            for (int j = 0; j < _sample.Length; j++) _sample[j] = _walk.pose[j].HasValue ? Quaternion.Euler(_walk.pose[j].Value) : Quaternion.identity;
            // Le poids passe d'une jambe à l'autre.
            float roll = Mathf.Cos(phase) * _walk.hipRoll;
            _sample[0] = Quaternion.Euler(0f, s * 4f, roll * 0.5f);
            _sample[1] = _sample[1] * Quaternion.Euler(0f, -s * 4f, -roll * 0.3f);
            _sample[3] = Quaternion.Euler(-s * swing, 0f, -roll * 0.5f);
            _sample[4] = Quaternion.Euler(s * swing, 0f, -roll * 0.5f);
            _sample[5] = Quaternion.Euler(Mathf.Max(0f, Mathf.Cos(phase)) * bend + 2f, 0f, 0f);
            _sample[6] = Quaternion.Euler(Mathf.Max(0f, -Mathf.Cos(phase)) * bend + 2f, 0f, 0f);
            // Jambes écartées, le bassin est plus bas : il « tombe » sur l'appui, puis remonte en passant au-dessus.
            pelvisOffset = new Vector3(0f, -_walk.drop * s * s, 0f);
            angle = _walk.sword;
        }

        /// <summary>L'épée : plantée (lame en bas) entre les mains de la statue, ou dans la main droite (levée / qui s'abat).</summary>
        void PlaceSword(float statue, float raise = 0f, float strikeDown = 0f)
        {
            if (sword == null) return;
            var hand = handR;
            if (animator != null && animator.isHuman) hand = animator.GetBoneTransform(HumanBodyBones.RightHand) ?? handR;
            Vector3 grip = hand != null ? hand.position : transform.position + transform.up * 1.1f;
            if (statue > 0.5f && handL != null && handR != null) grip = (handL.position + handR.position) * 0.5f;
            // Angle autour de l'axe droite-gauche : 0 = lame vers le bas, 200 = levée vers l'avant, 300 = abattue devant.
            float angle = Mathf.Lerp(Mathf.Lerp(200f, 190f, raise), 300f, strikeDown);
            if (statue > 0.5f) angle = 0f;
            sword.SetPositionAndRotation(grip, transform.rotation * Quaternion.Euler(angle, 0f, 0f));
        }

        // ------------------------------------------------------------------
        // Aperçu (captures)
        // ------------------------------------------------------------------

        public enum PreviewMode { Statue, Reveil, Chasse, ChasseVoit, Figee, Attaque, Retour }

        /// <summary>Met la statue dans une pose / un éclairage d'aperçu (éditeur, sans réseau).</summary>
        public void Preview(PreviewMode mode, float phase = 0.8f)
        {
            Init();
            _preview = true;
            _frozen = false;
            _sees = mode == PreviewMode.ChasseVoit;
            _strikeTime = 10f;
            _phase = phase;
            _speed = 1.2f;
            _headYaw = 0f;
            _hasShown = false;
            _source = null;
            switch (mode)
            {
                case PreviewMode.Statue: _state = KnightState.Statue; _stateTime = 10f; _speed = 0f; _lift = 1f; break;
                case PreviewMode.Reveil: _state = KnightState.Chasse; _stateTime = 0.75f; _speed = 0f; _lift = 1f; break;
                case PreviewMode.Chasse: _state = KnightState.Chasse; _stateTime = 5f; _headYaw = -35f; _lift = 0f; break;
                case PreviewMode.ChasseVoit: _state = KnightState.Chasse; _stateTime = 5f; _lift = 0f; break;
                case PreviewMode.Figee: _state = KnightState.Chasse; _stateTime = 5f; _lift = 0f; break;
                case PreviewMode.Attaque: _state = KnightState.Chasse; _stateTime = 5f; _strikeTime = 0.8f; _speed = 0.3f; _lift = 0f; break;
                case PreviewMode.Retour: _state = KnightState.Statue; _stateTime = 0.9f; _speed = 0f; _lift = 1f; break;
            }
            // Fissures : allumées (chasse), éteintes (statue, figée), à moitié éteintes une à une (retour).
            for (int i = 0; i < _crackLevel.Length; i++)
                _crackLevel[i] = mode switch
                {
                    PreviewMode.Statue or PreviewMode.Figee => 0f,
                    PreviewMode.Reveil => _crackOrder[i] < 0.5f ? 1f : 0f,
                    PreviewMode.Retour => _crackOrder[i] * 2f > _stateTime ? 1f : 0f,
                    _ => 1f,
                };
            Veil = mode switch { PreviewMode.Statue or PreviewMode.Figee => 0f, PreviewMode.Reveil => 0.5f, PreviewMode.Retour => 0.4f, _ => 1f };
            Pose(0f);
            ApplyGlow(1.3f);
        }
    }

    /// <summary>Sons des statues fabriqués par le code : le craquement du réveil.</summary>
    public static class StatueSounds
    {
        const int Rate = 44100;
        static AudioClip _crack;

        /// <summary>Craquement de pierre : une série de claquements secs et de grondements sourds (1,4 s).</summary>
        public static AudioClip Crack()
        {
            if (_crack != null) return _crack;
            int n = Mathf.RoundToInt(1.4f * Rate);
            var data = new float[n];
            var rng = new System.Random(77);
            float lp = 0f, lp2 = 0f, click = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                lp += (noise - lp) * 0.02f;
                lp2 += (noise - lp2) * 0.25f;
                if (rng.NextDouble() < 0.0009 * (1.2f - t * 0.6f)) click = 0.6f + (float)rng.NextDouble() * 0.4f;
                click *= 0.993f;
                float rumble = lp * 3.5f * Mathf.Clamp01(t / 0.1f) * Mathf.Exp(-t * 1.6f);
                data[i] = Mathf.Clamp(rumble + lp2 * click + noise * click * 0.3f, -1f, 1f) * Mathf.Clamp01((1.4f - t) * 6f);
            }
            _crack = AudioClip.Create("Craquement de pierre", n, 1, Rate, false);
            _crack.SetData(data, 0);
            return _crack;
        }
    }
}
