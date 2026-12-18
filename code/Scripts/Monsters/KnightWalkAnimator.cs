using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Marche lourde du chevalier (le pack n'a pas d'animation) : on balance les cuisses, plie les genoux
    /// et balance les bras selon la distance parcourue. Tourne sur tous les clients (la vitesse vient
    /// du déplacement synchronisé). À l'arrêt, le squelette reprend la pose de la statue.
    /// </summary>
    public class KnightWalkAnimator : MonoBehaviour
    {
        [Tooltip("Longueur d'un pas (m) : un cycle complet = 2 pas.")]
        public float stepLength = 0.7f;
        public float legSwing = 28f;
        public float kneeBend = 40f;
        public float armSwing = 18f;

        /// <summary>Appelé à chaque pas posé au sol (pour le son).</summary>
        public System.Action OnFootstep;

        Transform _thighL, _thighR, _calfL, _calfR, _armL, _armR, _spine;
        Quaternion _thighLRest, _thighRRest, _calfLRest, _calfRRest, _armLRest, _armRRest, _spineRest;
        Vector3 _lastPosition;
        float _phase, _weight;
        int _lastHalf;

        void Awake()
        {
            // Deux squelettes connus : celui du chevalier (Unreal) et celui des gardes (Bodyguards, rig « Kubold »).
            _thighL = Find("thigh_l", "LeftUpLeg"); _thighR = Find("thigh_r", "RightUpLeg");
            _calfL = Find("calf_l", "LeftLeg"); _calfR = Find("calf_r", "RightLeg");
            _armL = Find("upperarm_l", "LeftArm"); _armR = Find("upperarm_r", "RightArm");
            _spine = Find("spine_01", "Spine");
            _thighLRest = Rest(_thighL); _thighRRest = Rest(_thighR);
            _calfLRest = Rest(_calfL); _calfRRest = Rest(_calfR);
            _armLRest = Rest(_armL); _armRRest = Rest(_armR);
            _spineRest = Rest(_spine);
            _lastPosition = transform.position;
        }

        Transform Find(params string[] boneNames)
        {
            var all = GetComponentsInChildren<Transform>(true);
            foreach (var boneName in boneNames)
                foreach (var t in all)
                    if (t.name == boneName || t.name.EndsWith(":" + boneName)) return t;
            return null;
        }

        // Rotation de l'os par rapport au chevalier (indépendante de sa direction).
        Quaternion Rest(Transform bone) => bone == null ? Quaternion.identity : Quaternion.Inverse(transform.rotation) * bone.rotation;

        void Pose(Transform bone, Quaternion rest, float pitch)
        {
            if (bone == null) return;
            bone.rotation = transform.rotation * Quaternion.AngleAxis(pitch * _weight, Vector3.right) * rest;
        }

        void LateUpdate()
        {
            var delta = transform.position - _lastPosition;
            delta.y = 0f;
            _lastPosition = transform.position;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            bool walking = speed > 0.15f && speed < 20f;
            _weight = Mathf.MoveTowards(_weight, walking ? 1f : 0f, Time.deltaTime * 3f);
            if (walking) _phase += delta.magnitude / (stepLength * 2f) * 2f * Mathf.PI;

            float s = Mathf.Sin(_phase);
            // Genou plié quand la jambe revient vers l'avant.
            float kneeL = Mathf.Max(0f, Mathf.Sin(_phase + 1.2f)) * kneeBend;
            float kneeR = Mathf.Max(0f, Mathf.Sin(_phase + Mathf.PI + 1.2f)) * kneeBend;
            // Parents avant enfants (le buste porte les bras, la cuisse porte le mollet).
            Pose(_spine, _spineRest, 4f); // légèrement penché en avant, comme un poids lourd
            Pose(_thighL, _thighLRest, -s * legSwing);
            Pose(_thighR, _thighRRest, s * legSwing);
            Pose(_calfL, _calfLRest, -s * legSwing + kneeL);
            Pose(_calfR, _calfRRest, s * legSwing + kneeR);
            Pose(_armL, _armLRest, s * armSwing);
            Pose(_armR, _armRRest, -s * armSwing);

            int half = Mathf.FloorToInt(_phase / Mathf.PI);
            if (half != _lastHalf && walking) OnFootstep?.Invoke();
            _lastHalf = half;
        }
    }
}
