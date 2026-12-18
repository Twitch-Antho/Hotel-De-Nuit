using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le disque « Sainte-Barbe, 1911 » (cabinet secret du Level 8) : pourquoi Valcourt a vidé l'hôtel.
    /// 1911, des mineurs entrent dans la mine ; l'or brille ; la galerie s'effondre. 1926, même colline, même cadrage :
    /// l'hôtel est à la place de la mine. 1957, Valcourt, de dos, perce un mur : une lueur dorée, il sourit.
    /// Puis la caméra de l'entrée, cette nuit : votre camion. « Il en reste. »
    /// </summary>
    public partial class SecurityFootage
    {
        public const float MineDuration = 41f;
        const float MineHill = 3f, MineSign = 8f, MineGallery = 9.6f, MineCollapse = 17f, MineHotel = 21.8f, MineWall = 27.4f, MineTonight = 35.4f;
        static readonly float[] MineCuts = { MineHill, MineGallery, MineHotel, MineWall, MineTonight };
        static readonly Color BaseTint = new(0.82f, 0.95f, 0.86f), Sepia = new(1f, 0.89f, 0.72f), Amber = new(1f, 0.83f, 0.6f);

        bool _mine;

        /// <summary>L'image normale de la caméra de surveillance (les autres disques).</summary>
        void ResetLook()
        {
            Look(BaseTint, 0f, 0f);
            if (_rt != null) _rt.filterMode = FilterMode.Bilinear;
            foreach (var m in new[] { _monitorMat, _overlayMat })
            {
                if (m == null) continue;
                m.SetTextureScale("_MainTex", Vector2.one);
                m.SetTextureOffset("_MainTex", Vector2.zero);
                m.SetFloat("_Burn", 0f);
            }
        }

        /// <summary>« film » : 0 = caméra de surveillance (bruit, barillet), 1 = vieux film (gros grain, rayures).</summary>
        void Look(Color tint, float color, float film)
        {
            foreach (var m in new[] { _monitorMat, _overlayMat })
            {
                if (m == null) continue;
                m.SetColor("_Tint", tint);
                m.SetFloat("_Color3", color);
                m.SetFloat("_Film", film);
                m.SetFloat("_Noise", film > 0f ? 0.22f : 0.17f);
                m.SetFloat("_Barrel", film > 0f ? 0f : 0.14f);
            }
        }

        void BeginMine()
        {
            _infrared.enabled = false;
            MineSet.Get().Show(true);
            MineSet.Get().SignAt = MineSign;
        }

        void PlayMine(float t, float start)
        {
            var set = MineSet.Get();
            bool tonight = t >= MineTonight;
            _infrared.enabled = tonight;
            // 1911 : ambre, plus chaud ; 1926 et 1957 : sépia ; cette nuit : le vert de la caméra.
            Look(tonight ? BaseTint : t < MineHotel ? Amber : Sepia, tonight ? 0f : 0.42f, tonight ? 0f : 1f);
            if (tonight)
            {
                // Une caméra dans la rue, près du portail : le camion des joueurs, de côté, avec son nom.
                var truck = MovingTruck.Instance != null ? MovingTruck.Instance.transform.position : new Vector3(2.5f, 0f, -32.6f);
                var from = truck + new Vector3(-8.2f, 3.4f, 5.2f);
                _cam.fieldOfView = 46f;
                _cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(truck + new Vector3(0f, 1.7f, -0.9f) - from));
            }
            else
            {
                set.Animate(t, MineHill, MineGallery, MineCollapse, MineHotel, MineWall);
                var at = set.Camera(t, out float fov);
                _cam.fieldOfView = fov;
                _cam.transform.SetPositionAndRotation(at.position, at.rotation);
            }
            MineSound(t, start);

            if (Time.unscaledTime >= _nextFrame && t >= MineHill - 0.4f)
            {
                // 18 images par seconde pour le vieux film, 12 pour la caméra de surveillance. Sans le brouillard des étages.
                _nextFrame = Time.unscaledTime + 1f / (tonight ? 12f : 18f);
                bool fog = RenderSettings.fog;
                RenderSettings.fog = tonight && fog;
                _cam.Render();
                RenderSettings.fog = fog;
            }
            // D'une époque à l'autre, la pellicule brûle ; pour cette nuit, la bande décroche.
            float glitch = t > MineTonight - 0.1f && t < MineTonight + 0.3f ? 1f : 0f, burn = 0f;
            foreach (var cut in MineCuts) if (t > cut - 0.32f && t < cut + 0.22f) burn = t < cut ? (t - cut + 0.32f) / 0.32f : 1f - (t - cut) / 0.22f;
            foreach (var m in new[] { _monitorMat, _overlayMat })
            {
                if (m == null) continue;
                m.SetTexture("_MainTex", _rt);
                m.SetFloat("_Glitch", glitch);
                m.SetFloat("_Burn", burn);
                m.SetFloat("_Static", t < 0.25f ? 0.9f : 0f);
            }
            CloseKey(start);
        }

        /// <summary>Le projecteur tout du long, et une ambiance par époque : la mine, la valse, le mur, la caméra.</summary>
        void MineSound(float t, float start)
        {
            _mix.Frame(t, !LocalInRoom || Mathf.Approximately(_dismissed, start));
            _mix.Hit(0.05f, FilmSounds.Play, 0.5f);
            if (t < MineTonight) _mix.Bed("projecteur", CinemaSounds.ProjectorLoop, t < MineHill ? 0.2f : 0.1f, t < MineHotel ? 0.75f : 1f);
            _mix.Hit(0.5f, FilmSounds.Key, 0.4f);
            _mix.Hit(1.2f, FilmSounds.Key, 0.4f);
            foreach (var cut in MineCuts) if (cut < MineTonight) _mix.Hit(cut - 0.3f, CinemaSounds.Clatter, 0.22f);
            if (t >= MineHill && t < MineGallery)
            {
                _mix.Bed("nuit", FilmSounds.Night, 0.35f);
                for (float s = MineHill + 0.3f; s < MineGallery; s += 0.34f) _mix.Hit(s, ProceduralAudio.StoneStep, 0.08f);
            }
            if (t >= MineSign && t < MineCollapse + 0.4f) _mix.Bed("mine", FilmSounds.MineBed, 0.6f);
            if (t >= MineCollapse && t < MineHotel - 0.2f) _mix.Bed("grondement", FilmSounds.Drone, 0.9f);
            _mix.Hit(MineCollapse - 0.35f, ProceduralAudio.DoorCreak, 0.3f);
            _mix.Hit(MineCollapse, CostumeSounds.Crash, 0.65f);
            _mix.Hit(MineCollapse + 2.5f, CostumeSounds.Crash, 0.4f);
            if (t >= MineHotel && t < MineWall) _mix.Bed("valse", FilmSounds.Waltz, 0.6f);
            if (t >= MineWall && t < MineTonight)
            {
                _mix.Bed("cave", FilmSounds.Night, 0.35f);
                if (t > MineWall + MineSet.Blows[^1]) _mix.Bed("or", FilmSounds.Drone, 0.6f);
                foreach (var hit in MineSet.Blows)
                {
                    _mix.Hit(MineWall + hit, CostumeSounds.Sandbag, 0.6f);
                    _mix.Hit(MineWall + hit + 0.12f, FilmSounds.Bricks, 0.45f);
                }
            }
            _mix.Hit(MineTonight, FilmSounds.Glitch, 0.4f);
            if (t >= MineTonight)
            {
                _mix.Bed("bande", FilmSounds.Tape, 0.3f);
                _mix.Bed("nuit", FilmSounds.Night, 0.35f);
                _mix.Hit(MineTonight + 1.2f, ProceduralAudio.Stinger, 0.25f);
            }
        }

        void MineGUI(float t)
        {
            var frame = DrawFrame(out float s);
            if (t < MineHill) FilmGui.Card(frame, "Sainte-Barbe, 1911", "Ne pas projeter.", Mathf.Clamp01((t - 0.35f) / 0.3f) * Mathf.Clamp01((MineHill - 0.2f - t) / 0.25f), 0.85f);
            else if (t < MineTonight)
            {
                float since = t - (t < MineHotel ? MineHill : t < MineWall ? MineHotel : MineWall);
                var year = new GUIStyle(GUI.skin.label) { font = Player.UiKit.Serif, fontSize = Mathf.RoundToInt(52 * s) };
                Shadowed(new Rect(frame.x + 60f * s, frame.y + 44f * s, 500f * s, 80f * s), t < MineHotel ? "1911" : t < MineWall ? "1926" : "1957", year,
                    new Color(0.94f, 0.91f, 0.84f, Mathf.Clamp01(since / 0.4f) * (0.45f + 0.55f * Mathf.Clamp01(3.5f - since))));
            }
            else
            {
                CameraLabels(frame, s, "CAM 04 · RUE", true, "CETTE NUIT", t);
                FilmGui.Subtitle(frame, "", "Il en reste.", t, MineTonight + 1.2f, MineDuration - 0.2f, 0.14f);
            }
            CloseHint(s, t);
        }
    }
}
