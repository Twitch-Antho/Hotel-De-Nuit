using HotelDeNuit.Game;
using UnityEngine;

namespace HotelDeNuit.Player
{
    /// <summary>
    /// Carnet de l'équipe de nuit : les monstres de chaque étage, avec photo et description.
    /// Une page s'ouvre quand l'étage est réussi (progression gardée sur ce PC) ; les autres restent sous cadenas.
    /// </summary>
    public static class Bestiary
    {
        public struct Monster
        {
            public string name, photo, text;
            /// <summary>Suite de la page, écrite seulement quand l'équipe l'a compris par elle-même (clé PlayerPrefs).</summary>
            public string more, moreKey;
            public string Text => more != null && PlayerPrefs.GetInt(moreKey, 0) == 1 ? text + " " + more : text;
            public Monster(string name, string photo, string text, string more = null, string moreKey = null)
            { this.name = name; this.photo = photo; this.text = text; this.more = more; this.moreKey = moreKey; }
        }

        public struct Floor
        {
            public string title;
            public Monster a, b, c;
            public bool HasThird => c.name != null;
            public Floor(string title, Monster a, Monster b) { this.title = title; this.a = a; this.b = b; c = default; }
            /// <summary>Trois monstres : le 2e et le 3e se partagent la page de droite.</summary>
            public Floor(string title, Monster a, Monster b, Monster c) { this.title = title; this.a = a; this.b = b; this.c = c; }
        }

