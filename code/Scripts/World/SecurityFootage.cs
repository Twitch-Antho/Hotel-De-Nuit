using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Fin de la V1 : l'enregistrement du disque « CAM 03 – 13/11 », lu dans la salle serveur de la boutique.
    /// Une caméra de surveillance, au-dessus de la porte de l'hôtel, filme pour de vrai le décor devant l'hôtel (Level 1) :
    /// le camion « Déménagements Nocturnes » est garé, quatre déménageurs en sautent, passent le portail et entrent
    /// dans l'hôtel. Puis l'heure défile en accéléré jusqu'au matin : personne ne ressort.
    /// Lancé pour tout le monde en même temps (heure serveur). Les joueurs dans la salle le voient en plein écran
    /// (Entrée pour fermer chez soi) ; le grand écran du bureau le passe aussi.
    /// </summary>
    public partial class SecurityFootage : MonoBehaviour
    {
        public const float Duration = 40f;
        public static float DurationOf(int disk) => disk == 3 ? MineDuration : disk == 2 ? SequelDuration : Duration;

        [Tooltip("Matériau HotelDeNuit/Videosurveillance (copié pour l'écran et pour le plein écran).")]
        public Material screenMaterial;
        [Tooltip("Le grand écran du bureau de la salle serveur.")]
        public Renderer mainMonitor;
        [Tooltip("Centre de la salle : le plein écran ne s'affiche que pour les joueurs dans la salle.")]
        public Transform roomCenter;
        [Tooltip("Demi-dimensions de la salle autour du centre.")]
        public Vector3 roomHalfExtents = new(3.25f, 2f, 3.5f);

        // Caméra de surveillance (coordonnées du Level 1).
        static readonly Vector3 CameraPosition = new(2.2f, 4.1f, -11.4f); // au-dessus de la porte de l'hôtel
        static readonly Vector3 CameraLookAt = new(0.7f, 0.6f, -23f);   // la cour, le portail, le camion
        const float CameraFov = 40f;

        // Le chemin des déménageurs (coordonnées du Level 1) : le portail, la cour, la porte de l'hôtel.
        static readonly Vector3 Gate = new(0f, 0f, -25.2f);
        static readonly Vector3 HotelDoorPoint = new(0f, 0f, -10.6f);
        static readonly int[] TeamColors = { 0, 1, 3, 4 }; // rouge, bleu, jaune, violet : une autre équipe

        // Minutage (secondes depuis le début).
        const float SignalAt = 1.4f, JumpAt = 3.2f, FastForwardAt = 23f, FastForwardEnd = 30f, LetterAt = 33.5f;
        const float WalkSpeed = 1.55f;

        Camera _cam;
        Light _infrared; // projecteur infrarouge de la caméra : allumé seulement pendant la lecture
        RenderTexture _rt;
        Material _monitorMat, _overlayMat;
        float _playingStart = -1f;     // heure serveur de la lecture en cours
        float _dismissed = -2f;        // lecture fermée (Entrée) par le joueur local
        float _nextFrame;
        float _glitchUntil;
        int _gone;
        FilmMix _mix;
        readonly List<Mover> _team = new();

        class Mover
        {
            public Transform root;
            public HumanRig rig;
            public Vector3 from, land, gate, yard, door;
            public float delay;
            public Vector3 last;
            public bool inside;
        }

        void Awake()
        {
            _mix = new FilmMix(gameObject);
            if (screenMaterial != null)
            {
                _monitorMat = new Material(screenMaterial);
                _overlayMat = new Material(screenMaterial);
                _overlayMat.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                _overlayMat.SetFloat("_Emission", 1f);
                _overlayMat.SetFloat("_Brightness", 2.7f);
                _monitorMat.SetFloat("_Brightness", 2.7f);
                _monitorMat.SetFloat("_Static", 0.9f);
                _monitorMat.SetFloat("_Emission", 1.6f);
                if (mainMonitor != null) mainMonitor.sharedMaterial = _monitorMat;
            }
        }

        void OnDestroy()
        {
            Cleanup();
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_monitorMat != null) Destroy(_monitorMat);
            if (_overlayMat != null) Destroy(_overlayMat);
        }

        float Now => GameManager.Instance != null && GameManager.Instance.NetworkManager != null
            ? GameManager.Instance.NetworkManager.ServerTime.TimeAsFloat : Time.time;

        bool LocalInRoom
        {
            get
            {
                var me = PlayerNetwork.Local;
                if (me == null || roomCenter == null) return false;
                var p = roomCenter.InverseTransformPoint(me.transform.position);
                return Mathf.Abs(p.x) < roomHalfExtents.x && Mathf.Abs(p.y) < roomHalfExtents.y + 1f && Mathf.Abs(p.z) < roomHalfExtents.z;
            }
        }

        // ------------------------------------------------------------------
        // Lecture
        // ------------------------------------------------------------------

        void LateUpdate()
        {
            var gm = GameManager.Instance;
            float start = gm != null ? gm.FootageStart.Value : -1f;
            float t = start >= 0f ? Now - start : -1f;
            int disk = gm != null ? gm.FootageDisk.Value : 1;
            bool playing = start >= 0f && t >= 0f && t < DurationOf(disk);

            if (playing && !Mathf.Approximately(start, _playingStart)) { _sequel = disk == 2; _mine = disk == 3; Begin(start); }
            if (!playing && _playingStart >= 0f) End();
            if (!playing) return;
            if (_mine) { PlayMine(t, start); return; }
            if (_sequel) { PlaySequel(t, start); return; }

            Animate(t);
            // 12 images par seconde : saccadé comme une vraie caméra de surveillance.
            if (Time.unscaledTime >= _nextFrame && t >= SignalAt && t < LetterAt)
            {
                _nextFrame = Time.unscaledTime + 1f / 12f;
                _cam.Render();
            }
            float glitch = Time.unscaledTime < _glitchUntil ? 1f : t < SignalAt ? 0.6f : 0f;
            bool snow = t < SignalAt || t >= LetterAt;
            foreach (var m in new[] { _monitorMat, _overlayMat })
            {
                if (m == null) continue;
                m.SetTexture("_MainTex", _rt);
                m.SetFloat("_Glitch", glitch);
                m.SetFloat("_Static", snow ? 0.95f : 0f);
            }

            // Le fond de la bande, la nuit dehors, les pas qui s'éloignent, le craquement quand l'un d'eux disparaît.
            _mix.Frame(t, !LocalInRoom || Mathf.Approximately(_dismissed, start));
            _mix.Hit(0.05f, FilmSounds.Play, 0.5f);
            _mix.Bed("bande", FilmSounds.Tape, t < SignalAt ? 0.5f : t < LetterAt ? 0.25f : 0.1f, t >= FastForwardAt && t < FastForwardEnd ? 1.9f : 1f);
            if (t > SignalAt && t < LetterAt) _mix.Bed("nuit", FilmSounds.Night, 0.3f);
            for (int i = 0; i < 4; i++) _mix.Hit(JumpAt + i * 0.7f + 0.45f, ProceduralAudio.Land, 0.14f);
            for (float s = 5f; s < 15f; s += 0.46f) _mix.Hit(s, ProceduralAudio.StoneStep, 0.07f);
            _mix.Hit(6.3f, ProceduralAudio.DoorCreak, 0.12f);
            foreach (var at in new[] { SignalAt, FastForwardAt, FastForwardEnd, LetterAt }) _mix.Hit(at, FilmSounds.Glitch, 0.3f);
            CloseKey(start);
        }

        void Begin(float start)
        {
            Cleanup();
            _playingStart = start;
            _gone = 0;
            _nextFrame = 0f;
            if (_rt == null) _rt = new RenderTexture(640, 360, 24) { name = "Caméra 03" };
            if (_cam == null)
            {
                var go = new GameObject("Caméra de surveillance 03 (enregistrement)");
                _cam = go.AddComponent<Camera>();
                _cam.enabled = false;
                _cam.nearClipPlane = 0.1f;
                _cam.farClipPlane = 200f;
                _cam.targetTexture = _rt;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = false;
                data.renderShadows = true;
                _infrared = new GameObject("Projecteur infrarouge").AddComponent<Light>();
                _infrared.transform.SetParent(go.transform, false);
                _infrared.type = LightType.Spot;
                _infrared.spotAngle = 100f;
                _infrared.innerSpotAngle = 20f;
                _infrared.range = 42f;
                _infrared.intensity = 30f;
                _infrared.color = new Color(0.95f, 1f, 0.95f);
                _infrared.shadows = LightShadows.None;
                _infrared.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f); // un peu plus loin que le centre de l'image
            }
            _infrared.enabled = true;
            // Sans ça, la dernière image du disque précédent reste derrière le titre.
            var active = RenderTexture.active;
            RenderTexture.active = _rt;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = active;
            _mix.Stop();
            ResetLook();
            if (_mine) BeginMine();
            else if (_sequel)
            {
                _infrared.enabled = false;
                _cam.fieldOfView = 62f;
                SequelSet.Get().Show(true);
            }
            else
            {
                _cam.fieldOfView = CameraFov;
                _cam.transform.SetPositionAndRotation(CameraPosition, Quaternion.LookRotation(CameraLookAt - CameraPosition));
                SpawnTeam();
            }
        }

        void End()
        {
            Cleanup();
            _playingStart = -1f;
            _mix?.Stop();
            ResetLook();
            if (_infrared != null) _infrared.enabled = false;
            if (_monitorMat != null) { _monitorMat.SetFloat("_Static", 0.9f); _monitorMat.SetFloat("_Glitch", 0f); }
        }

        void Cleanup()
        {
            if (SequelSet.Exists) SequelSet.Get().Show(false);
            if (MineSet.Exists) MineSet.Get().Show(false);
            foreach (var m in _team) if (m.root != null) Destroy(m.root.gameObject);
            _team.Clear();
            if (HotelGate.Instance != null) HotelGate.Instance.SetOpen(0f);
        }

        /// <summary>Quatre copies du corps du joueur local, chacune dans une autre couleur de combinaison.</summary>
        void SpawnTeam()
        {
            var me = PlayerNetwork.Local;
            var body = me != null ? me.GetComponent<PlayerBodyAnimator>() : null;
            if (body == null || body.rig == null) return;
            var truck = MovingTruck.Instance != null ? MovingTruck.Instance.transform : null;
            Vector3 TruckPoint(float x, float y, float z) => truck != null
                ? truck.position + truck.rotation * new Vector3(x, y, z)
                : new Vector3(2.5f + x, y, -32.6f + z);

            var block = new MaterialPropertyBlock();
            for (int i = 0; i < 4; i++)
            {
                var copy = Instantiate(body.rig.gameObject);
                copy.name = "Déménageur de la première équipe " + (i + 1);
                foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
                var rig = copy.GetComponent<HumanRig>();
                rig.CopyRest(body.rig);
                var src = body.rig.GetComponentsInChildren<Renderer>(true);
                var dst = copy.GetComponentsInChildren<Renderer>(true);
                var color = PlayerNetwork.SuitColors[TeamColors[i] % PlayerNetwork.SuitColors.Length];
                for (int r = 0; r < src.Length && r < dst.Length; r++)
                {
                    src[r].GetPropertyBlock(block);
                    if (!block.isEmpty) block.SetColor("_BaseColor", color); // la combinaison
                    dst[r].SetPropertyBlock(block);
                    dst[r].forceRenderingOff = false;
                }
                foreach (var child in copy.GetComponentsInChildren<Transform>(true))
                    if (child.name.Contains("Lampe")) child.gameObject.SetActive(false);

                float x = i % 2 == 0 ? -0.45f : 0.45f;
                var m = new Mover
                {
                    root = copy.transform,
                    rig = rig,
                    from = TruckPoint(x, 1f, 2.2f - i / 2 * 0.6f),
                    land = TruckPoint(x * 1.4f, 0f, 3.7f),
                    gate = Gate + new Vector3((i - 1.5f) * 0.55f, 0f, 0f),
                    yard = Gate + new Vector3((i - 1.5f) * 0.9f, 0f, 4.5f),
                    door = HotelDoorPoint + new Vector3((i - 1.5f) * 0.4f, 0f, 0f),
                    delay = i * 0.7f,
                };
                m.last = m.from;
                copy.transform.SetPositionAndRotation(m.from, Quaternion.LookRotation(m.gate - m.land));
                copy.SetActive(false); // encore dans le camion
                _team.Add(m);
            }
        }

        void Animate(float t)
        {
            // Le portail s'ouvre quand le premier arrive, et se referme tout seul quand le dernier est entré.
            if (HotelGate.Instance != null)
            {
                float open = Mathf.Clamp01((t - 6.2f) / 1.6f);
                if (_gone >= _team.Count && _team.Count > 0) open = 1f - Mathf.Clamp01((t - 21f) / 2.5f);
                HotelGate.Instance.SetOpen(open);
            }

            foreach (var m in _team)
            {
                if (m.root == null || m.inside) continue;
                float u = t - JumpAt - m.delay;
                if (u < 0f) continue;
                if (!m.root.gameObject.activeSelf) m.root.gameObject.SetActive(true);
                Vector3 at;
                bool walking;
                if (u < 0.45f)
                {
                    float h = u / 0.45f; // saut hors du camion
                    at = Vector3.Lerp(m.from, m.land, h) + Vector3.up * (Mathf.Sin(h * Mathf.PI) * 0.35f);
                    walking = false;
                }
                else
                {
                    float d = (u - 0.45f) * WalkSpeed;
                    float a = Vector3.Distance(m.land, m.gate), b = Vector3.Distance(m.gate, m.yard), c = Vector3.Distance(m.yard, m.door);
                    if (d < a) at = Vector3.MoveTowards(m.land, m.gate, d);
                    else if (d < a + b) at = Vector3.MoveTowards(m.gate, m.yard, d - a);
                    else at = Vector3.MoveTowards(m.yard, m.door, d - a - b);
                    walking = true;
                    if (d >= a + b + c)
                    {
                        // Entré dans l'hôtel : l'image saute.
                        m.inside = true;
                        m.root.gameObject.SetActive(false);
                        _gone++;
                        _glitchUntil = Time.unscaledTime + 0.3f;
                        continue;
                    }
                    var dir = Vector3.ProjectOnPlane(at - m.last, Vector3.up);
                    if (dir.sqrMagnitude > 1e-6f) m.root.rotation = Quaternion.Slerp(m.root.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                }
                float dist = Vector3.Distance(at, m.last);
                m.root.position = at;
                m.last = at;
                m.rig.Animate(walking ? RigPose.Marche : RigPose.Debout, walking ? WalkSpeed : 0f, walking ? dist : 0f);
            }
        }

        // ------------------------------------------------------------------
        // Plein écran
        // ------------------------------------------------------------------

        /// <summary>L'heure affichée par la caméra : 23:46:52 au début, puis le matin en accéléré.</summary>
        static string Clock(float t)
        {
            float seconds = 23f * 3600f + 46f * 60f + 52f + Mathf.Max(0f, t - SignalAt);
            if (t > FastForwardAt)
            {
                float k = Mathf.Clamp01((t - FastForwardAt) / (FastForwardEnd - FastForwardAt));
                seconds += Mathf.SmoothStep(0f, 1f, k) * 6.3f * 3600f + Mathf.Max(0f, t - FastForwardEnd);
            }
            bool nextDay = seconds >= 24f * 3600f;
            seconds %= 24f * 3600f;
            int h = (int)(seconds / 3600f), mi = (int)(seconds / 60f) % 60, s = (int)seconds % 60;
            return (nextDay ? "14/11" : "13/11") + "/2026   " + h.ToString("00") + ":" + mi.ToString("00") + ":" + s.ToString("00");
        }

        void OnGUI()
        {
            if (_playingStart < 0f || _overlayMat == null || !LocalInRoom || Mathf.Approximately(_dismissed, _playingStart)) return;
            float t = Now - _playingStart;
            if (t < 0f || t >= (_mine ? MineDuration : _sequel ? SequelDuration : Duration)) return;
            GUI.depth = -900;
            if (_mine) { MineGUI(t); return; }
            if (_sequel) { SequelGUI(t); return; }
            float sw = Screen.width, sh = Screen.height, s = sh / 1080f;
            var full = new Rect(0f, 0f, sw, sh);
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(full, Texture2D.whiteTexture);
            GUI.color = old;

            if (t < LetterAt)
            {
                // L'image, au format 16/9, centrée.
                float w = Mathf.Min(sw, sh * 16f / 9f), h = w * 9f / 16f;
                var frame = new Rect((sw - w) / 2f, (sh - h) / 2f, w, h);
                if (Event.current.type == EventType.Repaint) Graphics.DrawTexture(frame, _rt != null ? _rt : Texture2D.blackTexture, _overlayMat);

                var hud = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
                var hudRight = new GUIStyle(hud) { alignment = TextAnchor.UpperRight };
                float pad = 36f * s;
                Shadowed(new Rect(frame.x + pad, frame.y + pad, 700f * s, 44f * s), t < SignalAt ? "LECTURE DU DISQUE..." : "CAM 03 · ENTRÉE PRINCIPALE", hud, new Color(0.9f, 0.95f, 0.9f));
                if (t >= SignalAt)
                {
                    if (Mathf.Repeat(t, 1f) < 0.6f)
                        Shadowed(new Rect(frame.xMax - pad - 300f * s, frame.y + pad, 300f * s, 44f * s), "● REC", hudRight, new Color(1f, 0.25f, 0.2f));
                    Shadowed(new Rect(frame.x + pad, frame.yMax - pad - 44f * s, 700f * s, 44f * s), Clock(t), hud, new Color(0.9f, 0.95f, 0.9f));
                    if (t >= FastForwardAt && t < FastForwardEnd)
                        Shadowed(new Rect(frame.xMax - pad - 300f * s, frame.yMax - pad - 44f * s, 300f * s, 44f * s), "▶▶ x900", hudRight, new Color(0.9f, 0.95f, 0.9f));
                    if (t >= FastForwardEnd + 0.5f)
                    {
                        FilmGui.Subtitle(frame, "", "Aucun d'entre eux n'est ressorti.", t, FastForwardEnd + 0.5f, LetterAt, 0.14f);
                    }
                }
            }
            else
            {
                // Écran noir, puis le mot du client (une lettre glissée avec le disque).
                float a = Mathf.Clamp01((t - LetterAt - 0.6f) / 1f) * Mathf.Clamp01((Duration - t) / 0.8f);
                FilmGui.Card(full, "Une lettre, avec le disque", "« Vous n'êtes pas les premiers.\nEux non plus ne posaient pas de questions. » — V.", a, 1f);
            }
            CloseHint(s, t);
        }

        static void Shadowed(Rect r, string text, GUIStyle style, Color color)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, color.a * 0.8f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            GUI.color = color;
            GUI.Label(r, text, style);
            GUI.color = old;
        }
    }
}
