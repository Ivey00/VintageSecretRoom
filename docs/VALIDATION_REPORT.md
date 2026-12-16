# Rapport d'audit et de validation

Date : 16 décembre 2026. Périmètre : projet local VintageSecretRoom, Unity 6000.6.4f1. Ce rapport distingue présence du code, contrôle statique et exécution réelle.

## État initial et conservation

Le dossier initial ne contenait aucun dépôt Git accessible, branche, remote ou historique. L'utilisateur a ensuite demandé la création du dépôt. Un dépôt local a été initialisé sur `main` et le dépôt **privé** `https://github.com/Ivey00/VintageSecretRoom` a été créé sur le compte authentifié Ivey00. Aucun historique préexistant n'a été réécrit et aucun force-push n'est nécessaire.

Aucun fichier dans `Assets`, `Packages` ou `ProjectSettings` n'a été modifié ou supprimé par cette préparation. Les scènes, préfabs, GUID, `.meta`, références Inspector, paramètres de rendu, textes, enregistrements et dépendances d'origine sont conservés. Les fichiers `.csproj` et `.slnx` générés à la racine ont été supprimés ; Unity les recrée. Les caches Unity et les sauvegardes historiques restent sur disque et sont exclus de Git.

## Inventaire et résultats statiques

Source reproductible : `tools/Validate-Submission.ps1`. Résultat détaillé : [STATIC_VALIDATION.json](STATIC_VALIDATION.json). L'outil analyse les références des fichiers YAML Unity et résout les GUID contre les métadonnées d'Assets et du cache des packages installé. Les sous-assets importés et les références contenues dans des formats binaires ne sont pas validés par cette méthode.

| Contrôle | Résultat constaté | Interprétation |
|---|---|---|
| Fichiers sous Assets, métadonnées incluses | 1 508 | Inventaire local |
| Sources C# | 76 | Inventaire complet dans le JSON |
| Scènes | 5 | Principale, SampleScene, deux scènes ZNS3D, une scène robots |
| Préfabs | 77 | Tous conservés |
| GUID dupliqués dans Assets | 0 | Aucun doublon détecté |
| Fichiers d'assets sans `.meta` | 0 | Aucun détecté |
| Sous-dossiers Assets sans `.meta` | 0 | Aucun détecté |
| Métadonnées orphelines | 0 | Aucune détectée |
| Références locales `fileID` introuvables dans scènes/préfabs YAML | 0 | Contrôle des identifiants locaux non nuls, sans vérifier les sous-assets externes |
| Associations fichier/GUID externe non résolues | **29** | Anomalies préexistantes, détail ci-dessous |
| Occurrences candidates de scripts absents dans le périmètre YAML | **23** | Inclut des réglages, assets de test et un identifiant Unity natif ; ce n'est pas 23 scripts de gameplay manquants |
| Candidats scripts absents dans les scènes/préfabs YAML | 0 | Les candidats concernent des `.asset`, un `.playable` et des réglages |
| Fichiers d'Assets d'au moins 100 MiB | 0 | Aucun détecté ; pas de conversion LFS imposée |
| Recherche initiale de secrets | 112 fichiers texte/configuration, 0 candidat | Motifs de clés, jetons et affectations suspectes ; ne constitue pas une garantie exhaustive |
| Recherche complémentaire | Aucun fichier correspondant | Signatures de clés privées, AWS, GitHub et OpenAI recherchées dans Assets, Packages, ProjectSettings, documentation et fixtures retenues, sans afficher de valeur sensible |

### GUID non résolus et impact possible

