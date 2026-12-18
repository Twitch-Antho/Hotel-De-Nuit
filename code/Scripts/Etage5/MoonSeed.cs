using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Etage5
{
    /// <summary>
    /// Graine de Lune posée dans le niveau (statue du labyrinthe, tiroir de la remise, nid de la Fleur-Gueule).
    /// E pour la prendre ; elle disparaît tant qu'un joueur la porte, et revient à sa place s'il meurt.
    /// </summary>
    public class MoonSeed : MonoBehaviour, IInteractable
    {
        [Tooltip("Numéro de la graine (0, 1 ou 2).")]
        public int index;

        Renderer[] _renderers;
        Light[] _lights;
        Collider _collider;
        bool _shown = true;

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _lights = GetComponentsInChildren<Light>(true);
            _collider = GetComponent<Collider>();
        }

        void Update()
        {
            var game = Etage5Game.Instance;
            bool show = game == null || game.SeedState(index) == Etage5Game.InPlace;
            if (show == _shown) return;
            _shown = show;
            foreach (var r in _renderers) r.enabled = show;
            foreach (var l in _lights) l.enabled = show;
            if (_collider != null) _collider.enabled = show;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var game = Etage5Game.Instance;
            if (game == null || game.SeedState(index) != Etage5Game.InPlace || game.Outcome.Value != 0) return null;
            // Dans un tiroir fermé à clé : impossible de l'attraper tant qu'il n'est pas ouvert.
            var drawer = GetComponentInParent<LockedDrawer>();
            if (drawer != null && !drawer.IsOpen) return null;
            return "Prendre la Graine de Lune";
        }

        public void Interact(PlayerNetwork player) => Etage5Game.Instance?.TakeSeedRpc(index);
    }
}
