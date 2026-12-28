# Code source partagé

Quelques scripts C# tirés d'**Hôtel de Nuit** (Unity 6), offerts librement sous [licence MIT](LICENSE) : vous pouvez les lire, les copier, les modifier et les utiliser dans vos propres jeux, même commerciaux.

Ce sont des **extraits** : ils viennent d'un projet plus grand et certains font appel à d'autres classes du jeu qui ne sont pas publiées (`PlayerNetwork`, `LevelLayout`, `LampGlow`, `Cart`…). Ils sont là pour apprendre et s'inspirer, pas pour être déposés tels quels dans un projet vide.

| Script | Ce qu'il fait | Dépend d'autres classes du jeu ? |
|---|---|---|
| [`Player/Flashlight.cs`](Player/Flashlight.cs) | Lampe torche : batterie qui se vide, grésillement quand elle est faible, lumière qui baisse tout près d'un mur, lampe qui suit la caméra avec un léger retard et se balance au rythme des pas. | `KeyBindings` (fourni) |
| [`Player/NoiseMeter.cs`](Player/NoiseMeter.cs) | L'indicateur de bruit du HUD : panneau arrondi, icône de haut-parleur et barres du vert au rouge, le tout dessiné en code (aucune image). | Non |
| [`Player/KeyBindings.cs`](Player/KeyBindings.cs) | Touches réassignables, sauvegardées sur le PC, avec la manette à côté du clavier. Les touches sont « physiques » : Avancer = Z en AZERTY, W en QWERTY. | `Pad` (fourni) |
| [`Player/Pad.cs`](Player/Pad.cs) | La manette : boutons réassignables, noms selon la marque (Xbox, PlayStation, Switch), vibrations, passage automatique du clavier à la manette. | `KeyBindings` (fourni) |
| [`Player/PlayerInteractor.cs`](Player/PlayerInteractor.cs) | Le « [E] Ouvrir la porte » : visée tolérante (rayon puis cône étroit), en vérifiant qu'aucun mur ne bloque. On vise à travers le chariot qu'on pousse. | Oui (`PlayerNetwork`, `Cart`) |
| [`Player/Pixelation.cs`](Player/Pixelation.cs) | Rendu « gros pixels » rétro en 4 niveaux : des fractions entières (1/2, 1/3, 1/4) et un agrandissement sans lissage, pour une image qui ne scintille pas. Sauvegardé sur le PC. | Non (URP) |
| [`World/IInteractable.cs`](World/IInteractable.cs) | L'interface commune de tout ce qu'on utilise avec E. | `PlayerNetwork` |
| [`World/HidingSpot.cs`](World/HidingSpot.cs) | Cachettes (armoires, dessous de lit) : une personne à la fois, un temps d'entrée par type, un ou deux battants qui s'ouvrent puis se referment. | Oui (`PlayerNetwork`, `LevelLayout`) |
| [`World/FlickeringLight.cs`](World/FlickeringLight.cs) | Lampe qui grésille et se coupe au hasard, avec l'ampoule qui s'éteint en même temps. | `LampGlow` (pour l'ampoule) |

## Utilisation rapide

- **Flashlight** : mettez un `Light` (type Spot) enfant de la caméra et ajoutez le script dessus.
- **NoiseMeter** : appelez `NoiseMeter.Draw(new Rect(x, y, 230, 62), niveau)` dans un `OnGUI()`, avec `niveau` entre 0 et 1.
- **KeyBindings** : `KeyBindings.Pressed(GameAction.Lampe)` à la place de `Input.GetKeyDown(...)`.
- **FlickeringLight** : sur n'importe quel `Light`. Retirez la ligne `LampGlow.SetLit(...)` si vous n'avez pas d'ampoule à éteindre.

Les commentaires sont en français, comme dans tout le projet.
