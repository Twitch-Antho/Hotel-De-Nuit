using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Levier du plateau : monter ou descendre d'un étage (selon le contrepoids).</summary>
    public class LiftLever : MonoBehaviour, IInteractable
    {
        public int direction = 1;
        public Transform handle;

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            var lift = CostumeLift.Instance;
            if (gm == null || lift == null || gm.Phase.Value != GamePhase.Exploration || gm.LiftMoving) return null;
            int to = gm.LiftTo.Value + direction;
            if (to < 0 || to >= lift.floorHeights.Length) return null;
            return (direction > 0 ? "Monter" : "Descendre") + $" (contrepoids : {gm.LiftBags.Value}/{gm.BagsNeeded(lift)} sacs)";
        }

        public void Interact(PlayerNetwork player)
        {
            GameManager.Instance?.MoveLiftRpc(direction);
            if (handle != null) handle.localRotation = Quaternion.Euler(direction > 0 ? -35f : 35f, 0f, 0f);
        }

        void Update()
        {
            if (handle != null) handle.localRotation = Quaternion.Slerp(handle.localRotation, Quaternion.identity, Time.deltaTime * 2f);
        }
    }

}
