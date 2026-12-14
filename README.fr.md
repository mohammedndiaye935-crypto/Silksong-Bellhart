# Bellheart Arena 1.2.1 (traduction française)

[Versions](https://github.com/HsJohnY/BellheartArena/releases) · [中文说明](README.md) · [English](README.en.md) · [Signaler un problème](https://github.com/HsJohnY/BellheartArena/issues)

Revivez un combat depuis le banc de Bellhart dans *Hollow Knight: Silksong*. Entraînez-vous avec votre blason actuel, essayez différents verrous, ou gagnez une marque dorée en l'emportant avec les quatre verrous à la fois.

**Cette version française traduit l'interface du mod (à l'origine en chinois simplifié).** Une fois débloquée, la liste affiche les 54 affrontements : revanches, duos, combats d'entraînement et sept affrontements issus de la mise à jour Sea of Sorrow. Attention aux spoilers de fin de jeu.

> Les noms de boss et de lieux ont été traduits à partir de sources françaises quand c'était possible. Voir `GLOSSAIRE.csv` pour la liste et le statut de chaque nom (« vérifié » ou « à vérifier »).

## Installation

Testé sous Windows avec la version Steam **1.1.33339** et **BepInEx 5.4.23.2 x64**. Les autres versions et plateformes n'ont pas été testées. Sauvegardez d'abord vos parties et vos éventuels records de l'arène.

1. Fermez le jeu. Au besoin, extrayez [BepInEx_win_x64_5.4.23.2.zip](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.2) à côté de l'exécutable du jeu, lancez le jeu une fois, puis quittez.
2. Ouvrez l'archive de la version et fusionnez son dossier `BepInEx` dans le dossier du jeu.
3. Vérifiez que le plugin se trouve dans `BepInEx/plugins/BellheartArena/BellheartArena.dll`. Ne gardez qu'un seul exemplaire de la DLL.

Pour mettre à jour ou désinstaller, quittez le jeu et remplacez ou supprimez cette DLL. Le déblocage et les records de l'arène sont conservés.

## Lancer une revanche

1. Après avoir restauré Bellhart, allez au tableau des souhaits, à gauche du banc. Choisissez l'icône de cloche intitulée **Pacte de l'écho** et offrez **un chapelet**. Le paiement est enregistré et l'arène est débloquée une fois par sauvegarde, pour tous les blasons.
2. Tenez-vous près du banc ou asseyez-vous, puis appuyez sur **F8** ou **L3 + R3**. Fermez d'abord l'inventaire et les écrans de pause. Si vous venez de vous asseoir, le menu s'ouvre une fois la sauvegarde du banc terminée.
3. Choisissez un adversaire. Laissez les quatre verrous désactivés pour une tentative normale, ou activez-en la combinaison de votre choix. Sélectionnez **Lancer le défi** pour commencer.
4. Après une victoire ou une défaite, le jeu revient en fondu au banc et rouvre la même sélection. Appuyez sur **Entrée** pour réessayer. **F8** pendant un combat met fin à la tentative. Dans le menu, **Échap** vous ramène en ville.

| Action | Clavier et souris | Manette (disposition Xbox) |
| --- | --- | --- |
| Ouvrir le menu ou terminer une tentative | F8 | L3 + R3 |
| Choisir un combat | Haut / Bas ou clic | Croix directionnelle ou stick gauche haut / bas |
| Changer de page | Gauche / Droite ou molette | Croix directionnelle ou stick gauche gauche / droite |
| Activer les verrous | 1 / 2 / 3 / 4 ou clic | LB / LT / RT / RB |
| Retirer les verrous | 0 | Y |
| Lancer | Entrée | A |
| Fermer le menu | Échap ou F8 | B |

## Verrous et marques

| Touche | Verrou | Effet pendant l'épreuve |
| --- | --- | --- |
| 1 | Vie | Limite la santé de base à cinq masques. |
| 2 | Outils | Désactive les outils bleus et jaunes, y compris les emplacements supplémentaires. Les outils rouges et les compétences de soie restent équipés. |
| 3 | Soie | Limite la soie à neuf, normalement assez pour un Soin. |
| 4 | Aiguille | Utilise l'aiguille de départ avec 5 points de dégâts de base. Les multiplicateurs du blason et des coups s'appliquent toujours. |

Gagnez sans verrou pour allumer la cloche centrale. Une victoire avec des verrous allume les symboles correspondants. Vous pouvez collecter les quatre symboles sur plusieurs tentatives. Seule une victoire avec les quatre verrous actifs dans un même combat dore la marque.

L'arène saute les premières vagues d'ennemis dans les combats pris en charge. Les invocations en cours de combat et les changements de phase restent. Certains combats exigent encore de s'approcher du boss, de frapper un gong ou d'interagir avec un autel. Voir la [liste des affrontements en chinois](VALIDATION.md) pour les conditions de départ et la couverture de test.

## Sauvegardes et compatibilité

Le mod utilise des données temporaires du joueur et de la scène pendant une épreuve. Il bloque la sauvegarde normale, les succès et la mort permanente pendant la tentative, et rétablit votre état précédent au retour. Le butin et les changements d'histoire restent dans l'épreuve. D'autres mods peuvent toujours modifier le jeu ou les sauvegardes.

La progression de l'arène est stockée dans `BepInEx/config/BellheartArena.progress.json`, par emplacement de sauvegarde, blason et affrontement. Réutiliser un emplacement peut afficher les marques du personnage précédent. Déplacer ce fichier réinitialise les records de l'arène pour **tous** les emplacements. Fermez le jeu avant de le manipuler.

## Compilation et crédits

Utilisez PowerShell 7 et le SDK .NET (testé avec 9.0.101) sous Windows, avec le jeu et BepInEx installés. Lancez `.\build.ps1 -Package` depuis le dossier source. Le script lit l'emplacement de l'installation Steam dans le registre. Passez `-Game 'chemin du dossier du jeu'` pour le remplacer. Voir le [guide des sources](README.md) pour les détails.

HsJohnY a conçu et testé le mod. OpenAI Codex a généré l'essentiel de l'implémentation, du code de dessin de l'interface et des textes issus de cette direction. L'aperçu est une capture d'écran du jeu.

Le code du mod, la documentation et les ornements d'interface originaux sont disponibles sous [licence MIT](LICENSE). Il s'agit d'un projet de fans non officiel. Le jeu et son contenu visible sur les captures appartiennent à leurs propriétaires respectifs. L'archive ne contient aucun fichier du jeu, aucun chargeur de mod ni aucune sauvegarde de joueur.

## À propos de cette traduction

Cette variante française modifie uniquement les textes affichés (menu, titres, boss, messages) dans `src/`. Les textes s'adaptent automatiquement à la taille des cadres : une police plus petite peut apparaître quand un libellé est long. Les commentaires du code et `VALIDATION.md` restent en chinois.
