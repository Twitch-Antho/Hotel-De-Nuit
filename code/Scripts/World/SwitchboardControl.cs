using HotelDeNuit.Game;
using HotelDeNuit.Player;
using Unity.Netcode;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Le standard téléphonique de la Direction (Level 7).
    /// - Une fiche par ligne : E la débranche (le téléphone de cette pièce ne sonne plus) ou la rebranche.
    /// - La clé d'appel : fait sonner le poste le plus éloigné de l'équipe (la Standardiste y va fouiller 20 s).
    /// Le voyant de chaque ligne s'allume quand son téléphone sonne.
    /// </summary>
    public class SwitchboardControl : MonoBehaviour, IInteractable
    {
        public enum Mode { Ligne, Appel }

        public Mode mode;
        [Tooltip("Ligne = index du téléphone.")]
        public int line;
        [Tooltip("La fiche et son cordon (rentrés quand la ligne est branchée, sortis quand elle est coupée).")]
        public Transform plug;
        public Vector3 pulledOffset = new(0f, 0f, 0.12f);
        public Renderer lamp;
        public AudioSource audioSource;

        Vector3 _plugRest;
        bool _wasCut;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (plug != null) _plugRest = plug.localPosition;
        }

        static float ServerNow => NetworkManager.Singleton != null ? NetworkManager.Singleton.ServerTime.TimeAsFloat : Time.time;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (mode == Mode.Ligne)
            {
                bool cut = gm.LineCut(line);
                if (cut != _wasCut && audioSource != null) audioSource.PlayOneShot(DirectionSounds.Plug(), 0.7f);
                _wasCut = cut;
                if (plug != null) plug.localPosition = Vector3.Lerp(plug.localPosition, _plugRest + (cut ? pulledOffset : Vector3.zero), Time.deltaTime * 12f);
                bool ringing = gm.Phase.Value == GamePhase.Exploration && gm.RingingPhone.Value == line;
                SetLamp(ringing && Mathf.Repeat(Time.time, 0.5f) < 0.3f ? new Color(1f, 0.55f, 0.1f) : (Color?)null);
            }
            else
            {
                bool ready = ServerNow >= gm.SwitchboardReadyAt.Value;
                SetLamp(ready ? new Color(0.3f, 1f, 0.35f) : new Color(1f, 0.2f, 0.1f));
            }
        }

        void SetLamp(Color? on)
        {
            if (lamp == null) return;
            _block ??= new MaterialPropertyBlock();
            _block.SetColor("_BaseColor", on ?? new Color(0.25f, 0.15f, 0.08f));
            _block.SetColor("_EmissionColor", on.HasValue ? on.Value * 2.5f : Color.black);
            lamp.SetPropertyBlock(_block);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            if (mode == Mode.Appel)
            {
                float wait = gm.SwitchboardReadyAt.Value - ServerNow;
                return wait > 0f ? $"Clé d'appel : le standard chauffe encore ({Mathf.CeilToInt(wait)} s)"
                    : "Faire sonner le poste le plus éloigné (attire la Standardiste)";
            }
            var phone = OfficePhone.Get(line);
            string room = phone != null ? phone.roomName : "ligne " + (line + 1);
            return gm.LineCut(line) ? $"Rebrancher la ligne « {room} »" : $"Débrancher la ligne « {room} »";
        }

        public void Interact(PlayerNetwork player)
        {
            if (mode == Mode.Appel)
            {
                if (audioSource != null) audioSource.PlayOneShot(DirectionSounds.Plug(), 0.8f);
                GameManager.Instance.SwitchboardCallRpc();
            }
            else GameManager.Instance.ToggleLineRpc(line);
        }
    }
}
