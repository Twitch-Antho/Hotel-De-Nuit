using UnityEngine;

namespace HotelDeNuit.Monsters
{
    public enum RigPose { Debout, Marche, Assis, Couche, Occupe, Passager }

    /// <summary>
    /// Squelette articulé des clients du Level 4 (hanches, genoux, chevilles, épaules, coudes, buste, tête) et
    /// leurs animations faites par code :
    /// - marche : les pieds sont posés au sol et n'y glissent pas (la phase du pas vient de la distance parcourue), dans la
    ///   vraie direction du déplacement (côté, marche arrière) ; le bassin porte le poids, bras opposés aux jambes, tête stable ;
    ///   course quand il va vite (plus d'amplitude, bras pliés, buste penché) ;
    /// - assis : cuisses à l'horizontale, tibias verticaux, il mange (la main droite va à la bouche) ;
    /// - couché : jambes tendues, respiration ;
    /// - occupé (debout) : il plie du linge, les mains devant lui ;
    /// - debout : respiration, poids qui change de jambe, coups d'œil ; il se replace par petits pas quand il pivote ;
    /// - fondu entre les poses, et gestes : Strike (il se jette sur quelqu'un), Reach (bras tendus), Daze (étourdi).
    /// Les angles sont relatifs à la pose de construction (tout droit, bras le long du corps).
    /// </summary>
    [DefaultExecutionOrder(200)] // les gestes passent après la pose et les bras donnés par les monstres
    public class HumanRig : MonoBehaviour
    {
        public Transform pelvis, torso, head;
        public Transform hipL, hipR, kneeL, kneeR, ankleL, ankleR;
        public Transform shoulderL, shoulderR, elbowL, elbowR;
        [Tooltip("Longueur d'un pas en marchant (m).")]
        public float stepLength = 0.62f;

        [Header("Démarche particulière (PosedRig la règle d'après les fiches d'animation)")]
        [Tooltip("Hauteur du pied en l'air (0 = réglage normal).")]
        public float footLift;
        [Tooltip("Bassin : 1 = il bouge normalement, 0 = verrouillé (Maître d'hôtel, Spectateurs).")]
        public float pelvisMotion = 1f;
        [Tooltip("0 = il ne court jamais : ses jambes vont juste plus vite.")]
        public float runLimit = 1f;
        [Tooltip("Coups d'œil au hasard à l'arrêt.")]
        public bool glances = true;
        [Tooltip("La pose de repos est « tout à zéro » même si le prefab est enregistré dans une autre pose.")]
        public bool neutralRest;
        public Vector3 neutralPelvis = new(0f, 0.95f, 0f);

        /// <summary>Où il en est dans son pas (radians) : un pied se pose tous les π.</summary>
        public float Phase => _phase;
        /// <summary>0 = arrêté, 1 = il marche (en fondu).</summary>
        public float Walking => _walk;

        // La marche devient course peu à peu entre ces deux vitesses (m/s) : comme tout le monde.
        const float JogSpeed = 2.1f, FullRunSpeed = 3.7f;

        // ------------------------------------------------------------------
        // Réglages de la démarche
        // ------------------------------------------------------------------

        /// <summary>Nombre de pieds posés au sol depuis le début : sert à caler les bruits de pas sur l'image.</summary>
        public int StepCount { get; private set; }

        Quaternion[] _rest, _shown, _from;
        Transform[] _bones;
        Vector3 _pelvisRest, _pelvisShown, _pelvisFrom;
        float _phase, _walk, _run, _seed;

        // Fondu entre deux familles de poses (debout/marche, assis, couché...).
        int _group = -1;
        float _fade = 1f;
        const float FadeTime = 0.45f;

        // Mesures de son propre déplacement (direction des pas, élan, virages).
        Vector3 _lastPosition, _moveDir = Vector3.forward;
        float _moveYaw, _lastYaw, _smoothSpeed, _accel, _yawRate;
        bool _tracked, _instant;

        // Pieds : longueurs, position posée au sol quand il est à l'arrêt, petit pas de replacement.
        float _thigh, _shin, _ankleHeight, _heldDrop;
        readonly Vector3[] _plant = new Vector3[2];
        readonly float[] _plantYaw = new float[2];
        readonly Vector3[] _stepFrom = new Vector3[2];
        readonly float[] _stepFromYaw = new float[2];
        readonly float[] _step = { 1f, 1f };
        bool _planted;
        readonly Vector3[] _foot = new Vector3[2];
        readonly float[] _footPitch = new float[2], _footYaw = new float[2];

        // Coups d'œil à l'arrêt.
        float _glanceTimer, _glanceYaw, _glancePitch, _glanceYawNow, _glancePitchNow;

        // Gestes par-dessus tout le reste.
        float _strikeTime = 10f, _reach, _reachGoal, _daze, _dazeGoal;
        bool _dazeBothHands;
        int _animatedFrame = -1;

        void Awake() => Init();

        /// <summary>Fige une pose (marche au temps « phase » du pas, assis...) : pour les photos de l'éditeur.</summary>
        public void Snapshot(RigPose pose, float phase)
        {
            Init();
            _walk = pose == RigPose.Marche ? 1f : 0f;
            _phase = phase;
            _instant = true;
            Animate(pose, 1.3f, 0f);
            _instant = false;
        }

        static readonly Quaternion[] Sheet = new Quaternion[PoseLibrary.Count];

