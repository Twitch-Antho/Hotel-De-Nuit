using System.Collections;
using System.Collections.Generic;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEngine;

namespace HotelDeNuit.Monsters
{
    /// <summary>
    /// La mise en scène du Maître de Cérémonie (sur tous les clients), d'après la planche de Claude Design :
    /// - poses Annonce, Révérence, Cri, Course, Attaque, Cherche (modèle Mixamo, sinon silhouette provisoire) ;
    /// - SA SIGNATURE : jamais de transition douce. À chaque changement, l'image « saute » (pose tenue 0,06 s,
    ///   puis la suivante d'un coup), et pendant l'Annonce le film saute de temps en temps ;
    /// - le visage-projecteur (sphère très lumineuse, halo) et le faisceau, qui suit l'état ;
    /// - le chapeau : à la main pendant la Révérence, il s'envole au Cri, il le remet en cherchant ;
    /// - les basques de la queue-de-pie qui claquent en courant ;
    /// - la double image (copie à 30 %, en retard d'une image, qui traîne derrière lui après un saut d'image) ;
    /// - braises et bouts de pellicule brûlée ; la pellicule qui brûle quand on le frappe ;
    /// - le Cri : visage x2, faisceau vers le plafond, secousse de caméra, lampes proches qui grésillent ;
    /// - les sons : ronronnement de projecteur, annonce avec écho, cri mêlé à un larsen.
    /// </summary>
    public class CeremonyMasterFigure : MonoBehaviour
    {
        [Header("Corps")]
        [Tooltip("Le modèle Mixamo (paramètres Etat, Speed), s'il a été livré.")]
        public Animator animator;
        [Tooltip("La silhouette provisoire (si pas de modèle Mixamo).")]
        public HumanRig rig;
        [Tooltip("La racine de ce qui est dessiné (copiée pour la double image).")]
        public Transform visualRoot;

        [Header("Visage-projecteur")]
        public Renderer face;
        public Light beam;
        public Light faceGlow;
        public Renderer halo;
        public float faceIntensity = 8f;
        public float beamIntensity = 45f;
        [Tooltip("Comme CeremonyMasterMonster.beamPitch : le faisceau penche vers le bas pendant l'Annonce.")]
        public float beamPitch = 10f;

        [Header("Chapeau")]
        public Transform hat;
        public Transform hatHead, hatHand;

        [Header("Queue-de-pie")]
        [Tooltip("Les articulations des basques (racine puis segments).")]
        public Transform[] tailJoints;
        [Tooltip("Rang + 1 de chaque articulation dans sa basque (1 = racine) ; signe = côté (- gauche, + droite).")]
        public int[] tailDepth;

        [Header("Attaque")]
        public GameObject[] handGlows;

        [Header("Particules et sons")]
        public Material particleMaterial;
        public AudioSource hum;
        public AudioSource voice;

        [Header("Aperçu (photos de l'éditeur)")]
        public bool preview;
        public CeremonyState previewState;
        public Transform previewTarget;
        public float previewSpeed;

        CeremonyState _state;
        bool _started;
        float _stateT, _cut, _skip, _skipTimer = 1.5f, _speed, _voiceTimer = 3f;
        Vector3 _last;
        enum HatPlace { Head, Hand, Flying }
        HatPlace _hatPlace = HatPlace.Head;
        Rigidbody _hatBody;

        readonly Dictionary<Transform, Quaternion> _rest = new();
        Quaternion[] _tailRest;
        readonly List<Renderer> _film = new();
        MaterialPropertyBlock _block;
        ParticleSystem _embers, _bits;
        AudioSource _run;

        bool Play(string sound, float volume, float max = 28f) =>
            Application.isPlaying && ProceduralAudio.PlayMonster("MaitreCeremonie_" + sound, transform.position + Vector3.up * 1.6f, volume, 2.5f, max);
        Texture2D _haloTex, _cookie, _dot, _bit;

        // Double image
        Transform _ghost;
        Transform[] _src, _dst;
        Vector3[] _prevPos;
        Quaternion[] _prevRot;
        Vector3 _prevRootPos, _holdPos;
        Quaternion _prevRootRot;
        float _holdUntil, _ghostOffset = 0.05f, _ghostTimer;
        bool _hasPrev;

        public float Speed => _speed;

        [Tooltip("Caméra pour orienter le halo (vide = Camera.main).")]
        public Camera viewCamera;

        // Pilotage image par image (vidéo rendue dans l'éditeur, sans Play).
        bool _editor;
        float _now;
        float Now => _editor ? _now : Time.time;

        void Base()
        {
            if (_editor) rig.Snapshot(RigPose.Debout, 0f);
            else rig.Animate(RigPose.Debout, 0f, 0f);
        }

        /// <summary>Vidéo de l'éditeur : prépare le monstre (pose de repos, pellicule) sans lancer le jeu.</summary>
        public void EditorSetup()
        {
            _editor = true;
            Awake();
            _film.Clear();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "HotelDeNuit/VieillePellicule") _film.Add(r);
        }

