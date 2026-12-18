using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum KnightState : byte { Statue, Chasse, Retour }

    /// <summary>
    /// Statue de chevalier (Level 3). Immobile comme les statues-cachettes jusqu'au réveil
    /// (4e bout de carte trouvé). Ensuite, en boucle : elle chasse pendant 30 s (marche lente,
    /// vue excellente, tue si elle attrape), retourne sur son socle, redevient statue 1 min, et recommence.
    /// Un coup d'épée ou de bâton la fige un moment. Les joueurs cachés ne sont pas vus.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class KnightMonster : NetworkBehaviour, IHittable
    {
        [Header("Cycle")]
        [Tooltip("Durée de la chasse avant de retourner sur son socle.")]
        public float huntDuration = 30f;
        [Tooltip("Durée immobile sur son socle avant la chasse suivante.")]
        public float restDuration = 60f;

        [Header("Déplacement (lent)")]
        public float patrolSpeed = 0.9f;
        public float chaseSpeed = 1.6f;
        public float returnSpeed = 1.2f;

        [Header("Vision (excellente)")]
        public float sightRange = 26f;
        public float sightAngle = 75f;
        public float loseSightTime = 6f;

        [Header("Attaque")]
        public float killDistance = 1.2f;
        [Tooltip("Elle commence son coup d'épée à cette distance (élan lent et lisible : on peut encore reculer).")]
        public float swingDistance = 1.7f;
        [Tooltip("Portée de l'épée au moment de l'impact.")]
        public float swordReach = 2.1f;
        public float swordStun = 5f;
        public float batStun = 2.5f;

        [Header("Visuel et sons")]
        [Tooltip("Yeux rouges allumés quand la statue chasse.")]
        public GameObject eyes;
        public AudioSource stepSource;
        [Tooltip("Volume des pas de pierre. 0 = silencieux : elles marchent lentement, sans bruit.")]
        [Range(0f, 1f)] public float stepVolume = 0f;

        public readonly NetworkVariable<KnightState> State = new(KnightState.Statue);
        /// <summary>Figée par un coup (visuel : fissures éteintes, animation en pause). Écrit par le serveur.</summary>
        public readonly NetworkVariable<bool> Frozen = new();
        /// <summary>Elle voit un joueur en ce moment (visuel : braises des yeux plus fortes). Écrit par le serveur.</summary>
        public readonly NetworkVariable<bool> SeesPlayer = new();

        /// <summary>Coup d'épée vers le bas (capture) : joué par KnightStatueRig chez tout le monde.</summary>
        public event System.Action Struck;

        [Rpc(SendTo.Everyone)]
        void StrikeRpc() => Struck?.Invoke();

        /// <summary>Statues présentes (serveur et clients).</summary>
        public static readonly System.Collections.Generic.List<KnightMonster> All = new();

        /// <summary>Au moins une statue est en train de chasser ou de regagner son socle.</summary>
        public static bool AnyHunting()
        {
            foreach (var k in All) if (k != null && k.State.Value != KnightState.Statue) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        NavMeshAgent _agent;
        LevelLayout _layout;
        PlayerNetwork _target;
        Vector3 _home;
        Quaternion _homeRotation;
        bool _wasAwake;
        float _cycleTimer;
        float _lastSeen;
        float _stunTimer;
        float _sightTimer;
        float _repathTimer;
        float _wakeTimer, _lookTimer, _hitAt = -1f, _strikeEnd;
        PlayerNetwork _prey;

        /// <summary>Durée du réveil sur le socle (tête, épaule, puis épée) : elle ne se met en marche qu'après.</summary>
        public const float WakeTime = 2.4f;
        const float LookTime = 3f;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            var walk = GetComponent<KnightWalkAnimator>();
            if (walk != null) walk.OnFootstep += PlayStep;
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _home = transform.position;
            _homeRotation = transform.rotation;
            _agent.enabled = true;
            _agent.Warp(_home);
            transform.rotation = _homeRotation;
            _agent.isStopped = true;
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (IsServer) _stunTimer = weapon == ItemType.Epee ? swordStun : batStun;
        }

        void Update()
        {
            if (!IsSpawned) return;
            bool hunting = State.Value != KnightState.Statue;
            if (eyes != null && eyes.activeSelf != hunting) eyes.SetActive(hunting);
            if (!IsServer || !_agent.enabled) return;

            var gm = GameManager.Instance;
            bool awake = gm != null && gm.KnightsAwake.Value;
            if (awake && !_wasAwake) StartHunt(); // réveil : la première chasse commence tout de suite
            _wasAwake = awake;
            if (!awake) return;

            _stunTimer -= Time.deltaTime;
            bool frozen = _stunTimer > 0f;
            if (Frozen.Value != frozen) Frozen.Value = frozen;
            bool sees = State.Value == KnightState.Chasse && _target != null && Time.time - _lastSeen < 0.6f;
            if (SeesPlayer.Value != sees) SeesPlayer.Value = sees;
            if (_stunTimer > 0f)
            {
                _agent.isStopped = true;
                _hitAt = -1f; // un coup d'épée la fige même en plein élan
                _strikeEnd = 0f;
                return;
            }

            switch (State.Value)
            {
                case KnightState.Statue:
                    _cycleTimer -= Time.deltaTime;
                    if (_cycleTimer <= 0f) StartHunt();
                    break;

                case KnightState.Chasse:
                    if (_wakeTimer > 0f) { _wakeTimer -= Time.deltaTime; _agent.isStopped = true; break; }
                    if (_strikeEnd > 0f) { Strike(); break; }
                    _cycleTimer -= Time.deltaTime;
                    if (_cycleTimer <= 0f)
                    {
                        // Fin de la chasse : retour au socle.
                        _target = null;
                        State.Value = KnightState.Retour;
                        _agent.isStopped = false;
                        _agent.speed = returnSpeed;
                        _agent.SetDestination(_home);
                        break;
                    }
                    Hunt();
                    break;

                case KnightState.Retour:
                    if (!_agent.pathPending && _agent.remainingDistance < 0.15f)
                    {
                        _agent.isStopped = true;
                        _agent.Warp(_home);
                        transform.rotation = _homeRotation;
                        State.Value = KnightState.Statue;
                        _cycleTimer = restDuration;
                    }
                    break;
            }
        }

        void StartHunt()
        {
            State.Value = KnightState.Chasse;
            _cycleTimer = huntDuration;
            _wakeTimer = WakeTime;
            _lookTimer = 0f;
            _agent.isStopped = true;
            _agent.ResetPath();
        }

        void Hunt()
        {
            _sightTimer -= Time.deltaTime;
            if (_sightTimer <= 0f)
            {
                _sightTimer = 0.25f;
                var seen = PlayerNetwork.All.Values
                    .Where(p => !p.IsDead && !p.IsHidden && CanSee(p))
                    .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                    .FirstOrDefault();
                if (seen != null)
                {
                    _target = seen;
                    _lastSeen = Time.time;
                }
            }

            _agent.isStopped = false;
            if (_target != null && !_target.IsDead && !_target.IsHidden && Time.time - _lastSeen < loseSightTime)
            {
                _agent.speed = chaseSpeed;
                _repathTimer -= Time.deltaTime;
                if (_repathTimer <= 0f)
                {
                    _repathTimer = 0.3f;
                    _agent.SetDestination(_target.transform.position);
                }
                var flat = _target.transform.position - transform.position;
                flat.y = 0f;
                if (flat.magnitude < swingDistance)
                {
                    StrikeRpc(); // le coup d'épée se voit chez tout le monde
                    _prey = _target;
                    _hitAt = Time.time + KnightStatueRig.StrikeImpact;
                    _strikeEnd = Time.time + KnightStatueRig.StrikeTime;
                }
                return;
            }

            // Personne en vue : elle cherche, de pièce en pièce.
            _target = null;
            _agent.speed = patrolSpeed;
            if (!_agent.hasPath || (!_agent.pathPending && _agent.remainingDistance < 0.6f))
            {
                // Arrivée quelque part : le corps se fige, seule la tête pivote, par à-coups (fiche « Cherche »).
                if (_agent.hasPath && _lookTimer <= 0f) _lookTimer = LookTime;
                if (_lookTimer > 0f)
                {
                    _lookTimer -= Time.deltaTime;
                    _agent.isStopped = true;
                    if (_lookTimer > 0f) return;
                    _agent.isStopped = false;
                }
                var points = _layout.patrolPoints;
                if (points != null && points.Length > 0) _agent.SetDestination(points[Random.Range(0, points.Length)].position);
            }
        }

        /// <summary>Le coup d'épée : élan lent (elle suit sa proie des yeux), puis la frappe. On peut reculer avant l'impact.</summary>
        void Strike()
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            if (_prey != null)
            {
                var flat = _prey.transform.position - transform.position;
                flat.y = 0f;
                if (_hitAt > 0f && Time.time < _hitAt - 0.2f && flat.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 120f * Time.deltaTime);
                if (_hitAt > 0f && Time.time >= _hitAt)
                {
                    _hitAt = -1f;
                    bool inFront = flat.magnitude < killDistance || Vector3.Angle(transform.forward, flat) < 50f;
                    if (!_prey.IsDead && !_prey.IsHidden && flat.magnitude < swordReach && inFront) _prey.TakeDamage(999, "une statue de chevalier");
                    _prey = null;
                }
            }
            if (Time.time >= _strikeEnd) _strikeEnd = 0f;
        }

        bool CanSee(PlayerNetwork player)
        {
            var eye = transform.position + Vector3.up * 1.7f;
            var head = player.cameraRoot.position;
            var toPlayer = head - eye;
            float distance = toPlayer.magnitude;
            if (distance > sightRange) return false;
            if (Vector3.Angle(transform.forward, toPlayer) > sightAngle) return false;
            if (Physics.Raycast(eye, toPlayer / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player.transform);
            return true;
        }

        /// <summary>Pas de pierre à chaque pied posé (si stepVolume > 0).</summary>
        public void PlayStep()
        {
            if (stepSource == null || stepVolume <= 0f) return;
            stepSource.pitch = Random.Range(0.85f, 1.05f);
            stepSource.PlayOneShot(World.ProceduralAudio.StoneStep(), stepVolume);
            // L'armure grince par-dessus le choc de la pierre.
            World.ProceduralAudio.PlayMonster("Chevalier_Armure", transform.position + Vector3.up * 1.1f, stepVolume * 0.7f, 1.5f, 18f);
        }
    }
}