        /// <summary>
        /// Pose une image d'une fiche de Claude Design (PoseLibrary), à l'instant « time ». Pour les cinématiques, où tout se
        /// calcule depuis l'heure du film. « legs » = faux : seulement le haut du corps (il marche). « shift » : décalage du bassin. « weight » : fondu avec la pose en cours.
        /// </summary>
        public void ApplySheet(PoseLibrary.Clip clip, float time, bool legs = true, Vector3 shift = default, float weight = 1f)
        {
            Init();
            if (clip == null || _bones == null) return;
            clip.Sample(time, Sheet, out var offset);
            for (int j = 0; j < _bones.Length; j++)
            {
                if (!clip.has[j] || _bones[j] == null || !legs && (j is 0 or (>= 3 and <= 8))) continue;
                _bones[j].localRotation = Quaternion.Slerp(_bones[j].localRotation, _rest[j] * Sheet[j], weight);
            }
            if (!legs || !clip.legs || pelvis == null) return;
            pelvis.localPosition = Vector3.Lerp(pelvis.localPosition, _pelvisRest + offset + shift, weight);
            if (weight < 1f) return;
            // Debout : pieds à plat. Couché ou en l'air : ils suivent la jambe.
            bool upright = (Sheet[Pelvis] * Vector3.up).y > 0.8f;
            if (!clip.has[AnkleL] && ankleL != null) ankleL.localRotation = _rest[AnkleL] * (upright ? Quaternion.Inverse(Sheet[Pelvis] * Sheet[HipL] * Sheet[KneeL]) * Quaternion.Euler(0f, (Sheet[Pelvis].eulerAngles.y) - 6f, 0f) : Quaternion.identity);
            if (!clip.has[AnkleR] && ankleR != null) ankleR.localRotation = _rest[AnkleR] * (upright ? Quaternion.Inverse(Sheet[Pelvis] * Sheet[HipR] * Sheet[KneeR]) * Quaternion.Euler(0f, (Sheet[Pelvis].eulerAngles.y) + 6f, 0f) : Quaternion.identity);
            // Entre deux poses clés, un pied peut passer sous le plancher : on remonte le bassin d'autant.
            if (ankleL == null || ankleR == null) return;
            float low = Mathf.Min(transform.InverseTransformPoint(ankleL.position).y, transform.InverseTransformPoint(ankleR.position).y);
            if (low < 0.045f) pelvis.localPosition += Vector3.up * (0.045f - low);
        }

        /// <summary>Copie la pose de repos d'un autre rig (une copie faite pendant qu'il était assis garderait la pose assise).</summary>
        public void CopyRest(HumanRig source)
        {
            Init();
            source.Init();
            for (int i = 0; i < _rest.Length && i < source._rest.Length; i++) _rest[i] = source._rest[i];
            _pelvisRest = source._pelvisRest;
        }

        void Init()
        {
            // AddComponent en mode Play appelle Awake avant que les os soient branchés : on attend d'avoir un bassin.
            if (_bones != null || pelvis == null) return;
            _bones = new[] { pelvis, torso, head, hipL, hipR, kneeL, kneeR, ankleL, ankleR, shoulderL, shoulderR, elbowL, elbowR };
            _rest = new Quaternion[_bones.Length];
            _shown = new Quaternion[_bones.Length];
            _from = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++) if (_bones[i] != null) _rest[i] = _bones[i].localRotation;
            if (pelvis != null) _pelvisRest = pelvis.localPosition;
            if (neutralRest)
            {
                for (int i = 0; i < _rest.Length; i++) _rest[i] = Quaternion.identity;
                _pelvisRest = neutralPelvis;
            }
            _thigh = kneeL != null ? kneeL.localPosition.magnitude : 0.45f;
            _shin = ankleL != null ? ankleL.localPosition.magnitude : 0.42f;
            _ankleHeight = pelvis != null && hipL != null ? Mathf.Max(0.02f, _pelvisRest.y + hipL.localPosition.y - _thigh - _shin) : 0.05f;
            _seed = Random.value * 100f;
        }

        void Set(int index, float pitch, float yaw = 0f, float roll = 0f)
        {
            var bone = _bones[index];
            if (bone != null) bone.localRotation = _rest[index] * Quaternion.Euler(pitch, yaw, roll);
        }

        const int Pelvis = 0, Torso = 1, Head = 2, HipL = 3, HipR = 4, KneeL = 5, KneeR = 6, AnkleL = 7, AnkleR = 8,
            ShoulderL = 9, ShoulderR = 10, ElbowL = 11, ElbowR = 12;

        /// <summary>À appeler chaque frame. « speed » = vitesse au sol (m/s), « distance » = chemin parcouru cette frame.</summary>
        public void Animate(RigPose pose, float speed, float distance)
        {
            if (_bones == null) return;
            float dt = Time.deltaTime, t = Time.time + _seed;
            float breath = Mathf.Sin(t * 1.6f);

            // Changement de famille de pose : on repart de ce qui était affiché, en fondu.
            int group = pose switch { RigPose.Assis => 1, RigPose.Passager => 2, RigPose.Couche => 3, RigPose.Occupe => 4, _ => 0 };
            if (group != _group)
            {
                _fade = _group < 0 || _instant ? 1f : 0f;
                System.Array.Copy(_shown, _from, _shown.Length);
                _pelvisFrom = _pelvisShown;
                _group = group;
                _planted = false;
            }

            Track(dt);
            switch (pose)
            {
                case RigPose.Assis: Sit(t); break;
                case RigPose.Passager: Passenger(t, breath); break;
                case RigPose.Couche: Lie(breath); break;
                case RigPose.Occupe: Busy(t, breath); break;
                default: StandOrWalk(pose == RigPose.Marche, speed, distance, dt, t, breath); break;
            }

            // Fondu, puis on retient la pose affichée (sans les gestes ajoutés après par les monstres).
            if (_fade < 1f)
            {
                _fade = Mathf.Min(1f, _fade + dt / FadeTime);
                float k = Mathf.SmoothStep(0f, 1f, _fade);
                for (int i = 0; i < _bones.Length; i++)
                    if (_bones[i] != null) _bones[i].localRotation = Quaternion.Slerp(_from[i], _bones[i].localRotation, k);
                if (pelvis != null) pelvis.localPosition = Vector3.Lerp(_pelvisFrom, pelvis.localPosition, k);
            }
            for (int i = 0; i < _bones.Length; i++) if (_bones[i] != null) _shown[i] = _bones[i].localRotation;
            if (pelvis != null) _pelvisShown = pelvis.localPosition;
            _animatedFrame = Time.frameCount;
        }

