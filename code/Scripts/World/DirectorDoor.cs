using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// La porte capitonnée du bureau du directeur (Level 7), fermée par un code à 4 chiffres. Le cadran du
    /// téléphone mural, à côté, sert à le composer (E) une fois les 4 pages du registre trouvées.
    /// Ce composant est sur le cadran ; « leaf » est le battant de la porte.
    /// </summary>
    public class DirectorDoor : MonoBehaviour, IInteractable
    {
        public Transform leaf;
        public Vector3 openEuler = new(0f, -100f, 0f);
        public Transform dial;
        public Renderer lamp;
        public AudioSource audioSource;

        Quaternion _closed;
        float _open, _spin;
        bool _wasOpen;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (leaf != null) _closed = leaf.localRotation;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool open = gm != null && gm.Phase.Value == GamePhase.Exploration && gm.DirectorDoorOpen.Value;
            if (open && !_wasOpen && audioSource != null)
            {
                _spin = 1.6f;
                audioSource.PlayOneShot(DirectionSounds.Plug(), 0.6f);
                audioSource.PlayOneShot(ProceduralAudio.DoorCreak(), 0.9f);
            }
            _wasOpen = open;
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime * 1.2f);
            if (leaf != null) leaf.localRotation = Quaternion.Slerp(_closed, _closed * Quaternion.Euler(openEuler), Mathf.SmoothStep(0f, 1f, _open));
            // Le cadran tourne un instant quand on compose le code.
            _spin = Mathf.Max(0f, _spin - Time.deltaTime);
            if (dial != null && _spin > 0f) dial.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(_spin * 9f) * 400f * Time.deltaTime);

            if (lamp == null) return;
            _block ??= new MaterialPropertyBlock();
            var c = open ? new Color(0.3f, 1f, 0.35f) : new Color(1f, 0.2f, 0.1f);
            _block.SetColor("_BaseColor", c);
            _block.SetColor("_EmissionColor", c * 2f);
            lamp.SetPropertyBlock(_block);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.DirectorDoorOpen.Value) return null;
            return gm.AllRegisterPages
                ? $"Composer le code {gm.KnownCode()} au cadran"
                : $"Bureau du directeur : code à 4 chiffres ({gm.KnownCode()})";
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance.DialDirectorCodeRpc();
    }
}
