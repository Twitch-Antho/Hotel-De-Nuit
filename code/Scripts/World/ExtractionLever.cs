using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Console de départ au spawn : quand tous les joueurs vivants sont revenus (voyant vert),
    /// on tire le levier → séquence de départ vers la boutique.
    /// Voyant rouge clignotant = il manque quelqu'un ; éteint = pas de fouille en cours.
    /// </summary>
    public class ExtractionLever : MonoBehaviour, IInteractable
    {
        [Header("Animation")]
        [Tooltip("Pivot du levier (tourne vers le bas quand on le tire).")]
        public Transform handle;
        public Vector3 pulledEuler = new(75f, 0f, 0f);

        [Header("Voyant")]
        public Renderer statusLamp;
        public Light statusLight;

        [Header("Son")]
        public AudioSource audioSource;

        static readonly Color Ready = new(0.2f, 1f, 0.3f);
        static readonly Color Waiting = new(1f, 0.15f, 0.1f);
        static readonly Color Off = new(0.15f, 0.12f, 0.1f);

        Quaternion _rest;
        float _pull;
        float _pulledUntil;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (handle != null) _rest = handle.localRotation;
            _block = new MaterialPropertyBlock();
        }

        void OnEnable() => GameManager.DepartureStarted += OnDeparture;
        void OnDisable() => GameManager.DepartureStarted -= OnDeparture;

        void OnDeparture()
        {
            _pulledUntil = Time.time + GameManager.DepartureDuration + 1f;
            if (audioSource != null) audioSource.PlayOneShot(ProceduralAudio.LeverDeparture());
        }

        /// <summary>Joueurs vivants, et combien sont au spawn.</summary>
        static (int alive, int inZone) Readiness()
        {
            var layout = LevelLayout.Instance;
            int alive = 0, inZone = 0;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead) continue;
                alive++;
                if (layout != null && layout.IsInDepartureZone(p.transform.position)) inZone++;
            }
            return (alive, inZone);
        }

        void Update()
        {
            // Le levier s'abaisse pendant la séquence de départ, puis remonte.
            _pull = Mathf.MoveTowards(_pull, Time.time < _pulledUntil ? 1f : 0f, Time.deltaTime * (Time.time < _pulledUntil ? 5f : 1.5f));
            if (handle != null) handle.localRotation = Quaternion.Slerp(_rest, _rest * Quaternion.Euler(pulledEuler), _pull);

            var gm = GameManager.Instance;
            Color color;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) color = Off;
            else
            {
                var (alive, inZone) = Readiness();
                bool ready = alive > 0 && inZone == alive;
                color = ready ? Ready : (Mathf.Repeat(Time.time, 1f) < 0.5f ? Waiting : Waiting * 0.25f);
            }

            if (statusLamp != null)
            {
                _block ??= new MaterialPropertyBlock(); // perdu si les scripts sont recompilés pendant le Play
                _block.SetColor("_BaseColor", color);
                _block.SetColor("_EmissionColor", color * 3f);
                statusLamp.SetPropertyBlock(_block);
            }
            if (statusLight != null)
            {
                statusLight.color = color;
                statusLight.intensity = color == Off ? 0f : 1.5f;
            }
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            var (alive, inZone) = Readiness();
            string where = LevelLayout.Instance != null && LevelLayout.Instance.hasDepartureZone ? "près du levier" : "au spawn";
            return inZone == alive
                ? $"Tirer le levier : partir vers la boutique (le chariot doit être {where} !)"
                : $"Tirer le levier (il manque des joueurs {where} : {inZone}/{alive})";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.RequestExtractionRpc();
    }
}