        /// <summary>Mesure son vrai déplacement : direction (les pieds partent de côté ou en arrière s'il recule) et virages.</summary>
        void Track(float dt)
        {
            var position = transform.position;
            float yaw = transform.eulerAngles.y;
            if (!_tracked || _instant || dt <= 0f)
            {
                _tracked = true;
                _moveDir = Vector3.forward;
                _moveYaw = 0f;
                _yawRate = 0f;
            }
            else
            {
                var delta = Quaternion.Inverse(transform.rotation) * (position - _lastPosition);
                delta.y = 0f;
                float length = delta.magnitude;
                // Trop petit (bruit du réseau) ou trop grand (téléporté) : on garde la direction d'avant.
                if (length / dt > 0.15f && length < 1.5f)
                {
                    // À l'arrêt il part tout de suite dans la bonne direction ; en marche, elle tourne en douceur.
                    float wanted = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    _moveYaw = _walk < 0.15f ? wanted : Mathf.MoveTowardsAngle(_moveYaw, wanted, 720f * dt);
                    _moveDir = Quaternion.Euler(0f, _moveYaw, 0f) * Vector3.forward;
                }
                _yawRate = Mathf.Lerp(_yawRate, Mathf.Clamp(Mathf.DeltaAngle(_lastYaw, yaw) / dt, -360f, 360f), 1f - Mathf.Exp(-8f * dt));
            }
            _lastPosition = position;
            _lastYaw = yaw;
        }

        // ------------------------------------------------------------------
        // Debout, marche, course : les pieds sont posés au sol (IK), le bassin et le buste suivent.
        // ------------------------------------------------------------------