| Emplacement | Constat | Vérification restante |
|---|---|---|
| `Assets/_Project/Scenes/VintageRoom_Main.unity` et scène Demo ZNS3D | `6746693821b225441b934cdc0ac4a5ac` dans `m_Profile` d'un composant de ciel statique | Contrôler le profil d'éclairage/ciel dans l'Inspector et le rendu de la pièce |
| Profils `Global Volume Profile` et LOW/MEDIUM/HIGH du projet, profil Demo ZNS3D | `54a3a0570aebe8949bec4966f1376581` dans `hdriSky.m_Value` | Contrôler la cubemap HDRI et l'éclairage ; ne pas substituer une image arbitraire |
| Trois matériaux `Library_painted-wall-fragment-*.mat` | Trois GUID de ressources absents | Vérifier les textures et l'usage réel des matériaux |
| Trois préfabs `ModelLibrary/1-38mm (repaired)`, `2-38mm (repaired)`, `12-38mm (repaired)` | Trois GUID externes non résolus | Vérifier les objets sources et le rendu ; absence d'usage non démontrée |
| `Assets/Settings/DefaultVolumeProfile.asset` | Quatre GUID de scripts non résolus et cinq `m_Script: {fileID: 0}` ; des identifiants de classes de tests RenderPipelines sont sérialisés | Examiner ce profil hérité et sa sélection effective ; aucune suppression automatique |
| `Assets/Settings/PC_Renderer.asset` | Sept GUID non résolus | Contrôler la configuration URP héritée ; HDRP est configuré pour l'expérience, mais l'absence d'usage de ces réglages n'est pas prouvée |
| `Assets/TextMesh Pro/Resources/TMP Settings.asset` | Un GUID non résolu | Vérifier les ressources TMP, les polices et la Console après import |
| `Assets/ZNS3D/Prefabs/GameObjectTimeline.playable` | Quatre GUID de scripts non résolus, 12 occurrences ; objets nommés CinemachineShot et RecorderClip | Contrôler la timeline du pack et ses dépendances historiques avant tout usage |

Les 23 candidats de scripts se répartissent en 9 occurrences dans `DefaultVolumeProfile.asset`, 12 dans `GameObjectTimeline.playable`, une dans `ProjectAuditorSettings.asset` (`fileID: 0`) et une dans `PackageManagerSettings.asset` avec un GUID natif Unity `0000000000000000e000000000000000`. Cette dernière entrée n'est pas un script C# manquant dans Assets. Le rapport brut conserve les candidats pour permettre l'examen.

Ces anomalies préexistaient. Le transfert contient tous les assets présents localement, mais ne reconstitue pas les ressources déjà absentes avant préparation. Elles empêchent de déclarer le projet entièrement exempt de références manquantes. Aucune réparation de GUID, de profil ou de dépendance n'a été tentée sans vérifier l'identité de la ressource et son effet dans Unity.

### Scripts et assets sans référence directe

Le champ `serializedReference` de l'inventaire JSON signifie seulement qu'un GUID apparaît dans le périmètre YAML analysé. `false` ne signifie pas « inutilisé ». Les classes abstraites, validateurs statiques, parties `partial`, composants créés avec `AddComponent`, scripts d'éditeur et pilotes de diagnostic peuvent être utilisés sans attachement sérialisé. Le chargement `Resources.Load` de la police TMP est également présent. Aucun asset ni script candidat n'a été supprimé sur cette seule base.

Le seul message d'erreur de gameplay relevé concerne un assemblage incomplet du coffre. Les autres messages relevés sont liés aux diagnostics ou aux outils d'éditeur. Ils sont utiles pour signaler les préconditions et les échecs ; ils ont été conservés.

## Compilation et tests automatisés

Commande tentée depuis la racine du projet :

```powershell
& 'C:/Program Files/Unity/Hub/Editor/6000.6.4f1/Editor/Unity.exe' `
  -batchmode -nographics -projectPath (Get-Location).Path `
  -runTests -testPlatform EditMode `
  -testResults 'Logs/submission-editmode.xml' `
  -logFile 'Logs/submission-unity.log'
```

Résultat : **blocage de licence avant compilation**. Le journal contient :

```text
No valid Unity Editor license found. Please activate your license.
[ExitDontLaunchBugReporter] Exiting without the bug reporter. Application will exit with return code 198
```

