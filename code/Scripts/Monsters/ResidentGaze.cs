using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// « Ils vous suivent du regard... quand vous ne les regardez pas. » (planche des Résidents, Claude Design)
    /// Effet LOCAL : chaque joueur voit le sien, rien n'est synchronisé.
    /// 1. Tant que le joueur ne voit pas son visage, la tête du résident tourne lentement vers lui.
    /// 2. Quand le joueur le surprend, la tête reste figée sur lui 1,2 s...
    /// 3. ...puis revient lentement, avec un craquement de nuque.
    /// S'applique après l'animation du squelette (LateUpdate). « Active » est réglé par HumanNPC (couché dans son lit).
    /// </summary>
    public class ResidentGaze : MonoBehaviour
    {
        public Transform head;
        public AudioSource source;
        public bool Active { get; set; }

        public float range = 10f;
        public float maxAngle = 80f;
        public float followSpeed = 0.35f;
        public float frozenTime = 1.2f;
        public float returnSpeed = 0.6f;
        [Range(0f, 0.4f)] public float screenMargin = 0.12f;

        float _w, _frozen;
        bool _wasSeen;
        Vector3 _lastPoint;

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null || head == null) return;
            if (!Active) { _w = 0f; _frozen = 0f; _wasSeen = false; return; }

            var camPos = cam.transform.position;
            bool near = (camPos - head.position).sqrMagnitude < range * range;
            bool seen = near && IsSeen(cam);
            float dt = Time.deltaTime;
            if (seen && !_wasSeen && _w > 0.25f) _frozen = frozenTime; // surpris !
            bool startReturn = false;
            if (!seen)
            {
                _w = Mathf.MoveTowards(_w, near ? 1f : 0f, followSpeed * dt);
                _lastPoint = camPos;
            }
            else if (_frozen > 0f)
            {
                _frozen -= dt; // figé, il te fixe
                if (_frozen <= 0f) startReturn = _w > 0.25f;
            }
            else _w = Mathf.MoveTowards(_w, 0f, returnSpeed * dt);
            if (startReturn) ProceduralAudio.PlayVaried(ProceduralAudio.NeckCrack(), head.position, 0.7f, 1f, 8f);
            _wasSeen = seen;
            if (_w <= 0.001f) return;

            // Du visage actuel (animé) vers le joueur, limité à maxAngle.
            var face = head.forward;
            var toPlayer = (_lastPoint - head.position).normalized;
            Quaternion.FromToRotation(face, toPlayer).ToAngleAxis(out float angle, out var axis);
            if (angle > 180f) angle -= 360f;
            angle = Mathf.Clamp(angle, -maxAngle, maxAngle);
            float eased = _w * _w * (3f - 2f * _w);
            head.rotation = Quaternion.AngleAxis(angle * eased, axis) * head.rotation;
        }

        bool IsSeen(Camera cam)
        {
            var vp = cam.WorldToViewportPoint(head.position);
            if (vp.z <= 0f) return false;
            if (vp.x < screenMargin || vp.x > 1f - screenMargin || vp.y < screenMargin || vp.y > 1f - screenMargin) return false;
            var from = cam.transform.position;
            var dir = head.position - from;
            float distance = dir.magnitude;
            if (distance < 0.3f) return true;
            return !Physics.Raycast(from, dir / distance, distance - 0.25f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
