using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum ChefState : byte { Errance, Enquete, Chasse, Etourdi, Ecoute, Alerte, Frappe }

    /// <summary>
    /// Le Chef (Level 2, cuisines) : aveugle, il erre en frappant son couperet et entend tout.
    /// Un bruit (course, voix, porte, objet lancé...) l'attire ; un bruit proche d'un joueur le fait charger.
    /// S'il touche un joueur, celui-ci meurt. Accroupi et silencieux, on passe ; un objet lancé (R) le détourne.
    /// Un joueur caché n'est jamais attaqué : s'il se cache pendant une charge, le Chef vient écouter devant
    /// la cachette puis repart. Il y a des cachettes dans chaque partie de l'étage (hall, cuisine, plonge, restaurant, vestiaire).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ChefMonster : NetworkBehaviour, INoiseListener, IHittable
    {
        [Header("Vitesses")]
        public float wanderSpeed = 1.2f;
        public float investigateSpeed = 3f;
        public float chaseSpeed = 5f;

        [Header("Ouïe")]
        [Tooltip("Distance maximale où il entend un bruit très fort.")]
        public float hearingRange = 22f;
        [Tooltip("Un bruit à moins de cette distance d'un joueur, et il charge ce joueur.")]
        public float chargeDistance = 7f;
        [Tooltip("Temps qu'il passe à « écouter » sur place après être arrivé à un bruit.")]
        public float searchTime = 4f;

        [Header("Début de l'étage")]
        [Tooltip("Secondes pendant lesquelles le Chef reste au restaurant avant d'aller en cuisine.")]
        public float startConfinement = 15f;

        [Header("Attaque")]
        public float killDistance = 1.3f;
        public float swordStun = 3f;
        public float batStun = 1.5f;

        [Header("Comportement")]
        [Tooltip("Il s'arrête pour écouter toutes les 4 à 8 secondes.")]
        public Vector2 listenInterval = new(4f, 8f);
        public float listenDuration = 2.2f;
        [Tooltip("Il se fige avant de charger.")]
        public float alertDuration = 0.6f;
        [Tooltip("Rien trouvé : il plante son couperet dans le décor.")]
        public float strikeDuration = 1.4f;

        [Header("Sons et visuel")]
        public AudioSource clangSource;
        [Tooltip("Volume du son du Chef quand il erre / quand il charge.")]
        [Range(0f, 1f)] public float idleVolume = 0.3f;
        [Range(0f, 1f)] public float chaseVolume = 0.55f;
        public float clangInterval = 2.4f;
        public Transform cleaverArm;

        public readonly NetworkVariable<ChefState> State = new(ChefState.Errance);
        /// <summary>Le dernier bruit entendu (sa tête se tourne vers lui).</summary>
        public readonly NetworkVariable<Vector3> Heard = new();

        NavMeshAgent _agent;
        LevelLayout _layout;
        ulong _targetId;
        Vector3 _noisePosition;
        float _timer;
        float _clangTimer;
        float _repathTimer;
        float _swing;
        float _confinedTimer;
        float _listenTimer = 6f;
        ulong _avengeId = ulong.MaxValue;

        bool Confined => _confinedTimer > 0f && _layout != null && _layout.chefStartPoints != null && _layout.chefStartPoints.Length > 0;

        void Awake() => _agent = GetComponent<NavMeshAgent>();

        public override void OnNetworkSpawn()
        {
            State.OnValueChanged += OnStateSound;
            _lastStep = transform.position;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            NoiseSystem.Register(this);
            var floor = transform.position;
            _agent.enabled = true;
            _agent.Warp(floor);
            _confinedTimer = startConfinement;
            Wander();
        }

        public override void OnNetworkDespawn()
        {
            State.OnValueChanged -= OnStateSound;
            if (IsServer) NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Signature sonore (pack de Claude Design du 14/12), chez chaque joueur
        // ------------------------------------------------------------------

        Vector3 _lastStep;
        float _stepDistance;
        bool _sniffHidden;

        void OnStateSound(ChefState previous, ChefState current)
        {
            var at = transform.position + Vector3.up * 1.2f;
            switch (current)
            {
                case ChefState.Ecoute: ProceduralAudio.PlayMonster("Chef_Renifle", at, 0.9f, 2f, 16f); break;
                case ChefState.Alerte: ProceduralAudio.PlayMonster("Chef_Charge", at, 1f, 4f, 40f); break;
                case ChefState.Frappe: ProceduralAudio.PlayMonster("Chef_Couperet", at, 1f, 4f, 40f); break;
                case ChefState.Enquete when previous is ChefState.Errance or ChefState.Ecoute:
                    ProceduralAudio.PlayMonster("Chef_Detourne", at, 0.9f, 3f, 30f);
                    break;
            }
        }

        /// <summary>Il tue : le couperet s'abat (sourd, pas de cri).</summary>
        [Rpc(SendTo.Everyone)]
        void StrikeSoundRpc(Vector3 at) => ProceduralAudio.PlayMonster("Chef_Coup", at, 1f, 3f, 25f);

        /// <summary>Devant la cachette d'un joueur : il respire, le tablier frôle la porte, « hm ? ».</summary>
        [Rpc(SendTo.Everyone)]
        void ListenAtHideSoundRpc() => ProceduralAudio.PlayMonster("Chef_Ecoute_Cachette", transform.position + Vector3.up * 1.4f, 1f, 1.5f, 10f);

        void FootstepSounds()
        {
            var flat = transform.position - _lastStep;
            flat.y = 0f;
            _lastStep = transform.position;
            if (flat.magnitude > 2f) return; // téléporté
            _stepDistance += flat.magnitude;
            float stride = State.Value == ChefState.Chasse ? 1.1f : 0.8f;
            if (_stepDistance < stride) return;
            _stepDistance = 0f;
            ProceduralAudio.PlayMonster("Chef_Pas", transform.position + Vector3.up * 0.1f, State.Value == ChefState.Chasse ? 0.9f : 0.6f, 1.5f, 18f);
        }

        // ------------------------------------------------------------------
        // Ouïe (serveur)
        // ------------------------------------------------------------------

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || State.Value == ChefState.Etourdi) return;
            if (Confined && !_layout.chefStartArea.Contains(noise.position)) return; // encore au restaurant : il ignore la cuisine
            float distance = Vector3.Distance(noise.position, transform.position);
            // Plus le bruit est fort, plus il l'entend de loin.
            if (distance > hearingRange * noise.loudness) return;

            // Un joueur (non caché) tout près du bruit ? Il charge.
            var player = PlayerNetwork.All.Values
                .Where(p => !p.IsDead && !p.IsHidden && Vector3.Distance(p.transform.position, noise.position) < 2.5f)
                .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                .FirstOrDefault();
            Heard.Value = noise.position;
            if (player != null && distance < chargeDistance * Mathf.Max(1f, noise.loudness * 2f))
            {
                _targetId = player.OwnerClientId;
                if (State.Value == ChefState.Chasse) { _timer = 3f; return; } // déjà lancé : la charge continue
                if (State.Value == ChefState.Alerte) return;
                // La tête claque vers le bruit, il se fige... puis charge.
                State.Value = ChefState.Alerte;
                _agent.isStopped = true;
                _timer = alertDuration;
                return;
            }

            if (State.Value == ChefState.Chasse || State.Value == ChefState.Alerte) return;
            _noisePosition = noise.position;
            State.Value = ChefState.Enquete;
            _agent.isStopped = false;
            _agent.speed = investigateSpeed;
            _agent.SetDestination(_noisePosition);
            _timer = searchTime;
        }

        /// <summary>Touché : étourdi (1,5 s au bâton, 3 s à l'épée), il recule en se tenant la tête, puis charge celui qui l'a frappé.</summary>
        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            State.Value = ChefState.Etourdi;
            _timer = weapon == ItemType.Epee ? swordStun : batStun;
            _avengeId = attackerClientId;
        }

        // ------------------------------------------------------------------
        // Comportement (serveur)
        // ------------------------------------------------------------------

        void Update()
        {
            if (!IsSpawned) return;
            Animate();
            if (!IsServer || !_agent.enabled) return;
            _confinedTimer -= Time.deltaTime;

            switch (State.Value)
            {
                case ChefState.Errance:
                    _agent.isStopped = false;
                    _agent.speed = wanderSpeed;
                    if (!_agent.pathPending && _agent.remainingDistance < 0.6f) Wander();
                    // Toutes les 4 à 8 s, il s'arrête pour écouter.
                    _listenTimer -= Time.deltaTime;
                    if (_listenTimer <= 0f)
                    {
                        _listenTimer = Random.Range(listenInterval.x, listenInterval.y);
                        State.Value = ChefState.Ecoute;
                        _agent.isStopped = true;
                        _timer = listenDuration;
                    }
                    break;

                case ChefState.Ecoute:
                    _agent.isStopped = true;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) State.Value = ChefState.Errance;
                    break;

                case ChefState.Alerte:
                    // Figé, la tête tournée vers le bruit... puis il charge.
                    _agent.isStopped = true;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        State.Value = ChefState.Chasse;
                        _timer = 3f;
                    }
                    break;

                case ChefState.Enquete:
                    // Arrivé là où il a entendu le bruit : il écoute... rien : il plante son couperet dans le décor.
                    if (!_agent.pathPending && _agent.remainingDistance < 0.8f)
                    {
                        if (_sniffHidden)
                        {
                            _sniffHidden = false;
                            ListenAtHideSoundRpc();
                        }
                        _agent.isStopped = true;
                        _timer -= Time.deltaTime;
                        if (_timer <= 0f)
                        {
                            State.Value = ChefState.Frappe;
                            _timer = strikeDuration;
                        }
                    }
                    break;

                case ChefState.Frappe:
                    _agent.isStopped = true;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        State.Value = ChefState.Errance;
                        _listenTimer = Random.Range(listenInterval.x, listenInterval.y);
                        Wander();
                    }
                    break;

                case ChefState.Chasse:
                    Chase();
                    break;

                case ChefState.Etourdi:
                    // Il recule en se tenant la tête.
                    _agent.isStopped = true;
                    if (_agent.isOnNavMesh) _agent.Move(-transform.forward * 0.5f * Time.deltaTime);
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        // Puis il charge celui qui l'a frappé (s'il est encore là et pas caché).
                        if (PlayerNetwork.All.TryGetValue(_avengeId, out var avenger) && !avenger.IsDead && !avenger.IsHidden)
                        {
                            _targetId = _avengeId;
                            Heard.Value = avenger.transform.position;
                            State.Value = ChefState.Chasse;
                            _timer = 3f;
                        }
                        else
                        {
                            State.Value = ChefState.Errance;
                            Wander();
                        }
                        _avengeId = ulong.MaxValue;
                    }
                    break;
            }
        }

        void Chase()
        {
            // Il charge vers la dernière position entendue du joueur pendant quelques secondes ;
            // chaque nouveau bruit du joueur relance la charge (voir OnNoise).
            if (!PlayerNetwork.All.TryGetValue(_targetId, out var target) || target.IsDead
                || (Confined && !_layout.chefStartArea.Contains(target.transform.position)))
            {
                State.Value = ChefState.Errance;
                Wander();
                return;
            }
            // Le joueur s'est caché (armoire, placard, frigo, buffet...) : il ne le trouve pas.
            // Il vient renifler devant la cachette, écoute quelques secondes en grognant... puis repart.
            if (target.IsHidden)
            {
                _sniffHidden = true;
                State.Value = ChefState.Enquete;
                _agent.isStopped = false;
                _agent.speed = investigateSpeed;
                _agent.SetDestination(target.transform.position);
                _timer = searchTime;
                return;
            }

            _agent.isStopped = false;
            _agent.speed = chaseSpeed;
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 0.25f;
                _agent.SetDestination(target.transform.position);
            }

            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude < killDistance)
            {
                StrikeSoundRpc(target.transform.position + Vector3.up);
                target.TakeDamage(999, "le Chef");
                State.Value = ChefState.Errance;
                Wander();
                return;
            }

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                // Plus aucun bruit : il va écouter là où il l'a entendu en dernier.
                State.Value = ChefState.Enquete;
                _agent.SetDestination(target.transform.position);
                _timer = searchTime;
            }
        }

        void Wander()
        {
            var points = Confined ? _layout.chefStartPoints : _layout.patrolPoints;
            if (points == null || points.Length == 0) return;
            _agent.SetDestination(points[Random.Range(0, points.Length)].position);
        }

        // ------------------------------------------------------------------
        // Sons et animation (tout le monde)
        // ------------------------------------------------------------------

        void Animate()
        {
            // Son du Chef en boucle autour de lui (3D) : discret quand il erre, plus fort quand il charge.
            var state = State.Value;
            if (clangSource != null)
            {
                if (clangSource.clip == null)
                {
                    clangSource.clip = ProceduralAudio.ChefGrowl();
                    clangSource.loop = true;
                    clangSource.volume = 0f;
                    clangSource.Play();
                }
                float target = state == ChefState.Chasse ? chaseVolume : (state == ChefState.Etourdi ? 0.1f : idleVolume);
                clangSource.volume = Mathf.MoveTowards(clangSource.volume, target, Time.deltaTime * 0.8f);
            }

            // Il lève son couperet de temps en temps (animation seulement).
            _clangTimer -= Time.deltaTime;
            if (_clangTimer <= 0f && state != ChefState.Etourdi)
            {
                _clangTimer = (state == ChefState.Chasse ? 0.8f : clangInterval) * Random.Range(0.8f, 1.2f);
                _swing = 1f;
                // Le couperet frappe l'inox, une planche ou un tuyau : c'est lui qu'on entend de loin (pas à chaque geste).
                if (state is ChefState.Errance or ChefState.Enquete && Random.value < 0.6f)
                    ProceduralAudio.PlayMonster("Chef_Couperet", transform.position + Vector3.up * 1.1f, 0.85f, 4f, 38f);
            }
            FootstepSounds();
            _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 3f);
            if (cleaverArm != null) cleaverArm.localRotation = Quaternion.Euler(-70f * _swing + 20f, 0f, 0f);
        }
    }
}
