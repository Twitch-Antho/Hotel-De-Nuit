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
        /// <summary>Le genre de cachette : chacun a sa façon d'entrer, sa vue et ses sons.</summary>
        public enum Kind { Armoire, Frigo, Dessous, Statue, Recoin, Nappe }

        Kind? _kind;
        public Kind Style => _kind ??= Guess();
        /// <summary>On y entre à plat ventre : sous un lit, sous une table.</summary>
        public bool Low => Style is Kind.Dessous or Kind.Nappe;
        /// <summary>Un recoin sans porte : on s'y blottit.</summary>
        public bool Nook => Style is Kind.Recoin;

        Kind Guess()
        {
            string n = ((spotName ?? "") + " " + (prompt ?? "")).ToLowerInvariant();
            if (n.Contains("frigo")) return Kind.Frigo;
            if (n.Contains("nappe")) return Kind.Nappe;
            if (n.Contains("sous l")) return Kind.Dessous;
            if (n.Contains("statue")) return Kind.Statue;
            if (n.Contains("derrière")) return Kind.Recoin;
            return Kind.Armoire;
        }

        /// <summary>Durée pour entrer (s) : on s'enferme dans le frigo plus lentement qu'on se blottit dans un recoin.</summary>
        public float EnterTime => Style switch { Kind.Frigo => 1.5f, Kind.Dessous or Kind.Nappe => 1.3f, Kind.Statue => 1.2f, Kind.Recoin => 0.8f, _ => 1.2f };
        /// <summary>Durée pour ressortir (s).</summary>
        public float LeaveTime => 0.6f;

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
        [Tooltip("Deuxième battant (armoire).")]
        public Transform door2;
        public Vector3 door2OpenEuler = new(0f, 100f, 0f);

        /// <summary>Numéro de la cachette (ordre dans LevelLayout), partagé sur le réseau.</summary>
        public int Index { get; set; } = -1;

        Quaternion _doorClosed, _door2Closed;
        bool _wasOccupied;
        float _movedAt = -100f;
        float _open;

        /// <summary>La vue de celui qui est caché : le même point pour tous, la tête un peu relevée au ras du sol ou dans un recoin.</summary>
        public Quaternion ViewRotation => viewPoint.rotation * Quaternion.Euler(Style switch { Kind.Dessous or Kind.Nappe => -3f, Kind.Recoin => -5f, _ => 0f }, 0f, 0f);

        static float Slide(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

        /// <summary>Ouverture de la porte (0 à 1), « t » secondes après que quelqu'un entre ou sorte (calé sur les sons).</summary>
        float DoorAt(float t, bool enters)
        {
            if (!enters) return Slide(t, 0f, 0.25f) * (1f - Slide(t, 0.55f, 0.85f));
            if (Style != Kind.Frigo) return Slide(t, 0f, 0.25f) * (1f - Slide(t, 0.85f, 1.15f));
            float slam = Mathf.InverseLerp(0.86f, 1.1f, t);
            return Slide(t, 0.1f, 0.5f) * (1f - slam * slam); // le joint colle, puis la porte lourde claque à 1,10 s
        }

        void Awake()
        {
            if (door != null) _doorClosed = door.localRotation;
            if (door2 != null) _door2Closed = door2.localRotation;
        }

        bool _settled;

        void Update()
        {
            if (door == null) return;
            bool occupied = IsOccupied;
            if (occupied != _wasOccupied) _movedAt = Time.time; // on ouvre, on entre (ou sort), on referme
            _wasOccupied = occupied;
            float k = _open = Mathf.MoveTowards(_open, DoorAt(Time.time - _movedAt, occupied), Time.deltaTime * 9f);
            // Porte au repos : rien à refaire.
            if (_settled && !occupied && k <= 0f) return;
            _settled = !occupied && k <= 0f;
            door.localRotation = Quaternion.Slerp(_doorClosed, _doorClosed * Quaternion.Euler(doorOpenEuler), k);
            if (door2 != null) door2.localRotation = Quaternion.Slerp(_door2Closed, _door2Closed * Quaternion.Euler(door2OpenEuler), k);
        }

        public static HidingSpot Get(int index)
        {
            var layout = LevelLayout.Instance;
            if (layout == null || layout.hidingSpots == null || index < 0 || index >= layout.hidingSpots.Length) return null;
            return layout.hidingSpots[index];
        }

        public bool IsOccupied
        {
            get
            {
                int index = Index;
                foreach (var p in PlayerNetwork.All) if (p.Value != null && p.Value.HidingSpotIndex.Value == index) return true;
                return false;
            }
        }

        public string GetPrompt(PlayerNetwork player)
        {
            if (player.IsHidden || Index < 0) return null;
            return IsOccupied ? "Quelqu'un est déjà caché ici" : ""; // juste « E »
        }

        public void Interact(PlayerNetwork player)
        {
            if (!IsOccupied && !player.HideMoving) player.EnterHiding(this);
        }
    }
}
