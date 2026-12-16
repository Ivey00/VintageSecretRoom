# Guide de test et de démonstration — Vintage Secret Room

Préparation : 16 décembre 2026. Version cible : Unity 6000.6.4f1. Scène : `Assets/_Project/Scenes/VintageRoom_Main.unity`.

## Statuts et protocole

**S** = règle vérifiée par lecture du code/configuration, sans preuve d'exécution. **M** = test manuel à exécuter dans Unity ou dans un build. **B** = tentative d'automatisation bloquée. Aucun test de gameplay ci-dessous n'est déclaré réussi en exécution pendant cette préparation. Les anciens rapports de captures ne sont pas assimilés à des résultats actuels.

Avant de filmer, activer la licence Unity, attendre import/compilation, ouvrir la Console et vérifier les références signalées dans `VALIDATION_REPORT.md`. Utiliser une nouvelle partie, un enregistrement avec son et un format lisible (par exemple 1920×1080). Conserver le curseur pendant les inspections et les libellés de retour à l'écran. Ne pas utiliser les outils `Setup` pour préparer une scène déjà construite.

Pour chaque test, compléter après exécution : `date / version Unity / machine / réussi ou échoué / observation / minutage vidéo`. Un résultat attendu reste une attente tant que cette fiche n'est pas complétée. Les solutions sont volontairement explicites pour préparer la soutenance.

## Séquence A — lancement, exploration et réglages

| ID | Fonction et conditions initiales | Actions | Résultat attendu | À montrer dans la vidéo | Scripts associés | Statut réel |
|---|---|---|---|---|---|---|
| V01 | Ouverture ; projet complet et licence active | Ouvrir avec Unity 6000.6.4f1, attendre import, ouvrir la scène principale | Compilation sans erreur et composants disponibles | Version, scène et Console | Tous les scripts ; `EditorBuildSettings.asset` | B : batch arrêté avant compilation, licence absente ; M requis |
| V02 | Accueil ; Play depuis la scène principale | Observer le menu, ouvrir How to Play et revenir | Menu, commandes et retour accessibles ; compteur non démarré | Accueil et aide lisibles | `MenuController`, `GameManager` | S ; M à exécuter |
| V03 | Réglages ; accueil ou pause | Modifier volumes, sensibilité, sous-titres ; choisir LOW/MEDIUM/HIGH et 30/60 ; relancer Play | Valeurs sauvegardées ; effet sonore/visuel et sensibilité conformes ; préférences rechargées | Sliders, profils, bascule sous-titres puis effet observé | `GameSettings`, `MenuController`, `GraphicsQualityController`, `VintageGraphicsProfile`, `AudioDirector` | S ; M à exécuter ; résolution à contrôler en standalone |
| V04 | Introduction ; accueil initial | Cliquer New Game, écouter l'introduction ; sur une autre partie tester Skip Introduction | Introduction puis exploration ; compteur lancé seulement à la fin | Crédit, portrait, voix/texte et début du compteur | `GameManager`, `MenuController`, `NarratorManager`, `KeeperDialoguePresenter`, `AudioTimedTypewriter` | S ; M à exécuter |
| V05 | Exploration ; partie en cours | Marcher avec ZQSD/WASD, regarder à la souris, heurter un meuble, viser un interactif puis un obstacle | Déplacement et collisions ; invite dans la portée ; obstacle bloquant selon collider | Parcours et invite E | `VintageFirstPersonController`, `PlayerInteractor`, `Interactable` | S ; M à exécuter |
| V06 | Inspection ; un objet accessible | E pour ouvrir, observer le gros plan, tenter de marcher, Échap pour fermer | Transition, curseur libre, déplacement bloqué ; retour à la vue précédente | Aller/retour caméra et compteur continu | `GameplaySession`, `GameManager`, `VintageUI` | S ; M à exécuter |
| V07 | Inventaire et pause ; exploration | Tab, attendre quelques secondes, fermer ; Échap, attendre, reprendre | Inventaire : compteur continue ; pause : compteur figé ; reprise correcte | Deux valeurs du compteur avant/après chaque attente | `GameplaySession`, `InventoryManager`, `VintageUI`, `MenuController`, `CountdownTimer` | S ; M à exécuter |

