# Changelog

Tutte le modifiche rilevanti a **Realities** sono documentate in questo file.

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto adotta [Semantic Versioning](https://semver.org/lang/it/):
- **Alpha / Beta (GitHub Releases):** tag prerelease `v0.x.y-alpha.N` e `v0.x.y-beta.N`.
- **Release Ufficiali (Steam / SteamPipe):** build stabili `v1.0.0` e successive compilate per i target finali.

## [Unreleased]

### Added
- Modello di campo **Carta Attiva + Panchina** (`FieldSlot`: `1` slot Attivo + `3` slot Panchina in Speed Duel, `1+4` in Classic) con promozione gratuita (`PromoteFromBench`) e scambio (`SwitchActiveWithBench`).
- Avversario AI deterministico `SimpleDuelAi` (pesca, promozione/evocazione/tributi, magie, scambio Attiva/Panchina, attacco opzionale e fine turno).
- Progetto Unity pronto all'apertura (`unity/`), già collegato al pacchetto UPM locale `src/Realities.Core` con prototipo giocabile (`DuelSessionController`, `DuelPrototypeHud`, `DuelPrototypeBootstrap`) e copia dello starter pack in `StreamingAssets`.
- Test NUnit aggiuntivi per flusso esplicito a 4 fasi, Attiva/Panchina, promozione/scambio, sincronizzazione dello starter pack Unity e partite AI vs AI complete.
- Configurazione dell'ambiente cloud repository-scoped (`.agents/environment.json`) con Git LFS e CSharpier.
- Fondamenta del repository per Unity + Git LFS: `.gitattributes`, `.gitignore`, `.editorconfig`, `.csharpierignore`, `Directory.Build.props`.
- Template Issue GitHub (`bug_report.yml`, `feedback.yml`) per segnalazioni Alpha/Beta e bilanciamento carte.
- Pipeline CI GitHub Actions (`.github/workflows/ci.yml`) con `csharpier check` su `src`, `tests` e `unity/Assets/Scripts`, build Release e test automatici NUnit.
- Motore C# puro data-driven `Realities.Core` (`netstandard2.1`, C# 9.0, pronto come pacchetto UPM locale per Unity).
- Pack iniziale originale `data/cards/starter_pack.json` con 4 universi e 18 carte prive di IP protette.

### Changed
- Allineato il progetto Unity a **Unity 6.7 LTS (`6000.7.1f1`)** e sostituito `Object.FindObjectOfType` con `Object.FindAnyObjectByType` in `DuelPrototypeBootstrap`.
- Semplificato il ciclo del turno in **4 fasi esplicite**: **Fase di Pesca (`Draw`) → Fase Principale (`Main`) → Fase di Attacco (`Battle`, opzionale) → Fine del Turno (`End`)**, con pesca attiva obbligatoria anche al Turno 1 (`FirstPlayerSkipsDraw = false`).
