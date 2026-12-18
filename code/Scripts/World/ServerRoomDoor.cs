using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Fin de la V1, mur ouest de la boutique : tant que l'équipe n'a pas fui le Level 5, une vieille porte de réserve
    /// condamnée (planches clouées). Ensuite, une porte blindée la remplace : tout le monde peut l'ouvrir ou la fermer
    /// (état partagé), elle donne sur la salle serveur.
    /// </summary>
    public class ServerRoomDoor : MonoBehaviour, IInteractable
    {
        [Tooltip("La vieille porte condamnée (avec son collider), cachée une fois la salle ouverte.")]
        public GameObject oldDoor;
        [Tooltip("La porte blindée et son panneau, montrés une fois la salle ouverte.")]
        public GameObject newDoor;
        [Tooltip("Pivot (gonds) du battant blindé.")]
        public Transform leaf;
        public Vector3 openEuler = new(0f, -100f, 0f);
        public AudioSource audioSource;

        Quaternion _closed;
        float _open;
        bool _wasOpen;
        int _shown = -1;

        void Awake()
        {
            if (leaf != null) _closed = leaf.localRotation;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool unlocked = gm != null && gm.ServerRoomUnlocked.Value;
            if (_shown != (unlocked ? 1 : 0))
            {
                _shown = unlocked ? 1 : 0;
                if (oldDoor != null) oldDoor.SetActive(!unlocked);
                if (newDoor != null) newDoor.SetActive(unlocked);
            }
            if (leaf == null) return;
            bool open = unlocked && gm.ServerRoomDoorOpen.Value;
            if (open != _wasOpen && audioSource != null)
                audioSource.PlayOneShot(open ? ProceduralAudio.DoorCreak() : ProceduralAudio.DoorClose(), 0.9f);
            _wasOpen = open;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 1.4f); // porte lourde
            leaf.localRotation = Quaternion.Slerp(_closed, _closed * Quaternion.Euler(openEuler), Mathf.SmoothStep(0f, 1f, _open));
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            if (!gm.ServerRoomUnlocked.Value) return "Vieille porte de la réserve, condamnée";
            return gm.ServerRoomDoorOpen.Value ? "Fermer la porte blindée" : "Ouvrir la porte « SALLE TECHNIQUE »";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (!gm.ServerRoomUnlocked.Value)
            {
                if (audioSource != null) audioSource.PlayOneShot(ProceduralAudio.DoorClose(), 0.3f); // elle ne bouge pas
                return;
            }
            gm.ToggleServerRoomDoorRpc();
        }
    }

}
