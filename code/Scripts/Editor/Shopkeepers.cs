using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Boutique : deux vendeurs derrière le comptoir, construits avec le même corps articulé que les clients du Level 4.
    /// Le concierge (veste bordeaux à boutons dorés, nœud papillon, calot, moustache) et la vendeuse
    /// (tailleur vert sapin, chignon, lunettes, badge doré). Ils respirent, suivent le joueur des yeux et le saluent.
    /// </summary>
    public static partial class Level1Builder
    {
        static void BuildShopkeepers(Transform shop)
        {
            var white = GetMaterial("ChemiseBlanche", new Color(0.95f, 0.95f, 0.93f), 0.3f);
            var shoes = GetMaterial("ChaussuresCirees", new Color(0.04f, 0.04f, 0.04f), 0.85f);
            var trousers = GetMaterial("PantalonNoir", new Color(0.07f, 0.07f, 0.08f), 0.3f);
            var burgundy = GetMaterial("VesteBordeaux", new Color(0.42f, 0.05f, 0.08f), 0.35f);
            var grey = GetMaterial("CheveuxGris", new Color(0.55f, 0.55f, 0.55f), 0.35f);
            var lens = GetMaterial("VerreLunettes", new Color(0.55f, 0.62f, 0.68f), 0.98f);

            // Estrade derrière le comptoir : les vendeurs dominent un peu le comptoir, on les voit jusqu'à la taille.
            Box("Estrade des vendeurs", shop, new Vector3(0f, 0.15f, 9.3f), new Vector3(6.8f, 0.3f, 1.6f), _wood);
            Box("Nez de l'estrade", shop, new Vector3(0f, 0.29f, 8.52f), new Vector3(6.8f, 0.03f, 0.05f), _gold, false);
            // Lumière douce sur leurs visages.
            PointLight(shop, "Lumière des vendeurs", new Vector3(0f, 2.6f, 7.2f), new Color(1f, 0.85f, 0.65f), 2.2f, 5f, false);

            // Le concierge (à gauche quand on regarde le comptoir).
            var concierge = MakeShopkeeper(shop, "Vendeur - le concierge", new Vector3(-1.7f, 0.3f, 9.05f), burgundy, trousers,
                GetMaterial("PeauConcierge", new Color(0.8f, 0.62f, 0.48f), 0.35f), grey, shoes, 0);
            Dress(concierge, white, true);
            var head = concierge.head;
            Visual(PrimitiveType.Cube, "Cheveux (moustache)", head, new Vector3(0f, 0.075f, 0.112f), new Vector3(0.07f, 0.015f, 0.02f), grey);
            Visual(PrimitiveType.Cylinder, "Calot", head, new Vector3(0f, 0.25f, 0f), new Vector3(0.17f, 0.04f, 0.17f), burgundy, new Vector3(-8f, 0f, 0f));
            Visual(PrimitiveType.Cylinder, "Galon du calot", head, new Vector3(0f, 0.225f, 0.003f), new Vector3(0.175f, 0.008f, 0.175f), _gold, new Vector3(-8f, 0f, 0f));

            // La vendeuse (à droite).
            var clerk = MakeShopkeeper(shop, "Vendeur - la vendeuse", new Vector3(1.7f, 0.3f, 9.05f),
                GetMaterial("TailleurVert", new Color(0.08f, 0.22f, 0.16f), 0.35f), trousers,
                GetMaterial("PeauVendeuse", new Color(0.62f, 0.44f, 0.32f), 0.35f),
                GetMaterial("CheveuxNoirs", new Color(0.05f, 0.04f, 0.04f), 0.5f), shoes, 2);
            Dress(clerk, white, false);
            foreach (var x in new[] { -0.042f, 0.042f })
            {
                Visual(PrimitiveType.Cylinder, "Monture", clerk.head, new Vector3(x, 0.135f, 0.112f), new Vector3(0.052f, 0.003f, 0.042f), _gold, new Vector3(90f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Verre de lunettes", clerk.head, new Vector3(x, 0.135f, 0.116f), new Vector3(0.044f, 0.003f, 0.034f), lens, new Vector3(90f, 0f, 0f));
                Visual(PrimitiveType.Sphere, "Boucle d'oreille", clerk.head, new Vector3(x * 2.4f, 0.07f, 0.01f), Vector3.one * 0.018f, _gold);
            }
            Visual(PrimitiveType.Cube, "Pont des lunettes", clerk.head, new Vector3(0f, 0.14f, 0.118f), new Vector3(0.025f, 0.005f, 0.005f), _gold);
        }

        /// <summary>
        /// Le vendeur du comptoir des améliorations : l'intendant (gilet gris, tablier de cuir, lunettes rondes,
        /// cheveux gris). « root » est le repère du comptoir : le comptoir en z = 0, sa façade vers +z.
        /// </summary>
        static void BuildUpgradeKeeper(Transform root)
        {
            var white = GetMaterial("ChemiseBlanche", new Color(0.95f, 0.95f, 0.93f), 0.3f);
            var shoes = GetMaterial("ChaussuresCirees", new Color(0.04f, 0.04f, 0.04f), 0.85f);
            var trousers = GetMaterial("PantalonNoir", new Color(0.07f, 0.07f, 0.08f), 0.3f);
            var grey = GetMaterial("CheveuxGris", new Color(0.55f, 0.55f, 0.55f), 0.35f);
            var lens = GetMaterial("VerreLunettes", new Color(0.55f, 0.62f, 0.68f), 0.98f);
            var vest = GetMaterial("GiletIntendant", new Color(0.24f, 0.25f, 0.27f), 0.3f);
            var leather = GetMaterial("TablierCuir", new Color(0.3f, 0.18f, 0.09f), 0.35f);

            Box("Estrade de l'intendant", root, new Vector3(0f, 0.15f, -1.05f), new Vector3(3.2f, 0.3f, 1.3f), _wood);
            PointLight(root, "Lumière de l'intendant", new Vector3(0f, 2.6f, 0.4f), new Color(1f, 0.85f, 0.65f), 1.6f, 4.5f, false);

            var keeper = MakeShopkeeper(root, "Vendeur - l'intendant", new Vector3(0f, 0.3f, -0.95f), vest, trousers,
                GetMaterial("PeauIntendant", new Color(0.74f, 0.56f, 0.44f), 0.35f), grey, shoes, 1, 0f);
            Dress(keeper, white, true);
            Visual(PrimitiveType.Cube, "Tablier de cuir", keeper.torso, new Vector3(0f, 0.05f, 0.125f), new Vector3(0.26f, 0.3f, 0.012f), leather);
            foreach (var x in new[] { -0.042f, 0.042f })
            {
                Visual(PrimitiveType.Cylinder, "Monture", keeper.head, new Vector3(x, 0.135f, 0.112f), new Vector3(0.05f, 0.003f, 0.05f), _gold, new Vector3(90f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Verre de lunettes", keeper.head, new Vector3(x, 0.135f, 0.116f), new Vector3(0.042f, 0.003f, 0.042f), lens, new Vector3(90f, 0f, 0f));
            }
            Visual(PrimitiveType.Cube, "Pont des lunettes", keeper.head, new Vector3(0f, 0.14f, 0.118f), new Vector3(0.025f, 0.005f, 0.005f), _gold);
        }

        /// <summary>Un vendeur : corps articulé, face à la salle (vers -z), animé par le script Shopkeeper.</summary>
        static HumanRig MakeShopkeeper(Transform shop, string name, Vector3 position, Material jacket, Material trousers, Material skin, Material hair, Material shoes, int hairstyle, float facing = 180f)
        {
            var root = Pivot(shop, name, position, facing);
            var rig = Level4Builder.BuildFigure(root, jacket, trousers, skin, hair, shoes);
            // Une seule coiffure ; pas de nœud de peignoir.
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if ((r.name.StartsWith("Cheveux - Coiffure") && !r.name.EndsWith(hairstyle.ToString())) || r.name == "Haut (nœud)")
                    Object.DestroyImmediate(r.gameObject);
            }
            root.gameObject.AddComponent<Shopkeeper>().rig = rig;
            return rig;
        }

        /// <summary>Plastron blanc, boutons dorés, nœud papillon (homme) ou foulard (femme), badge doré.</summary>
        static void Dress(HumanRig rig, Material white, bool bowTie)
        {
            var torso = rig.torso;
            Visual(PrimitiveType.Cube, "Plastron", torso, new Vector3(0f, 0.33f, 0.11f), new Vector3(0.09f, 0.22f, 0.02f), white);
            for (int i = 0; i < 3; i++)
                Visual(PrimitiveType.Sphere, "Bouton doré", torso, new Vector3(0.05f, 0.08f + i * 0.08f, 0.122f), Vector3.one * 0.022f, _gold);
            if (bowTie)
            {
                foreach (var x in new[] { -0.025f, 0.025f })
                    Visual(PrimitiveType.Cube, "Nœud papillon", torso, new Vector3(x, 0.45f, 0.122f), new Vector3(0.04f, 0.03f, 0.015f), _black, new Vector3(0f, 0f, x > 0f ? 20f : -20f));
            }
            else
                Visual(PrimitiveType.Cube, "Foulard", torso, new Vector3(0f, 0.44f, 0.12f), new Vector3(0.07f, 0.07f, 0.02f), _gold, new Vector3(0f, 0f, 45f));
            Visual(PrimitiveType.Cube, "Badge", torso, new Vector3(-0.11f, 0.33f, 0.115f), new Vector3(0.06f, 0.02f, 0.006f), _gold);
        }
    }
}