        /// <summary>
        /// Vidéo de l'éditeur : pose une image. « stateTime » = temps depuis le début de l'état, « time » = temps du film.
        /// Le modèle Mixamo, s'il est là, est animé par la vidéo elle-même (PlayableGraph) avant cet appel.
        /// </summary>
        public void EditorPose(CeremonyState state, float stateTime, float time, Vector3? target, float speed = 0f)
        {
            _editor = true;
            _now = time;
            _state = state;
            _started = true;
            _stateT = stateTime;
            _target = target;
            _speed = speed;
            if (animator == null && rig != null) PosePlaceholder(state, stateTime, 0f);
            if (handGlows != null)
                foreach (var g in handGlows) if (g != null) g.SetActive(state == CeremonyState.Attaque);
            UpdateBeam(time, stateTime);
            UpdateTails(time);
        }

        /// <summary>Vidéo de l'éditeur : chapeau sur la tête ou à la main (le vol, c'est la vidéo qui le fait).</summary>
        public void EditorHat(bool inHand) => SetHat(inHand ? HatPlace.Hand : HatPlace.Head);

        void Awake()
        {
            _rest.Clear();
            _block = new MaterialPropertyBlock();
            if (rig != null)
                foreach (var b in RigBones()) if (b != null) _rest[b] = b.localRotation;
            if (tailJoints != null)
            {
                _tailRest = new Quaternion[tailJoints.Length];
                for (int i = 0; i < tailJoints.Length; i++) if (tailJoints[i] != null) _tailRest[i] = tailJoints[i].localRotation;
            }
        }

        Transform[] RigBones() => new[] { rig.pelvis, rig.torso, rig.head, rig.hipL, rig.hipR, rig.kneeL, rig.kneeR, rig.ankleL, rig.ankleR, rig.shoulderL, rig.shoulderR, rig.elbowL, rig.elbowR };

