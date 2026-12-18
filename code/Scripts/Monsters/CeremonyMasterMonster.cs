using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum CeremonyState : byte { Annonce, Reverence, Cri, Course, Attaque, Cherche, Etourdi, Chute, Cage }

    /// <summary>
    /// Le Maître de Cérémonie (fantôme) : l'animateur de la soirée du 13 novembre 1957, devenu une vieille projection
    /// de film. Son visage est la lampe d'un projecteur, et le faisceau qui en sort est sa vue.
    /// - Annonce : il présente le spectacle depuis son point de scène, en balayant la salle de son faisceau.
    ///   Si personne ne le regarde depuis un moment, il « saute » vers un autre point de scène.
    /// - Un joueur pris dans le faisceau (35°, 15 m) : Révérence (2 s, silence, le faisceau éclaire ses pieds :
    ///   c'est l'avertissement), puis Cri (1,2 s : le chapeau s'envole, les lampes grésillent), puis Course.
    /// - Course : il fonce sur le joueur repéré, avec de temps en temps un « saut d'image » de 2 à 3 m vers l'avant.
    ///   Au contact : Attaque (0,8 s, flash blanc pour le joueur touché).
    /// - Il perd le joueur (caché, hors de vue plusieurs secondes) : Cherche, il remet son chapeau, reprend l'Annonce.
    /// - Frappé : la pellicule brûle sur son corps, il recule d'un saut d'image et reste étourdi.
    /// Toute la mise en scène (poses, chapeau, faisceau, double image, particules, sons) est dans CeremonyMasterFigure.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class CeremonyMasterMonster : NetworkBehaviour, IHittable
    {
        [Header("Faisceau (sa vue)")]
        public float beamRange = 15f;
        [Tooltip("Ouverture totale du cône (degrés).")]
        public float beamAngle = 35f;
        [Tooltip("Inclinaison du faisceau vers le bas pendant l'Annonce (degrés).")]
        public float beamPitch = 10f;
        [Tooltip("Hauteur de son visage (m).")]
        public float faceHeight = 1.72f;

        [Header("Poursuite")]
        public float chaseSpeed = 4.7f;
        public float attackDistance = 1.7f;
        public int damage = 50;
        [Tooltip("Sans voir le joueur pendant ce temps, il le perd.")]
        public float loseDelay = 4f;
        [Tooltip("Au moins ce temps entre deux sauts d'image pendant la course (s).")]
        public float jumpCooldown = 3f;

        [Header("Scène")]
        [Tooltip("Points où il fait son annonce (vide = il reste où il est apparu).")]
        public Transform[] stagePoints;
        [Tooltip("Sans être regardé pendant ce temps, il saute vers un autre point de scène (s).")]
        public float stageHop = 18f;

        public CeremonyMasterFigure figure;

        public readonly NetworkVariable<CeremonyState> State = new(CeremonyState.Annonce);
        public readonly NetworkVariable<ulong> TargetId = new(ulong.MaxValue);

        public const float BowTime = 2f, ScreamTime = 1.2f, AttackTime = 0.8f, AttackHitAt = 0.45f, SearchTime = 3.5f;

        NavMeshAgent _agent;
        NaturalMover _mover;
        float _timer, _think, _lostFor, _lastJump = -10f, _unseen, _homeYaw, _sweep, _since;
        bool _attackDone;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _agent.enabled = true;
            _agent.Warp(transform.position);
            _homeYaw = transform.eulerAngles.y;
            Enter(CeremonyState.Annonce, 0f);
        }

        PlayerNetwork Target => PlayerNetwork.All.TryGetValue(TargetId.Value, out var p) ? p : null;

        Vector3 FacePos => transform.position + Vector3.up * faceHeight + transform.forward * 0.12f;

        /// <summary>La direction du faisceau, côté serveur (la même que la lumière affichée par CeremonyMasterFigure).</summary>
        Vector3 BeamDirection => Quaternion.AngleAxis(beamPitch, transform.right) * transform.forward;

        // ------------------------------------------------------------------
        // Serveur
        // ------------------------------------------------------------------

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            if (_captured) return; // en cage : les coups ne font plus rien
            if (State.Value == CeremonyState.Chute)
            {
                HitRpc(transform.position); // déjà par terre : il brûle, mais le frapper ne le relève pas
                return;
            }
            // Il recule d'un saut d'image, à l'opposé de celui qui l'a frappé.
            var away = -transform.forward;
            if (PlayerNetwork.All.TryGetValue(attackerClientId, out var attacker))
            {
                away = transform.position - attacker.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            }
            var from = transform.position;
            var to = JumpPoint(away.normalized, 1.6f);
            _agent.Warp(to);
            Enter(CeremonyState.Etourdi, weapon == ItemType.Epee ? 3f : 1.5f);
            HitRpc(from);
        }

        void Enter(CeremonyState state, float duration)
        {
            State.Value = state;
            _timer = duration;
            _attackDone = false;
            _since = 0f;
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            bool moving = state == CeremonyState.Course;
            _agent.isStopped = !moving;
            _agent.updateRotation = moving;
            if (!moving) _agent.velocity = Vector3.zero;
            if (moving) _agent.speed = chaseSpeed * _mover.Pace;
        }

        // ------------------------------------------------------------------
        // Level 10 : le piège (appelés par GameManager.Theatre)
        // ------------------------------------------------------------------

        bool _captured;
        public bool IsCaptured => _captured;

        /// <summary>La poursuite s'allume : il y court faire son annonce (seulement s'il ne chasse personne).</summary>
        public void CallToStage(Transform point)
        {
            if (!IsServer || _captured || point == null) return;
            if (State.Value != CeremonyState.Annonce && State.Value != CeremonyState.Cherche) return;
            if (!NavMesh.SamplePosition(point.position, out var hit, 1.5f, NavMesh.AllAreas)) return;
            var from = transform.position;
            _agent.Warp(hit.position);
            transform.rotation = point.rotation;
            _homeYaw = point.eulerAngles.y;
            _sweep = 0f;
            _unseen = 0f;
            TargetId.Value = ulong.MaxValue;
            Enter(CeremonyState.Annonce, 0f);
            JumpRpc(from);
        }

        /// <summary>La ficelle, les bananes : vol plané de 2,2 m vers le milieu du piège, puis il reste sur le dos un moment.</summary>
        public void Trip(float duration)
        {
            if (!IsServer || _captured) return;
            var layout = LevelLayout.Instance;
            if (layout != null && layout.trapCenter != null && Flat(layout.trapCenter.position - transform.position).magnitude > 0.4f) TurnTo(layout.trapCenter.position);
            Enter(CeremonyState.Chute, Mathf.Max(duration, CeremonyMasterFigure.FallTime + 1f));
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        /// <summary>Pendant la chute, le corps avance exactement comme dans la fiche d'animation.</summary>
        void SlideFall()
        {
            float from = CeremonyMasterFigure.FallDistance(_since);
            _since += Time.deltaTime;
            float step = CeremonyMasterFigure.FallDistance(_since) - from;
            if (step > 0f) _agent.Move(transform.forward * step);
        }

        /// <summary>Le public est au sud de la scène : dans la cage, il fait face à la salle, tout contre les barreaux.</summary>
        public static readonly Vector3 Audience = Vector3.back;

        /// <summary>La cage lui tombe dessus : il ne sortira plus (poses « Pris » puis « CageBoucle »).</summary>
        public void Capture(Vector3 at)
        {
            if (!IsServer) return;
            _captured = true;
            if (_agent.enabled && _agent.isOnNavMesh) _agent.Warp(at + Audience * 0.6f);
            transform.rotation = Quaternion.LookRotation(Audience);
            TargetId.Value = ulong.MaxValue;
            Enter(CeremonyState.Cage, float.MaxValue);
        }

        void Update()
        {
            if (figure != null && IsSpawned) figure.Drive(State.Value, TargetFeet());
            if (!IsServer || !IsSpawned || !_agent.enabled || !_agent.isOnNavMesh) return;
            if (_captured) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;
            _timer -= Time.deltaTime;
            var target = Target;

            switch (State.Value)
            {
                case CeremonyState.Annonce:
                    // Il balaie la salle de son faisceau, lentement, en parlant au public.
                    _sweep += Time.deltaTime;
                    transform.rotation = Quaternion.Euler(0f, _homeYaw + Mathf.Sin(_sweep * 0.35f) * 55f, 0f);
                    _think -= Time.deltaTime;
                    if (_think <= 0f)
                    {
                        _think = 0.15f;
                        var spotted = FindInBeam();
                        if (spotted != null)
                        {
                            TargetId.Value = spotted.OwnerClientId;
                            TurnTo(spotted.transform.position);
                            Enter(CeremonyState.Reverence, BowTime);
                            return;
                        }
                    }
                    _unseen = Watched() ? 0f : _unseen + Time.deltaTime;
                    if (_unseen > stageHop) HopStage();
                    break;

                case CeremonyState.Reverence:
                    if (target != null) TurnTo(target.transform.position);
                    if (_timer <= 0f) Enter(CeremonyState.Cri, ScreamTime);
                    break;

                case CeremonyState.Cri:
                    if (_timer <= 0f) { _lostFor = 0f; Enter(CeremonyState.Course, 0f); }
                    break;

                case CeremonyState.Course:
                    Chase(target);
                    break;

                case CeremonyState.Attaque:
                    if (target != null) TurnTo(target.transform.position);
                    if (!_attackDone && _timer <= AttackTime - AttackHitAt)
                    {
                        _attackDone = true;
                        if (target != null && !target.IsDead && !target.IsHidden && FlatDistance(target) < attackDistance + 0.6f)
                        {
                            target.TakeDamage(damage, "le Maître de Cérémonie", transform.position);
                            FlashRpc(target.OwnerClientId);
                        }
                    }
                    if (_timer <= 0f)
                    {
                        if (target != null && !target.IsDead && !target.IsHidden) Enter(CeremonyState.Course, 0f);
                        else Enter(CeremonyState.Cherche, SearchTime);
                    }
                    break;

                case CeremonyState.Cherche:
                    // Il tourne la tête de tous côtés ; un joueur dans le faisceau relance tout.
                    var again = FindInBeam();
                    if (again != null)
                    {
                        TargetId.Value = again.OwnerClientId;
                        TurnTo(again.transform.position);
                        Enter(CeremonyState.Cri, ScreamTime);
                        return;
                    }
                    if (_timer <= 0f)
                    {
                        TargetId.Value = ulong.MaxValue;
                        _homeYaw = transform.eulerAngles.y;
                        _sweep = 0f;
                        Enter(CeremonyState.Annonce, 0f);
                    }
                    break;

                case CeremonyState.Chute:
                case CeremonyState.Etourdi:
                    if (State.Value == CeremonyState.Chute) SlideFall();
                    if (_timer <= 0f)
                    {
                        if (target != null && !target.IsDead && !target.IsHidden) { _lostFor = 0f; Enter(CeremonyState.Course, 0f); }
                        else Enter(CeremonyState.Cherche, SearchTime);
                    }
                    break;
            }
        }

        void Chase(PlayerNetwork target)
        {
            if (target == null || target.IsDead || target.IsHidden) { Enter(CeremonyState.Cherche, SearchTime); return; }
            _lostFor = CanSee(target) ? 0f : _lostFor + Time.deltaTime;
            if (_lostFor > loseDelay) { Enter(CeremonyState.Cherche, SearchTime); return; }

            _think -= Time.deltaTime;
            if (_think <= 0f)
            {
                _think = 0.2f;
                _agent.isStopped = false;
                _agent.speed = chaseSpeed * _mover.Pace;
                _agent.SetDestination(target.transform.position);
            }

            float d = FlatDistance(target);
            if (d < attackDistance)
            {
                TurnTo(target.transform.position);
                Enter(CeremonyState.Attaque, AttackTime);
                return;
            }

            // Saut d'image : 2 à 3 m d'un coup vers l'avant (jamais plus d'une fois toutes les 3 s).
            if (d > 5f && Time.time - _lastJump > jumpCooldown && Random.value < Time.deltaTime * 0.9f)
            {
                var dir = target.transform.position - transform.position;
                dir.y = 0f;
                var from = transform.position;
                var to = JumpPoint(dir.normalized, Random.Range(2f, 3f));
                if ((to - from).sqrMagnitude > 1f)
                {
                    _lastJump = Time.time;
                    _agent.Warp(to);
                    _agent.SetDestination(target.transform.position);
                    JumpRpc(from);
                }
            }
        }

        /// <summary>Le point le plus loin possible dans « dir », sans traverser de mur (NavMesh).</summary>
        Vector3 JumpPoint(Vector3 dir, float distance)
        {
            var wanted = transform.position + dir * distance;
            if (NavMesh.Raycast(transform.position, wanted, out var hit, NavMesh.AllAreas))
                return Vector3.MoveTowards(hit.position, transform.position, 0.3f);
            return NavMesh.SamplePosition(wanted, out var sample, 1f, NavMesh.AllAreas) ? sample.position : transform.position;
        }

        void HopStage()
        {
            _unseen = 0f;
            if (stagePoints == null || stagePoints.Length < 2) return;
            var point = stagePoints[Random.Range(0, stagePoints.Length)];
            if (point == null || (point.position - transform.position).sqrMagnitude < 1f) return;
            if (!NavMesh.SamplePosition(point.position, out var hit, 1.5f, NavMesh.AllAreas)) return;
            var from = transform.position;
            _agent.Warp(hit.position);
            transform.rotation = point.rotation;
            _homeYaw = point.eulerAngles.y;
            JumpRpc(from);
        }

        void TurnTo(Vector3 point)
        {
            var flat = point - transform.position;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
        }

        float FlatDistance(PlayerNetwork p)
        {
            var d = p.transform.position - transform.position;
            if (Mathf.Abs(d.y) > 1.8f) return 99f;
            d.y = 0f;
            return d.magnitude;
        }

        /// <summary>Le joueur le plus proche dans le cône du faisceau (poitrine ou tête), sans mur entre eux.</summary>
        PlayerNetwork FindInBeam()
        {
            PlayerNetwork best = null;
            float bestD = float.MaxValue;
            var eye = FacePos;
            var dir = BeamDirection;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.IsHidden) continue;
                foreach (var point in new[] { p.transform.position + Vector3.up * 1.1f, p.cameraRoot != null ? p.cameraRoot.position : p.transform.position + Vector3.up * 1.6f })
                {
                    var to = point - eye;
                    float d = to.magnitude;
                    if (d > beamRange || d >= bestD) continue;
                    if (Vector3.Angle(dir, to) > beamAngle * 0.5f) continue;
                    if (Blocked(eye, point, p)) continue;
                    best = p;
                    bestD = d;
                }
            }
            return best;
        }

        bool CanSee(PlayerNetwork p)
        {
            var point = p.transform.position + Vector3.up * 1.2f;
            return (point - FacePos).magnitude < 30f && !Blocked(FacePos, point, p);
        }

        bool Blocked(Vector3 from, Vector3 to, PlayerNetwork p)
        {
            var d = to - from;
            return Physics.Raycast(from, d.normalized, out var hit, d.magnitude, ~0, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(p.transform);
        }

        /// <summary>Un joueur le regarde (à moins de 25 m, sans mur entre eux).</summary>
        bool Watched()
        {
            var chest = transform.position + Vector3.up * 1.4f;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.cameraRoot == null) continue;
                var to = chest - p.cameraRoot.position;
                if (to.magnitude < 8f) return true;
                if (to.magnitude > 25f || Vector3.Angle(p.cameraRoot.forward, to) > 50f) continue;
                if (!Physics.Raycast(p.cameraRoot.position, to.normalized, out var hit, to.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    || hit.collider.transform.IsChildOf(transform)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------
        // Tous les clients
        // ------------------------------------------------------------------

        /// <summary>Les pieds du joueur visé (pour le faisceau pendant la Révérence), sinon null.</summary>
        Vector3? TargetFeet()
        {
            var t = Target;
            return t != null ? t.transform.position : null;
        }

        [Rpc(SendTo.Everyone)]
        void JumpRpc(Vector3 from)
        {
            if (figure != null) figure.FrameJump(from);
        }

        [Rpc(SendTo.Everyone)]
        void HitRpc(Vector3 from)
        {
            if (figure == null) return;
            figure.FrameJump(from);
            figure.Burn();
        }

        [Rpc(SendTo.Everyone)]
        void FlashRpc(ulong clientId)
        {
            if (NetworkManager != null && NetworkManager.LocalClientId == clientId) PlayerHud.Flash(new Color(1f, 0.97f, 0.88f), 0.5f);
        }
    }
}
