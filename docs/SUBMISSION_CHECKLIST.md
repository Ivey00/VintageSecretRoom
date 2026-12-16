# Suivi de remise académique

Préparation : 16 décembre 2026.

## Architecture et fonctions présentes

Le contrôleur du joueur et l'interacteur sélectionnent les composants `Interactable`. `GameplaySession` gère les inspections et la caméra. Les cinq énigmes partagent `PuzzleProgressManager` et l'inventaire. `GameManager` relie états, timer, cadenas et sortie ; les menus, le HUD, le Keeper et le son réagissent aux événements. Les réglages sont enregistrés dans PlayerPrefs ; la progression de partie reste en mémoire.

Fonctions recensées : accueil, aide, introduction, exploration, collisions, raycast d'interaction, inspections, piano/lettre, carnet de couleurs, cavalier/indice, collecte et inventaire, clé/coffre, restauration du tableau, loupe/livre/montre, compte à rebours, pause, narration et sous-titres progressifs, indices contextuels, ambiance et tension audio, réglages persistants, cadenas à cinq chiffres, porte, seuil d'évasion, victoire, défaite, bilan, rejouer et retour au menu.

## Fichiers préparés

| Action | Fichiers | Motif |
|---|---|---|
| Création | `README.md` | Documentation académique détaillée en français |
| Création | `docs/VIDEO_TESTING_GUIDE.md` | 30 tests ordonnés avec conditions, actions, résultats attendus, preuves vidéo, scripts et statuts réels |
| Création | `docs/VALIDATION_REPORT.md` | Audit, résultats, anomalies et limites d'exécution |
| Création | `docs/STATIC_VALIDATION.json` | Résultats statiques et inventaire exhaustif des scripts |
| Création | `docs/SUBMISSION_CHECKLIST.md` | Traçabilité de la remise |
| Création | `tools/Validate-Submission.ps1` | Contrôle statique reproductible, sans modification des assets |
| Création | `.gitignore` | Exclusion des caches, sorties, réglages locaux et fichiers de secrets courants |
| Suppression locale | `Assembly-CSharp.csproj`, `Assembly-CSharp-Editor.csproj`, `VintageSecretRoom.slnx` | Fichiers IDE régénérables |
| Conservation explicite dans Git | `Captures/Phase6/access-routes.json`, `Captures/PianoRelocation/before-state.json` | Fixtures lues par des diagnostics existants |
| Conservation sans modification | Tous les fichiers existants sous `Assets`, `Packages`, `ProjectSettings` | Préserver le jeu, ses références et ses dépendances |
| Conservation locale hors Git | `Library`, `Temp`, `Logs`, `UserSettings`, `.vscode`, `Backups`, autres `Captures` | Éviter la publication de caches et préserver les traces historiques sur disque |

Le dépôt n'existait pas initialement : tous les fichiers sélectionnés apparaissent comme ajouts dans le premier commit. Cela ne signifie pas que les sources de gameplay ont été réécrites.

## Checklist

- [x] Examiner la structure, la version Unity, les scènes, scripts, préfabs et dépendances.
- [x] Vérifier l'absence initiale de dépôt et obtenir l'instruction de le créer.
- [x] Préserver les sources de gameplay, paramètres, assets et métadonnées.
- [x] Retirer les fichiers IDE générés et exclure les caches de la publication.
- [x] Documenter les cinq énigmes et les fonctions transversales à partir du code.
- [x] Fournir un schéma Mermaid et une cartographie des responsabilités.
- [x] Préparer les tests vidéo et distinguer analyse statique/exécution.
- [x] Contrôler les GUID et identifiants locaux ; consigner les anomalies préexistantes.
- [x] Rechercher les secrets potentiels et les fichiers volumineux.
- [x] Tenter le lancement batch pour compilation/tests ; documenter le blocage de licence.
- [x] Créer le dépôt GitHub privé `Ivey00/VintageSecretRoom`.
- [ ] Valider compilation/import dans un éditeur licencié.
- [ ] Examiner/corriger dans Unity les références externes non résolues.
- [ ] Exécuter et dater les tests manuels, puis enregistrer la vidéo.
- [ ] Produire et tester un build standalone.
- [ ] Vérifier un clone sur un autre ordinateur et l'accès du jury.

## Publication

URL : **https://github.com/Ivey00/VintageSecretRoom**. Visibilité : **privée**. Branche préparée : **main**.

Message de commit demandé :

```text
chore: prepare Vintage Secret Room for final academic submission
```

Le hash et la confirmation du push sont à vérifier dans l'historique Git et le rapport final de l'exécution. Un commit ne peut pas inclure son propre hash. La publication ne certifie pas la réussite des tests Unity encore bloqués.
