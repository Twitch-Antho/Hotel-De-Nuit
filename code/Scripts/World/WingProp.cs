using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    public enum WingUse : byte { Corde, Fouille, Crochet, BoutDeCarte, Disque }

    /// <summary>Tout ce qu'on utilise avec E dans l'aile cachée du Level 8 (voir GameManager.MineWing).</summary>
    public class WingProp : MonoBehaviour, IInteractable
    {
        public WingUse use;
        public int index;
        [Tooltip("Fouille : cette cachette est dans la lingerie (une seule lampe s'y trouve).")]
        public bool laundry;
        public string prompt;
        [Tooltip("Le tiroir (ou le linge) qui bouge quand c'est fouillé.")]
        public Transform moving;
        public Vector3 openOffset, openEuler;
        [Tooltip("Où se trouve la lampe (fouille) ou où elle pend (crochet).")]
        public Transform lampPoint;
        [Tooltip("Ce qui disparaît quand on l'a pris (bout de carte, disque).")]
        public GameObject visual;

        Vector3 _closed;
        Quaternion _closedRot;
        float _open;
        bool _wasOpen;
        Collider _collider;

        void Awake()
        {
            _collider = GetComponent<Collider>();
            if (moving == null) return;
            _closed = moving.localPosition;
            _closedRot = moving.localRotation;
        }

        bool Done(GameManager gm) => use switch
        {
            WingUse.Corde => gm.WingOpen.Value,
            WingUse.Fouille => (gm.WingSearched.Value & (1 << index)) != 0,
            WingUse.BoutDeCarte => gm.CabinetPieceTaken.Value,
            WingUse.Disque => gm.MineDiskTaken.Value,
            _ => false,
        };

        void Update()
        {
            var gm = GameManager.Instance;
            bool done = gm != null && gm.Phase.Value == GamePhase.Exploration && Done(gm);
            if (visual != null)
            {
                if (visual.activeSelf == done) visual.SetActive(!done);
                if (_collider != null) _collider.enabled = !done;
            }
            if (moving == null) return;
            if (done && !_wasOpen && use == WingUse.Fouille)
                AudioSource.PlayClipAtPoint(laundry ? CostumeSounds.Sandbag() : CostumeSounds.Creak(), transform.position + Vector3.up * 0.6f, laundry ? 0.3f : 0.45f);
            _wasOpen = done;
            _open = Mathf.MoveTowards(_open, done ? 1f : 0f, Time.deltaTime * (use == WingUse.Corde ? 0.45f : 2.2f));
            float s = Mathf.SmoothStep(0f, 1f, _open);
            moving.localPosition = _closed + openOffset * s;
            moving.localRotation = _closedRot * Quaternion.Euler(openEuler * s);
        }

        int LampHere(GameManager gm)
        {
            for (int i = 0; i < 3; i++) if (gm.LampSpot(i) == index && gm.LampState(i) == 1) return i;
            return -1;
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            switch (use)
            {
                case WingUse.Fouille:
                    if (!Done(gm)) return prompt;
                    int lamp = LampHere(gm);
                    return lamp < 0 ? null : $"Prendre la lampe de mineur n° {GameManager.MinerLampNumbers[lamp]}";
                case WingUse.Crochet:
                    if (gm.BookcaseOpen.Value) return null;
                    int there = gm.LampOnHook(index), mine = gm.CarriedLamp(player.OwnerClientId);
                    return there >= 0 ? $"Reprendre la lampe n° {GameManager.MinerLampNumbers[there]}"
                        : mine >= 0 ? $"Accrocher la lampe n° {GameManager.MinerLampNumbers[mine]}" : "Un crochet vide";
                default:
                    return Done(gm) ? null : prompt;
            }
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            switch (use)
            {
                case WingUse.Corde: gm.RaisePaintedDropRpc(); break;
                case WingUse.Fouille: if (Done(gm)) gm.TakeLampRpc(index); else gm.SearchWingSpotRpc(index); break;
                case WingUse.Crochet: gm.UseLampHookRpc(index); break;
                case WingUse.BoutDeCarte: gm.TakeCabinetPieceRpc(); break;
                case WingUse.Disque: gm.TakeMineDiskRpc(); break;
            }
        }
    }
}
