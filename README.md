<div align="center">

<img src="assets/img/facade.jpg" alt="La façade de l'Hôtel de Nuit" width="100%">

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

Le [teaser](assets/trailer.mp4) (15 s) montre les bases : l'arrivée en camion, la fouille dans le noir, et quelques habitants de l'hôtel.<br>
**Trailer complet (1 min) : bientôt.**

Nouveautés récentes :
- un **nouveau menu principal** : la rue sous la pluie, l'enseigne néon qui grésille, ton badge d'employé, et la caméra qui entre dans le camion quand tu lances une partie ;
- une courte cinématique quand le camion arrive devant l'hôtel, puis quand l'équipe en descend ;
- de nouvelles créatures au 3e étage ;
- une option **Pixelisation** (style rétro) dans les réglages Image ;
- un nouvel étage en préparation, avec un but différent des autres ;
- le carnet de l'équipe de nuit, à la boutique, garde une page pour chaque étage.

## Journal de développement

Les nouveautés les plus récentes sont en haut. Un résumé termine chaque mois.

### Décembre 2026

- **13/12/2026 (soir)** : nouvelle tenue pour les gardes de l'étage habité. Ils tiennent maintenant leur lanterne bien haut... et ce que la lanterne éclaire, ils le voient. Ils frappent aux portes pendant leur ronde. Les clients endormis, eux, ont le sommeil léger : faites du bruit, et ils se redressent dans leur lit. Le soir même, l'étage a aussi reçu ses vrais sons : le trousseau de clés qui tinte, les coups frappés aux portes... et un cri qu'on entend de très loin. Le soir mÃªme, l'Ã©tage a aussi reÃ§u ses vrais sons : le trousseau de clÃ©s qui tinte, les coups frappÃ©s aux portes... et un cri qu'on entend de trÃ¨s loin.
- **13/12/2026** : le jeu a été testé de bout en bout, plusieurs fois de suite. Au passage : la progression entre les étages est corrigée, chaque énigme des derniers étages rapporte maintenant un bout de carte, et certains habitants de l'hôtel ont pris la mauvaise habitude de vous suivre du regard... quand vous ne les regardez pas.
- **12/12/2026 (soir)** : l'écran de jeu a été allégé, pour mieux voir dans le noir. Moins de texte en permanence, des annonces plus courtes, et tout le détail (étage, caisse, chariot, missions, dernières annonces) sur la touche **Tab** maintenue. Dans le camion, les textes qui se chevauchaient sous le bouton PRÊT sont remis en place.
- **12/12/2026** : le dernier étage de l'hôtel est construit. Un vieux théâtre, un fantôme qui ne résiste jamais à la lumière des projecteurs... et un piège à monter tous ensemble avec les moyens du bord. Ce qui se passe ensuite, on ne vous le dira pas. Mais après, jetez un œil à la salle serveur.
- **10/12/2026 (soir)** : merci pour les retours de test ! Un étage trop dur a été rééquilibré, un code introuvable a enfin tous ses chiffres, un étage un peu vide a gagné un deuxième occupant (bien plus grand)... et pendant que vous attendez vos amis dans le camion, vous pouvez maintenant descendre régler vos comptes en duel dans la cour. Et quand un objet tombe, vous voyez exactement combien il vient de vous coûter.
- **10/12/2026** : les étages les plus récents ont reçu de vraies textures (béton, papier peint, plâtre, sciure), des toiles d'araignée et du désordre au sol. Et un nouvel étage : une séance de cinéma qui ne s'est jamais terminée. Restez assis, et surtout, ne faites pas de bruit.
- **09/12/2026 (soir)** : encore un étage, des ateliers sur trois niveaux, avec un vieux monte-charge qu'il faut équilibrer pour faire passer le chariot. Ne vous fiez pas aux mannequins.
- **09/12/2026** : un nouvel étage est en construction, après ceux de la V1 : des bureaux plongés dans le noir, et quelqu'un qui écoute. Un nouveau document à lire, et deux nouvelles pages dans le carnet de l'équipe de nuit.
- **08/12/2026** : nouveau menu principal (même identité que le site : Cinzel et Inter), rue mouillée sous la pluie, actus du jeu, statut Steam, entrée directe dans le camion du lobby.

  <img src="assets/img/menu.jpg" alt="Le nouveau menu principal" width="100%">

- **07/12/2026** : nouveau lobby dans le camion, couleurs des joueurs, Cuisto refait, cinématique d'arrivée du camion, option Pixelisation. Nouvelles créatures au 3e étage. Un nouvel étage prêt pour la V1, avec un but différent ; le carnet de l'équipe de nuit passe à 5 pages ; teaser plus lisible.
- **06/12/2026** : ouverture du site du jeu, du document de design et du code source partagé.

> **Résumé de décembre 2026**
>
> Le mois où l'hôtel a pris forme. Le site, le document de design et le code partagé ont ouvert. Le jeu a reçu un nouveau menu, un lobby dans le camion avec les couleurs des joueurs, une cinématique d'arrivée, un mode duel et une option Pixelisation. L'hôtel s'est agrandi jusqu'à son dernier étage, avec des bureaux, des ateliers, un cinéma et un théâtre, tous habités par de nouvelles créatures. Fin de mois : de vraies textures, un écran de jeu plus léger, une partie testée de bout en bout, et des gardes et clients bien plus inquiétants à l'étage habité, avec leurs propres sons.

## Suivre le jeu

- **Discord** : [rejoindre le serveur](https://discord.com/invite/ad7aMevNMx) (discuter du jeu, suivre les nouveautés)
- **Twitch** : [twitch.tv/twitch_antho_off](https://www.twitch.tv/twitch_antho_off) (le développement en direct)
- **YouTube** : [youtube.com/@Royale_Antho](https://www.youtube.com/@Royale_Antho)
- **Steam** : ![Liste de souhaits Steam : bientôt](https://img.shields.io/badge/Steam-liste%20de%20souhaits%20bient%C3%B4t-555?logo=steam) (le bouton sera activé quand la page Steam existera)

---

<div align="center"><sub>Hôtel de Nuit © Antho. Le code du dossier <code>code-source/</code> est sous licence MIT ; le reste (jeu, images, vidéo) reste tous droits réservés.</sub></div>
