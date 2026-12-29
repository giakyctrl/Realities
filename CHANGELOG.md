# Changelog

Tutte le modifiche rilevanti a **Realities** sono documentate in questo file.

Il formato segue [Keep a Changelog](https://keepachangelog.com/it/1.1.0/) e il progetto adotta [Semantic Versioning](https://semver.org/lang/it/):
- **Alpha / Beta (GitHub Releases):** tag prerelease `v0.x.y-alpha.N` e `v0.x.y-beta.N`.
- **Release Ufficiali (Steam / SteamPipe):** build stabili `v1.0.0` e successive compilate per i target finali.

## [Unreleased]

### Added
- Configurazione dell'ambiente cloud repository-scoped (`.agents/environment.json`) con Git LFS e CSharpier.
- Fondamenta del repository per Unity + Git LFS: `.gitattributes`, `.gitignore`, `.editorconfig`, `.csharpierignore`, `Directory.Build.props`.
- Template Issue GitHub (`bug_report.yml`, `feedback.yml`) per segnalazioni Alpha/Beta e bilanciamento carte.
- Pipeline CI GitHub Actions (`.github/workflows/ci.yml`) con `csharpier check`, build Release e test automatici NUnit.
- Motore C# puro data-driven `Realities.Core` (`netstandard2.1`, C# 9.0, pronto come pacchetto UPM locale per Unity):
  - Formato Speed Duel predefinito (`4000 LP`, `3` zone Personaggio + `3` zone Supporto, tributi Lv 1–4 = 0, Lv 5–6 = 1, Lv 7+ = 2) e preset `Classic`.
  - Sistema carte e universi data-driven con loader JSON (`JsonCardPackLoader`) e validazione (`CardCatalog`).
  - Macchina a stati turni/fasi, evocazione normale e per tributo, cambio posizione, combattimento, magie (`DrawCards`, `DealDamage`, `HealLifePoints`, `BoostAttack`), resa e sconfitta per deck-out.
  - RNG deterministico (`SeededRandomSource`) e flusso di eventi immutabile per l'integrazione con Unity 3D e narrativa.
- Pack iniziale originale `data/cards/starter_pack.json` con 4 universi e 18 carte prive di IP protette.
- Suite di test NUnit 3 (`tests/Realities.Core.Tests`) a copertura di catalogo, tributi, combattimento, magie, fasi e determinismo.
