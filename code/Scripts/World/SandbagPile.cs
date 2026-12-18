using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Un tas de sacs de sable (les contrepoids des décors).</summary>
    public class SandbagPile : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            return gm.CarriesBag(player.OwnerClientId) ? "Reposer le sac sur le tas" : "Prendre un sac de sable (à deux mains, lent)";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.CarriesBag(player.OwnerClientId)) gm.DropSandbagRpc(false);
            else gm.TakeSandbagRpc();
        }
    }

}