        void StandOrWalk(bool walkPose, float speed, float distance, float dt, float t, float breath)
        {
            bool moving = walkPose && speed > 0.15f;
            if (_instant) { _smoothSpeed = speed; _accel = 0f; _run = Mathf.InverseLerp(JogSpeed, FullRunSpeed, speed); }
            else
            {
                float target = moving ? speed : 0f;
                float before = _smoothSpeed;
                _smoothSpeed = Mathf.Lerp(_smoothSpeed, target, 1f - Mathf.Exp(-9f * dt));
                if (dt > 0f) _accel = Mathf.Lerp(_accel, (_smoothSpeed - before) / dt, 1f - Mathf.Exp(-7f * dt));
                _walk = Mathf.MoveTowards(_walk, moving ? 1f : 0f, dt * 4f);
                _run = Mathf.MoveTowards(_run, moving ? Mathf.InverseLerp(JogSpeed, FullRunSpeed, _smoothSpeed) * runLimit : 0f, dt * 4f);
            }
            float w = _walk;

            // Le pas s'allonge avec la vitesse. La phase avance avec la distance : un pied posé ne glisse donc pas.
            float walkStride = stepLength * Mathf.Lerp(0.7f, 1.2f, Mathf.InverseLerp(0.4f, 2.2f, _smoothSpeed) );
            if (_instant) walkStride = stepLength;
            float runStride = stepLength / 0.66f * Mathf.Lerp(0.9f, 1.3f, Mathf.InverseLerp(2.2f, 5.5f, _smoothSpeed));
            float stride = Mathf.Lerp(walkStride, runStride, _run);
            // De côté ou en reculant, on fait des pas plus courts (sinon les jambes se croisent).
            stride *= Mathf.Lerp(0.55f, _moveDir.z < 0f ? 0.8f : 1f, Mathf.Abs(_moveDir.z));
            float oldPhase = _phase;
            if (moving) _phase += distance / (stride * 2f) * Mathf.PI * 2f;
            if (moving && Mathf.FloorToInt(oldPhase / Mathf.PI - 0.5f) != Mathf.FloorToInt(_phase / Mathf.PI - 0.5f)) StepCount++;

            // Part du cycle où le pied est au sol : plus de la moitié en marchant, moins en courant (il y a un envol).
            float contact = Mathf.Lerp(0.62f, Mathf.Lerp(0.38f, 0.3f, Mathf.InverseLerp(3.5f, 5.5f, _smoothSpeed)), _run);
            // Buste verrouillé : pas de grandes fentes, les pieds restent moins longtemps au sol et le bassin ne bouge pas.
            if (pelvisMotion <= 0f) contact = Mathf.Lerp(contact, 0.42f, Mathf.InverseLerp(1.2f, 3f, _smoothSpeed));
            float travel = contact * stride * 2f;
            for (int side = 0; side < 2; side++)
                GaitFoot(side, Mathf.Repeat(_phase / (Mathf.PI * 2f) - 0.25f + side * 0.5f, 1f), contact, travel);
            PlantFeet(w, dt);
            // Quand il se jette sur quelqu'un à l'arrêt, tout le corps suit : une jambe part en fente.
            float lunge = _instant ? 0f : Lunge(_strikeTime) * (1f - w);
            _foot[0] += new Vector3(0f, Mathf.Sin(lunge * Mathf.PI) * 0.05f, 0.34f * lunge);
            _footPitch[1] += 24f * lunge;
            _foot[1] += new Vector3(0f, 0.055f * lunge, 0.01f * lunge);

            float s = Mathf.Sin(_phase), idle = 1f - w;
            // Debout : le poids passe d'une jambe à l'autre (les pieds, eux, ne bougent pas).
            float shift = Mathf.Sin(t * 0.35f) * idle;

            // Bassin : en marchant, haut au milieu de l'appui ; en courant c'est l'inverse (il s'écrase puis s'envole).
            float u = Mathf.Repeat(_phase / (Mathf.PI * 2f) - 0.25f, 1f);
            float bounce = Mathf.Cos((u - contact * 0.5f) * Mathf.PI * 4f);
            float bob = Mathf.Lerp(-0.022f + bounce * 0.016f, -0.055f - bounce * 0.034f, _run) * w - 0.008f * idle + breath * 0.002f * idle;
            // Il passe son poids au-dessus du pied posé.
            float sway = -Mathf.Cos((u - contact * 0.5f) * Mathf.PI * 2f) * Mathf.Lerp(0.024f, 0.012f, _run) * w;
            bob *= pelvisMotion; sway *= pelvisMotion; shift *= pelvisMotion;
            if (pelvis != null) pelvis.localPosition = _pelvisRest + new Vector3(shift * 0.035f + sway, bob - 0.05f * lunge, 0.17f * lunge);
            float forwardness = _moveDir.z; // en reculant ou de côté, le bassin tourne moins
            Set(Pelvis, 0f, s * Mathf.Lerp(6f, 9f, _run) * w * forwardness * pelvisMotion, sway * 110f + shift * 2.5f);

            // Buste : contre-rotation, élan (penché au démarrage, en arrière au freinage), penché dans les virages.
            float lean = Mathf.Lerp(2.5f, 12f, _run) * w * forwardness + Mathf.Clamp(_accel * 1.6f, -6f, 9f) * Mathf.Max(0.3f, forwardness);
            float bank = Mathf.Clamp(-_yawRate * _smoothSpeed * 0.018f, -8f, 8f);
            Set(Torso, lean + breath * 1.3f * idle, -s * Mathf.Lerp(11f, 17f, _run) * w * forwardness, -sway * 70f - shift * 2f + bank);

            // Bras : opposés aux jambes, avec un léger retard ; l'avant-bras traîne encore un peu derrière.
            float sa = Mathf.Sin(_phase - 0.22f) * forwardness, se = Mathf.Sin(_phase - 0.6f) * forwardness;
            float armAmp = Mathf.Lerp(21f, 46f, _run) * w;
            float elbowBase = Mathf.Lerp(Mathf.Lerp(10f, 15f, w), 82f, _run);
            float armBias = Mathf.Lerp(3f, -8f, _run) * w;
            Set(ShoulderL, sa * armAmp + armBias + breath * idle, 0f, -5f - 3f * _run - breath * 0.8f * idle);
            Set(ShoulderR, -sa * armAmp + armBias + breath * idle, 0f, 5f + 3f * _run + breath * 0.8f * idle);
            Set(ElbowL, -(elbowBase + Mathf.Max(0f, -se) * 20f * w + breath * idle * 2f));
            Set(ElbowR, -(elbowBase + Mathf.Max(0f, se) * 20f * w + breath * idle * 2f));

            SolveLegs();
            SteadyHead(idle, dt);
        }

