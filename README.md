# Vintage Secret Room

## 1. Présentation et contexte

Vintage Secret Room est un jeu d'évasion en 3D développé sous Unity et C#. Le joueur explore une pièce au mobilier ancien, consulte des indices et résout cinq énigmes pour ouvrir la sortie avant la fin du compte à rebours. Le projet constitue un support de remise académique en programmation avancée C#/Unity. Le crédit affiché dans l'introduction est « Firdaous Bakkali ».

Ce document décrit le code et les configurations présents dans le projet. Une fonctionnalité implémentée n'est pas automatiquement une fonctionnalité validée en jeu. Lors de la préparation du 16 décembre 2026, Unity a refusé le démarrage batch faute de licence valide, avant compilation. Les contrôles statiques et leurs limites figurent dans [le rapport de validation](docs/VALIDATION_REPORT.md) ; les essais à filmer sont décrits dans [le guide vidéo](docs/VIDEO_TESTING_GUIDE.md).

Les captures fournies pour cette documentation illustrent l'introduction, les cinq énigmes et la fin d'une partie. Elles montrent les états affichés lors de cette démonstration ; elles ne remplacent pas les résultats détaillés des tests du projet.

![Introduction de Vintage Secret Room avec le décor du salon, le crédit de création et le dialogue du Keeper](docs/images/intro.png)

*Vue d'ensemble de la pièce pendant l'introduction, avec le portrait du Keeper, ses sous-titres et le bouton permettant de passer la séquence.*

## 2. Objectifs

- Construire une expérience d'exploration à la première personne dans un décor vintage.
- Relier observation, collecte, manipulation d'objets et résolution d'énigmes.
- Centraliser les états de partie, la progression et les interactions.
- Présenter des retours visuels, sonores et narratifs cohérents avec la progression.
- Fournir un projet Unity transférable avec ses assets, métadonnées, packages et réglages.

## 3. Technologies et outils

| Élément | Version/configuration constatée | Usage |
|---|---|---|
| Unity Editor | **6000.6.4f1**, révision `12bfff696524` | Version de référence dans `ProjectSettings/ProjectVersion.txt` |
| C# / MonoBehaviour | Sources dans `Assets/_Project` | Logique de jeu et composants |
| HDRP | `17.6.0` | Pipeline de rendu et profils graphiques |
| Input System | `1.20.0` | Clavier, souris, interaction UI |
| Unity UI / TextMesh Pro | UGUI `2.6.0` et ressources TMP | Menus, inventaire, énigmes, dialogues |
| AudioSource / AudioMixer | Composants Unity | Piano, effets, ambiance et narration |
| glTFast | `6.21.0` | Dépendance d'import glTF |
| Unity Test Framework | `1.8.0` | Dépendance installée, sans suite NUnit identifiée dans Assets |
| Git | Outil disponible localement | Préparation de la publication ; dépôt initial absent |

`Packages/manifest.json` et `Packages/packages-lock.json` sont conservés intégralement. Le manifeste inclut aussi URP 17.6.0, Cinemachine 6.6.0, AI Navigation 2.0.14, Timeline 6.6.0, Visual Scripting 1.9.12, les intégrations IDE, Unity AI Assistant 2.22.0-pre.1 et Inference 2.6.1. Leur présence ne prouve pas leur utilisation par la logique du jeu. Newtonsoft JSON est notamment utilisé par les outils de diagnostic et fourni transitivement. Le package Git `com.coplaydev.unity-mcp` référence `main` ; sa révision résolue est inscrite dans le verrou de packages. Ces dépendances n'ont pas été retirées.

## 4. Exigences fonctionnelles observées

