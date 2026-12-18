using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Coffre, malle, coffre-fort, valise... qu'on ouvre avec E (ça grince : un peu de bruit).
    /// Les bouts de carte sont cachés dedans ; certains contiennent aussi du butin, d'autres rien.
    /// L'état ouvert/fermé est partagé par le GameManager (liste OpenedContainers).
    /// </summary>
    public class LootContainer : MonoBehaviour, IInteractable
    {
        [Tooltip("Nom affiché : « Ouvrir le coffre ».")]
        public string containerName = "le coffre";
        [Tooltip("Partie mobile (couvercle ou porte), tournée autour de son pivot à l'ouverture.")]
        public Transform lid;
        public Vector3 lidOpenEuler = new(-110f, 0f, 0f);
        [Tooltip("Où l'objet caché apparaît (à l'intérieur).")]
        public Transform itemPoint;
        [Tooltip("Ce coffre est dans la salle du piano (un bout de carte y est toujours caché).")]
        public bool inPianoRoom;
        [Tooltip("Ce coffre est dans une pièce verrouillée (on n'y met jamais de clé).")]
        public bool behindLockedDoor;
        [Tooltip("Ce coffre est dans une chambre bonus (condamnée tant que l'amélioration « Plan agrandi » n'est pas achetée).")]
        public bool bonusRoom;
        [Tooltip("Level 6 : la voiture à qui appartient ce rangement (boîte à gants, coffre).")]
        public ParkedCar car;
        [Tooltip("Level 6 : coffre de voiture fermé à clé (clé du tableau du gardien, ou pied de biche).")]
        public bool carTrunk;

        /// <summary>Numéro du contenant (ordre dans LevelLayout), partagé sur le réseau.</summary>
        public int Index { get; set; } = -1;

        /// <summary>Coffre de voiture dont la clé n'est pas au tableau : seul le pied de biche l'ouvre.</summary>
        public bool NeedsCrowbar => carTrunk && car != null && !car.keyOnBoard;

        public string LockedText => NeedsCrowbar ? "Fermé : il faut un pied de biche" : $"Fermé : la clé {car.plate} est à la guérite";

        Collider _collider;
        Quaternion _closedRotation;
        float _open;

        void Awake()
        {
            _collider = GetComponent<Collider>();
            if (lid != null) _closedRotation = lid.localRotation;
        }

        public bool IsOpen
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.OpenedContainers.Contains(Index);
            }
        }

        void Update()
        {
            bool open = IsOpen;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 2.5f);
            if (lid != null) lid.localRotation = Quaternion.Slerp(_closedRotation, _closedRotation * Quaternion.Euler(lidOpenEuler), _open);
            // Ouvert : on peut viser l'objet à l'intérieur.
            if (_collider != null) _collider.enabled = !open;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || IsOpen) return null;
            if (carTrunk && car != null)
            {
                if (car.HasKey) return $"Ouvrir le coffre avec la clé ({car.plate})";
                if (player != null && player.Inventory.Has(ItemType.PiedDeBiche)) return $"Forcer le coffre de la {car.plate} au pied de biche";
                return LockedText;
            }
            return "Ouvrir " + containerName;
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.OpenContainerRpc(Index);
    }
}
