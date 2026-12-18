using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum HumanState : byte { VersLit, Dort, VersTable, Mange, VersActivite, Activite, Fuite, Alerte }

    /// <summary>
    /// Client de l'hôtel (Level 4), un par chambre. Il vit sa nuit : il dort dans son lit, va manger à la
    /// salle des repas (les serveurs le servent), passe à la salle de réunion ou à la lingerie, puis retourne se coucher.
    /// Inoffensif... mais s'il voit un joueur (éveillé), il hurle et déclenche l'alarme générale : les gardes arrivent.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class HumanNPC : NetworkBehaviour, INoiseListener
    {
        public float walkSpeed = 1.3f;
        public float fleeSpeed = 3.4f;
        [Header("Vue")]
        public float sightRange = 11f;
        public float sightAngle = 65f;
        public float alarmCooldown = 10f;

        [Header("Visuel")]
        [Tooltip("Corps (pivot aux pieds) : couché sur le lit, assis à table, debout sinon.")]
        public Transform body;
        [Tooltip("Drap crème, affiché seulement quand il dort dans son lit.")]
        public GameObject sheet;
        [Tooltip("Squelette articulé (marche, assis, couché, occupé).")]
        public HumanRig rig;
        public AudioSource voice;

        /// <summary>Numéro de la chambre (et du lit) de ce client.</summary>
        public readonly NetworkVariable<int> Home = new(-1);
        public readonly NetworkVariable<HumanState> State = new(HumanState.VersLit);
        /// <summary>Place à table occupée (pour les serveurs), -1 sinon.</summary>
        public readonly NetworkVariable<int> Seat = new(-1);

        public static readonly List<HumanNPC> All = new();
        static readonly HashSet<int> TakenSeats = new();
        static readonly HashSet<int> TakenSpots = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            TakenSeats.Clear();
            TakenSpots.Clear();
        }

        public bool IsEating => State.Value == HumanState.Mange && Seat.Value >= 0;

        NavMeshAgent _agent;
        LevelLayout _layout;
        float _timer, _sightTimer, _lastAlarm = -100f;
        int _spot = -1;
        bool _started;
        Vector3 _lastPosition;
        Renderer[] _shirt, _skin, _hair, _trousers;

        NaturalMover _mover;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
            if (_mover == null) _mover = gameObject.AddComponent<NaturalMover>();
            _mover.turnSmoothing = 0.3f; // un client en peignoir ne pivote pas comme un garde
            _mover.acceleration = 1.8f;
            List<Renderer> shirts = new(), skin = new(), hair = new(), trousers = new();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.StartsWith("Haut")) shirts.Add(r);
                else if (r.name.StartsWith("Peau")) skin.Add(r);
                else if (r.name.StartsWith("Cheveux")) hair.Add(r);
                else if (r.name.StartsWith("Pyjama")) trousers.Add(r);
            }
            _shirt = shirts.ToArray();
            _skin = skin.ToArray();
            _hair = hair.ToArray();
            _trousers = trousers.ToArray();
            if (rig != null && rig.head != null)
            {
                _gaze = gameObject.AddComponent<ResidentGaze>();
                _gaze.head = rig.head;
                _gaze.source = voice;
            }
        }

        public override void OnNetworkSpawn()
        {
            Sleep.OnValueChanged += OnSleepChanged;
            All.Add(this);
            Home.OnValueChanged += (_, _) => ApplyShirtColor();
            ApplyShirtColor();
            _lastPosition = transform.position;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            NoiseSystem.Register(this);
            _agent.Warp(transform.position);
        }

        public override void OnNetworkDespawn()
        {
            Sleep.OnValueChanged -= OnSleepChanged;
            if (IsServer) NoiseSystem.Unregister(this);
            All.Remove(this);
            ReleaseSeat();
            ReleaseSpot();
        }

        /// <summary>
        /// Chaque client est différent (d'après sa chambre) : couleur du peignoir, du pyjama, teint, cheveux, coiffure.
        /// </summary>
        void ApplyShirtColor()
        {
            int h = Home.Value;
            if (h < 0) return;
            Color[] robes =
            {
                new(0.93f, 0.92f, 0.88f), new(0.55f, 0.12f, 0.14f), new(0.2f, 0.28f, 0.45f), new(0.82f, 0.74f, 0.58f),
                new(0.3f, 0.42f, 0.32f), new(0.95f, 0.95f, 0.95f), new(0.45f, 0.3f, 0.4f), new(0.62f, 0.5f, 0.38f),
            };
            // Clients de 1957 (planche des Résidents) : pyjamas bleu passé, peau cireuse, cheveux gris.
            Color[] pyjamas = { new(0.48f, 0.54f, 0.66f), new(0.56f, 0.6f, 0.7f), new(0.42f, 0.48f, 0.6f), new(0.62f, 0.66f, 0.72f) };
            Color[] skins = { new(0.8f, 0.75f, 0.67f), new(0.74f, 0.69f, 0.61f), new(0.84f, 0.79f, 0.71f), new(0.68f, 0.61f, 0.53f), new(0.6f, 0.53f, 0.45f) };
            Color[] hairs = { new(0.55f, 0.55f, 0.54f), new(0.72f, 0.71f, 0.69f), new(0.42f, 0.42f, 0.41f), new(0.86f, 0.85f, 0.83f), new(0.32f, 0.31f, 0.3f), new(0.62f, 0.6f, 0.57f) };
            var block = new MaterialPropertyBlock();
            void Paint(Renderer[] rs, Color c)
            {
                block.Clear();
                block.SetColor("_BaseColor", c);
                foreach (var r in rs) r.SetPropertyBlock(block);
            }
            Paint(_shirt, robes[h % robes.Length]);
            Paint(_trousers, pyjamas[(h * 3) % pyjamas.Length]);
            Paint(_skin, skins[(h * 5 + 1) % skins.Length]);
            Paint(_hair, hairs[(h * 7 + 2) % hairs.Length]);
            // Coiffures : « Coiffure 0/1/2 », une seule visible.
            foreach (var r in _hair)
                if (r.name.Contains("Coiffure"))
                    r.gameObject.SetActive(r.name.EndsWith((h % 3).ToString()));
        }

        // ------------------------------------------------------------------
        // Routine (serveur)
        // ------------------------------------------------------------------

        void Update()
        {
            UpdatePose();
            if (!IsServer || !_agent.enabled || _layout == null || Home.Value < 0) return;
            if (!_started)
            {
                _started = true;
                // Tout le monde ne fait pas la même chose au même moment : un tiers dort, un tiers mange, un tiers flâne.
                switch (Home.Value % 3)
                {
                    case 0: StartSleeping(); break;
                    case 1: GoEat(); break;
                    default: GoToActivity(); break;
                }
            }

            LookForPlayers();
            bool arrived = !_agent.pathPending && _agent.remainingDistance < 0.35f;
            switch (State.Value)
            {
                case HumanState.VersLit:
                    if (arrived) StartSleeping();
                    break;
                case HumanState.Dort:
                    UpdateSleep();
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) GoEat();
                    break;
                case HumanState.VersTable:
                    if (arrived)
                    {
                        State.Value = HumanState.Mange;
                        _timer = Random.Range(25f, 40f);
                        _agent.isStopped = true;
                        _mover.Face = _layout.diningSeats[Seat.Value].rotation; // il se tourne vers la table en douceur
                    }
                    break;
                case HumanState.Mange:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        ReleaseSeat();
                        if (Random.value < 0.5f) GoToActivity(); else GoToBed();
                    }
                    break;
                case HumanState.VersActivite:
                    if (arrived)
                    {
                        State.Value = HumanState.Activite;
                        _timer = Random.Range(15f, 30f);
                        _agent.isStopped = true;
                        _mover.Face = _layout.activitySpots[_spot].rotation;
                    }
                    break;
                case HumanState.Activite:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f)
                    {
                        ReleaseSpot();
                        GoToBed();
                    }
                    break;
                case HumanState.Fuite:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f || arrived) GoToBed();
                    break;
                case HumanState.Alerte:
                    // Arrivé à la sécurité : il prévient les gardes, qui vont fouiller sa chambre. Puis il rentre derrière eux.
                    _timer -= Time.deltaTime;
                    if (arrived || _timer <= 0f)
                    {
                        var gm = GameManager.Instance;
                        if (gm != null) gm.ReportIntruderInRoom(MyRoomCenter());
                        GoToBed();
                    }
                    break;
            }
        }

        void Go(HumanState state, Vector3 destination, float speed)
        {
            State.Value = state;
            if (state != HumanState.Dort) { Sleep.Value = SleepState.Endormi; _agitation = 0f; }
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _agent.acceleration = state is HumanState.Fuite or HumanState.Alerte ? 6f : 1.8f;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        void GoToBed() => Go(HumanState.VersLit, _layout.humanBedsides[Home.Value].position, walkSpeed);

        void StartSleeping()
        {
            State.Value = HumanState.Dort;
            _timer = Random.Range(35f, 60f);
            _agent.isStopped = true;
        }

        void GoEat()
        {
            int seat = ClaimFree(TakenSeats, _layout.diningSeats);
            if (seat < 0) { GoToActivity(); return; }
            Seat.Value = seat;
            Go(HumanState.VersTable, _layout.diningSeats[seat].position, walkSpeed);
        }

        void GoToActivity()
        {
            _spot = ClaimFree(TakenSpots, _layout.activitySpots);
            if (_spot < 0) { GoToBed(); return; }
            Go(HumanState.VersActivite, _layout.activitySpots[_spot].position, walkSpeed);
        }

        static int ClaimFree(HashSet<int> taken, Transform[] points)
        {
            if (points == null || points.Length == 0) return -1;
            int start = Random.Range(0, points.Length);
            for (int k = 0; k < points.Length; k++)
            {
                int i = (start + k) % points.Length;
                if (taken.Add(i)) return i;
            }
            return -1;
        }

        void ReleaseSeat()
        {
            if (Seat.Value >= 0) TakenSeats.Remove(Seat.Value);
            if (IsServer) Seat.Value = -1;
        }

        void ReleaseSpot()
        {
            if (_spot >= 0) TakenSpots.Remove(_spot);
            _spot = -1;
        }

        /// <summary>
        /// Éveillé, il ne s'occupe que de SA chambre : s'il y voit un joueur, il crie et court prévenir la sécurité
        /// (les gardes viendront fouiller sa chambre). Ailleurs, les joueurs ne l'intéressent pas.
        /// </summary>
        void LookForPlayers()
        {
            if (State.Value is HumanState.Dort or HumanState.Alerte) return;
            _sightTimer -= Time.deltaTime;
            if (_sightTimer > 0f) return;
            _sightTimer = 0.25f;
            if (Time.time - _lastAlarm < alarmCooldown) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            int myRoom = MyRoomIndex();
            if (myRoom < 0) return;
            var eye = transform.position + Vector3.up * 1.6f;
            PlayerNetwork intruder = null;
            foreach (var p in PlayerNetwork.All.Values)
                if (gm.IsInBedroom(p, out int room) && room == myRoom && Vision.CanSee(eye, transform.forward, p, sightRange, sightAngle)) { intruder = p; break; }
            if (intruder == null) return;
            _lastAlarm = Time.time;
            gm.MarkSuspect(intruder);
            ScreamRpc();
            ReleaseSeat();
            ReleaseSpot();
            _timer = 25f;
            var post = _layout.guardPost != null ? _layout.guardPost.position : transform.position;
            Go(HumanState.Alerte, post, fleeSpeed);
        }

        /// <summary>Numéro (dans LevelLayout.rooms) de la chambre de ce client : 401 + Home.</summary>
        int MyRoomIndex()
        {
            var layout = _layout != null ? _layout : LevelLayout.Instance;
            if (layout == null || layout.rooms == null || Home.Value < 0) return -1;
            string name = (401 + Home.Value).ToString();
            for (int i = 0; i < layout.rooms.Length; i++) if (layout.rooms[i].name == name) return i;
            return -1;
        }

        Vector3 MyRoomCenter()
        {
            int i = MyRoomIndex();
            if (i < 0) return _layout.humanBedsides[Home.Value].position;
            var c = _layout.rooms[i].bounds.center;
            return new Vector3(c.x, 0f, c.z);
        }

        [Rpc(SendTo.Everyone)]
        void ScreamRpc()
        {
            // Le cri porte loin (3D, atténuation logarithmique, 30 m) : toute l'équipe l'entend.
            ProceduralAudio.PlayVaried(ProceduralAudio.ResidentScream(), (rig != null && rig.head != null ? rig.head.position : transform.position + Vector3.up * 1.5f), 1f, 3f, 30f, true);
        }

        // ------------------------------------------------------------------
        // Sommeil agité (planche des Résidents, Claude Design) : couché, il sert d'ALARME.
        // Le bruit fait monter son agitation (0 à 100), le calme la fait redescendre (5 par seconde).
        // 40 : il se retourne et marmonne. 70 : il se redresse d'un bloc et regarde autour de lui (110°, 7 m).
        // Un joueur vu 0,8 s quand il est assis, ou 100 d'agitation : il HURLE, et les 2 gardes les plus proches viennent.
        // ------------------------------------------------------------------

        public enum SleepState : byte { Endormi, Agite, Assis, Hurle }

        public readonly NetworkVariable<SleepState> Sleep = new(SleepState.Endormi);
        float _agitation, _seenFor, _screamCooldown, _sit, _toss;
        ResidentGaze _gaze;
        GameObject _sheetLying, _sheetPushed;

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || State.Value != HumanState.Dort || Sleep.Value == SleepState.Hurle) return;
            float d = Vector3.Distance(noise.position, transform.position);
            if (d > 9f) return;
            float att = 1f - d / 9f;
            _agitation = Mathf.Min(100f, _agitation + 55f * noise.loudness * att * att);
        }

        /// <summary>Serveur, à chaque image où il est dans son lit.</summary>
        void UpdateSleep()
        {
            if (_screamCooldown > 0f) _screamCooldown -= Time.deltaTime;
            var layout = _layout;
            bool hasBed = layout.humanBedLies != null && Home.Value >= 0 && Home.Value < layout.humanBedLies.Length;
            if (Sleep.Value == SleepState.Hurle)
            {
                if (_screamCooldown <= 22f) { Sleep.Value = SleepState.Assis; _agitation = 60f; }
                return;
            }
            // Assis, il regarde vers le pied du lit : un joueur vu assez longtemps, c'est le hurlement.
            PlayerNetwork seen = null;
            if (Sleep.Value == SleepState.Assis && hasBed && _sit > 0.8f)
            {
                var lie = layout.humanBedLies[Home.Value];
                var eye = lie.position + lie.forward * 1.45f + Vector3.up * 0.75f;
                foreach (var p in PlayerNetwork.All.Values)
                    if (Vision.CanSee(eye, -lie.forward, p, 7f, 55f)) { seen = p; break; }
            }
            _seenFor = seen != null ? _seenFor + Time.deltaTime : Mathf.Max(0f, _seenFor - Time.deltaTime);
            if (_seenFor >= 0.8f) _agitation = 100f;
            _agitation = Mathf.Max(0f, _agitation - 5f * Time.deltaTime);

            if (_agitation >= 99.9f && _screamCooldown <= 0f)
            {
                Sleep.Value = SleepState.Hurle;
                _screamCooldown = 25f;
                _seenFor = 0f;
                ScreamRpc();
                var gm = GameManager.Instance;
                // Un joueur dans sa chambre devient suspect ; les deux gardes les plus proches viennent voir le lit.
                if (seen != null && gm != null && gm.IsInBedroom(seen, out int room) && room == MyRoomIndex()) gm.MarkSuspect(seen);
                GuardMonster.SendClosestToInvestigate(MyRoomCenter(), 2);
                return;
            }
            var next = Sleep.Value;
            if (_agitation >= 70f) next = SleepState.Assis;
            else if (_agitation >= 40f) next = Sleep.Value == SleepState.Assis ? SleepState.Assis : SleepState.Agite;
            else if (_agitation < 20f) next = SleepState.Endormi;
            if (next != Sleep.Value) Sleep.Value = next;
            // Agité, il ne se lève pas : il reste dans son lit tant qu'il n'est pas calmé.
            if (Sleep.Value != SleepState.Endormi) _timer = Mathf.Max(_timer, 4f);
        }

        void OnSleepChanged(SleepState previous, SleepState now)
        {
            // Il se redresse d'un bloc : inspiration brusque, la bouche ouverte.
            if (now == SleepState.Assis && previous is SleepState.Endormi or SleepState.Agite)
                ProceduralAudio.PlayVaried(ProceduralAudio.Gasp(), rig != null && rig.head != null ? rig.head.position : transform.position + Vector3.up, 0.8f, 1.5f, 14f);
            if (now == SleepState.Agite && previous == SleepState.Endormi && voice != null)
            {
                var mouth = rig != null && rig.head != null ? rig.head.position : transform.position + Vector3.up;
                if (!ProceduralAudio.PlayMonster("Resident_Sommeil_Agite", mouth, 0.8f, 1.5f, 14f)) ProceduralAudio.PlayVaried(ProceduralAudio.Mumble(), rig != null && rig.head != null ? rig.head.position : transform.position, 0.6f, 1.5f, 10f);
            }
        }

        /// <summary>Tous les clients, après l'animation : le buste se redresse d'un bloc, la couverture bouge quand il s'agite.</summary>
        void SleepVisuals(bool inBed)
        {
            var s = inBed ? Sleep.Value : SleepState.Endormi;
            bool up = s is SleepState.Assis or SleepState.Hurle;
            // 55°/s pour se redresser (raide, comme un pantin), deux fois plus lent pour se recoucher.
            _sit = Mathf.MoveTowards(_sit, up ? 1f : 0f, Time.deltaTime * (up ? 55f : 27f) / 85f);
            if (rig != null && rig.torso != null && _sit > 0.001f) rig.torso.localRotation *= Quaternion.Euler(85f * _sit, 0f, 0f);
            if (s == SleepState.Agite && body != null)
            {
                _toss += Time.deltaTime;
                float wobble = Mathf.Sin(_toss * 3f) * Mathf.Exp(-(_toss % 4f) * 1.5f) * 9f;
                body.rotation *= Quaternion.Euler(0f, 0f, wobble);
            }
            if (s == SleepState.Hurle && rig != null && rig.head != null)
                rig.head.localRotation *= Quaternion.Euler(-12f + Mathf.Sin(Time.time * 40f) * 2f, 0f, 0f); // la tête en arrière, il hurle
            if (_gaze != null) _gaze.Active = inBed && _sit < 0.1f;
            if (sheet != null)
            {
                if (sheet.activeSelf != inBed) sheet.SetActive(inBed);
                var layout = LevelLayout.Instance;
                if (inBed && layout != null)
                {
                    // Posé sur le lit (tête du lit à 1,93 m des pieds), décalé de 17 cm vers le pied pour laisser la tête dehors.
                    var lie = layout.humanBedLies[Home.Value];
                    sheet.transform.SetPositionAndRotation(lie.position + lie.forward * 1.76f + Vector3.up * 0.13f, Quaternion.LookRotation(-lie.forward, Vector3.up));
                    // Nos corps sont plus épais que celui prévu par le mesh : le drap est gonflé en hauteur pour les couvrir.
                    sheet.transform.localScale = new Vector3(1f, 1.4f, 1f);
                    if (_sheetLying == null && sheet.transform.childCount >= 2) { _sheetLying = sheet.transform.GetChild(0).gameObject; _sheetPushed = sheet.transform.GetChild(1).gameObject; }
                    if (_sheetLying != null)
                    {
                        bool pushed = _sit > 0.5f;
                        if (_sheetLying.activeSelf == pushed) { _sheetLying.SetActive(!pushed); _sheetPushed.SetActive(pushed); }
                    }
                }
            }
        }

        // ------------------------------------------------------------------
        // Pose (tous les clients) : couché, assis, debout qui marche.
        // ------------------------------------------------------------------

        void UpdatePose()
        {
            if (body == null) return;
            var layout = LevelLayout.Instance;
            var delta = transform.position - _lastPosition;
            delta.y = 0f;
            _lastPosition = transform.position;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            var state = State.Value;
            bool hasBed = layout != null && layout.humanBedLies != null && Home.Value >= 0 && Home.Value < layout.humanBedLies.Length;
            if (state == HumanState.Dort && hasBed)
            {
                // Couché sur le dos : les pieds au point « lie », la tête vers l'oreiller (son avant), le visage au plafond.
                var lie = layout.humanBedLies[Home.Value];
                // Un peu relevé côté tête : la tête repose SUR l'oreiller, pas dedans.
                body.SetPositionAndRotation(lie.position + Vector3.up * 0.06f, Quaternion.LookRotation(lie.up, lie.forward) * Quaternion.Euler(5f, 0f, 0f));
            }
            else
            {
                // Assis : le bassin sur la chaise. Il s'assoit, se relève ou sort du lit en douceur (avec le fondu de la pose).
                var place = state == HumanState.Mange ? new Vector3(0f, -0.47f, 0.05f) : Vector3.zero;
                if ((body.localPosition - place).sqrMagnitude > 6f) body.SetLocalPositionAndRotation(place, Quaternion.identity);
                else
                {
                    body.localPosition = Vector3.MoveTowards(body.localPosition, place, Time.deltaTime * 1.4f);
                    body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.identity, 1f - Mathf.Exp(-7f * Time.deltaTime));
                }
            }

            if (rig == null) return;
            var pose = state switch
            {
                HumanState.Dort when hasBed => RigPose.Couche,
                HumanState.Mange => RigPose.Assis,
                HumanState.Activite => RigPose.Occupe,
                _ => speed > 0.15f ? RigPose.Marche : RigPose.Debout,
            };
            rig.Animate(pose, speed, delta.magnitude);
            SleepVisuals(state == HumanState.Dort && hasBed);
            UpdateLoops(state);
        }

        AudioSource _snore, _meal;

        /// <summary>Il ronfle (avec une longue pause au milieu...), il mange.</summary>
        void UpdateLoops(HumanState state)
        {
            bool snores = state == HumanState.Dort && Sleep.Value == SleepState.Endormi, eats = state == HumanState.Mange;
            if (snores && _snore == null) _snore = ProceduralAudio.MonsterLoop(transform, "Resident_Ronfle", 1.2f, 10f);
            if (eats && _meal == null) _meal = ProceduralAudio.MonsterLoop(transform, "Resident_Repas", 1f, 9f);
            // Un ronflement qui s'arrête : il s'agite.
            if (_snore != null) _snore.volume = Mathf.MoveTowards(_snore.volume, snores ? 0.45f : 0f, Time.deltaTime * (snores ? 0.3f : 3f));
            if (_meal != null) _meal.volume = Mathf.MoveTowards(_meal.volume, eats ? 0.35f : 0f, Time.deltaTime);
        }
    }
}
