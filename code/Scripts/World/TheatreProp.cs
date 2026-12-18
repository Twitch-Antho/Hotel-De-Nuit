using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using UnityEngine;

namespace HotelDeNuit.World
{
    public enum TheatrePropKind : byte { Treuil, Pelote, CrochetJardin, CrochetCour, Corbeille, Bananes, CleDiva, Telephone, Levier, Poursuite }

    /// <summary>
    /// Les objets du piège du Level 10 (voir GameManager.Theatre) : treuil de la cage, pelote et crochets de la ficelle,
    /// corbeille de fruits et place des bananes, clé de la Diva, téléphone d'urgence, levier de la cage, poursuite.
    /// </summary>
    public class TheatreProp : MonoBehaviour, IInteractable
    {
        public TheatrePropKind kind;

        static readonly Dictionary<TheatrePropKind, TheatreProp> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        void OnEnable() => All[kind] = this;
        void OnDisable() { if (All.TryGetValue(kind, out var p) && p == this) All.Remove(kind); }

        Light _glow;

        /// <summary>L'objet de la prochaine étape brille doucement (à l'écran de chaque joueur, selon ce qu'il porte).</summary>
        void Update()
        {
            var gm = GameManager.Instance;
            var me = PlayerNetwork.Local;
            bool next = false;
            if (gm != null && me != null && !me.IsDead && gm.Phase.Value == GamePhase.Exploration)
            {
                var step = gm.TheatreNextStep(me.OwnerClientId);
                next = step.HasValue && step.Value.prop == kind;
            }
            if (!next && _glow == null) return;
            if (_glow == null)
            {
                var go = new GameObject("Lueur de l'étape");
                go.transform.SetParent(transform, false);
                var col = GetComponentInChildren<Collider>();
                go.transform.position = (col != null ? col.bounds.center : transform.position) + Vector3.up * 0.5f;
                _glow = go.AddComponent<Light>();
                _glow.type = LightType.Point;
                _glow.color = new Color(1f, 0.8f, 0.35f);
                _glow.range = 2.5f;
                _glow.shadows = LightShadows.None;
            }
            _glow.enabled = next;
            if (next) _glow.intensity = 1.2f + 0.8f * Mathf.Sin(Time.time * 3f);
        }

        public static TheatreProp Find(TheatrePropKind kind) => All.TryGetValue(kind, out var p) ? p : null;

        public string GetPrompt(PlayerNetwork player)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration || gm.EndingPlaying || player == null || player.IsDead) return null;
            ulong id = player.OwnerClientId;
            switch (kind)
            {
                case TheatrePropKind.Treuil:
                    if (gm.GhostCaptured.Value) return null;
                    if (gm.WinchStart.Value >= 0f) return null;
                    if (gm.CageUp.Value) return "Treuil de la cage (la cage est en haut, accrochée au levier de la régie)";
                    return "Tourner la manivelle : hisser la cage du dompteur dans les cintres (6 s, bruyant)";
                case TheatrePropKind.Pelote:
                    return gm.RopeTied || gm.CarriesRope(id) ? null : "Prendre la pelote de ficelle";
                case TheatrePropKind.CrochetJardin:
                case TheatrePropKind.CrochetCour:
                {
                    int bit = kind == TheatrePropKind.CrochetJardin ? 1 : 2;
                    if ((gm.RopeHooks.Value & bit) != 0) return null;
                    return gm.CarriesRope(id) ? "Attacher la ficelle à ce crochet" : "Crochet de scène (il faudrait une ficelle : la pelote est dans la fosse)";
                }
                case TheatrePropKind.Corbeille:
                    return gm.BananasPlaced.Value || gm.CarriesBananas(id) ? null : "Prendre les bananes de la corbeille de la Diva";
                case TheatrePropKind.Bananes:
                    if (gm.BananasPlaced.Value) return null;
                    return gm.CarriesBananas(id) ? "Jeter les peaux de banane devant le piège" : null;
                case TheatrePropKind.CleDiva:
                    return gm.DivaKeyTaken.Value ? null : "Prendre la clé « Loge de M. Valcourt »";
                case TheatrePropKind.Telephone:
                    if (gm.PoliceCalled.Value) return "Téléphone d'urgence (la police est prévenue)";
                    return gm.CallStart.Value >= 0f ? null : "Appeler la police (12 s, sans s'éloigner du combiné)";
                case TheatrePropKind.Levier:
                    if (gm.GhostCaptured.Value) return null;
                    return gm.CageUp.Value ? "TIRER LE LEVIER : lâcher la cage sur le piège" : "Levier de la cage (la cage n'est pas en haut : treuil, côté cour)";
                case TheatrePropKind.Poursuite:
                    return gm.SpotOn.Value ? "Éteindre la poursuite" : "Allumer la poursuite sur le fond de scène (le Maître y viendra faire son annonce)";
            }
            return null;
        }

        public void Interact(PlayerNetwork player) => GameManager.Instance?.TheatreActionRpc(kind);
    }
}
