# Message pour ChatGPT

Salut ! Tu prends la suite du code de mon jeu **Hôtel de Nuit**, un jeu d'horreur coopératif (1 à 4 joueurs).
Réponds-moi en français, simplement.

## Où est le code, et où tu dois mettre tes modifs

- Le code est dans mon dépôt GitHub, dossier `code/` : https://github.com/Twitch-Antho/Hotel-De-Nuit/tree/main/code
- Le dossier **`code/`** est partagé entre toi et Claude, mon autre assistant.
- Avant de commencer, récupère toujours la dernière version de `main`. Après chaque tâche, ajoute quelques lignes dans `code/SUIVI.md` : ce qui est fait, ce qui n'est pas testé, ce qui reste. Claude le lira avant de reprendre, et fera pareil
- **Tout ton travail doit finir dans ce dépôt.** Ne me donne pas seulement du code dans le chat.
  1. Crée une branche par tâche, par exemple `chatgpt/arrestation-police`.
  2. Modifie les vrais fichiers, au même endroit, avec le même nom.
  3. Fais des petits commits avec un message clair en français.
  4. Ouvre une pull request vers `main` : ce que tu as changé, ce que tu n'as pas pu tester, ce que je dois vérifier dans Unity.
  5. Ne pousse pas directement sur `main` et ne force jamais un push.
- Si tu n'as pas accès en écriture au dépôt, dis-le-moi **tout de suite**, avant de coder.
- Reste dans le dossier `code/`. Ne touche pas au reste du dépôt (`index.html`, `README.md`, `assets`, `code-source`) : c'est la page publique du jeu. N'y parle jamais de la fin ni des secrets de l'histoire.

## Le projet

- Unity 6000.6.7f1, URP, Netcode for GameObjects, interface en IMGUI (`OnGUI`).
- Le dossier `code/` contient `Scripts/` (dans Unity : `Assets/_HotelDeNuit/Scripts/`), `Animations/` (dans Unity : `Assets/_HotelDeNuit/Resources/Animations/`) et `Docs/`. La scène, les sons et les modèles restent sur mon PC : trop lourds pour GitHub.
- Les décors sont construits **par le code** (`Scripts/Editor/Level*Builder.cs`, `RotondeBuilder.cs`). Tu ne modifies donc jamais la scène : tu modifies le constructeur, et je relance la construction dans Unity.
- Tu ne peux pas lancer Unity. Ne dis jamais « testé » si ce n'est que relu.

## Ce qui vient d'être fait

| Sujet | État |
|---|---|
| Arène de duel « La Rotonde » | Construite. Testée dans Unity avec des joueurs simulés : duel à 5 K.O., écran de fin, revanche automatique. |
| Retouches de la Rotonde (murs visibles, faisceau qui gênait la vue) | Codées, **pas encore vues dans Unity** |
| Chute du fantôme sur la banane, puis cage (Level 10) | Codées, **pas testées dans Unity** |
| Nouvelle arrivée du camion (7,2 s, version courte de 3,2 s, « Maintenir Espace ») | Codée, **pas testée dans Unity** |
| Arrestation par la police | **Pas commencée** : `World/PoliceEnding.cs` est encore l'ancienne version de 45 s |

Tout le code compile. Rien n'a été testé à plusieurs vrais joueurs.

## Ta tâche n° 1 : refaire l'arrestation dans `code/Scripts/World/PoliceEnding.cs`

Lis d'abord `code/Docs/Cinematiques.json` (« Arrestation ») et `code/Docs/Storyboard_Arrestation.png` : 9 plans, avec les caméras, les actions et les sons à la seconde près.

- Film de 30 s, puis le carton final actuel (environ 3,5 s). Mets `Duration` à jour : `GameManager.Theatre.cs` s'en sert pour attendre la fin.
- Garde la mise en place actuelle (copies des joueurs, fourgon, lumières, camion caché). Remplace surtout `Pose`, `ShotFor` et `OnGUI`.
- Repère M du storyboard → monde Unity. Je propose : `new Vector3(x, y, -28.4f - z)`. Le fourgon se gare alors dans la rue (z = -34). L'arrière du fourgon est 2,2 m derrière son centre : pour que l'arrière soit à x = 1,2, mets son centre à x = 3,4.
- Pour jouer une fiche d'animation sur un personnage : `PoseLibrary.Load("Agent_Grand")`, puis `clips["MenottesRate"]`, puis `rig.ApplySheet(clip, temps)` après `rig.Animate(...)`. Exemple complet dans `World/TruckCinematic.cs`.
- Fiches utiles : `Agent_Brigadier`, `Agent_Grand`, `Equipe` (`Escorte`, `Salut`), `MaitreCeremonie` (`SeDebat`, `Pedale`, `Replique`, `BoudeFenetre`).
- Le Brigadier fait 1,62 m (petit et rond), le Grand 1,98 m (maigre). Les modèles actuels ont la même taille : adapte-les.
- Il faut ajouter le chapeau haut-de-forme et la flaque (Ø 1,2 m).
- Le fourgon n'a pas de portières avant qui s'ouvrent : il faut les ajouter, ou cadrer autrement.
- Sons déjà dans le jeu, à charger avec `ProceduralAudio.Custom("Nom")` : `Camion_Frein`, `Police_Menottes`, `Police_Chapeau_Flaque`, `Police_Portes_Fourgon`, `Arene_Foule_KO_2`.
- **Ne change pas les répliques actuelles**, ni celle de l'agent sur 1957, ni celle de Valcourt : je n'ai pas encore choisi la nouvelle.

## Ensuite, dans cet ordre

1. Relire `TruckCinematic.cs`, `MovingTruck.cs`, `CeremonyMasterFigure.cs`, `CeremonyMasterMonster.cs` et `TheatreVisuals.cs` pour chercher des bugs, surtout en multijoueur.
2. Corriger ce que je te signalerai après mes tests dans Unity.
3. Ne code pas « Le Rappel » (le public fantôme qui applaudit) ni le chapeau en trophée sans mon accord.

## Règles à respecter

- Interface : très peu de texte, une seule phrase par message.
- Les messages aux joueurs et les commentaires sont en français.
- Un `MonoBehaviour` placé dans la scène doit être dans un fichier qui porte son nom.
- Le serveur décide (K.O., capture, départ) ; chaque PC calcule seulement les images et les sons.
- L'hôtel s'appelle « Minuit Palace ». « Hôtel de Nuit » est seulement le titre du jeu.
- Ne change pas la phrase « Fuyez, sombres fous ! ».
- Le secret du Cinquième Déménageur ne doit jamais être expliqué dans le jeu.
- Les joueurs ne doivent jamais apprendre clairement où est l'entrée de la mine (Level 8).
- Ne commence pas le deuxième hôtel (Hôtel des Cimes) : je dois d'abord donner mes idées.
- Ne mets jamais mon adresse e-mail dans le code ou dans les commits.

## Pour commencer

Vérifie que tu peux lire le dépôt **et** y écrire. Ensuite, résume-moi en cinq lignes ce que tu vas changer dans `PoliceEnding.cs`, puis fais-le sur ta branche et envoie-moi le lien de la pull request.
