using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Tout ce qui se voit et s'entend dans la salle du Level 9, chez chaque joueur, d'après l'état du GameManager :
    /// le film d'avant-programme sur l'écran (images de Claude Design, grain, scintillement, ronds de changement de
    /// bobine), le faisceau, les lumières de la salle qui se rallument à moitié quand le film s'arrête, les bobines
    /// qui tournent, le feu, les bobines de la chambre forte, l'établi, l'extincteur, et le reflet du Projectionniste.
    /// </summary>
    public class CinemaVisuals : MonoBehaviour
    {
        public static CinemaVisuals Instance { get; private set; }

        [Header("Écran et faisceau")]
        public Renderer screen;
        public GameObject[] cueDots;
        public Light screenLight;
        public GameObject beam;
        public Light beamLight;
        public Light[] houseLights;

        [Header("Projecteur")]
        public Transform[] projectorReels;
        public GameObject loadedReel;
        public GameObject[] spentReels;
        public GameObject fire;
        public AudioSource projectorAudio, filmAudio, fireAudio;

        [Header("Chambre forte, établi, extincteur")]
        public GameObject[] vaultReels;
        public GameObject vhs;
        public GameObject benchReel;
        public Transform benchCrank;
        public GameObject extinguisherOnHook;

        [Header("Le Projectionniste (reflet)")]
        public Transform cabinWindow;
        public GameObject projectionist;

        public float ScreenBrightness { get; private set; } = 0.6f;

        Texture2D[] _frames;
        float[] _frameBrightness;
        float[] _houseBase;
        float _beamBase, _screenLightBase, _flicker, _ghost;
        MaterialPropertyBlock _block;
        bool _running = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void Awake()
        {
            Instance = this;
            _frames = Resources.LoadAll<Texture2D>("Film1957");
            System.Array.Sort(_frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            _frameBrightness = new float[_frames.Length];
            for (int i = 0; i < _frames.Length; i++) _frameBrightness[i] = i == 0 || i == _frames.Length - 1 ? 0.25f : 0.7f;
            _houseBase = new float[houseLights?.Length ?? 0];
            for (int i = 0; i < _houseBase.Length; i++) { _houseBase[i] = houseLights[i].intensity; houseLights[i].intensity = 0f; }
            if (beamLight != null) _beamBase = beamLight.intensity;
            if (screenLight != null) _screenLightBase = screenLight.intensity;
            if (projectionist != null) projectionist.SetActive(false);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void FilmChanged(bool running)
        {
            _running = running;
            if (projectorAudio != null && !running) projectorAudio.PlayOneShot(CinemaSounds.Clatter(), 0.7f);
        }

        public void ProjectionistActed()
        {
            if (projectorAudio != null) projectorAudio.PlayOneShot(CinemaSounds.Clatter(), 1f);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var layout = LevelLayout.Instance;
            if (gm == null || layout == null || layout.levelNumber != GameManager.CinemaLevel) return;
            bool running = gm.FilmRunning;
            float now = gm.ServerNow;

            // --- Écran ---
            _block ??= new MaterialPropertyBlock();
            Texture tex = Texture2D.whiteTexture;
            float bright = 1f;
            if (running && _frames.Length > 0)
            {
                // Une image toutes les ~7 s, dans l'ordre du film ; le scintillement de la vieille pellicule.
                int frame = Mathf.FloorToInt((gm.reelDuration - gm.FilmLeft) / 7f) % _frames.Length;
                tex = _frames[frame];
                _flicker = Mathf.Lerp(_flicker, Random.Range(0.82f, 1f), Time.deltaTime * 25f);
                bright = _flicker;
                ScreenBrightness = _frameBrightness[frame] * _flicker;
            }
            else ScreenBrightness = 1f;
            if (screen != null)
            {
                screen.GetPropertyBlock(_block);
                _block.SetTexture("_BaseMap", tex);
                _block.SetColor("_BaseColor", Color.white * bright);
                screen.SetPropertyBlock(_block);
            }
            bool cue = running && gm.FilmLeft <= 8f && gm.FilmLeft > 1f && (gm.FilmLeft > 6.5f || gm.FilmLeft < 2.5f);
            if (cueDots != null) foreach (var d in cueDots) if (d != null && d.activeSelf != cue) d.SetActive(cue);
            if (screenLight != null) screenLight.intensity = _screenLightBase * (running ? 0.4f + ScreenBrightness * 0.8f : 0.35f);
            if (beam != null && beam.activeSelf != running) beam.SetActive(running);
            if (beamLight != null) beamLight.intensity = running ? _beamBase * bright : 0f;
            for (int i = 0; i < _houseBase.Length; i++)
                if (houseLights[i] != null)
                    houseLights[i].intensity = Mathf.MoveTowards(houseLights[i].intensity, running ? 0f : _houseBase[i] * 0.5f, Time.deltaTime * _houseBase[i]);

            // --- Projecteur ---
            if (projectorReels != null && running)
                foreach (var r in projectorReels) if (r != null) r.Rotate(0f, 220f * Time.deltaTime, 0f, Space.Self);
            if (loadedReel != null && loadedReel.activeSelf != gm.FilmLoaded.Value) loadedReel.SetActive(gm.FilmLoaded.Value);
            if (spentReels != null)
                for (int i = 0; i < spentReels.Length; i++)
                    if (spentReels[i] != null) spentReels[i].SetActive(i < gm.SpentReels.Value);
            if (fire != null && fire.activeSelf != gm.ReelFire.Value) fire.SetActive(gm.ReelFire.Value);
            if (fire != null && gm.ReelFire.Value)
                fire.transform.localScale = new Vector3(1f, 0.85f + Mathf.PerlinNoise(Time.time * 6f, 0f) * 0.4f, 1f);
            Loop(projectorAudio, running, CinemaSounds.ProjectorLoop(), 0.55f);
            Loop(filmAudio, running, CinemaSounds.FilmLoop(), 0.4f);
            Loop(fireAudio, gm.ReelFire.Value, CinemaSounds.FireLoop(), 0.8f);

            // --- Chambre forte, établi, extincteur ---
            if (vaultReels != null)
                for (int i = 0; i < vaultReels.Length; i++)
                    if (vaultReels[i] != null) vaultReels[i].SetActive(i < gm.VaultReels.Value);
            if (vhs != null && vhs.activeSelf == gm.VhsTaken.Value) vhs.SetActive(!gm.VhsTaken.Value);
            if (benchReel != null && benchReel.activeSelf != (gm.BenchState.Value != 0)) benchReel.SetActive(gm.BenchState.Value != 0);
            if (benchCrank != null && gm.BenchState.Value == 1) benchCrank.Rotate(0f, 360f * Time.deltaTime, 0f, Space.Self);
            if (extinguisherOnHook != null && extinguisherOnHook.activeSelf != (gm.ExtinguisherHolder.Value == 0))
                extinguisherOnHook.SetActive(gm.ExtinguisherHolder.Value == 0);

            UpdateReflection();
        }

        static void Loop(AudioSource source, bool on, AudioClip clip, float volume)
        {
            if (source == null) return;
            if (on && !source.isPlaying) { source.clip = clip; source.loop = true; source.volume = volume; source.Play(); }
            else if (!on && source.isPlaying) source.Stop();
        }

        /// <summary>
        /// Le Projectionniste n'existe que dans le reflet de la vitre de la cabine : juste derrière l'épaule du joueur
        /// qui regarde la vitre de près. Quand on se retourne : personne.
        /// </summary>
        void UpdateReflection()
        {
            if (projectionist == null || cabinWindow == null) return;
            var me = PlayerNetwork.Local;
            bool show = false;
            if (me != null && !me.IsDead && me.cameraRoot != null)
            {
                var cam = me.cameraRoot;
                var toGlass = cabinWindow.position - cam.position;
                show = toGlass.magnitude < 1.8f && Vector3.Angle(cam.forward, toGlass) < 35f;
                if (show)
                {
                    // Derrière l'épaule droite du joueur, reflété de l'autre côté de la vitre.
                    var n = cabinWindow.forward;
                    var behind = me.transform.position - me.transform.forward * 0.6f + me.transform.right * 0.45f;
                    var mirrored = behind - 2f * Vector3.Dot(behind - cabinWindow.position, n) * n;
                    var face = me.transform.position - 2f * Vector3.Dot(me.transform.position - cabinWindow.position, n) * n - mirrored;
                    face.y = 0f;
                    projectionist.transform.SetPositionAndRotation(mirrored, Quaternion.LookRotation(face.sqrMagnitude > 0.01f ? face : n));
                }
            }
            _ghost = Mathf.MoveTowards(_ghost, show ? 1f : 0f, Time.deltaTime * (show ? 0.8f : 4f));
            bool active = _ghost > 0.02f;
            if (projectionist.activeSelf != active) projectionist.SetActive(active);
        }
    }
}