        void Start()
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "HotelDeNuit/VieillePellicule") _film.Add(r);
            if (!Application.isPlaying) return;

            // Halo du visage et « poussière » dans le faisceau (textures faites ici).
            _haloTex = HaloTexture();
            if (halo != null)
            {
                halo.material.mainTexture = _haloTex;
                halo.enabled = true;
            }
            _cookie = CookieTexture();
            if (beam != null) beam.cookie = _cookie;

            _dot = DotTexture();
            _bit = FilmBitTexture();
            _embers = MakeParticles("Braises", _dot, new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 1.5f, 0.35f), new Vector2(0.015f, 0.04f), -0.06f,
                new Color(1f, 0.55f, 0.15f), new Color(1f, 0.8f, 0.35f));
            _bits = MakeParticles("Pellicule brûlée", _bit, new Vector3(0f, 0.75f, -0.1f), new Vector3(0.6f, 0.9f, 0.35f), new Vector2(0.04f, 0.08f), 0.12f,
                Color.white, new Color(1f, 0.9f, 0.75f));

            if (voice != null)
            {
                var echo = voice.gameObject.AddComponent<AudioEchoFilter>();
                echo.delay = 190f;
                echo.decayRatio = 0.45f;
                echo.wetMix = 0.7f;
            }
            if (hum != null)
            {
                var projector = ProceduralAudio.Custom("MaitreCeremonie_Projecteur");
                hum.clip = projector != null ? projector : ProceduralAudio.GeneratorHum();
                hum.loop = true;
                hum.pitch = projector != null ? 1f : 2.3f;
                _run = ProceduralAudio.MonsterLoop(transform, "MaitreCeremonie_Course", 2.5f, 28f);
                hum.volume = 0.18f;
                hum.Play();
            }
            MakeGhost();
        }

        void OnDestroy()
        {
            if (hat != null && _hatPlace == HatPlace.Flying) Destroy(hat.gameObject);
            if (_ghost != null) Destroy(_ghost.gameObject);
        }

        void Update()
        {
            if (preview) Drive(previewState, previewTarget != null ? previewTarget.position : null);
        }

        // ------------------------------------------------------------------
        // Pose
        // ------------------------------------------------------------------

        /// <summary>Chaque frame : l'état du monstre et (Révérence) les pieds du joueur visé.</summary>
        public void Drive(CeremonyState state, Vector3? target)
        {
            float dt = Time.deltaTime;
            var delta = transform.position - _last;
            delta.y = 0f;
            _last = transform.position;
            float measured = _started ? delta.magnitude / Mathf.Max(dt, 0.0001f) : 0f;
            if (measured > 20f) measured = 0f; // saut d'image
            _speed = preview ? previewSpeed : Mathf.Lerp(_speed, measured, 1f - Mathf.Exp(-dt * 10f));
            float distance = preview ? previewSpeed * dt : delta.magnitude;

            if (!_started || state != _state) Enter(state);
            _stateT += dt;
            _target = target;
            if (state >= CeremonyState.Chute) TrappedSounds(state, _stateT);

            // Le film saute : pose tenue, puis rattrapée d'un coup.
            if (_cut > 0f) { _cut -= dt; Hold(); return; }
            if (state == CeremonyState.Annonce || state == CeremonyState.Cherche)
            {
                _skipTimer -= dt;
                if (_skipTimer <= 0f) { _skipTimer = Random.Range(1.2f, 2.6f); _skip = Random.Range(0.05f, 0.09f); }
            }
            if (_skip > 0f) { _skip -= dt; Hold(); return; }

            if (animator != null)
            {
                animator.speed = 1f;
                animator.SetInteger("Etat", (int)(state >= CeremonyState.Chute ? CeremonyState.Etourdi : state));
                animator.SetFloat("Speed", _speed);
            }
            else if (rig != null) PosePlaceholder(state, _stateT, distance);
        }

        Vector3? _target;

        // ------------------------------------------------------------------
        // La chute sur la ficelle et la cage (fiche MaitreCeremonie de Claude Design, 18/12)
        // ------------------------------------------------------------------

        public const float FallTime = 1.3f, CaughtTime = 1.6f, CageLoop = 8f;
        static PoseLibrary.Clip Clip(string name) => PoseLibrary.Load("MaitreCeremonie") is { } sheet && sheet.clips.TryGetValue(name, out var clip) ? clip : null;

        /// <summary>De combien il a avancé, « t » secondes après s'être pris les pieds (2,2 m en tout).</summary>
        public static float FallDistance(float t) => Clip("Chute")?.Vector3At("pelvisPos", Mathf.Min(t, FallTime)).z ?? 0f;

        /// <summary>Intensité de la lampe-visage donnée par la fiche (1 = normale).</summary>
        float _lamp = 1f, _cueT;
        AudioSource _flicker;

        void PoseTrapped(CeremonyState state, float t)
        {
            bool first = t < (state == CeremonyState.Chute ? FallTime : CaughtTime);
            var clip = Clip(state == CeremonyState.Chute ? first ? "Chute" : "AuSol" : first ? "Pris" : "CageBoucle");
            float at = first ? t : t - (state == CeremonyState.Chute ? FallTime : CaughtTime);
            Base();
            if (clip == null) return;
            // Pendant la chute, c'est le monstre lui-même qui avance (serveur) : le bassin reste au-dessus de lui.
            rig.ApplySheet(clip, at, true, state == CeremonyState.Chute && first ? Vector3.back * FallDistance(t) : Vector3.zero);
            _lamp = clip.At("lampe", at, 1f);
        }

        void TrappedSounds(CeremonyState state, float t)
        {
            float before = _cueT;
            _cueT = t;
            if (state == CeremonyState.Chute)
            {
                if (before < 0.3f && t >= 0.3f && _hatPlace != HatPlace.Flying) SetHat(HatPlace.Flying);
                if (before < 0.95f && t >= 0.95f) ProceduralAudio.PlayMonster("Chapeau_Roule", transform.position, 0.5f, 2.5f, 25f);
                return;
            }
            // La boucle de la cage : les barreaux, les plaintes, la lampe qui grésille pendant qu'il boude.
            foreach (var (name, at, volume) in CageCues)
                if (t >= CaughtTime + at && Mathf.Floor((before - CaughtTime - at) / CageLoop) < Mathf.Floor((t - CaughtTime - at) / CageLoop))
                    ProceduralAudio.PlayMonster(name, transform.position + Vector3.up * 1.4f, volume, 3f, 32f);
        }

        static readonly (string name, float at, float volume)[] CageCues = { ("Cage_Barreaux", 0.1f, 0.8f), ("Cage_Barreaux", 1f, 0.8f), ("Maitre_Plainte", 3.7f, 0.8f), ("Maitre_Plainte", 5.85f, 0.8f) };

        /// <summary>L'impact de la cage : son chapeau est éjecté, roule entre les barreaux et s'arrête côté salle.</summary>
        IEnumerator HatRolls()
        {
            if (hat == null) yield break;
            SetHat(HatPlace.Head);
            _hatPlace = HatPlace.Flying;
            hat.SetParent(null, true);
            ProceduralAudio.PlayMonster("Chapeau_Roule", transform.position, 0.8f, 3f, 30f);
            var layout = Game.LevelLayout.Instance;
            var center = layout != null && layout.trapCenter != null ? layout.trapCenter.position : transform.position;
            var ahead = CeremonyMasterMonster.Audience;
            var side = Vector3.Cross(Vector3.up, ahead);
            Vector3 from = center + ahead * 0.5f + Vector3.up * 0.9f, to = center + ahead * 1.75f + side * 0.55f;
            for (float t = 0f; t < 1.2f && hat != null; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / 1.2f, 2f), flat = Mathf.SmoothStep(0f, 1f, (t - 0.95f) / 0.25f);
                var p = Vector3.Lerp(from, to, k);
                p.y = center.y + Mathf.Max(Mathf.Lerp(0.17f, 0.108f, flat), 0.9f - 9f * t * t) + (t is > 0.28f and < 0.5f ? 0.08f * Mathf.Sin((t - 0.28f) / 0.22f * Mathf.PI) : 0f);
                var rolling = Quaternion.AngleAxis(k * 720f, side) * Quaternion.FromToRotation(Vector3.up, side);
                hat.SetPositionAndRotation(p, Quaternion.Slerp(rolling, Quaternion.Euler(0f, 25f, 0f), flat));
                yield return null;
            }
            if (hat != null && _hatPlace == HatPlace.Flying) hat.SetPositionAndRotation(new Vector3(to.x, center.y + 0.108f, to.z), Quaternion.Euler(0f, 25f, 0f));
        }

        void Hold()
        {
            if (animator != null) animator.speed = 0f;
        }

        void Enter(CeremonyState state)
        {
            _state = state;
            _started = true;
            _stateT = 0f;
            _cut = state >= CeremonyState.Chute ? 0f : 0.06f;
            _lamp = 1f;
            _cueT = 0f;
            switch (state)
            {
                case CeremonyState.Chute:
                    if (Application.isPlaying) ProceduralAudio.PlayMonster("Maitre_Chute_Banane", transform.position, 1f, 4f, 40f);
                    break;
                case CeremonyState.Cage:
                    if (Application.isPlaying && isActiveAndEnabled) StartCoroutine(HatRolls());
                    break;
                case CeremonyState.Reverence:
                    SetHat(HatPlace.Hand);
                    if (voice != null) voice.Stop();
                    Play("Reverence", 1f);
                    break;
                case CeremonyState.Cri:
                    if (_hatPlace != HatPlace.Flying) SetHat(HatPlace.Flying);
                    Scream();
                    break;
                case CeremonyState.Annonce:
                case CeremonyState.Etourdi:
                    if (_hatPlace != HatPlace.Head) SetHat(HatPlace.Head);
                    break;
                case CeremonyState.Course:
                case CeremonyState.Attaque:
                    if (_hatPlace == HatPlace.Hand) SetHat(HatPlace.Head);
                    if (state == CeremonyState.Attaque && !Play("Attaque", 1f) && voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.8f);
                    break;
                case CeremonyState.Cherche:
                    Play("Chapeau", 0.9f); // il cherche son chapeau, et le joueur
                    break;
            }
            if (handGlows != null)
                foreach (var g in handGlows) if (g != null) g.SetActive(state == CeremonyState.Attaque);
            if (_embers != null)
            {
                SetRate(_embers, state switch { CeremonyState.Cri => 45f, CeremonyState.Course => 35f, CeremonyState.Attaque => 30f, CeremonyState.Etourdi => 20f, _ => 4f });
                SetRate(_bits, state switch { CeremonyState.Cri => 14f, CeremonyState.Course => 12f, CeremonyState.Attaque => 10f, CeremonyState.Etourdi => 8f, _ => 0.8f });
            }
        }

        void P(Transform bone, float pitch, float yaw = 0f, float roll = 0f)
        {
            if (bone != null && _rest.TryGetValue(bone, out var rest)) bone.localRotation = rest * Quaternion.Euler(pitch, yaw, roll);
        }

        static void Add(Transform bone, float pitch, float yaw = 0f, float roll = 0f)
        {
            if (bone != null) bone.localRotation *= Quaternion.Euler(pitch, yaw, roll);
        }

        /// <summary>Les poses de la planche, sur la silhouette provisoire.</summary>
        void PosePlaceholder(CeremonyState state, float t, float distance)
        {
            float time = Now;
            switch (state)
            {
                case CeremonyState.Annonce:
                {
                    Base();
                    // Droit, une main levée vers le public, l'autre sur la canne ; léger balancement.
                    P(rig.shoulderR, -30f, 0f, 135f);
                    P(rig.elbowR, 0f, 0f, 25f + Mathf.Sin(time * 2.1f) * 12f);
                    P(rig.shoulderL, -14f, 0f, -8f);
                    P(rig.elbowL, -58f);
                    P(rig.torso, -4f + Mathf.Sin(time * 0.8f) * 2f, Mathf.Sin(time * 0.5f) * 6f);
                    P(rig.head, -6f, 0f, Mathf.Sin(time * 0.7f) * 4f);
                    break;
                }
                case CeremonyState.Reverence:
                {
                    // Il s'incline très bas (1,5 s), chapeau à la main, puis reste figé.
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f));
                    Base();
                    P(rig.pelvis, 0f);
                    P(rig.hipL, -8f * k, 0f, -2f);
                    P(rig.hipR, -8f * k, 0f, 2f);
                    P(rig.kneeL, 6f * k);
                    P(rig.kneeR, 6f * k);
                    P(rig.torso, 72f * k);
                    P(rig.head, 12f * k);
                    P(rig.shoulderR, -70f * k, 0f, 25f * k);
                    P(rig.elbowR, -22f * k);
                    P(rig.shoulderL, 35f * k, 0f, -18f * k);
                    P(rig.elbowL, -10f * k);
                    break;
                }
                case CeremonyState.Cri:
                {
                    // Redressé d'un coup, bras écartés, tête en arrière, tout le corps qui tremble.
                    float k = Mathf.Clamp01(t / 0.12f);
                    float shake = Mathf.Sin(time * 47f) * 3f;
                    Base();
                    P(rig.torso, -14f * k, 0f, shake * 0.5f);
                    P(rig.head, -38f * k, 0f, shake);
                    P(rig.shoulderL, -12f, 0f, -88f * k);
                    P(rig.shoulderR, -12f, 0f, 88f * k);
                    P(rig.elbowL, -14f * k, 0f, -10f);
                    P(rig.elbowR, -14f * k, 0f, 10f);
                    P(rig.hipL, 0f, 0f, -9f * k);
                    P(rig.hipR, 0f, 0f, 9f * k);
                    P(rig.kneeL, 8f * k);
                    P(rig.kneeR, 8f * k);
                    break;
                }
                case CeremonyState.Course:
                {
                    // Penché très en avant, longues enjambées.
                    if (_editor) rig.Snapshot(RigPose.Marche, _now * 9f); else rig.Animate(RigPose.Marche, Mathf.Max(_speed, 3.5f), Mathf.Max(distance, 3.5f * Time.deltaTime));
                    Add(rig.torso, 30f);
                    Add(rig.head, -22f);
                    Add(rig.shoulderL, 0f, 0f, -12f);
                    Add(rig.shoulderR, 0f, 0f, 12f);
                    break;
                }
                case CeremonyState.Attaque:
                {
                    // Il se jette bras ouverts, mains devenues lumière.
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.25f));
                    Base();
                    P(rig.torso, 30f * k);
                    P(rig.head, -14f * k);
                    P(rig.shoulderL, -78f * k, 0f, -48f * k);
                    P(rig.shoulderR, -78f * k, 0f, 48f * k);
                    P(rig.elbowL, -8f * k);
                    P(rig.elbowR, -8f * k);
                    P(rig.hipL, -42f * k);
                    P(rig.kneeL, 38f * k);
                    P(rig.hipR, 24f * k);
                    P(rig.kneeR, 16f * k);
                    break;
                }
                case CeremonyState.Cherche:
                {
                    // Il regarde de tous côtés ; vers 1 s, la main droite remet le chapeau.
                    Base();
                    P(rig.head, 6f, Mathf.Sin(t * 1.7f) * 65f);
                    P(rig.torso, 4f, Mathf.Sin(t * 0.85f) * 22f);
                    float put = Mathf.Clamp01(1f - Mathf.Abs(t - 1.3f) / 0.45f);
                    if (put > 0f)
                    {
                        P(rig.shoulderR, -30f * put, 0f, 140f * put);
                        P(rig.elbowR, 0f, 0f, 95f * put);
                    }
                    if (t > 1.3f && _hatPlace != HatPlace.Head) SetHat(HatPlace.Head);
                    break;
                }
                case CeremonyState.Chute:
                case CeremonyState.Cage:
                    PoseTrapped(state, t);
                    break;
                case CeremonyState.Etourdi:
                {
                    Base();
                    P(rig.torso, 18f, 0f, Mathf.Sin(time * 9f) * 8f);
                    P(rig.head, 25f, 0f, Mathf.Sin(time * 7f) * 12f);
                    P(rig.shoulderL, 6f, 0f, -4f);
                    P(rig.shoulderR, 6f, 0f, 4f);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------
        // Faisceau, chapeau, basques, double image (après l'animation)
        // ------------------------------------------------------------------

        void LateUpdate()
        {
            if (!_started) return;
            float time = Time.time, t = _stateT;
            if (animator != null && _state == CeremonyState.Cherche && t > 1.3f && _hatPlace != HatPlace.Head) SetHat(HatPlace.Head);
            UpdateBeam(time, t);
            UpdateTails(time);
            UpdateSound();
            UpdateGhost();
        }

        void UpdateBeam(float time, float t)
        {
            if (face == null) return;
            var root = transform;
            Vector3 dir;
            float mult = 1f;
            switch (_state)
            {
                case CeremonyState.Reverence:
                    dir = _target.HasValue ? _target.Value + Vector3.up * 0.05f - face.transform.position
                        : Quaternion.AngleAxis(60f, root.right) * root.forward;
                    break;
                case CeremonyState.Cri:
                    // Le visage explose en lumière vers le haut.
                    dir = root.up + root.forward * 0.25f;
                    mult = 2f;
                    break;
                case CeremonyState.Course:
                    dir = Quaternion.AngleAxis(Mathf.Sin(time * 7f) * 7f, Vector3.up) * (Quaternion.AngleAxis(8f, root.right) * root.forward);
                    break;
                case CeremonyState.Attaque:
                    dir = Quaternion.AngleAxis(14f, root.right) * root.forward;
                    mult = 1.3f;
                    break;
                case CeremonyState.Cherche:
                    dir = Quaternion.AngleAxis(Mathf.Sin(t * 1.7f) * 65f, Vector3.up) * (Quaternion.AngleAxis(12f, root.right) * root.forward);
                    break;
                case CeremonyState.Etourdi:
                    dir = Quaternion.AngleAxis(35f, root.right) * root.forward;
                    mult = Random.value < 0.3f ? 0.25f : 1f;
                    break;
                case CeremonyState.Chute:
                case CeremonyState.Cage:
                    dir = rig != null && rig.head != null ? rig.head.forward : root.forward;
                    mult = _lamp;
                    break;
                default:
                    dir = Quaternion.AngleAxis(beamPitch, root.right) * root.forward;
                    break;
            }
            // Luminosité qui saute comme la projection (12 fois par seconde).
            float frame = Mathf.Floor(time * 12f);
            float flicker = 1f + (Mathf.Repeat(Mathf.Sin(frame * 12.9898f) * 43758.55f, 1f) - 0.5f) * 0.2f;
            if (beam != null)
            {
                beam.transform.SetPositionAndRotation(face.transform.position, Quaternion.LookRotation(dir.normalized));
                beam.intensity = beamIntensity * mult * flicker;
                beam.enabled = _state != CeremonyState.Reverence || _stateT > 0.2f;
            }
            if (faceGlow != null) faceGlow.intensity = 2.2f * mult * flicker;
            face.GetPropertyBlock(_block);
            _block.SetColor("_EmissionColor", new Color(1f, 0.96f, 0.85f) * faceIntensity * mult * flicker);
            face.SetPropertyBlock(_block);
            var cam = viewCamera != null ? viewCamera : Camera.main;
            if (halo != null && cam != null)
            {
                halo.transform.SetPositionAndRotation(face.transform.position, Quaternion.LookRotation(halo.transform.position - cam.transform.position));
                halo.transform.localScale = Vector3.one * (0.9f * (mult > 1.5f ? 1.8f : 1f) * flicker);
            }
        }

        void UpdateTails(float time)
        {
            if (tailJoints == null || _tailRest == null) return;
            bool run = _state == CeremonyState.Course, lunge = _state == CeremonyState.Attaque || _state == CeremonyState.Cri;
            for (int i = 0; i < tailJoints.Length; i++)
            {
                var j = tailJoints[i];
                if (j == null) continue;
                int depth = Mathf.Abs(tailDepth[i]) - 1;
                float side = Mathf.Sign(tailDepth[i]);
                float lift = run ? 55f : lunge ? 32f : 3f + Mathf.Min(_speed, 4f) * 6f;
                float flap = run ? Mathf.Sin(time * 17f + depth * 0.9f + side * 1.3f) * 20f
                    : lunge ? Mathf.Sin(time * 11f + depth) * 10f
                    : Mathf.Sin(time * 1.8f + depth + side) * 3f;
                float angle = (depth == 0 ? lift : lift * 0.3f) + flap * (1f + depth * 0.35f);
                j.localRotation = _tailRest[i] * Quaternion.Euler(angle, 0f, side * (run ? 8f : 2f));
            }
        }

        void UpdateSound()
        {
            if (hum != null)
                hum.volume = Mathf.MoveTowards(hum.volume, _state == CeremonyState.Reverence ? 0f : _state == CeremonyState.Course ? 0.32f : 0.18f * _lamp, Time.deltaTime * 2f);
            if (_run != null) _run.volume = Mathf.MoveTowards(_run.volume, _state == CeremonyState.Course ? 0.9f : 0f, Time.deltaTime * 4f);
            if (_state == CeremonyState.Cage && _flicker == null) _flicker = ProceduralAudio.MonsterLoop(transform, "Maitre_Lampe_Clignote", 2.5f, 22f);
            if (_flicker != null)
            {
                float loop = _stateT < CaughtTime ? 0f : Mathf.Repeat(_stateT - CaughtTime, CageLoop);
                _flicker.volume = Mathf.MoveTowards(_flicker.volume, _state == CeremonyState.Cage && loop is > 4.4f and < 7f ? 0.6f : 0f, Time.deltaTime * 5f);
            }
            if (voice == null || _state != CeremonyState.Annonce) return;
            _voiceTimer -= Time.deltaTime;
            if (_voiceTimer > 0f) return;
            _voiceTimer = Random.Range(14f, 24f); // l'annonce dure 7,5 s
            // « Mesdames et messieurs… » : Resources/Sons/MaitreCeremonie_Annonce si tu l'as mis.
            var clip = ProceduralAudio.Custom("MaitreCeremonie_Annonce");
            if (clip != null) { voice.pitch = Random.Range(0.94f, 1.02f); voice.PlayOneShot(clip, 0.9f); }
        }

        // ------------------------------------------------------------------
        // Chapeau
        // ------------------------------------------------------------------

        void SetHat(HatPlace place)
        {
            if (hat == null) return;
            _hatPlace = place;
            if (_hatBody != null)
            {
                Destroy(_hatBody.GetComponent<Collider>());
                Destroy(_hatBody);
                _hatBody = null;
            }
            if (place == HatPlace.Flying)
            {
                if (!Application.isPlaying) return;
                hat.SetParent(null, true);
                var box = hat.gameObject.AddComponent<BoxCollider>();
                box.size = new Vector3(0.36f, 0.24f, 0.36f);
                _hatBody = hat.gameObject.AddComponent<Rigidbody>();
                _hatBody.mass = 0.3f;
                _hatBody.linearVelocity = _state == CeremonyState.Chute ? Vector3.up * 2.2f + transform.forward * 1.6f
                    : Vector3.up * 5.2f - transform.forward * 1.1f + Random.insideUnitSphere * 0.5f;
                _hatBody.angularVelocity = Random.insideUnitSphere * 9f;
                return;
            }
            var anchor = place == HatPlace.Hand ? hatHand : hatHead;
            if (anchor == null) return;
            hat.SetParent(anchor, false);
            hat.localPosition = Vector3.zero;
            hat.localRotation = Quaternion.identity;
            hat.localScale = Vector3.one;
        }

        // ------------------------------------------------------------------
        // Effets appelés par le monstre
        // ------------------------------------------------------------------

        /// <summary>Saut d'image (téléportation courte) : la double image reste un instant là où il était.</summary>
        public void FrameJump(Vector3 from)
        {
            _holdPos = from;
            _holdUntil = Time.time + 0.18f;
            _cut = Mathf.Max(_cut, 0.05f);
            Play("Saut", 0.9f);
        }

        /// <summary>Frappé : un trou de pellicule brûlée s'ouvre et se referme sur son corps (0,4 s).</summary>
        public void Burn()
        {
            if (isActiveAndEnabled) StartCoroutine(BurnRoutine());
        }

        IEnumerator BurnRoutine()
        {
            var center = transform.position + Vector3.up * Random.Range(0.9f, 1.45f) + Random.insideUnitSphere * 0.12f;
            if (!Play("Brule", 1f) && voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.45f);
            for (float t = 0f; t < 0.4f; t += Time.deltaTime)
            {
                SetBurn(Mathf.Sin(t / 0.4f * Mathf.PI), center);
                yield return null;
            }
            SetBurn(0f, center);
        }

        public void SetBurn(float amount, Vector3 center)
        {
            foreach (var r in _film)
            {
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetFloat("_Burn", amount);
                _block.SetVector("_BurnCenter", center);
                r.SetPropertyBlock(_block);
            }
        }

        void Scream()
        {
            if (!Application.isPlaying) return;
            if (voice != null)
            {
                voice.Stop();
                voice.pitch = 1f;
                var cry = ProceduralAudio.Custom("MaitreCeremonie_Cri");
                voice.PlayOneShot(cry != null ? cry : ProceduralAudio.Scream(), 1f);
                if (cry == null) voice.PlayOneShot(Larsen(), 0.55f);
            }
            var me = PlayerNetwork.Local;
            if (me != null)
            {
                float d = Vector3.Distance(me.transform.position, transform.position);
                if (d < 15f) CameraShake.Add(1.4f * (1f - d / 15f) + 0.3f, 0.7f);
            }
            StartCoroutine(FlickerLights());
        }

        /// <summary>Les lampes proches grésillent pendant 2 s.</summary>
        IEnumerator FlickerLights()
        {
            var lights = new List<(Light light, float intensity)>();
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled || l.transform.IsChildOf(transform) || l.type == LightType.Directional) continue;
                if ((l.transform.position - transform.position).sqrMagnitude > 14f * 14f) continue;
                lights.Add((l, l.intensity));
            }
            for (float t = 0f; t < 2f; t += Time.deltaTime)
            {
                foreach (var (l, i) in lights) if (l != null) l.intensity = i * (Random.value < 0.4f ? 0.08f : Random.Range(0.6f, 1.1f));
                yield return null;
            }
            foreach (var (l, i) in lights) if (l != null) l.intensity = i;
        }

        // ------------------------------------------------------------------
        // Double image
        // ------------------------------------------------------------------

        void MakeGhost()
        {
            if (visualRoot == null) return;
            _src = visualRoot.GetComponentsInChildren<Transform>(true);
            var copy = Instantiate(visualRoot.gameObject, visualRoot.parent);
            copy.name = "Double image";
            _ghost = copy.transform;
            _dst = copy.GetComponentsInChildren<Transform>(true);
            if (_dst.Length != _src.Length) { Destroy(copy); _ghost = null; return; }
            foreach (var a in copy.GetComponentsInChildren<Animator>(true)) Destroy(a);
            foreach (var r in copy.GetComponentsInChildren<HumanRig>(true)) Destroy(r);
            foreach (var l in copy.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var a in copy.GetComponentsInChildren<AudioSource>(true)) Destroy(a);
            var block = new MaterialPropertyBlock();
            foreach (var r in copy.GetComponentsInChildren<Renderer>(true))
            {
                bool film = r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "HotelDeNuit/VieillePellicule";
                if (!film) { r.enabled = false; continue; }
                r.GetPropertyBlock(block);
                block.SetFloat("_Alpha", 0.3f);
                block.SetFloat("_Emission", 0.55f);
                r.SetPropertyBlock(block);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // Le chapeau ne se dédouble pas (il vit sa vie : main, vol, sol).
            for (int i = 0; i < _src.Length; i++)
                if (hat != null && _src[i] == hat) _dst[i].gameObject.SetActive(false);
            _prevPos = new Vector3[_src.Length];
            _prevRot = new Quaternion[_src.Length];
        }

        void UpdateGhost()
        {
            if (_ghost == null) return;
            if (_hasPrev)
            {
                for (int i = 1; i < _src.Length; i++)
                {
                    if (_src[i] == null || _dst[i] == null) continue;
                    _dst[i].localPosition = _prevPos[i];
                    _dst[i].localRotation = _prevRot[i];
                }
                _ghostTimer -= Time.deltaTime;
                if (_ghostTimer <= 0f) { _ghostTimer = 1f / 12f; _ghostOffset = Random.Range(0.03f, 0.075f) * (Random.value < 0.5f ? -1f : 1f); }
                var pos = Time.time < _holdUntil ? _holdPos + (visualRoot.position - transform.position) : _prevRootPos;
                _ghost.SetPositionAndRotation(pos + transform.right * _ghostOffset, _prevRootRot);
            }
            for (int i = 0; i < _src.Length; i++)
            {
                if (_src[i] == null) continue;
                _prevPos[i] = _src[i].localPosition;
                _prevRot[i] = _src[i].localRotation;
            }
            _prevRootPos = visualRoot.position;
            _prevRootRot = visualRoot.rotation;
            _hasPrev = true;
        }

        // ------------------------------------------------------------------
        // Particules et textures faites par code
        // ------------------------------------------------------------------

        ParticleSystem MakeParticles(string name, Texture2D texture, Vector3 center, Vector3 box, Vector2 size, float gravity, Color a, Color b)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = center;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 250;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var emission = ps.emission;
            emission.rateOverTime = 4f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.3f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            if (particleMaterial != null)
            {
                renderer.material = new Material(particleMaterial) { mainTexture = texture };
            }
            ps.Play();
            return ps;
        }

        static void SetRate(ParticleSystem ps, float rate)
        {
            if (ps == null) return;
            var e = ps.emission;
            e.rateOverTime = rate;
        }

        public static Texture2D DotTexture()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Un bout de pellicule : brun, perforations, bord brûlé orange.</summary>
        static Texture2D FilmBitTexture()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var c = new Color(0.36f, 0.26f, 0.15f, 1f);
                    if (x >= 8 && x < 24) c = new Color(0.55f, 0.43f, 0.28f, 1f);           // image
                    if ((x < 5 || x > 26) && y % 6 < 3) c = new Color(0f, 0f, 0f, 0f);       // perforations
                    float edge = y + Mathf.Sin(x * 0.9f) * 2f;
                    if (edge > 26f) c = new Color(1f, 0.55f, 0.12f, 1f);                    // bord brûlé
                    if (edge > 29f) c = new Color(0f, 0f, 0f, 0f);
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Halo du visage : lueur ronde + rayons fins (comme sur la planche).</summary>
        public static Texture2D HaloTexture()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f) / (n / 2f);
                    float r = p.magnitude;
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                    float ang = Mathf.Atan2(p.y, p.x);
                    float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 8f)), 60f) * Mathf.Clamp01(1f - r) * 0.8f;
                    float a = Mathf.Clamp01(glow + rays);
                    tex.SetPixel(x, y, new Color(1f, 0.93f, 0.75f, a));
                }
            tex.Apply();
            return tex;
        }

        /// <summary>Le « cookie » du faisceau : rond, bords doux, grains de poussière.</summary>
        public static Texture2D CookieTexture()
        {
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var rnd = new System.Random(57);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f) / (n / 2f);
                    float v = Mathf.Clamp01((1f - p.magnitude) * 3f);
                    v *= 0.82f + 0.18f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                    if (rnd.NextDouble() < 0.012) v *= 0.35f;
                    tex.SetPixel(x, y, new Color(v, v, v, v));
                }
            tex.Apply();
            return tex;
        }

        static AudioClip _larsen;

        /// <summary>Larsen de micro : un sifflement aigu qui monte, puis coupe net.</summary>
        static AudioClip Larsen()
        {
            if (_larsen != null) return _larsen;
            const int rate = 22050;
            int count = (int)(rate * 1.3f);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float f = 2550f + Mathf.Sin(t * 5.5f) * 40f + t * 180f;
                phase += 2f * Mathf.PI * f / rate;
                float env = Mathf.Clamp01(t / 0.9f) * (t > 1.22f ? Mathf.Clamp01((1.3f - t) / 0.08f) : 1f);
                data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2.01f) * 0.2f) * env * 0.5f;
            }
            _larsen = AudioClip.Create("Larsen", count, 1, rate, false);
            _larsen.SetData(data, 0);
            return _larsen;
        }
    }
}
