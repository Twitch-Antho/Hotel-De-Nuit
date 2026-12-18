using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Porte de chambre : E pour ouvrir / fermer (grince un peu : du bruit).
    /// Ce composant est sur le pivot (gonds) ; le battant enfant porte le collider.
    /// L'état ouvert/fermé est partagé par le GameManager (liste OpenDoors).
    /// </summary>
    public class HotelRoomDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("Rotation du pivot quand la porte est ouverte (vers l'intérieur de la chambre).")]
        public Vector3 openEuler = new(0f, -95f, 0f);
        public string roomName = "la chambre";
        [Tooltip("Il faut une clé de service pour l'ouvrir la première fois.")]
        public bool locked;
        public AudioSource audioSource;

        /// <summary>Numéro de la porte (ordre dans LevelLayout), partagé sur le réseau.</summary>
        public int Index { get; set; } = -1;

        Quaternion _closed;
        float _open;
        bool _wasOpen, _wasAjar;

        /// <summary>Milieu du passage (porte fermée), pour savoir si quelqu'un s'en approche.</summary>
        public Vector3 Center
        {
            get
            {
                // Le battant part des gonds vers l'avant local du pivot (largeur d'une porte : 1,6 m). Calculé à la demande :
                // la porte peut ne pas avoir encore été activée (Awake) quand un garde prépare sa ronde.
                var closed = _closed.w == 0f && _closed.x == 0f && _closed.y == 0f && _closed.z == 0f ? transform.localRotation : _closed;
                return transform.position + (transform.parent != null ? transform.parent.rotation * closed : closed) * Vector3.forward * 0.78f;
            }
        }

        void Awake()
        {
            _closed = transform.localRotation;
        }

        public bool IsOpen
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.OpenDoors.Contains(Index);
            }
        }

        void Update()
        {
            bool open = IsOpen;
            if (open != _wasOpen && audioSource != null)
                audioSource.PlayOneShot(open ? ProceduralAudio.DoorCreak() : ProceduralAudio.DoorClose(), 0.8f);
            _wasOpen = open;
            // Entrouverte par un garde qui éclaire le lit : 28° seulement.
            var gm = GameManager.Instance;
            bool ajar = !open && gm != null && gm.AjarDoors.Contains(Index);
            if (ajar != _wasAjar && audioSource != null) audioSource.PlayOneShot(ajar ? ProceduralAudio.DoorCreak() : ProceduralAudio.DoorClose(), 0.5f);
            _wasAjar = ajar;
            _open = Mathf.MoveTowards(_open, open ? 1f : ajar ? 28f / 95f : 0f, Time.deltaTime * (ajar || _open < 0.32f && !open ? 0.9f : 2.2f));
            float eased = Mathf.SmoothStep(0f, 1f, _open);
            transform.localRotation = Quaternion.Slerp(_closed, _closed * Quaternion.Euler(openEuler), eased);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            if (IsOpen) return "Fermer la porte";
            if (locked && !gm.UnlockedDoors.Contains(Index))
                return player.Inventory.Keys.Value > 0
                    ? "Déverrouiller " + roomName + " (utilise une clé)"
                    : "Verrouillée : il faut une clé de service";
            return "Ouvrir la porte de " + roomName;
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.ToggleDoorRpc(Index);
    }
}
