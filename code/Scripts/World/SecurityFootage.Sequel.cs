using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Disque n° 2 : « FOURGON 2 – 14/11 » (après la fin du Level 10). La caméra arrière du fourgon de police :
    /// « Valcourt », menotté, lève les yeux, et le bord de son visage se décolle... Coupure. 02:31, le commissariat :
    /// l'agent lui arrache le visage — c'est un masque. Dessous, un comédien terrifié qu'un inconnu a payé.
    /// Coupure. 03:47, le col des Cimes : le vrai Valcourt monte vers un grand hôtel, se retourne, soulève son chapeau.
    /// Puis un nouveau contrat, signé E. V. (Décor et acteurs : SequelSet.)
    /// </summary>
    public partial class SecurityFootage
    {
        public const float SequelDuration = SequelSet.End;
        const string ContractText = "Hôtel des Cimes.\nUn déménagement complet, de nuit.\n\nLe client paie d'avance.\nIl a insisté pour qu'on vous envoie, vous.";
        const float TypeAt = SequelSet.Letter + 0.4f, TypeSpeed = 36f, SignAt = TypeAt + 3.9f;
        bool _sequel;

        void PlaySequel(float t, float start)
        {
            var set = SequelSet.Get();
            set.Animate(t);
            Vector3 aim = Vector3.zero;
            float zoom = 1f;
            float step = Mathf.Floor(t * 12f);
            if (t < SequelSet.Station)
            {
                // Le fourgon roule : l'image tremble, une bosse de temps en temps.
                float bump = Mathf.Exp(-Mathf.Repeat(t, 1.35f) * 7f);
                var shake = new Vector3(Mathf.PerlinNoise(step * 0.9f, 1f) - 0.5f + bump * 0.9f, Mathf.PerlinNoise(2f, step * 0.9f) - 0.5f, (Mathf.PerlinNoise(step * 0.4f, 7f) - 0.5f) * 1.4f);
                _cam.transform.SetPositionAndRotation(set.insideCam.position, set.insideCam.rotation * Quaternion.Euler(shake * 0.8f));
                _cam.fieldOfView = 60f;
                if (t >= SequelSet.ZoomAt) { zoom = t < SequelSet.ZoomAt + 0.2f ? 1.5f : 2.6f; aim = set.PrisonerFace; }
            }
            else if (t < SequelSet.Road)
            {
                _cam.transform.SetPositionAndRotation(set.stationCam.position, set.stationCam.rotation);
                _cam.fieldOfView = 50f;
                if (t >= SequelSet.Talk) { zoom = 1.35f; aim = set.ComedianFace + Vector3.up * 0.1f + set.stationCam.right * 0.12f; }
                else if (t >= SequelSet.Face) { zoom = 2.3f; aim = set.ComedianFace; }
            }
            else
            {
                // Panoramique lent : la caméra balaie la route et le trouve.
                float pan = Mathf.Max(0f, SequelSet.Turn - 0.5f - t) * 2.2f;
                _cam.transform.SetPositionAndRotation(set.outsideCam.position, Quaternion.Euler(0f, pan, 0f) * set.outsideCam.rotation);
                _cam.fieldOfView = 44f;
                if (t >= SequelSet.Turn + 0.35f) { zoom = 2.2f; aim = set.WalkerChest; }
            }

            if (Time.unscaledTime >= _nextFrame && t >= SequelSet.SignalAt - 0.3f && t < SequelSet.SnowAt)
            {
                _nextFrame = Time.unscaledTime + 1f / 12f; // saccadé, comme une vraie caméra de surveillance
                _cam.Render();
            }

            // L'image : neige au début et à la fin, décrochages entre deux caméras.
            float glitch = 0f, snow = 0f;
            if (t < SequelSet.SignalAt) snow = t < 0.6f || (t > 0.72f && t < 0.86f) ? 0.95f : 0.25f;
            if (t < SequelSet.SignalAt + 0.25f) glitch = 1f;
            foreach (var cut in new[] { SequelSet.Station, SequelSet.Road }) if (t > cut - 0.3f && t < cut + 0.2f) glitch = 1f;
            if (t > SequelSet.ZoomAt && t < SequelSet.ZoomAt + 0.2f || t > SequelSet.SnapAt && t < SequelSet.SnapAt + 0.12f) glitch = 0.7f;
            if (t >= SequelSet.SnowAt) snow = 0.95f;
            if (_rt != null) _rt.filterMode = zoom > 1f ? FilterMode.Point : FilterMode.Bilinear; // zoom numérique : on voit les pixels
            foreach (var m in new[] { _monitorMat, _overlayMat })
            {
                if (m == null) continue;
                m.SetTexture("_MainTex", _rt);
                m.SetFloat("_Glitch", glitch);
                m.SetFloat("_Static", snow);
                SetZoom(m, zoom, aim);
            }
            SequelSound(t, start);
            CloseKey(start);
        }

        void SetZoom(Material m, float zoom, Vector3 aim)
        {
            float size = 1f / zoom;
            Vector2 at = zoom > 1f ? (Vector2)_cam.WorldToViewportPoint(aim) : new Vector2(0.5f, 0.5f);
            m.SetTextureScale("_MainTex", new Vector2(size, size));
            m.SetTextureOffset("_MainTex", new Vector2(Mathf.Clamp(at.x - size / 2f, 0f, 1f - size), Mathf.Clamp(at.y - size / 2f, 0f, 1f - size)));
        }

        void SequelSound(float t, float start)
        {
            _mix.Frame(t, !LocalInRoom || Mathf.Approximately(_dismissed, start));
            _mix.Bed("bande", FilmSounds.Tape, t < SequelSet.SignalAt || (t >= SequelSet.SnowAt && t < SequelSet.Letter) ? 0.55f : t < SequelSet.Letter ? 0.22f : 0.1f);
            _mix.Hit(0.05f, FilmSounds.Play, 0.5f);
            foreach (var at in new[] { 0.55f, 0.86f, SequelSet.ZoomAt, SequelSet.Station - 0.28f, SequelSet.Road - 0.28f, SequelSet.SnowAt }) _mix.Hit(at, FilmSounds.Glitch, 0.35f);

            // Le fourgon : moteur, menottes à chaque bosse, clignotant.
            if (t > 0.6f && t < SequelSet.Station - 0.1f)
            {
                _mix.Bed("fourgon", FilmSounds.VanInside, 0.65f);
                for (float b = 1.35f; b < SequelSet.Station; b += 1.35f) _mix.Hit(b, ProceduralAudio.KeyJingle, 0.12f);
                for (float b = 2f; b < 4.6f; b += 0.4f) _mix.Hit(b, FilmSounds.Key, 0.06f);
                _mix.Hit(5.95f, FilmSounds.Stretch, 0.12f);
            }
            // La salle d'interrogatoire : néon, pas de l'agent, chaise, caoutchouc qui s'étire puis claque, respiration.
            if (t >= SequelSet.Station && t < SequelSet.Road - 0.1f)
            {
                _mix.Bed("neon", FilmSounds.Neon, 0.28f);
                for (int i = 0; i < 6; i++) _mix.Hit(SequelSet.Station + 0.35f + i * 0.62f, ProceduralAudio.StoneStep, 0.22f);
                _mix.Hit(SequelSet.Grab - 0.5f, ProceduralAudio.DoorCreak, 0.1f);
                _mix.Hit(SequelSet.Grab + 0.95f, FilmSounds.Stretch, 0.4f);
                _mix.Hit(SequelSet.SnapAt, FilmSounds.Snap, 0.75f);
                _mix.Hit(SequelSet.SnapAt + 0.15f, ProceduralAudio.Gasp, 0.45f);
                _mix.Hit(SequelSet.SnapAt + 0.7f, ProceduralAudio.StoneStep, 0.2f);
                if (t > SequelSet.SnapAt + 0.6f) _mix.Bed("peur", FilmSounds.Panic, t < SequelSet.Talk ? 0.42f : 0.2f);
                _mix.Hit(SequelSet.Talk + 0.05f, ProceduralAudio.Mumble, 0.3f);
            }
            // Le col : le vent, les lettres du néon qui claquent une à une... puis le vent tombe.
            if (t >= SequelSet.Road && t < SequelSet.SnowAt)
            {
                _mix.Bed("vent", FilmSounds.Wind, t < SequelSet.Turn ? 0.7f : 0.04f);
                for (int i = 0; i < SequelSet.LetterCount; i++) _mix.Hit(SequelSet.LetterOn(i), FilmSounds.NeonLetter, 0.16f);
                if (t > SequelSet.Turn + 0.4f) _mix.Bed("grave", FilmSounds.Drone, 0.6f);
            }
            // La lettre : une touche toutes les deux ou trois lettres, le chariot en fin de ligne, la plume.
            if (t >= SequelSet.Letter)
            {
                for (int i = 0; i < ContractText.Length; i++)
                    if (ContractText[i] == '\n') { if (ContractText[i - 1] != '\n') _mix.Hit(TypeAt + i / TypeSpeed, FilmSounds.CarriageReturn, 0.3f); }
                    else if (i % 3 == 0) _mix.Hit(TypeAt + i / TypeSpeed, FilmSounds.Key, 0.28f + i * 7 % 5 * 0.03f);
                _mix.Hit(SignAt, FilmSounds.Pen, 0.35f);
            }
        }

        static string SequelClock(float t)
        {
            float seconds = t < SequelSet.Station ? 1f * 3600f + 12f * 60f + 6f + t
                : t < SequelSet.Road ? 2f * 3600f + 31f * 60f + 40f + (t - SequelSet.Station)
                : 3f * 3600f + 47f * 60f + 20f + (t - SequelSet.Road);
            int h = (int)(seconds / 3600f), mi = (int)(seconds / 60f) % 60, s = (int)seconds % 60;
            return "14/11/2026   " + h.ToString("00") + ":" + mi.ToString("00") + ":" + s.ToString("00");
        }

        void SequelGUI(float t)
        {
            var frame = DrawFrame(out float s);
            if (t >= SequelSet.Letter)
            {
                // Le fax qui sortait du lecteur avec le disque.
                float a = Mathf.Clamp01((t - SequelSet.Letter) / 0.15f) * Mathf.Clamp01((SequelDuration - t) / 0.35f);
                FilmGui.TypedLetter(frame, "DÉMÉNAGEMENTS NOCTURNES · NOUVEAU CONTRAT", ContractText, "E. V.", (t - TypeAt) * TypeSpeed, (t - SignAt) / 0.8f, a);
                return;
            }
            if (t < SequelSet.SnowAt)
                CameraLabels(frame, s, t < SequelSet.SignalAt ? "LECTURE DU DISQUE..." : t < SequelSet.Station - 0.3f ? "CAM 02 · FOURGON · ARRIÈRE"
                    : t < SequelSet.Road - 0.3f ? "COMMISSARIAT · SALLE D'INTERROGATOIRE" : "CAMÉRA DE ROUTE · COL DES CIMES", t >= SequelSet.SignalAt, SequelClock(t), t);
            FilmGui.Subtitle(frame, "L'AGENT", "« Mais... c'est qui, lui ?! »", t, SequelSet.SnapAt + 0.5f, SequelSet.Face + 0.7f, 0.12f);
            FilmGui.Subtitle(frame, "L'HOMME", "« Je suis comédien ! Un monsieur m'a payé pour jouer le fantôme... »", t, SequelSet.Talk, SequelSet.Second, 0.12f);
            FilmGui.Subtitle(frame, "L'HOMME", "« Il a dit que vous comprendriez. »", t, SequelSet.Second, SequelSet.Road - 0.3f, 0.12f);
            CloseHint(s, t);
        }

        // ------------------------------------------------------------------
        // Ce que les trois disques partagent
        // ------------------------------------------------------------------

        /// <summary>L'image du disque, en 16/9 au milieu de l'écran. Les textes se dessinent par-dessus, à la résolution de l'écran.</summary>
        Rect DrawFrame(out float s)
        {
            float sw = Screen.width, sh = Screen.height;
            var old = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), Texture2D.whiteTexture);
            GUI.color = old;
            float w = Mathf.Min(sw, sh * 16f / 9f), h = w * 9f / 16f;
            var frame = new Rect((sw - w) / 2f, (sh - h) / 2f, w, h);
            if (Event.current.type == EventType.Repaint) Graphics.DrawTexture(frame, _rt != null ? _rt : Texture2D.blackTexture, _overlayMat);
            s = h / 1080f;
            return frame;
        }

        void CameraLabels(Rect frame, float s, string label, bool rec, string clock, float t)
        {
            var hud = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(30 * s), fontStyle = FontStyle.Bold };
            var right = new GUIStyle(hud) { alignment = TextAnchor.UpperRight };
            float pad = 46f * s;
            var pale = new Color(0.9f, 0.95f, 0.9f);
            Shadowed(new Rect(frame.x + pad, frame.y + pad, 900f * s, 44f * s), label, hud, pale);
            if (!rec) return;
            if (Mathf.Repeat(t, 1f) < 0.6f) Shadowed(new Rect(frame.xMax - pad - 300f * s, frame.y + pad, 300f * s, 44f * s), "● REC", right, new Color(1f, 0.25f, 0.2f));
            Shadowed(new Rect(frame.x + pad, frame.yMax - pad - 44f * s, 700f * s, 44f * s), clock, hud, pale);
        }

        static void CloseHint(float s, float t)
        {
            if (t < 3f) return;
            var hint = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20 * s), alignment = TextAnchor.LowerRight };
            Shadowed(new Rect(0f, 0f, Screen.width - 46f * s, Screen.height - 40f * s), "[Entrée] Fermer", hint, new Color(1f, 1f, 1f, 0.5f * Mathf.Clamp01(t - 3f)));
        }

        void CloseKey(float start)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && LocalInRoom && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                _dismissed = start;
        }
    }
}
