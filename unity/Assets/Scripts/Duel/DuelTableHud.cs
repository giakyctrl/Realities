using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Unity.InputHandling;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class DuelTableHud : MonoBehaviour
    {
        private DuelSessionController _session;
        private DuelTable3DController _table;
        private HideoutCameraAndPlayerController _cameraController;
        private bool _showLog;
        private bool _showRules;
        private int _rulesTab;
        private Vector2 _logScroll;
        private Vector2 _rulesScroll;

        private GUIStyle _panelStyle;
        private GUIStyle _parchmentStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _headingStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeTabStyle;

        public bool IsModalOpen
        {
            get { return _showRules; }
        }

        public void Initialize(
            DuelSessionController session,
            DuelTable3DController table,
            HideoutCameraAndPlayerController cameraController
        )
        {
            _session = session;
            _table = table;
            _cameraController = cameraController;
        }

        private void Update()
        {
            if (RealitiesInput.WasRulesTogglePressed())
            {
                _showRules = !_showRules;
            }
            else if (_showRules && RealitiesInput.WasEscapePressed())
            {
                _showRules = false;
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            if (_session == null || _session.Engine == null || _cameraController == null)
            {
                return;
            }

            if (!_cameraController.IsSeated)
            {
                DrawExplorationOverlay();
                if (_showRules)
                {
                    DrawRulesModal();
                }

                return;
            }

            DrawSeatedOverlay();

            if (_showRules)
            {
                DrawRulesModal();
            }
        }

        private void DrawExplorationOverlay()
        {
            GUI.color = new Color(0.96f, 0.92f, 0.80f, 0.85f);
            GUI.DrawTexture(
                new Rect(Screen.width * 0.5f - 2.5f, Screen.height * 0.5f - 2.5f, 5f, 5f),
                Texture2D.whiteTexture
            );
            GUI.color = Color.white;

            var barWidth = Mathf.Min(760f, Screen.width - 32f);
            var barRect = new Rect(
                (Screen.width - barWidth) * 0.5f,
                Screen.height - 62f,
                barWidth,
                46f
            );
            GUI.Box(barRect, GUIContent.none, _panelStyle);
            var hint = _cameraController.IsNearTable
                ? "COVO SEGRETO  |  WASD Muoviti · Mouse Guarda · [E] Siediti · [H] Regole · [Esc] Cursore"
                : "COVO SEGRETO  |  WASD Muoviti · Mouse Guarda · Avvicinati al Tavolo · [Tab] Torna · [H] Regole";
            GUI.Label(barRect, hint, _titleStyle);
        }

        private void DrawSeatedOverlay()
        {
            var engine = _session.Engine;
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // Compact top bar (LP, Turn, Phase, Regole [H], Log, Nuovo).
            var topRect = new Rect(14f, 12f, Screen.width - 28f, 46f);
            GUILayout.BeginArea(topRect, _panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "TU  " + p1.LifePoints + " LP  (Mazzo " + p1.Deck.Count + ")",
                _titleStyle,
                GUILayout.Width(240f)
            );
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                "TURNO " + engine.TurnNumber + "  —  " + FormatPhaseHeader(engine.CurrentPhase),
                _titleStyle
            );
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                "AI  " + p2.LifePoints + " LP  (Mazzo " + p2.Deck.Count + ")",
                _titleStyle,
                GUILayout.Width(220f)
            );
            if (GUILayout.Button("Regole [H]", _buttonStyle, GUILayout.Width(96f)))
            {
                _showRules = !_showRules;
            }

            if (GUILayout.Button("Log", _buttonStyle, GUILayout.Width(54f)))
            {
                _showLog = !_showLog;
            }

            if (GUILayout.Button("Nuovo", _buttonStyle, GUILayout.Width(68f)))
            {
                _session.StartNewDuel(engine.TurnNumber * 37 + 11);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            if (!string.IsNullOrEmpty(_session.LastStatusMessage))
            {
                var statusRect = new Rect((Screen.width - 740f) * 0.5f, 62f, 740f, 26f);
                GUI.Label(statusRect, _session.LastStatusMessage, _titleStyle);
            }

            // Contextual Field Action / Prismatic Ring Transformation bar above bottom bar.
            DrawFieldActionStrip(engine, p1);

            // Bottom contextual turn action bar.
            var botW = Mathf.Min(820f, Screen.width - 28f);
            GUILayout.BeginArea(
                new Rect((Screen.width - botW) * 0.5f, Screen.height - 54f, botW, 44f),
                _panelStyle
            );
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Alzati [S]", _buttonStyle, GUILayout.Width(100f)))
            {
                _cameraController.StandUp();
            }

            if (
                engine.Status == DuelStatus.InProgress
                && engine.ActivePlayer == PlayerId.PlayerOne
                && !_session.IsAiTurnRunning
            )
            {
                if (engine.CurrentPhase == DuelPhase.Draw)
                {
                    if (GUILayout.Button("Pesca Carta dal Mazzo", _buttonStyle))
                    {
                        _session.DrawCard();
                    }
                }
                else if (engine.CurrentPhase == DuelPhase.Main)
                {
                    if (_table.SelectedHandCard != null)
                    {
                        var posText =
                            _table.SummonPosition == BattlePosition.FaceUpAttack
                                ? "Pos: ATTACCO"
                                : "Pos: COPERTA";
                        if (GUILayout.Button(posText, _buttonStyle, GUILayout.Width(128f)))
                        {
                            _table.ToggleSummonPosition();
                        }

                        if (GUILayout.Button("Annulla", _buttonStyle, GUILayout.Width(82f)))
                        {
                            _table.ClearSelection();
                        }
                    }

                    if (
                        !(engine.TurnNumber == 1 && engine.Rules.FirstPlayerSkipsBattle)
                        && GUILayout.Button("Fase di Attacco", _buttonStyle)
                    )
                    {
                        _session.EnterBattlePhase();
                    }

                    if (GUILayout.Button("Fine Turno", _buttonStyle))
                    {
                        _table.ClearSelection();
                        _session.EndTurn();
                    }
                }
                else if (engine.CurrentPhase == DuelPhase.Battle)
                {
                    var active = p1.ActiveCharacter;
                    if (
                        active != null
                        && active.Position == BattlePosition.FaceUpAttack
                        && !active.HasAttackedThisTurn
                        && GUILayout.Button("Attacca!", _buttonStyle)
                    )
                    {
                        _session.DeclareAttack();
                    }

                    if (GUILayout.Button("Fine Turno", _buttonStyle))
                    {
                        _table.ClearSelection();
                        _session.EndTurn();
                    }
                }
            }
            else if (engine.Status == DuelStatus.Finished)
            {
                GUILayout.Label(_session.FormatDuelEnded(), _titleStyle);
                if (GUILayout.Button("Gioca Ancora", _buttonStyle, GUILayout.Width(130f)))
                {
                    _session.StartNewDuel(engine.TurnNumber * 29 + 5);
                }
            }
            else
            {
                GUILayout.Label("Turno Avversario AI...", _titleStyle);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // High-res Zoomed Card Inspector panel on the left whenever hovering or selecting a card.
            var inspected = GetInspectedCard(engine, p1, out var inspectedChar);
            if (inspected != null)
            {
                DrawZoomedCardInspector(inspected, inspectedChar, engine);
            }

            if (_showLog)
            {
                DrawLogDrawer();
            }

            if (engine.Status == DuelStatus.Finished)
            {
                var banner = new Rect(
                    Screen.width * 0.5f - 230f,
                    Screen.height * 0.5f - 62f,
                    460f,
                    124f
                );
                GUILayout.BeginArea(banner, _panelStyle);
                GUILayout.FlexibleSpace();
                GUILayout.Label(_session.FormatDuelEnded(), _titleStyle);
                GUILayout.Space(8f);
                if (GUILayout.Button("Nuova Partita", _buttonStyle, GUILayout.Height(36f)))
                {
                    _session.StartNewDuel(engine.TurnNumber * 43 + 17);
                }

                GUILayout.FlexibleSpace();
                GUILayout.EndArea();
            }
        }

        private void DrawFieldActionStrip(DuelEngine engine, PlayerBoard p1)
        {
            if (
                engine.Status != DuelStatus.InProgress
                || engine.ActivePlayer != PlayerId.PlayerOne
                || engine.CurrentPhase != DuelPhase.Main
                || _session.IsAiTurnRunning
                || _table.SelectedHandCard != null
            )
            {
                return;
            }

            // Pick selected friendly field slot, or auto-show Leo Prisma transformation shortcuts if face-up!
            FieldSlot? actionSlot = _table.SelectedFieldSlot;
            if (!actionSlot.HasValue)
            {
                actionSlot = FindFirstTransformableSlot(p1);
            }

            if (!actionSlot.HasValue)
            {
                return;
            }

            var fc = p1.GetCharacter(actionSlot.Value);
            if (fc == null)
            {
                return;
            }

            var stripW = Mathf.Min(820f, Screen.width - 28f);
            var stripRect = new Rect(
                (Screen.width - stripW) * 0.5f,
                Screen.height - 102f,
                stripW,
                42f
            );
            GUILayout.BeginArea(stripRect, _panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(fc.Card.Definition.Name + ":", _titleStyle, GUILayout.Width(148f));

            // Transformation buttons (Anello Prismatico)
            if (
                fc.Position == BattlePosition.FaceUpAttack
                && !fc.HasTransformedThisTurn
                && fc.Card.Definition.TransformOptionIds.Count > 0
            )
            {
                var options = fc.Card.Definition.TransformOptionIds;
                for (var i = 0; i < options.Count; i++)
                {
                    var optId = options[i];
                    if (_session.Catalog.TryGetCard(optId, out var optDef))
                    {
                        var label =
                            "⟲ " + optDef.Name + " (" + optDef.Attack + "/" + optDef.Defense + ")";
                        if (GUILayout.Button(label, _buttonStyle))
                        {
                            _session.TransformCharacter(actionSlot.Value, optId);
                        }
                    }
                }
            }

            if (actionSlot.Value.IsBench)
            {
                if (p1.ActiveCharacter == null)
                {
                    if (GUILayout.Button("Promuovi Attivo", _buttonStyle, GUILayout.Width(128f)))
                    {
                        _session.PromoteFromBench(actionSlot.Value.BenchIndex);
                        _table.ClearSelection();
                    }
                }
                else if (p1.SwitchesUsedThisTurn < engine.Rules.SwitchesPerTurn)
                {
                    if (GUILayout.Button("Scambia Attivo", _buttonStyle, GUILayout.Width(124f)))
                    {
                        _session.SwitchActiveWithBench(actionSlot.Value.BenchIndex);
                        _table.ClearSelection();
                    }
                }
            }

            if (fc.SummonedTurn < engine.TurnNumber && !fc.HasChangedPositionThisTurn)
            {
                var nextPos =
                    fc.Position == BattlePosition.FaceUpAttack
                        ? BattlePosition.FaceUpDefense
                        : BattlePosition.FaceUpAttack;
                var posLabel = nextPos == BattlePosition.FaceUpAttack ? "→ Attacco" : "→ Difesa";
                if (GUILayout.Button(posLabel, _buttonStyle, GUILayout.Width(96f)))
                {
                    _session.ChangePosition(actionSlot.Value, nextPos);
                }
            }

            if (
                _table.SelectedFieldSlot.HasValue
                && GUILayout.Button("X", _buttonStyle, GUILayout.Width(32f))
            )
            {
                _table.ClearSelection();
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawZoomedCardInspector(
            CardInstance card,
            FieldCharacter fieldChar,
            DuelEngine engine
        )
        {
            var def = card.Definition;
            var req = engine.Rules.GetRequiredTributes(def);
            var panelH = Mathf.Min(420f, Screen.height - 134f);
            var panelRect = new Rect(14f, 68f, 266f, panelH);

            GUILayout.BeginArea(panelRect, _panelStyle);

            // Actual high-res Bonelli card artwork preview!
            var cardTex = ComicCardArtGenerator.GetFrontTexture(def, req);
            var artRect = GUILayoutUtility.GetRect(244f, 224f);
            if (cardTex != null)
            {
                var texW = 160f;
                var texH = 224f;
                var drawRect = new Rect(
                    artRect.x + (artRect.width - texW) * 0.5f,
                    artRect.y,
                    texW,
                    texH
                );
                GUI.DrawTexture(drawRect, cardTex, ScaleMode.ScaleToFit);
            }

            GUILayout.Space(4f);
            GUILayout.Label(def.Name, _titleStyle);

            var universeLabel = def.UniverseId;
            if (_session.Catalog.TryGetUniverse(def.UniverseId, out var universe))
            {
                universeLabel = universe.DisplayName + " · " + universe.TerrainName;
            }

            GUILayout.Label(universeLabel, _bodyStyle);

            if (def.CardType == CardType.Character)
            {
                var costLabel = def.IsTransformForm
                    ? "⟲ Forma Trasformazione"
                    : (
                        req == 0
                            ? "Base (0 Cristalli)"
                            : (
                                req == 1
                                    ? "✦ 1 Cristallo (offri 1 alleato)"
                                    : "✦✦ 2 Cristalli (offri 2 alleati)"
                            )
                    );
                GUILayout.Label(costLabel, _bodyStyle);

                var atk = fieldChar != null ? fieldChar.CurrentAttack : def.Attack;
                var defStat = fieldChar != null ? fieldChar.CurrentDefense : def.Defense;
                var bonusTag = "";
                if (fieldChar != null && fieldChar.HasTerrainResonance)
                {
                    bonusTag = "  [RISONANZA!]";
                }
                else if (fieldChar != null && fieldChar.HasTerrainAffinity)
                {
                    bonusTag = "  [TERRENO +]";
                }

                GUILayout.Label("ATK " + atk + "  /  DEF " + defStat + bonusTag, _headingStyle);
            }
            else
            {
                GUILayout.Label("✧ Carta Magia", _headingStyle);
            }

            GUILayout.Space(2f);
            GUILayout.Label(def.Description, _bodyStyle);

            if (
                _table.SelectedHandCard != null
                && _table.SelectedHandCard.InstanceId == card.InstanceId
            )
            {
                var note =
                    req > _table.SelectedTributes.Count
                        ? "Offri "
                            + (req - _table.SelectedTributes.Count)
                            + " alleato/i sul campo come Cristallo!"
                        : "Clicca uno slot verde sul tavolo.";
                GUILayout.Label(note, _titleStyle);
            }

            GUILayout.EndArea();
        }

        private void DrawRulesModal()
        {
            var mw = Mathf.Min(780f, Screen.width - 60f);
            var mh = Mathf.Min(520f, Screen.height - 90f);
            var modalRect = new Rect(
                (Screen.width - mw) * 0.5f,
                (Screen.height - mh) * 0.5f,
                mw,
                mh
            );

            GUILayout.BeginArea(modalRect, _parchmentStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("MANUALE DEL DUELLANTE — REALITIES", _titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Chiudi [Esc]", _buttonStyle, GUILayout.Width(112f)))
            {
                _showRules = false;
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            string[] tabs =
            {
                "Fasi del Turno",
                "Cristalli ✦",
                "Terreni & Combo",
                "Trasformazioni & Comandi",
            };
            GUILayout.BeginHorizontal();
            for (var i = 0; i < tabs.Length; i++)
            {
                var style = i == _rulesTab ? _activeTabStyle : _buttonStyle;
                if (GUILayout.Button(tabs[i], style, GUILayout.Height(30f)))
                {
                    _rulesTab = i;
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(10f);

            _rulesScroll = GUILayout.BeginScrollView(_rulesScroll);
            if (_rulesTab == 0)
            {
                DrawRulesParagraph(
                    "Struttura del Campo",
                    "Ogni duellante controlla 1 slot ATTIVA (fronte di battaglia) e 3 slot PANCHINA (riserva strategica). Si vince portando l'avversario a 0 LP (partenza: 4000 LP) o facendogli esaurire il mazzo."
                );
                DrawRulesParagraph(
                    "1. Fase di Pesca",
                    "All'inizio del tuo turno clicca sul Mazzo o premi 'Pesca Carta dal Mazzo' (oppure suona la campana d'ottone!)."
                );
                DrawRulesParagraph(
                    "2. Fase Principale",
                    "Evoca 1 Personaggio in Attiva o in Panchina (in Attacco o Coperta in Difesa). Puoi attivare quante Magie vuoi, scambiare 1 volta l'Attiva con una Panchina, cambiare posizione a carte giocate in turni precedenti e usare le Trasformazioni!"
                );
                DrawRulesParagraph(
                    "3. Fase di Attacco (opzionale)",
                    "Dal Turno 2 in poi, entra in Fase di Attacco e clicca la carta Attiva nemica (o premi 'Attacca!'). Se lo slot Attivo nemico è vuoto colpisci direttamente i suoi Life Points!"
                );
                DrawRulesParagraph(
                    "4. Fine Turno",
                    "Premi 'Fine Turno' o clicca la campana d'ottone per passare il turno all'Avversario AI."
                );
            }
            else if (_rulesTab == 1)
            {
                DrawRulesParagraph(
                    "Il Sistema dei Cristalli di Realtà (ispirato a Inscryption)",
                    "In alto a destra su ogni carta trovi un medaglione che indica quanti alleati già in campo devi canalizzare (offrire come Cristalli di Realtà) per evocarla:"
                );
                DrawRulesParagraph(
                    "○  Base — 0 Cristalli (Livelli 1–4)",
                    "Evocazione gratuita in uno slot libero. Esempi: Tessitore Urbano, Ferro Vermiglio, Fynn Lama d'Oro, Leo Prisma."
                );
                DrawRulesParagraph(
                    "✦  1 Cristallo (Livelli 5–6)",
                    "Seleziona 1 alleato sul campo come offerta, poi clicca lo slot di evocazione (anche lo stesso slot appena liberato!). Esempi: Martello di Tempesta, Spettro Notturno, Ronin del Tempo, Dottor Maschera."
                );
                DrawRulesParagraph(
                    "✦✦  2 Cristalli (Livelli 7–8)",
                    "Seleziona 2 alleati sul campo per scatenare i boss supremo del multiverso! Esempi: Colosso Smeraldo, Figlio del Sole, Titano dell'Eclissi."
                );
            }
            else if (_rulesTab == 2)
            {
                DrawRulesParagraph(
                    "Terreni Interattivi & Biomi (ispirato a Card Wars)",
                    "Ogni casella del tavolo si trasforma fisicamente nel bioma dell'universo evocato! Quando un personaggio combatte sul proprio bioma attiva il Bonus Affinità:"
                );
                DrawRulesParagraph(
                    "• Terra Nova — Piattaforma Cosmica",
                    "+300 ATK (eroi tecnologici, urbani, del tuono e gamma)."
                );
                DrawRulesParagraph(
                    "• Metropoli d'Ombra — Vicolo Piovoso",
                    "+200 ATK / +300 DEF (vigilanti gotici, velocisti, amazzoni e campioni solari)."
                );
                DrawRulesParagraph(
                    "• Dimensione Cartone — Fenditura d'Inchiostro",
                    "+250 ATK / +250 DEF (avventurieri, samurai del tempo, mutaforma)."
                );
                DrawRulesParagraph(
                    "• Crogiolo dei Nemici — Forgia Vulcanica",
                    "+400 ATK / -100 DEF (sovrani del caos, demoni, stregoni e titani)."
                );
                DrawRulesParagraph(
                    "Risonanza (+200 ATK extra!)",
                    "Se il tuo personaggio ATTIVO ha almeno una casella PANCHINA dello stesso universo, sprigiona la Risonanza per un ulteriore +200 ATK! Usa le Magie Terraform (Faro Orbitale, Acquazzone Noir, Secchio d'Inchiostro, Colata Abissale) per plasmare il campo."
                );
            }
            else
            {
                DrawRulesParagraph(
                    "Trasformazione — L'Anello Prismatico di Leo Prisma",
                    "Leo Prisma porta un misterioso Anello Prismatico al dito. Quando è scoperto in posizione di Attacco durante la Fase Principale, puoi trasformarlo GRATIS una volta per turno:"
                );
                DrawRulesParagraph(
                    "• Pyro-Vortex (ATK 2100 / DEF 1300)",
                    "Forma solare offensiva: infligge subito 300 danni all'avversario quando si trasforma!"
                );
                DrawRulesParagraph(
                    "• Diamantide (ATK 1400 / DEF 2300)",
                    "Forma cristallina difensiva: ti fa recuperare subito 300 Life Points quando si trasforma!"
                );
                DrawRulesParagraph(
                    "Comandi Tastiera & Mouse",
                    "Al Tavolo: Click su carta/slot/mazzo/campana d'ottone · [H] Manuale Regole · [S] o [Tab] Alzati dal tavolo.\nNel Covo Segreto: WASD / Frecce per camminare · Mouse per guardarti intorno · [E] Siediti vicino al tavolo · [Tab] Torna subito al tavolo · [Esc] Blocca/Sblocca cursore."
                );
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawRulesParagraph(string heading, string body)
        {
            GUILayout.Label(heading, _headingStyle);
            GUILayout.Label(body, _bodyStyle);
            GUILayout.Space(8f);
        }

        private void DrawLogDrawer()
        {
            var rect = new Rect(Screen.width - 344f, 66f, 330f, 240f);
            GUILayout.BeginArea(rect, _panelStyle);
            GUILayout.Label("REGISTRO EVENTI", _titleStyle);
            _logScroll = GUILayout.BeginScrollView(_logScroll);
            var log = _session.RecentLog;
            for (var i = log.Count - 1; i >= 0; i--)
            {
                GUILayout.Label(log[i], _bodyStyle);
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private CardInstance GetInspectedCard(
            DuelEngine engine,
            PlayerBoard p1,
            out FieldCharacter fieldChar
        )
        {
            fieldChar = null;
            if (_table.HoveredCard != null)
            {
                fieldChar = FindFieldCharacter(engine, _table.HoveredCard.InstanceId);
                return _table.HoveredCard;
            }

            if (_table.SelectedHandCard != null)
            {
                return _table.SelectedHandCard;
            }

            if (_table.SelectedFieldSlot.HasValue)
            {
                fieldChar = p1.GetCharacter(_table.SelectedFieldSlot.Value);
                if (fieldChar != null)
                {
                    return fieldChar.Card;
                }
            }

            return null;
        }

        private static FieldCharacter FindFieldCharacter(DuelEngine engine, int instanceId)
        {
            PlayerId[] players = { PlayerId.PlayerOne, PlayerId.PlayerTwo };
            for (var p = 0; p < players.Length; p++)
            {
                var board = engine.GetBoard(players[p]);
                if (
                    board.ActiveCharacter != null
                    && board.ActiveCharacter.Card.InstanceId == instanceId
                )
                {
                    return board.ActiveCharacter;
                }

                for (var b = 0; b < board.BenchZones.Count; b++)
                {
                    var bc = board.BenchZones[b];
                    if (bc != null && bc.Card.InstanceId == instanceId)
                    {
                        return bc;
                    }
                }
            }

            return null;
        }

        private static FieldSlot? FindFirstTransformableSlot(PlayerBoard board)
        {
            if (
                board.ActiveCharacter != null
                && board.ActiveCharacter.Position == BattlePosition.FaceUpAttack
                && !board.ActiveCharacter.HasTransformedThisTurn
                && board.ActiveCharacter.Card.Definition.TransformOptionIds.Count > 0
            )
            {
                return FieldSlot.Active;
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var bc = board.BenchZones[b];
                if (
                    bc != null
                    && bc.Position == BattlePosition.FaceUpAttack
                    && !bc.HasTransformedThisTurn
                    && bc.Card.Definition.TransformOptionIds.Count > 0
                )
                {
                    return FieldSlot.Bench(b);
                }
            }

            return null;
        }

        private static string FormatPhaseHeader(DuelPhase phase)
        {
            switch (phase)
            {
                case DuelPhase.Draw:
                    return "1. FASE DI PESCA";
                case DuelPhase.Main:
                    return "2. FASE PRINCIPALE";
                case DuelPhase.Battle:
                    return "3. FASE DI ATTACCO";
                case DuelPhase.End:
                    return "4. FINE TURNO";
                default:
                    return phase.ToString();
            }
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null)
            {
                return;
            }

            var bgTex = MakeSolidTex(new Color(0.08f, 0.08f, 0.12f, 0.92f));
            var parchTex = MakeSolidTex(new Color(0.11f, 0.10f, 0.13f, 0.96f));
            var btnTex = MakeSolidTex(new Color(0.93f, 0.87f, 0.74f, 0.98f));
            var activeTabTex = MakeSolidTex(new Color(0.96f, 0.74f, 0.28f, 1.0f));

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = bgTex;
            _panelStyle.padding = new RectOffset(10, 10, 7, 7);

            _parchmentStyle = new GUIStyle(GUI.skin.box);
            _parchmentStyle.normal.background = parchTex;
            _parchmentStyle.padding = new RectOffset(18, 18, 14, 14);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.fontSize = 13;
            _titleStyle.alignment = TextAnchor.MiddleCenter;
            _titleStyle.normal.textColor = new Color(0.98f, 0.94f, 0.82f);

            _headingStyle = new GUIStyle(GUI.skin.label);
            _headingStyle.fontStyle = FontStyle.Bold;
            _headingStyle.fontSize = 13;
            _headingStyle.alignment = TextAnchor.MiddleLeft;
            _headingStyle.normal.textColor = new Color(0.98f, 0.82f, 0.36f);

            _bodyStyle = new GUIStyle(GUI.skin.label);
            _bodyStyle.fontSize = 12;
            _bodyStyle.wordWrap = true;
            _bodyStyle.alignment = TextAnchor.MiddleLeft;
            _bodyStyle.normal.textColor = new Color(0.92f, 0.90f, 0.84f);

            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.fontStyle = FontStyle.Bold;
            _buttonStyle.fontSize = 12;
            _buttonStyle.normal.background = btnTex;
            _buttonStyle.normal.textColor = new Color(0.08f, 0.08f, 0.11f);
            _buttonStyle.hover.background = MakeSolidTex(new Color(1.0f, 0.95f, 0.82f, 1.0f));
            _buttonStyle.hover.textColor = new Color(0.06f, 0.06f, 0.09f);

            _activeTabStyle = new GUIStyle(_buttonStyle);
            _activeTabStyle.normal.background = activeTabTex;
            _activeTabStyle.normal.textColor = new Color(0.07f, 0.06f, 0.04f);
        }

        private static Texture2D MakeSolidTex(Color color)
        {
            var tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, color);
            tex.Apply();
            return tex;
        }
    }
}
