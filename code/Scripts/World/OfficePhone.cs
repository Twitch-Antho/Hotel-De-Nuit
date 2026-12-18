using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Un téléphone noir de 1957 (Level 7), un par pièce. Quand il sonne, le combiné tressaute sur sa fourche
    /// et un petit voyant s'allume. E : décrocher (il se tait, mais la Standardiste entend ta respiration).
    /// Sa prise murale (« socket ») est l'endroit d'où elle sort du mur.
    /// </summary>
    public class OfficePhone : MonoBehaviour, IInteractable
    {
        public int index;
        public string roomName;
        [Tooltip("Le combiné (il tressaute quand ça sonne).")]
        public Transform handset;
        [Tooltip("Prise téléphonique murale : la Standardiste sort du mur ici.")]
        public Transform socket;
        public Renderer lamp;
        public Light lampLight;
        public AudioSource audioSource;
        [Tooltip("Le cordon débranché qui pend (ligne coupée au standard).")]
        public GameObject cutCord;

        Vector3 _handsetRest;
        int _lastRings = -1;
        bool _wasRinging;
        float _shake;
        MaterialPropertyBlock _block;

        static readonly System.Collections.Generic.List<OfficePhone> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        public static OfficePhone Get(int i)
        {
            foreach (var p in All) if (p != null && p.index == i && p.gameObject.activeInHierarchy) return p;
            return null;
        }

        void Awake()
        {
            if (handset != null) _handsetRest = handset.localPosition;
        }

        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);

        bool Ringing
        {
            get
            {
                var gm = GameManager.Instance;
                return gm != null && gm.Phase.Value == GamePhase.Exploration && gm.RingingPhone.Value == index;
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool ringing = Ringing;
            if (ringing)
            {
                int rings = gm.Rings.Value;
                if (rings != _lastRings)
                {
                    _lastRings = rings;
                    if (rings > 0)
                    {
                        _shake = 1.4f;
                        if (audioSource != null) audioSource.PlayOneShot(DirectionSounds.Ring(), 0.9f);
                    }
                }
            }
            else
            {
                if (_wasRinging && audioSource != null) audioSource.Stop();
                _lastRings = -1;
            }
            _wasRinging = ringing;

            // Le combiné tressaute sur sa fourche pendant la sonnerie.
            _shake = Mathf.Max(0f, _shake - Time.deltaTime);
            if (handset != null)
                handset.localPosition = _handsetRest + (_shake > 0f ? new Vector3(0f, Mathf.Abs(Mathf.Sin(Time.time * 70f)) * 0.008f, 0f) : Vector3.zero);

            bool cut = gm != null && gm.LineCut(index);
            if (cutCord != null && cutCord.activeSelf != cut) cutCord.SetActive(cut);

            if (lamp != null)
            {
                bool on = ringing && _shake > 0f;
                _block ??= new MaterialPropertyBlock();
                var c = new Color(1f, 0.45f, 0.1f);
                _block.SetColor("_BaseColor", on ? c : new Color(0.2f, 0.1f, 0.05f));
                _block.SetColor("_EmissionColor", on ? c * 3f : Color.black);
                lamp.SetPropertyBlock(_block);
            }
            if (lampLight != null) lampLight.enabled = ringing && _shake > 0f;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            if (Ringing) return gm.AllRegisterPages || gm.DirectorDoorOpen.Value ? "Décrocher (elle entendra ta respiration)" : "Décrocher : une voix donne un chiffre du code... mais elle saura où tu es";
            return gm.LineCut(index) ? "Téléphone muet : ligne débranchée au standard" : null;
        }

        public void Interact(PlayerNetwork player)
        {
            if (!Ringing) return;
            if (audioSource != null)
            {
                audioSource.Stop();
                audioSource.PlayOneShot(DirectionSounds.Pickup(), 0.8f);
                audioSource.PlayOneShot(DirectionSounds.Breath(), 0.45f);
            }
            GameManager.Instance.AnswerPhoneRpc(index);
        }
    }
}
