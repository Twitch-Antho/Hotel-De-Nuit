using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Sirène et gyrophares (Level 4) : en marche pendant l'alarme générale, éteints sinon.
    /// Les gyrophares tournent (lumière rouge qui balaie les murs).
    /// </summary>
    public class AlarmSiren : MonoBehaviour
    {
        public AudioSource siren;
        public Light[] beacons;
        public Transform[] spinners;
        [Tooltip("Ne sonne que pour cet étage (évite de déclencher la sirène d'un autre niveau).")]
        public int level = 4;

        bool _wasOn;

        void Update()
        {
            var gm = GameManager.Instance;
            var layout = LevelLayout.Instance;
            bool on = gm != null && gm.Alarm.Value && layout != null && layout.levelNumber == level;
            if (on != _wasOn)
            {
                _wasOn = on;
                if (siren != null)
                {
                    if (on)
                    {
                        siren.clip = ProceduralAudio.Siren();
                        siren.loop = true;
                        siren.Play();
                    }
                    else siren.Stop();
                }
                if (beacons != null) foreach (var b in beacons) if (b != null) b.enabled = on;
            }
            if (!on || spinners == null) return;
            foreach (var s in spinners) if (s != null) s.Rotate(0f, 240f * Time.deltaTime, 0f, Space.Self);
        }
    }
}
