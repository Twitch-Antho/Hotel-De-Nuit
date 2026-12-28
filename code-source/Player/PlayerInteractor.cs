using HotelDeNuit.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Regarde ce qui est devant le joueur local et affiche « [E] ... ».
    /// E déclenche l'action (ramasser, pousser le chariot, levier, porte, boutique...).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public float reach = 3f;

        public string CurrentPrompt { get; private set; }

        /// <summary>Ce que le joueur vise (null : rien).</summary>
        public IInteractable Target { get; private set; }

        PlayerNetwork _player;

        void Awake() => _player = GetComponent<PlayerNetwork>();

        void Update()
        {
            CurrentPrompt = null;
            Target = null;
            if (!_player.IsSpawned || !_player.IsOwner || _player.IsDead || _player.Controller.inputLocked || _player.HideMoving && !_player.IsHidden) return;

            if (_player.IsHidden)
            {
                CurrentPrompt = _player.HideMoving ? null : ""; // « E » suffit
                if (!_player.HideMoving && KeyBindings.Pressed(GameAction.Utiliser)) _player.LeaveHiding();
                return;
            }

            IInteractable target = FindTarget(_player.cameraRoot);

            // En poussant le chariot, E le lâche même si on regarde ailleurs.
            var cart = Cart.Instance;
            if (target == null && cart != null && cart.PusherId.Value == _player.OwnerClientId)
                target = cart;

            Target = target;
            if (target == null) return;
            CurrentPrompt = target.GetPrompt(_player);
            if (CurrentPrompt == null) return;
            if (KeyBindings.Pressed(GameAction.Utiliser)) target.Interact(_player);
        }

        readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>
        /// Visée tolérante : un « gros rayon » (sphère) trouve l'objet le plus proche du centre de l'écran,
        /// même si on ne vise pas pile dessus. Un mur entre le joueur et l'objet bloque toujours.
        /// </summary>
        IInteractable FindTarget(Transform cam)
        {
            // Le chariot qu'on pousse ne gêne pas : on vise à travers lui (ouvrir la porte devant soi, sans le lâcher).
            var cart = Cart.Instance;
            var pushed = cart != null && cart.PusherId.Value == _player.OwnerClientId ? cart.transform : null;
            float reach = pushed != null ? this.reach + 0.7f : this.reach;

            // 1) Visée exacte d'abord.
            if (Physics.Raycast(cam.position, cam.forward, out var hit, reach, ~0, QueryTriggerInteraction.Collide) && (pushed == null || !hit.collider.transform.IsChildOf(pushed)))
            {
                var direct = hit.collider.GetComponentInParent<IInteractable>();
                if (direct != null && !(pushed != null && direct is HotelRoomDoor { IsOpen: true }) && direct.GetPrompt(_player) != null) return direct;
            }

            // 2) Sinon, le plus proche du centre de la vue dans un cône étroit.
            IInteractable best = null;
            float bestScore = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(cam.position, 0.35f, cam.forward, _hits, reach, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var col = _hits[i].collider;
                if (col == null || col.transform.IsChildOf(_player.transform) || pushed != null && col.transform.IsChildOf(pushed)) continue;
                var candidate = col.GetComponentInParent<IInteractable>();
                if (candidate == null || pushed != null && candidate is HotelRoomDoor { IsOpen: true } || candidate.GetPrompt(_player) == null) continue;

                var toTarget = col.bounds.center - cam.position;
                float angle = Vector3.Angle(cam.forward, toTarget);
                if (angle > 25f || toTarget.magnitude > reach + 0.5f) continue;

                // Rien de solide entre nous et l'objet ?
                if (Physics.Raycast(cam.position, toTarget.normalized, out var block, toTarget.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && !block.collider.transform.IsChildOf(((Component)candidate).transform) && block.collider != col
                    && !block.collider.transform.IsChildOf(_player.transform) && !(pushed != null && block.collider.transform.IsChildOf(pushed) && candidate is HotelRoomDoor or ExitDoor))
                    continue;

                if (angle < bestScore)
                {
                    bestScore = angle;
                    best = candidate;
                }
            }
            return best;
        }
    }
}
