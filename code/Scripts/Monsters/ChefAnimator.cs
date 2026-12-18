using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Cuisto avec un vrai modèle Mixamo (Humanoid) : pilote l'Animator « ChefAnimator » à partir de l'état réseau
    /// du Chef (chaque PC joue l'animation localement, seul l'état et la position passent par le réseau),
    /// puis ajoute des couches procédurales par-dessus l'animation :
    ///  - dos voûté (colonne penchée en avant) ;
    ///  - Écoute : tête penchée (~25°) tournée vers le dernier bruit ;
    ///  - Patrouille : main gauche posée sur le mur ou le plan de travail le plus proche (IK).
    /// Les sons (pas, tintement du couperet, cri, reniflement...) restent ceux de ChefRig (sans membres).
    /// </summary>
    public class ChefAnimator : MonoBehaviour
    {
        public ChefMonster monster;
        public Animator animator;

        [Header("Couches procédurales")]
        [Tooltip("Dos voûté : la colonne penche en avant (degrés).")]
        public float hunch = 14f;
        [Tooltip("Tête penchée pendant l'écoute (degrés).")]
        public float listenTilt = 25f;
        [Tooltip("Portée de la main gauche qui tâte les murs (mètres).")]
        public float wallReach = 0.9f;

        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int EtatId = Animator.StringToHash("Etat");

        Vector3 _last;
        float _speed, _tilt, _hand, _look;
        Vector3 _handTarget;
        Quaternion _handRotation = Quaternion.identity;
        Transform _head, _spine, _chest;

        void Start()
        {
            _last = transform.position;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null || !animator.isHuman) { enabled = false; return; }
            animator.applyRootMotion = false; // c'est le NavMeshAgent (et le réseau) qui déplace le Cuisto
            _head = animator.GetBoneTransform(HumanBodyBones.Head);
            _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            var relay = animator.GetComponent<ChefAnimatorIK>() ?? animator.gameObject.AddComponent<ChefAnimatorIK>();
            relay.owner = this;
        }

        ChefState State => monster != null && monster.IsSpawned ? monster.State.Value : ChefState.Errance;

        void Update()
        {
            float dt = Time.deltaTime;
            var delta = transform.position - _last;
            delta.y = 0f;
            _last = transform.position;
            float speed = delta.magnitude > 2f ? 0f : Mathf.Min(delta.magnitude / Mathf.Max(dt, 0.0001f), 7f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));

            var state = State;
            animator.SetFloat(SpeedId, _speed, 0.1f, dt);
            animator.SetInteger(EtatId, (int)state);

            float k = 1f - Mathf.Exp(-6f * dt);
            _tilt = Mathf.Lerp(_tilt, state == ChefState.Ecoute ? 1f : 0f, k);
            _look = Mathf.Lerp(_look, state is ChefState.Ecoute or ChefState.Alerte or ChefState.Enquete ? 1f : 0f,
                                1f - Mathf.Exp((state == ChefState.Alerte ? -30f : -5f) * dt)); // la tête claque en alerte
            _hand = Mathf.Lerp(_hand, state == ChefState.Errance && FindWall() ? 1f : 0f, 1f - Mathf.Exp(-4f * dt));
        }

        /// <summary>Un mur ou un plan de travail à portée de la main gauche ?</summary>
        bool FindWall()
        {
            var shoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            if (shoulder == null) return false;
            float best = wallReach;
            bool found = false;
            foreach (var local in new[] { new Vector3(-0.6f, -0.35f, 0.75f), new Vector3(-1f, -0.25f, 0.2f), new Vector3(0f, -0.6f, 0.8f), new Vector3(-0.5f, -0.9f, 0.4f) })
            {
                var dir = transform.TransformDirection(local.normalized);
                if (Physics.Raycast(shoulder.position, dir, out var hit, best, ~0, QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(transform))
                {
                    best = hit.distance;
                    _handTarget = hit.point + hit.normal * 0.05f + transform.forward * Mathf.Sin(Time.time * 1.5f) * 0.05f; // la main glisse
                    _handRotation = Quaternion.LookRotation(-hit.normal, transform.up);
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Appelé par ChefAnimatorIK (OnAnimatorIK, couche avec « IK Pass »).</summary>
        internal void OnIK()
        {
            if (monster != null && _look > 0.01f)
            {
                animator.SetLookAtWeight(_look, 0.15f, 0.9f, 0f, 0.6f);
                animator.SetLookAtPosition(monster.Heard.Value + Vector3.up * 0.3f);
            }
            if (_hand > 0.01f)
            {
                animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, _hand);
                animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, _hand * 0.7f);
                animator.SetIKPosition(AvatarIKGoal.LeftHand, _handTarget);
                animator.SetIKRotation(AvatarIKGoal.LeftHand, _handRotation);
            }
        }

        void LateUpdate()
        {
            // Dos voûté, puis tête penchée (après l'animation et l'IK).
            var bend = Quaternion.AngleAxis(hunch * 0.5f, transform.right);
            if (_spine != null) _spine.rotation = bend * _spine.rotation;
            if (_chest != null) _chest.rotation = bend * _chest.rotation;
            if (_head != null && _tilt > 0.01f)
                _head.rotation = Quaternion.AngleAxis(listenTilt * _tilt, transform.forward) * _head.rotation;
        }
    }

    /// <summary>OnAnimatorIK n'est appelé que sur l'objet qui porte l'Animator : on relaie vers ChefAnimator.</summary>
    public class ChefAnimatorIK : MonoBehaviour
    {
        public ChefAnimator owner;
        void OnAnimatorIK(int layerIndex) { if (owner != null) owner.OnIK(); }
    }
}
