using System.Collections.Generic;
using UnityEngine;

namespace HotelDeNuit.World
{
    /// <summary>
    /// Allume / éteint la partie lumineuse d'une lampe : les matériaux dont le nom commence par « Ampoule »
    /// sont remplacés par une copie sans émission. Le reste du modèle (abat-jour, monture) reste visible.
    /// </summary>
    public static class LampGlow
    {
        static readonly Dictionary<Material, Material> OffCopies = new();
        static readonly Dictionary<Renderer, Material[]> OnMaterials = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            OffCopies.Clear();
            OnMaterials.Clear();
        }

        public static bool IsBulb(Renderer r)
        {
            foreach (var m in r.sharedMaterials)
                if (m != null && m.name.StartsWith("Ampoule")) return true;
            return false;
        }

        public static void SetLit(Renderer r, bool lit)
        {
            if (r == null) return;
            if (!OnMaterials.TryGetValue(r, out var on))
            {
                on = r.sharedMaterials;
                OnMaterials[r] = on;
            }
            if (lit)
            {
                r.sharedMaterials = on;
                return;
            }
            var off = new Material[on.Length];
            for (int i = 0; i < on.Length; i++) off[i] = Off(on[i]);
            r.sharedMaterials = off;
        }

        static Material Off(Material m)
        {
            if (m == null || !m.name.StartsWith("Ampoule")) return m;
            if (OffCopies.TryGetValue(m, out var copy)) return copy;
            copy = new Material(m) { name = "Éteinte " + m.name };
            copy.DisableKeyword("_EMISSION");
            copy.SetColor("_EmissionColor", Color.black);
            copy.SetColor("_BaseColor", m.GetColor("_BaseColor") * 0.35f);
            OffCopies[m] = copy;
            return copy;
        }
    }
}
