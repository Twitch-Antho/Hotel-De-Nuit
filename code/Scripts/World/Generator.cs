using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Générateur des caméras (Level 4). Il ronronne et ses voyants brillent ; le couper (E) éteint les caméras
    /// du couloir pour le reste de l'étage... dans un grand bruit, à deux pas de la salle de sécurité.
    /// Les lumières de l'étage, elles, restent allumées.
    /// </summary>
    public class Generator : MonoBehaviour, IInteractable
    {
        public AudioSource hum;
        public Renderer[] statusLights;
        public Transform lever;
        public Vector3 leverOffEuler = new(70f, 0f, 0f);

        Quaternion _leverOn;
        bool _wasOn = true;
        float _clankTimer;
        MaterialPropertyBlock _block;

        void Awake()
        {
            if (lever != null) _leverOn = lever.localRotation;
            if (hum != null)
            {
                hum.clip = ProceduralAudio.GeneratorHum();
                hum.loop = true;
                hum.Play();
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            bool on = gm == null || gm.CamerasOn.Value;
            if (on != _wasOn && !on && hum != null) hum.PlayOneShot(ProceduralAudio.Clang(), 1f);
            _wasOn = on;
            if (hum != null) hum.volume = Mathf.MoveTowards(hum.volume, on ? 0.55f : 0f, Time.deltaTime * 0.6f);
            if (lever != null) lever.localRotation = Quaternion.Slerp(lever.localRotation, on ? _leverOn : _leverOn * Quaternion.Euler(leverOffEuler), Time.deltaTime * 8f);
            // Un garde le répare : voyants orange qui clignotent, coups de clé réguliers.
            bool repairing = false;
            if (!on)
                foreach (var g in Monsters.GuardMonster.All)
                    if (g != null && g.State.Value == Monsters.GuardState.Reparation && (g.transform.position - transform.position).sqrMagnitude < 9f) { repairing = true; break; }
            if (repairing && hum != null)
            {
                _clankTimer -= Time.deltaTime;
                if (_clankTimer <= 0f)
                {
                    _clankTimer = Random.Range(1.2f, 2.4f);
                    hum.PlayOneShot(ProceduralAudio.Clang(), 0.35f);
                }
            }
            if (statusLights == null) return;
            _block ??= new MaterialPropertyBlock();
            var color = on ? (Mathf.Repeat(Time.time, 1.2f) < 0.6f ? new Color(0.2f, 1f, 0.3f) : new Color(0.1f, 0.5f, 0.15f))
                : repairing ? (Mathf.Repeat(Time.time, 0.5f) < 0.25f ? new Color(1f, 0.55f, 0.05f) : new Color(0.3f, 0.12f, 0.01f))
                : new Color(0.15f, 0.02f, 0.02f);
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_EmissionColor", color * (on || repairing ? 3f : 0.3f));
            foreach (var r in statusLights) if (r != null) r.SetPropertyBlock(_block);
        }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return null;
            return gm.CamerasOn.Value ? "Couper le générateur" : "Générateur arrêté";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm != null && gm.CamerasOn.Value) gm.CutGeneratorRpc();
        }
    }
}
