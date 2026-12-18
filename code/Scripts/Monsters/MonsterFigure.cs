using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Le corps d'un monstre du parking (Level 6) : soit le modèle Mixamo de Claude Design (Animator : paramètres
    /// Speed, Etat, Frappe), soit la silhouette provisoire faite par code (HumanRig). Le monstre lui donne sa pose,
    /// son état et sa vitesse à chaque frame ; la vitesse est mesurée ici d'après le déplacement.
    /// En plus de l'animation : tête inclinée par le code (Passagers), arrêt net et marche saccadée « vieille
    /// pellicule » (Gardien), avant-bras allongés, plusieurs variantes de modèle (homme / femme) et une teinte par client.
    /// </summary>
    public class MonsterFigure : MonoBehaviour
    {
        [System.Serializable]
        public class Variant
        {
            public GameObject root;
            public Animator animator;
            public HumanRig rig;
            [Tooltip("Morceaux du manteau / de la robe, teintés différemment pour chaque client.")]
            public Renderer[] tint;
        }

        [Tooltip("Le modèle Mixamo, s'il a été livré (sinon null).")]
        public Animator animator;
        [Tooltip("La silhouette provisoire (cachée quand le modèle Mixamo est là).")]
        public HumanRig rig;
        [Tooltip("Pivot du corps (pour l'asseoir, le pencher...).")]
        public Transform body;
        [Tooltip("Variantes du modèle (vide = un seul modèle).")]
        public Variant[] variants;
        [Tooltip("Longueur des avant-bras du modèle Mixamo (1 = normale ; Gardien : 1,15).")]
        public float forearmScale = 1f;

        [Header("Réglé par le monstre")]
        [Tooltip("Inclinaison de la tête ajoutée à l'animation (degrés : vers le bas, sur le côté).")]
        public float headPitch, headRoll;
        [Tooltip("Figé net dans sa pose (le Gardien dans la lumière).")]
        public bool frozen;
        [Tooltip("Mouvement saccadé : pose tenue un instant puis rattrapée (images par seconde).")]
        public float jerkyFps;

        Vector3 _last;
        bool _started;
        int _drivenFrame = -1;
        float _jerkTimer, _jerkDistance;
        Transform _head;

        /// <summary>Vitesse au sol mesurée à la dernière frame (m/s).</summary>
        public float Speed { get; private set; }

        void Start()
        {
            if (animator != null && forearmScale != 1f)
                foreach (var bone in new[] { HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm })
                {
                    var t = animator.GetBoneTransform(bone);
                    if (t != null) t.localScale = Vector3.one * forearmScale;
                }
        }

        /// <summary>Garde une seule variante (choisie d'après « index ») et teinte son manteau ou sa robe.</summary>
        public void SelectVariant(int index, Color tint)
        {
            if (variants == null || variants.Length == 0) return;
            var v = variants[Mathf.Abs(index) % variants.Length];
            foreach (var other in variants)
                if (other.root != null) other.root.SetActive(other == v);
            animator = v.animator;
            rig = v.rig;
            _head = null;
            if (v.tint == null) return;
            var block = new MaterialPropertyBlock();
            foreach (var r in v.tint)
            {
                if (r == null) continue;
                r.GetPropertyBlock(block);
                var baseColor = r.sharedMaterial != null && r.sharedMaterial.HasProperty("_BaseColor") ? r.sharedMaterial.GetColor("_BaseColor") : Color.white;
                block.SetColor("_BaseColor", baseColor * tint);
                r.SetPropertyBlock(block);
            }
            Start();
        }

        public void Drive(RigPose pose, int etat)
        {
            var delta = transform.position - _last;
            delta.y = 0f;
            if (!_started) { delta = Vector3.zero; _started = true; }
            _last = transform.position;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            if (speed > 20f) { speed = 0f; delta = Vector3.zero; } // téléportation
            Speed = Mathf.Lerp(Speed, speed, 1f - Mathf.Exp(-Time.deltaTime * 10f));

            if (animator != null)
            {
                animator.SetInteger("Etat", etat);
                animator.SetFloat("Speed", Speed);
                // Figé : l'Animator s'arrête dans la pose exacte. Saccadé : pose tenue, puis rattrapage en accéléré.
                if (frozen) animator.speed = 0f;
                else if (jerkyFps > 0f)
                {
                    _jerkTimer -= Time.deltaTime;
                    if (_jerkTimer <= 0f) _jerkTimer += 1f / jerkyFps;
                    animator.speed = _jerkTimer > 0.5f / jerkyFps ? 0f : 2.5f;
                }
                else animator.speed = 1f;
                _drivenFrame = Time.frameCount;
                return;
            }
            if (rig == null || frozen) return;
            if (jerkyFps > 0f)
            {
                // La silhouette n'avance sa pose que 12 fois par seconde (comme une pellicule qui saute).
                _jerkDistance += delta.magnitude;
                _jerkTimer -= Time.deltaTime;
                if (_jerkTimer > 0f) return;
                _jerkTimer = 1f / jerkyFps;
                rig.Animate(pose, Speed, _jerkDistance);
                _jerkDistance = 0f;
            }
            else rig.Animate(pose, Speed, delta.magnitude);
            _drivenFrame = Time.frameCount;
        }

        /// <summary>Coup porté (le modèle Mixamo joue « Frappe », la silhouette se jette en avant).</summary>
        public void Strike()
        {
            if (animator != null) animator.SetTrigger("Frappe");
            else if (rig != null) rig.Strike();
        }

        /// <summary>Silhouette seulement : bras tendus vers la proie, ou étourdi (0 → 1), à redonner à chaque frame.</summary>
        public void Gesture(float reach, float daze)
        {
            if (animator != null || rig == null) return;
            rig.Reach(reach);
            rig.Daze(daze);
        }

        int _stepsHeard;
        float _stepTimer;

        /// <summary>
        /// Vrai à l'instant où un pied se pose (pour jouer le bruit de pas). Avec un modèle Mixamo, on ne connaît pas cet
        /// instant : un pas toutes les « walkInterval » ou « runInterval » secondes.
        /// </summary>
        public bool StepNow(float walkInterval, float runInterval)
        {
            if (animator == null && rig != null)
            {
                bool landed = rig.StepCount != _stepsHeard;
                _stepsHeard = rig.StepCount;
                return landed && Speed > 0.3f;
            }
            if (Speed < 0.4f) return false;
            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return false;
            _stepTimer = Speed > 2.5f ? runInterval : walkInterval;
            return true;
        }

        /// <summary>Après Drive : tourne la tête vers une cible (silhouette provisoire seulement).</summary>
        public void Look(Vector3 target, float weight)
        {
            if (animator == null && rig != null) rig.LookAt(target, weight);
        }

        void LateUpdate()
        {
            // Tête inclinée par-dessus l'animation (seulement les frames où la pose a été recalculée).
            if (_drivenFrame != Time.frameCount || (headPitch == 0f && headRoll == 0f)) return;
            if (_head == null) _head = animator != null ? animator.GetBoneTransform(HumanBodyBones.Head) : rig != null ? rig.head : null;
            if (_head != null) _head.localRotation *= Quaternion.Euler(headPitch, 0f, headRoll);
        }
    }
}