Le wrapper Windows a terminé avec un code de processus observé égal à 0 ; c'est le message explicite du journal Unity qui établit l'échec de lancement. Aucun rapport de tests réussi n'a été produit. Le journal brut reste local dans `Logs`, hors Git ; cet extrait conserve la preuve sans publier les identifiants de machine présents dans les journaux de licence.

La recherche des attributs `[Test]`, `[UnityTest]` et `TestFixture` dans les sources Assets n'a trouvé aucune suite. Les classes `*PlayChecks` sont des outils existants sous `UNITY_EDITOR` : certaines attendent des signaux de poursuite pour les captures, lisent des fichiers historiques et supposent un état précis de la scène. Elles n'ont pas été exécutées pendant cette préparation. Les hypothèses de `Phase7PlayChecks` sur une introduction sans clip doivent être réexaminées avec les enregistrements actuels avant d'interpréter ses résultats.

Une compilation C# isolée sans les assemblies Unity et les packages restaurés ne validerait pas les composants ni leurs références. Elle n'est donc pas présentée comme un remplacement de la compilation Unity.

## Transfert, nettoyage et publication

`Assets`, `Packages/manifest.json`, `Packages/packages-lock.json` et `ProjectSettings` sont sélectionnés pour la publication. La sélection n'exclut pas les assets graphiques, modèles, scènes ou métadonnées Unity. Les fichiers `Captures/Phase6/access-routes.json` et `Captures/PianoRelocation/before-state.json` sont retenus explicitement, car des diagnostics les lisent. Les fichiers de résultats générés restent exclus.

Les outils historiques peuvent dépendre d'autres traces produites par des étapes antérieures : ils ne sont pas nécessaires au lancement normal du jeu. Par exemple, `PerformanceSetup` vérifie un checkpoint local de sauvegarde et certains `PlayChecks` réutilisent les sorties d'autres checks. Les sauvegardes n'ont pas été publiées comme dépendances de gameplay.

Le volume local de `Assets`, `Packages` et `ProjectSettings` est de 1 119 307 531 octets. Les caches Unity ne font pas partie du transfert Git. Les conditions des ressources tierces doivent être conservées ; le dépôt a été créé privé. Aucun changement de visibilité n'a été demandé ni effectué sur un dépôt existant.

## Vérifications manuelles restantes

### Revue Git avant commit

Les **1 539 fichiers** présents sous `Assets`, `Packages` et `ProjectSettings` sont tous dans l'index Git : aucun n'est omis par le `.gitignore`. Les **52 dépendances directes** du manifeste ont chacune une entrée dans le verrou de packages. La comparaison des trois répertoires avec l'index ne présente aucune différence après sélection.

`git diff --cached --check` sur `.gitignore`, `README.md` et l'outil ajouté passe. Le contrôle global du premier import signale des espaces de fin de ligne déjà présents dans les fichiers Unity et certains fichiers existants. Ils ne sont pas nettoyés automatiquement : la remise conserve les sources et les sérialisations d'origine. Les contrôles de whitespace ne constituent pas un test de compilation.

1. Activer la licence, importer le projet, compiler et examiner la Console.
2. Examiner les GUID non résolus listés dans le JSON, notamment ciel/HDRI, TMP et ressources des packs.
3. Exécuter les 30 tests du [guide vidéo](VIDEO_TESTING_GUIDE.md), enregistrer date, résultat et preuve.
4. Écouter les 32 dialogues et vérifier sous-titres, pagination, priorités et pause/reprise.
5. Tester les collisions, les cadrages, les animations, la collecte et les cinq solutions sans raccourcis de diagnostic.
6. Produire un build standalone, vérifier les profils graphiques, les performances, la fermeture et les deux fins de partie.
7. Ouvrir depuis un clone propre sur une autre machine ; vérifier la restauration des packages et la disponibilité des ressources déjà signalées.
8. Vérifier l'accès du jury au dépôt privé et transmettre la vidéo réellement enregistrée.
