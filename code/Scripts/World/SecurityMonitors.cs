using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Murs d'écrans de la salle de sécurité (Level 4) : chaque écran affiche en direct ce que filme une caméra
    /// du couloir (image basse définition, un peu verdâtre). Pour ne rien coûter ailleurs, les images ne sont
    /// calculées que si le joueur local est près de la salle, une caméra par image. Générateur coupé : « PAS DE SIGNAL ».
    /// </summary>
    public class SecurityMonitors : MonoBehaviour
    {
        [Tooltip("Caméras de rendu (désactivées : on les déclenche à la main), une par écran.")]
        public Camera[] feeds;
        public Renderer[] screens;
        [Tooltip("Distance à laquelle le joueur local voit les images bouger.")]
        public float activeDistance = 14f;
        public int width = 256, height = 144;

        RenderTexture[] _targets;
        MaterialPropertyBlock _block;
        int _next;
        bool _signalShown = true;

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            int count = Mathf.Min(feeds?.Length ?? 0, screens?.Length ?? 0);
            _targets = new RenderTexture[count];
            for (int i = 0; i < count; i++)
            {
                _targets[i] = new RenderTexture(width, height, 16) { name = "Caméra " + (i + 1) };
                feeds[i].targetTexture = _targets[i];
                feeds[i].enabled = false;
                SetScreen(i, true);
            }
        }

        void OnDestroy()
        {
            if (_targets == null) return;
            foreach (var t in _targets) if (t != null) t.Release();
        }

        void SetScreen(int i, bool signal)
        {
            if (screens[i] == null) return;
            _block.Clear();
            if (signal)
            {
                _block.SetTexture("_BaseMap", _targets[i]);
                _block.SetTexture("_EmissionMap", _targets[i]);
                _block.SetColor("_BaseColor", new Color(0.75f, 0.95f, 0.8f));
                _block.SetColor("_EmissionColor", new Color(0.8f, 1f, 0.85f) * 1.4f);
            }
            else
            {
                _block.SetTexture("_BaseMap", Texture2D.blackTexture);
                _block.SetTexture("_EmissionMap", Texture2D.blackTexture);
                _block.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.03f));
                _block.SetColor("_EmissionColor", Color.black);
            }
            screens[i].SetPropertyBlock(_block);
        }

        void LateUpdate()
        {
            if (_targets == null || _targets.Length == 0) return;
            var gm = GameManager.Instance;
            bool signal = gm == null || gm.CamerasOn.Value;
            if (signal != _signalShown)
            {
                _signalShown = signal;
                for (int i = 0; i < _targets.Length; i++) SetScreen(i, signal);
            }
            if (!signal) return;
            var local = PlayerNetwork.Local;
            if (local == null || (local.transform.position - transform.position).sqrMagnitude > activeDistance * activeDistance) return;
            // Une caméra par image : 4 écrans ≈ 15 images/s chacun, largement assez pour de la vidéosurveillance.
            _next = (_next + 1) % _targets.Length;
            if (feeds[_next] != null) feeds[_next].Render();
        }
    }
}
