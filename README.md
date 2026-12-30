# Realities

**Realities** è un gioco di carte tattico 3D che fonde:
- **Evocazioni per tributo e animazioni spettacolari** in stile *Yu-Gi-Oh!* (pesca ad arco, anelli di sacrificio, impatto boss con shockwave e camera shake).
- **Campo di gioco interattivo a biomi** in stile *Card Wars*: ogni slot si trasforma nel terreno dell'universo della carta evocata (o tramite Magie Terraform), conferendo bonus ATK/DEF e **Risonanza Ambientale (`+200 ATK`)** tra Attiva e Panchina.
- **Atmosfera e libertà fisica** in stile *Inscryption × LEGO Dimensions*: tavolo circolare **Toy Pad di Vorton** illuminato da 3 zone circolari (ciano pallido, viola, ambra), 5 keystone triangolari, mattoncini LEGO perimetrali, denti/ossa come pedine e avversario incappucciato nell'abisso cosmico. Puoi comunque **alzarti dal tavolo (`S` / `Tab`)** per camminare sulla piattaforma circolare (`WASD` + mouse) e tornare a sederti (`E`).
- **Stile grafico Analog Horror anni '90 (CRT / PS1)**: shader URP 17 (`RealitiesAnalogHorror.shader`) con PS1 vertex snapping, dithering Bayer 4×4, tratteggio woodcut, pergamena invecchiata con bordi sfilacciati e stud LEGO, renderScale `0.68` e overlay CRT scanline opzionale (`CRT`).

Il motore delle regole (`Realities.Core`) è **100% data-driven** e privo di dipendenze `UnityEngine`.

---

## Campo e fasi del turno

- **Life Points:** `4000` (Speed Duel predefinito; preset `DuelRules.Classic` da `8000 LP`)
- **Campo per giocatore:** **`1` slot Carta Attiva** + **`3` slot Panchina** + `3` zone Supporto
- **Soglie tributo:**
  - **Livello 1–4:** `0` tributi (giocabile come **Attiva** o in **Panchina**)
  - **Livello 5–6:** `1` tributo (da Attiva o Panchina)
  - **Livello 7+:** `2` tributi (da Attiva o Panchina)