        public static readonly Floor[] Floors =
        {
            new("Le hall et les chambres",
                new("La Pianiste Mystérieuse", "Pianiste",
                    "Une mariée abandonnée le soir de ses noces, dans le grand salon de l'hôtel. Depuis, elle joue sans fin " +
                    "la valse qui devait ouvrir le bal. Quand la musique s'arrête net, c'est qu'elle écoute : un seul bruit " +
                    "pendant ces 15 secondes de silence, et elle se lève en hurlant pour chasser celui qui l'a dérangée. " +
                    "Elle ne s'éloigne jamais longtemps de son piano."),
                new("L'Araignée du plafond", "Araignee",
                    "Elle est arrivée après la fermeture. Elle rampe au plafond des couloirs, attirée par la lumière " +
                    "des lampes et par ceux qui restent à découvert. Une armoire suffit pour lui échapper. " +
                    "Elle fait un tour de l'étage, disparaît par le salon du piano... puis revient.")),
            new("Les cuisines et le restaurant",
                new("Le Chef", "Chef",
                    "Aveugle depuis l'incendie des cuisines, il chasse au bruit, couperet à la main. Il commence son " +
                    "service dans le restaurant. Marcher accroupi le trompe ; un objet lancé au loin l'envoie ailleurs."),
                new("Le Maître d'hôtel", "MaitreHotel",
                    "Toujours impeccable, toujours immobile... tant qu'il est dans la lumière ou dans le faisceau d'une " +
                    "lampe. Quand le courant saute, il avance dans le noir. Il faut trouver un fusible et réarmer le tableau.")),
            new("Le 3e étage hanté",
                new("Les Chevaliers de pierre", "Chevalier",
                    "Dix statues gardent l'étage. Trois sont creuses : on peut s'y cacher. Au 4e bout de carte, les sept " +
                    "autres se réveillent. Lentes mais à la vue perçante, elles chassent 30 secondes, regagnent leur socle, " +
                    "puis recommencent une minute plus tard."),
                new("La Femme de Ménage", "FemmeDeMenage",
                    "Elle fait les chambres une à une et jette tout ce qui traîne. Celui qu'elle attrape finit enfermé dans " +
                    "la lingerie... jusqu'à ce qu'elle revienne y déposer le linge, ou qu'un coéquipier trouve la clé " +
                    "dans sa salle de service.")),
            new("L'étage habité",
                new("Les Gardes", "Garde",
                    "Deux gardes sans visage tiennent la salle de sécurité : l'un fait des rondes, l'autre surveille les écrans. " +
                    "Une caméra vous filme, ils viennent voir ; un client hurle, l'alarme sonne et ils vous traquent partout. " +
                    "Ils ne tuent pas : ils assomment, et l'on se réveille à l'ascenseur, les mains vides."),
                new("Les Serveurs", "Serveur",
                    "Immenses, gris, polis. Ils vont et viennent entre les cuisines et les clients attablés, plateau à la main. " +
                    "Ils ne vous regardent même pas. Les vrais dangers, ici, ce sont les clients éveillés qui pourraient crier.")),
            new("Le Jardin d'hiver",
                new("La Fleur-Gueule", "FleurGueule",
                    "Une fleur géante qui dort dans son nid, au fond de la serre. Au moindre bruit, elle plonge et voyage sous la terre " +
                    "(une butte avance au sol), puis surgit là où elle l'a entendu. Son pollen fait tousser, et une toux s'entend : " +
                    "retenez votre souffle (B). Quand l'Arbre de Lune s'éveille, elle devient enragée et traque le plus proche."),
                new("L'Arbre de Lune", "ArbreDeLune",
                    "Il dort dans la vasque haute de la fontaine, au centre de la serre. Trois Graines " +
                    "de Lune, cachées dans le jardin, le font jaillir quand on les y plante. Alors tout le " +
                    "jardin se réveille avec lui : 90 secondes pour rejoindre l'ascenseur, tous ensemble.")),
            new("Le parking souterrain",
                new("Les Passagers", "Passagers",
                    "Les onze clients disparus le 13 novembre 1957. Ils attendent toujours dans leurs voitures, la tête sur " +
                    "la poitrine, comme si on allait venir les chercher. Ne laissez pas la lampe sur eux : la tête se relève, " +
                    "puis ils sortent. Dehors, ils sont aveugles et courent au moindre bruit. Fouiller leur voiture les réveille."),
                new("Le Gardien", "Gardien",
                    "Il fait encore sa ronde. Il ne bouge que dans le noir et se fige net dès qu'une lumière le touche. " +
                    "Quand les néons tombent, rallumez-les au disjoncteur du niveau -2. Gardez la lumière sur lui."),
                new("L'Équipier", "Equipier",
                    "Il était déménageur, comme vous. Il imite si bien les voix qu'au talkie, vous ne ferez pas la différence.",
                    "Il imite aussi le reste. Si un coéquipier vous fait signe au bout d'un couloir, demandez-lui d'abord où il est.",
                    World.CrewTruckReveal.SeenKey)),
            new("La Direction",
                new("La Standardiste", "Standardiste",
                    "Elle a passé trente ans à écouter les conversations de l'hôtel. Elle écoute encore. Laisse sonner, et elle " +
                    "viendra voir qui ne répond pas. Décroche, et elle saura où tu respires. Elle sort de n'importe quel mur qui " +
                    "porte une prise : au standard, débranche les lignes, ou fais sonner un poste loin de toi."),
                new("Les fils", "StandardisteFils",
                    "Des dizaines de fils sortent de son dos et rentrent dans les murs. Ceux qu'elle attrape, elle les traîne " +
                    "jusqu'à la cabine du standard. Un coup d'épée dans ses fils la fait reculer et coupe la ligne de la pièce.")),
            new("Les Ateliers",
                new("La Costumière", "Costumiere",
                    "Elle a cousu tous les costumes de la soirée de 1957, et elle n'a jamais fini. Elle prend encore les mesures " +
                    "de ceux qui passent. Méfie-toi des mannequins qui ont des épingles dans la tête : regarde-les avant de passer, " +
                    "et ne reste jamais seul dans la costumerie. Une machine à coudre qui démarre l'attire, le temps de finir la couture."),
                new("Le mètre-ruban", "CostumiereMannequins",
                    "Ceux qu'elle attrape, elle les enroule dans son ruban : ils ne bougent plus. Un coéquipier doit couper le ruban " +
                    "à l'épée. Le fil rouge qui traîne derrière elle trahit sa place parmi les vrais mannequins."),
                new("Le Machiniste", "Machiniste",
                    "Il tirait les cordes des décors, et il n'a jamais quitté les cintres. Un sac de sable à la place de la tête, " +
                    "un crochet de levage à la main, il fait la ronde des trois étages. Fuir par l'escalier ne suffit pas : " +
                    "quand on l'entend grincer dans la cage du monte-charge, c'est qu'il arrive à ton étage. Un coup l'étourdit.")),
            new("Le Balcon",
                new("Les Spectateurs", "Spectateurs",
                    "Ils ont payé leur place pour la Grande Soirée de 1957. Le spectacle n'a jamais commencé, alors ils attendent " +
                    "en regardant le film d'avant-programme, encore et encore. Ne fais pas de bruit pendant la séance : trois « chut », " +
                    "et l'un d'eux se lève pour t'asseoir de force. Si le film s'arrête, les plus proches se lèvent et te cherchent."),
                new("Le Projectionniste", "Projectionniste",
                    "On ne le voit jamais en vrai : seulement dans le reflet de la vitre de la cabine, juste derrière ton épaule. " +
                    "Il ne fait de mal à personne. Mais si la cabine reste vide trop longtemps, il retire la bobine du projecteur.")),
            new("Le Théâtre",
                new("Le Maître de Cérémonie", "MaitreCeremonie",
                    "Il annonce encore la Grande Soirée de 1957 à une salle vide. Sa tête est une lampe de projection : là où " +
                    "son faisceau se pose, il voit. Ne reste pas dans la lumière. On ne le tue pas, mais il trébuche comme " +
                    "tout le monde... Et quand on allume la poursuite, il ne peut pas s'empêcher de venir saluer."),
                new("Sous le masque", "SousLeMasque",
                    "Un fantôme qui laisse des traces de pas, qui confie ses clés à la Diva et qui a un bureau avec un téléphone ? " +
                    "Il faudra l'attraper pour voir qui se cache dessous. Ensuite, laisse faire la police.")),
        };

