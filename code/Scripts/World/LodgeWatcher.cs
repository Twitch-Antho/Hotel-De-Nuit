using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Image forte du Level 9 : les loges de la salle sont vides. Mais si un joueur reste plus de 3 s devant la vitre de la
    /// cabine, une lueur monte dans une loge, en face : quelqu'un y est assis, et tourne vers lui un visage tout blanc.
    /// Dès que le joueur se détourne, plus personne. Effet à l'écran de ce joueur seulement.
    /// </summary>
    public class LodgeWatcher : MonoBehaviour
    {
        public GameObject body;
        public Transform head;
        public Renderer face;
        public Light glow;
        public float patience = 3f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color White = new(0.82f, 0.88f, 0.94f); // #E8EEF2
        MaterialPropertyBlock _block;
        float _waited, _shown, _turn, _intensity;
        Quaternion _rest;

        /// <summary>Le guetteur est-il visible en ce moment (pour les essais) ?</summary>
        public bool Visible => _shown > 0.9f;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _rest = head.localRotation;
            _intensity = glow.intensity;
            body.SetActive(false);
            glow.enabled = false;
        }

        void Update()
        {
            var me = PlayerNetwork.Local;
            var visuals = CinemaVisuals.Instance;
            bool looking = false;
            if (me != null && !me.IsDead && me.cameraRoot != null && visuals != null && visuals.cabinWindow != null)
            {
                var toGlass = visuals.cabinWindow.position - me.cameraRoot.position;
                looking = toGlass.magnitude < 2.2f && Vector3.Angle(me.cameraRoot.forward, toGlass) < 70f;
            }
            _waited = looking ? _waited + Time.deltaTime : 0f;
            bool show = _waited > patience;
            if (!show && _shown <= 0f) return;
            _shown = Mathf.MoveTowards(_shown, show ? 1f : 0f, Time.deltaTime * (show ? 0.7f : 5f));
            // La lueur d'abord, de profil ; puis la tête pivote d'un coup.
            _turn = show && _waited > patience + 2f ? Mathf.MoveTowards(_turn, 1f, Time.deltaTime * 3.5f) : show ? _turn : 0f;
            bool on = _shown > 0.01f;
            if (body.activeSelf != on) body.SetActive(on);
            glow.enabled = on;
            glow.intensity = _intensity * _shown;
            if (me != null && me.cameraRoot != null)
            {
                var at = Quaternion.LookRotation(me.cameraRoot.position - head.position);
                head.rotation = Quaternion.Slerp(head.parent.rotation * _rest, at, Mathf.SmoothStep(0f, 1f, _turn));
            }
            _block.SetColor(Emission, White * (_shown * (0.5f + _turn * 4f)));
            face.SetPropertyBlock(_block);
        }
    }
}
