using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Cachette (armoire, placard...) : E pour entrer, E pour sortir.
    /// Caché, on regarde dehors à travers les fentes ; les monstres ne nous voient plus
    /// et abandonnent la poursuite. Mais ils entendent toujours : parler dans une armoire, c'est risqué.
    /// Une seule personne par cachette.
    /// </summary>
    public class HidingSpot : MonoBehaviour, IInteractable
    {
        [Tooltip("Nom affiché : « Se cacher dans l'armoire ».")]
        public string spotName = "l'armoire";
        [Tooltip("Texte complet (optionnel), par exemple « Se glisser sous le lit ».")]
        public string prompt;
        [Tooltip("Où se trouve le joueur caché (à l'intérieur).")]
        public Transform hidePoint;
        [Tooltip("Position et direction de la caméra (devant les fentes, vers l'extérieur).")]
        public Transform viewPoint;
        [Tooltip("Où le joueur ressort.")]
        public Transform exitPoint;

        [Header("Porte (optionnelle)")]
        [Tooltip("Porte qui s'ouvre un instant quand quelqu'un entre ou sort, puis se referme.")]
        public Transform door;
        public Vector3 doorOpenEuler = new(0f, -100f, 0f);

        /// <summary>Numéro de la cachette (ordre dans LevelLayout), partagé sur le réseau.</summary>
        public int Index { get; set; } = -1;

        Quaternion _doorClosed;
        bool _wasOccupied;
        float _openTimer;
        float _open;

        void Awake()
        {
            if (door != null) _doorClosed = door.localRotation;
        }

        void Update()
        {
            if (door == null) return;
            bool occupied = IsOccupied;
            if (occupied != _wasOccupied) _openTimer = 0.9f; // on ouvre, on entre (ou sort), on referme
            _wasOccupied = occupied;
            _openTimer -= Time.deltaTime;
            _open = Mathf.MoveTowards(_open, _openTimer > 0f ? 1f : 0f, Time.deltaTime * 4f);
            door.localRotation = Quaternion.Slerp(_doorClosed, _doorClosed * Quaternion.Euler(doorOpenEuler), _open);
        }

        public static HidingSpot Get(int index)
        {
            var layout = LevelLayout.Instance;
            if (layout == null || layout.hidingSpots == null || index < 0 || index >= layout.hidingSpots.Length) return null;
            return layout.hidingSpots[index];
        }

        public bool IsOccupied => PlayerNetwork.All.Values.Any(p => p.HidingSpotIndex.Value == Index);

        public string GetPrompt(PlayerNetwork player)
        {
            if (player.IsHidden || Index < 0) return null;
            return IsOccupied ? "Quelqu'un est déjà caché ici" : string.IsNullOrEmpty(prompt) ? "Se cacher dans " + spotName : prompt;
        }

        public void Interact(PlayerNetwork player)
        {
            if (!IsOccupied) player.EnterHiding(this);
        }
    }
}
