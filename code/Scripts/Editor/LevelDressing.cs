using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Habillage commun des Levels 6 à 8 (09/12) : toiles d'araignée du pack dans les coins, et petits objets posés
        /// au sol, sans collider (feuilles, chutes de tissu, taches), pour que les pièces aient l'air habitées puis abandonnées.
        /// Tout est déterministe (graine) : une reconstruction donne le même résultat.
        /// </summary>
        static class Dressing
        {
            static int _web;

            /// <summary>Une toile dans chacun des quatre coins du plafond d'une pièce rectangulaire (coordonnées locales).</summary>
            internal static void CornerWebs(Transform parent, float x0, float x1, float z0, float z1, float ceilingY, float width = 0.7f, int skip = -1)
            {
                var corners = new[]
                {
                    (new Vector3(x0, ceilingY, z0), 45f), (new Vector3(x1, ceilingY, z0), -45f),
                    (new Vector3(x0, ceilingY, z1), 135f), (new Vector3(x1, ceilingY, z1), -135f),
                };
                for (int i = 0; i < 4; i++)
                {
                    if (i == skip) continue;
                    PackCobweb(parent, corners[i].Item1, corners[i].Item2, width * (0.8f + (_web % 3) * 0.15f), _web++);
                }
            }

            /// <summary>Toile accrochée au haut d'un pilier ou d'un poteau.</summary>
            internal static void PillarWeb(Transform parent, Vector3 top, float yaw, float width = 0.6f) =>
                PackCobwebFree(parent, top, new Vector3(0f, yaw, 0f), width, _web++);

            /// <summary>
            /// Objets plats éparpillés au sol dans un rectangle : « count » éléments tirés de « mats », de taille « size »
            /// (largeur, épaisseur, longueur), orientés au hasard. Pour les feuilles, chutes de tissu, taches d'huile.
            /// </summary>
            internal static void Scatter(Transform parent, string name, float x0, float x1, float z0, float z1, float y,
                int count, Vector3 size, Material[] mats, int seed, PrimitiveType type = PrimitiveType.Cube)
            {
                var rng = new System.Random(seed);
                for (int i = 0; i < count; i++)
                {
                    float x = Mathf.Lerp(x0, x1, (float)rng.NextDouble());
                    float z = Mathf.Lerp(z0, z1, (float)rng.NextDouble());
                    float s = 0.7f + (float)rng.NextDouble() * 0.6f;
                    var scale = new Vector3(size.x * s, size.y, size.z * s);
                    Box(name, parent, new Vector3(x, y + size.y / 2f + 0.0004f * (i % 8), z), scale, mats[rng.Next(mats.Length)], false,
                        new Vector3(0f, (float)rng.NextDouble() * 360f, 0f), type);
                }
            }

            /// <summary>Pile de cartons d'archives (le carton du dessus un peu de travers), avec collider.</summary>
            internal static void BoxStack(Transform parent, Vector3 at, float yaw, int count, Material carton, Material label)
            {
                var r = Pivot(parent, "Cartons", at, yaw);
                for (int i = 0; i < count; i++)
                {
                    var b = Box("Carton", r, new Vector3((i % 2) * 0.05f, 0.16f + i * 0.32f, 0f), new Vector3(0.5f, 0.32f, 0.38f), carton, i == 0,
                        new Vector3(0f, i == count - 1 ? 9f : (i % 2) * 3f, 0f));
                    Box("Étiquette", b.transform, new Vector3(0f, 0.1f, 0.505f), new Vector3(0.4f, 0.3f, 0.02f), label, false);
                }
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, count * 0.16f, 0f);
                col.size = new Vector3(0.55f, count * 0.32f, 0.42f);
            }

            /// <summary>Pile de pneus (parking).</summary>
            internal static void TireStack(Transform parent, Vector3 at, int count, Material tire)
            {
                var r = Pivot(parent, "Pneus", at, 0f);
                for (int i = 0; i < count; i++)
                    Box("Pneu", r, new Vector3((i % 2) * 0.04f, 0.11f + i * 0.22f, 0f), new Vector3(0.65f, 0.11f, 0.65f), tire, false, null, PrimitiveType.Cylinder);
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, count * 0.11f, 0f);
                col.size = new Vector3(0.65f, count * 0.22f, 0.65f);
            }
        }
    }
}
