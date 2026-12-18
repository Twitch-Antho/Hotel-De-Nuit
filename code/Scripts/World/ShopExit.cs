using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Porte de sortie de la boutique : retour au spawn pour l'étage suivant.</summary>
    public class ShopExit : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Boutique) return null;
            return gm.MapComplete
                ? $"Partir vers le Level {gm.Level.Value + 1} (carte complète !)"
                : $"Retourner à l'hôtel, étage {gm.Level.Value} (carte {gm.MapPieces.Value}/{gm.MapPiecesRequired})";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.RequestLeaveShopRpc();
    }
}
