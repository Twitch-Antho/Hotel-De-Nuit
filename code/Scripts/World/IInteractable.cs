using HotelDeNuit.Player;

namespace HotelDeNuit.World
{
    /// <summary>Tout ce qu'on peut utiliser avec E.</summary>
    public interface IInteractable
    {
        /// <summary>Texte affiché (« Ouvrir la porte »), ou null si rien à faire pour ce joueur.</summary>
        string GetPrompt(PlayerNetwork player);
        void Interact(PlayerNetwork player);
    }
}
