using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Tiroir fermé à clé (Étage 5 : sous l'établi de la remise, il cache la Graine de Lune 2).
    /// Sans la clé : il résiste (petit bruit). Avec la clé (DrawerKey du même identifiant) : il glisse et s'ouvre.
    /// Aperçu de la mise à jour : l'état est local ; il sera partagé par le GameManager à l'intégration.
    /// </summary>
    public class LockedDrawer : MonoBehaviour, IInteractable
    {
        public string keyId = "etabli";
        public string drawerName = "le tiroir de l'établi";
        [Tooltip("Partie qui glisse (façade + caisson).")]
        public Transform drawer;
        [Tooltip("Déplacement local du tiroir une fois ouvert.")]
        public Vector3 openOffset = new(0f, 0f, -0.4f);
        public AudioSource audioSource;

        bool _open;

        public bool IsOpen => _open;
        float _t;
        Vector3 _closed;

        Collider _collider;

        void Awake()
        {
            if (drawer != null) _closed = drawer.localPosition;
            _collider = GetComponent<Collider>();
        }

        void Update()
        {
            if (drawer == null) return;
            // Ouvert : on vise ce qu'il y a dedans (la graine), plus la façade.
            if (_open && _collider != null && _collider.enabled) _collider.enabled = false;
            _t =Mathf.MoveTowards(_t, _open ? 1f : 0f, Time.deltaTime * 2f);
            drawer.localPosition = _closed + openOffset * Mathf.SmoothStep(0f, 1f, _t);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            if (_open) return null;
            return DrawerKey.Has(keyId) ? "Ouvrir " + drawerName + " avec la clé" : char.ToUpper(drawerName[0]) + drawerName.Substring(1) + " est fermé à clé";
        }

        public void Interact(PlayerNetwork player)
        {
            if (audioSource != null) audioSource.PlayOneShot(ProceduralAudio.DoorCreak(), DrawerKey.Has(keyId) ? 0.6f : 0.25f);
            if (DrawerKey.Has(keyId)) _open = true;
        }
    }
}
