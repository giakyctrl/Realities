# Changelog

Tutte le modifiche rilevanti a **Realities** sono documentate in questo file.

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto adotta [Semantic Versioning](https://semver.org/lang/it/):
- **Alpha / Beta (GitHub Releases):** tag prerelease `v0.x.y-alpha.N` e `v0.x.y-beta.N`.
- **Release Ufficiali (Steam / SteamPipe):** build stabili `v1.0.0` e successive compilate per i target finali.

## [Unreleased]

### Changed
- **Overhaul estetico Vorton Analog Horror (Inscryption × Yu-Gi-Oh! × LEGO Dimensions × CRT anni '90):**
  - Nuovo shader URP 17 `RealitiesAnalogHorror.shader` con PS1 vertex snapping, dithering Bayer 4×4, quantizzazione colore retro, tratteggio woodcut e supporto `_EmissionMap`.
  - Ambiente hub cosmico aperto di **Vorton** al posto del covo chiuso: tavolo circolare **LEGO Dimensions Toy Pad** (`r = 1.42m`) con 3 pad circolari luminosi (ciano pallido, viola, ambra), 5 simboli keystone triangolari (Scale, Locate, Shift, Chroma, Elemental), mattoncini LEGO perimetrali, mini-archi sul tavolo, cavi esposti, stud traslucidi luminosi, denti/ossa sparsi e figure galleggianti nell'abisso.
  - Avversario incappucciato nell'ombra con occhi luminosi tremolanti e 12 piattaforme di roccia/mattoncini LEGO fluttuanti nel vuoto cosmico.
  - Tutte le 33 illustrazioni carta e il retro `card_back.png` convertiti in incisione woodcut a inchiostro nero su pergamena invecchiata e macchiata (9 illustrazioni AI LEGO woodcut + 24 incisioni procedurali coerenti + retro Toy Pad con bordo a stud LEGO).
  - Riprogettato `ComicCardArtGenerator.cs`, `Card3DView.cs`, `BoardTile3DView.cs` (fix leak materiale su hover) e tema UI Toolkit `RealitiesHud.uss` con overlay scanline CRT e barra di disturbo analogico disattivabile (`CRT`).
  - `UrpAutoConfigurator.cs`: `renderScale = 0.68`, `msaaSampleCount = 1`, `AntialiasingMode.None` e profilo post-processing `Volume` con Bloom, Vignette, ChromaticAberration, LensDistortion, FilmGrain e SplitToning.

### Performance
- **Toaster Optimizer — pass completo P0/P1/P2 (RAM, VRAM, GC, GPU e modalità low-end):**
  - `RealitiesAnalogHorror.shader`: parità `CBUFFER UnityPerMaterial` su tutti e 3 i pass (compatibilità SRP Batcher), `#pragma multi_compile_instancing` su tutti i pass, shader feature `_REALITIES_EMISSION_MAP` e keyword globale `REALITIES_TOASTER_MODE` (disattiva speculari `pow()`, tratteggio `fwidth()` e noise `sin()` mantenendo ramp toon, dithering Bayer, rim glow, emission e fog).
  - `BonelliMaterialFactory.cs`: cache shader (`URP/Lit`, `URP/Unlit`), `Shader.PropertyToID` statici, disabilitazione del pass `AnalogOutline` quando `_OutlineWidth == 0`, compressione texture `Compress(false)` + `markNonReadable: true`, e cache materiali condivisi (`CardFaceCache`, `EmissiveCache`, `TranslucentStudCache`, `TileBaseCache`, `TileRimCache`, edge/stud/deck/grave/VFX).
  - `ComicCardArtGenerator.cs` & `card_back.png`: conversione retro carta a `512×512` POT, output fronti `512×512` `RGB24` compressi e non-readable, buffer statici riusati (zero churn LOH) e campionamento `GetRawTextureData` zero-copy in `BlitBilinear`.
  - `ProceduralMeshBuilder.cs`: `UploadMeshData(true)` sulle mesh non-statiche/non-collider/non-template e nuove mesh batchate `GetCornerStudsQuadMesh` e `GetVfxCylinderRingMesh`.
  - `SecretHideoutBuilder.cs`: rimossa classe morta `CandleFlickerLight`, `MaterialPropertyBlock` + ID cachati su `ToyPadGlowPulse` ed `EerieEyeFlicker`, `StaticBatchingUtility.Combine` su `StaticWorldRoot`, `.sharedMaterial` ovunque, ombre disabilitate su isole lontane/micro-props/particelle e metodo runtime `SetToasterMode(bool)`.
  - `Card3DView.cs`, `BoardTile3DView.cs`, `DuelAnimationDirector.cs`, `DuelSessionController.cs`, `DuelTable3DController.cs`: pool VFX riutilizzabili senza leak di materiali/collider, `WaitForSeconds` cachati, rimosse ombre `TextMesh` duplicate sulle carte, early-out `Update()` a posa ferma, `RefreshHighlightsIfDirty`, helper tributi DRY `EvaluateSelectedTributes` e target check zero-alloc.
  - `DuelTableHud.cs`: stato reattivo con struct value-type (`InspectorState`, `ActionStripState`, `DockState`) e dirty-check scalari (zero allocazioni string/style a stato invariato), art inspector senza mipmap/aniso, e nuovo pulsante **`TOASTER`** nell'HUD.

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