## Séquence B — cinq énigmes

L'ordre de démonstration suit celui des chiffres du cadenas. Les énigmes sont indépendantes dans leur attribution de progression, avec des préconditions internes de collecte pour le coffre et l'indice à la loupe.

| ID | Fonction et conditions initiales | Actions | Résultat attendu | À montrer dans la vidéo | Scripts associés | Statut réel |
|---|---|---|---|---|---|---|
| V08 | Lettre ; exploration près de l'indice | E sur la lettre, lire puis fermer | Indice de la mélodie et retour au jeu | Texte intégral lisible | `SecretLetter`, `GameplaySession`, `VintageUI` | S ; M à exécuter |
| V09 | Piano ; non résolu | E, attendre la transition, jouer une mauvaise note, attendre l'effacement ; jouer C–E–G–D | Retour d'erreur, remise à zéro ; succès et chiffre 7 ; récompense unique | Touches animées, son, phrase, feedback et chiffre | `SilentMelodyPiano`, `PianoKey`, `PuzzleProgressManager` | S : séquence et chiffre lus ; M à exécuter |
| V10 | Carnet ; non résolu | Examiner le carnet, regarder l'étude ; choisir Red puis Blue | Mauvaise réponse sans succès ; Blue valide et donne 4 | Étude, choix et chiffre 4 | `ColorCipherPuzzle`, `VintageUI`, `PuzzleProgressManager` | S ; M à exécuter |
| V11 | Indice d'échecs ; non résolu | Lire le parchemin, ouvrir l'échiquier ; cliquer une autre pièce, puis le cavalier C3 ; essayer une case hors mouvement en L | Seul le cavalier blanc est sélectionnable ; coup invalide refusé | Parchemin, sélection et messages explicatifs | `ChessClue`, `ChessboardPuzzle`, `ChessboardGrid`, `ChessSquare`, `ChessMoveValidator` | S ; M à exécuter |
| V12 | Échiquier ; cavalier à C3 | Essayer un autre coup en L puis attendre le retour ; sélectionner C3 et jouer E2 | Mauvaise solution : retour à C3 ; E2 : menace supprimée et chiffre 2 | Animation complète, menace et chiffre | `ChessboardPuzzle`, `ChessPiece`, `ChessMoveValidator`, `PuzzleProgressManager` | S ; M à exécuter ; épreuve spécifique, règles d'échecs limitées |
| V13 | Coffre sans clé ; nouvelle progression tableau | Examiner le coffre avant collecte de la clé | Refus et information de clé manquante ; fragment caché inaccessible | Coffre fermé et notice | `AntiqueChestInteraction`, `InventoryManager`, `CollectibleItem` | S ; M à exécuter |
| V14 | Clé et ouverture ; coffre fermé | Collecter la clé, consulter Tab, revenir au coffre et E | Clé présente, couvercle animé, fragment caché révélé | Clé collectée, inventaire et rotation du couvercle | `CollectibleItem`, `InventoryManager`, `AntiqueChestInteraction` | S ; M à exécuter |
| V15 | Fragments et indice ; coffre ouvert | Lire l'indice du tableau ; collecter les trois fragments ; tenter une seconde collecte si possible ; ouvrir Tab | Trois fragments disponibles sans duplication ; ordre de présentation mélangé | Collectes, compteur et cartes de fragments | `MasterpieceClue`, `CollectibleItem`, `PaintingFragment`, `InventoryManager`, `VintageUI.Masterpiece` | S ; M à exécuter |
| V16 | Tableau ; trois fragments collectés | Ouvrir le cadre, sélectionner un fragment et essayer un mauvais emplacement ; associer ensuite chaque fragment à son emplacement ; retenter une zone pleine | Mauvais placement non consommé ; trois animations ; refus de doublon ; chiffre 9 | Cadre avant/après, erreur puis restauration et effet | `LostMasterpiecePuzzle`, `PaintingSlot`, `InventoryManager`, `VintageUI.Masterpiece`, `PuzzleProgressManager` | S ; M à exécuter |
| V17 | Livre sans loupe ; loupe non collectée | Examiner le livre et essayer d'utiliser la loupe | Révélation indisponible sans l'objet | Page et commande indisponible/retour UI | `FrozenTimeInspection`, `FrozenTimePuzzle`, `MagnifyingGlassInspection`, `VintageUI.FrozenTime` | S ; M à exécuter |
| V18 | Loupe et inscription ; exploration | Collecter la loupe, revenir au livre, activer la lentille et déplacer la souris sur le texte | Loupe dans l'inventaire ; texte révélé dans la lentille bornée à la page ; indice 6:15 | Collecte et lecture de l'inscription à travers la lentille | `CollectibleItem`, `InventoryManager`, `MagnifyingGlassInspection`, `FrozenTimePuzzle` | S ; M à exécuter |
| V19 | Montre ; non résolue | Ouvrir la montre, confirmer une heure incorrecte ; régler heures et minutes à 6:15 ; confirmer | Erreur puis succès, aiguilles animées, chiffre 6 et effet sonore | Heure incorrecte, manipulation puis 6:15 et chiffre | `FrozenTimeInspection`, `FrozenTimePuzzle`, `WatchHandController`, `WatchTimeValidator`, `VintageUI.FrozenTime` | S : validation 6:15 lue ; M à exécuter |

