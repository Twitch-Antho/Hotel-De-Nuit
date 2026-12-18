using System.Collections.Generic;
using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Voiture de 1957 garée au parking (Level 6). Sa boîte à gants et son coffre sont des LootContainer
    /// (car = cette voiture). Le coffre est fermé : la clé est peut-être au tableau du gardien, sinon il faut un pied de biche.
    /// L'alarme (phares qui clignotent, klaxon) reste disponible mais n'est plus déclenchée. Un Passager est peut-être assis dedans.
    /// </summary>
    public class ParkedCar : MonoBehaviour
    {
        [Tooltip("Numéro de la voiture (ordre dans LevelLayout.cars).")]
        public int index;
        public string plate = "57-HN-01";
        [Tooltip("La clé de cette voiture est accrochée au tableau du gardien.")]
        public bool keyOnBoard;
        [Tooltip("Où s'assoit le Passager (siège conducteur).")]
        public Transform seat;
        [Tooltip("Où il se tient en sortant (à côté de la portière).")]
        public Transform exitPoint;
        [Tooltip("Portière conducteur (pivot) : s'ouvre quand le Passager sort.")]
        public Transform driverDoor;
        public Renderer[] headlights;
        public Light[] headlightBeams;
        public AudioSource horn;

        public static readonly List<ParkedCar> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        public static ParkedCar Get(int index)
        {
            foreach (var c in All) if (c != null && c.index == index) return c;
            return null;
        }

        /// <summary>L'équipe a pris la clé de cette voiture au tableau.</summary>
        public bool HasKey
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && (gm.CarKeysTaken.Value & (1UL << index)) != 0;
            }
        }

        float _alarmUntil = -1f, _doorOpenUntil = -1f, _door;
        Quaternion _doorClosed;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (driverDoor != null) _doorClosed = driverDoor.localRotation;
        }

        /// <summary>Alarme (tous les clients) : klaxon et phares pendant quelques secondes.</summary>
        public void PlayAlarm(float duration = 7f) => _alarmUntil = Time.time + duration;

        /// <summary>La portière s'ouvre (le Passager sort ou rentre).</summary>
        public void OpenDoorFor(float seconds) => _doorOpenUntil = Time.time + seconds;

        void Update()
        {
            bool alarm = Time.time < _alarmUntil;
            bool flash = alarm && Mathf.Repeat(Time.time, 0.7f) < 0.35f;
            // Une seule sirène en boucle (avant, une nouvelle copie partait toutes les 0,7 s et elles s'empilaient : beaucoup trop fort).
            if (horn != null)
            {
                if (alarm && !horn.isPlaying)
                {
                    horn.clip = ProceduralAudio.Siren();
                    horn.loop = true;
                    horn.pitch = 0.82f;
                    horn.volume = 0.3f;
                    horn.Play();
                }
                else if (!alarm && horn.isPlaying) horn.Stop();
            }
            if (headlightBeams != null)
                foreach (var l in headlightBeams) if (l != null) l.enabled = flash;
            if (headlights != null)
            {
                _block ??= new MaterialPropertyBlock();
                var color = flash ? new Color(1f, 0.95f, 0.75f) * 4f : Color.black;
                foreach (var r in headlights)
                {
                    if (r == null) continue;
                    _block.SetColor("_EmissionColor", color);
                    r.SetPropertyBlock(_block);
                }
            }
            if (driverDoor != null)
            {
                _door = Mathf.MoveTowards(_door, Time.time < _doorOpenUntil ? 1f : 0f, Time.deltaTime * 2.2f);
                driverDoor.localRotation = _doorClosed * Quaternion.Euler(0f, -65f * Mathf.SmoothStep(0f, 1f, _door), 0f);
            }
        }
    }
}
