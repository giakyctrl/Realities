# Changelog

Tutte le modifiche rilevanti a **Realities** sono documentate in questo file.

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto adotta [Semantic Versioning](https://semver.org/lang/it/):
- **Alpha / Beta (GitHub Releases):** tag prerelease `v0.x.y-alpha.N` e `v0.x.y-beta.N`.
- **Release Ufficiali (Steam / SteamPipe):** build stabili `v1.0.0` e successive compilate per i target finali.

## [Unreleased]

### Added
- **Combo Terreno in stile *Card Wars*** in `Realities.Core`:
  - `UniverseDefinition` e `JsonCardPackLoader` supportano `terrainName`, `terrainAttackBonus`, `terrainDefenseBonus` e `terrainDescription`.
  - Ogni slot Attiva/Panchina memorizza il proprio bioma (`ActiveTerrain`, `BenchTerrains`), aggiornato automaticamente in evocazione/tributo o tramite Magie **`TerraformSlot`**.
  - Ricalcolo dinamico dei bonus affinità e **Risonanza Ambientale (`+200 ATK`)** tra Attiva e Panchina, con eventi `TileTerrainChangedEvent` e `TerrainComboUpdatedEvent`.
  - 4 nuove Magie Terraform in `starter_pack.json` (totale **22 carte** su 4 universi).
  - Nuova suite `TerrainComboTests.cs`.
- **Migrazione a URP (`17.7.0`) per Unity 6.7 LTS:** aggiunto `com.unity.render-pipelines.universal` in `manifest.json` e `UrpAutoConfigurator.cs` per creare e assegnare automaticamente gli asset URP.
- **Sincronizzazione e Build automatica GitHub → Unity:**
  - `GitHubAutoSync.cs` nell'Editor Unity (`Realities > GitHub`) per `git fetch` / `git pull --ff-only` automatico all'avvio.
  - `RealitiesBuildScript.cs` (generatore scena `HideoutDuel.unity` e entry point CI `BuildFromCi`).
  - Workflow `.github/workflows/unity-build.yml` basato su `game-ci/unity-builder@v4` (abilitato non appena si configura il secret `UNITY_LICENSE`).
- **Esperienza 3D in stile Fumetto Italiano (Bonelliano) + *Inscryption* + *Card Wars* + *Yu-Gi-Oh!*:**
  - Shader URP custom `RealitiesBonelliToon.shader` (cel shading chiaroscuro, tratteggio incrociato nelle ombre e contorni a china).
  - `ComicCardArtGenerator.cs` per illustrazioni procedurali carine e dorsi carta a tema multiverso.
  - `SecretHideoutBuilder.cs`: stanza **Covo Segreto 3D** con tavolo, lampada sospesa, avversario incappucciato, campanello di turno in ottone, libreria, casse, bacheca e porta.
  - `HideoutCameraAndPlayerController.cs`: visuale seduta con parallasse mouse, pulsante/`S`/`Tab` per alzarsi ed esplorare liberamente la stanza (`WASD` + mouse) e `E` per risedersi.
  - `BoardTile3DView.cs`, `Card3DView.cs`, `DuelAnimationDirector.cs`, `DuelTable3DController.cs` e `DuelTableHud.cs` (con archi di pesca, anelli di sacrificio, slam boss, trasformazioni diorama, affondi di attacco e camera shake).
- Modello di campo **Carta Attiva + Panchina** (`FieldSlot`), avversario AI deterministico `SimpleDuelAi`, progetto Unity `unity/` e test NUnit.
- Fondamenta repository (`.gitattributes` Git LFS/Unity, `.gitignore`, `.editorconfig`, `.csharpierignore`, `Directory.Build.props`), Issue template, CI GitHub Actions e `.agents/environment.json`.

### Changed
- Sostituita la vecchia interfaccia debug `DuelPrototypeHud.cs` con `DuelTableHud.cs` e il tavolo 3D interattivo.
- Aggiornati i test esistenti in `CombatAndVictoryTests.cs` e `SpellAndTurnFlowTests.cs` per riflettere i nuovi bonus terreno *Card Wars*.
- Esteso `csharpier check` in `.github/workflows/ci.yml` anche a `unity/Assets/Editor`.
- Allineato il progetto Unity a **Unity 6.7 LTS (`6000.7.1f1`)** e sostituito `Object.FindObjectOfType` con `Object.FindAnyObjectByType`.
- Semplificato il ciclo del turno in **4 fasi esplicite** (**Pesca → Principale → Attacco opzionale → Fine Turno**).
