using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Clé d'un tiroir fermé (Étage 5 : la clé de l'établi, cachée près de la mare). E pour la ramasser.
    /// Aperçu de la mise à jour : l'état est local pour l'instant ; il passera par le GameManager
    /// (partagé entre les joueurs) quand l'étage sera intégré au jeu.
    /// </summary>
    public class DrawerKey : MonoBehaviour, IInteractable
    {
        [Tooltip("Identifiant partagé avec le tiroir qu'elle ouvre.")]
        public string keyId = "etabli";
        public string keyName = "la petite clé rouillée";

        static readonly System.Collections.Generic.HashSet<string> Found = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Found.Clear();

        /// <summary>Vrai si quelqu'un a déjà ramassé la clé « id ».</summary>
        public static bool Has(string id) => Found.Contains(id);

        public string GetPrompt(PlayerNetwork player) => "Ramasser " + keyName;

        public void Interact(PlayerNetwork player)
        {
            Found.Add(keyId);
            gameObject.SetActive(false);
        }
    }
}
