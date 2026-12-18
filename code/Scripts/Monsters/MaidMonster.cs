using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum MaidState : byte { VersChambre, Menage, Poursuite, Escorte, RetourLingerie, DepotLinge, SortieLingerie, Etourdie, Retraite, Cachee }

    /// <summary>
    /// La Femme de Ménage (Level 3) : elle fait les chambres une par une avec sa poubelle
    /// et y ramasse 1 ou 2 objets. Si elle voit un joueur, elle le poursuit ; si elle l'attrape,
    /// elle l'enferme dans la lingerie. Environ 60 s plus tard, elle revient déposer du linge :
    /// la porte reste ouverte quelques secondes (elle tourne le dos) → le prisonnier peut se faufiler.
    /// À plusieurs, un coéquipier peut aussi trouver la clé de la lingerie.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class MaidMonster : NetworkBehaviour, IHittable
    {
        [Header("Ménage")]
        public float walkSpeed = 1.7f;
        public float cleaningTime = 6f;

        [Header("Vision et poursuite")]
        public float sightRange = 10f;
        public float sightAngle = 65f;
        public float chaseSpeed = 3f;
        public float captureDistance = 1.3f;
        public float loseSightTime = 4f;

        [Header("Lingerie")]
        [Tooltip("Elle revient à la lingerie ce nombre de secondes après avoir enfermé quelqu'un.")]
        public float returnDelay = 60f;
        [Tooltip("Temps passé à déposer le linge, dos à la porte ouverte.")]
        public float dropTime = 6f;

        [Header("Coup")]
        public float swordStun = 4f;
        public float batStun = 2f;

        [Header("Sons")]
        public AudioSource cartSource;

        public readonly NetworkVariable<MaidState> State = new(MaidState.VersChambre);
        /// <summary>Cachée dans la lingerie pendant que les statues chassent : invisible et inoffensive.</summary>
        public readonly NetworkVariable<bool> Hidden = new();
        /// <summary>Nombre de coups reçus : une fêlure de plus sur le masque à chaque coup (visuel). Écrit par le serveur.</summary>
        public readonly NetworkVariable<byte> Cracks = new();
        /// <summary>Volume du grincement du chariot (0 quand elle l'a lâché pour courir) : réglé par MaidRig.</summary>
        [System.NonSerialized] public float cartSoundScale = 1f;
        Renderer[] _renderers;
        Collider _collider;

        NavMeshAgent _agent;
        LevelLayout _layout;
        int _room;
        float _timer;
        float _returnTimer = -1f;
        bool _returnPending;
        float _sightTimer;
        float _lastSeen;
        PlayerNetwork _target;
        Vector3 _lastPosition;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _renderers = GetComponentsInChildren<Renderer>(true);
            _collider = GetComponent<Collider>();
        }

        // Signature sonore (pack de Claude Design du 14/12) : berceuse fredonnée, chiffons, chaussons, porte de la lingerie.
        AudioSource _hum;
        float _sfxTimer;

        public override void OnNetworkSpawn()
        {
            _lastPosition = transform.position;
            _hum = ProceduralAudio.MonsterLoop(transform, "Femme_Menage_Fredonne", 2.5f, 35f);
            State.OnValueChanged += OnStateSound;
            if (cartSource != null)
            {
                cartSource.clip = ProceduralAudio.Squeak();
                cartSource.loop = true;
                cartSource.volume = 0f;
                cartSource.Play();
            }
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            var floor = transform.position;
            _agent.enabled = true;
            _agent.Warp(floor);
            _room = Random.Range(0, Mathf.Max(1, _layout.maidRoomPoints.Length));
            GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            // Un coup la sonne, mais elle n'oublie pas de revenir à la lingerie.
            State.Value = MaidState.Etourdie;
            if (Cracks.Value < 255) Cracks.Value++;
            _timer = weapon == ItemType.Epee ? swordStun : batStun;
            _agent.isStopped = true;
        }

        void GoTo(MaidState state, Vector3 destination, float speed)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed;
            _agent.SetDestination(destination);
        }

        bool Arrived => !_agent.pathPending && _agent.remainingDistance < 0.6f;

        /// <summary>Level 8 : elle fait les pièces de l'aile cachée et n'en sort jamais.</summary>
        bool InTerritory(Vector3 p) => _layout.wing == null || _layout.wing.bounds.Contains(p);
        /// <summary>Level 8 : le disque a été pris, elle cherche le voleur (plus vite, sans faire le ménage).</summary>
        bool Searching => _layout.wing != null && GameManager.Instance != null && GameManager.Instance.MineDiskTaken.Value;

        /// <summary>La chambre suivante ; quand elle cherche, celle qui est la plus proche d'un joueur de l'aile.</summary>
        int NextRoom()
        {
            int next = (_room + 1) % _layout.maidRoomPoints.Length;
            if (!Searching || Random.value < 0.35f) return next;
            var thieves = PlayerNetwork.All.Values.Where(p => !p.IsDead && InTerritory(p.transform.position)).ToList();
            if (thieves.Count == 0) return next;
            var thief = thieves[Random.Range(0, thieves.Count)].transform.position;
            return Enumerable.Range(0, _layout.maidRoomPoints.Length)
                .OrderBy(i => (_layout.maidRoomPoints[i].position - thief).sqrMagnitude).First();
        }

        void Update()
        {
            if (!IsSpawned) return;
            ApplyHidden();
            UpdateSound();
            if (!IsServer || !_agent.enabled) return;

            var gm = GameManager.Instance;
            if (UpdateRetreat(gm)) return;
            if (_returnTimer > 0f)
            {
                _returnTimer -= Time.deltaTime;
                if (_returnTimer <= 0f) _returnPending = true;
            }

            // Retour à la lingerie (sauf en pleine poursuite ou déjà en route).
            var state = State.Value;
            bool busyWithLaundry = state is MaidState.Escorte or MaidState.RetourLingerie or MaidState.DepotLinge or MaidState.SortieLingerie;
            if (_returnPending && !busyWithLaundry && state != MaidState.Poursuite)
            {
                _returnPending = false;
                if (!gm.LaundryLocked.Value) return; // déjà libéré par un coéquipier
                GoTo(MaidState.RetourLingerie, _layout.laundryDoorPoint.position, walkSpeed);
                return;
            }

            if (!busyWithLaundry && state != MaidState.Etourdie) LookForPlayers();

            switch (State.Value)
            {
                case MaidState.VersChambre:
                    if (Arrived)
                    {
                        State.Value = MaidState.Menage;
                        _timer = Searching ? 1.5f : cleaningTime;
                        _agent.isStopped = true;
                    }
                    break;

                case MaidState.Menage:
                    _timer -= Time.deltaTime;
                    transform.Rotate(0f, 40f * Time.deltaTime, 0f); // elle balaie la chambre du regard
                    if (_timer <= 0f)
                    {
                        CleanRoom(_room);
                        _room = NextRoom();
                        GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, Searching ? walkSpeed * 1.4f : walkSpeed);
                    }
                    break;

                case MaidState.Poursuite:
                    Chase();
                    break;

                case MaidState.Escorte:
                    if (Arrived) GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
                    break;

                case MaidState.RetourLingerie:
                    if (Arrived)
                    {
                        gm.MaidOpensLaundry(true);
                        GoTo(MaidState.DepotLinge, _layout.laundryDropPoint.position, walkSpeed);
                        _timer = dropTime;
                    }
                    break;

                case MaidState.DepotLinge:
                    if (Arrived)
                    {
                        // Dos à la porte : c'est le moment de se faufiler dehors.
                        _agent.isStopped = true;
                        transform.rotation = _layout.laundryDropPoint.rotation;
                        _timer -= Time.deltaTime;
                        if (_timer <= 0f) GoTo(MaidState.SortieLingerie, _layout.laundryDoorPoint.position, walkSpeed);
                    }
                    break;

                case MaidState.SortieLingerie:
                    if (Arrived)
                    {
                        gm.MaidOpensLaundry(false);
                        if (gm.LaundryLocked.Value) _returnTimer = returnDelay; // quelqu'un est resté dedans
                        GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
                    }
                    break;

                case MaidState.Etourdie:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
                    break;
            }
        }

        /// <summary>
        /// Quand les statues chassent (à partir du 4e bout de carte), elle file dans sa lingerie et disparaît,
        /// pour que l'étage ne devienne pas impossible. Elle ressort quand toutes les statues ont regagné leur socle.
        /// Renvoie vrai tant qu'elle est en retraite (le reste de son comportement est suspendu).
        /// </summary>
        bool UpdateRetreat(GameManager gm)
        {
            bool knightsHunting = gm != null && gm.KnightsAwake.Value && KnightMonster.AnyHunting();
            var state = State.Value;
            if (knightsHunting)
            {
                if (state != MaidState.Retraite && state != MaidState.Cachee)
                {
                    _target = null;
                    GoTo(MaidState.Retraite, _layout.laundryDoorPoint.position, chaseSpeed);
                }
                else if (state == MaidState.Retraite && Arrived)
                {
                    // Elle entre dans la lingerie... et n'est plus là.
                    State.Value = MaidState.Cachee;
                    Hidden.Value = true;
                    _agent.Warp(_layout.laundryDropPoint.position);
                    _agent.isStopped = true;
                }
                return true;
            }
            if (state != MaidState.Retraite && state != MaidState.Cachee) return false;

            // Les statues dorment de nouveau : elle ressort de la lingerie et reprend sa tournée.
            if (state == MaidState.Cachee) _agent.Warp(_layout.laundryDoorPoint.position);
            Hidden.Value = false;
            GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
            return true;
        }

        void ApplyHidden()
        {
            bool visible = !Hidden.Value;
            if (_renderers != null)
                foreach (var r in _renderers) if (r != null && r.enabled != visible) r.enabled = visible;
            if (_collider != null) _collider.enabled = visible;
            if (cartSource != null) cartSource.mute = !visible;
        }

        void LookForPlayers()
        {
            _sightTimer -= Time.deltaTime;
            if (_sightTimer > 0f) return;
            _sightTimer = 0.25f;
            var seen = PlayerNetwork.All.Values
                .Where(p => !p.IsDead && !p.IsHidden && InTerritory(p.transform.position) && !_layout.laundryBounds.Contains(p.transform.position) && CanSee(p))
                .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                .FirstOrDefault();
            if (seen == null) return;
            _target = seen;
            _lastSeen = Time.time;
            if (State.Value != MaidState.Poursuite) GoTo(MaidState.Poursuite, seen.transform.position, chaseSpeed);
        }

        void Chase()
        {
            if (_target == null || _target.IsDead || _target.IsHidden || Time.time - _lastSeen > loseSightTime || !InTerritory(_target.transform.position))
            {
                _target = null;
                GoTo(MaidState.VersChambre, _layout.maidRoomPoints[_room].position, walkSpeed);
                return;
            }
            _agent.speed = chaseSpeed;
            _agent.SetDestination(_target.transform.position);
            var flat = _target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > captureDistance) return;

            // Attrapé : elle l'enferme dans la lingerie, puis y va elle-même.
            GameManager.Instance.CaptureInLaundry(_target);
            _target = null;
            _returnTimer = _layout.wing != null ? -1f : returnDelay; // Level 8 : la porte s'ouvre toute seule (GameManager.MineWing)
            GoTo(MaidState.Escorte, _layout.laundryDoorPoint.position, walkSpeed);
        }

        bool CanSee(PlayerNetwork player)
        {
            var eye = transform.position + Vector3.up * 1.55f;
            var toPlayer = player.cameraRoot.position - eye;
            float distance = toPlayer.magnitude;
            if (distance > sightRange || Vector3.Angle(transform.forward, toPlayer) > sightAngle) return false;
            if (Physics.Raycast(eye, toPlayer / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player.transform);
            return true;
        }

        /// <summary>Elle ramasse 1 ou 2 objets qui traînent dans la chambre (ils disparaissent dans sa poubelle).</summary>
        void CleanRoom(int room)
        {
            if (_layout.maidRoomBounds == null || room >= _layout.maidRoomBounds.Length) return;
            var bounds = _layout.maidRoomBounds[room];
            int toTake = Random.Range(1, 3);
            foreach (var loot in FindObjectsByType<LootItem>())
            {
                if (toTake <= 0) break;
                if (!loot.IsSpawned || !bounds.Contains(loot.transform.position)) continue;
                var category = LootCatalog.Get(loot.LootId.Value).category;
                if (category is not (LootCategory.Objet or LootCategory.Materiau or LootCategory.Maudit)) continue;
                loot.NetworkObject.Despawn(true);
                toTake--;
            }
        }

        public override void OnNetworkDespawn() => State.OnValueChanged -= OnStateSound;

        void OnStateSound(MaidState previous, MaidState current)
        {
            var at = transform.position + Vector3.up * 1.3f;
            switch (current)
            {
                case MaidState.Poursuite when previous != MaidState.Poursuite:
                    // La berceuse se coupe net, puis « Ah... ».
                    if (_hum != null) _hum.volume = 0f;
                    ProceduralAudio.PlayMonster("Femme_Menage_Alerte", at, 1f, 3f, 30f);
                    break;
                case MaidState.Escorte when previous == MaidState.Poursuite:
                    // Attrapé : la porte de la lingerie claque, le trousseau, la clé qui tourne (là où est enfermé le joueur).
                    var door = LevelLayout.Instance != null && LevelLayout.Instance.laundryDoorPoint != null ? LevelLayout.Instance.laundryDoorPoint.position : at;
                    ProceduralAudio.PlayMonster("Femme_Menage_Enferme", door + Vector3.up, 1f, 3f, 30f);
                    break;
                case MaidState.VersChambre when previous == MaidState.Menage:
                    ProceduralAudio.PlayMonster("Femme_Menage_Ramasse", at, 0.8f, 2f, 15f);
                    break;
                case MaidState.SortieLingerie:
                    ProceduralAudio.PlayMonster("Femme_Menage_Linge", at, 0.9f, 2f, 20f);
                    break;
            }
        }

        void UpdateMaidVoice()
        {
            var state = State.Value;
            bool humming = !Hidden.Value && state is MaidState.VersChambre or MaidState.Menage or MaidState.Escorte
                or MaidState.RetourLingerie or MaidState.DepotLinge or MaidState.SortieLingerie;
            if (_hum != null) _hum.volume = Mathf.MoveTowards(_hum.volume, humming ? 0.7f : 0f, Time.deltaTime * (humming ? 0.4f : 4f));

            _sfxTimer -= Time.deltaTime;
            if (_sfxTimer > 0f || Hidden.Value) return;
            var at = transform.position + Vector3.up * 1.1f;
            if (state == MaidState.Menage)
            {
                _sfxTimer = Random.Range(2.5f, 4f);
                ProceduralAudio.PlayMonster("Femme_Menage_Nettoie", at, 0.7f, 2f, 16f);
            }
            else if (state == MaidState.Poursuite)
            {
                _sfxTimer = Random.Range(1f, 1.3f);
                ProceduralAudio.PlayMonster("Femme_Menage_Poursuite", at, 0.9f, 2f, 22f);
            }
        }

        void UpdateSound()
        {
            UpdateMaidVoice();
            if (cartSource == null) return;
            float speed = (transform.position - _lastPosition).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;
            cartSource.volume = Mathf.MoveTowards(cartSource.volume, Mathf.Clamp01(speed / 1.5f) * 0.45f * cartSoundScale, Time.deltaTime * 2f);
        }
    }
}