## Séquence C — sortie et bilan

| ID | Fonction et conditions initiales | Actions | Résultat attendu | À montrer dans la vidéo | Scripts associés | Statut réel |
|---|---|---|---|---|---|---|
| V20 | Cadenas incomplet ; à filmer avant V19 ou sur partie distincte | Entrer 74296 sans avoir résolu les cinq énigmes ; confirmer | Refus malgré le bon code ; pénalité configurée de 15 s | Progression incomplète, code, refus et retrait de temps | `FinalPadlockPuzzle`, `GameManager`, `CountdownTimer` | S ; M à exécuter |
| V21 | Code erroné ; cinq énigmes résolues | Ouvrir le cadenas, tourner séparément les molettes vers un mauvais code, confirmer | Rotation des roues, cadenas fermé, tentative comptée et pénalité de 15 s | Molettes et temps juste avant/après | `FinalPadlockPuzzle`, `VintageUI.Padlock`, `GameManager` | S ; M à exécuter |
| V22 | Déverrouillage ; cinq énigmes résolues, temps positif | Composer 74296 et confirmer ; attendre la fin de l'animation | Anse relevée ; succès ; porte encore à ouvrir | Code et mouvement réel de l'anse | `FinalPadlockPuzzle`, `PuzzleProgressManager`, `NarratorManager` | S ; M à exécuter |
| V23 | Porte et franchissement ; cadenas ouvert | Fermer l'inspection, E sur la porte, attendre, franchir le passage | Battants ouverts ; trigger accepté ; compteur arrêté ; transition vers victoire | Porte, passage puis écran de victoire | `EscapeDoorController`, `EscapeThreshold`, `GameManager` | S ; M à exécuter |
| V24 | Bilan et rejouer ; victoire | Lire le bilan, cliquer Play Again | Temps et tentatives affichés ; scène rechargée ; inventaire et énigmes remis à zéro | Bilan puis début de nouvelle partie | `MenuController`, `GameManager`, `InventoryManager`, `PuzzleProgressManager` | S ; M à exécuter |

## Séquence D — branches complémentaires

À filmer sur une prise distincte pour conserver une partie principale cohérente. Ne pas présenter un raccourci de diagnostic comme une résolution manuelle.

