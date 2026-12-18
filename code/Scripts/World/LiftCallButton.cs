using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Bouton d'appel d'un étage (monte-charge vide).</summary>
    public class LiftCallButton : MonoBehaviour, IInteractable
    {
        public int floor;

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.LiftMoving || gm.LiftTo.Value == floor) return null;
            return "Appeler le monte-charge";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance?.CallLiftRpc(floor);
    }

}
