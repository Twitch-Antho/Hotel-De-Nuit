using Unity.Netcode.Components;

namespace HotelDeNuit.Network
{
    /// <summary>
    /// Position synchronisée par le propriétaire de l'objet (le joueur lui-même,
    /// ou celui qui pousse le chariot) : pas de latence pour celui qui bouge.
    /// </summary>
    public class OwnerNetworkTransform : NetworkTransform
    {
        protected override bool OnIsServerAuthoritative() => false;
    }
}