| Référence | Comportement implémenté |
|---|---|
| EF01 | Afficher accueil, aide, réglages et introduction pouvant être passée |
| EF02 | Explorer en vue subjective avec collisions et sélectionner un objet dans l'axe du regard |
| EF03 | Ouvrir des inspections avec transition de caméra et bloquer le déplacement pendant une interface modale |
| EF04 | Résoudre piano, couleurs, échecs, tableau et montre ; enregistrer un chiffre par énigme |
| EF05 | Collecter clé, fragments et loupe ; consulter l'inventaire et restaurer le tableau |
| EF06 | Gérer une durée initiale de 900 s et une pénalité de cadenas de 15 s |
| EF07 | Fournir narration, sous-titres, indices contextuels et avertissements temporels |
| EF08 | Déverrouiller le cadenas après les cinq énigmes, ouvrir la porte et franchir le seuil |
| EF09 | Présenter victoire/défaite, redémarrage et retour au menu |
| EF10 | Enregistrer les préférences audio, graphiques, de sous-titrage et de sensibilité |

## 5. Étapes détaillées de l'implémentation présente

L'ordre suivant explique la construction technique à partir des fichiers présents ; il ne prétend pas reconstituer un historique Git absent.

1. **Décor et rendu.** La scène principale assemble le pack de salon vintage ZNS3D, des modèles complémentaires et les éléments propres au projet. Les matériaux, textures, meshes, éclairages et volumes sont conservés avec leurs `.meta`. Les profils graphiques relient pipeline HDRP, volume et budget d'ombres.
2. **Exploration.** `VintageFirstPersonController` récupère un `CharacterController`, lit les touches avec Input System, lisse la vitesse, applique la gravité et limite l'angle vertical de la caméra. `PlayerInteractor` lance un raycast depuis la caméra et affiche le texte de l'`Interactable` rencontré.
3. **Inspections.** `GameplaySession` mémorise position, rotation et champ de vision de la caméra avant une inspection. Une coroutine interpole la vue vers un repère `closeup`, puis la restaure à la fermeture. La session expose l'énigme actuellement active.
4. **Piano et carnet.** Des touches cliquables transmettent les notes au piano ; le carnet propose quatre réponses de couleur. Les résultats sont enregistrés par `PuzzleProgressManager`.
5. **Échiquier.** Une grille 8×8, des coordonnées et un validateur de déplacement distinguent sélection, coup autorisé et solution de l'épreuve. Une coroutine anime le cavalier.
6. **Tableau et collecte.** Les objets collectables alimentent `InventoryManager`. Une clé autorise l'ouverture du coffre à couvercle ; un fragment caché devient disponible. Trois emplacements vérifient les identifiants des fragments et animent leur placement.
7. **Temps figé.** Le livre, la loupe et la montre partagent `FrozenTimePuzzle`. L'interface de loupe révèle le texte dans une zone mobile ; les commandes de montre ajustent les aiguilles puis valident l'heure.
8. **Boucle de partie.** `GameManager` lie les cinq résultats, le compte à rebours, les inspections, la pause, la sortie et les écrans terminaux. `FinalPadlockPuzzle` contrôle cinq molettes et exige à la fois le code et les cinq succès.
9. **Présentation.** Les classes UI créent les panneaux et boutons à l'exécution. Le narrateur gère une file prioritaire d'événements, le présentateur du Keeper affiche portrait et texte progressif, et le directeur audio adapte les volumes et la tension.
10. **Maintenance.** Les scripts `Editor` et `Diagnostics` contiennent les outils d'installation, d'audit et de régression des étapes précédentes. Ils sont conservés ; les commandes d'installation peuvent modifier la scène et ne sont pas nécessaires pour lancer la version existante.

## 6. Architecture technique

```mermaid
flowchart TD
    Inputs[Clavier et souris] --> Player[VintageFirstPersonController]
    Inputs --> Interactor[PlayerInteractor]
    Interactor --> Objects[Interactable et objets spécialisés]
    Objects --> Session[GameplaySession]
    Session --> UI[VintageUI et panneaux d'inspection]
    Session --> Camera[Caméra et repères closeup]
    Objects --> Puzzles[Cinq énigmes]
    Puzzles --> Progress[PuzzleProgressManager]
    Collect[CollectibleItem et coffre] --> Inventory[InventoryManager]
    Inventory --> Puzzles
    Progress --> Game[GameManager]
    Game --> Timer[CountdownTimer]
    Game --> Menus[MenuController et GameHUDController]
    Game --> Narrator[NarratorManager]
    Hints[ContextualHintDirector] --> Narrator
    Voices[NarratorVoiceLibrary] --> Narrator
    Narrator --> Keeper[KeeperDialoguePresenter et AudioTimedTypewriter]
    Game --> Audio[AudioDirector]
    Settings[GameSettings et PlayerPrefs] --> Audio
    Settings --> Graphics[GraphicsQualityController]
    Progress --> Lock[FinalPadlockPuzzle]
    Lock --> Door[EscapeDoorController]
    Door --> Threshold[EscapeThreshold]
    Threshold --> Game
```

