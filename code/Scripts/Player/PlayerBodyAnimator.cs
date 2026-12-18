using HotelDeNuit.Monsters;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Anime le corps du récupérateur (squelette HumanRig) d'après son vrai déplacement : il marche ou court
    /// à la vitesse où il avance (chez tous les joueurs, la position venant du réseau), sa tête suit son regard,
    /// et il tient sa lampe torche devant lui, bras tendu, quand elle est allumée.
    /// </summary>
    [RequireComponent(typeof(PlayerNetwork))]
    public class PlayerBodyAnimator : MonoBehaviour
    {
        public HumanRig rig;
        [Tooltip("La lampe torche tenue en main (visible quand elle est allumée).")]
        public GameObject handTorch;

        PlayerNetwork _player;
        Vector3 _last;
        float _speed, _hold, _ko;
        Vector3? _koHome;

        void Awake()
        {
            _player = GetComponent<PlayerNetwork>();
            _last = transform.position;
        }

        void LateUpdate()
        {
            if (rig == null) return;
            var position = transform.position;
            var delta = position - _last;
            delta.y = 0f;
            _last = position;
            float distance = delta.magnitude;
            if (distance > 1.5f) distance = 0f; // téléporté (spawn, boutique) : pas un pas de géant
            float speed = Mathf.Min(distance / Mathf.Max(Time.deltaTime, 0.0001f), 8f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-10f * Time.deltaTime));
            // K.O. en duel : assis par terre, sonné, la tête qui tombe.
            bool ko = _player.DuelKo;
            _ko = Mathf.MoveTowards(_ko, ko ? 1f : 0f, Time.deltaTime * 5f);
            if (_ko > 0f || _koHome.HasValue)
            {
                _koHome ??= rig.transform.localPosition;
                rig.transform.localPosition = _koHome.Value + Vector3.down * (0.76f * _ko);
                if (_ko <= 0f) _koHome = null;
            }
            rig.Animate(_player.IsSeated || ko ? RigPose.Passager : RigPose.Marche, _speed, distance);
            if (_ko > 0f)
            {
                // Les jambes allongées devant lui, le buste affaissé, la tête qui dodeline.
                rig.kneeL.localRotation = Quaternion.Slerp(rig.kneeL.localRotation, Quaternion.Euler(6f, 0f, 0f), _ko);
                rig.kneeR.localRotation = Quaternion.Slerp(rig.kneeR.localRotation, Quaternion.Euler(14f, 0f, 0f), _ko);
                rig.torso.localRotation = Quaternion.Slerp(rig.torso.localRotation, Quaternion.Euler(16f, 0f, 0f), _ko);
                rig.head.localRotation = Quaternion.Slerp(rig.head.localRotation, Quaternion.Euler(26f, 0f, Mathf.Sin(Time.time * 4f) * 16f), _ko);
            }

            // Le regard : la tête suit la caméra (inclinaison synchronisée par le réseau).
            var cam = _player.cameraRoot;
            if (cam != null && !ko) rig.LookAt(cam.position + cam.forward * 5f, 1f);

            // La lampe tenue devant lui quand elle est allumée.
            bool lamp = _player.FlashlightOn.Value && !_player.IsDead && !ko;
            _hold = Mathf.MoveTowards(_hold, lamp ? 1f : 0f, Time.deltaTime * 4f);
            rig.HoldForward(_hold, _player.Pitch.Value);
            if (handTorch != null && handTorch.activeSelf != _hold > 0.5f) handTorch.SetActive(_hold > 0.5f);
        }
    }
}
