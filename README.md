# Realities

**Realities** è un gioco di carte tattico basato su **evocazione per tributo/sacrificio** (in stile *Yu-Gi-Oh!*) ambientato in un multiverso di personaggi e universi differenti, abbinato a **esplorazione 3D e narrativa in Unity (C#)**.

Il motore delle regole (`Realities.Core`) è completamente **data-driven** e privo di riferimenti a `UnityEngine`: carte, universi, statistiche ed effetti vengono caricati da pack JSON esterni senza cablare personaggi o IP protette nel codice.

---

## Campo e fasi del turno

- **Life Points:** `4000` (Speed Duel predefinito; disponibile anche `DuelRules.Classic` da `8000 LP`)
- **Campo per giocatore:** **`1` slot Carta Attiva** + **`3` slot Panchina** + `3` zone Supporto
- **Soglie tributo:**
  - **Livello 1–4:** `0` tributi (giocabile direttamente come **Attiva** o in **Panchina**)
  - **Livello 5–6:** `1` tributo (da Attiva o Panchina)
  - **Livello 7+:** `2` tributi (da Attiva o Panchina)
- **Fasi del turno (esplicite):**
  1. **Fase di Pesca (`Draw`):** peschi `1` carta dal mazzo (anche al primo turno!).
  2. **Fase Principale (`Main`):** decidi quali carte lasciare in mano, mettere in **Panchina**, evocare come **Carta Attiva** (anche tramite tributi), promuovere/scambiare tra Panchina e Attiva, o attivare carte Magia.
  3. **Fase di Attacco (`Battle`, opzionale):** attacca con la tua Carta Attiva contro la Carta Attiva avversaria (o attacco diretto se lo slot Attivo nemico è libero). Saltata solo al Turno 1.
  4. **Fine del Turno (`End`):** passa la mano all'avversario (che riparte dalla propria Fase di Pesca).

---

## Come provarlo subito in Unity (3 passaggi)

La cartella `unity/` è **già collegata automaticamente** al motore `src/Realities.Core` e contiene un prototipo giocabile contro l'AI (`SimpleDuelAi`). Non devi modificare alcun file a mano:

1. **Scarica/aggiorna il progetto sul tuo PC** (da GitHub Desktop premi *Pull origin*, oppure da terminale `git pull`).
2. **Apri Unity Hub → `Add` / `Add project from disk` → seleziona la cartella `unity/`** dentro `Realities` (target attuale: **Unity 6.7 LTS `6000.7.1f1`**).
3. **Premi Play (▶)** in Unity: il prototipo parte subito con **Fase di Pesca → Fase Principale → Fase di Attacco → Fine Turno** contro l'AI.

---

## Struttura del repository

```text
Realities/
├── src/
│   └── Realities.Core/          # Pacchetto UPM locale Unity (netstandard2.1, C# 9.0, zero UnityEngine)
│       ├── package.json
│       ├── Realities.Core.csproj
│       └── Runtime/
│           ├── Realities.Core.asmdef
│           ├── AI/              # SimpleDuelAi deterministica per duelli contro il computer
│           ├── Cards/           # Modelli di carte, universi, effetti e CardCatalog validato
│           ├── Duel/            # DuelEngine, FieldSlot (Attiva/Panchina), DuelRules, combattimento
│           ├── Events/          # Flusso eventi immutabile per agganciare animazioni 3D e narrativa
│           └── Serialization/   # Loader JSON (Newtonsoft.Json) per card pack esterni
├── unity/                       # Progetto Unity pronto all'uso (già collegato a src/Realities.Core)
│   ├── Packages/manifest.json
│   ├── ProjectSettings/ProjectVersion.txt
│   └── Assets/
│       ├── Scripts/Duel/        # DuelSessionController, DuelPrototypeHud, DuelPrototypeBootstrap
│       └── StreamingAssets/Cards/starter_pack.json
├── tests/
│   └── Realities.Core.Tests/    # Suite di test NUnit 3 (.NET 8)
├── data/
│   └── cards/
│       └── starter_pack.json    # Pack iniziale originale (4 universi, 18 carte, IP-safe)
├── .github/
│   ├── ISSUE_TEMPLATE/          # Moduli per bug report e bilanciamento Alpha/Beta
│   └── workflows/ci.yml         # CI: csharpier check, build Release, test NUnit
├── .agents/environment.json     # Setup automatico ambiente cloud (Git LFS + CSharpier)
├── Directory.Build.props        # Reindirizza gli output .NET in .artifacts/ (src/ resta pulito)
├── .gitattributes               # Regole text/YAML Unity + Git LFS per asset binari
├── .gitignore                   # Esclusioni Unity, IDE e artefatti .NET
├── CHANGELOG.md                 # Registro versioni (Keep a Changelog / SemVer)
└── Realities.sln
```

---

## Sviluppo, build e test (Locale o Cloud)

Requisiti: **.NET 8 SDK**, **Git LFS** e **CSharpier `1.4.3`**.

```bash
# Verifica formattazione C#
csharpier check src tests unity/Assets/Scripts

# Formatta automaticamente
csharpier format src tests unity/Assets/Scripts

# Build Release (gli artefatti vanno in .artifacts/)
dotnet build Realities.sln --configuration Release

# Esecuzione test NUnit
dotnet test Realities.sln --configuration Release --no-build --verbosity normal
```

---

## Strategia di rilascio: GitHub → Steam

- **`main`:** versioni stabili e milestone validate dalla CI.
- **`develop`:** iterazioni attive durante lo sviluppo di feature e asset (con Git LFS).
- **Alpha / Beta (GitHub Releases):** pubblicate tramite tag prerelease (`v0.1.0-alpha.1`, `v0.5.0-beta.2`) con note tratte da [CHANGELOG.md](CHANGELOG.md) e segnalazioni strutturate tramite gli Issue template.
- **Ufficiale (Steam / SteamPipe):** build reali compilate sul target finale (Windows 64-bit, eventuale Linux / Steam Deck) e caricate su branch dedicati (`beta-testers`, `default`).

---

## Nota legale e gestione IP

Questo repository pubblico contiene esclusivamente un motore **data-driven** e carte originali di esempio (`data/cards/starter_pack.json`). Per una futura distribuzione su **GitHub Releases** pubblici o **Steam**, mantieni nei pack pubblicati solo personaggi e marchi originali o correttamente licenziati.
