using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    public enum CinemaPropKind : byte { Projecteur, Bobines, BoiteCinq, Rembobineuse, Extincteur }

    /// <summary>Les objets de la cabine et de la chambre forte du Level 9 (projecteur, bobines, établi, extincteur, boîte n° 5).</summary>
    public class CinemaProp : MonoBehaviour, IInteractable
    {
        public CinemaPropKind kind;

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || player == null) return null;
            ulong id = player.OwnerClientId;
            if (gm.IsSeatedByAudience(id)) return null;
            bool free = !gm.HandsFull(id);
            switch (kind)
            {
                case CinemaPropKind.Projecteur:
                    if (gm.ReelFire.Value)
                        return gm.HoldsExtinguisher(id) ? "Éteindre la bobine en feu" : "La bobine brûle ! Il faut l'extincteur de la cabine";
                    if (gm.ReelChanger.Value != 0)
                        return $"Changement de bobine en cours... {Mathf.CeilToInt(Mathf.Max(0f, gm.ChangeEnd.Value - gm.ServerNow))} s";
                    if (gm.CarriesReel(id))
                        return gm.FilmRunning && gm.FilmLeft > 15f
                            ? $"Bobine en cours : encore {Mathf.CeilToInt(gm.FilmLeft)} s (attends les ronds blancs)"
                            : "Changer de bobine (10 s, reste près du projecteur)";
                    if (gm.SpentReels.Value > 0 && free) return "Retirer la bobine usée du bras arrière (elle chauffe !)";
                    return gm.FilmRunning ? $"Projecteur : encore {Mathf.CeilToInt(gm.FilmLeft)} s de bobine" : "Projecteur arrêté : il faut une bobine (chambre forte)";
                case CinemaPropKind.Bobines:
                    if (gm.VaultReels.Value == 0) return "Plus de bobine neuve : rembobinez les usées à la cabine";
                    return free ? $"Prendre une bobine ({gm.VaultReels.Value} restante(s))" : null;
                case CinemaPropKind.BoiteCinq:
                    return gm.VhsTaken.Value ? null : "Ouvrir la boîte n° 5 (il y a autre chose qu'un film dedans)";
                case CinemaPropKind.Rembobineuse:
                    if (gm.BenchState.Value == 1) return $"Rembobinage... {Mathf.CeilToInt(Mathf.Max(0f, gm.BenchDone.Value - gm.ServerNow))} s";
                    if (gm.BenchState.Value == 2) return free ? "Prendre la bobine rembobinée" : "Bobine rembobinée prête (mains pleines)";
                    return gm.CarriesSpentReel(id) ? "Rembobiner la bobine usée (10 s)" : "Établi de rembobinage : apporte une bobine usée";
                case CinemaPropKind.Extincteur:
                    if (gm.HoldsExtinguisher(id)) return "Raccrocher l'extincteur";
                    return gm.ExtinguisherHolder.Value == 0 && free ? "Prendre l'extincteur" : null;
            }
            return null;
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            ulong id = player.OwnerClientId;
            switch (kind)
            {
                case CinemaPropKind.Projecteur:
                    if (gm.ReelFire.Value) gm.ExtinguishReelRpc();
                    else if (gm.CarriesReel(id)) gm.StartReelChangeRpc();
                    else if (gm.SpentReels.Value > 0) gm.TakeSpentReelRpc();
                    break;
                case CinemaPropKind.Bobines: gm.TakeVaultReelRpc(); break;
                case CinemaPropKind.BoiteCinq: gm.TakeVhsRpc(); break;
                case CinemaPropKind.Rembobineuse: gm.UseRewindBenchRpc(); break;
                case CinemaPropKind.Extincteur: gm.ToggleExtinguisherRpc(); break;
            }
        }
    }
}
