# Planet Crafter VR

[English version](README.md)

Jouez à [The Planet Crafter](https://store.steampowered.com/app/1284190/The_Planet_Crafter/) en VR avec les manettes.

C'est un plugin BepInEx qui complète [UUVR](https://github.com/Raicuparta/uuvr), le mod VR universel pour Unity de Raicuparta. UUVR affiche le jeu dans le casque. Ce plugin ajoute les mains.

> **Projet de fan non officiel**, sans lien avec Miju Games ni Raicuparta.
> **Testé sur une seule configuration :** Pimax Crystal avec ses manettes, en OpenXR avec Pimax Play, sous Windows 11, avec la version Steam du jeu. D'autres casques peuvent fonctionner, mais personne ne l'a encore confirmé. Vos retours sont les bienvenus dans l'onglet Issues.

## Ce que fait le mod

- Viser, miner, ouvrir les coffres et construire avec la manette, avec un laser pour voir où l'on vise.
- Tenir le multi-outil dans la main.
- Utiliser toutes les actions importantes avec les boutons et les sticks.
- Pointer les menus avec la manette.
- Se pencher ou s'accroupir pour de vrai.
- Recentrer la vue à tout moment.
- Voir la vidéo d'introduction sur un écran de cinéma, et non collée au visage.
- Retirer le flou derrière les menus, le flou de mouvement, le viseur central et la limite de 60 images par seconde du menu d'accueil.

## Ce qu'il faut

- The Planet Crafter sur PC.
- Un casque VR pour PC avec deux manettes.
- [Rai Pal](https://github.com/Raicuparta/rai-pal), qui installe UUVR et BepInEx pour vous. Ce plugin a été créé avec UUVR 0.4.0.

The Planet Crafter, UUVR, BepInEx et Rai Pal ne sont pas inclus dans le téléchargement.

## Installation

**1. Faire fonctionner UUVR d'abord**

1. Installez Rai Pal et ouvrez-le.
2. Choisissez The Planet Crafter et installez **UUVR Mono Modern**.
3. Lancez le jeu depuis Rai Pal avec **Exécuter l'exécutable du jeu**, vérifiez qu'il s'affiche dans le casque, puis fermez-le.

**2. Ajouter ce plugin**

1. Téléchargez `PlanetCrafterVR-x.y.z.zip` sur la page Releases.
2. Appuyez sur Windows + R, collez ceci et validez avec Entrée :
   `%APPDATA%\raicuparta\rai-pal\data\installed-mods`
3. Ouvrez le dossier dont le nom est un long nombre, puis `bepinex`. Vous devez y voir un dossier `BepInEx`.
   S'il y a plusieurs dossiers numérotés, le bon est celui dont le fichier `BepInEx\LogOutput.log` contient `Planet Crafter` à la première ligne.
4. Extrayez le zip à cet endroit, pour que son dossier `BepInEx` fusionne avec celui qui existe. Vous devez obtenir
   `...\bepinex\BepInEx\plugins\PlanetCrafterVR\PlanetCrafterVR.dll`
5. Relancez le jeu depuis Rai Pal.

Au premier lancement, le plugin applique les réglages UUVR dont il a besoin (OpenXR, et les menus sur un panneau devant vous). Il ne le fait qu'une fois : vous pouvez ensuite les modifier.

Si le plugin disparaît après une réinstallation ou une mise à jour d'UUVR, extrayez de nouveau le zip.

## Commandes

| Manette | Action |
| --- | --- |
| Gâchette droite | Miner, interagir, construire, cliquer dans les menus |
| Gâchette gauche | Annuler (clic droit) |
| A | Sauter |
| B, appui court | Inventaire |
| B, appui long | Menu pause |
| X | Lampe |
| Y | Menu de construction |
| Grip droit, maintenu | Construire plusieurs fois le même objet sans rouvrir le menu, ou transférer d'un coup tous les objets identiques (maintient Ctrl) |
| Stick gauche | Se déplacer |
| Clic du stick gauche | Commencer ou arrêter de courir |
| Stick droit gauche / droite | Tourner |
| Stick droit haut / bas | Changer le mode de l'outil, ou tourner l'objet à construire |
| Les deux sticks enfoncés pendant 1 seconde | Recentrer la vue |

Le plugin appuie sur les touches de clavier par défaut du jeu (positions WASD, Espace, Tab, Échap, F, Q, Maj, Ctrl). Si vous avez changé les touches dans le jeu, remettez celles-ci par défaut.

## Réglages

Installez **BepInExConfigManager** (aussi disponible dans Rai Pal) et appuyez sur **F5** en jeu. La fenêtre remplit l'écran, et les commandes du jeu sont en pause tant qu'elle est ouverte. Les réglages sont en anglais.

Vous pouvez aussi modifier `BepInEx\config\zackmckraken.planetcraftervr.cfg` avec un éditeur de texte, jeu fermé.

Les plus utiles :

- **Controls > Snap turn** : tourner par crans, si la rotation continue donne la nausée.
- **Controls > Smooth turn speed** : vitesse de rotation.
- **Head > Head movement range** : jusqu'où l'on peut se pencher, 50 cm par défaut. Si vous êtes trop haut, trop bas ou décalé, recentrez la vue.
- **Aiming > Ray pitch**, **Tool > Tool rotation** et **Tool > Laser rotation** : adapter la visée à vos manettes.
- **Menus > Main menu rotation** : si la planète n'est pas derrière le menu d'accueil.
- **Menus > Background opacity** et **Pointer smoothing** : nombres entiers de 1 (ou 0) à 10.

## Limites connues

- Testé seulement sur un Pimax Crystal (voir plus haut). En OpenXR, les manettes sont déclarées comme des Oculus Touch. Les casques qui n'acceptent pas ce profil n'auront que la visée et la gâchette.
- Le mode gaucher existe mais n'a pas été testé.
- Le mode SteamVR (OpenVR) reste une solution de secours, en changeant `Preferred VR APi` dans les réglages d'UUVR, mais il est moins testé. Dans ce mode, le grip droit ne sert à construire plusieurs fois que si vous l'associez au bouton RB dans les réglages de manettes de SteamVR.
- Les bras du personnage sont masqués, ainsi que les morceaux qui volent vers l'outil pendant le minage.
- Le multijoueur n'a pas été testé.
- Une mise à jour du jeu ou d'UUVR peut casser le plugin.

## En cas de problème

- **Des boutons ou le recentrage ne répondent pas :** vérifiez que les deux manettes sont allumées et suivies. Le journal doit contenir `Left controller found` et `Right controller found`.
- **F5 ne fait rien :** mettez le casque, ou cliquez d'abord dans la fenêtre du jeu sur votre écran.
- **Rien dans le casque :** lancez le jeu depuis Rai Pal, et vérifiez qu'UUVR fonctionne sans ce plugin.

## Signaler un problème

Ouvrez une « issue » en indiquant votre casque, vos manettes, et en joignant le fichier `BepInEx\LogOutput.log`. Vérifiez d'abord qu'il ne contient pas d'informations personnelles, comme votre nom d'utilisateur Windows dans les chemins de dossiers.

## Désinstallation

Supprimez le dossier `BepInEx\plugins\PlanetCrafterVR`.

## Compilation

Aucun SDK nécessaire, seulement Windows PowerShell :

```powershell
.\build.ps1 -GameDir "C:\Program Files (x86)\Steam\steamapps\common\The Planet Crafter" -BepInExDir "<chemin du dossier BepInEx>"
```

La DLL et le zip sont créés dans `dist`.

## Remerciements

- [Raicuparta](https://github.com/Raicuparta) pour UUVR et Rai Pal. Rien de tout cela n'existerait sans ce travail, à découvrir sur [raicuparta.com](https://raicuparta.com).
- Les équipes de [BepInEx](https://github.com/BepInEx/BepInEx) et de [Harmony](https://github.com/pardeike/Harmony).
- Miju Games pour The Planet Crafter.
- Créé par ZackMcKraken, avec du code écrit avec l'aide de Claude (Anthropic).

## Licence

[GPL-3.0-or-later](LICENSE)
