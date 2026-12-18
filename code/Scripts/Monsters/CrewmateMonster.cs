using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum CrewmateState : byte { Rode, Poursuite, Escorte, VersCamion, OuvreCamion, Etourdi }

    /// <summary>
    /// L'Équipier (Level 6) : un des 4 déménageurs de la vidéo de la caméra 03, en combinaison
    /// « DÉMÉNAGEMENTS NOCTURNES » sale et déchirée. Il rôde dans tout le parking.
    /// - Il imite les voix au talkie : de faux messages d'un coéquipier pour attirer quelqu'un (en solo, la voix du client).
    /// - Il ne s'attaque qu'au joueur isolé (personne à moins de 14 m) ; un coéquipier qui arrive le fait renoncer.
    /// - Il attrape sa proie et l'enferme dans son camion, au niveau -3 (la « prison » du plan, comme la lingerie du Level 3).
    ///   Un coéquipier ouvre les portes du camion de l'extérieur. Au bout d'environ 60 s, il revient lui-même
    ///   et laisse les portes ouvertes quelques secondes, le dos tourné : il faut sortir sans être vu.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class CrewmateMonster : NetworkBehaviour, IHittable
    {
        public float walkSpeed = 1.6f;
        public float chaseSpeed = 3.7f;
        public float sightRange = 20f;
        public float sightAngle = 70f;
        public float catchDistance = 1.3f;
        [Tooltip("Un joueur est « isolé » si aucun coéquipier vivant n'est à moins de cette distance.")]
        public float isolationDistance = 14f;
        public float loseSightTime = 5f;
        [Tooltip("Temps avant qu'il revienne ouvrir le camion (le prisonnier peut alors filer).")]
        public float releaseDelay = 60f;
        public float doorOpenTime = 6f;
        [Tooltip("Temps entre deux faux messages au talkie.")]
        public Vector2 fakeTalkieInterval = new(45f, 75f);

        public MonsterFigure figure;
        public AudioSource voice;
        public AudioSource steps;

        public readonly NetworkVariable<CrewmateState> State = new(CrewmateState.Rode);

        static readonly string[] TeamLines =
        {
            "Venez au -3, j'ai trouvé un truc près du camion.",
            "Je suis coincé en bas, aidez-moi !",
            "C'est bon, la voie est libre, descendez.",
            "J'ai la clé d'un coffre, retrouvez-moi au -3.",
            "Y a quelqu'un dans une voiture... venez voir.",
        };

        static readonly string[] SoloLines =
        {
            "Descendez au niveau -3. Le camion vous attend.",
            "Vos prédécesseurs sont en bas. Allez les saluer.",
            "Ne remontez pas tout de suite. Il reste du travail au -3.",
        };

        NavMeshAgent _agent;
        NaturalMover _mover;
        LevelLayout _layout;
        PlayerNetwork _target;
        float _sight, _lastSeen, _timer, _release = -1f, _talkie, _talking, _talkBlend;
        int _patrol;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            _breath = ProceduralAudio.MonsterLoop(transform, "Equipier_Souffle", 1.5f, 10f);
            if (_breath != null) _breath.transform.localPosition = Vector3.up * 1.6f;
            State.OnValueChanged += OnStateSound;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            _agent.Warp(transform.position);
            _talkie = Random.Range(fakeTalkieInterval.x * 0.6f, fakeTalkieInterval.y * 0.6f);
            NextPatrol();
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer || State.Value is CrewmateState.OuvreCamion) return;
            State.Value = CrewmateState.Etourdi;
            _timer = weapon == ItemType.Epee ? 4f : 2.5f;
            _agent.isStopped = true;
            _target = null;
        }

        void Go(CrewmateState state, Vector3 destination, float speed)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        bool Arrived => !_agent.pathPending && _agent.remainingDistance < 0.6f;

        void NextPatrol()
        {
            var points = _layout.parkingPatrolPoints;
            if (points == null || points.Length == 0) return;
            _patrol = Random.Range(0, points.Length);
            Go(CrewmateState.Rode, points[_patrol].position, walkSpeed);
        }

        bool IsIsolated(PlayerNetwork player) =>
            !PlayerNetwork.All.Values.Any(o => o != player && !o.IsDead && (o.transform.position - player.transform.position).sqrMagnitude < isolationDistance * isolationDistance);

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer || !_agent.enabled || !_agent.isOnNavMesh || _layout == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;

            UpdateFakeTalkie();

            // Quelqu'un est enfermé dans le camion : au bout d'un moment, il revient ouvrir.
            if (gm.LaundryLocked.Value && _release < 0f) _release = releaseDelay;
            if (!gm.LaundryLocked.Value && State.Value != CrewmateState.OuvreCamion) _release = -1f;
            if (_release > 0f)
            {
                _release -= Time.deltaTime;
                if (_release <= 0f && _layout.laundryDoorPoint != null && State.Value is CrewmateState.Rode or CrewmateState.Escorte)
                    Go(CrewmateState.VersCamion, _layout.laundryDoorPoint.position, walkSpeed * 1.3f);
                else if (_release <= 0f) _release = 3f; // occupé : il réessaie un peu plus tard
            }

            switch (State.Value)
            {
                case CrewmateState.Rode:
                    LookForPrey();
                    if (Arrived) NextPatrol();
                    break;
                case CrewmateState.Poursuite:
                    Chase(gm);
                    break;
                case CrewmateState.Escorte:
                    if (Arrived) NextPatrol();
                    break;
                case CrewmateState.VersCamion:
                    if (!Arrived) break;
                    gm.MaidOpensLaundry(true);
                    State.Value = CrewmateState.OuvreCamion;
                    _timer = doorOpenTime;
                    // Il va fouiller la cabine, dos aux portes : le prisonnier peut filer.
                    if (_layout.laundryDropPoint != null) Go(CrewmateState.OuvreCamion, _layout.laundryDropPoint.position, walkSpeed);
                    break;
                case CrewmateState.OuvreCamion:
                    if (Arrived && _layout.laundryDropPoint != null)
                    {
                        _agent.isStopped = true;
                        _mover.Face = _layout.laundryDropPoint.rotation;
                    }
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    gm.MaidOpensLaundry(false);
                    _release = gm.LaundryLocked.Value ? releaseDelay : -1f;
                    NextPatrol();
                    break;
                case CrewmateState.Etourdi:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) NextPatrol();
                    break;
            }
        }

        void LookForPrey()
        {
            _sight -= Time.deltaTime;
            if (_sight > 0f) return;
            _sight = 0.25f;
            var layout = _layout;
            var seen = Vision.Closest(transform.position + Vector3.up * 1.65f, transform.forward, sightRange, sightAngle);
            if (seen == null || !IsIsolated(seen) || layout.laundryBounds.Contains(seen.transform.position)) return;
            _target = seen;
            _lastSeen = Time.time;
            Go(CrewmateState.Poursuite, seen.transform.position, chaseSpeed);
        }

        void Chase(GameManager gm)
        {
            if (_target == null || _target.IsDead || _target.IsHidden || !IsIsolated(_target) || Time.time - _lastSeen > loseSightTime)
            {
                // Un coéquipier arrive, ou il l'a perdu : il retourne se fondre dans le noir.
                _target = null;
                NextPatrol();
                return;
            }
            if (Vision.CanSee(transform.position + Vector3.up * 1.65f, transform.forward, _target, sightRange, 100f)) _lastSeen = Time.time;
            _agent.speed = chaseSpeed * _mover.Pace;
            _agent.SetDestination(_target.transform.position);
            var flat = _target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > catchDistance) return;
            gm.CaptureInLaundry(_target);
            GrabRpc();
            _target = null;
            _release = releaseDelay;
            if (_layout.laundryDoorPoint != null) Go(CrewmateState.Escorte, _layout.laundryDoorPoint.position, walkSpeed);
            else NextPatrol();
        }

        /// <summary>De temps en temps, un faux message au talkie pour attirer un joueur au -3.</summary>
        void UpdateFakeTalkie()
        {
            _talkie -= Time.deltaTime;
            if (_talkie > 0f) return;
            _talkie = Random.Range(fakeTalkieInterval.x, fakeTalkieInterval.y);
            var alive = PlayerNetwork.All.Values.Where(p => !p.IsDead).ToList();
            if (alive.Count == 0) return;
            var victim = alive[Random.Range(0, alive.Count)];
            var others = alive.Where(p => p != victim).ToList();
            if (others.Count > 0)
            {
                var fake = others[Random.Range(0, others.Count)];
                victim.NotifyRpc($"Talkie, {fake.DisplayName} : « {TeamLines[Random.Range(0, TeamLines.Length)]} »");
            }
            else victim.NotifyRpc($"Talkie, une voix grave : « {SoloLines[Random.Range(0, SoloLines.Length)]} »");
            WhisperRpc(victim.OwnerClientId, others.Count > 0 ? Random.Range(0.92f, 1.12f) : 0.82f);
        }

        [Rpc(SendTo.Everyone)]
        void WhisperRpc(ulong victimId, float pitch)
        {
            // On l'entend parfois murmurer dans son talkie, tout près.
            _talking = 3.5f; // la main au talkie, tête penchée vers lui, le temps du faux message
            // La victime entend la fausse voix dans son talkie (dans l'oreille) ; les autres, un murmure près de lui.
            bool isVictim = NetworkManager != null && NetworkManager.LocalClientId == victimId;
            if (isVictim && ProceduralAudio.PlayMonster2D("Equipier_Talkie", 0.75f, pitch)) return;
            if (ProceduralAudio.PlayMonster("Equipier_Talkie", transform.position + Vector3.up * 1.5f, 0.45f, 1.5f, 9f)) return;
            if (voice == null) return;
            voice.pitch = Random.Range(0.85f, 1f);
            voice.PlayOneShot(ProceduralAudio.Heartbeat(), 0.35f);
        }

        [Rpc(SendTo.Everyone)]
        void GrabRpc()
        {
            if (figure != null) figure.Strike();
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.9f);
            ProceduralAudio.PlayMonster("Equipier_Attrape", transform.position + Vector3.up * 1.4f, 1f, 2f, 20f);
            // Les portes du camion claquent sur le prisonnier (on l'entend de l'intérieur).
            var truck = LevelLayout.Instance != null && LevelLayout.Instance.laundryDoorPoint != null ? LevelLayout.Instance.laundryDoorPoint.position : transform.position;
            ProceduralAudio.PlayMonster("Equipier_Camion", truck + Vector3.up, 1f, 3f, 30f);
        }

        // Signature sonore (pack de Claude Design du 14/12) : souffle dans le masque, bottes, talkie, capture, renoncement.
        AudioSource _breath;

        public override void OnNetworkDespawn() => State.OnValueChanged -= OnStateSound;

        void OnStateSound(CrewmateState previous, CrewmateState current)
        {
            // Un coéquipier arrive (ou il a perdu sa proie) : grognement étouffé, pas qui s'éloignent.
            if (previous == CrewmateState.Poursuite && current == CrewmateState.Rode)
                ProceduralAudio.PlayMonster("Equipier_Renonce", transform.position + Vector3.up * 1.5f, 0.9f, 2f, 18f);
        }

        void UpdateBody()
        {
            if (_breath != null)
            {
                float target = State.Value == CrewmateState.Poursuite ? 1f : State.Value == CrewmateState.Etourdi ? 0.3f : 0.65f;
                _breath.volume = Mathf.MoveTowards(_breath.volume, target, Time.deltaTime);
                _breath.pitch = State.Value == CrewmateState.Poursuite ? 1.12f : 1f;
            }
            if (figure == null) return;
            var state = State.Value;
            _talking -= Time.deltaTime;
            bool talking = _talking > 0f || state == CrewmateState.OuvreCamion;
            _talkBlend = Mathf.MoveTowards(_talkBlend, talking ? 1f : 0f, Time.deltaTime * 3f);
            // Tête toujours un peu penchée : c'est ce détail qui fait « faux » de loin ; plus encore au talkie.
            figure.headRoll = Mathf.Lerp(-9f, -22f, _talkBlend);
            figure.headPitch = Mathf.Lerp(6f, 14f, _talkBlend);
            figure.Drive(figure.Speed > 0.15f ? RigPose.Marche : RigPose.Debout, (int)state);
            if (figure.animator == null && figure.rig != null) figure.rig.HandToShoulder(_talkBlend);
            // Quand il te court après, il tend les bras ; étourdi, il se tient la tête.
            figure.Gesture(state == CrewmateState.Poursuite ? 0.85f : 0f, state == CrewmateState.Etourdi ? 1f : 0f);
            if (steps == null || !figure.StepNow(0.55f, 0.32f)) return;
            var boot = ProceduralAudio.MonsterClip("Equipier_Pas");
            steps.pitch = Random.Range(0.92f, 1.05f);
            if (boot != null) { steps.PlayOneShot(boot, 0.7f); return; }
            var clips = ProceduralAudio.RunSteps();
            steps.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.4f);
        }
    }
}
