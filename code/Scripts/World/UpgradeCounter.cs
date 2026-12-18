using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Comptoir des améliorations (boutique). Entravé de grosses chaînes et d'un cadenas tant que l'équipe
    /// n'a pas réussi l'étage 3 ; ensuite les chaînes tombent et le comptoir ouvre la fenêtre des améliorations.
    /// </summary>
    public class UpgradeCounter : MonoBehaviour, IInteractable
    {
        [Tooltip("Chaînes et cadenas (cachés une fois le comptoir débloqué).")]
        public GameObject chains;
        [Tooltip("Lumière qui s'allume au-dessus du comptoir quand il est débloqué.")]
        public Light unlockedLight;
        public AudioSource audioSource;

        bool _wasUnlocked;
        bool _initialized;

        void Update()
        {
            var gm = GameManager.Instance;
            bool unlocked = gm != null && gm.UpgradesUnlocked;
            if (_initialized && unlocked == _wasUnlocked) return;
            // Les chaînes tombent avec un bruit métallique (pas au tout premier affichage).
            if (_initialized && unlocked && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.Clang(), 0.9f);
            _initialized = true;
            _wasUnlocked = unlocked;
            if (chains != null) chains.SetActive(!unlocked);
            if (unlockedLight != null) unlockedLight.enabled = unlocked;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Boutique) return null;
            return gm.UpgradesUnlocked
                ? "Améliorations de l'équipe"
                : $"Comptoir enchaîné : réussis l'étage {Upgrades.UnlockFloor} pour l'ouvrir";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.UpgradesUnlocked) player.hud.OpenUpgrades();
        }
    }
}
