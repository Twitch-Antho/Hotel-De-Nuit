using System;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Animation procédurale de la Pianiste Mystérieuse (purement visuelle, calculée sur chaque PC).
    /// Lit l'état de MysteriousPianist et passe en douceur d'une pose à l'autre :
    ///  - Joue     : assise sur le banc, penchée sur le clavier, les mains courent sur les touches.
    ///  - Ecoute   : mains suspendues au-dessus des touches, la tête tourne lentement vers la salle.
    ///  - Chasse   : debout, bras tendus, bouche grande ouverte qui hurle, tête qui tremble.
    ///  - Etourdi  : tête baissée, bras ballants.
    ///  - Retour   : glisse vers son piano, bras le long du corps.
    /// Les bras sont placés par IK à deux segments (épaule → coude → main).
    /// </summary>
    public class PianistRig : MonoBehaviour
    {
        [Serializable]
        public class Arm
        {
            public Transform shoulder;
            public Transform upper;
            public Transform lower;
            public Transform elbow;
            public Transform hand;
            [Tooltip("-1 = bras gauche, +1 = bras droit.")]
            public float side = 1f;
            [NonSerialized] public Vector3 target; // position de la main, dans l'espace local de la pianiste
        }

        [Header("Références")]
        public MysteriousPianist monster;
        [Tooltip("Tout le corps (robe + buste) : avance sur le banc quand elle joue.")]
        public Transform silhouette;
        public Transform skirt;
        public Transform torso;
        public Transform head;
        [Tooltip("Pivot de la bouche : son échelle Y l'ouvre.")]
        public Transform mouth;
        public Arm left = new() { side = -1f };
        public Arm right = new() { side = 1f };

        [Header("Bras")]
        public float upperLength = 0.36f;
        public float lowerLength = 0.38f;
        public float upperThickness = 0.05f;
        public float lowerThickness = 0.04f;

        [Header("Piano (position du clavier par rapport au siège)")]
        public float keyboardDistance = 1.0f;
        public float keyboardHeight = 0.97f;
        [Tooltip("Elle s'avance sur le banc quand elle joue.")]
        public float seatForward = 0.35f;

        [Header("Douceur des transitions")]
        public float poseSharpness = 7f;
        public float handSharpness = 14f;

        struct Pose
        {
            public Vector3 offset;      // décalage de la silhouette
            public float waist;         // hauteur de la taille
            public Vector3 torso;       // rotation du buste (degrés)
            public Vector3 head;        // rotation de la tête (degrés)
            public float mouth;         // 0 = fermée, 1 = grande ouverte
            public Vector3 leftHand, rightHand;
        }

        bool _initialized;

        // La fiche de Claude Design (Resources/Animations/Pianiste_poses) ; sans elle, les anciennes poses calculées.
        PoseLibrary _sheet;
        PianistState _shown = PianistState.Joue;
        string _clip = "Joue";
        float _clipTime, _listenSide = -1f;

        void OnEnable() { if (monster != null) monster.Kills += OnKills; }
        void OnDisable() { if (monster != null) monster.Kills -= OnKills; }
        void OnKills() => StartClip("Tue");

        void StartClip(string clip) { _clip = clip; _clipTime = 0f; }

        /// <summary>Quel geste de la fiche pour cet état (null : ancienne pose, pour « étourdie » et « retour »).</summary>
        void FollowState(PianistState state)
        {
            if (state != _shown)
            {
                var previous = _shown;
                _shown = state;
                StartClip(state switch
                {
                    PianistState.Joue => previous == PianistState.Ecoute ? "Joue" : "Rassoit",
                    PianistState.Ecoute => "Ecoute",
                    PianistState.Chasse => "SeLeve",
                    _ => null,
                });
                if (state == PianistState.Ecoute) _listenSide = ListenSide();
            }
            if (_clip == null || !_sheet.clips.TryGetValue(_clip, out var clip) || clip.loop || _clipTime < clip.duration) return;
            if (_clip == "SeLeve" || _clip == "Tue") StartClip("Chasse");
            else if (_clip == "Rassoit") StartClip("Joue");
        }

        /// <summary>Elle tourne la tête du côté du joueur le plus proche (-1 : à sa gauche).</summary>
        float ListenSide()
        {
            float best = float.MaxValue, side = -1f;
            foreach (var p in Player.PlayerNetwork.All.Values)
            {
                if (p == null || p.IsDead) continue;
                var local = transform.InverseTransformPoint(p.transform.position);
                if (local.sqrMagnitude < best) { best = local.sqrMagnitude; side = local.x < 0f ? -1f : 1f; }
            }
            return side;
        }

        Pose SheetPose(PoseLibrary.Clip clip, float t)
        {
            // Assise (avancée sur le banc) ou debout.
            float seated = clip.name switch
            {
                "Joue" or "Ecoute" => 1f,
                "SeLeve" => 1f - Mathf.Clamp01((t - 0.12f) / 0.2f),
                "Rassoit" => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.6f) / 0.6f)),
                _ => 0f,
            };
            var p = new Pose
            {
                offset = new Vector3(0f, 0f, seatForward * seated),
                waist = Mathf.Lerp(1f, 0.9f, seated),
                torso = clip.Vector3At("torso", t), head = clip.Vector3At("head", t),
                mouth = Mathf.Max(0.08f, clip.At("mouth", t)),
                leftHand = clip.Vector3At("leftHand", t), rightHand = clip.Vector3At("rightHand", t),
            };
            if (clip.name == "Chasse") p.waist = 1f + Mathf.Sin(Time.time * 3f) * 0.03f; // elle flotte
            if (clip.name == "Ecoute") { p.head.y *= -_listenSide; p.head.z *= -_listenSide; }
            return p;
        }

        /// <summary>Éditeur : une pose de la fiche (captures de contrôle).</summary>
        public void Preview(string name, float time)
        {
            _sheet = PoseLibrary.Load("Pianiste");
            if (_sheet != null && _sheet.clips.TryGetValue(name, out var clip)) Apply(SheetPose(clip, time), -1f);
        }

        void LateUpdate()
        {
            var state = monster != null && monster.IsSpawned ? monster.State.Value : PianistState.Joue;
            _sheet ??= PoseLibrary.Load("Pianiste");
            if (_sheet != null)
            {
                _clipTime += Time.deltaTime;
                FollowState(state);
                if (_clip != null && _sheet.clips.TryGetValue(_clip, out var clip))
                {
                    // La fiche a ses propres courbes : on ne fait qu'arrondir le passage d'un geste à l'autre.
                    Apply(SheetPose(clip, _clipTime), _initialized ? Time.deltaTime : -1f, _clipTime < 0.15f ? 22f : 60f);
                    _initialized = true;
                    return;
                }
            }
            Apply(GetPose(state, Time.time), _initialized ? Time.deltaTime : -1f);
            _initialized = true;
        }

        /// <summary>Applique une pose tout de suite (utilisé par le constructeur du niveau pour le prefab et la photo).</summary>
        public void ApplyPoseInstant(PianistState state) => Apply(GetPose(state, 0f), -1f);

        Pose GetPose(PianistState state, float t)
        {
            float kh = keyboardHeight, kd = keyboardDistance;
            var p = new Pose { waist = 1f, mouth = 0.15f };
            switch (state)
            {
                case PianistState.Joue:
                    p.offset = new Vector3(0f, 0f, seatForward);
                    p.waist = 0.9f;
                    p.torso = new Vector3(14f, 0f, Mathf.Sin(t * 2.2f) * 5f);
                    p.head = new Vector3(15f, Mathf.Sin(t * 0.7f) * 8f, Mathf.Sin(t * 1.1f) * 6f);
                    p.mouth = 0.2f;
                    // Les mains courent sur le clavier.
                    p.leftHand = new Vector3(-0.22f + Mathf.Sin(t * 3.1f) * 0.08f, kh + 0.03f + Mathf.Abs(Mathf.Sin(t * 9f)) * 0.04f, kd);
                    p.rightHand = new Vector3(0.22f + Mathf.Sin(t * 2.6f + 1f) * 0.1f, kh + 0.03f + Mathf.Abs(Mathf.Sin(t * 8f + 1.3f)) * 0.04f, kd);
                    break;

                case PianistState.Ecoute:
                    p.offset = new Vector3(0f, 0f, seatForward);
                    p.waist = 0.9f;
                    p.torso = new Vector3(4f, 0f, 0f);
                    // Elle tourne lentement la tête vers la salle, à l'affût.
                    p.head = new Vector3(-5f, Mathf.Sin(t * 0.6f) * 40f, 12f);
                    p.mouth = 0.1f;
                    float shiver = Mathf.Sin(t * 21f) * 0.006f;
                    p.leftHand = new Vector3(-0.24f, kh + 0.16f + shiver, kd - 0.12f);
                    p.rightHand = new Vector3(0.24f, kh + 0.16f - shiver, kd - 0.12f);
                    break;

                case PianistState.Chasse:
                    p.waist = 1f + Mathf.Sin(t * 3f) * 0.03f; // elle flotte
                    p.torso = new Vector3(12f, 0f, Mathf.Sin(t * 5f) * 3f);
                    p.head = new Vector3(-8f, Mathf.Sin(t * 13f) * 3f, Mathf.Sin(t * 17f) * 4f);
                    p.mouth = 1f + Mathf.Sin(t * 20f) * 0.08f;
                    float tremble = Mathf.Sin(t * 23f) * 0.012f;
                    p.leftHand = new Vector3(-0.28f, 1.28f + tremble, 0.6f);
                    p.rightHand = new Vector3(0.34f, 1.38f - tremble, 0.82f);
                    break;

                case PianistState.Etourdi:
                    p.torso = new Vector3(25f, 0f, 8f);
                    p.head = new Vector3(40f, 0f, 20f);
                    p.mouth = 0.5f;
                    p.leftHand = new Vector3(-0.26f, 0.62f, 0.15f);
                    p.rightHand = new Vector3(0.26f, 0.62f, 0.15f);
                    break;

                default: // Retour
                    p.waist = 1f + Mathf.Sin(t * 2f) * 0.02f;
                    p.torso = new Vector3(6f, 0f, 0f);
                    p.head = new Vector3(10f, 0f, Mathf.Sin(t * 2f) * 5f);
                    p.mouth = 0.2f;
                    p.leftHand = new Vector3(-0.24f, 0.8f, 0.35f + Mathf.Sin(t * 4f) * 0.06f);
                    p.rightHand = new Vector3(0.24f, 0.8f, 0.35f - Mathf.Sin(t * 4f) * 0.06f);
                    break;
            }
            return p;
        }

        void Apply(Pose p, float dt, float sharpness = 0f)
        {
            float k = dt < 0f ? 1f : 1f - Mathf.Exp(-(sharpness > 0f ? sharpness : poseSharpness) * dt);
            float kHand = dt < 0f ? 1f : 1f - Mathf.Exp(-(sharpness > 0f ? sharpness : handSharpness) * dt);

            if (silhouette != null) silhouette.localPosition = Vector3.Lerp(silhouette.localPosition, p.offset, k);
            if (torso != null)
            {
                var pos = torso.localPosition;
                pos.y = Mathf.Lerp(pos.y, p.waist, k);
                torso.localPosition = pos;
                torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(p.torso), k);
                // La robe suit la hauteur de la taille.
                if (skirt != null) skirt.localScale = new Vector3(1f, Mathf.Max(0.5f, pos.y), 1f);
            }
            if (head != null) head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(p.head), k);
            if (mouth != null)
            {
                float open = Mathf.Lerp(mouth.localScale.y, Mathf.Max(0.05f, p.mouth), k);
                mouth.localScale = new Vector3(1f, open, 1f);
            }

            left.target = dt < 0f ? p.leftHand : Vector3.Lerp(left.target, p.leftHand, kHand);
            right.target = dt < 0f ? p.rightHand : Vector3.Lerp(right.target, p.rightHand, kHand);
            SolveArm(left);
            SolveArm(right);
        }

        void SolveArm(Arm arm)
        {
            if (arm.shoulder == null) return;
            Vector3 s = arm.shoulder.position;
            Vector3 goal = transform.TransformPoint(arm.target);
            Vector3 toGoal = goal - s;
            float a = upperLength, b = lowerLength;
            float d = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(a - b) + 0.02f, a + b - 0.001f);
            Vector3 dir = toGoal.sqrMagnitude > 1e-6f ? toGoal.normalized : -transform.up;
            Vector3 hand = s + dir * d;

            // Le coude part vers l'extérieur, vers le bas et un peu vers l'arrière.
            Vector3 pole = transform.TransformDirection(new Vector3(arm.side, -0.6f, -0.3f));
            float along = (a * a - b * b + d * d) / (2f * d);
            float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(pole, dir);
            if (bend.sqrMagnitude < 1e-4f) bend = Vector3.ProjectOnPlane(-transform.up, dir);
            Vector3 elbow = s + dir * along + bend.normalized * height;

            PlaceSegment(arm.upper, s, elbow, upperThickness);
            PlaceSegment(arm.lower, elbow, hand, lowerThickness);
            if (arm.elbow != null) arm.elbow.position = elbow;
            if (arm.hand != null)
            {
                Vector3 forward = hand - elbow;
                if (forward.sqrMagnitude < 1e-6f) forward = transform.forward;
                arm.hand.SetPositionAndRotation(hand, Quaternion.LookRotation(forward.normalized, transform.up));
            }
        }

        static void PlaceSegment(Transform segment, Vector3 from, Vector3 to, float thickness)
        {
            if (segment == null) return;
            Vector3 d = to - from;
            float length = Mathf.Max(d.magnitude, 0.001f);
            segment.SetPositionAndRotation((from + to) * 0.5f, Quaternion.FromToRotation(Vector3.up, d / length));
            segment.localScale = new Vector3(thickness, length * 0.5f, thickness);
        }
    }
}
