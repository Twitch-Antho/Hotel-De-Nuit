using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Porte de sortie de l'étage (Level 2), en haut de l'escalier du restaurant.
    /// Scellée tant que les 3 bouts de carte ne sont pas trouvés (voyant rouge), puis voyant vert :
    /// on l'ouvre (E) quand tout le monde est près d'elle pour quitter l'étage.
    /// </summary>
    public class ExitDoor : MonoBehaviour, IInteractable
    {
        public Transform leftLeaf;
        public Transform rightLeaf;
        public Renderer statusLamp;
        public Light statusLight;
        public AudioSource audioSource;

        Quaternion _leftClosed, _rightClosed;
        float _open;
        bool _wasOpen;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (leftLeaf != null) _leftClosed = leftLeaf.localRotation;
            if (rightLeaf != null) _rightClosed = rightLeaf.localRotation;
        }

        static int Found(GameManager gm) =>
            gm.MapPieces.Value + PlayerNetwork.All.Values.Where(p => !p.IsDead).Sum(p => p.Inventory.MapPieces.Value);

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.ExitDoorOpen.Value;
            if (open && !_wasOpen && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.DoorCreak(), 1f);
            _wasOpen = open;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 1.2f);
            float eased = Mathf.SmoothStep(0f, 1f, _open);
            if (leftLeaf != null) leftLeaf.localRotation = _leftClosed * Quaternion.Euler(0f, -100f * eased, 0f);
            if (rightLeaf != null) rightLeaf.localRotation = _rightClosed * Quaternion.Euler(0f, 100f * eased, 0f);

            bool ready = gm != null && Found(gm) >= gm.MapPiecesRequired;
            var color = ready ? new Color(0.2f, 1f, 0.35f) : new Color(1f, 0.15f, 0.1f);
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
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.ExitDoorOpen.Value) return null;
            int found = Found(gm);
            return found < gm.MapPiecesRequired
                ? $"Porte scellée : il faut les {gm.MapPiecesRequired} bouts de carte ({found}/{gm.MapPiecesRequired})"
                : !string.IsNullOrEmpty(LevelLayout.Instance.exitHint) ? LevelLayout.Instance.exitHint
                : "Ouvrir la porte et quitter l'étage (tout le monde en haut de l'escalier, chariot en bas)";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.RequestExitDoorRpc();
    }
}