Le projet utilise une architecture de composants avec des références Inspector, des événements C# et des gestionnaires de session. Les récompenses et objets restent en mémoire pendant la partie ; seules les préférences sont persistées. `GameManager.Active` fournit un accès statique au gestionnaire actif, sans sauvegarde de progression entre deux chargements de scène.

## 7. Organisation des scènes et des fichiers

```text
Assets/
  _Project/
    Scenes/VintageRoom_Main.unity
    Scripts/{Player,Interaction,Managers,Puzzles,Diagnostics,Editor}/
    UI/                         # UI principale, parties partial et narrateur
    Prefabs/                    # Piano, lettre, carnet, bibliothèque de modèles
    Models/ Meshes/ Materials/ Textures/ Audio/ Animations/ Settings/
  ZNS3D/                        # Décor et scènes de démonstration du pack
  Same Gev Dudios/               # Pack de robots et sa scène de démonstration
  HDRPDefaultResources/ Settings/ TextMesh Pro/ TutorialInfo/ Scenes/
Packages/                       # Manifeste et verrou des dépendances
ProjectSettings/                # Réglages Unity nécessaires au transfert
docs/                           # Guide vidéo, audit et résultats statiques
tools/Validate-Submission.ps1    # Audit statique reproductible
```

Le profil de build actuel active, dans cet ordre :

1. `Assets/_Project/Scenes/VintageRoom_Main.unity` : scène principale de l'expérience.
2. `Assets/Scenes/SampleScene.unity` : scène supplémentaire du projet, conservée pour ne pas modifier la configuration existante ; sa nécessité pour le livrable final reste à vérifier.

Les scènes de démonstration `ZNS3D/Vintage Living Room Game Pack/Demo/Demo_Scene.unity`, `All_Prefabs.unity` et `Same Gev Dudios/Sci-Fi Robots Bundle/Scenes/Demo.unity` restent disponibles sans être activées dans ce profil de build.

La scène principale comporte notamment `Gameplay`, `GameplayCamera`, `LostMasterpiecePuzzle_Root`, `PaintingAssembly_Root`, `AntiqueChest_Root`, `FrozenTimePuzzle_Root`, `MysteriousBook_Root`, `AntiqueWatch_Root`, `MagnifyingGlass_Root`, `FinalEscape_Root`, `FinalPadlock_Root` et `EscapeCameraTarget`. Des caméras et objets issus du décor sont également sérialisés : un nom dans le YAML ne démontre pas qu'un objet est actif en jeu. Les préfabriqués `SilentMelodyPiano`, `SecretMelodyLetter` et `ColorCipherSketchbook` regroupent les premières interactions. Les autres assemblages sont en partie configurés directement dans la scène.

## 8. Principaux scripts C# et responsabilités

Les scripts de jeu sont dans `Assets/_Project/Scripts/`, les scripts d'interface dans `Assets/_Project/UI/`. L'inventaire exhaustif des fichiers figure dans [STATIC_VALIDATION.json](docs/STATIC_VALIDATION.json).

