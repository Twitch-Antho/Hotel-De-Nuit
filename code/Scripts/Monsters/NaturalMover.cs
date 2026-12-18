using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Déplacements « humains » pour les personnages guidés par le NavMesh (gardes, clients du Level 4) :
    /// - il tourne en douceur vers où il va (au lieu de pivoter d'un coup) et ralentit dans les virages serrés ;
    /// - il démarre et s'arrête progressivement ;
    /// - chacun a sa propre allure (un peu plus lent ou plus rapide) ;
    /// - à l'arrêt, il se tourne en douceur vers « Face » (sa chaise, son poste, un endroit qu'il regarde) ;
    /// - LookAround : il regarde autour de lui par à-coups (tourne la tête et le corps, s'arrête, repart), comme quelqu'un qui cherche.
    /// Ne fait rien chez les clients du réseau (l'agent n'y est pas actif) : la rotation leur arrive par le NetworkTransform.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NaturalMover : MonoBehaviour
    {
        [Tooltip("Temps (s) pour se tourner vers sa direction : plus c'est haut, plus il tourne lentement.")]
        public float turnSmoothing = 0.22f;
        [Tooltip("Vitesse de rotation maximale (degrés/s).")]
        public float maxTurnSpeed = 260f;
        [Tooltip("Dans un virage à angle droit, sa vitesse tombe à cette fraction.")]
        [Range(0.1f, 1f)] public float cornerSlowdown = 0.45f;
        [Tooltip("Accélération (m/s²) : démarrages et arrêts progressifs.")]
        public float acceleration = 3f;

        /// <summary>À l'arrêt : orientation vers laquelle il se tourne (null : il garde la sienne).</summary>
        public Quaternion? Face { get; set; }

        /// <summary>Allure propre à ce personnage (0,9 à 1,1), à multiplier aux vitesses demandées.</summary>
        public float Pace { get; private set; } = 1f;

        NavMeshAgent _agent;
        float _yawVelocity;
        float _lookTimer, _lookBase;
        bool _looking;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.updateRotation = false;
            _agent.acceleration = acceleration;
            _agent.autoBraking = true;
            Pace = Random.Range(0.9f, 1.1f);
        }

        /// <summary>Il regarde autour de lui (à appeler chaque frame tant qu'il cherche, à l'arrêt).</summary>
        public void LookAround()
        {
            if (!_looking)
            {
                _looking = true;
                _lookBase = transform.eulerAngles.y;
                _lookTimer = 0f;
            }
            _lookTimer -= Time.deltaTime;
            if (_lookTimer > 0f) return;
            // Un nouveau coup d'œil : à gauche ou à droite de là où il est arrivé, tenu un moment.
            _lookTimer = Random.Range(1.1f, 2.2f);
            float side = Random.value < 0.5f ? -1f : 1f;
            Face = Quaternion.Euler(0f, _lookBase + side * Random.Range(35f, 110f), 0f);
        }

        void LateUpdate()
        {
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            var dir = _agent.desiredVelocity;
            dir.y = 0f;
            bool moving = !_agent.isStopped && dir.sqrMagnitude > 0.01f;
            if (moving) _looking = false;

            float targetYaw;
            if (moving) targetYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            else if (Face.HasValue) targetYaw = Face.Value.eulerAngles.y;
            else return;

            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetYaw, ref _yawVelocity, turnSmoothing, maxTurnSpeed);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Virage serré : il ralentit le temps de se tourner, puis repart.
            if (moving)
            {
                float angle = Vector3.Angle(transform.forward, dir);
                float k = Mathf.Lerp(1f, cornerSlowdown, Mathf.InverseLerp(25f, 100f, angle));
                if (_agent.velocity.magnitude > _agent.speed * k)
                    _agent.velocity = _agent.velocity.normalized * (_agent.speed * k);
            }
        }
    }
}
