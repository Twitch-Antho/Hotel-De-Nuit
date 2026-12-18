using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Une clé de voiture accrochée au tableau de la guérite du gardien (Level 6), avec l'étiquette de sa plaque.
    /// E : on la prend (pour toute l'équipe), le coffre de cette voiture peut être ouvert.
    /// </summary>
    public class CarKey : MonoBehaviour, IInteractable
    {
        public int carIndex;
        public string plate;
        [Tooltip("La clé et son étiquette (cachées une fois prises).")]
        public GameObject visual;

        Collider _collider;

        void Awake() => _collider = GetComponent<Collider>();

        bool Taken
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && (gm.CarKeysTaken.Value & (1UL << carIndex)) != 0;
            }
        }

        void Update()
        {
            bool taken = Taken;
            if (visual != null && visual.activeSelf == taken) visual.SetActive(!taken);
            if (_collider != null) _collider.enabled = !taken;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || Taken) return null;
            return "Prendre la clé de la voiture " + plate;
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.TakeCarKeyRpc(carIndex);
    }
}
