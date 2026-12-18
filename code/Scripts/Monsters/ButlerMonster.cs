using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Le Maître d'hôtel (Level 2, restaurant) : un serveur fantôme au masque blanc.
    /// Lumière allumée : figé comme une statue. Coupure de courant : il avance vers le joueur le plus proche,
    /// de plus en plus vite. Une lampe torche braquée sur lui le fige aussi.
    /// S'il touche un joueur, celui-ci meurt. Réarmer le tableau électrique le refige.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ButlerMonster : NetworkBehaviour, IHittable
    {
        [Header("Dans le noir")]
        public float startSpeed = 1.2f;
        public float maxSpeed = 4.2f;
        [Tooltip("Secondes de noir pour atteindre la vitesse maximale.")]
        public float accelerationTime = 40f;
        public float killDistance = 1.2f;

        [Header("Lampe torche")]
        [Tooltip("Une lampe allumée qui le vise à moins de cette distance le fige.")]
        public float flashlightRange = 14f;
        [Tooltip("Angle maximal entre le regard du joueur et le monstre pour qu'il soit « éclairé ».")]
        public float flashlightAngle = 22f;

        [Header("Coup")]
        public float swordStun = 4f;
        public float batStun = 2f;

        [Header("Visuel")]
        public Transform head;
        public PosedRig rig;
        [Tooltip("Son plateau : il le lâche quand il se jette sur quelqu'un.")]
        public Transform tray;

        /// <summary>Vrai quand il est figé (lumière, lampe, coup) : synchronisé pour l'animation.</summary>
        public readonly NetworkVariable<bool> Frozen = new(true);
        /// <summary>Quelle pose il tient figé (1 à 4, une nouvelle à chaque arrêt), 5 = étourdi.</summary>
        public readonly NetworkVariable<byte> FrozenPose = new(1);

        NavMeshAgent _agent;
        float _darkTime;
        float _stunTimer;
        float _repathTimer;
        PlayerNetwork _prey;
        float _hitAt, _strikeEnd;

        void Awake() => _agent = GetComponent<NavMeshAgent>();

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            var floor = transform.position;
            _agent.enabled = true;
            _agent.Warp(floor);
            _agent.isStopped = true;
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            _stunTimer = weapon == ItemType.Epee ? swordStun : batStun;
        }

        void Update()
        {
            if (!IsSpawned) return;
            Animate();
            if (!IsServer || !_agent.enabled) return;

            var gm = GameManager.Instance;
            bool powerOn = gm == null || gm.PowerOn.Value;
            _stunTimer -= Time.deltaTime;

            bool frozen = powerOn || _stunTimer > 0f || IsLitByFlashlight();
            if (frozen && !Frozen.Value) FrozenPose.Value = (byte)(1 + (FrozenPose.Value + Random.Range(0, 3)) % 4);
            if (_stunTimer > 0f) FrozenPose.Value = 5;
            else if (frozen && FrozenPose.Value == 5) FrozenPose.Value = (byte)Random.Range(1, 5);
            Frozen.Value = frozen;
            if (powerOn) _darkTime = 0f;
            else _darkTime += Time.deltaTime;

            if (frozen)
            {
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
                _strikeEnd = 0f; // la lumière l'arrête même en plein élan
                return;
            }

            if (_strikeEnd > 0f) { UpdateStrike(); return; }

            var target = PlayerNetwork.All.Values
                .Where(p => !p.IsDead && !p.IsHidden)
                .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                .FirstOrDefault();
            if (target == null)
            {
                _agent.isStopped = true;
                return;
            }

            _agent.isStopped = false;
            _agent.speed = Mathf.Lerp(startSpeed, maxSpeed, Mathf.Clamp01(_darkTime / accelerationTime));
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 0.3f;
                _agent.SetDestination(target.transform.position);
            }

            var flat = target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude >= killDistance) return;
            // Il soulève sa cloche, se fige une demi-seconde... et se jette (la lumière ou un pas en arrière peuvent encore sauver).
            _prey = target;
            _hitAt = Time.time + Mathf.Max(0.3f, rig != null ? rig.Impact("Coup") : 0.78f);
            _strikeEnd = _hitAt + 0.5f;
            StrikeRpc();
        }

        void UpdateStrike()
        {
            _agent.isStopped = true;
            if (_prey != null)
            {
                var flat = _prey.transform.position - transform.position;
                flat.y = 0f;
                if (Time.time < _hitAt && flat.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 360f * Time.deltaTime);
                if (Time.time >= _hitAt)
                {
                    if (!_prey.IsDead && !_prey.IsHidden && flat.magnitude < killDistance + 0.8f) _prey.TakeDamage(999, "le Maître d'hôtel");
                    _prey = null;
                }
            }
            if (Time.time >= _strikeEnd) _strikeEnd = 0f;
        }

        [Rpc(SendTo.Everyone)]
        void StrikeRpc()
        {
            if (rig != null) rig.Play("Coup");
            // Le choc est au début du son : il tombe avec l'impact.
            World.ProceduralAudio.PlayMonster("MaitreHotel_Coup", transform.position + Vector3.up * 1.3f, 1f, 2f, 24f, Mathf.Max(0f, (rig != null ? rig.Impact("Coup") : 0.78f) - 0.07f));
            _trayDropped = false;
        }

        /// <summary>Un joueur le vise avec sa lampe allumée, sans mur entre eux ?</summary>
        bool IsLitByFlashlight()
        {
            var chest = transform.position + Vector3.up * 1.4f;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || !p.FlashlightOn.Value) continue;
                var eye = p.cameraRoot.position;
                var toMonster = chest - eye;
                float distance = toMonster.magnitude;
                if (distance > flashlightRange) continue;
                if (Vector3.Angle(p.cameraRoot.forward, toMonster) > flashlightAngle) continue;
                if (Physics.Raycast(eye, toMonster / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(p.transform))
                    continue;
                return true;
            }
            return false;
        }

        Quaternion? _frozenLook;
        bool _trayDropped = true, _wasFrozen;
        float _trayBack;

        void Animate()
        {
            if (rig == null || head == null) return;
            bool frozen = Frozen.Value;
            int pose = FrozenPose.Value;
            if (frozen != _wasFrozen)
            {
                _wasFrozen = frozen;
                _frozenLook = null;
                if (frozen) rig.StopGesture();
                if (frozen && _started) World.ProceduralAudio.PlayMonster("MaitreHotel_Fige", transform.position + Vector3.up * 1.3f, 0.9f, 2f, 20f);
                _started = true;
            }
            UpdateSounds(frozen);
            // Figé : arrêt net dans une pose de maître d'hôtel (aucun fondu). Sinon il glisse, le haut du corps verrouillé.
            rig.Drive(rig.Speed > 3f ? "MarcheRapide" : "Marche", frozen ? pose == 5 ? "Etourdi" : "Fige_" + pose : null, frozen, frozen && pose != 5 ? 0f : 0.2f);
            UpdateTray(frozen);
            if (!frozen || pose == 5) return;
            // Il ne bouge jamais quand on le regarde... mais dès qu'on détourne les yeux, sa tête s'est
            // tournée vers nous (effet seulement à l'écran du joueur, sans effet sur le jeu).
            var me = PlayerNetwork.Local;
            if (me != null && !me.IsDead && me.cameraRoot != null)
            {
                var eye = me.cameraRoot.position;
                var toMe = eye - head.position;
                bool watched = Vector3.Angle(me.cameraRoot.forward, -toMe) < 65f;
                if (!watched && toMe.magnitude < 14f)
                {
                    var local = transform.InverseTransformDirection(toMe);
                    float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -80f, 80f);
                    float pitch = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 25f);
                    _frozenLook = Quaternion.Euler(pitch, yaw, 0f);
                }
            }
            if (_frozenLook.HasValue) rig.HeadLook = Quaternion.Inverse(rig.rig.torso.localRotation) * _frozenLook.Value;
        }

        AudioSource _rush;
        float _nextGlass;
        bool _started;

        /// <summary>Ses talons font le métronome ; les verres tintent sur le plateau ; lancé, tout s'entrechoque.</summary>
        void UpdateSounds(bool frozen)
        {
            if (_rush == null) _rush = World.ProceduralAudio.MonsterLoop(transform, "MaitreHotel_Accelere", 2f, 24f);
            bool fast = !frozen && rig.Speed > 3f;
            if (_rush != null) _rush.volume = Mathf.MoveTowards(_rush.volume, fast ? 0.9f : 0f, Time.deltaTime * (frozen ? 20f : 2f)); // la lumière coupe tout net
            bool step = rig.StepNow();
            if (frozen || fast) return;
            var at = transform.position;
            if (step) World.ProceduralAudio.PlayMonster("MaitreHotel_Pas", at, 0.8f, 2f, 24f);
            if (rig.Speed < 0.3f || Time.time < _nextGlass) return;
            _nextGlass = Time.time + Random.Range(3f, 6f);
            World.ProceduralAudio.PlayMonster("MaitreHotel_Verre", at + Vector3.up * 1.3f, 0.5f, 1.5f, 16f);
        }

        /// <summary>Au moment du bond (0,62 s), il lâche son plateau, qui tombe par terre. Il en a un autre quelques secondes après.</summary>
        void UpdateTray(bool frozen)
        {
            if (tray == null) return;
            if (!_trayDropped && rig.Gesture == "Coup" && rig.GestureTime >= 0.62f)
            {
                _trayDropped = true;
                _trayBack = Time.time + 5f;
                var fallen = Instantiate(tray.gameObject, tray.position, tray.rotation);
                fallen.transform.localScale = tray.lossyScale;
                var box = fallen.AddComponent<BoxCollider>();
                box.size = new Vector3(0.36f, 0.03f, 0.36f);
                fallen.layer = 2; // ignoré par les rayons : on ne peut ni le viser ni s'y cacher
                var rb = fallen.AddComponent<Rigidbody>();
                rb.linearVelocity = transform.forward * 1.2f + Vector3.up * 0.6f;
                rb.angularVelocity = transform.right * 5f;
                Destroy(fallen, 12f);
                tray.gameObject.SetActive(false);
                World.ProceduralAudio.PlayVaried(World.ProceduralAudio.Clang(), tray.position, 0.8f, 1.5f, 22f);
            }
            if (!tray.gameObject.activeSelf && Time.time >= _trayBack) tray.gameObject.SetActive(true);
        }
    }
}
