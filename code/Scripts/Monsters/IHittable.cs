using HotelDeNuit.Game;

namespace HotelDeNuit.Monsters
{
    /// <summary>Un monstre qu'on peut frapper à l'épée ou au bâton (appelé sur le serveur).</summary>
    public interface IHittable
    {
        void OnHit(ItemType weapon, ulong attackerClientId);
    }
}
