using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Porte de l'hôtel, au spawn : l'ouvrir lance la fouille. Ouverte pendant l'exploration.</summary>
    public class HotelDoor : MonoBehaviour, IInteractable
    {
        Collider _collider;
        Renderer[] _renderers;

        void Awake()
        {
            _collider = GetComponent<Collider>();
            _renderers = GetComponentsInChildren<Renderer>();
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.Phase.Value == GamePhase.Exploration;
            if (_collider.enabled == !open) return;
            _collider.enabled = !open;
            foreach (var r in _renderers) r.enabled = !open;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Lobby) return null;
            return $"Ouvrir l'hôtel et commencer la fouille (étage {gm.Level.Value})";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.RequestStartFloorRpc();
    }
}
