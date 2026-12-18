using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Vue partagée (humains, gardes, caméras du Level 4) : un cône devant les yeux, et rien entre les deux.
    /// Un joueur caché (armoire, sous un lit) ou mort n'est jamais vu.
    /// </summary>
    public static class Vision
    {
        public static bool CanSee(Vector3 eye, Vector3 forward, PlayerNetwork player, float range, float halfAngle)
        {
            if (player == null || player.IsDead || player.IsHidden) return false;
            var target = player.cameraRoot != null ? player.cameraRoot.position : player.transform.position + Vector3.up * 1.5f;
            var toPlayer = target - eye;
            float distance = toPlayer.magnitude;
            if (distance > range || distance < 0.01f) return false;
            if (Vector3.Angle(forward, toPlayer) > halfAngle) return false;
            // Un objet entre les deux (mur, porte, meuble) cache le joueur.
            if (Physics.Raycast(eye, toPlayer / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player.transform);
            return true;
        }

        /// <summary>Le joueur visible le plus proche (ou null).</summary>
        public static PlayerNetwork Closest(Vector3 eye, Vector3 forward, float range, float halfAngle)
        {
            PlayerNetwork best = null;
            float bestDistance = float.MaxValue;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (!CanSee(eye, forward, p, range, halfAngle)) continue;
                float d = (p.transform.position - eye).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = p; }
            }
            return best;
        }
    }
}
