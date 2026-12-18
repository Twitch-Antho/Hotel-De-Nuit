using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Passage condamné (planches clouées) vers une chambre bonus : il s'ouvre pour tout le monde
    /// quand l'équipe a acheté l'amélioration « Plan agrandi » à la boutique.
    /// </summary>
    public class SealedDoorway : MonoBehaviour, IInteractable
    {
        [Tooltip("Planches, panneau « CONDAMNÉ »... (cachés une fois la chambre ouverte).")]
        public GameObject planks;
        [Tooltip("Collider qui bloque le passage tant que c'est condamné.")]
        public Collider blocker;

        bool _wasOpen;

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.ExtraRooms.Value;
            if (open == _wasOpen) return;
            _wasOpen = open;
            if (planks != null) planks.SetActive(!open);
            if (blocker != null) blocker.enabled = !open;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ExtraRooms.Value) return null;
            return "Passage condamné (amélioration « Plan agrandi » à la boutique)";
        }

        public void Interact(PlayerNetwork player) { }
    }
}