        const string PrefKey = "HDN_EtagesReussis";

        /// <summary>Nombre d'étages réussis : le meilleur entre ce PC et la partie en cours.</summary>
        public static int CompletedFloors
        {
            get
            {
                int saved = PlayerPrefs.GetInt(PrefKey, 0);
                var gm = GameManager.Instance;
                int current = gm != null ? gm.Level.Value - 1 : 0;
                // Carte complète : l'étage est réussi tout de suite (sans attendre de partir pour le suivant).
                if (gm != null && gm.MapPieces.Value >= gm.MapPiecesRequired) current = gm.Level.Value;
                if (current > saved)
                {
                    PlayerPrefs.SetInt(PrefKey, current);
                    PlayerPrefs.Save();
                    saved = current;
                }
                return Mathf.Clamp(saved, 0, Floors.Length);
            }
        }

        public static Texture2D Photo(string name) => Resources.Load<Texture2D>("Bestiaire/" + name);

        public const string ContractTitle = "CONTRAT DE DÉMOLITION N° 1957-113";

        public const string ContractText =
            "Entre <b>M. Edmond Valcourt</b>, propriétaire de l'<b>Hôtel de Nuit</b>, 13 boulevard des Ombres,\n" +
            "et la <b>Société Ferrand & Fils</b>, entreprise de démolition.\n\n" +
            "<b>Article 1.</b> L'hôtel est fermé au public depuis la nuit du 13 novembre 1957, à la suite de la " +
            "disparition de onze clients et de quatre membres du personnel : le pianiste du salon, le chef des " +
            "cuisines, le maître d'hôtel et la femme de ménage du 3e étage.\n\n" +
            "<b>Article 2.</b> Le bâtiment sera entièrement démoli. Aucune visite n'est autorisée après minuit.\n\n" +
            "<b>Article 3.</b> Les objets de valeur restant dans les étages pourront être récupérés par une équipe de " +
            "nuit avant les travaux. La société décline toute responsabilité en cas d'accident.\n\n" +
            "<b>Article 4.</b> Les plans de chaque étage ont été déchirés et cachés par le personnel. Ils devront être " +
            "reconstitués pour accéder à l'étage suivant.\n\n" +
            "<b>Article 5.</b> Les témoignages (musique de piano la nuit, statues déplacées, linge plié dans les " +
            "chambres vides) ne remettent pas en cause le présent contrat.";

        public const string ContractNote =
            "Les ouvriers ne sont jamais revenus du premier étage.\nLa démolition est reportée. Indéfiniment.\n— E. V.";
    }
}
