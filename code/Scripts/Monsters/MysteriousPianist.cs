using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum PianistState : byte { Joue, Ecoute, Chasse, Etourdi, Retour }

    /// <summary>
    /// La Pianiste Mystérieuse (une Dame Blanche) : joue de la musique dans la grande salle.
    /// 1er bruit (voix, course, chute, chariot, arme) → elle s'arrête, silence total pendant 15 s.
    /// Pas de bruit pendant 15 s → elle reprend la musique.
    /// 2e bruit pendant ces 15 s → elle se lève en hurlant et chasse le joueur qui a fait le bruit pour le tuer.
    /// Elle ne sort pas de sa salle et de ses abords : la fuite est possible.
    /// Son animation (piano, écoute, chasse...) est gérée par PianistRig.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class MysteriousPianist : NetworkBehaviour, INoiseListener, IHittable
    {
        [Header("Ouïe")]
        [Tooltip("Force minimale d'un bruit pour être entendu. Marcher (0.25) ne suffit pas, parler ou courir oui.")]
        public float hearingThreshold = 0.45f;
        public float silenceDuration = 15f;
        [Tooltip("Marge autour de la salle du piano où les bruits comptent.")]
        public float hearingMargin = 2f;

        [Header("Chasse")]
        public float chaseSpeed = 4.8f;
        public float returnSpeed = 2.2f;
        public float killDistance = 1.3f;
        [Tooltip("Distance au-delà de la salle où il abandonne la chasse.")]
        public float leashMargin = 6f;
        public float swordStun = 5f;
        public float batStun = 2.5f;

        [Header("Sons et visuel")]
        [Tooltip("Distance (m) au-delà de laquelle on n'entend plus la musique.")]
        public float musicRange = 30f;
        [Tooltip("Distance où l'on entend la musique de course-poursuite quand il chasse.")]
        public float chaseMusicRange = 35f;
        [Range(0f, 1f)] public float chaseMusicVolume = 0.85f;
        public AudioSource musicSource;
        public AudioSource voiceSource;

        public readonly NetworkVariable<PianistState> State = new(PianistState.Joue);

        NavMeshAgent _agent;
        LevelLayout _layout;
        ulong _targetId;
        float _timer;
        float _repathTimer;
        float _rise, _killAt = -1f, _killEnd;
        PlayerNetwork _prey;

        /// <summary>Elle plaque son accord et se dresse (fiche « SeLeve ») avant de partir.</summary>
        const float RiseTime = 0.5f;
        /// <summary>« Tue » : les mains se referment à 0,45 s.</summary>
        public const float KillImpact = 0.45f, KillTime = 1f;

        /// <summary>Elle referme ses mains sur quelqu'un (joué par PianistRig chez tout le monde).</summary>
        public event System.Action Kills;

        [Rpc(SendTo.Everyone)]
        void KillRpc() => Kills?.Invoke();

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            musicSource.clip = ProceduralAudio.PianoMelody();
            musicSource.loop = true;

            // Musique 100 % en 3D : rien au spawn, de plus en plus forte en approchant de la pianiste.
            musicSource.spatialBlend = 1f;
            musicSource.rolloffMode = AudioRolloffMode.Custom;
            musicSource.minDistance = 1f;
            musicSource.maxDistance = musicRange;
            musicSource.volume = 0.9f;
            musicSource.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.15f, 0.75f), new Keyframe(0.4f, 0.3f), new Keyframe(0.7f, 0.08f), new Keyframe(1f, 0f)));
        }

        public override void OnNetworkSpawn()
        {
            State.OnValueChanged += OnStateChanged;
            ApplyAudio(State.Value, false);
            if (!IsServer) return;

            _layout = LevelLayout.Instance;
            NoiseSystem.Register(this);
            var floor = transform.position;
            _agent.enabled = true;
            _agent.Warp(floor);
        }

        public override void OnNetworkDespawn()
        {
            State.OnValueChanged -= OnStateChanged;
            if (IsServer) NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Ouïe (serveur)
        // ------------------------------------------------------------------

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || noise.loudness < hearingThreshold) return;
            if (!CanHear(noise.position)) return;

            switch (State.Value)
            {
                case PianistState.Joue:
                    State.Value = PianistState.Ecoute;
                    _timer = silenceDuration;
                    break;
                case PianistState.Ecoute:
                    StartChase(noise.sourceClientId);
                    break;
            }
        }

        /// <summary>
        /// Elle entend tout ce qui se passe dans sa salle. Juste à côté (marge), seulement si aucun mur
        /// ne sépare le bruit de lui : une pièce voisine (la lingerie au Level 3) ne compte pas.
        /// </summary>
        bool CanHear(Vector3 position)
        {
            if (_layout.IsInPianoArea(position, 0f)) return true;
            if (!_layout.IsInPianoArea(position, hearingMargin)) return false;
            var from = position + Vector3.up * 1.2f;
            var to = transform.position + Vector3.up * 1.2f;
            foreach (var hit in Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
            {
                var parent = hit.collider.transform.parent;
                if (parent != null && parent.name == "Mur") return false;
            }
            return true;
        }

        void StartChase(ulong sourceClientId)
        {
            PlayerNetwork target = PlayerNetwork.All.TryGetValue(sourceClientId, out var p) && !p.IsDead && !p.IsHidden ? p : ClosestPlayerInRoom();
            if (target == null) return;
            _targetId = target.OwnerClientId;
            _rise = RiseTime;
            _killEnd = 0f;
            State.Value = PianistState.Chasse;
            if (GameManager.Instance != null) GameManager.Instance.OnPianistAwakened();
        }

        PlayerNetwork ClosestPlayerInRoom() =>
            PlayerNetwork.All.Values
                .Where(p => !p.IsDead && !p.IsHidden && CanHear(p.transform.position))
                .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                .FirstOrDefault();

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            State.Value = PianistState.Etourdi;
            _killEnd = 0f;
            _timer = weapon == ItemType.Epee ? swordStun : batStun;
        }

        // ------------------------------------------------------------------
        // Comportement (serveur)
        // ------------------------------------------------------------------

        void Update()
        {
            if (IsSpawned) { UpdateChaseMusic(); UpdateSounds(); }
            if (!IsServer || !IsSpawned || !_agent.enabled) return;

            var seat = _layout.pianoSeat;
            switch (State.Value)
            {
                case PianistState.Joue:
                    SitAtPiano(seat);
                    break;

                case PianistState.Ecoute:
                    SitAtPiano(seat);
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) State.Value = PianistState.Joue; // l'alerte retombe
                    break;

                case PianistState.Chasse:
                    Chase();
                    break;

                case PianistState.Etourdi:
                    _agent.isStopped = true;
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) State.Value = PianistState.Retour;
                    break;

                case PianistState.Retour:
                    _agent.isStopped = false;
                    _agent.speed = returnSpeed;
                    _agent.SetDestination(seat.position);
                    if (!_agent.pathPending && _agent.remainingDistance < 0.4f) State.Value = PianistState.Joue;
                    break;
            }
        }

        void SitAtPiano(Transform seat)
        {
            _agent.isStopped = true;
            if ((transform.position - seat.position).sqrMagnitude > 0.04f) _agent.Warp(seat.position);
            transform.rotation = seat.rotation;
        }

        void Chase()
        {
            if (_rise > 0f) { _rise -= Time.deltaTime; _agent.isStopped = true; return; }
            if (_killEnd > 0f) { Kill(); return; }
            // Cible morte, cachée ou sortie de ses abords : elle retourne à son piano.
            if (!PlayerNetwork.All.TryGetValue(_targetId, out var target) || target.IsDead || target.IsHidden ||
                !_layout.IsInPianoArea(target.transform.position, leashMargin))
            {
                State.Value = PianistState.Retour;
                return;
            }

            _agent.isStopped = false;
            _agent.speed = chaseSpeed;
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 0.2f;
                _agent.SetDestination(target.transform.position);
            }

            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude < killDistance)
            {
                _prey = target;
                _killAt = Time.time + KillImpact;
                _killEnd = Time.time + KillTime;
                KillRpc();
            }
        }

        /// <summary>Ses mains s'écartent, puis se referment sur le visage du joueur.</summary>
        void Kill()
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            if (_killAt > 0f && Time.time >= _killAt)
            {
                _killAt = -1f;
                // Elle est trop rapide pour qu'on s'échappe à pied : seule une cachette ou une porte sauve encore.
                if (_prey != null && !_prey.IsDead && !_prey.IsHidden && (_prey.transform.position - transform.position).magnitude < killDistance + 1.4f)
                    _prey.TakeDamage(999, "la Pianiste Mystérieuse");
            }
            if (Time.time < _killEnd) return;
            _killEnd = 0f;
            if (_prey == null || _prey.IsDead || _prey.IsHidden) State.Value = PianistState.Retour;
            _prey = null;
        }

        // ------------------------------------------------------------------
        // Sons et animation (tout le monde)
        // ------------------------------------------------------------------

        void OnStateChanged(PianistState previous, PianistState current)
        {
            var at = transform.position + Vector3.up * 1.2f;
            switch (current)
            {
                // La note tient, s'éteint... et le couvercle se referme.
                case PianistState.Ecoute: ProceduralAudio.PlayMonster("Pianiste_Arret", at, 1f, 4f, musicRange); break;
                // L'accord dans les graves, le hurlement, le tabouret qui tombe.
                case PianistState.Chasse: ProceduralAudio.PlayMonster("Pianiste_Cri", at, 1f, 5f, 45f); _nextRush = Time.time + 1.2f; break;
                // Trois notes hésitantes, et la musique reprend.
                case PianistState.Joue when previous != PianistState.Joue:
                    if (ProceduralAudio.PlayMonster("Pianiste_Reprise", at, 0.9f, 4f, musicRange)) _musicAt = Time.time + 2.9f;
                    break;
            }
            ApplyAudio(current, true);
        }

        float _musicAt, _nextRush;
        AudioSource _listenLoop;

        void ApplyAudio(PianistState state, bool transition)
        {
            if (state == PianistState.Joue)
            {
                if (Time.time < _musicAt) return; // UpdateSounds la relance après les notes hésitantes
                if (!musicSource.isPlaying)
                {
                    if (musicSource.time > 0f) musicSource.UnPause();
                    else musicSource.Play();
                }
            }
            else if (musicSource.isPlaying) musicSource.Pause();
        }

        /// <summary>Tout le monde : son presque silence quand elle écoute, le froissement de sa robe quand elle fonce.</summary>
        void UpdateSounds()
        {
            var state = State.Value;
            if (state == PianistState.Joue && _musicAt > 0f && Time.time >= _musicAt) { _musicAt = 0f; ApplyAudio(state, false); }
            if (_listenLoop == null) _listenLoop = ProceduralAudio.MonsterLoop(transform, "Pianiste_Ecoute", 2f, 20f);
            if (_listenLoop != null) _listenLoop.volume = Mathf.MoveTowards(_listenLoop.volume, state == PianistState.Ecoute ? 0.8f : 0f, Time.deltaTime * (state == PianistState.Ecoute ? 0.4f : 4f));
            if (state != PianistState.Chasse || Time.time < _nextRush) return;
            _nextRush = Time.time + 1.05f;
            ProceduralAudio.PlayMonster("Pianiste_Course", transform.position + Vector3.up, 0.8f, 2f, 24f);
        }

        AudioSource _chaseSource;

        /// <summary>Musique de course-poursuite (2D) pour les joueurs proches pendant qu'elle chasse.</summary>
        void UpdateChaseMusic()
        {
            if (_chaseSource == null)
            {
                _chaseSource = gameObject.AddComponent<AudioSource>();
                _chaseSource.clip = ProceduralAudio.ChaseMusic();
                _chaseSource.loop = true;
                _chaseSource.spatialBlend = 0f;
                _chaseSource.volume = 0f;
                _chaseSource.playOnAwake = false;
            }

            var local = PlayerNetwork.Local;
            bool near = local != null && !local.IsDead && Vector3.Distance(local.transform.position, transform.position) < chaseMusicRange;
            float target = State.Value == PianistState.Chasse && near ? chaseMusicVolume : 0f;
            // Monte vite quand elle fonce, redescend doucement quand elle abandonne.
            float speed = target > _chaseSource.volume ? 3f : 0.4f;
            _chaseSource.volume = Mathf.MoveTowards(_chaseSource.volume, target, Time.deltaTime * speed);
            if (_chaseSource.volume > 0.001f && !_chaseSource.isPlaying) _chaseSource.Play();
            else if (_chaseSource.volume <= 0.001f && _chaseSource.isPlaying) _chaseSource.Stop();
        }
    }
}
