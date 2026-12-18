using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>Un tiroir du meuble à tiroirs de la salle serveur : il glisse quand quelqu'un l'ouvre (état partagé).</summary>
    public class ServerDrawer : MonoBehaviour, IInteractable
    {
        public int index;
        [Tooltip("Partie qui glisse (façade + caisson + contenu).")]
        public Transform drawer;
        public Vector3 openOffset = new(0.38f, 0f, 0f);
        public AudioSource audioSource;

        Vector3 _closed;
        float _t;
        bool _wasOpen;
        Collider _collider;

        bool IsOpen => GameManager.Instance != null && (GameManager.Instance.ServerDrawersOpen.Value & (1 << index)) != 0;

        void Awake()
        {
            if (drawer != null) _closed = drawer.localPosition;
            _collider = GetComponent<Collider>();
        }

        void Update()
        {
            bool open = IsOpen;
            if (open && !_wasOpen && audioSource != null) audioSource.PlayOneShot(ProceduralAudio.DoorCreak(), 0.45f);
            _wasOpen = open;
            if (_collider != null) _collider.enabled = !open; // ouvert : on vise ce qu'il y a dedans
            if (drawer == null) return;
            _t = Mathf.MoveTowards(_t, open ? 1f : 0f, Time.deltaTime * 2.5f);
            drawer.localPosition = _closed + openOffset * Mathf.SmoothStep(0f, 1f, _t);
        }

        public string GetPrompt(PlayerNetwork player) => IsOpen ? null : "Ouvrir le tiroir";

        public void Interact(PlayerNetwork player) => GameManager.Instance?.OpenServerDrawerRpc(index);
    }

}
