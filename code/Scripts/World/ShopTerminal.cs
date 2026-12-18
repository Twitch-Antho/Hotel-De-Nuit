using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Comptoir de la boutique : ouvre le menu d'achat.
    /// Les articles exposés sur le comptoir ont leurs propres colliders et cachaient le comptoir à la visée :
    /// une zone de visée (trigger) englobe donc le comptoir ET ses articles.
    /// </summary>
    public class ShopTerminal : MonoBehaviour, IInteractable
    {
        [Tooltip("Taille de la zone de visée en mètres (comptoir + articles posés dessus).")]
        public Vector3 aimZone = new(7.6f, 2.1f, 1.8f);
        [Tooltip("Hauteur du centre de la zone de visée au-dessus du sol.")]
        public float aimZoneHeight = 1.05f;

        void Awake()
        {
            var zone = new GameObject("Zone de visée (boutique)");
            zone.transform.SetParent(transform, false);
            var box = zone.AddComponent<BoxCollider>();
            box.isTrigger = true;
            var s = transform.lossyScale;
            float groundY = transform.position.y - s.y * 0.5f;
            box.size = new Vector3(aimZone.x / Mathf.Max(s.x, 0.01f), aimZone.y / Mathf.Max(s.y, 0.01f), aimZone.z / Mathf.Max(s.z, 0.01f));
            box.center = new Vector3(0f, (groundY + aimZoneHeight - transform.position.y) / Mathf.Max(s.y, 0.01f), 0f);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Boutique) return null;
            return "Acheter";
        }

        public void Interact(PlayerNetwork player) => player.hud.OpenShop();
    }
}
