using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Porte du bureau des archives, dans la boutique : tout le monde peut l'ouvrir ou la fermer (état partagé en réseau).
    /// Ce composant est sur le pivot (gonds) ; le battant enfant porte le collider.
    /// </summary>
    public class BackOfficeDoor : MonoBehaviour, IInteractable
    {
        public Vector3 openEuler = new(0f, 95f, 0f);
        public AudioSource audioSource;

        Quaternion _closed;
        float _open;
        bool _wasOpen;

        void Awake() => _closed = transform.localRotation;

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.BackOfficeOpen.Value;
            if (open != _wasOpen && audioSource != null)
                audioSource.PlayOneShot(open ? ProceduralAudio.DoorCreak() : ProceduralAudio.DoorClose(), 0.8f);
            _wasOpen = open;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 2f);
            transform.localRotation = Quaternion.Slerp(_closed, _closed * Quaternion.Euler(openEuler), Mathf.SmoothStep(0f, 1f, _open));
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            return gm.BackOfficeOpen.Value ? "Fermer la porte" : "Ouvrir la porte « ARCHIVES – PRIVÉ »";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.ToggleBackOfficeRpc();
    }
}
