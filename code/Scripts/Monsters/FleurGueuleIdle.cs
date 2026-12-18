using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Animation d'attente de la Fleur-Gueule (Étage 5, aperçu de la mise à jour) :
    /// elle respire (les pétales s'ouvrent et se ferment), se balance, et tourne lentement
    /// la tête vers la caméra quand elle est proche. Pas encore d'IA : voir le message pour Claude Code.
    /// </summary>
    public class FleurGueuleIdle : MonoBehaviour
    {
        public Transform head;
        public Transform[] petals;
        public float breathSpeed = 1.3f;
        [Tooltip("Ouverture des pétales (degrés) : fermée → ouverte.")]
        public Vector2 petalAngles = new(-10f, 22f);
        public float lookRange = 9f;

        Quaternion _headRest;
        float _lunge;

        void Awake()
        {
            if (head != null) _headRest = head.localRotation;
        }

        /// <summary>Elle se jette en avant pour mordre (la tête plonge vers sa proie).</summary>
        public void Lunge() => _lunge = 1f;

        void Update()
        {
            float t = Time.time;
            float open = 0.5f + 0.5f * Mathf.Sin(t * breathSpeed);
            for (int i = 0; i < petals.Length; i++)
                petals[i].localRotation = Quaternion.Euler(Mathf.Lerp(petalAngles.x, petalAngles.y, open) + Mathf.Sin(t * 3f + i) * 4f, 0f, 0f);

            _lunge = Mathf.MoveTowards(_lunge, 0f, Time.deltaTime * 2.5f);
            float lean = Mathf.Sin(_lunge * Mathf.PI) * 28f; // aller-retour en 0,4 s
            transform.localRotation = Quaternion.Euler(lean, transform.localEulerAngles.y, Mathf.Sin(t * 0.9f) * 1.7f);

            if (head == null) return;
            var cam = Camera.main;
            Quaternion target = _headRest;
            if (cam != null && Vector3.Distance(cam.transform.position, head.position) < lookRange)
            {
                // Elle « vise » la caméra avec sa gueule (axe Y local de la tête).
                Vector3 toCam = (cam.transform.position - head.position).normalized;
                Quaternion aim = Quaternion.FromToRotation(head.parent.TransformDirection(_headRest * Vector3.up), toCam);
                target = Quaternion.Inverse(head.parent.rotation) * aim * head.parent.rotation * _headRest;
                target = Quaternion.Slerp(_headRest, target, 0.6f);
            }
            head.localRotation = Quaternion.Slerp(head.localRotation, target, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
        }
    }
}
