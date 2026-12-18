using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// Le corps de la Femme de Ménage (2,20 m, masque de porcelaine, gants jaunes, chariot à linge), animé par état.
    /// Tourne chez tout le monde : seuls l'état (MaidMonster.State), la position et le nombre de coups passent par le réseau.
    /// - VersChambre / Escorte / retours : petits pas glissés sous la robe, elle pousse son chariot et fredonne.
    /// - Ménage : elle essuie (bras droit) et plie (bras gauche), la tête tourne lentement.
    /// - Repère un joueur (passage en Poursuite) : arrêt net 0,3 s, la tête bascule d'un coup à 90°, le fredonnement
    ///   se coupe ; elle lâche le chariot et court, buste penché, bras tendus et raides.
    /// - Escorte : elle reprend le chariot, le sac est gonflé (le prisonnier).
    /// - Dépôt du linge : dos tourné, elle range (bras qui plient).
    /// - Étourdie : mains sur le masque, une fêlure de plus à chaque coup.
    /// Deux corps possibles : le modèle provisoire (pivots ci-dessous) ou le modèle Mixamo (animator) ; dans ce cas
    /// l'Animator joue les animations (paramètres Speed et Etat) et ce script ajoute la tête, le buste et le chariot.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class MaidRig : MonoBehaviour
    {
        public MaidMonster monster;
        [Tooltip("Modèle Mixamo (optionnel). Sans lui, ce sont les pivots du modèle provisoire qui bougent.")]
        public Animator animator;

        [Header("Pivots du modèle provisoire")]
        public Transform body, torso, head;
        public Transform shoulderL, shoulderR, elbowL, elbowR;

        [Header("Chariot, masque, sons")]
        public Transform cart;
        public GameObject bagBulge;
        [Tooltip("Fêlures du masque, dans l'ordre : la 1re est toujours là, une de plus par coup reçu.")]
        public GameObject[] maskCracks;
        public AudioSource hum;
        [Range(0f, 1f)] public float humVolume = 0.32f;

        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int EtatId = Animator.StringToHash("Etat");

        // Pose de départ des pivots (le modèle est construit bras le long du corps).
        Quaternion _torsoRest, _headRest, _bodyRest, _shLRest, _shRRest, _elLRest, _elRRest;
        Vector3 _bodyPos, _cartHomePos;
        Quaternion _cartHomeRot;
        bool _ready, _cartDropped;
        float _cartRecall = 1f;
        Vector3 _cartFromPos;
        Quaternion _cartFromRot;

        MaidState _state;
        float _stateTime, _tilt, _lean, _phase, _speed, _jitterTimer;
        Vector3 _last, _jitter;
        Transform _boneHead, _boneSpine;

        // Aperçu dans l'éditeur (captures) : état forcé.
        bool _preview;
        MaidState _previewState;
        int _previewCracks;

        void Init()
        {
            if (_ready) return;
            _ready = true;
            if (animator != null && animator.isHuman)
            {
                _boneHead = animator.GetBoneTransform(HumanBodyBones.Head);
                _boneSpine = animator.GetBoneTransform(HumanBodyBones.Spine);
            }
            _torsoRest = torso != null ? torso.localRotation : Quaternion.identity;
            _headRest = head != null ? head.localRotation : Quaternion.identity;
            _bodyRest = body != null ? body.localRotation : Quaternion.identity;
            _bodyPos = body != null ? body.localPosition : Vector3.zero;
            _shLRest = shoulderL != null ? shoulderL.localRotation : Quaternion.identity;
            _shRRest = shoulderR != null ? shoulderR.localRotation : Quaternion.identity;
            _elLRest = elbowL != null ? elbowL.localRotation : Quaternion.identity;
            _elRRest = elbowR != null ? elbowR.localRotation : Quaternion.identity;
            if (cart != null) { _cartHomePos = cart.localPosition; _cartHomeRot = cart.localRotation; }
            _last = transform.position;
        }

        void Start()
        {
            Init();
            if (hum != null)
            {
                hum.clip = MaidSounds.Hum();
                hum.loop = true;
                hum.volume = 0f;
                hum.Play();
            }
        }

        void OnDestroy()
        {
            // Le chariot lâché n'est plus sous la Femme de Ménage : on le range avec elle.
            if (_cartDropped && cart != null) Destroy(cart.gameObject);
        }

        MaidState CurrentState => _preview ? _previewState : monster != null && monster.IsSpawned ? monster.State.Value : MaidState.VersChambre;
        int CrackCount => _preview ? _previewCracks : monster != null && monster.IsSpawned ? monster.Cracks.Value : 0;

        void Update()
        {
            if (_preview) return;
            Tick(Time.deltaTime);
        }

        void LateUpdate()
        {
            if (_preview) return;
            Pose();
        }

        /// <summary>
        /// Aperçu pour les captures (éditeur, sans réseau) : met la Femme de Ménage dans « state », comme si elle y était
        /// depuis « stateTime » secondes, avec « cracks » coups reçus. « speed » = vitesse simulée (m/s).
        /// </summary>
        public void Preview(MaidState state, float stateTime, int cracks, float speed)
        {
            Init();
            _preview = true;
            _previewCracks = cracks;
            if (state == MaidState.Poursuite && _state != MaidState.Poursuite) DropCart();
            if (state != MaidState.Poursuite && _cartDropped) { RecallCart(); _cartRecall = 1f; cart.localPosition = _cartHomePos; cart.localRotation = _cartHomeRot; }
            _previewState = state;
            _state = state;
            _stateTime = stateTime;
            _speed = speed;
            _phase = stateTime * speed / 0.35f * Mathf.PI;
            // Les lissages arrivent à leur valeur.
            for (int i = 0; i < 30; i++) Smooth(0.1f, state);
            Pose();
        }

        void Tick(float dt)
        {
            var delta = transform.position - _last;
            delta.y = 0f;
            _last = transform.position;
            float speed = delta.magnitude > 3f ? 0f : delta.magnitude / Mathf.Max(dt, 0.0001f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));
            _phase += delta.magnitude / 0.35f * Mathf.PI; // petits pas glissés : 0,35 m

            var state = CurrentState;
            if (state != _state)
            {
                if (state == MaidState.Poursuite) DropCart();
                else if (_state == MaidState.Poursuite || _cartDropped) RecallCart();
                if (state == MaidState.Poursuite && hum != null) hum.volume = 0f; // le fredonnement se coupe net
                _state = state;
                _stateTime = 0f;
            }
            _stateTime += dt;
            Smooth(dt, state);

            if (_cartRecall < 1f && cart != null)
            {
                _cartRecall = Mathf.MoveTowards(_cartRecall, 1f, dt / 0.6f);
                float e = Mathf.SmoothStep(0f, 1f, _cartRecall);
                cart.localPosition = Vector3.Lerp(_cartFromPos, _cartHomePos, e);
                cart.localRotation = Quaternion.Slerp(_cartFromRot, _cartHomeRot, e);
            }
            if (monster != null) monster.cartSoundScale = _cartDropped ? 0f : 1f;

            if (hum != null)
            {
                bool humming = state is MaidState.VersChambre or MaidState.Menage or MaidState.Escorte or MaidState.RetourLingerie
                    or MaidState.DepotLinge or MaidState.SortieLingerie;
                bool hidden = monster != null && monster.IsSpawned && monster.Hidden.Value;
                hum.mute = hidden;
                hum.volume = Mathf.MoveTowards(hum.volume, humming && _stateTime > 1.2f ? humVolume : 0f, dt * (humming ? 0.25f : 4f));
            }

            if (animator != null)
            {
                animator.SetFloat(SpeedId, _speed, 0.1f, dt);
                animator.SetInteger(EtatId, (int)state);
                // L'arrêt net du début de poursuite : l'animation se fige 0,3 s.
                animator.speed = state == MaidState.Poursuite && _stateTime < 0.3f ? 0f : 1f;
            }
        }

        void Smooth(float dt, MaidState state)
        {
            bool spotted = state == MaidState.Poursuite;
            // La tête bascule d'un coup (0,05 s) quand elle repère quelqu'un, puis revient doucement ensuite.
            float tiltTarget = spotted ? 1f : 0f;
            _tilt = Mathf.Lerp(_tilt, tiltTarget, 1f - Mathf.Exp((spotted ? -60f : -3f) * dt));
            float leanTarget = state switch
            {
                MaidState.Poursuite => _stateTime < 0.3f ? 0f : 1f,
                MaidState.Retraite => 0.6f,
                MaidState.Etourdie => 0.5f,
                MaidState.DepotLinge or MaidState.Menage => 0.35f,
                _ => 0.12f,
            };
            _lean = Mathf.Lerp(_lean, leanTarget, 1f - Mathf.Exp(-8f * dt));
        }

        void DropCart()
        {
            if (cart == null || _cartDropped) return;
            _cartDropped = true;
            _cartRecall = 1f;
            cart.SetParent(null, true); // il reste là où elle l'a lâché
        }

        void RecallCart()
        {
            if (cart == null || !_cartDropped) return;
            _cartDropped = false;
            cart.SetParent(transform, true);
            _cartFromPos = cart.localPosition;
            _cartFromRot = cart.localRotation;
            _cartRecall = 0f; // elle le reprend en 0,6 s
        }

        void Pose()
        {
            var state = _state;
            float t = _stateTime;
            float time = _preview ? t : Time.time;

            if (bagBulge != null) bagBulge.SetActive(state == MaidState.Escorte);
            if (maskCracks != null)
                for (int i = 0; i < maskCracks.Length; i++)
                    if (maskCracks[i] != null) maskCracks[i].SetActive(i < 1 + CrackCount);

            // Tête : bascule à 90° sur le côté (Poursuite), ou tourne lentement (ménage), ou tremble (étourdie).
            float yaw = state == MaidState.Menage ? Mathf.Sin(time * 0.6f) * 35f : Mathf.Sin(time * 0.25f) * 8f;
            float shake = state == MaidState.Etourdie ? Mathf.Sin(time * 23f) * 6f * Mathf.Exp(-t * 0.8f) : 0f;
            var headTurn = Quaternion.Euler(state == MaidState.Etourdie ? 18f : 4f, yaw * (1f - _tilt) + shake, -90f * _tilt);

            if (animator != null && _boneHead != null)
            {
                // Modèle Mixamo : la tête et le buste par-dessus l'animation.
                if (_boneSpine != null) _boneSpine.rotation = Quaternion.AngleAxis(35f * _lean, transform.right) * _boneSpine.rotation;
                _boneHead.rotation = transform.rotation * headTurn * Quaternion.Inverse(transform.rotation) * _boneHead.rotation;
                return;
            }
            if (torso == null) return;

            // Glisse : la robe cache les pieds, le corps ondule à peine ; elle penche en avant pour courir.
            float glide = _speed > 0.1f ? Mathf.Sin(_phase) * 0.012f : 0f;
            float sway = _speed > 0.1f ? Mathf.Sin(_phase * 0.5f) * 2f : Mathf.Sin(time * 0.8f) * 0.6f;
            if (body != null)
            {
                body.localPosition = _bodyPos + new Vector3(0f, glide, 0f);
                body.localRotation = _bodyRest * Quaternion.Euler(0f, 0f, sway);
            }
            torso.localRotation = _torsoRest * Quaternion.Euler(38f * _lean, 0f, 0f);
            if (head != null) head.localRotation = _headRest * headTurn;

            // Bras (angle négatif = vers l'avant ; coude négatif = avant-bras qui se plie vers l'avant).
            float shL, shR, elL, elR, rollL = 0f, rollR = 0f;
            switch (state)
            {
                case MaidState.Poursuite:
                case MaidState.Retraite:
                    if (state == MaidState.Poursuite && t < 0.3f) { shL = shR = -6f; elL = elR = -8f; break; } // arrêt net
                    // Bras tendus droit devant, raides, avec de petites saccades.
                    _jitterTimer -= _preview ? 1f : Time.deltaTime;
                    if (_jitterTimer <= 0f) { _jitterTimer = 0.12f; _jitter = new Vector3(Random.Range(-4f, 4f), Random.Range(-4f, 4f), Random.Range(-3f, 3f)); }
                    shL = -84f + _jitter.x; shR = -86f + _jitter.y; elL = elR = -4f + _jitter.z;
                    rollL = 6f; rollR = -6f;
                    break;
                case MaidState.Menage:
                    // Elle essuie (bras droit en cercles) et plie (bras gauche).
                    shR = -62f + Mathf.Sin(time * 3.1f) * 14f; elR = -40f + Mathf.Cos(time * 3.1f) * 18f; rollR = Mathf.Sin(time * 3.1f) * 15f;
                    shL = -45f + Mathf.Sin(time * 1.4f) * 8f; elL = -85f + Mathf.Sin(time * 1.4f + 1f) * 15f; rollL = 18f;
                    break;
                case MaidState.DepotLinge:
                    // Dos tourné : elle range le linge sur les étagères (bras qui plient, alternés).
                    shL = -55f + Mathf.Sin(time * 2.2f) * 12f; shR = -55f + Mathf.Sin(time * 2.2f + Mathf.PI) * 12f;
                    elL = -75f + Mathf.Cos(time * 2.2f) * 20f; elR = -75f + Mathf.Cos(time * 2.2f + Mathf.PI) * 20f;
                    rollL = 14f; rollR = -14f;
                    break;
                case MaidState.Etourdie:
                    // Les deux mains sur le masque.
                    shL = shR = -118f; elL = elR = -112f; rollL = 24f; rollR = -24f;
                    break;
                case MaidState.Cachee:
                    shL = shR = -5f; elL = elR = -10f;
                    break;
                default:
                    // Elle pousse le chariot : mains sur la poignée.
                    shL = shR = -30f + Mathf.Sin(_phase) * 1.5f; elL = elR = -40f; rollL = 9f; rollR = -9f;
                    break;
            }
            if (shoulderL != null) shoulderL.localRotation = _shLRest * Quaternion.Euler(shL, 0f, rollL);
            if (shoulderR != null) shoulderR.localRotation = _shRRest * Quaternion.Euler(shR, 0f, rollR);
            if (elbowL != null) elbowL.localRotation = _elLRest * Quaternion.Euler(elL, 0f, 0f);
            if (elbowR != null) elbowR.localRotation = _elRRest * Quaternion.Euler(elR, 0f, 0f);
        }
    }

    /// <summary>Sons de la Femme de Ménage fabriqués par le code : le fredonnement (berceuse un peu fausse, en boucle).</summary>
    public static class MaidSounds
    {
        const int Rate = 44100;
        static AudioClip _hum;

        public static AudioClip Hum()
        {
            if (_hum != null) return _hum;
            // Une berceuse lente en mineur, bouche fermée : fondamentale + harmoniques douces, vibrato, légèrement fausse.
            int[] notes = { 69, 72, 71, 69, 67, 69, 64, -1, 69, 72, 74, 72, 71, 67, 69, -1 };
            float[] lengths = { 0.9f, 0.6f, 0.6f, 0.9f, 0.6f, 0.6f, 1.4f, 0.5f, 0.9f, 0.6f, 0.6f, 0.9f, 0.6f, 0.6f, 1.6f, 0.9f };
            float total = 0f;
            foreach (var l in lengths) total += l;
            int n = Mathf.RoundToInt(total * Rate);
            var data = new float[n];
            int at = 0;
            float phase = 0f, freq = 0f;
            var rng = new System.Random(4);
            for (int k = 0; k < notes.Length; k++)
            {
                int len = Mathf.RoundToInt(lengths[k] * Rate);
                float target = notes[k] < 0 ? 0f : 440f * Mathf.Pow(2f, (notes[k] - 69 - 12) / 12f) * (1f + ((float)rng.NextDouble() - 0.5f) * 0.012f);
                for (int i = 0; i < len && at < n; i++, at++)
                {
                    float t = i / (float)Rate;
                    if (target > 0f) freq = freq <= 0f ? target : Mathf.Lerp(freq, target, 0.0015f); // glissé entre les notes
                    float vib = 1f + Mathf.Sin(2f * Mathf.PI * 5.2f * (at / (float)Rate)) * 0.006f * Mathf.Clamp01(t * 2f);
                    phase += 2f * Mathf.PI * freq * vib / Rate;
                    float env = target <= 0f ? 0f : Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((lengths[k] - t) / 0.12f);
                    float v = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.22f + Mathf.Sin(phase * 3f) * 0.1f + Mathf.Sin(phase * 4f) * 0.04f;
                    data[at] = v * env * 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.008f * env; // un peu de souffle
                }
            }
            _hum = AudioClip.Create("Fredonnement", n, 1, Rate, false);
            _hum.SetData(data, 0);
            return _hum;
        }
    }
}
