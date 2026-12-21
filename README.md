<div align="center">

<img src="assets/img/facade.jpg" alt="La façade du Minuit Palace, le premier hôtel du jeu" width="100%">

# HÔTEL DE NUIT

**Un jeu d'horreur coopératif, de 1 à 4 joueurs.**<br>
Fouillez un vieil hôtel la nuit, remplissez le chariot… et revenez vivants.

[**Voir le site du jeu**](https://twitch-antho.github.io/Hotel-De-Nuit/) · [Le design du jeu](DESIGN.md) · [Le code source partagé](code-source/) · [**Rejoindre le Discord**](https://discord.com/invite/ad7aMevNMx)

![Unity 6](https://img.shields.io/badge/Unity-6-222?logo=unity) ![Coop 1-4](https://img.shields.io/badge/coop-1%20à%204%20joueurs-8a1c1c) ![Statut](https://img.shields.io/badge/statut-en%20développement-c9a14a)

</div>

---

## Le jeu

Vous êtes des récupérateurs déguisés en déménageurs. Un mystérieux client vous envoie, de nuit, dans un hôtel abandonné depuis des années. Il paie pour tout ce que vous ramenez : chandeliers, montres, tableaux, matériaux… et parfois des objets bien plus étranges.

Mais l'hôtel n'est pas vide. Il faut **fouiller sans bruit**, garder sa **lampe** chargée, se **cacher** quand quelque chose approche, et ramener le **chariot** au point de départ. Plus vous avancez dans les étages, plus les nuits sont longues.

<table>
<tr>
<td width="50%"><img src="assets/img/couloir.jpg" alt="Un couloir de l'hôtel"></td>
<td width="50%"><img src="assets/img/equipe.jpg" alt="L'équipe devant l'hôtel"></td>
</tr>
<tr>
<td><img src="assets/img/boutique.jpg" alt="La boutique"></td>
<td><img src="assets/img/etage4.jpg" alt="Un étage de l'hôtel"></td>
</tr>
</table>

## Ce qu'on y fait

<img src="assets/img/lobby.jpg" alt="Le lobby à l'arrière du camion : 4 sièges et 5 couleurs de combinaison" width="100%">

**Jouez à 4, chacun sa couleur** : avant chaque nuit, l'équipe attend à l'arrière du camion. Chacun choisit la couleur de sa combinaison et règle son micro.

- **Fouiller** les chambres, les coffres et les valises pour trouver du butin.
- **Porter** les objets jusqu'au chariot. Attention, les objets fragiles perdent de la valeur s'ils tombent.
- **Se parler** avec le chat vocal de proximité : vos amis ne vous entendent que de près… et vous n'êtes pas les seuls à écouter.
- **Se cacher** dans les armoires et sous les lits.
- **Acheter** de l'équipement à la boutique entre deux nuits : lampe, talkie-walkie, armes…
- **Reconstituer la carte** de chaque étage pour descendre plus bas.

Les créatures de l'hôtel, elles, sont à découvrir en jeu. 👀

## Dans ce repo

| Dossier | Contenu |
|---|---|
| [`DESIGN.md`](DESIGN.md) | Le document de design : l'idée, la boucle de jeu, les mécaniques (sans spoiler) |
| [`code-source/`](code-source/) | Quelques scripts C# du jeu (Unity), offerts librement sous licence MIT |
| [`index.html`](index.html) + [`assets/`](assets/) | Le site du jeu (GitHub Pages) |
| [`assets/press/`](assets/press/) | Le press kit : logo, 5 captures en 1080p, descriptions courte et longue |

Le jeu complet (niveaux, créatures, histoire) n'est **pas** publié ici, pour garder la surprise.

## Statut

En développement, sortie prévue en 2028 sur Steam.

La [vidéo de lancement](assets/trailer.mp4) (17 s) montre l'équipe qui arrive, les coulisses du développement, et quelques habitants de l'hôtel.<br>
**Trailer complet (1 min) : bientôt.**

Nouveautés récentes :
- un **nouveau menu principal** : la rue sous la pluie, l'enseigne néon qui grésille, ton badge d'employé, et la caméra qui entre dans le camion quand tu lances une partie ;
- une courte cinématique quand le camion arrive devant l'hôtel, puis quand l'équipe en descend ;
- de nouvelles créatures au 3e étage ;
- une option **Pixelisation** (style rétro) dans les réglages Image ;
- un nouvel étage en préparation, avec un but différent des autres ;
- le carnet de l'équipe de nuit, à la boutique, garde une page pour chaque étage.

## Journal de développement

Un résumé par mois, du tout début à aujourd'hui.

### Décembre 2025 : le début

Création du projet Unity. L'idée de départ : une équipe de récupérateurs, un vieil hôtel abandonné, la nuit... et quelque chose qui n'aime pas qu'on touche à ses affaires.

### Octobre 2026 : les fondations

Le cœur du jeu prend forme. Coop de 1 à 4 joueurs en ligne, chat vocal de proximité, bruit qui attire l'attention, fouille des meubles, chariot à ramener au départ, missions et boutique entre deux nuits. Les premiers étages se construisent : le hall et ses couloirs, les cuisines et le restaurant, un étage hanté... avec chacun ses habitants. Arrivent aussi la minicarte, les documents à lire, les cachettes, les caméras de sécurité et un premier menu.

### Novembre 2026 : un étage à part

Un étage pas comme les autres, avec son propre but : le Jardin d'hiver. Le reste du mois sert à peaufiner l'ambiance (lumières, sons) et les étages existants.

### Décembre 2026 : l'hôtel prend forme

Le site du jeu, le document de design et une partie du code ouvrent au public. Le jeu reçoit un nouveau menu sous la pluie, un lobby à l'arrière du camion avec la couleur de chaque joueur, une cinématique d'arrivée, un mode duel pour patienter et une option Pixelisation. L'hôtel s'agrandit jusqu'à son dernier étage : des bureaux plongés dans le noir, des ateliers, un cinéma, un théâtre... tous habités. Fin de mois : de vraies textures, un écran de jeu plus léger, le jeu testé de bout en bout, et un étage habité bien plus inquiétant, avec ses gardes à lanterne, ses clients au sommeil léger et leurs propres sons. Tous les sons du jeu sont aussi passés au banc d'essai : fini les petits clics à chaque pas et les musiques qui claquent en boucle. Une trentaine de nouveaux sons arrivent (course, sauts, statues, sirène, ascenseur...), et une courte vidéo de lancement du projet est en ligne. Les personnages et plusieurs monstres bougent bien mieux, les vidéos à découvrir dans le jeu sont refaites avec du son et des sous-titres plus lisibles, et les parties se sauvegardent enfin toutes seules : on quitte à la boutique, on reprend plus tard avec son argent et ses objets. Les derniers étages ont maintenant eux aussi leurs vrais décors, avec quelques mises en scène à ne pas regarder trop longtemps. Une centaine de nouveaux sons donnent à chaque créature sa propre voix et ses propres pas, et plusieurs préparent désormais leur attaque avant de frapper : à vous de reculer à temps. Pour patienter avant le départ, le mode duel a maintenant sa propre arène, la Rotonde : une ancienne salle de bal ronde, avec un score, un vainqueur et des revanches. Et le trajet en camion jusqu'à l'hôtel devient une vraie petite scène sous la pluie, qu'on peut passer dès la deuxième fois. Juste avant Noël, la première partie commence par une courte scène au bureau, avant même de monter dans le camion. L'épée, le bâton et le pied de biche ont de nouveaux modèles et de vraies animations : on les sort, on les balance en marchant, et chaque coup a son poids. Les vieilles sauvegardes peuvent maintenant être supprimées depuis le menu. Et au fond des archives de la boutique, une lourde porte enchaînée attend. Il paraît qu'on peut regarder par le judas… Pour finir l'année : les armes ont maintenant leurs propres sons, chaque trajet entre la boutique et les étages se fait dans la cabine du vieil ascenseur de service, et le jeu a son icône.

<img src="assets/img/menu.jpg" alt="Le nouveau menu principal" width="100%">

## Suivre le jeu

- **Discord** : [rejoindre le serveur](https://discord.com/invite/ad7aMevNMx) (discuter du jeu, suivre les nouveautés)
- **Twitch** : [twitch.tv/twitch_antho_off](https://www.twitch.tv/twitch_antho_off) (le développement en direct)
- **YouTube** : [youtube.com/@Royale_Antho](https://www.youtube.com/@Royale_Antho)
- **Steam** : ![Liste de souhaits Steam : bientôt](https://img.shields.io/badge/Steam-liste%20de%20souhaits%20bient%C3%B4t-555?logo=steam) (le bouton sera activé quand la page Steam existera)

---

<div align="center"><sub>Hôtel de Nuit © Antho. Le code du dossier <code>code-source/</code> est sous licence MIT ; le reste (jeu, images, vidéo) reste tous droits réservés.</sub></div>
