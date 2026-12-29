# Realities

**Realities** è un gioco di carte tattico basato su **evocazione per tributo/sacrificio** (in stile *Yu-Gi-Oh!*) ambientato in un multiverso di personaggi e universi differenti, abbinato a **esplorazione 3D e narrativa in Unity (C#)**.

Il motore delle regole (`Realities.Core`) è completamente **data-driven** e privo di riferimenti a `UnityEngine`: carte, universi, statistiche ed effetti vengono caricati da pack JSON esterni senza cablare personaggi o IP protette nel codice.

---

## Formato di gioco predefinito (Speed Duel)

- **Life Points:** `4000` (disponibile anche il preset `DuelRules.Classic` da `8000 LP`, `5+5` zone)
- **Campo:** `3` zone Personaggio + `3` zone Supporto per giocatore
- **Mano iniziale:** `4` carte (mazzo `20–30` carte)
- **Soglie tributo:**
  - **Livello 1–4:** `0` tributi
  - **Livello 5–6:** `1` tributo
  - **Livello 7+:** `2` tributi
- **Flusso turni:** `Draw → Standby → Main1 → Battle → Main2 → End` (il primo turno salta `Draw` e `Battle`)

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
│           ├── Cards/           # Modelli di carte, universi, effetti e CardCatalog validato
│           ├── Duel/            # DuelEngine, DuelRules, PlayerBoard, combattimento e RNG deterministico
│           ├── Events/          # Flusso eventi immutabile per agganciare animazioni 3D e narrativa
│           └── Serialization/   # Loader JSON (Newtonsoft.Json) per card pack esterni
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
csharpier check src tests

# Formatta automaticamente
csharpier format src tests

# Build Release (gli artefatti vanno in .artifacts/)
dotnet build Realities.sln --configuration Release

# Esecuzione test NUnit
dotnet test Realities.sln --configuration Release --no-build --verbosity normal
```

---

## Integrazione in Unity (UPM locale)

Quando crei il progetto Unity (es. nella sottocartella `unity/` del repository, Unity `2022.3 LTS` o successiva), aggiungi `Realities.Core` come pacchetto locale in `unity/Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.giakyctrl.realities.core": "file:../../src/Realities.Core"
  }
}
```

> Nota: `Directory.Build.props` salva tutti i file `bin/` e `obj/` in `.artifacts/` così la cartella `src/Realities.Core/` rimane pulita e importabile direttamente da Unity senza conflitti.

Prima di committare asset binari Unity (`.fbx`, `.png`, `.wav`, `.mp4`, ecc.), assicurati di avere inizializzato Git LFS:

```bash
git lfs install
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
