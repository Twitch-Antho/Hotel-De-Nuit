using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>La clé du balcon, accrochée au costume du Maître de Cérémonie.</summary>
    public class BalconyKey : MonoBehaviour, IInteractable
    {
        public GameObject visual;
        Collider _collider;

        void Awake() => _collider = GetComponent<Collider>();

        bool Taken
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.Phase.Value == GamePhase.Exploration && gm.BalconyKeyTaken.Value;
            }
        }

        void Update()
        {
            bool taken = Taken;
            if (visual != null && visual.activeSelf == taken) visual.SetActive(!taken);
            if (_collider != null) _collider.enabled = !taken;
        }

        public string GetPrompt(PlayerNetwork player) => Taken || GameManager.Instance == null ? null : "Décrocher la clé du balcon";

        public void Interact(PlayerNetwork player) => GameManager.Instance?.TakeBalconyKeyRpc();
    }

}
