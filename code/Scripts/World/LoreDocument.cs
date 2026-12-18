using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    public enum LoreKind : byte { Contrat, Carnet, CarnetDeBord, DossierDirecteur, PlansTheatre, ProgrammeSoiree, PhotoMineurs, CompteRendu, DossierConcession }

    /// <summary>Document qu'on lit (E) : le contrat de démolition, ou le carnet des monstres de l'équipe.</summary>
    public class LoreDocument : MonoBehaviour, IInteractable
    {
        public LoreKind kind;

        public string GetPrompt(PlayerNetwork player) =>
            kind switch
            {
                LoreKind.Contrat => "Lire le contrat",
                LoreKind.CarnetDeBord => "Lire le carnet de bord du camion",
                LoreKind.DossierDirecteur => "Lire le dossier sur le bureau du directeur",
                LoreKind.PlansTheatre => "Regarder les plans du théâtre (1956)",
                LoreKind.ProgrammeSoiree => "Lire le programme de la Grande Soirée",
                LoreKind.PhotoMineurs => "Regarder la photo glissée entre les livres",
                LoreKind.CompteRendu => "Lire le compte rendu",
                LoreKind.DossierConcession => "Ouvrir le dossier n° 12",
                _ => "Ouvrir le carnet de l'équipe de nuit",
            };

        public void Interact(PlayerNetwork player) => ReadingPanel.Open(kind);
    }
}
