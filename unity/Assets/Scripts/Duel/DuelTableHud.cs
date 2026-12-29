using Realities.Core.Cards;
using Realities.Core.Duel;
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
        private Vector2 _logScroll;

        private GUIStyle _panelStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _buttonStyle;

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
                return;
            }

            DrawSeatedOverlay();
        }

        private void DrawExplorationOverlay()
        {
            // Minimalist center dot crosshair.
            GUI.color = new Color(0.96f, 0.92f, 0.80f, 0.85f);
            GUI.DrawTexture(
                new Rect(Screen.width * 0.5f - 2.5f, Screen.height * 0.5f - 2.5f, 5f, 5f),
                Texture2D.whiteTexture
            );
            GUI.color = Color.white;

            var barWidth = Mathf.Min(680f, Screen.width - 32f);
            var barRect = new Rect(
                (Screen.width - barWidth) * 0.5f,
                Screen.height - 62f,
                barWidth,
                46f
            );
            GUI.Box(barRect, GUIContent.none, _panelStyle);
            var hint = _cameraController.IsNearTable
                ? "COVO SEGRETO  |  WASD Muoviti · Mouse Guarda · [E] Siediti al Tavolo · [Esc] Cursore"
                : "COVO SEGRETO  |  WASD Muoviti · Mouse Guarda · Avvicinati al Tavolo · [Tab] Torna Subito";
            GUI.Label(barRect, hint, _titleStyle);
        }

        private void DrawSeatedOverlay()
        {
            var engine = _session.Engine;
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // Compact top bar (LP, Turn, Phase).
            var topRect = new Rect(14f, 12f, Screen.width - 28f, 44f);
            GUILayout.BeginArea(topRect, _panelStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "TU  " + p1.LifePoints + " LP  (Mazzo " + p1.Deck.Count + ")",
                _titleStyle,
                GUILayout.Width(250f)
            );
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                "TURNO "
                    + engine.TurnNumber
                    + "  —  "
                    + _session.GetPhaseDisplayName(engine.CurrentPhase),
                _titleStyle
            );
            GUILayout.FlexibleSpace();
            GUILayout.Label(
                "AI  " + p2.LifePoints + " LP  (Mazzo " + p2.Deck.Count + ")",
                _titleStyle,
                GUILayout.Width(230f)
            );
            if (GUILayout.Button("Log", _buttonStyle, GUILayout.Width(58f)))
            {
                _showLog = !_showLog;
            }

            if (GUILayout.Button("Nuovo", _buttonStyle, GUILayout.Width(72f)))
            {
                _session.StartNewDuel(engine.TurnNumber * 37 + 11);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            // Thin status hint line right under top bar.
            if (!string.IsNullOrEmpty(_session.LastStatusMessage))
            {
                var statusRect = new Rect((Screen.width - 680f) * 0.5f, 60f, 680f, 26f);
                GUI.Label(statusRect, _session.LastStatusMessage, _bodyStyle);
            }

            // Sleek bottom contextual action bar.
            var botW = Mathf.Min(780f, Screen.width - 28f);
            GUILayout.BeginArea(
                new Rect((Screen.width - botW) * 0.5f, Screen.height - 54f, botW, 44f),
                _panelStyle
            );
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Alzati [S]", _buttonStyle, GUILayout.Width(102f)))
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

            // Comic Card Inspector panel on bottom-left when hovering or selecting a card.
            var inspected = _table.HoveredCard ?? _table.SelectedHandCard;
            if (inspected != null)
            {
                DrawCardInspector(inspected, engine);
            }

            // Optional collapsible event log on top-right.
            if (_showLog)
            {
                DrawLogDrawer();
            }

            // Center victory banner overlay.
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

        private void DrawCardInspector(CardInstance card, DuelEngine engine)
        {
            var def = card.Definition;
            var rect = new Rect(14f, Screen.height - 238f, 300f, 174f);
            GUILayout.BeginArea(rect, _panelStyle);
            GUILayout.Label(def.Name, _titleStyle);

            var universeLabel = def.UniverseId;
            if (_session.Catalog.TryGetUniverse(def.UniverseId, out var universe))
            {
                universeLabel = universe.DisplayName + " (" + universe.TerrainName + ")";
            }

            GUILayout.Label(universeLabel, _bodyStyle);
            if (def.CardType == CardType.Character)
            {
                var req = engine.Rules.GetRequiredTributes(def);
                GUILayout.Label(
                    "Lv."
                        + def.Level
                        + "  |  ATK "
                        + def.Attack
                        + " / DEF "
                        + def.Defense
                        + (req > 0 ? "  |  Tributi: " + req : ""),
                    _bodyStyle
                );
            }
            else
            {
                GUILayout.Label("Carta Magia", _bodyStyle);
            }

            GUILayout.Space(4f);
            GUILayout.Label(def.Description, _bodyStyle);
            if (
                _table.SelectedHandCard != null
                && _table.SelectedHandCard.InstanceId == card.InstanceId
            )
            {
                var req = engine.Rules.GetRequiredTributes(def);
                var note =
                    req > _table.SelectedTributes.Count
                        ? "Seleziona "
                            + (req - _table.SelectedTributes.Count)
                            + " tributo/i sul campo!"
                        : "Clicca uno slot verde sul tavolo per giocarla.";
                GUILayout.Label(note, _titleStyle);
            }

            GUILayout.EndArea();
        }

        private void DrawLogDrawer()
        {
            var rect = new Rect(Screen.width - 344f, 64f, 330f, 240f);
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

        private void EnsureStyles()
        {
            if (_panelStyle != null)
            {
                return;
            }

            var bgTex = new Texture2D(1, 1);
            bgTex.SetPixel(0, 0, new Color(0.08f, 0.08f, 0.11f, 0.90f));
            bgTex.Apply();

            var btnTex = new Texture2D(1, 1);
            btnTex.SetPixel(0, 0, new Color(0.92f, 0.87f, 0.76f, 0.96f));
            btnTex.Apply();

            _panelStyle = new GUIStyle(GUI.skin.box);
            _panelStyle.normal.background = bgTex;
            _panelStyle.padding = new RectOffset(10, 10, 7, 7);

            _titleStyle = new GUIStyle(GUI.skin.label);
            _titleStyle.fontStyle = FontStyle.Bold;
            _titleStyle.fontSize = 13;
            _titleStyle.alignment = TextAnchor.MiddleCenter;
            _titleStyle.normal.textColor = new Color(0.97f, 0.93f, 0.83f);

            _bodyStyle = new GUIStyle(GUI.skin.label);
            _bodyStyle.fontSize = 12;
            _bodyStyle.wordWrap = true;
            _bodyStyle.alignment = TextAnchor.MiddleLeft;
            _bodyStyle.normal.textColor = new Color(0.88f, 0.86f, 0.82f);

            _buttonStyle = new GUIStyle(GUI.skin.button);
            _buttonStyle.normal.background = btnTex;
            _buttonStyle.hover.background = btnTex;
            _buttonStyle.active.background = btnTex;
            _buttonStyle.fontStyle = FontStyle.Bold;
            _buttonStyle.fontSize = 12;
            _buttonStyle.normal.textColor = new Color(0.08f, 0.08f, 0.11f);
            _buttonStyle.hover.textColor = new Color(0.68f, 0.18f, 0.14f);
        }
    }
}
