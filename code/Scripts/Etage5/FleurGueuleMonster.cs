using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Etage5
{
    public enum FleurState : byte { Nid, Plonge, SousTerre, Surgit, Guette }

    /// <summary>
    /// La Fleur-Gueule (Étage 5). Elle dort dans son nid au fond de la serre, entourée de pollen.
    /// Elle entend : au moindre bruit (pas de course, chute, toux...), elle plonge sous terre et voyage par les racines
    /// (une butte de terre avance au sol), ressort à l'endroit du bruit, guette quelques secondes et mord
    /// quiconque est à portée et pas caché. Puis elle retourne au nid par le même chemin.
    /// Pendant la fuite, elle est enragée : plus d'oreille, plus vite, et elle traque le joueur le plus proche.
    /// Tout se décide sur le serveur ; chez chacun, le corps s'enfonce ou surgit selon l'état partagé.
    /// </summary>
    public class FleurGueuleMonster : NetworkBehaviour, INoiseListener
    {
        public static FleurGueuleMonster Instance { get; private set; }

        [Header("Ouïe et déplacements")]
        [Tooltip("Distance d'écoute pour un bruit de force 1 (m).")]
        public float hearing = 24f;
        public float undergroundSpeed = 3.5f;
        public float enragedSpeed = 6.5f;
        public float watchTime = 6f;

        [Header("Morsure")]
        public float biteRange = 2.6f;
        public int biteDamage = 50;
        public int enragedBiteDamage = 75;
        public float biteCooldown = 1.6f;

        [Header("Visuel (chez chaque joueur)")]
        [Tooltip("Corps visible (s'enfonce sous terre).")]
        public Transform body;
        public FleurGueuleIdle idle;
        [Tooltip("Butte de terre qui avance au sol quand elle voyage sous terre.")]
        public Transform mound;
        public ParticleSystem pollen;
        public Collider bodyCollider;
        public AudioSource voice;
        public AudioSource rumble;
        public AudioClip roarClip, biteClip;

        public readonly NetworkVariable<FleurState> State = new(FleurState.Nid);

        Vector3 _nest;
        Quaternion _nestRotation;
        Vector3 _target;
        bool _returning, _priority;
        float _timer, _biteTimer;
        float _depth; // 0 = sortie, 1 = enfouie

        public bool Surfaced => State.Value is FleurState.Nid or FleurState.Guette;
        public Vector3 HeadPosition => transform.position + Vector3.up * 2.2f;
        static bool Enraged => Etage5Game.Instance != null && Etage5Game.Instance.Fleeing;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            SetupSignatureSounds();
            _nest = transform.position;
            _nestRotation = transform.rotation;
            if (IsServer) NoiseSystem.Register(this);
        }

        public override void OnNetworkDespawn()
        {
            State.OnValueChanged -= OnStateSound;
            if (Instance == this) Instance = null;
            NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Serveur
        // ------------------------------------------------------------------

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer) return;
            float range = hearing * noise.loudness * (Enraged ? 2.5f : 1f);
            if (Vector3.Distance(noise.position, transform.position) > range) return;
            Investigate(noise.position, false);
        }

        /// <summary>Va voir (sous terre) ce qui se passe à « position ». « priority » : bruit prioritaire.</summary>
        public void Investigate(Vector3 position, bool priority)
        {
            if (!IsServer) return;
            // Déjà en route vers quelque chose d'important : on ne se laisse pas distraire.
            if (State.Value is FleurState.Plonge or FleurState.SousTerre && _priority && !priority) return;
            if (State.Value == FleurState.Surgit) return;
            if (!NavMesh.SamplePosition(position, out var hit, 4f, NavMesh.AllAreas)) return;
            _target = hit.position;
            _returning = false;
            _priority = priority;
            if (State.Value is FleurState.Nid or FleurState.Guette) Dive();
        }

        void Dive()
        {
            State.Value = FleurState.Plonge;
            _timer = 1.1f;
            SoundRpc(0);
        }

        void Update()
        {
            UpdateVisual();
            UpdateSignatureSounds();
            if (!IsServer) return;
            _biteTimer -= Time.deltaTime;
            switch (State.Value)
            {
                case FleurState.Nid:
                    TryBite();
                    if (Enraged) HuntNearest();
                    break;
                case FleurState.Plonge:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) State.Value = FleurState.SousTerre;
                    break;
                case FleurState.SousTerre:
                {
                    var to = _target - transform.position;
                    to.y = 0f;
                    float speed = Enraged ? enragedSpeed : undergroundSpeed;
                    if (to.magnitude > 0.2f)
                    {
                        transform.rotation = Quaternion.LookRotation(to);
                        transform.position = Vector3.MoveTowards(transform.position, new Vector3(_target.x, _target.y, _target.z), speed * Time.deltaTime);
                        break;
                    }
                    transform.position = _target;
                    State.Value = FleurState.Surgit;
                    _timer = 1f;
                    if (!_returning) SoundRpc(1);
                    break;
                }
                case FleurState.Surgit:
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    if (_returning)
                    {
                        transform.rotation = _nestRotation;
                        State.Value = FleurState.Nid;
                        _priority = false;
                        break;
                    }
                    State.Value = FleurState.Guette;
                    _timer = Enraged ? watchTime * 0.5f : watchTime;
                    break;
                case FleurState.Guette:
                    FaceNearest();
                    TryBite();
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    _priority = false;
                    if (Enraged) { HuntNearest(); break; }
                    // Rien trouvé : retour au nid par les racines.
                    _target = _nest;
                    _returning = true;
                    Dive();
                    break;
            }
        }

        PlayerNetwork Nearest(float maxDistance)
        {
            PlayerNetwork best = null;
            float bestDistance = maxDistance;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.IsHidden) continue;
                float d = Vector3.Distance(p.transform.position, transform.position);
                if (d < bestDistance) { best = p; bestDistance = d; }
            }
            return best;
        }

        void FaceNearest()
        {
            var p = Nearest(12f);
            if (p == null) return;
            var to = p.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 180f * Time.deltaTime);
        }

        void TryBite()
        {
            if (_biteTimer > 0f) return;
            var p = Nearest(biteRange);
            if (p == null) return;
            _biteTimer = biteCooldown;
            BiteRpc();
            p.TakeDamage(Enraged ? enragedBiteDamage : biteDamage, "la Fleur-Gueule");
        }

        /// <summary>Pendant la fuite : elle ressort tout près du joueur vivant le plus proche.</summary>
        void HuntNearest()
        {
            var p = Nearest(999f);
            if (p == null) return;
            var offset = Random.insideUnitSphere * 2f;
            offset.y = 0f;
            Investigate(p.transform.position + offset, true);
        }

        [Rpc(SendTo.Everyone)]
        void SoundRpc(int kind)
        {
            if (voice == null) return;
            if (kind == 1 && roarClip != null) voice.PlayOneShot(roarClip, 1f);
            else if (kind == 0 && _diveClip != null) voice.PlayOneShot(_diveClip, 1f);
            else voice.PlayOneShot(World.ProceduralAudio.StoneStep(), 0.8f); // la terre qui s'ouvre
        }

        [Rpc(SendTo.Everyone)]
        void BiteRpc()
        {
            if (idle != null) idle.Lunge();
            if (voice != null) voice.PlayOneShot(biteClip != null ? biteClip : World.ProceduralAudio.Clang(), 1f);
        }

        // ------------------------------------------------------------------
        // Signature sonore (pack de Claude Design du 14/12) : sommeil, plongée, racines, surgissement, guet, morsure, rage.
        // Chaque fichier absent garde l'ancien son.
        // ------------------------------------------------------------------

        AudioClip _diveClip;
        AudioSource _sleep;
        bool _wasEnraged;

        void SetupSignatureSounds()
        {
            State.OnValueChanged += OnStateSound;
            var surgit = World.ProceduralAudio.Custom("Fleur_Surgit");
            if (surgit != null) roarClip = surgit;
            var bite = World.ProceduralAudio.Custom("Fleur_Morsure");
            if (bite != null) biteClip = bite;
            _diveClip = World.ProceduralAudio.Custom("Fleur_Plonge");
            var roots = World.ProceduralAudio.Custom("Fleur_Racines");
            if (roots != null && rumble != null)
            {
                bool playing = rumble.isPlaying;
                rumble.clip = roots;
                rumble.rolloffMode = AudioRolloffMode.Logarithmic;
                rumble.minDistance = 3f;
                rumble.maxDistance = 32f; // on doit la sentir venir
                if (playing) rumble.Play();
            }
            _sleep = World.ProceduralAudio.MonsterLoop(transform, "Fleur_Sommeil", 2f, 11f);
            if (_sleep != null) _sleep.transform.localPosition = Vector3.up * 2f;
        }

        void OnStateSound(FleurState previous, FleurState current)
        {
            if (current == FleurState.Guette)
                World.ProceduralAudio.PlayMonster("Fleur_Guette", HeadPosition, 0.9f, 2f, 18f);
        }

        void UpdateSignatureSounds()
        {
            if (_sleep != null)
                _sleep.volume = Mathf.MoveTowards(_sleep.volume, State.Value == FleurState.Nid && _depth < 0.1f ? 0.8f : 0f, Time.deltaTime * 1.5f);
            // Le début de la fuite : elle hurle (une seule fois).
            bool enraged = Enraged;
            if (enraged && !_wasEnraged) World.ProceduralAudio.PlayMonster("Fleur_Rage", HeadPosition, 1f, 6f, 60f);
            _wasEnraged = enraged;
        }

        // ------------------------------------------------------------------
        // Visuel (tous) : le corps s'enfonce, la butte de terre avance, le pollen suit.
        // ------------------------------------------------------------------

        void UpdateVisual()
        {
            var state = State.Value;
            bool underground = state is FleurState.SousTerre or FleurState.Plonge;
            float speed = state == FleurState.Surgit ? 1.4f : state == FleurState.Plonge ? 1.1f : 3f;
            _depth = Mathf.MoveTowards(_depth, underground ? 1f : 0f, Time.deltaTime * speed);
            if (body != null)
            {
                body.localPosition = new Vector3(0f, -3.2f * Mathf.SmoothStep(0f, 1f, _depth), 0f);
                body.gameObject.SetActive(_depth < 0.99f);
            }
            if (mound != null)
            {
                bool show = state == FleurState.SousTerre;
                if (mound.gameObject.activeSelf != show) mound.gameObject.SetActive(show);
                if (show) mound.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 9f) * 0.08f);
            }
            if (bodyCollider != null) bodyCollider.enabled = !underground;
            if (pollen != null)
            {
                var emission = pollen.emission;
                emission.enabled = _depth < 0.5f;
            }
            if (rumble != null)
            {
                rumble.volume = Mathf.MoveTowards(rumble.volume, state == FleurState.SousTerre ? 0.8f : 0f, Time.deltaTime * 2f);
                if (rumble.volume > 0.01f && !rumble.isPlaying) rumble.Play();
                else if (rumble.volume <= 0.01f && rumble.isPlaying) rumble.Stop();
            }
        }
    }
}