        /// <summary>
        /// Où est le pied à ce moment du cycle (0 = le talon se pose). Au sol il recule exactement à la vitesse du corps :
        /// pose du talon, pied à plat, le talon se lève ; puis il passe devant.
        /// </summary>
        void GaitFoot(int side, float u, float contact, float travel)
        {
            float front = travel * 0.38f, back = -travel * 0.62f;
            float push = Mathf.Lerp(38f, 48f, _run), land = Mathf.Lerp(-17f, -5f, _run);
            float along, lift = 0f, pitch;
            if (u < contact)
            {
                float k = u / contact;
                along = front + (back - front) * k;
                pitch = k < 0.16f ? Mathf.Lerp(land, 0f, k / 0.16f) : k > 0.62f ? push * Mathf.SmoothStep(0f, 1f, (k - 0.62f) / 0.38f) : 0f;
            }
            else
            {
                float k = (u - contact) / (1f - contact);
                // Le pied quitte le sol et s'y repose à la vitesse du sol (courbe d'Hermite) : pas de coup de patin à la pose.
                float ground = -travel / contact * (1f - contact) * Mathf.Lerp(0.9f, 0.45f, _run);
                float k2 = k * k, k3 = k2 * k;
                along = (2f * k3 - 3f * k2 + 1f) * back + (k3 - 2f * k2 + k) * ground + (3f * k2 - 2f * k3) * front + (k3 - k2) * ground;
                pitch = Mathf.Lerp(push, land, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 1.25f)));
                // Le pied monte vite juste après la poussée, et redescend en douceur.
                lift = Mathf.Sin(Mathf.Pow(k, 0.75f) * Mathf.PI) * (footLift > 0f ? footLift : Mathf.Lerp(0.06f, 0.24f, _run));
            }
            // Talon levé : le pied pivote sur sa pointe, la cheville monte et avance un peu.
            float rise = Mathf.Max(0f, pitch) * Mathf.Deg2Rad;
            lift += 0.14f * Mathf.Sin(rise);
            along += 0.14f * (1f - Mathf.Cos(rise));
            float x = (side == 0 ? -1f : 1f) * Mathf.Lerp(0.085f, 0.06f, _run);
            _foot[side] = new Vector3(x, _ankleHeight + lift, 0f) + _moveDir * along;
            // De côté ou en arrière, le pied reste presque à plat.
            _footPitch[side] = pitch * Mathf.Clamp01(Mathf.Abs(_moveDir.z)) * (_moveDir.z < 0f ? 0.5f : 1f);
            _footYaw[side] = side == 0 ? -5f : 5f;
        }

        Vector3 Stance(int side) => new((side == 0 ? -1f : 1f) * 0.105f, _ankleHeight, side == 0 ? 0.02f : -0.02f);

        /// <summary>
        /// À l'arrêt, les pieds restent plantés là où ils sont ; si le corps pivote ou s'éloigne, il fait un petit pas
        /// (un pied à la fois) pour se replacer, au lieu de tourner comme une figurine.
        /// </summary>
        void PlantFeet(float walk, float dt)
        {
            bool upright = transform.up.y > 0.9f && !_instant;
            for (int side = 0; side < 2; side++)
            {
                var rest = Stance(side);
                float restYaw = side == 0 ? -7f : 7f;
                if (walk > 0.999f) { continue; }
                if (!upright)
                {
                    _foot[side] = Vector3.Lerp(rest, _foot[side], walk);
                    _footPitch[side] *= walk;
                    _footYaw[side] = Mathf.Lerp(restYaw, _footYaw[side], walk);
                    continue;
                }
                var home = transform.TransformPoint(rest);
                float homeYaw = transform.eulerAngles.y + restYaw;
                if (!_planted || walk > 0.02f)
                {
                    // Il démarre ou s'arrête : on mélange, en levant un peu le pied qui se replace.
                    float settle = Mathf.Sin(walk * Mathf.PI) * 0.035f * (Mathf.Abs(_foot[side].z - rest.z) > 0.12f ? 1f : 0f);
                    _foot[side] = Vector3.Lerp(rest, _foot[side], walk) + Vector3.up * settle;
                    _footPitch[side] *= walk;
                    _footYaw[side] = Mathf.Lerp(restYaw, _footYaw[side], walk);
                    _plant[side] = transform.TransformPoint(_foot[side]);
                    _plantYaw[side] = transform.eulerAngles.y + _footYaw[side];
                    _step[side] = 1f;
                    continue;
                }
                var gap = home - _plant[side];
                gap.y = 0f;
                float turn = Mathf.Abs(Mathf.DeltaAngle(_plantYaw[side], homeYaw));
                if (gap.magnitude > 0.6f) { _plant[side] = home; _plantYaw[side] = homeYaw; _step[side] = 1f; } // déplacé d'un coup
                else if (_step[side] >= 1f && _step[1 - side] >= 1f && (gap.magnitude > 0.1f || turn > 24f))
                {
                    _step[side] = 0f;
                    _stepFrom[side] = _plant[side];
                    _stepFromYaw[side] = _plantYaw[side];
                }
                float arc = 0f;
                if (_step[side] < 1f)
                {
                    _step[side] = Mathf.Min(1f, _step[side] + dt / 0.26f);
                    float k = Mathf.SmoothStep(0f, 1f, _step[side]);
                    _plant[side] = Vector3.Lerp(_stepFrom[side], home, k);
                    _plantYaw[side] = Mathf.LerpAngle(_stepFromYaw[side], homeYaw, k);
                    arc = Mathf.Sin(_step[side] * Mathf.PI) * 0.05f;
                }
                var local = transform.InverseTransformPoint(_plant[side]);
                local.y = _ankleHeight + arc;
                _foot[side] = local;
                _footPitch[side] = arc * 200f;
                _footYaw[side] = Mathf.DeltaAngle(transform.eulerAngles.y, _plantYaw[side]);
            }
            _planted = upright && walk <= 0.02f;
        }

        /// <summary>Place hanches, genoux et chevilles pour que chaque pied soit exactement à sa place.</summary>
        void SolveLegs()
        {
            if (pelvis == null || hipL == null || hipR == null || kneeL == null || kneeR == null) return;
            float reach = (_thigh + _shin) * 0.998f;
            // Jambe trop courte pour toucher le sol ? C'est le bassin qui descend, pas le pied qui décolle.
            float drop = 0f;
            for (int side = 0; side < 2; side++)
            {
                var hip = transform.InverseTransformPoint((side == 0 ? hipL : hipR).position);
                var flat = new Vector2(_foot[side].x - hip.x, _foot[side].z - hip.z);
                float highest = _foot[side].y + Mathf.Sqrt(Mathf.Max(0.04f, reach * reach - flat.sqrMagnitude));
                drop = Mathf.Max(drop, hip.y - highest);
            }
            if (pelvisMotion <= 0f)
            {
                // Il garde la hauteur du pas le plus bas au lieu de monter et descendre à chaque pas.
                _heldDrop = _instant ? drop : Mathf.Max(drop, _heldDrop - Time.deltaTime * 0.05f);
                drop = _heldDrop;
            }
            if (drop > 0f) pelvis.localPosition += Vector3.down * Mathf.Min(drop, 0.22f);

            for (int side = 0; side < 2; side++)
            {
                var hip = side == 0 ? hipL : hipR;
                var knee = side == 0 ? kneeL : kneeR;
                var ankle = side == 0 ? ankleL : ankleR;
                var from = transform.InverseTransformPoint(hip.position);
                var to = _foot[side] - from;
                float d = Mathf.Clamp(to.magnitude, Mathf.Abs(_thigh - _shin) + 0.05f, reach);
                var dir = to.sqrMagnitude > 1e-6f ? to.normalized : Vector3.down;
                // Le genou plie vers l'avant, un peu vers la pointe du pied.
                var pole = Quaternion.Euler(0f, _footYaw[side] * 0.6f, 0f) * Vector3.forward;
                var bend = Vector3.ProjectOnPlane(pole, dir).normalized;
                float along = (_thigh * _thigh - _shin * _shin + d * d) / (2f * d);
                float out_ = Mathf.Sqrt(Mathf.Max(0f, _thigh * _thigh - along * along));
                var joint = dir * along + bend * out_;
                var end = dir * d;
                hip.rotation = transform.rotation * Bone(joint, bend);
                knee.rotation = transform.rotation * Bone(end - joint, bend);
                if (ankle != null) ankle.rotation = transform.rotation * Quaternion.Euler(0f, _footYaw[side], 0f) * Quaternion.Euler(_footPitch[side], 0f, 0f);
            }
        }

        /// <summary>Rotation d'un os qui pend le long de « axis » (son -Y), l'avant tourné vers « forward ».</summary>
        static Quaternion Bone(Vector3 axis, Vector3 forward)
        {
            var up = -axis.normalized;
            var f = Vector3.ProjectOnPlane(forward, up);
            return Quaternion.LookRotation(f.sqrMagnitude > 1e-6f ? f : Vector3.forward, up);
        }

        /// <summary>La tête reste stable malgré le corps qui bouge ; à l'arrêt, il jette des coups d'œil (pas un balayage régulier).</summary>
        void SteadyHead(float idle, float dt)
        {
            if (head == null) return;
            if (_instant || !glances) { _glanceYawNow = _glancePitchNow = 0f; }
            else
            {
                _glanceTimer -= dt;
                if (_glanceTimer <= 0f)
                {
                    _glanceTimer = Random.Range(1.4f, 4.5f);
                    bool ahead = Random.value < 0.4f;
                    _glanceYaw = ahead ? Random.Range(-6f, 6f) : Random.Range(14f, 38f) * (Random.value < 0.5f ? -1f : 1f);
                    _glancePitch = Random.Range(-4f, 8f);
                }
                float k = 1f - Mathf.Exp(-7f * dt);
                _glanceYawNow = Mathf.Lerp(_glanceYawNow, _glanceYaw * idle, k);
                _glancePitchNow = Mathf.Lerp(_glancePitchNow, _glancePitch * idle, k);
            }
            // Il regarde un peu dans le virage avant que le corps ne suive.
            float turn = Mathf.Clamp(_yawRate * 0.12f, -22f, 22f);
            var steady = transform.rotation * Quaternion.Euler(_glancePitchNow + 2f * _run, _glanceYawNow + turn, 0f) * _rest[Head];
            head.localRotation = _rest[Head];
            head.rotation = Quaternion.Slerp(head.rotation, steady, 0.85f);
        }

        // ------------------------------------------------------------------
        // Gestes : appliqués tout à la fin, par-dessus la marche et les bras tenus par les monstres.
        // ------------------------------------------------------------------

        /// <summary>Il se jette sur quelqu'un : recul du buste, les deux mains partent en avant et se referment.</summary>
        public void Strike() => _strikeTime = 0f;

        /// <summary>Bras tendus vers sa proie (0 = non, 1 = oui) : à redonner à chaque frame.</summary>
        public void Reach(float amount) => _reachGoal = amount;

        /// <summary>Étourdi : plié en deux, main(s) sur la tête, il titube (0 → 1) : à redonner à chaque frame.</summary>
        public void Daze(float amount, bool bothHands = true)
        {
            _dazeGoal = amount;
            _dazeBothHands = bothHands;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            _strikeTime += dt;
            _reach = Mathf.MoveTowards(_reach, _reachGoal, dt * 3.5f);
            _daze = Mathf.MoveTowards(_daze, _dazeGoal, dt * 4f);
            // Seulement quand la pose vient d'être recalculée (sinon les rotations s'ajouteraient sans fin).
            if (_animatedFrame != Time.frameCount || _bones == null) return;
            Gestures(_strikeTime);
        }

        /// <summary>Photo de l'éditeur : le geste d'attaque à l'instant « time » (s), à appeler après Snapshot ou Animate.</summary>
        public void SnapshotGesture(float time, float reach, float daze)
        {
            _reach = reach;
            _daze = daze;
            _dazeBothHands = true;
            Gestures(time);
        }

        void Arm(bool left, Quaternion shoulderTo, Quaternion elbowTo, float k)
        {
            var shoulder = left ? shoulderL : shoulderR;
            var elbow = left ? elbowL : elbowR;
            if (shoulder != null) shoulder.localRotation = Quaternion.Slerp(shoulder.localRotation, _rest[left ? ShoulderL : ShoulderR] * shoulderTo, k);
            if (elbow != null) elbow.localRotation = Quaternion.Slerp(elbow.localRotation, _rest[left ? ElbowL : ElbowR] * elbowTo, k);
        }

        const float StrikeWindup = 0.13f, StrikeHit = 0.26f, StrikeHeld = 0.55f, StrikeEnd = 1.05f;

        /// <summary>Avancée du corps pendant l'attaque : 0 avant et après, 1 quand les mains se referment.</summary>
        static float Lunge(float strike) => Mathf.SmoothStep(0f, 1f, (strike - StrikeWindup) / (StrikeHit - StrikeWindup))
            * (1f - Mathf.SmoothStep(0f, 1f, (strike - StrikeHeld) / (StrikeEnd - StrikeHeld)));

        void Gestures(float strike)
        {
            float t = Time.time + _seed;
            if (_reach > 0.001f)
            {
                // Le bras gauche cherche devant, le droit un peu plus bas ; les mains tremblent.
                float shake = Mathf.Sin(t * 13f) * 2.5f, grope = Mathf.Sin(t * 2.7f) * 7f;
                Arm(true, Quaternion.Euler(-82f + shake, 8f + grope, 4f), Quaternion.Euler(-14f + grope * 0.6f, 0f, 0f), _reach);
                Arm(false, Quaternion.Euler(-62f - shake, -6f + grope * 0.5f, -4f), Quaternion.Euler(-34f - grope, 0f, 0f), _reach * 0.85f);
                if (torso != null) torso.localRotation *= Quaternion.Euler(7f * _reach, 0f, 0f);
            }
            if (_daze > 0.001f)
            {
                float wobble = Mathf.Sin(t * 2.4f), slow = Mathf.Sin(t * 1.5f + 1f);
                if (torso != null) torso.localRotation *= Quaternion.Euler((24f + slow * 5f) * _daze, wobble * 8f * _daze, wobble * 7f * _daze);
                if (head != null) head.localRotation *= Quaternion.Euler((20f + slow * 6f) * _daze, 0f, wobble * 12f * _daze);
                var hold = Quaternion.Euler(-84f + slow * 3f, 0f, 0f);
                Arm(true, hold * Quaternion.Euler(0f, 32f, 0f), Quaternion.Euler(-136f, 0f, 0f), _daze);
                if (_dazeBothHands) Arm(false, hold * Quaternion.Euler(0f, -32f, 0f), Quaternion.Euler(-136f, 0f, 0f), _daze);
            }
            if (strike >= StrikeEnd) return;
            // Élan (bras ramenés, buste en arrière), détente, les mains agrippent et tirent vers lui, retour.
            float prepare = Mathf.Clamp01(strike / StrikeWindup) * (1f - Mathf.Clamp01((strike - StrikeWindup) / (StrikeHit - StrikeWindup)));
            float lunge = Lunge(strike);
            float pull = Mathf.SmoothStep(0f, 1f, (strike - StrikeHit) / (StrikeHeld - StrikeHit));
            if (torso != null) torso.localRotation *= Quaternion.Euler(-14f * prepare + 30f * lunge, 10f * prepare - 6f * lunge, 0f);
            if (head != null) head.localRotation *= Quaternion.Euler(-18f * lunge, 0f, 5f * lunge);
            if (prepare > 0.001f)
            {
                Arm(true, Quaternion.Euler(-35f, 0f, -22f), Quaternion.Euler(-105f, 0f, 0f), prepare);
                Arm(false, Quaternion.Euler(-45f, 0f, 22f), Quaternion.Euler(-110f, 0f, 0f), prepare);
            }
            if (lunge > 0.001f)
            {
                float elbow = Mathf.Lerp(-6f, -62f, pull);
                Arm(true, Quaternion.Euler(-108f, 14f, 0f), Quaternion.Euler(elbow, 0f, 0f), lunge);
                Arm(false, Quaternion.Euler(-112f, -14f, 0f), Quaternion.Euler(elbow, 0f, 0f), lunge);
            }
        }

        float _lookYaw, _lookPitch, _lookWeight;

        /// <summary>
        /// Après Animate : tourne la tête vers « target » (limité à ±70° à gauche/droite, ±25° en haut/bas),
        /// en douceur. « weight » 0 = il regarde devant lui.
        /// </summary>
        public void LookAt(Vector3 target, float weight)
        {
            if (head == null) return;
            var local = Quaternion.Inverse(transform.rotation) * (target - head.position);
            float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -70f, 70f);
            float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
            float k = 1f - Mathf.Exp(-Time.deltaTime * 6f);
            _lookYaw = Mathf.Lerp(_lookYaw, yaw, k);
            _lookPitch = Mathf.Lerp(_lookPitch, pitch, k);
            _lookWeight = Mathf.Lerp(_lookWeight, weight, k);
            var look = transform.rotation * Quaternion.Euler(_lookPitch, _lookYaw, 0f);
            head.rotation = Quaternion.Slerp(head.rotation, look, _lookWeight);
        }

        /// <summary>Après Animate : salue de la main droite (« amount » 0 → 1 : le bras monte puis la main s'agite).</summary>
        public void Wave(float amount)
        {
            if (amount <= 0f || _bones == null) return;
            float wag = Mathf.Sin(Time.time * 11f) * 22f;
            var shoulder = _rest[ShoulderR] * Quaternion.Euler(-35f * amount, 0f, 120f * amount);
            if (shoulderR != null) shoulderR.localRotation = Quaternion.Slerp(shoulderR.localRotation, shoulder, amount);
            var elbow = _rest[ElbowR] * Quaternion.Euler(0f, 0f, (60f + wag) * amount);
            if (elbowR != null) elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, elbow, amount);
        }

        /// <summary>Après Animate : les deux mains ramenées devant lui, poignets liés (« amount » 0 → 1).</summary>
        public void HandsTied(float amount)
        {
            if (amount <= 0f || _bones == null) return;
            if (shoulderL != null) shoulderL.localRotation = Quaternion.Slerp(shoulderL.localRotation, _rest[ShoulderL] * Quaternion.Euler(-24f, 0f, 17f), amount);
            if (shoulderR != null) shoulderR.localRotation = Quaternion.Slerp(shoulderR.localRotation, _rest[ShoulderR] * Quaternion.Euler(-24f, 0f, -17f), amount);
            if (elbowL != null) elbowL.localRotation = Quaternion.Slerp(elbowL.localRotation, _rest[ElbowL] * Quaternion.Euler(-62f, -18f, 0f), amount);
            if (elbowR != null) elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, _rest[ElbowR] * Quaternion.Euler(-62f, 18f, 0f), amount);
        }

        /// <summary>Après Animate : la main gauche monte au talkie accroché à l'épaule gauche (« amount » 0 → 1).</summary>
        public void HandToShoulder(float amount)
        {
            if (amount <= 0f || _bones == null) return;
            var shoulder = _rest[ShoulderL] * Quaternion.Euler(-45f, 0f, -12f);
            if (shoulderL != null) shoulderL.localRotation = Quaternion.Slerp(shoulderL.localRotation, shoulder, amount);
            var elbow = _rest[ElbowL] * Quaternion.Euler(-135f, 0f, 0f);
            if (elbowL != null) elbowL.localRotation = Quaternion.Slerp(elbowL.localRotation, elbow, amount);
        }

        /// <summary>
        /// Après Animate : tient la lampe torche devant lui, bras droit tendu, qui suit le regard
        /// (« pitch » en degrés, positif = vers le bas). « amount » 0 → 1.
        /// </summary>
        public void HoldForward(float amount, float pitch)
        {
            if (amount <= 0f || _bones == null) return;
            var shoulder = _rest[ShoulderR] * Quaternion.Euler(-80f + pitch * 0.8f, -6f, 6f);
            if (shoulderR != null) shoulderR.localRotation = Quaternion.Slerp(shoulderR.localRotation, shoulder, amount);
            var elbow = _rest[ElbowR] * Quaternion.Euler(-15f, 0f, 0f);
            if (elbowR != null) elbowR.localRotation = Quaternion.Slerp(elbowR.localRotation, elbow, amount);
        }

        void Sit(float t)
        {
            if (pelvis != null) pelvis.localPosition = _pelvisRest;
            Set(Pelvis, 0f);
            Set(HipL, -88f, 0f, -4f);
            Set(HipR, -88f, 0f, 4f);
            Set(KneeL, 92f);
            Set(KneeR, 88f);
            Set(AnkleL, -4f);
            Set(AnkleR, 0f);
            Set(Torso, 6f + Mathf.Sin(t * 1.4f) * 1f);
            // Il mange : la main droite va de l'assiette à la bouche, la gauche reste sur la table.
            float bite = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(t * 0.45f, 1f));
            Set(ShoulderR, Mathf.Lerp(-35f, -55f, bite), 0f, 8f);
            Set(ElbowR, -Mathf.Lerp(55f, 120f, bite));
            Set(ShoulderL, -38f, 0f, -10f);
            Set(ElbowL, -62f);
            Set(Head, Mathf.Lerp(14f, 2f, bite), Mathf.Sin(t * 0.3f) * 12f, 0f);
        }

        /// <summary>Passager assis sur une banquette, mains posées sur les genoux.</summary>
        void Passenger(float t, float breath)
        {
            if (pelvis != null) pelvis.localPosition = _pelvisRest;
            Set(Pelvis, 0f);
            Set(HipL, -86f, 0f, -7f);
            Set(HipR, -86f, 0f, 7f);
            Set(KneeL, 84f);
            Set(KneeR, 88f);
            Set(AnkleL, 2f);
            Set(AnkleR, 0f);
            Set(Torso, 8f + breath * 1.2f);
            // Bras presque tendus vers les genoux, coudes collés au corps : les mains reposent sur les cuisses.
            Set(ShoulderL, -34f, 0f, 3f);
            Set(ShoulderR, -34f, 0f, -3f);
            Set(ElbowL, -14f);
            Set(ElbowR, -14f);
            Set(Head, 4f, Mathf.Sin(t * 0.17f) * 10f, 0f);
        }

        void Lie(float breath)
        {
            if (pelvis != null) pelvis.localPosition = _pelvisRest;
            Set(Pelvis, 0f);
            Set(HipL, 0f, 0f, -3f);
            Set(HipR, 0f, 0f, 3f);
            Set(KneeL, 4f);
            Set(KneeR, 2f);
            Set(AnkleL, 35f);
            Set(AnkleR, 35f);
            Set(Torso, breath * 0.8f);
            Set(ShoulderL, 0f, 0f, -6f);
            Set(ShoulderR, -20f, 0f, 25f);
            Set(ElbowL, -10f);
            Set(ElbowR, -95f);
            Set(Head, -6f, 12f, 0f);
        }

        void Busy(float t, float breath)
        {
            if (pelvis != null) pelvis.localPosition = _pelvisRest;
            Set(Pelvis, 0f);
            Set(HipL, -3f);
            Set(HipR, 2f, 0f, 3f);
            Set(KneeL, 6f);
            Set(KneeR, 4f);
            Set(AnkleL, -3f);
            Set(AnkleR, -6f);
            Set(Torso, 12f + breath * 1f, Mathf.Sin(t * 0.5f) * 6f);
            // Il plie du linge : les deux mains devant, qui se rapprochent et s'écartent.
            float fold = Mathf.Sin(t * 1.3f);
            Set(ShoulderL, -42f + fold * 8f, 0f, -6f - fold * 6f);
            Set(ShoulderR, -42f - fold * 8f, 0f, 6f + fold * 6f);
            Set(ElbowL, -55f - fold * 12f);
            Set(ElbowR, -55f + fold * 12f);
            Set(Head, 22f, Mathf.Sin(t * 0.4f) * 8f, 0f);
        }
    }
}