| Groupe | Scripts | Responsabilité |
|---|---|---|
| Joueur | `VintageFirstPersonController` | Déplacement, gravité, orientation, verrouillage des commandes |
| Interaction | `Interactable`, `PlayerInteractor` | Contrat abstrait, portée et sélection par raycast |
| Session | `GameplaySession`, `GameManager`, `CountdownTimer`, `GameplayClock` | Modales, caméra, états et temps |
| Données de partie | `PuzzleProgressManager`, `InventoryManager` | Dictionnaire de chiffres, collections, fragments placés |
| Piano | `SilentMelodyPiano`, `PianoKey`, `SecretLetter` | Mélodie, animation/son des touches et indice |
| Couleurs | `ColorCipherPuzzle` | Choix et validation de couleur |
| Échecs | `ChessboardPuzzle`, `ChessboardGrid`, `ChessSquare`, `ChessPiece`, `ChessMoveValidator`, `ChessClue` | Grille, coordonnées, coups, animation et indice |
| Tableau | `LostMasterpiecePuzzle`, `PaintingSlot`, `PaintingFragment`, `MasterpieceClue` | Reconstruction et données des fragments |
| Objets | `CollectibleItem`, `AntiqueChestInteraction` | Collecte, clé, couvercle et fragment caché |
| Montre | `FrozenTimePuzzle`, `FrozenTimeInspection`, `WatchHandController`, `WatchTimeValidator`, `MagnifyingGlassInspection` | Livre, loupe, réglage et validation de l'heure |
| Sortie | `FinalPadlockPuzzle`, `EscapeDoorController`, `EscapeThreshold` | Code, anse, battants et franchissement |
| Narration | `NarratorManager`, `NarratorVoiceLibrary`, `ContextualHintDirector` | Bibliothèque ScriptableObject, priorités, conditions et indices |
| Son et préférences | `AudioDirector`, `GameSettings` | Mixage, tension et sérialisation JSON des préférences |
| Graphismes | `VintageGraphicsProfile`, `GraphicsQualityController` | Profils HDRP et réglages appliqués |
| Interface | `VintageUI` et ses parties `Padlock`, `Masterpiece`, `FrozenTime` | Construction et actualisation des inspections |
| Présentation | `MenuController`, `GameHUDController`, `KeeperDialoguePresenter`, `AudioTimedTypewriter` | Menus, HUD, portrait, pages et progression du texte |
| Outils | `*Setup`, `*Maintenance`, `*Fix`, `*PlayChecks`, `PerformanceProbe`, `Phase7Capture` | Installation, maintenance, mesures et diagnostics de développement |

## 9. Interactions entre GameObjects, composants et scripts

Un objet interactif possède un collider et un composant dérivé d'`Interactable`. Le raycast du joueur sélectionne le premier objet rencontré dans la portée autorisée : les obstacles peuvent donc bloquer une interaction. La touche E appelle `Interact(GameplaySession)`.

Une inspection utilise le `Transform` de cadrage configuré dans l'Inspector. La session désactive le contrôleur, libère le curseur et affiche le panneau correspondant. Les clics sur le monde utilisent des raycasts ; les scripts piano, échecs et tableau vérifient aussi le survol d'un élément UI pour éviter les clics traversants. Certains colliders d'inspection sont temporairement désactivés puis réactivés à la fermeture.

Une réussite appelle `PuzzleProgressManager.Complete(id, digit)`. Le dictionnaire empêche une seconde attribution pour le même identifiant ; l'événement `PuzzleCompleted` informe le gestionnaire de partie et la présentation. Les objets collectés déclenchent l'événement `InventoryManager.Changed`. Le cadenas consulte la progression globale avant de s'ouvrir ; la porte consulte le cadenas ; le seuil vérifie la présence du contrôleur du joueur avant de déclencher l'évasion.

Les références publiques ne sont pas toutes optionnelles. Leur validité dépend des affectations Inspector et de l'import Unity. Les contrôles textuels de GUID ne remplacent pas une inspection des composants dans l'éditeur.

## 10. Concepts C# et Unity effectivement utilisés