| ID | Fonction et conditions initiales | Actions | Résultat attendu | À montrer dans la vidéo | Scripts associés | Statut réel |
|---|---|---|---|---|---|---|
| V25 | Indices contextuels ; énigme rencontrée et non résolue | Examiner une énigme puis rester sans progrès suffisamment longtemps ; écouter l'indice ; poursuivre la progression | Indice pertinent selon objets/progression ; délais et non-répétition ; pas d'indice d'énigme déjà résolue | Contexte, durée d'attente, voix et sous-titre | `ContextualHintDirector`, `NarratorManager`, `NarratorVoiceLibrary` | S ; M à exécuter ; délais Inspector à relever |
| V26 | Réactions, dialogue et mixage ; audio activé | Provoquer une erreur, écouter un succès ; tester pause/reprise pendant une phrase ; désactiver/réactiver les sous-titres | Réactions conditionnelles ; musique atténuée pendant la parole ; portrait et texte progressif ; pause/reprise cohérentes | Son audible, portrait, pagination, synchronisation et bascule | `NarratorManager`, `AudioDirector`, `KeeperDialoguePresenter`, `AudioTimedTypewriter`, `GameSettings` | S ; M à exécuter ; écoute des 32 clips restant nécessaire |
| V27 | Avertissements ; partie prolongée | Laisser descendre naturellement le compteur à 5 min, 2 min, 1 min, 30 s et 10 s ; filmer les seuils | Événements correspondants ; priorité des urgences ; tension et cœur en fin de temps si clips affectés | Valeur du compteur et avertissement associé | `GameManager`, `CountdownTimer`, `NarratorManager`, `AudioDirector` | S ; M à exécuter |
| V28 | Défaite ; nouvelle partie, inspection ouverte près de zéro | Laisser le compteur expirer ; essayer d'interagir après l'échec ; Try Again | Compteur à zéro, inspection annulée, commandes bloquées, bilan de défaite ; redémarrage propre | Expiration pendant inspection, écran de défaite et reprise | `CountdownTimer`, `GameManager`, `GameplaySession`, `MenuController` | S ; M à exécuter |
| V29 | Redémarrage et retour ; partie en cours | Pause, Restart puis Cancel ; recommencer et confirmer ; tester Main Menu avec confirmation | Annulation préserve la partie ; confirmation recharge et réinitialise ; accueil accessible | Confirmation, annulation puis état réinitialisé | `MenuController`, `GameManager` | S ; M à exécuter |
| V30 | Exécutable et transfert ; projet sur une autre machine | Cloner/copier sans Library, importer, compiler ; construire et lancer ; tester réglage de résolution et Quit | Dépendances restaurées, scène principale lancée, UI/rendu/son présents ; Quit ferme le build | Import propre, lancement standalone, réglage graphique et fermeture | `GraphicsQualityController`, `MenuController`, configuration Packages/ProjectSettings | M à exécuter ; aucun build validé |

## Diagnostics existants

Les classes `Phase2PlayChecks`, `ColorCipherPlayChecks`, `ChessboardPlayChecks`, `LostMasterpiecePlayChecks`, `FrozenTimePlayChecks`, `Phase7PlayChecks`, `ChestLidPlayChecks`, `PianoRelocationPlayChecks` et les `Keeper*PlayChecks` existent dans les sources. Elles demandent Play Mode et certaines attendent explicitement une variable `Continue` pour poursuivre après une capture. D'autres lisent des fixtures dans `Captures`. Elles doivent être utilisées sur une session de test, en connaissant leurs préconditions et les éventuelles modifications temporaires de préférences. `Phase7PlayChecks` contient notamment des attentes d'introduction sans clip, à réexaminer avec les enregistrements actuels ; ne pas déclarer un échec ou un succès global sans examiner ces hypothèses.

## Montage conseillé

Présenter accueil/aide et réglages, introduction, exploration et pause, puis piano → carnet → échiquier → clé/coffre/tableau → loupe/livre/montre → cadenas → porte → victoire. Ajouter une courte séquence distincte pour les garde-fous, les avertissements, la défaite et le redémarrage. Garder au moins une erreur représentative par type de validation. Conclure la vidéo par l'état des tests réellement exécutés et les limites rencontrées.
