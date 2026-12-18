using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Level 8 : le monte-charge à contrepoids du théâtre (l'état est dans le GameManager, chaque client place le
    /// plateau à la bonne hauteur). Le joueur debout sur le plateau monte avec lui ; les barrières des étages se
    /// ferment quand le plateau n'est pas là.
    /// </summary>
    public class CostumeLift : MonoBehaviour
    {
        [Tooltip("Hauteur du plateau à chaque étage (monde).")]
        public float[] floorHeights = { 0f, 4.5f, 9f };
        public Transform platform;
        [Tooltip("Taille du plateau (x, z).")]
        public Vector2 platformSize = new(3.4f, 3.4f);
        [Tooltip("Une barrière par étage : fermée quand le plateau n'y est pas.")]
        public GameObject[] gates;
        [Tooltip("Les sacs posés dans le contrepoids (on en affiche autant que de sacs).")]
        public GameObject[] counterweightBags;
        [Tooltip("Le contrepoids qui descend quand le plateau monte.")]
        public Transform counterweight;
        public AudioSource winch;

        public static CostumeLift Instance { get; private set; }
        float _lastHeight = float.NaN;
        float _counterweightTop;

        void Awake()
        {
            Instance = this;
            if (counterweight != null) _counterweightTop = counterweight.position.y;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Centre du plateau à la hauteur « height ».</summary>
        public Vector3 PlatformPosition(float height) => new(transform.position.x, height, transform.position.z);

        public bool OnPlatform(Vector3 position)
        {
            var gm = GameManager.Instance;
            float h = gm != null ? gm.LiftHeight(this) : floorHeights[0];
            var local = position - transform.position;
            return Mathf.Abs(local.x) < platformSize.x / 2f && Mathf.Abs(local.z) < platformSize.y / 2f && position.y > h - 0.6f && position.y < h + 2.2f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || platform == null) return;
            float h = gm.LiftHeight(this);
            if (float.IsNaN(_lastHeight)) _lastHeight = h;
            float delta = h - _lastHeight;
            // Le joueur local debout sur le plateau suit le mouvement.
            var me = PlayerNetwork.Local;
            if (Mathf.Abs(delta) > 0.0001f && me != null && me.Controller != null)
            {
                var p = me.transform.position;
                var local = p - transform.position;
                if (Mathf.Abs(local.x) < platformSize.x / 2f && Mathf.Abs(local.z) < platformSize.y / 2f && p.y > _lastHeight - 0.4f && p.y < _lastHeight + 1.2f)
                {
                    var cc = me.Controller.GetComponent<CharacterController>();
                    if (cc != null) cc.Move(new Vector3(0f, delta, 0f));
                }
            }
            var pos = platform.position;
            pos.y = h;
            platform.position = pos;
            _lastHeight = h;

            // Barrières : ouvertes seulement à l'étage où le plateau est arrêté.
            bool moving = gm.LiftMoving;
            if (gates != null)
                for (int i = 0; i < gates.Length && i < floorHeights.Length; i++)
                    if (gates[i] != null)
                    {
                        bool open = !moving && Mathf.Abs(h - floorHeights[i]) < 0.05f;
                        if (gates[i].activeSelf == open) gates[i].SetActive(!open);
                    }
            if (counterweightBags != null)
                for (int i = 0; i < counterweightBags.Length; i++)
                    if (counterweightBags[i] != null && counterweightBags[i].activeSelf != i < gm.LiftBags.Value)
                        counterweightBags[i].SetActive(i < gm.LiftBags.Value);
            if (counterweight != null)
            {
                var c = counterweight.position;
                c.y = _counterweightTop - (h - floorHeights[0]);
                counterweight.position = c;
            }
            if (winch != null)
            {
                bool play = moving && gm.Phase.Value == GamePhase.Exploration;
                if (play && !winch.isPlaying) { winch.clip = CostumeSounds.Winch(); winch.loop = true; winch.Play(); }
                else if (!play && winch.isPlaying) winch.Stop();
            }
        }
    }

}
