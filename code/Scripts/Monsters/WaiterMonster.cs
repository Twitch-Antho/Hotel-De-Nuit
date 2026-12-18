using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum WaiterState : byte { APasse, VersTable, Sert, Retour }

    /// <summary>
    /// Serveur (Level 4) : une grande créature en gilet, plateau à la main. Elle va et vient entre la passe
    /// des cuisines et les clients attablés à la salle des repas. Totalement inoffensive : elle ne voit pas les joueurs.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class WaiterMonster : NetworkBehaviour
    {
        public float walkSpeed = 1.5f;
        [Tooltip("Le plateau et sa cloche (portés à l'aller, vides au retour).")]
        public GameObject dish;
        public PosedRig rig;
        [Tooltip("La cloche : il la soulève de la main droite au moment de servir.")]
        public Transform bell;

        public readonly NetworkVariable<WaiterState> State = new(WaiterState.APasse);

        NavMeshAgent _agent;
        LevelLayout _layout;
        HumanNPC _client;
        float _timer;

        NaturalMover _mover;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
            if (_mover == null) _mover = gameObject.AddComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            _agent.Warp(transform.position);
            _timer = Random.Range(1f, 4f);
        }

        bool Arrived => !_agent.pathPending && _agent.remainingDistance < 0.6f;

        void Update()
        {
            UpdateBody();
            if (!IsServer || !_agent.enabled || _layout == null || _layout.waiterPass == null) return;

            switch (State.Value)
            {
                case WaiterState.APasse:
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    _client = PickClient();
                    if (_client == null) { _timer = 2f; break; }
                    var seat = _layout.diningSeats[_client.Seat.Value];
                    Go(WaiterState.VersTable, seat.position + seat.right * 0.7f);
                    break;
                case WaiterState.VersTable:
                    if (_client == null || !_client.IsEating) { Go(WaiterState.Retour, _layout.waiterPass.position); break; }
                    if (Arrived)
                    {
                        State.Value = WaiterState.Sert;
                        _agent.isStopped = true;
                        _timer = 2.5f;
                        var toClient = _client.transform.position - transform.position;
                        toClient.y = 0f;
                        if (toClient.sqrMagnitude > 0.01f) _mover.Face = Quaternion.LookRotation(toClient);
                    }
                    break;
                case WaiterState.Sert:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) Go(WaiterState.Retour, _layout.waiterPass.position);
                    break;
                case WaiterState.Retour:
                    if (Arrived)
                    {
                        State.Value = WaiterState.APasse;
                        _agent.isStopped = true;
                        _timer = Random.Range(3f, 6f);
                        _mover.Face = _layout.waiterPass.rotation;
                    }
                    break;
            }
        }

        WaiterState _shown = (WaiterState)255;
        float _startledAt = -20f, _nextTray;
        Transform _bellHome;
        Vector3 _bellPlace;

        /// <summary>Tous les clients : il trottine, attend d'un pied sur l'autre, sert (2,5 s), sursaute si on lui fonce dessus.</summary>
        void UpdateBody()
        {
            var state = State.Value;
            if (rig == null) { if (dish != null) dish.SetActive(state is WaiterState.APasse or WaiterState.VersTable); return; }
            if (state != _shown)
            {
                _shown = state;
                if (state == WaiterState.Sert)
                {
                    rig.Play("Sert");
                    // L'assiette touche la table à 0,7 s, la cloche tinte à 1,55 s : comme dans l'animation.
                    World.ProceduralAudio.PlayMonster("Serveur_Sert", transform.position + Vector3.up, 0.8f, 1.5f, 14f);
                }
            }
            var me = PlayerNetwork.Local;
            if (state == WaiterState.APasse && me != null && !me.IsDead && rig.Gesture == null && Time.time > _startledAt + 15f
                && (me.transform.position - transform.position).sqrMagnitude < 1.7f * 1.7f)
            {
                _startledAt = Time.time;
                rig.Play("Surpris");
            }
            rig.Drive("Marche", "Attente");
            if (rig.StepNow()) World.ProceduralAudio.PlayMonster("Serveur_Pas", transform.position, 0.45f, 1.2f, 12f);
            if (rig.Speed > 0.3f && Time.time > _nextTray)
            {
                _nextTray = Time.time + Random.Range(2.5f, 5f);
                World.ProceduralAudio.PlayMonster("Serveur_Plateau", transform.position + Vector3.up * 1.2f, 0.4f, 1.2f, 12f);
            }
            bool serving = rig.Gesture == "Sert";
            // L'assiette quitte le plateau quand elle touche la table (0,7 s).
            if (dish != null) dish.SetActive(serving ? rig.GestureTime < rig.Impact("Sert") : state is WaiterState.APasse or WaiterState.VersTable);
            if (bell == null) return;
            if (_bellHome == null) { _bellHome = bell.parent; _bellPlace = bell.localPosition; }
            // De 1,15 à 2,3 s, la cloche est dans sa main droite.
            bool held = serving && rig.GestureTime > 1.15f && rig.GestureTime < 2.3f;
            var parent = held ? rig.rig.elbowR : _bellHome;
            if (bell.parent != parent) bell.SetParent(parent, true);
            if (!held) bell.SetLocalPositionAndRotation(Vector3.Lerp(bell.localPosition, _bellPlace, 12f * Time.deltaTime), Quaternion.Slerp(bell.localRotation, Quaternion.identity, 12f * Time.deltaTime));
            else bell.localPosition = Vector3.Lerp(bell.localPosition, new Vector3(0f, -0.42f, 0f), 12f * Time.deltaTime);
        }

        void Go(WaiterState state, Vector3 destination)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = walkSpeed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        /// <summary>Un client attablé, au hasard.</summary>
        static HumanNPC PickClient()
        {
            int count = 0;
            foreach (var h in HumanNPC.All) if (h != null && h.IsEating) count++;
            if (count == 0) return null;
            int pick = Random.Range(0, count);
            foreach (var h in HumanNPC.All)
            {
                if (h == null || !h.IsEating) continue;
                if (pick-- == 0) return h;
            }
            return null;
        }
    }
}