- **Combo Terreno (*Card Wars*):**
  - `vanguard_prime` → **Piattaforma Cosmica** (`+300 ATK`)
  - `noir_citadel` → **Vicolo Piovoso** (`+200 ATK / +300 DEF`)
  - `toon_rift` → **Fenditura d'Inchiostro** (`+250 ATK / +250 DEF`)
  - `abyssal_forge` → **Forgia Vulcanica** (`+400 ATK / -100 DEF`)
  - **Risonanza:** se almeno uno slot **Panchina** ha lo stesso bioma dello slot **Attivo** (e la Carta Attiva appartiene a quell'universo), ottiene un ulteriore **`+200 ATK`**.
- **4 fasi esplicite:**
  1. **Fase di Pesca (`Draw`):** clicca il Mazzo 3D o premi *Pesca Carta* (anche al Turno 1).
  2. **Fase Principale (`Main`):** seleziona le carte in mano 3D, scegli se giocarle in **Attiva** o **Panchina**, seleziona eventuali **Tributi** sul tavolo, promuovi/scambia Attiva ↔ Panchina o lancia **Magie / Terraform**.
  3. **Fase di Attacco (`Battle`, opzionale):** attacca la Carta Attiva avversaria o colpisci direttamente. Saltata solo al Turno 1.
  4. **Fine del Turno (`End`):** clicca il **campanello in ottone** o premi *Fine Turno*.

---

## Come provarlo in Unity 6.7 LTS (`6000.7.1f1`)

La cartella `unity/` è già configurata con **Universal Render Pipeline (URP `17.7.0`)**, collegata a `src/Realities.Core` e dotata di **auto-configurazione URP** e **sincronizzazione automatica da GitHub**:

1. **Aggiorna il repository sul tuo PC** (`git pull` o *Pull origin* su GitHub Desktop) — dopo la prima apertura, Unity controllerà automaticamente gli aggiornamenti all'avvio tramite **`Realities → GitHub`**.
2. **Apri Unity Hub → `Add` → seleziona la cartella `unity/`** (`Unity 6000.7.1f1`). All'apertura `UrpAutoConfigurator` crea e assegna automaticamente l'asset URP eliminando l'avviso *Built-in Render Pipeline is deprecated*.
3. **Premi Play (▶):** ti trovi seduto nel **Covo Segreto 3D** davanti al tavolo e all'avversario AI. Usa **`S`** / **`Tab`** (o il bottone *Alzati*) per camminare nella stanza, **`E`** vicino al tavolo per risederti.

---

## Aggiornamento e Build Automatiche (GitHub → Unity → Release)

- **Sincronizzazione automatica nell'Editor Unity:** [`GitHubAutoSync.cs`](unity/Assets/Editor/GitHubAutoSync.cs) esegue `git fetch` e `git pull --ff-only` all'apertura dell'Editor (con toggle e comando manuale nel menu **`Realities → GitHub`**).
- **Build automatica cloud (GitHub Actions):** [`.github/workflows/unity-build.yml`](.github/workflows/unity-build.yml) usa `game-ci/unity-builder@v4` per compilare **`Realities-Windows64.zip`** ad ogni push su `main` e pubblicarlo automaticamente come **GitHub Release** sui tag `v*.*.*`.
  - Per attivarla, aggiungi una sola volta in **GitHub → Settings → Secrets and variables → Actions** il secret `UNITY_LICENSE` (file `.ulf` della licenza Unity) oppure `UNITY_EMAIL` / `UNITY_PASSWORD` / `UNITY_SERIAL`. Finché il secret non è presente, il workflow si salta in modo pulito senza bloccare le PR.

---

## Struttura del repository

```text
Realities/
├── src/Realities.Core/            # Pacchetto UPM locale Unity (netstandard2.1, C# 9.0, zero UnityEngine)
├── unity/
│   ├── Packages/manifest.json     # URP 17.7.0 + Realities.Core + Newtonsoft.Json
│   ├── ProjectSettings/ProjectVersion.txt (6000.7.1f1)
│   └── Assets/
│       ├── Editor/                # UrpAutoConfigurator, GitHubAutoSync, RealitiesBuildScript
│       ├── Shaders/               # RealitiesBonelliToon.shader (cel shading + tratteggio + china)
│       ├── Scripts/
│       │   ├── Visuals/           # BonelliMaterialFactory, ComicCardArtGenerator
│       │   ├── World/             # SecretHideoutBuilder, HideoutCameraAndPlayerController
│       │   └── Duel/              # BoardTile3DView, Card3DView, DuelAnimationDirector,
│       │                          # DuelTable3DController, DuelTableHud, DuelSessionController
│       └── StreamingAssets/Cards/starter_pack.json
├── tests/Realities.Core.Tests/    # Suite NUnit 3 (.NET 8)
├── data/cards/starter_pack.json   # 4 universi + 22 carte originali IP-safe (incluse 4 Magie Terraform)
└── .github/workflows/             # ci.yml (.NET + CSharpier) e unity-build.yml (GameCI)
```

---

## Sviluppo, build e test (.NET / Cloud)

```bash
csharpier check src tests unity/Assets/Scripts unity/Assets/Editor
dotnet build Realities.sln --configuration Release
dotnet test Realities.sln --configuration Release --no-build --verbosity normal
```

---

## Nota legale e gestione IP

Questo repository pubblico contiene esclusivamente un motore **data-driven** e carte originali di esempio (`data/cards/starter_pack.json`). Per distribuzioni pubbliche su GitHub Releases o Steam, utilizza solo personaggi e marchi originali o correttamente licenziati.
