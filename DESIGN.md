# Hôtel de Nuit — le design du jeu

> Version publique du document de conception. Elle explique **comment le jeu fonctionne** sans dévoiler les créatures, les secrets des étages ni l'histoire.

<img src="assets/img/couloir.jpg" alt="Un couloir de l'hôtel" width="100%">

## 1. L'idée en une phrase

Une équipe de 1 à 4 amis fouille un hôtel hanté la nuit pour revendre ce qu'elle trouve, en coopérant à la voix, sans se faire repérer.

Vous êtes des récupérateurs déguisés en déménageurs.

## 2. Les piliers

| Pilier | Ce que ça veut dire en jeu |
|---|---|
| **La peur partagée** | On joue ensemble, on se parle à la voix, mais seulement de près. Se séparer rapporte plus… et fait plus peur. |
| **Le bruit, c'est le danger** | Courir, crier, faire tomber un objet : tout s'entend. Un indicateur de bruit l'affiche à l'écran. |
| **La cupidité contre la survie** | Encore une chambre à fouiller, ou on rentre maintenant ? Le chariot ne se remplit pas tout seul. |
| **Un hôtel qui a une âme** | Chaque étage a son ambiance, ses habitants et ses règles. On apprend en jouant (et en mourant). |

## 3. La boucle de jeu

```mermaid
flowchart LR
    A[Le camion de déménagement<br/>1 à 4 joueurs] --> B[Fouille de l'étage]
    B --> C[Retour au départ<br/>avec le chariot]
    C --> D[Boutique<br/>vente + achats]
    D -->|carte incomplète| B
    D -->|carte complète| E[Étage suivant]
    E --> B
```

1. **Le camion de déménagement** : assis à l'arrière, l'hôte attend ses amis et lance la partie ; le camion freine devant l'hôtel.
2. **La fouille** : on explore l'étage, on ouvre les coffres, on ramasse le butin et on cherche les **bouts de carte**.
3. **Le retour** : toute l'équipe revient au point de départ avec le chariot et tire le levier.
4. **La boutique** : le butin est vendu, l'argent est commun. On achète de l'équipement.
5. **L'étage suivant** : quand la carte de l'étage est complète, on peut descendre. Sinon, on y retourne.

## 4. Les mécaniques

### Le butin
- **Objets** à revendre (chandeliers, montres, tableaux…), **matériaux** (cuivre, bois, tissu, verre) et **objets maudits**, rares et chers.
- Chaque objet a un **poids** : le chariot a une limite.
- Les objets **fragiles** perdent de la valeur s'ils tombent ou si on est blessé en les portant.

### Les bouts de carte
- Chaque étage cache plusieurs bouts de carte dans des coffres, des malles, des valises ou des coffres-forts.
- Il faut tous les ramener au départ pour débloquer l'étage suivant. Les étages plus profonds en demandent davantage.
- La mini-carte de l'écran se dévoile pièce par pièce, au fur et à mesure qu'on explore.

### Les missions
Chaque nuit, le client confie **3 missions bonus** tirées au hasard : ramener un certain montant, retrouver un objet maudit précis, ramener des matériaux, que personne ne meure… Elles rapportent de l'argent en plus.

### Le bruit et la voix
- Le **chat vocal est de proximité** (environ 8 m) et étouffé par les murs.
- Parler, courir, sauter, pousser le chariot fait du **bruit**. Accroupi, on est silencieux.
- Le **talkie-walkie** (boutique) permet de parler à toute l'équipe, de partout.

### La lumière
- La **lampe torche** a une batterie qui se vide. Batterie faible : la lumière faiblit et grésille.
- Une lampe allumée aide à voir… et à être vu.

### Se cacher
- **Armoires, placards, dessous de lits** : on s'y cache avec E et on regarde dehors à travers les fentes.
- Caché, on n'est plus vu. Mais on peut toujours être **entendu**.

### Entre joueurs
- **Dégâts entre joueurs** : un coup de poing, de bâton ou d'épée blesse un ami, mais modérément (5 à 15 PV sur 100). L'hôte peut les **désactiver** dans le lobby.

### Les réglages audio
- Chacun choisit son **micro** dans les options et règle le **volume des voix** à part du volume du jeu.

### La mort
- Un joueur mort regarde ses amis et peut parler avec les autres morts.
- Il revient à la vie à la boutique. Si **toute l'équipe** meurt, le chariot est perdu.

## 5. Les étages (sans spoiler)

| Étage | Ambiance |
|---|---|
| **1** | Le vieil hôtel abandonné : réception, couloirs, chambres, salons. On apprend les règles. |
| **2** | Les cuisines et le restaurant. Ça sent encore la cuisine… |
| **3** | Un étage hanté, plongé dans le noir. |
| **4** | Un étage où l'on n'est pas seuls à dormir. Ici, la discrétion n'est pas une option. |
| **?** | Et plus bas… |

<img src="assets/img/cuisines.jpg" alt="Les cuisines (étage 2)" width="49%"> <img src="assets/img/hante.jpg" alt="L'étage hanté (étage 3)" width="49%">

## 6. Les commandes

| Touche | Action |
|---|---|
| Z Q S D | Se déplacer |
| Maj | Courir (endurance) |
| C | S'accroupir (silencieux) |
| Espace | Sauter |
| E | Utiliser : ramasser, ouvrir, pousser le chariot, se cacher |
| G | Lâcher l'objet porté |
| F | Lampe torche |
| V / P | Parler / changer le mode du micro |
| T | Talkie-walkie |
| 1 à 4, molette | Choisir un équipement |

Le jeu se joue aussi à la manette. Toutes les touches sont modifiables dans les paramètres.

## 7. La technique

- **Moteur** : Unity 6, rendu URP.
- **Réseau** : Netcode for GameObjects (l'hôte joue aussi), chat vocal de proximité.
- **Niveaux** : construits par des scripts de l'éditeur (murs, meubles, lumières, points de butin), puis le NavMesh des créatures est calculé au lancement de l'étage.
- **Interface** : dessinée en code, avec une carte qui se dévoile, un indicateur de bruit et un tutoriel illustré.

Quelques scripts sont partagés dans [`code-source/`](code-source/).
