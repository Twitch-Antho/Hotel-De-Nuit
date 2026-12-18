using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Vendeur derrière le comptoir de la boutique (décor, local à chaque joueur) : il respire, change d'appui,
    /// suit des yeux le joueur qui approche et lui fait un signe de la main quand il arrive au comptoir.
    /// </summary>
    public class Shopkeeper : MonoBehaviour
    {
        public HumanRig rig;
        [Tooltip("Distance à laquelle il regarde le joueur.")]
        public float lookDistance = 9f;
        [Tooltip("Distance à laquelle il salue.")]
        public float greetDistance = 3.6f;

        bool _near;
        float _waveStart = -100f;

        void Update()
        {
            if (rig == null) return;
            rig.Animate(RigPose.Debout, 0f, 0f);
            var local = PlayerNetwork.Local;
            if (local == null) { rig.LookAt(transform.position + transform.forward * 3f + Vector3.up * 1.6f, 0f); return; }

            var eye = local.transform.position + Vector3.up * 1.6f;
            float distance = Vector3.Distance(local.transform.position, transform.position);
            rig.LookAt(eye, distance < lookDistance ? 1f : 0f);

            // Il salue une fois à chaque fois que le joueur arrive au comptoir.
            bool near = distance < greetDistance;
            if (near && !_near && Time.time - _waveStart > 8f) _waveStart = Time.time;
            _near = near;
            float t = Time.time - _waveStart;
            rig.Wave(t < 0f || t > 2.2f ? 0f : Mathf.Clamp01(Mathf.Min(t, 2.2f - t) * 3f));
        }
    }
}
