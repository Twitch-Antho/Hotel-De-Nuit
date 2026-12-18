using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Level 8, ajouté à chaque joueur au lancement : le mètre-ruban de la Costumière (le joueur enroulé ne bouge
    /// plus ; un coéquipier coupe le ruban à l'épée avec E) et le sac de sable porté à deux mains (lent, pas de
    /// course ni de saut).
    /// </summary>
    public class RibbonBinding : MonoBehaviour, IInteractable
    {
        PlayerNetwork _player;
        GameObject _ribbon, _bag, _reel, _spent, _extinguisher;
        static Material _yellow, _burlap, _tin, _hot, _red;

        void Start()
        {
            _player = GetComponent<PlayerNetwork>();
            if (_yellow == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _yellow = new Material(shader) { color = new Color(0.9f, 0.75f, 0.2f) };
                _burlap = new Material(shader) { color = new Color(0.55f, 0.45f, 0.3f) };
                _tin = new Material(shader) { color = new Color(0.6f, 0.62f, 0.64f) };
                _hot = new Material(shader) { color = new Color(0.45f, 0.28f, 0.15f) };
                _red = new Material(shader) { color = new Color(0.7f, 0.12f, 0.1f) };
            }
            _ribbon = new GameObject("Mètre-ruban");
            _ribbon.transform.SetParent(transform, false);
            for (int i = 0; i < 4; i++)
            {
                var coil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(coil.GetComponent<Collider>());
                coil.transform.SetParent(_ribbon.transform, false);
                coil.transform.localPosition = new Vector3(0f, 0.55f + i * 0.32f, 0f);
                coil.transform.localRotation = Quaternion.Euler(i % 2 == 0 ? 6f : -6f, 0f, i % 2 == 0 ? 4f : -4f);
                coil.transform.localScale = new Vector3(0.62f, 0.025f, 0.62f);
                coil.GetComponent<Renderer>().sharedMaterial = _yellow;
            }
            _ribbon.SetActive(false);
            _bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(_bag.GetComponent<Collider>());
            _bag.name = "Sac de sable";
            _bag.transform.SetParent(transform, false);
            _bag.transform.localPosition = new Vector3(0f, 1.05f, 0.42f);
            _bag.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            _bag.transform.localScale = new Vector3(0.32f, 0.3f, 0.32f);
            _bag.GetComponent<Renderer>().sharedMaterial = _burlap;
            _bag.SetActive(false);
            // Level 9 : bobine neuve, bobine usée (encore chaude), extincteur.
            _reel = Prop(PrimitiveType.Cylinder, "Bobine", new Vector3(0f, 1.05f, 0.4f), new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.02f, 0.38f), _tin);
            _spent = Prop(PrimitiveType.Cylinder, "Bobine usée", new Vector3(0f, 1.05f, 0.4f), new Vector3(90f, 0f, 0f), new Vector3(0.38f, 0.02f, 0.38f), _hot);
            _extinguisher = Prop(PrimitiveType.Capsule, "Extincteur", new Vector3(0.22f, 0.95f, 0.38f), new Vector3(0f, 0f, 0f), new Vector3(0.18f, 0.3f, 0.18f), _red);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (_player == null || gm == null) return;
            bool level = gm.Phase.Value == GamePhase.Exploration;
            bool bound = level && gm.IsBound(_player.OwnerClientId);
            bool carry = level && gm.CarriesBag(_player.OwnerClientId);
            ulong id = _player.OwnerClientId;
            bool seated = level && gm.IsSeatedByAudience(id);
            Show(_reel, level && gm.CarriesReel(id));
            Show(_spent, level && gm.CarriesSpentReel(id));
            Show(_extinguisher, level && gm.HoldsExtinguisher(id));
            if (_ribbon.activeSelf != bound) _ribbon.SetActive(bound);
            if (_bag.activeSelf != carry) _bag.SetActive(carry);
            if (!_player.IsOwner || _player.Controller == null) return;
            _player.Controller.rooted = bound || seated;
            _player.Controller.carryMultiplier = carry ? 0.55f : 1f;
        }

        GameObject Prop(PrimitiveType type, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.SetActive(false);
            return go;
        }

        static void Show(GameObject go, bool on) { if (go != null && go.activeSelf != on) go.SetActive(on); }

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm != null && _player != null && player != _player && gm.IsSeatedByAudience(_player.OwnerClientId))
                return $"Relever {_player.DisplayName} de son fauteuil";
            if (gm == null || _player == null || player == _player || !gm.IsBound(_player.OwnerClientId)) return null;
            return player.Inventory != null && player.Inventory.SelectedItem == ItemType.Epee
                ? $"Couper le ruban de {_player.DisplayName}"
                : $"{_player.DisplayName} est ligoté : il faut une épée en main";
        }

        public void Interact(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            if (gm.IsSeatedByAudience(_player.OwnerClientId)) gm.RaiseSeatedRpc(_player.OwnerClientId);
            else gm.CutRibbonRpc(_player.OwnerClientId);
        }
    }
}
