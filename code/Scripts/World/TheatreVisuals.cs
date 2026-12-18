using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Ce que chaque client voit du piège du Level 10 : la cage qui monte au treuil et qui tombe, la ficelle tendue,
    /// les peaux de banane, la pelote, les bananes et la clé qui disparaissent quand on les prend, la poursuite,
    /// le voyant du téléphone. Tout est lu dans les NetworkVariables de GameManager.Theatre.
    /// </summary>
    public class TheatreVisuals : MonoBehaviour
    {
        public Transform cage;
        [Tooltip("Hauteur locale de la cage, posée sur la scène et hissée dans les cintres.")]
        public float cageDownY, cageUpY;
        public GameObject rope, ropeHalfJardin, ropeHalfCour;
        public GameObject peels, pelote, basketBananas, divaKey;
        public Light followSpot;
        public GameObject followSpotBeam;
        public Renderer phoneLamp;
        public AudioSource cageAudio, winchAudio;

        float _y;
        bool _wasFalling, _winching;
        Material _lampMat;

        void Start()
        {
            if (cage != null) _y = cageDownY;
            if (phoneLamp != null) _lampMat = phoneLamp.material;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            float now = gm.ServerNow;

            // --- La cage ---
            if (cage != null)
            {
                bool falling = gm.CageDropAt.Value >= 0f;
                if (falling)
                {
                    float k = Mathf.Clamp01((now - gm.CageDropAt.Value) / gm.cageFallTime);
                    _y = Mathf.Lerp(cageUpY, cageDownY, k * k);
                }
                else if (gm.WinchStart.Value >= 0f)
                {
                    float k = Mathf.Clamp01((now - gm.WinchStart.Value) / gm.winchTime);
                    _y = Mathf.MoveTowards(_y, Mathf.Lerp(cageDownY, cageUpY, k), Time.deltaTime * 4f);
                }
                else _y = Mathf.MoveTowards(_y, gm.CageUp.Value ? cageUpY : cageDownY, Time.deltaTime * (gm.CageUp.Value ? 4f : 2.5f));
                var p = cage.localPosition;
                p.y = _y;
                cage.localPosition = p;
                // Elle se balance un peu en haut, comme un vrai décor pendu.
                cage.localRotation = gm.CageUp.Value && !falling ? Quaternion.Euler(Mathf.Sin(Time.time * 0.7f) * 1.2f, 0f, Mathf.Sin(Time.time * 0.5f) * 1.5f) : Quaternion.identity;
                // Le son commence au levier : son fracas tombe pile à l'impact, 0,45 s après.
                var crash = ProceduralAudio.Custom("Cage_Chute");
                if (falling && !_wasFalling && cageAudio != null && crash != null) cageAudio.PlayOneShot(crash, 1f);
                if (falling && _y <= cageDownY + 0.02f && !_landed) Impact(crash == null);
                if (!falling && _wasFalling && !_landed) Impact(crash == null);
                if (!falling) _landed = false;
                _wasFalling = falling;
            }

            bool winching = gm.WinchStart.Value >= 0f;
            if (winchAudio != null && winching != _winching)
            {
                if (winching) { winchAudio.clip = CostumeSounds.Winch(); winchAudio.loop = true; winchAudio.Play(); }
                else winchAudio.Stop();
            }
            _winching = winching;

            // --- La ficelle, les bananes, les objets pris ---
            Show(rope, gm.RopeTied);
            Show(ropeHalfJardin, !gm.RopeTied && (gm.RopeHooks.Value & 1) != 0);
            Show(ropeHalfCour, !gm.RopeTied && (gm.RopeHooks.Value & 2) != 0);
            Show(pelote, !gm.RopeTied && gm.RopeCarriers.Value == 0);
            Show(peels, gm.BananasPlaced.Value);
            Show(basketBananas, !gm.BananasPlaced.Value && gm.BananaCarriers.Value == 0);
            Show(divaKey, !gm.DivaKeyTaken.Value);

            // --- La poursuite ---
            bool spot = gm.SpotOn.Value;
            if (followSpot != null)
            {
                followSpot.enabled = spot;
                if (spot) followSpot.intensity = Time.time - _impactAt is > 0.05f and < 0.17f ? 4f : 60f + Mathf.Sin(Time.time * 23f) * 1.5f; // un clignement à l'impact
            }
            Show(followSpotBeam, spot);

            // --- Le téléphone : voyant rouge qui clignote pendant l'appel, vert quand la police est prévenue ---
            if (_lampMat != null)
            {
                Color c = gm.PoliceCalled.Value ? new Color(0.2f, 1f, 0.3f)
                    : gm.CallStart.Value >= 0f ? (Mathf.Repeat(Time.time, 0.6f) < 0.3f ? new Color(1f, 0.15f, 0.1f) : Color.black)
                    : new Color(0.5f, 0.05f, 0.04f);
                _lampMat.SetColor("_BaseColor", c);
                _lampMat.SetColor("_EmissionColor", c * 2.5f);
            }
        }

        // ------------------------------------------------------------------
        // L'impact de la cage, et le plan « vu du public » (2 s, une seule fois : quand il est pris)
        // ------------------------------------------------------------------

        bool _landed, _captured;
        float _impactAt = -10f, _shotAt = -10f;
        Camera _cam;

        public static bool ShotPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => ShotPlaying = false;

        void OnDisable() => ShotPlaying = false;

        void Impact(bool noClip)
        {
            _landed = true;
            _impactAt = Time.time;
            if (noClip && cageAudio != null) cageAudio.PlayOneShot(CostumeSounds.Crash(), 1f);
            var me = PlayerNetwork.Local;
            if (me != null && Vector3.Distance(me.transform.position, cage.position) < 10f) CameraShake.Add(1.6f, 0.4f);
            Dust();
        }

        /// <summary>La poussière de la scène, chassée en anneau (5 m) par la cage.</summary>
        void Dust()
        {
            var ghost = FindFirstObjectByType<Monsters.CeremonyMasterFigure>();
            if (ghost == null || ghost.particleMaterial == null) return;
            var go = new GameObject("Poussière de la cage");
            go.transform.SetPositionAndRotation(cage.position + Vector3.up * 0.12f, Quaternion.Euler(-90f, 0f, 0f));
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startColor = new Color(0.804f, 0.722f, 0.604f, 0.5f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.9f;
            shape.radiusThickness = 0f;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 90) });
            var slow = ps.limitVelocityOverLifetime;
            slow.enabled = true;
            slow.dampen = 0.12f;
            slow.limit = 0.3f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = g;
            go.GetComponent<ParticleSystemRenderer>().material = new Material(ghost.particleMaterial) { mainTexture = Monsters.CeremonyMasterFigure.DotTexture() };
            ps.Play();
            Destroy(go, 1.5f);
        }

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            bool here = gm != null && LevelLayout.Instance != null && LevelLayout.Instance.trapCenter != null;
            bool captured = here && gm.GhostCaptured.Value;
            if (captured && !_captured && Time.time - _impactAt < 1f) _shotAt = Time.time;
            _captured = captured;
            float t = Time.time - _shotAt;
            bool on = captured && t < 2f && !gm.EndingPlaying;
            if (on && _cam == null)
            {
                var go = new GameObject("Caméra du public");
                go.transform.SetParent(transform, false);
                _cam = go.AddComponent<Camera>();
                _cam.depth = 55f;
                _cam.nearClipPlane = 0.05f;
                _cam.farClipPlane = 120f;
                _cam.fieldOfView = 40f;
                var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            }
            if (_cam != null) _cam.enabled = on;
            ShotPlaying = on;
            if (!on) return;
            var trap = LevelLayout.Instance.trapCenter.position;
            var audience = Monsters.CeremonyMasterMonster.Audience;
            float shake = Mathf.Max(0f, 0.3f - t) / 0.3f * 0.05f;
            var eye = trap + audience * Mathf.Lerp(6.5f, 5.5f, Mathf.SmoothStep(0f, 1f, t / 2f)) + Vector3.up * 1.2f + Random.insideUnitSphere * shake;
            _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(trap + Vector3.up - eye));
        }

        static void Show(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }
    }
}
