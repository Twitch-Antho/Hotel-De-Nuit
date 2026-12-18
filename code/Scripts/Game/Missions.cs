using System;
using HotelDeNuit.World;
using Unity.Netcode;

namespace HotelDeNuit.Game
{
    /// <summary>Types de contrats (missions bonus) donnés par le mystérieux client de l'hôtel.</summary>
    public enum MissionType : byte { Quota, ObjetMaudit, Silence, PersonneNeMeurt, Materiaux, Maudits }

    public enum MissionStatus : byte { EnCours, Reussie, Ratee }

    /// <summary>Une mission de l'étage (synchronisée par le réseau dans GameManager.Missions).</summary>
    public struct Mission : INetworkSerializeByMemcpy, IEquatable<Mission>
    {
        public MissionType type;
        public int target;      // montant, nombre d'objets ou numéro de l'objet maudit demandé
        public int reward;      // $ gagnés si réussie
        public MissionStatus status;

        public bool Equals(Mission other) =>
            type == other.type && target == other.target && reward == other.reward && status == other.status;

        public override bool Equals(object obj) => obj is Mission other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)type, target, reward, (int)status);
    }

    public static class MissionText
    {
        /// <summary>Texte affiché dans le HUD, avec la progression quand on peut la calculer.</summary>
        public static string Describe(Mission m)
        {
            var cart = Cart.Instance;
            return m.type switch
            {
                MissionType.Quota => $"Ramener au moins {m.target} $ de butin" + (cart != null ? $" ({cart.TotalValue}/{m.target})" : ""),
                MissionType.ObjetMaudit => $"Retrouver l'objet maudit : {LootCatalog.Get(m.target).name}",
                MissionType.Silence => "Ne pas réveiller la Pianiste Mystérieuse",
                MissionType.PersonneNeMeurt => "Personne ne doit mourir",
                MissionType.Materiaux => $"Ramener {m.target} matériaux" + (cart != null ? $" ({cart.CountCategory(LootCategory.Materiau)}/{m.target})" : ""),
                MissionType.Maudits => $"Ramener {m.target} objets maudits" + (cart != null ? $" ({cart.CountCategory(LootCategory.Maudit)}/{m.target})" : ""),
                _ => "",
            };
        }
    }
}
