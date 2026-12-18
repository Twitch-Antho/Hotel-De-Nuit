using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Le bac du contrepoids (sur le plateau) : poser ou reprendre un sac de sable.</summary>
    public class CounterweightTray : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            var lift = CostumeLift.Instance;
            if (gm == null || lift == null || gm.Phase.Value != GamePhase.Exploration || gm.LiftMoving) return null;
            string count = $"{gm.LiftBags.Value}/{gm.BagsNeeded(lift)} sacs";
            if (gm.CarriesBag(player.OwnerClientId)) return $"Mettre le sac dans le contrepoids ({count})";
            return gm.LiftBags.Value > 0 ? $"Retirer un sac du contrepoids ({count})" : null;
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.CarriesBag(player.OwnerClientId)) gm.DropSandbagRpc(true);
            else gm.TakeCounterweightBagRpc();
        }
    }

}
