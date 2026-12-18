using HotelDeNuit.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Cinématique du sous-sol (Level 4), 3 secondes, pour le seul joueur qui a touché la porte :
    /// un humain ligoté sur une chaise, au milieu d'un vide noir inondé de sang, sous un projecteur qui grésille.
    /// La caméra avance doucement, en tremblant... puis il relève la tête d'un coup, et noir.
    /// Le décor est construit loin du jeu ; sa caméra ne s'allume que pendant la cinématique.
    /// </summary>
    public class BasementCinematic : MonoBehaviour
    {
        public const float Duration = 3f;

        public Camera cinematicCamera;
        [Tooltip("Départ et arrivée du travelling de la caméra.")]
        public Transform cameraStart, cameraEnd;
        [Tooltip("Ce que la caméra regarde (la tête du prisonnier).")]
        public Transform lookTarget;
        [Tooltip("La tête : penchée, elle se relève d'un coup à la fin.")]
        public Transform head;
        [Tooltip("Le corps, qui se débat dans ses liens.")]
        public Transform body;
        public Light spotlight;
        public AudioSource audioSource;
        [Tooltip("Sons du pack Horror Elements : grondement au début, souffle paniqué, coup final et cri quand il relève la tête.")]
        public AudioClip ambience, breath, impact, scream;
        [Tooltip("Gouttes de sang qui tombent en boucle dans la mare.")]
        public Transform[] drops;
        [Tooltip("Brume de la scène (noire, un peu rouge) : remplace celle de l'étage le temps de son rendu.")]
        public Color fogColor = new(0.03f, 0f, 0f);
        public float fogDensity = 0.12f;

        public static bool IsPlaying { get; private set; }
        static BasementCinematic _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsPlaying = false;
            _instance = null;
        }

        float _start = -100f;
        Quaternion _headRest, _bodyRest;
        float _spotIntensity;
        bool _lockedInput;
        bool _stingerPlayed;
        Vector3[] _dropStarts;
        Color _savedFogColor;
        float _savedFogDensity;

        void Awake()
        {
            _instance = this;
            if (cinematicCamera != null) cinematicCamera.enabled = false;
            if (head != null) _headRest = head.localRotation;
            if (body != null) _bodyRest = body.localRotation;
            if (spotlight != null) _spotIntensity = spotlight.intensity;
            _dropStarts = new Vector3[drops?.Length ?? 0];
            for (int i = 0; i < _dropStarts.Length; i++) _dropStarts[i] = drops[i].localPosition;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
        }

        // Seule la caméra de la cinématique voit la brume noire ; l'étage garde la sienne.
        void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != cinematicCamera) return;
            _savedFogColor = RenderSettings.fogColor;
            _savedFogDensity = RenderSettings.fogDensity;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;
        }

        void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != cinematicCamera) return;
            RenderSettings.fogColor = _savedFogColor;
            RenderSettings.fogDensity = _savedFogDensity;
        }

        /// <summary>Lance la cinématique pour le joueur local (sans effet si elle tourne déjà).</summary>
        public static void Play()
        {
            if (_instance == null || IsPlaying) return;
            _instance.Begin();
        }

        void Begin()
        {
            IsPlaying = true;
            _start = Time.time;
            _stingerPlayed = false;
            if (cinematicCamera != null) cinematicCamera.enabled = true;
            var local = PlayerNetwork.Local;
            if (local != null && local.Controller != null && !local.Controller.inputLocked)
            {
                local.Controller.inputLocked = true;
                _lockedInput = true;
            }
            if (audioSource != null)
            {
                audioSource.PlayOneShot(ambience != null ? ambience : ProceduralAudio.Heartbeat(), 0.9f);
                if (breath != null) audioSource.PlayOneShot(breath, 0.7f);
            }
        }

        void End()
        {
            IsPlaying = false;
            if (cinematicCamera != null) cinematicCamera.enabled = false;
            if (head != null) head.localRotation = _headRest;
            if (body != null) body.localRotation = _bodyRest;
            if (audioSource != null) audioSource.Stop();
            var local = PlayerNetwork.Local;
            if (_lockedInput && local != null && local.Controller != null) local.Controller.inputLocked = false;
            _lockedInput = false;
        }

        void LateUpdate()
        {
            if (!IsPlaying) return;
            float t = (Time.time - _start) / Duration;
            if (t >= 1f) { End(); return; }

            // Travelling lent vers le prisonnier, caméra « à l'épaule » qui tremble de plus en plus.
            if (cinematicCamera != null && cameraStart != null && cameraEnd != null)
            {
                float ease = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.85f));
                var pos = Vector3.Lerp(cameraStart.position, cameraEnd.position, ease);
                float shake = 0.006f + t * 0.02f;
                pos += new Vector3(Mathf.PerlinNoise(Time.time * 9f, 0f) - 0.5f, Mathf.PerlinNoise(0f, Time.time * 9f) - 0.5f, 0f) * shake * 2f;
                cinematicCamera.transform.position = pos;
                var look = lookTarget != null ? lookTarget.position : cameraEnd.position + cameraEnd.forward;
                cinematicCamera.transform.rotation = Quaternion.LookRotation(look - pos) * Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * 1.5f);
            }

            // Il se débat ; à 85 % il relève brusquement la tête vers la caméra.
            if (body != null)
                body.localRotation = _bodyRest * Quaternion.Euler(Mathf.Sin(Time.time * 23f) * 1.5f, Mathf.Sin(Time.time * 17f) * 3f, Mathf.Sin(Time.time * 29f) * 2f);
            if (head != null)
            {
                bool snapped = t > 0.85f;
                var target = snapped ? Quaternion.Euler(-25f, 0f, 0f) : Quaternion.Euler(35f + Mathf.Sin(Time.time * 6f) * 4f, Mathf.Sin(Time.time * 3f) * 8f, 0f);
                head.localRotation = Quaternion.Slerp(head.localRotation, _headRest * target, Time.deltaTime * (snapped ? 30f : 4f));
                if (snapped && !_stingerPlayed && audioSource != null)
                {
                    _stingerPlayed = true;
                    audioSource.PlayOneShot(scream != null ? scream : ProceduralAudio.Scream(), 1f);
                    audioSource.PlayOneShot(impact != null ? impact : ProceduralAudio.Stinger(), 1f);
                }
            }

            // Le sang goutte (chaque goutte tombe, disparaît dans la mare, recommence).
            for (int i = 0; i < _dropStarts.Length; i++)
            {
                float fall = Mathf.Repeat(Time.time * 1.4f + i * 0.37f, 1f);
                var start = _dropStarts[i];
                drops[i].localPosition = new Vector3(start.x, Mathf.Lerp(start.y, 0f, fall * fall), start.z);
            }

            // Le projecteur grésille.
            if (spotlight != null)
                spotlight.intensity = _spotIntensity * (Mathf.PerlinNoise(Time.time * 25f, 3f) > 0.3f ? 1f : 0.15f);
        }

        /// <summary>Fondu au noir au début et à la fin (par-dessus tout, HUD compris).</summary>
        void OnGUI()
        {
            if (!IsPlaying) return;
            float t = (Time.time - _start) / Duration;
            float alpha = t < 0.12f ? 1f - t / 0.12f : t > 0.93f ? 1f : 0f;
            GUI.depth = -1000;
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