- Héritage et polymorphisme : classe abstraite `Interactable`, implémentations spécialisées.
- Encapsulation : propriétés à setter privé, listes exposées en lecture seule, classes `sealed`.
- Énumération des états : `GameState` ; transitions contrôlant les entrées et les menus.
- Événements et délégués : `Action`, abonnements/désabonnements aux changements de progression et d'état.
- Collections génériques et LINQ : `Dictionary`, `HashSet`, `List`, filtrage du catalogue et de la narration.
- Coroutines et interpolation : caméra, touches, cavalier, fragments, couvercle, molettes et porte.
- Cycle de vie Unity : `Awake`, `Start`, `Update`, `LateUpdate`, `OnDestroy`, `OnDisable`.
- Composition de composants : `GetComponent`, `GetComponentInParent`, `RequireComponent`, références sérialisées et masques de couches.
- Physique : `CharacterController`, colliders, raycasts, triggers et synchronisation des transformations.
- Données : `ScriptableObject`, attributs Inspector, JSON avec `JsonUtility`, `PlayerPrefs`.
- UI : Canvas, RectTransform, boutons, sliders, TextMesh Pro et classes `partial` pour `VintageUI`.
- Compilation conditionnelle : diagnostics sous `UNITY_EDITOR`, outils dans les dossiers `Editor`.

## 11. Fonctionnalités détaillées

### Accueil, introduction et commandes

L'accueil propose `New Game`, `How to Play`, `Settings` et `Quit Game`. L'introduction déclenche les événements `INTRO_01` et `INTRO_02` ; un bouton permet de la passer. Le compteur démarre à la fin de l'introduction. Dans l'éditeur, quitter affiche une information ; `Application.Quit()` est réservé au jeu compilé.

| Commande | Action |
|---|---|
| WASD ou ZQSD | Déplacement ; pas de saut implémenté dans le contrôleur |
| Souris | Orientation en exploration, sélection pendant les inspections |
| E | Examiner ou collecter l'objet visé |
| Tab | Ouvrir/fermer l'inventaire si l'état le permet |
| Échap | Fermer une inspection ; ouvrir/revenir de la pause selon l'état |

### Silent Melody — piano et lettre

La lettre fournit l'indice de la mélodie. Les touches du piano peuvent être cliquées en inspection et jouent leur échantillon s'il est affecté. La séquence attendue est **C, E, G, D**. Une erreur affiche un retour, compte une tentative puis efface la phrase après un délai. La réussite fournit le premier chiffre **7**. Le déplacement du joueur est bloqué pendant le gros plan et la caméra revient à sa position à la fermeture.

