using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// La porte de la passerelle du balcon (Level 8). Elle ne s'ouvre pas : on dit simplement pourquoi, en une phrase,
    /// pour que personne ne la prenne pour le chemin à trouver.
    /// </summary>
    public class BalconyWalkwayDoor : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            return gm.BalconyKeyTaken.Value
                ? "Bloquée de l'autre côté : on repart par le monte-charge."
                : "Fermée à clé : la clé est sur le costume du Maître.";
        }

        public void Interact(PlayerNetwork player) { }
    }
}
