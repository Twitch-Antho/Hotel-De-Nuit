using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Tableau électrique : pendant une coupure de courant, on y met un fusible (E) pour rallumer.
    /// Son voyant est vert quand le courant passe, rouge clignotant pendant une coupure.
    /// </summary>
    public class FuseBox : MonoBehaviour, IInteractable
    {
        public Renderer statusLamp;
        public Light statusLight;

        MaterialPropertyBlock _block;

        void Update()
        {
            var gm = GameManager.Instance;
            bool on = gm == null || gm.PowerOn.Value;
            var color = on ? new Color(0.2f, 1f, 0.3f) : (Mathf.Repeat(Time.time, 0.8f) < 0.4f ? new Color(1f, 0.1f, 0.05f) : new Color(0.2f, 0.02f, 0.01f));
            _block ??= new MaterialPropertyBlock();
            if (statusLamp != null)
            {
                _block.SetColor("_BaseColor", color);
                _block.SetColor("_EmissionColor", color * 3f);
                statusLamp.SetPropertyBlock(_block);
            }
            if (statusLight != null) statusLight.color = color;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.PowerOn.Value) return null;
            return player.Inventory.Fuses.Value > 0
                ? "Réarmer le tableau électrique (utilise un fusible)"
                : "Courant coupé : il faut un fusible";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.RestorePowerRpc();
    }
}
