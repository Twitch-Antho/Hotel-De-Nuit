using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Une des 4 pages arrachées du registre du 13 novembre 1957 (archives, Level 7). E : on la prend ;
    /// chaque page donne une partie du code du bureau du directeur (pour toute l'équipe).
    /// </summary>
    public class RegisterPage : MonoBehaviour, IInteractable
    {
        [Range(0, 2)] public int page;
        public GameObject visual;

        Collider _collider;

        void Awake() => _collider = GetComponent<Collider>();

        bool Taken
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.Phase.Value == GamePhase.Exploration && (gm.RegisterPages.Value & (1 << page)) != 0;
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
            return "Prendre la page du registre du 13 novembre";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.TakeRegisterPageRpc(page);
    }
}
