using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Porte de la lingerie (Level 3) : la prison de la Femme de Ménage.
    /// Fermée à clé quand un joueur est enfermé : la clé de la lingerie l'ouvre de l'extérieur,
    /// ou la Femme de Ménage l'ouvre elle-même quelques secondes quand elle revient déposer du linge.
    /// Ce composant est sur le pivot (gonds) ; le battant enfant porte le collider.
    /// </summary>
    public class LaundryDoor : MonoBehaviour, IInteractable
    {
        public Vector3 openEuler = new(0f, -95f, 0f);
        public AudioSource audioSource;
        public Renderer lockLamp;
        [Tooltip("Nom affiché : « la lingerie », « le camion »...")]
        public string doorName = "la lingerie";

        Quaternion _closed;
        float _open;
        bool _wasOpen;
        MaterialPropertyBlock _block;

        void Awake() => _closed = transform.localRotation;

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.LaundryDoorOpen.Value;
            if (open != _wasOpen && audioSource != null)
                audioSource.PlayOneShot(open ? ProceduralAudio.DoorCreak() : ProceduralAudio.DoorClose(), 0.9f);
            _wasOpen = open;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 2.5f);
            transform.localRotation = Quaternion.Slerp(_closed, _closed * Quaternion.Euler(openEuler), Mathf.SmoothStep(0f, 1f, _open));

            if (lockLamp == null) return;
            bool locked = gm != null && gm.LaundryLocked.Value;
            var color = locked ? new Color(1f, 0.1f, 0.05f) : new Color(0.3f, 0.25f, 0.2f);
            _block ??= new MaterialPropertyBlock();
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_EmissionColor", locked ? color * 3f : Color.black);
            lockLamp.SetPropertyBlock(_block);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return null;
            if (gm.LaundryLocked.Value)
            {
                var layout = LevelLayout.Instance;
                if (layout.laundryBounds.Contains(player.transform.position)) return "Fermée...";
                if (layout.prisonOpensFromOutside) return "Ouvrir " + doorName + " (quelqu'un est enfermé dedans !)";
                return player.Inventory.LaundryKeys.Value > 0 ? "Ouvrir " + doorName + " avec la clé" : "Fermée à clé (il faut la clé)";
            }
            return gm.LaundryDoorOpen.Value ? "Fermer la porte" : "Ouvrir la porte de " + doorName;
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.ToggleLaundryDoorRpc();
    }
}