![Piano de la première énigme avec l'invite à appuyer sur E pour jouer](docs/images/enigme-1.png)

*Le piano dans le décor : l'invite d'interaction apparaît lorsque le joueur le vise. Le HUD affiche le temps restant et les cinq emplacements de chiffres.*

### Color Cipher — carnet de couleurs

Le carnet expose une étude botanique et un échantillon peint dans l'interface. Les choix reconnus sont Red, Blue, Yellow et Green. **Blue** est la réponse codée : elle fournit le deuxième chiffre **4**. Les autres choix reconnus donnent un retour d'erreur et augmentent les tentatives. Il ne s'agit pas d'une analyse automatique des couleurs de l'image.

![Carnet Color Cipher montrant une illustration de fleurs bleues et quatre réponses de couleur](docs/images/enigme-2.png)

*L'inspection du carnet présente l'illustration et les choix Red, Blue, Yellow et Green. Sur cette capture, le premier chiffre a déjà été obtenu.*

### Chessboard Secret — cavalier

Le joueur consulte l'indice, sélectionne le cavalier blanc en **C3**, puis choisit une case. Le validateur accepte les mouvements en L à l'intérieur de l'échiquier. L'unique solution de cette épreuve est **C3 → E2**, avec une règle supplémentaire de protection à proximité du roi indiquée par le parchemin. Un autre coup en L anime le cavalier puis le ramène au départ. La réussite masque la menace et fournit le troisième chiffre **2**. Le code ne constitue pas un moteur complet de règles d'échecs.

![Échiquier en inspection avec le cavalier sélectionné et les cases de destination mises en évidence](docs/images/enigme-3.png)

*La vue rapprochée permet de sélectionner le cavalier puis une destination. Le message inférieur confirme la sélection et rappelle de choisir une case marquée.*

### Lost Masterpiece — clé, coffre, fragments et tableau

L'inventaire enregistre les objets par identifiant. Les fragments sont présentés dans un ordre mélangé. Le coffre refuse l'ouverture sans la clé ; avec elle, son couvercle pivote et rend accessible un fragment caché. L'ancien cabinet est conservé dans l'assemblage, sans utiliser son ancien mouvement de tiroir pour l'ouverture actuelle.

Le joueur collecte les trois fragments, ouvre le cadre, sélectionne un fragment disponible et clique l'emplacement correspondant. Un mauvais emplacement ne consomme pas le fragment ; un emplacement déjà rempli refuse un second placement. Chaque bonne association anime la pièce et l'enregistre comme placée. Trois placements fournissent le quatrième chiffre **9** et un effet de restauration.

![Fragment de tableau près du gramophone avec une invite de collecte](docs/images/enigme-4-1.png)

*Un fragment est repérable dans le salon et peut être collecté avec E.*

![Fragment sur une étagère et message indiquant deux fragments collectés sur trois](docs/images/enigme-4-2.png)

*Le message « Painting fragment collected. 2/3 » indique l'avancement de la collecte.*

![Clé ancienne près du téléviseur avec une notification de collecte](docs/images/enigme-4-4.png)

*La clé ancienne est associée à l'ouverture du coffre ; la capture affiche sa notification de collecte.*

![Coffre ouvert contenant un fragment de tableau accessible à la collecte](docs/images/enigme-4-3.png)

*Le coffre ouvert laisse apparaître le fragment caché et son invite d'interaction.*

![Interface de restauration avec trois fragments disponibles, un cadre vide et un message de mauvais placement](docs/images/enigme-4-5.png)

*Les trois fragments sont disponibles dans l'interface. Cette capture montre un placement refusé : « This fragment does not fit here. », avec aucun emplacement encore restauré.*

### Frozen Time — livre, loupe et montre

La loupe est un objet de l'inventaire. Dans le livre, l'activation de la lentille exige sa collecte ; elle révèle une inscription en suivant la souris dans les limites de la page. Le texte indique **6 h 15**. Les commandes de montre changent l'heure d'une unité et les minutes par pas de cinq, avec animation des aiguilles. La confirmation d'une heure incorrecte donne un retour d'erreur ; **6:15** fournit le cinquième chiffre **6**. La lecture de l'indice sert au suivi contextuel, mais `Confirm()` valide l'heure sans exiger explicitement `ClueRead` : ne pas présenter la lecture comme une condition technique de réussite.

![Livre mystérieux posé sur une table avec l'invite à l'examiner](docs/images/enigme-5.png)

*Le livre mystérieux constitue le support de l'indice de l'heure à retrouver.*

![Inscription du livre révélée dans la lentille de la loupe](docs/images/enigme-5-2.png)

*L'inspection du livre propose l'utilisation de la loupe ; la lentille révèle une partie de l'inscription.*

![Montre en inspection avec commandes des aiguilles et retour indiquant une heure incorrecte](docs/images/enigme-5-3.png)

*Les boutons ajustent les heures et les minutes avant confirmation. La capture montre une tentative incorrecte, signalée par « Time remains frozen. Look closer at the clue. ».*

### Compte à rebours, pause et défaite

La scène configure **900 secondes**. Le compteur continue pendant les énigmes et l'inventaire. La vraie pause suspend son avancement ; fermer une inspection avec Échap rend d'abord la main à l'exploration. Des événements narratifs sont prévus à 5 minutes, 2 minutes, 1 minute, 30 secondes et 10 secondes restantes. À zéro, la partie annule les inspections, bloque les entrées et affiche la défaite. Le temps restant est borné à zéro.

### Narration, Keeper et ambiance

`NarratorVoiceLibrary` contient les entrées d'événements et leurs clips. `OriginalDialogueScripts.json` conserve les textes sources des 32 dialogues. Le narrateur filtre les événements selon l'état et la progression, applique priorités, délais et prévention des doublons. Les avertissements urgents peuvent interrompre une réplique ; le code permet la reprise de certaines répliques essentielles au moyen de la position audio. Sans clip, une entrée utilise une durée de lecture textuelle ; l'affichage des sous-titres exige une entrée marquée comme vérifiée.

`KeeperDialoguePresenter` présente le portrait et le texte ; `AudioTimedTypewriter` répartit son affichage selon le temps et les pages. Les indices contextuels ciblent une énigme rencontrée et non résolue, selon les objets manquants et le temps sans progrès. Le directeur audio diminue la musique pendant la parole, fait évoluer la tension et prévoit un battement de cœur pendant la dernière minute. L'écoute, la synchronisation et la lisibilité exigent une validation manuelle.

### Cadenas, porte et victoire

Les cinq molettes composent **74296**, dans l'ordre piano, couleurs, échecs, tableau, montre. La confirmation exige aussi les cinq énigmes résolues ; connaître le code seul ne suffit pas. Un refus retire **15 secondes**, y compris si le code est correct avant la fin des énigmes. La réussite anime l'anse. Le joueur ferme l'inspection, actionne la porte et franchit son seuil ; ouvrir la porte seul ne termine pas la partie. Le franchissement arrête le compteur, lance une transition de caméra et conduit à la victoire.

![Porte de sortie et cadenas avec cinq énigmes terminées et les chiffres 7, 4, 2, 9 et 6 affichés dans le HUD](docs/images/end-game.png)

*Les cinq énigmes sont indiquées comme terminées. Le joueur peut examiner le mécanisme final sur la porte.*

![Cadenas déverrouillé avec l'anse relevée et la combinaison 74296 dans l'interface](docs/images/end-game-2.png)

*Le cadenas est ouvert ; le message « The padlock opens. The door awaits. » invite à poursuivre vers la sortie.*

![Écran de victoire Escape successful avec le bilan de la partie et les boutons Play Again et Main Menu](docs/images/end-game-3.png)

*L'écran de victoire fourni affiche cinq énigmes résolues sur cinq, quatre tentatives incorrectes, un temps de réalisation de 06:55 et 08:06 restantes. Ces valeurs correspondent à la partie illustrée.*

### Réglages, bilan et nouvelle partie

Les réglages couvrent volume général, narrateur, musique, effets, sensibilité, sous-titres, profils LOW/MEDIUM/HIGH et limite 30/60 FPS. `GameSettings` utilise `PlayerPrefs` et un objet JSON ; les préférences sont rechargées au démarrage. Le contrôleur graphique applique les assets HDRP, volumes et ombres ; la résolution d'affichage n'est changée que dans le jeu standalone. Le bilan affiche temps écoulé, temps restant, énigmes résolues et tentatives incorrectes. Rejouer ou revenir à l'accueil recharge la scène et réinitialise la progression.

## 12. Installation et exécution

1. Installer Unity Hub et activer une licence permettant d'ouvrir **Unity 6000.6.4f1**. Installer le module de build correspondant à la plateforme choisie si un exécutable est demandé.
2. Cloner le dépôt publié lorsqu'il est disponible, ou copier le projet complet. Conserver au minimum `Assets` avec tous ses `.meta`, `Packages` et `ProjectSettings`. Ne pas déplacer isolément les fichiers de modèles hors de leur arborescence.
3. Ajouter le dossier contenant ces trois répertoires à Unity Hub et l'ouvrir avec la version indiquée. Laisser Unity recréer `Library` et restaurer les packages. La dépendance Git unity-mcp exige Git et un accès au dépôt distant ; les dépendances Unity nécessitent l'accès au registre approprié.
4. Ouvrir `Assets/_Project/Scenes/VintageRoom_Main.unity`. Attendre la fin de l'import et de la compilation, puis examiner la Console. Ne pas relancer les commandes `Install`, `Apply`, `Build` ou `Setup` des anciens outils pour jouer.
5. Lancer Play, cliquer `New Game`, écouter ou passer l'introduction, puis suivre les commandes ci-dessus.
6. Pour produire un exécutable : utiliser le profil de build Unity, vérifier que la scène principale est en première position, choisir la plateforme et lancer Build. Le deuxième emplacement actuel contient `SampleScene` ; vérifier sa pertinence avant la remise d'un exécutable. Aucun build réussi n'est attesté ici.

Le rendu utilise HDRP ; la compatibilité et les performances doivent être mesurées sur l'ordinateur de démonstration. Aucune cible mobile/WebGL ou configuration matérielle minimale validée n'est revendiquée.

## 13. Méthodologie de test

La validation comporte trois niveaux distincts :

1. **Audit statique exécuté** : lecture du code et des paramètres ; analyse des GUID d'assets et des packages installés ; recherche de composants scripts absents, de références locales introuvables, de métadonnées incohérentes, de fichiers volumineux et de secrets potentiels. Reproduction depuis la racine : `powershell -NoProfile -ExecutionPolicy Bypass -File tools/Validate-Submission.ps1`. Le script écrit `docs/STATIC_VALIDATION.json` sans modifier les assets.
2. **Compilation et tests automatisés Unity tentés** : commande batch EditMode, interrompue avant compilation pour absence de licence. Aucune méthode `[Test]` ou `[UnityTest]` n'a été repérée dans les sources Assets. Les `*PlayChecks` existants sont des pilotes de diagnostic manuels en Play Mode, avec des pauses de capture et parfois des préconditions historiques ; ils ne constituent pas une suite NUnit lancée automatiquement par cette commande.
3. **Validation manuelle à exécuter** : parcours du [guide vidéo](docs/VIDEO_TESTING_GUIDE.md), essais des erreurs et de la défaite, contrôle audio et graphique, puis ouverture depuis un clone propre. Chaque résultat doit être enregistré avec date, version Unity et preuve vidéo.

Les anciens fichiers `Captures` constituent des traces historiques ; leur présence ne prouve pas une réexécution réussie sur l'état livré. Deux fichiers de préparation lus par les diagnostics sont explicitement conservés dans la sélection Git : `Captures/Phase6/access-routes.json` et `Captures/PianoRelocation/before-state.json`.

## 14. Résultats et limites connues

Le code, la scène principale et les ressources de cinq énigmes, de la sortie et de la présentation sont présents. Les valeurs de solution et les conditions décrites ci-dessus ont été lues dans les sources. Les résultats chiffrés des contrôles de références sont fournis dans [le rapport](docs/VALIDATION_REPORT.md), avec les anomalies qui restent à examiner.

La compilation, l'exécution en Play Mode, un build standalone et une ouverture sur un autre ordinateur ne sont pas validés pendant cette préparation : le démarrage batch est bloqué par la licence. Une référence GUID résolue ne prouve ni la validité d'un sous-asset importé ni la bonne configuration de tous les champs Inspector. Les assets sans référence sérialisée directe et les scènes de packs restent conservés, car des références indirectes, des chargements `Resources.Load`, des outils d'éditeur ou des usages futurs sont possibles.

Les énigmes sont des épreuves écrites à l'avance : solutions fixes, règles d'échecs limitées et absence de sauvegarde de partie. Le jeu et ses dialogues sont principalement en anglais ; cette documentation est en français. Les ressources tierces restent soumises à leurs conditions d'origine ; aucune licence globale de redistribution n'est inventée ici.

## 15. Remise et traçabilité

Voir [SUBMISSION_CHECKLIST.md](docs/SUBMISSION_CHECKLIST.md) pour les fichiers préparés, les opérations de nettoyage, les vérifications restantes et l'état de publication. Le dossier initial ne contenait ni `.git`, ni branche, ni remote : le lien GitHub, la branche et le hash devront correspondre à la publication réellement effectuée, et ne sont pas déduits du nom du projet.

## 16. Conclusion

Vintage Secret Room relie exploration à la première personne, cinq mécanismes d'énigmes, collecte, narration et sortie chronométrée au moyen de composants Unity et d'événements C#. La préparation académique documente les comportements présents et fournit un parcours de démonstration vérifiable. La qualification finale du jeu requiert encore l'ouverture dans un éditeur licencié, l'exécution du parcours et la validation du transfert sur une autre machine.
