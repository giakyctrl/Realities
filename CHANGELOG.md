# Changelog

Tutte le modifiche rilevanti a **Realities** sono documentate in questo file.

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto adotta [Semantic Versioning](https://semver.org/lang/it/):
- **Alpha / Beta (GitHub Releases):** tag prerelease `v0.x.y-alpha.N` e `v0.x.y-beta.N`.
- **Release Ufficiali (Steam / SteamPipe):** build stabili `v1.0.0` e successive compilate per i target finali.

## [Unreleased]

### Fixed
- **Illuminazione Unity 6.7 / URP 17 Forward+ e chiarezza visiva:**
  - `RealitiesAnalogHorror.shader`: aggiunto supporto completo **Forward+ (`_CLUSTER_LIGHT_LOOP`)** con `InputData`, `GetNormalizedScreenSpaceUV` e `LIGHT_LOOP_BEGIN`/`LIGHT_LOOP_END` così `TableFocusSpot`, le 3 luci del Toy Pad e la rim light dell'abisso illuminano realmente la scena; rimossa `#pragma shader_feature_local_fragment _REALITIES_EMISSION_MAP` (che disattivava la mappa emissiva del Toy Pad a runtime) e sostituita con uniform `_UseEmissionMap` in tutti e 3 i pass `CBUFFER UnityPerMaterial`.
  - Rimossi `TOASTER` button dall'HUD (`DuelTableHud.cs`), `SecretHideoutBuilder.SetToasterMode(bool)` e keyword `REALITIES_TOASTER_MODE` (tutte le ottimizzazioni silenziose di codice restano attive automaticamente).
  - Ripristinate nitidezza e fedeltà cromatica: `renderScale = 1.0`, `msaaSampleCount = 2`, `FastApproximateAntialiasing`, `_VertexSnap = 0`, `_ColorSteps = 0`, `FilmGrain` leggero (`0.08`), `Vignette` morbida (`0.22`), rimossi `ChromaticAberration`/`LensDistortion`/`SplitToning`, overlay `CRT` disattivato di default (`_showCrt = false`, opacità `0.10`).
  - Schiarite le texture ambientali (`env_vorton_stone.png`, `env_lego_brick.png` e sollevamento selettivo delle ombre di pietra/stud su `vorton_toypad_surface.png`) per lo spazio colore Linear di URP, mantenendo saturi gli anelli luminosi del Toy Pad; ripristinato `card_back.png` nitido `512×716`.
  - `BonelliMaterialFactory.cs` & `ComicCardArtGenerator.cs`: fronti/retro carta ripristinati su **`Universal Render Pipeline/Lit`** a risoluzione nativa `512×716` `RGBA32` senza `tex.Compress(false)` (mantenendo `markNonReadable: true` e `Apply(true, true)` per liberare comunque la RAM CPU).
  - `SecretHideoutBuilder.cs`: luce direzionale garantita (`0.85`), `AmbientMode.Trilight`, `TableFocusSpot` (`9.5`), luci Toy Pad (`4.2`, raggio `4.6`), nuova `VortonAbyssRimLight` (`5.5`, raggio `18`) per sagomare l'avversario incappucciato e le 12 isole fluttuanti, e tinte materiali adatte allo spazio Linear.

### Changed
- **Overhaul estetico Vorton Analog Horror (Inscryption × Yu-Gi-Oh! × LEGO Dimensions):**
  - Nuovo shader URP 17 `RealitiesAnalogHorror.shader` con compatibilità Forward+/Forward, ramp toon atmosferica leggibile, dithering Bayer leggero, tratteggio woodcut nelle ombre e supporto `_EmissionMap` tramite uniform `_UseEmissionMap`.
  - Ambiente hub cosmico aperto di **Vorton** al posto del covo chiuso: tavolo circolare **LEGO Dimensions Toy Pad** (`r = 1.42m`) con 3 pad circolari luminosi (ciano pallido, viola, ambra), 5 simboli keystone triangolari (Scale, Locate, Shift, Chroma, Elemental), mattoncini LEGO perimetrali, mini-archi sul tavolo, cavi esposti, stud traslucidi luminosi, denti/ossa sparsi e figure galleggianti nell'abisso.
  - Avversario incappucciato nell'ombra con occhi luminosi tremolanti e 12 piattaforme di roccia/mattoncini LEGO fluttuanti nel vuoto cosmico.
  - Tutte le 33 illustrazioni carta e il retro `card_back.png` convertiti in incisione woodcut a inchiostro nero su pergamena invecchiata e macchiata (9 illustrazioni AI LEGO woodcut + 24 incisioni procedurali coerenti + retro Toy Pad con bordo a stud LEGO).
  - Riprogettato `ComicCardArtGenerator.cs`, `Card3DView.cs`, `BoardTile3DView.cs` (fix leak materiale su hover) e tema UI Toolkit `RealitiesHud.uss` con overlay scanline CRT opzionale (`CRT`, disattivato di default).
  - `UrpAutoConfigurator.cs`: HDR attivo, `renderScale = 1.0`, `msaaSampleCount = 2`, `FastApproximateAntialiasing` e profilo post-processing `Volume` pulito (ACES Tonemapping, Bloom, Vignette, ColorAdjustments, FilmGrain leggero).

### Performance
- **Ottimizzazioni automatiche silenziose (RAM, VRAM, GC, CPU/GPU — senza toggle UI):**
  - `RealitiesAnalogHorror.shader`: parità `CBUFFER UnityPerMaterial` su tutti e 3 i pass (compatibilità SRP Batcher) e `#pragma multi_compile_instancing` su tutti i pass.
  - `BonelliMaterialFactory.cs`: cache shader (`URP/Lit`, `URP/Unlit`), `Shader.PropertyToID` statici, disabilitazione del pass `AnalogOutline` quando `_OutlineWidth == 0`, `markNonReadable: true` su tutte le texture caricate, e cache materiali condivisi (`CardFaceCache`, `EmissiveCache`, `TranslucentStudCache`, `TileBaseCache`, `TileRimCache`, edge/stud/deck/grave/VFX).
  - `ComicCardArtGenerator.cs`: buffer statico `_workBuffer` riusato (zero churn LOH), campionamento `GetRawTextureData` zero-copy in `BlitBilinear` e `Apply(true, true)` per liberare la copia CPU mantenendo massima nitidezza `512×716`.
  - `ProceduralMeshBuilder.cs`: `UploadMeshData(true)` sulle mesh non-statiche/non-collider/non-template e nuove mesh batchate `GetCornerStudsQuadMesh` e `GetVfxCylinderRingMesh`.
  - `SecretHideoutBuilder.cs`: rimossa classe morta `CandleFlickerLight`, `MaterialPropertyBlock` + ID cachati su `ToyPadGlowPulse` ed `EerieEyeFlicker`, `StaticBatchingUtility.Combine` su `StaticWorldRoot`, `.sharedMaterial` ovunque e ombre disabilitate su isole lontane/micro-props/particelle.
  - `Card3DView.cs`, `BoardTile3DView.cs`, `DuelAnimationDirector.cs`, `DuelSessionController.cs`, `DuelTable3DController.cs`: pool VFX riutilizzabili senza leak di materiali/collider, `WaitForSeconds` cachati, rimosse ombre `TextMesh` duplicate sulle carte, early-out `Update()` a posa ferma, `RefreshHighlightsIfDirty`, helper tributi DRY `EvaluateSelectedTributes` e target check zero-alloc.
  - `DuelTableHud.cs`: stato reattivo con struct value-type (`InspectorState`, `ActionStripState`, `DockState`) e dirty-check scalari (zero allocazioni string/style a stato invariato) e art inspector senza mipmap/aniso.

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
