using System;
using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Unity.InputHandling;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Realities.Unity.Duel
{
    public sealed class DuelTableHud : MonoBehaviour
    {
        private const float StartingLifePoints = 4000f;
        private static readonly PlayerId[] BothPlayers = { PlayerId.PlayerOne, PlayerId.PlayerTwo };

        private struct InspectorState : IEquatable<InspectorState>
        {
            public bool HasCard;
            public int InstanceId;
            public string CardId;
            public int Atk;
            public int Def;
            public int Weight;
            public int Stance;
            public bool HasFieldChar;
            public int Gen;
            public int ExpAtk;
            public int ExpDef;
            public int WeightMod;
            public bool HasResonance;
            public int TribCount;
            public bool TribSatisfied;
            public bool IsSelectedHand;

            public bool Equals(InspectorState other)
            {
                return HasCard == other.HasCard
                    && InstanceId == other.InstanceId
                    && string.Equals(CardId, other.CardId, StringComparison.Ordinal)
                    && Atk == other.Atk
                    && Def == other.Def
                    && Weight == other.Weight
                    && Stance == other.Stance
                    && HasFieldChar == other.HasFieldChar
                    && Gen == other.Gen
                    && ExpAtk == other.ExpAtk
                    && ExpDef == other.ExpDef
                    && WeightMod == other.WeightMod
                    && HasResonance == other.HasResonance
                    && TribCount == other.TribCount
                    && TribSatisfied == other.TribSatisfied
                    && IsSelectedHand == other.IsSelectedHand;
            }
        }

        private struct ActionStripState : IEquatable<ActionStripState>
        {
            public int Mode; // 0=hidden, 1=battle, 2=hand, 3=field
            public int IntA;
            public int IntB;
            public int IntC;
            public int IntD;
            public int IntE;
            public int Flags;
            public string CardId;

            public bool Equals(ActionStripState other)
            {
                return Mode == other.Mode
                    && IntA == other.IntA
                    && IntB == other.IntB
                    && IntC == other.IntC
                    && IntD == other.IntD
                    && IntE == other.IntE
                    && Flags == other.Flags
                    && string.Equals(CardId, other.CardId, StringComparison.Ordinal);
            }
        }

        private struct DockState : IEquatable<DockState>
        {
            public bool Initialized;
            public DuelStatus Status;
            public bool IsMyTurn;
            public DuelPhase Phase;
            public bool HasReadyAttacker;
            public bool CanEnterBattle;
            public bool EnemyHasTank;

            public bool Equals(DockState other)
            {
                return Initialized == other.Initialized
                    && Status == other.Status
                    && IsMyTurn == other.IsMyTurn
                    && Phase == other.Phase
                    && HasReadyAttacker == other.HasReadyAttacker
                    && CanEnterBattle == other.CanEnterBattle
                    && EnemyHasTank == other.EnemyHasTank;
            }
        }

        private DuelSessionController _session;
        private DuelTable3DController _table;
        private HideoutCameraAndPlayerController _cameraController;
        private SecretHideoutBuilder _hideout;

        private PanelSettings _panelSettings;
#if UNITY_6000_5_OR_NEWER
        private PanelRenderer _panelRenderer;
        private int _uiVersion = -1;
#else
        private UIDocument _uiDocument;
#endif
        private VisualElement _root;

        // Top-level state layers
        private VisualElement _seatedLayer;
        private VisualElement _exploreOverlay;
        private VisualElement _rulesBackdrop;
        private VisualElement _endgameBackdrop;
        private VisualElement _inputWarningWrap;
        private VisualElement _splashWrap;
        private VisualElement _splashToast;

        // Scoreboard elements
        private Label _playerLpLabel;
        private VisualElement _playerLpFill;
        private Label _playerDeckPill;
        private Label _playerGravePill;
        private Label _playerFieldPill;
        private Label _playerTrapPill;
        private Label _playerSummonPill;

        private Label _enemyLpLabel;
        private VisualElement _enemyLpFill;
        private Label _enemyDeckPill;
        private Label _enemyGravePill;
        private Label _enemyFieldPill;
        private Label _enemyTrapPill;

        private Label _turnBadge;
        private Button _phaseDrawBtn;
        private Button _phaseMainBtn;
        private Button _phaseBattleBtn;
        private Button _phaseEndBtn;
        private Button _toasterBtn;

        private Label _statusBanner;
        private Label _splashTitle;
        private Label _splashSubtitle;

        // Inspector elements (5-band exact anatomy)
        private VisualElement _inspectorPanel;
        private Label _inspectorName;
        private Label _inspectorTypeBadge;
        private Label _inspectorCostPill;
        private Label _inspectorUniverse;
        private VisualElement _inspectorArtFrame;
        private VisualElement _inspectorArtImage;
        private Label _inspectorMetaText;
        private Label _inspectorStancePill;
        private Label _inspectorDesc;
        private Label _inspectorBonusTag;
        private VisualElement _inspectorStatsRow;
        private Label _inspectorAtkValue;
        private Label _inspectorDefValue;
        private Label _inspectorHint;

        // Contextual strip + bottom dock
        private VisualElement _actionStripWrap;
        private VisualElement _actionStrip;
        private VisualElement _bottomDockCenter;

        // Log drawer
        private VisualElement _logDrawer;
        private ScrollView _logScroll;

        // Rules modal
        private readonly List<Button> _rulesTabButtons = new List<Button>();
        private ScrollView _rulesScroll;

        // Exploration
        private VisualElement _reticle;
        private Label _exploreHint;
        private Button _exploreSitBtn;

        // Endgame
        private Label _endgameTitle;
        private Label _endgameReason;
        private Label _endgameScore;

        // Cached artwork textures for clean Inspector display
        private readonly Dictionary<string, Texture2D> _rawArtCache =
            new Dictionary<string, Texture2D>();

        // CRT analog horror overlay
        private VisualElement _crtOverlay;
        private VisualElement _crtHumBar;
        private Texture2D _crtScanlineTex;
        private bool _showCrt = true;
        private bool _toasterMode;
        private float _crtBarPos = -12f;

        // Cached reactive state
        private bool _showRules;
        private bool _showLog;
        private int _rulesTab;
        private float _displayedPlayerLp = StartingLifePoints;
        private float _displayedEnemyLp = StartingLifePoints;
        private float _splashTimer;
        private ActionStripState _lastActionState;
        private DockState _lastDockState;
        private InspectorState _lastInspectorState;
        private int _lastLogCount = -1;
        private string _lastStatusText = string.Empty;
        private int _lastRulesTabRendered = -1;
        private Texture2D _lastCardArtTex;

        private int _lastShowCrt = -1;
        private int _lastExploreNear = -1;
        private int _lastExploreLooking = -1;
        private bool _lastInputWarningVisible;
        private int _lastP1Lp = -1;
        private int _lastP1Deck = -1;
        private int _lastP1Grave = -1;
        private string _lastP1FieldId;
        private int _lastP1Traps = -1;
        private int _lastCanSummon = -1;
        private int _lastP2Lp = -1;
        private int _lastP2Deck = -1;
        private int _lastP2Grave = -1;
        private string _lastP2FieldId;
        private int _lastP2Traps = -1;
        private int _lastTurnNumber = -1;
        private int _lastIsPlayerTurn = -1;
        private int _lastPhase = -1;
        private int _lastStatusEmpty = -1;
        private int _lastNeedTribute = -1;
        private float _lastDisplayedP1Pct = -1f;
        private float _lastDisplayedP2Pct = -1f;
        private int _lastEndgameShown = -1;
        private int _lastEndgameWon = -1;
        private int _lastEndgameP1Lp = -1;
        private int _lastEndgameP2Lp = -1;

        public bool IsModalOpen
        {
            get { return _showRules; }
        }

        public void Initialize(
            DuelSessionController session,
            DuelTable3DController table,
            HideoutCameraAndPlayerController cameraController,
            SecretHideoutBuilder hideout = null
        )
        {
            _session = session;
            _table = table;
            _cameraController = cameraController;
            _hideout = hideout;
            EnsurePanelMounted();
        }

        private void ResetDirtyCaches()
        {
            _lastActionState = default(ActionStripState);
            _lastDockState = default(DockState);
            _lastInspectorState = default(InspectorState);
            _lastStatusText = string.Empty;
            _lastLogCount = -1;
            _lastRulesTabRendered = -1;
            _lastCardArtTex = null;
            _lastShowCrt = -1;
            _lastExploreNear = -1;
            _lastExploreLooking = -1;
            _lastInputWarningVisible = false;
            _lastP1Lp = -1;
            _lastP1Deck = -1;
            _lastP1Grave = -1;
            _lastP1FieldId = null;
            _lastP1Traps = -1;
            _lastCanSummon = -1;
            _lastP2Lp = -1;
            _lastP2Deck = -1;
            _lastP2Grave = -1;
            _lastP2FieldId = null;
            _lastP2Traps = -1;
            _lastTurnNumber = -1;
            _lastIsPlayerTurn = -1;
            _lastPhase = -1;
            _lastStatusEmpty = -1;
            _lastNeedTribute = -1;
            _lastDisplayedP1Pct = -1f;
            _lastDisplayedP2Pct = -1f;
            _lastEndgameShown = -1;
            _lastEndgameWon = -1;
            _lastEndgameP1Lp = -1;
            _lastEndgameP2Lp = -1;
        }

        public bool IsPointerOverUi(Vector2 screenPosBottomLeft)
        {
            if (_showRules)
            {
                return true;
            }

            if (_root == null || _root.panel == null)
            {
                return false;
            }

            var topLeft = new Vector2(screenPosBottomLeft.x, Screen.height - screenPosBottomLeft.y);
            var panelPos = RuntimePanelUtils.ScreenToPanel(_root.panel, topLeft);
            var picked = _root.panel.Pick(panelPos);
            return picked != null && picked != _root && picked != _root.panel.visualTree;
        }

        public void ShowSplashToast(string title, string subtitle, Color accentColor)
        {
            if (_splashToast == null || _splashTitle == null || _splashSubtitle == null)
            {
                return;
            }

            _splashTitle.text = title;
            _splashSubtitle.text = subtitle;
            _splashToast.style.borderLeftColor = accentColor;
            _splashToast.style.borderTopColor = accentColor;
            _splashToast.style.scale = new Scale(new Vector3(1.06f, 1.06f, 1f));
            _splashWrap.style.display = DisplayStyle.Flex;
            _splashTimer = 1.65f;
        }

        private void EnsurePanelMounted()
        {
            if (_panelSettings == null)
            {
                _panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                _panelSettings.name = "RealitiesHudPanelSettings";
                _panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                _panelSettings.referenceResolution = new Vector2Int(1920, 1080);
                _panelSettings.match = 0.5f;
                _panelSettings.sortingOrder = 10;

                var theme = Resources.Load<ThemeStyleSheet>("UI/RealitiesTheme");
                if (theme != null)
                {
                    _panelSettings.themeStyleSheet = theme;
                }
            }

#if UNITY_6000_5_OR_NEWER
            if (_panelRenderer == null)
            {
                _panelRenderer = GetComponent<PanelRenderer>();
                if (_panelRenderer == null)
                {
                    _panelRenderer = gameObject.AddComponent<PanelRenderer>();
                }

                _panelRenderer.panelSettings = _panelSettings;
                _panelRenderer.RegisterUIReloadCallback(OnUIReload);
            }
#else
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
                if (_uiDocument == null)
                {
                    _uiDocument = gameObject.AddComponent<UIDocument>();
                }

                _uiDocument.panelSettings = _panelSettings;
                BuildUiTree(_uiDocument.rootVisualElement);
            }
#endif
        }

#if UNITY_6000_5_OR_NEWER
        private void OnUIReload(PanelRenderer renderer, VisualElement root, int version)
        {
            if (_uiVersion == version && _root == root)
            {
                return;
            }

            _uiVersion = version;
            BuildUiTree(root);
        }
#endif

        private void OnDestroy()
        {
#if UNITY_6000_5_OR_NEWER
            if (_panelRenderer != null)
            {
                _panelRenderer.UnregisterUIReloadCallback(OnUIReload);
            }
#endif
            foreach (var kv in _rawArtCache)
            {
                if (kv.Value != null)
                {
                    Object.Destroy(kv.Value);
                }
            }

            _rawArtCache.Clear();

            if (_crtScanlineTex != null)
            {
                Object.Destroy(_crtScanlineTex);
                _crtScanlineTex = null;
            }

            if (_panelSettings != null)
            {
                Object.Destroy(_panelSettings);
            }
        }

        private void Update()
        {
            if (RealitiesInput.WasRulesTogglePressed())
            {
                ToggleRules();
            }
            else if (_showRules && RealitiesInput.WasEscapePressed())
            {
                SetRulesVisible(false);
            }

            if (_root == null || _session == null || _session.Engine == null)
            {
                return;
            }

            if (_cameraController == null)
            {
                return;
            }

            UpdateSplashToast();
            UpdateInputWarning();
            UpdateCrtOverlay();

            var isSeated = _cameraController.IsSeated;
            _seatedLayer.style.display = isSeated ? DisplayStyle.Flex : DisplayStyle.None;
            _exploreOverlay.style.display = isSeated ? DisplayStyle.None : DisplayStyle.Flex;

            if (!isSeated)
            {
                UpdateExplorationHud();
            }
            else
            {
                UpdateSeatedHud();
            }

            _rulesBackdrop.style.display = _showRules ? DisplayStyle.Flex : DisplayStyle.None;
            if (_showRules && _lastRulesTabRendered != _rulesTab)
            {
                RenderRulesTab(_rulesTab);
            }
        }

        private void UpdateCrtOverlay()
        {
            if (_crtOverlay == null)
            {
                return;
            }

            var crtInt = _showCrt ? 1 : 0;
            if (crtInt != _lastShowCrt)
            {
                _lastShowCrt = crtInt;
                _crtOverlay.style.display = _showCrt ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (!_showCrt || _toasterMode || _crtHumBar == null)
            {
                return;
            }

            _crtBarPos += Time.deltaTime * 11.5f;
            if (_crtBarPos > 112f)
            {
                _crtBarPos = -14f;
            }

            _crtHumBar.style.top = new Length(_crtBarPos, LengthUnit.Percent);
        }

        private void UpdateSplashToast()
        {
            if (_splashTimer > 0f)
            {
                _splashTimer -= Time.deltaTime;
                if (_splashTimer < 1.5f)
                {
                    _splashToast.style.scale = new Scale(Vector3.one);
                }

                if (_splashTimer <= 0f)
                {
                    _splashWrap.style.display = DisplayStyle.None;
                }
            }
        }

        private void UpdateInputWarning()
        {
            var mismatch = RealitiesInput.IsInputBackendMismatchDetected;
            if (mismatch != _lastInputWarningVisible)
            {
                _lastInputWarningVisible = mismatch;
                _inputWarningWrap.style.display = mismatch ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void UpdateExplorationHud()
        {
            var near = _cameraController.IsNearTable;
            var looking = _cameraController.IsLookingAtTable;
            var nearInt = near ? 1 : 0;
            var lookInt = looking ? 1 : 0;
            if (nearInt == _lastExploreNear && lookInt == _lastExploreLooking)
            {
                return;
            }

            _lastExploreNear = nearInt;
            _lastExploreLooking = lookInt;
            _reticle.EnableInClassList("reticle--active", looking || near);
            _exploreHint.text = near
                ? "WASD Cammina · Mouse Guarda (o Tasto Destro) · [E] Siediti · [Tab] Torna al Tavolo · [H] Regole"
                : "WASD Cammina · Mouse Guarda (o Tasto Destro) · Avvicinati al Tavolo · [Tab] Torna · [H] Regole";
            _exploreSitBtn.style.display = DisplayStyle.Flex;
        }

        private void UpdateSeatedHud()
        {
            var engine = _session.Engine;
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            var maxLp = Mathf.Max(StartingLifePoints, engine.Rules.StartingLifePoints);
            if (Mathf.Abs(_displayedPlayerLp - p1.LifePoints) > 0.5f)
            {
                _displayedPlayerLp = Mathf.Lerp(
                    _displayedPlayerLp,
                    p1.LifePoints,
                    Time.deltaTime * 10f
                );
            }
            else
            {
                _displayedPlayerLp = p1.LifePoints;
            }

            if (Mathf.Abs(_displayedEnemyLp - p2.LifePoints) > 0.5f)
            {
                _displayedEnemyLp = Mathf.Lerp(
                    _displayedEnemyLp,
                    p2.LifePoints,
                    Time.deltaTime * 10f
                );
            }
            else
            {
                _displayedEnemyLp = p2.LifePoints;
            }

            var p1Pct = Mathf.Clamp01(_displayedPlayerLp / maxLp) * 100f;
            var p2Pct = Mathf.Clamp01(_displayedEnemyLp / maxLp) * 100f;

            if (p1.LifePoints != _lastP1Lp)
            {
                _lastP1Lp = p1.LifePoints;
                _playerLpLabel.text = p1.LifePoints + " LP";
                _playerLpLabel.EnableInClassList("lp-readout--danger", p1.LifePoints <= 1000);
                _playerLpFill.EnableInClassList("lp-bar-fill--low", p1.LifePoints <= 1200);
            }

            if (Mathf.Abs(p1Pct - _lastDisplayedP1Pct) > 0.05f)
            {
                _lastDisplayedP1Pct = p1Pct;
                _playerLpFill.style.width = new Length(p1Pct, LengthUnit.Percent);
            }

            if (p1.Deck.Count != _lastP1Deck)
            {
                _lastP1Deck = p1.Deck.Count;
                _playerDeckPill.text = "MAZZO " + p1.Deck.Count;
            }

            if (p1.Graveyard.Count != _lastP1Grave)
            {
                _lastP1Grave = p1.Graveyard.Count;
                _playerGravePill.text = "SCARTI " + p1.Graveyard.Count;
            }

            var p1FieldId = p1.FieldCard != null ? p1.FieldCard.Definition.Id : string.Empty;
            if (!string.Equals(p1FieldId, _lastP1FieldId, StringComparison.Ordinal))
            {
                _lastP1FieldId = p1FieldId;
                _playerFieldPill.text =
                    p1.FieldCard != null
                        ? "CAMPO: " + Shorten(p1.FieldCard.Definition.Name, 12)
                        : "CAMPO —";
            }

            var p1Traps = CountSetTraps(p1);
            if (p1Traps != _lastP1Traps)
            {
                _lastP1Traps = p1Traps;
                _playerTrapPill.text = "TRAP " + p1Traps;
            }

            var canSummonNow =
                engine.Status == DuelStatus.InProgress
                && engine.ActivePlayer == PlayerId.PlayerOne
                && p1.NormalSummonsUsedThisTurn < engine.Rules.NormalSummonsPerTurn;
            var canSummonInt = canSummonNow ? 1 : 0;
            if (canSummonInt != _lastCanSummon)
            {
                _lastCanSummon = canSummonInt;
                _playerSummonPill.text = canSummonNow ? "EVOC. OK" : "USATA";
                _playerSummonPill.EnableInClassList("meta-pill--ready", canSummonNow);
                _playerSummonPill.EnableInClassList("meta-pill--used", !canSummonNow);
            }

            if (p2.LifePoints != _lastP2Lp)
            {
                _lastP2Lp = p2.LifePoints;
                _enemyLpLabel.text = p2.LifePoints + " LP";
                _enemyLpLabel.EnableInClassList("lp-readout--danger", p2.LifePoints <= 1000);
                _enemyLpFill.EnableInClassList("lp-bar-fill--low", p2.LifePoints <= 1200);
            }

            if (Mathf.Abs(p2Pct - _lastDisplayedP2Pct) > 0.05f)
            {
                _lastDisplayedP2Pct = p2Pct;
                _enemyLpFill.style.width = new Length(p2Pct, LengthUnit.Percent);
            }

            if (p2.Deck.Count != _lastP2Deck)
            {
                _lastP2Deck = p2.Deck.Count;
                _enemyDeckPill.text = "MAZZO " + p2.Deck.Count;
            }

            if (p2.Graveyard.Count != _lastP2Grave)
            {
                _lastP2Grave = p2.Graveyard.Count;
                _enemyGravePill.text = "SCARTI " + p2.Graveyard.Count;
            }

            var p2FieldId = p2.FieldCard != null ? p2.FieldCard.Definition.Id : string.Empty;
            if (!string.Equals(p2FieldId, _lastP2FieldId, StringComparison.Ordinal))
            {
                _lastP2FieldId = p2FieldId;
                _enemyFieldPill.text =
                    p2.FieldCard != null
                        ? "CAMPO: " + Shorten(p2.FieldCard.Definition.Name, 12)
                        : "CAMPO —";
            }

            var p2Traps = CountSetTraps(p2);
            if (p2Traps != _lastP2Traps)
            {
                _lastP2Traps = p2Traps;
                _enemyTrapPill.text = "TRAP " + p2Traps;
            }

            var isPlayerTurn =
                engine.ActivePlayer == PlayerId.PlayerOne && !_session.IsAiTurnRunning;
            var isPlayerTurnInt = isPlayerTurn ? 1 : 0;
            if (engine.TurnNumber != _lastTurnNumber || isPlayerTurnInt != _lastIsPlayerTurn)
            {
                _lastTurnNumber = engine.TurnNumber;
                _lastIsPlayerTurn = isPlayerTurnInt;
                _turnBadge.text =
                    "TURNO " + engine.TurnNumber + (isPlayerTurn ? " · TUO TURNO" : " · TURNO AI");
                _turnBadge.EnableInClassList("turn-badge--ai", !isPlayerTurn);
            }

            var phaseInt = (int)engine.CurrentPhase;
            if (phaseInt != _lastPhase)
            {
                _lastPhase = phaseInt;
                UpdatePhaseStepStyle(_phaseDrawBtn, DuelPhase.Draw, engine.CurrentPhase);
                UpdatePhaseStepStyle(_phaseMainBtn, DuelPhase.Main, engine.CurrentPhase);
                UpdatePhaseStepStyle(_phaseBattleBtn, DuelPhase.Battle, engine.CurrentPhase);
                UpdatePhaseStepStyle(_phaseEndBtn, DuelPhase.End, engine.CurrentPhase);
            }

            var statusText = _session.LastStatusMessage ?? string.Empty;
            if (statusText != _lastStatusText)
            {
                _lastStatusText = statusText;
                _statusBanner.text = statusText;
            }

            var statusEmptyInt = string.IsNullOrEmpty(statusText) ? 1 : 0;
            if (statusEmptyInt != _lastStatusEmpty)
            {
                _lastStatusEmpty = statusEmptyInt;
                _statusBanner.style.display =
                    statusEmptyInt == 1 ? DisplayStyle.None : DisplayStyle.Flex;
            }

            var needTribute =
                _table != null
                && _table.SelectedHandCard != null
                && _table.SelectedHandCard.Definition.IsUnit
                && !IsTributeSatisfiedForInspector(engine, p1, _table.SelectedHandCard.Definition);
            var needTributeInt = (isPlayerTurn && needTribute) ? 1 : 0;
            if (needTributeInt != _lastNeedTribute || isPlayerTurnInt != _lastIsPlayerTurn)
            {
                _lastNeedTribute = needTributeInt;
                _statusBanner.EnableInClassList("status-banner--ai", !isPlayerTurn);
                _statusBanner.EnableInClassList(
                    "status-banner--tribute",
                    isPlayerTurn && needTribute
                );
            }

            UpdateCardInspector(engine, p1);
            UpdateActionStrip(engine, p1, p2);
            UpdateBottomDock(engine, p1, p2);

            _logDrawer.style.display = _showLog ? DisplayStyle.Flex : DisplayStyle.None;
            if (_showLog && _session.RecentLog.Count != _lastLogCount)
            {
                RebuildLogEntries();
            }

            var isFinished = engine.Status == DuelStatus.Finished;
            var endgameShownInt = isFinished ? 1 : 0;
            if (endgameShownInt != _lastEndgameShown)
            {
                _lastEndgameShown = endgameShownInt;
                _endgameBackdrop.style.display = isFinished ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (isFinished)
            {
                var won = engine.Winner == PlayerId.PlayerOne;
                var wonInt = won ? 1 : 0;
                if (
                    wonInt != _lastEndgameWon
                    || p1.LifePoints != _lastEndgameP1Lp
                    || p2.LifePoints != _lastEndgameP2Lp
                )
                {
                    _lastEndgameWon = wonInt;
                    _lastEndgameP1Lp = p1.LifePoints;
                    _lastEndgameP2Lp = p2.LifePoints;
                    _endgameTitle.text = won ? "VITTORIA!" : "SCONFITTA";
                    _endgameTitle.EnableInClassList("endgame-title--defeat", !won);
                    _endgameReason.text = _session.FormatDuelEnded();
                    _endgameScore.text =
                        "TU " + p1.LifePoints + " LP   —   AI " + p2.LifePoints + " LP";
                }
            }
        }

        private static int CountSetTraps(PlayerBoard board)
        {
            var count = 0;
            for (var i = 0; i < board.TrapZones.Count; i++)
            {
                if (board.TrapZones[i] != null)
                {
                    count++;
                }
            }

            return count;
        }

        private bool IsTributeSatisfiedForInspector(
            DuelEngine engine,
            PlayerBoard p1,
            CardDefinition def
        )
        {
            var req = engine.Rules.GetRequiredTributes(def);
            return _table.EvaluateSelectedTributes(p1, req, out _, out _, out _);
        }

        private static void UpdatePhaseStepStyle(Button btn, DuelPhase step, DuelPhase current)
        {
            btn.EnableInClassList("phase-step--active", current == step);
            btn.EnableInClassList("phase-step--done", (int)step < (int)current);
        }

        private void UpdateCardInspector(DuelEngine engine, PlayerBoard p1)
        {
            if (_table == null)
            {
                if (_lastInspectorState.HasCard)
                {
                    _inspectorPanel.style.display = DisplayStyle.None;
                    _lastInspectorState = default(InspectorState);
                }

                return;
            }

            var inspected = GetInspectedCard(engine, p1, out var fieldChar);
            if (inspected == null)
            {
                if (_lastInspectorState.HasCard)
                {
                    _inspectorPanel.style.display = DisplayStyle.None;
                    _lastInspectorState = default(InspectorState);
                }

                return;
            }

            var def = inspected.Definition;
            var req = engine.Rules.GetRequiredTributes(def);
            var isSelectedHand =
                _table.SelectedHandCard != null
                && _table.SelectedHandCard.InstanceId == inspected.InstanceId;
            var atk = fieldChar != null ? fieldChar.CurrentAttack : def.Attack;
            var defStat = fieldChar != null ? fieldChar.CurrentDefense : def.Defense;
            var weight = fieldChar != null ? fieldChar.CurrentWeight : def.Weight;
            var stance = fieldChar != null ? (int)fieldChar.Position : -1;
            var gen = fieldChar != null ? fieldChar.TotalGenericBonus : 0;
            var expAtk = fieldChar != null ? fieldChar.TotalExplicitAttackBonus : 0;
            var expDef = fieldChar != null ? fieldChar.TotalExplicitDefenseBonus : 0;
            var weightMod = fieldChar != null ? fieldChar.TotalWeightModifier : 0;
            var hasResonance = fieldChar != null && fieldChar.HasTerrainResonance;
            var tribCount = isSelectedHand ? _table.SelectedTributes.Count : -1;
            var tribSatisfied =
                isSelectedHand
                && (!def.IsUnit || _table.EvaluateSelectedTributes(p1, req, out _, out _, out _));

            var nextState = new InspectorState
            {
                HasCard = true,
                InstanceId = inspected.InstanceId,
                CardId = def.Id,
                Atk = atk,
                Def = defStat,
                Weight = weight,
                Stance = stance,
                HasFieldChar = fieldChar != null,
                Gen = gen,
                ExpAtk = expAtk,
                ExpDef = expDef,
                WeightMod = weightMod,
                HasResonance = hasResonance,
                TribCount = tribCount,
                TribSatisfied = tribSatisfied,
                IsSelectedHand = isSelectedHand,
            };

            if (nextState.Equals(_lastInspectorState))
            {
                return;
            }

            if (!_lastInspectorState.HasCard)
            {
                _inspectorPanel.style.display = DisplayStyle.Flex;
            }

            _lastInspectorState = nextState;

            var typeColor = ComicCardArtGenerator.GetCardTypeColor(def.CardType, def.UniverseId);
            _inspectorPanel.style.borderTopColor = typeColor;
            _inspectorPanel.style.borderLeftColor = typeColor;
            _inspectorArtFrame.style.borderTopColor = typeColor;
            _inspectorArtFrame.style.borderBottomColor = typeColor;
            _inspectorArtFrame.style.borderLeftColor = typeColor;
            _inspectorArtFrame.style.borderRightColor = typeColor;

            // 1. Header: Name (left) + CardType badge (top-right)
            _inspectorName.text = def.Name;
            _inspectorTypeBadge.text = def.CardType.ToItalianLabel();
            _inspectorTypeBadge.EnableInClassList(
                "inspector-type-badge--villain",
                def.CardType == CardType.Villain
            );
            _inspectorTypeBadge.EnableInClassList(
                "inspector-type-badge--spell",
                def.CardType == CardType.Spell
            );
            _inspectorTypeBadge.EnableInClassList(
                "inspector-type-badge--trap",
                def.CardType == CardType.Trap
            );
            _inspectorTypeBadge.EnableInClassList(
                "inspector-type-badge--field",
                def.CardType == CardType.Field
            );

            // 2. Cost strip directly below header
            _inspectorCostPill.EnableInClassList(
                "inspector-cost-pill--spell",
                def.CardType == CardType.Spell
            );
            _inspectorCostPill.EnableInClassList(
                "inspector-cost-pill--trap",
                def.CardType == CardType.Trap
            );
            _inspectorCostPill.EnableInClassList(
                "inspector-cost-pill--field",
                def.CardType == CardType.Field
            );
            _inspectorCostPill.EnableInClassList(
                "inspector-cost-pill--boss",
                def.IsUnit && req >= 3
            );

            if (!def.IsUnit)
            {
                _inspectorCostPill.text =
                    def.CardType == CardType.Spell
                        ? "✧ EFFETTO MAGIA"
                        : (
                            def.CardType == CardType.Trap
                                ? "⚑ TRAPPOLA COPERTA"
                                : "◆ CAMPO CONTINUO"
                        );
            }
            else if (def.IsTransformForm)
            {
                _inspectorCostPill.text = "⟲ FORMA ANELLO PRISMATICO";
            }
            else if (req == 0)
            {
                _inspectorCostPill.text =
                    "STUD 0 · NESSUN SACRIFICIO"
                    + (def.TributeValue > 1 ? " · ●VALE " + def.TributeValue : "");
            }
            else if (req == 4)
            {
                _inspectorCostPill.text = "●●●● STUD 4 (2 ATTIVE + 2 PANCH.)";
            }
            else
            {
                _inspectorCostPill.text =
                    new string('●', req)
                    + " STUD "
                    + req
                    + (def.TributeValue > 1 ? " · ●VALE " + def.TributeValue : "");
            }

            if (_session.Catalog.TryGetUniverse(def.UniverseId, out var universe))
            {
                _inspectorUniverse.text = universe.DisplayName;
            }
            else
            {
                _inspectorUniverse.text = def.UniverseId;
            }

            // 3. Central Raw Artwork
            var artTex = LoadRawCardArt(def, req);
            if (artTex != _lastCardArtTex)
            {
                _lastCardArtTex = artTex;
                _inspectorArtImage.style.backgroundImage = new StyleBackground(artTex);
            }

            // 4. Description frame: Razza · Classe · Peso sub-strip + Description body
            if (def.IsUnit)
            {
                _inspectorMetaText.text = def.Race + " · " + def.CardClass + " · Peso " + weight;
                _inspectorMetaText.EnableInClassList(
                    "inspector-meta-text--fast",
                    weight < def.Weight
                );
                _inspectorMetaText.EnableInClassList(
                    "inspector-meta-text--slow",
                    weight > def.Weight
                );

                if (fieldChar != null && fieldChar.IsOnActiveSlot)
                {
                    _inspectorStancePill.style.display = DisplayStyle.Flex;
                    if (fieldChar.IsTank)
                    {
                        _inspectorStancePill.text = "TANK (ATK÷2)";
                        _inspectorStancePill.EnableInClassList("inspector-stance-pill--tank", true);
                    }
                    else
                    {
                        _inspectorStancePill.text = "ATT (DEF÷2)";
                        _inspectorStancePill.EnableInClassList(
                            "inspector-stance-pill--tank",
                            false
                        );
                    }
                }
                else
                {
                    _inspectorStancePill.style.display = DisplayStyle.None;
                }
            }
            else
            {
                _inspectorMetaText.text = "CARTA " + def.CardType.ToItalianLabel();
                _inspectorMetaText.EnableInClassList("inspector-meta-text--fast", false);
                _inspectorMetaText.EnableInClassList("inspector-meta-text--slow", false);
                _inspectorStancePill.style.display = DisplayStyle.None;
            }

            _inspectorDesc.text = def.Description;

            if (fieldChar != null)
            {
                var mods = string.Empty;
                if (fieldChar.HasTerrainResonance)
                {
                    mods += "★ RISONANZA · ";
                }

                if (gen != 0)
                {
                    mods += FormatSigned(gen) + " GEN ";
                }

                if (expAtk != 0)
                {
                    mods += FormatSigned(expAtk) + " ATK ";
                }

                if (expDef != 0)
                {
                    mods += FormatSigned(expDef) + " DEF ";
                }

                if (fieldChar.TotalWeightModifier != 0)
                {
                    mods += FormatSigned(fieldChar.TotalWeightModifier) + " Peso";
                }

                mods = mods.Trim();
                _inspectorBonusTag.text = mods;
                _inspectorBonusTag.style.display = string.IsNullOrEmpty(mods)
                    ? DisplayStyle.None
                    : DisplayStyle.Flex;
            }
            else
            {
                _inspectorBonusTag.style.display = DisplayStyle.None;
            }

            // 5. Bottom Row: ATTACCO · DIFESA shields
            if (def.IsUnit)
            {
                _inspectorStatsRow.style.display = DisplayStyle.Flex;
                _inspectorAtkValue.text = atk.ToString();
                _inspectorAtkValue.EnableInClassList("stat-value--buffed", atk > def.Attack);
                _inspectorAtkValue.EnableInClassList("stat-value--debuffed", atk < def.Attack);
                _inspectorDefValue.text = defStat.ToString();
                _inspectorDefValue.EnableInClassList("stat-value--buffed", defStat > def.Defense);
                _inspectorDefValue.EnableInClassList("stat-value--debuffed", defStat < def.Defense);
            }
            else
            {
                _inspectorStatsRow.style.display = DisplayStyle.None;
            }

            if (isSelectedHand)
            {
                if (def.CardType == CardType.Spell)
                {
                    _inspectorHint.text = "Clicca un bersaglio verde sul tavolo per attivare.";
                }
                else if (def.IsUnit && !IsTributeSatisfiedForInspector(engine, p1, def))
                {
                    _inspectorHint.text =
                        req == 4
                            ? "Sacrifica ENTRAMBE le Attive e almeno 2 in Panchina!"
                            : "Clicca alleati sul campo da sacrificare (Costo " + req + ").";
                }
                else
                {
                    _inspectorHint.text = "Clicca uno slot verde · [R]/DX cambia Attacco/Tank.";
                }

                _inspectorHint.style.display = DisplayStyle.Flex;
            }
            else
            {
                _inspectorHint.style.display = DisplayStyle.None;
            }
        }

        private Texture2D LoadRawCardArt(CardDefinition def, int req)
        {
            if (_rawArtCache.TryGetValue(def.Id, out var cached) && cached != null)
            {
                return cached;
            }

            var raw = BonelliMaterialFactory.LoadStreamingTexture(
                "CardArt/" + def.Id + ".png",
                false,
                false,
                true,
                0,
                true
            );
            if (raw != null)
            {
                _rawArtCache[def.Id] = raw;
                return raw;
            }

            return ComicCardArtGenerator.GetFrontTexture(def, req);
        }

        private void HideActionStrip()
        {
            if (_lastActionState.Mode != 0)
            {
                _actionStripWrap.style.display = DisplayStyle.None;
                _lastActionState = default(ActionStripState);
            }
        }

        private void UpdateActionStrip(DuelEngine engine, PlayerBoard p1, PlayerBoard p2)
        {
            if (
                _table == null
                || engine.Status != DuelStatus.InProgress
                || engine.ActivePlayer != PlayerId.PlayerOne
                || _session.IsAiTurnRunning
            )
            {
                HideActionStrip();
                return;
            }

            // Battle Phase: show active attacker selector + live Weight Precedence preview!
            if (engine.CurrentPhase == DuelPhase.Battle)
            {
                var hoverEnemy =
                    _table.HoveredTile != null
                    && _table.HoveredTile.Owner == PlayerId.PlayerTwo
                    && _table.HoveredTile.Slot.IsActive
                        ? p2.GetCharacter(_table.HoveredTile.Slot)
                        : null;
                var selIdx = _table.SelectedAttackerActiveIndex;
                var readyMask = 0;
                for (var a = 0; a < p1.ActiveZones.Count; a++)
                {
                    var u = p1.ActiveZones[a];
                    if (
                        u != null
                        && u.Position != BattlePosition.FaceDownDefense
                        && !u.HasAttackedThisTurn
                    )
                    {
                        readyMask |= 1 << a;
                    }
                }

                var battleState = new ActionStripState
                {
                    Mode = 1,
                    IntA = selIdx,
                    IntB = hoverEnemy != null ? hoverEnemy.Card.InstanceId : -1,
                    IntC = hoverEnemy != null ? hoverEnemy.CurrentWeight : -1,
                    IntD = readyMask,
                    Flags = hoverEnemy != null ? 1 : 0,
                };
                if (_lastActionState.Mode == 0)
                {
                    _actionStripWrap.style.display = DisplayStyle.Flex;
                }

                if (battleState.Equals(_lastActionState))
                {
                    return;
                }

                _lastActionState = battleState;
                _actionStrip.Clear();
                _actionStrip.Add(MakeLabel("ATTACCO:", "action-strip-title"));

                for (var a = 0; a < p1.ActiveZones.Count; a++)
                {
                    var u = p1.ActiveZones[a];
                    if (
                        u == null
                        || u.Position == BattlePosition.FaceDownDefense
                        || u.HasAttackedThisTurn
                    )
                    {
                        continue;
                    }

                    var capturedIdx = a;
                    var btnClass =
                        a == selIdx
                            ? "bonelli-btn bonelli-btn--small bonelli-btn--gold"
                            : "bonelli-btn bonelli-btn--small bonelli-btn--slate";
                    _actionStrip.Add(
                        MakeButton(
                            "A"
                                + (a + 1)
                                + " · "
                                + Shorten(u.Card.Definition.Name, 11)
                                + " (P:"
                                + u.CurrentWeight
                                + ")",
                            btnClass,
                            delegate
                            {
                                _table.SelectAttackerActiveIndex(capturedIdx);
                            }
                        )
                    );
                }

                if (hoverEnemy != null && selIdx >= 0 && selIdx < p1.ActiveZones.Count)
                {
                    var myUnit = p1.ActiveZones[selIdx];
                    if (myUnit != null)
                    {
                        var defFaster = hoverEnemy.CurrentWeight < myUnit.CurrentWeight;
                        var precLbl = MakeLabel(
                            defFaster
                                ? "⚠ DIFENSORE PIÙ VELOCE (Peso "
                                    + hoverEnemy.CurrentWeight
                                    + " < "
                                    + myUnit.CurrentWeight
                                    + ")"
                                : "⚡ PRECEDENZA A TE (Peso "
                                    + myUnit.CurrentWeight
                                    + " ≤ "
                                    + hoverEnemy.CurrentWeight
                                    + ")",
                            defFaster ? "precedence-pill precedence-pill--warn" : "precedence-pill"
                        );
                        _actionStrip.Add(precLbl);
                    }
                }

                return;
            }

            if (engine.CurrentPhase != DuelPhase.Main)
            {
                HideActionStrip();
                return;
            }

            if (_table.SelectedHandCard != null)
            {
                var handDef = _table.SelectedHandCard.Definition;
                var req = engine.Rules.GetRequiredTributes(handDef);
                _table.EvaluateSelectedTributes(p1, req, out var val, out var act, out var bVal);

                var handState = new ActionStripState
                {
                    Mode = 2,
                    IntA = _table.SelectedHandCard.InstanceId,
                    IntB = (int)_table.SummonPosition,
                    IntC = val,
                    IntD = act,
                    IntE = bVal,
                    Flags = req,
                    CardId = handDef.Id,
                };
                if (_lastActionState.Mode == 0)
                {
                    _actionStripWrap.style.display = DisplayStyle.Flex;
                }

                if (handState.Equals(_lastActionState))
                {
                    return;
                }

                _lastActionState = handState;
                _actionStrip.Clear();
                _actionStrip.Add(MakeLabel(handDef.Name, "action-strip-title"));

                if (handDef.IsUnit)
                {
                    var posLabel =
                        _table.SummonPosition == BattlePosition.FaceUpAttack
                            ? "Pos: ATTACCO (DEF÷2) [R]"
                            : "Pos: TANK / DIFESA (ATK÷2) [R]";
                    _actionStrip.Add(
                        MakeButton(
                            posLabel,
                            "bonelli-btn bonelli-btn--small",
                            delegate
                            {
                                _table.ToggleSummonPosition();
                            }
                        )
                    );

                    if (req == 4)
                    {
                        _actionStrip.Add(
                            MakeLabel(
                                "✦ Attive: " + act + "/2 · Panchina: " + bVal + "/2",
                                "tribute-counter"
                            )
                        );
                    }
                    else if (req > 0)
                    {
                        _actionStrip.Add(
                            MakeLabel("✦ Sacrifici: " + val + "/" + req, "tribute-counter")
                        );
                    }
                }

                _actionStrip.Add(
                    MakeButton(
                        "✕ Annulla",
                        "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                        delegate
                        {
                            _table.ClearSelection();
                        }
                    )
                );
                return;
            }

            var actionSlot = _table.SelectedFieldSlot ?? FindFirstTransformableSlot(p1);
            if (!actionSlot.HasValue)
            {
                HideActionStrip();
                return;
            }

            var fc = p1.GetCharacter(actionSlot.Value);
            if (fc == null)
            {
                HideActionStrip();
                return;
            }

            var canTransform =
                fc.Position != BattlePosition.FaceDownDefense
                && !fc.HasTransformedThisTurn
                && fc.Card.Definition.TransformOptionIds.Count > 0;
            var canPromote = actionSlot.Value.IsBench && p1.FindFirstEmptyActiveIndex() >= 0;
            var canSwitch =
                actionSlot.Value.IsBench
                && p1.FindFirstEmptyActiveIndex() < 0
                && p1.SwitchesUsedThisTurn < engine.Rules.SwitchesPerTurn;
            var canFlipPos = fc.SummonedTurn < engine.TurnNumber && !fc.HasChangedPositionThisTurn;
            var flags =
                (canTransform ? 1 : 0)
                | (canPromote ? 2 : 0)
                | (canSwitch ? 4 : 0)
                | (canFlipPos ? 8 : 0)
                | (_table.SelectedFieldSlot.HasValue ? 16 : 0);
            var fieldState = new ActionStripState
            {
                Mode = 3,
                IntA = actionSlot.Value.IsActive ? 1 : 0,
                IntB = actionSlot.Value.Index,
                IntC = (int)fc.Position,
                Flags = flags,
                CardId = fc.Card.Definition.Id,
            };

            if (_lastActionState.Mode == 0)
            {
                _actionStripWrap.style.display = DisplayStyle.Flex;
            }

            if (fieldState.Equals(_lastActionState))
            {
                return;
            }

            _lastActionState = fieldState;
            _actionStrip.Clear();
            _actionStrip.Add(MakeLabel(fc.Card.Definition.Name, "action-strip-title"));

            if (canTransform)
            {
                var options = fc.Card.Definition.TransformOptionIds;
                for (var i = 0; i < options.Count; i++)
                {
                    var optId = options[i];
                    if (_session.Catalog.TryGetCard(optId, out var optDef))
                    {
                        var capturedSlot = actionSlot.Value;
                        var capturedId = optId;
                        _actionStrip.Add(
                            MakeButton(
                                "⟲ "
                                    + optDef.Name
                                    + " ("
                                    + optDef.Attack
                                    + "/"
                                    + optDef.Defense
                                    + ")",
                                "bonelli-btn bonelli-btn--small bonelli-btn--emerald",
                                delegate
                                {
                                    _session.TransformCharacter(capturedSlot, capturedId);
                                }
                            )
                        );
                    }
                }
            }

            if (canPromote)
            {
                var benchIdx = actionSlot.Value.Index;
                _actionStrip.Add(
                    MakeButton(
                        "⬆ Promuovi in Attiva",
                        "bonelli-btn bonelli-btn--small",
                        delegate
                        {
                            _session.PromoteFromBench(benchIdx);
                            _table.ClearSelection();
                        }
                    )
                );
            }
            else if (canSwitch)
            {
                var benchIdx = actionSlot.Value.Index;
                _actionStrip.Add(
                    MakeButton(
                        "⇄ Scambia A1",
                        "bonelli-btn bonelli-btn--small",
                        delegate
                        {
                            _session.SwitchActiveWithBench(benchIdx, 0);
                            _table.ClearSelection();
                        }
                    )
                );
                _actionStrip.Add(
                    MakeButton(
                        "⇄ Scambia A2",
                        "bonelli-btn bonelli-btn--small",
                        delegate
                        {
                            _session.SwitchActiveWithBench(benchIdx, 1);
                            _table.ClearSelection();
                        }
                    )
                );
            }

            if (canFlipPos)
            {
                var capturedSlot = actionSlot.Value;
                var nextPos =
                    fc.Position == BattlePosition.FaceUpAttack
                        ? BattlePosition.FaceUpDefense
                        : BattlePosition.FaceUpAttack;
                var posLabel =
                    nextPos == BattlePosition.FaceUpAttack
                        ? "↻ → Attacco (DEF÷2)"
                        : "↻ → Tank (ATK÷2)";
                _actionStrip.Add(
                    MakeButton(
                        posLabel,
                        "bonelli-btn bonelli-btn--small",
                        delegate
                        {
                            _session.ChangePosition(capturedSlot, nextPos);
                        }
                    )
                );
            }

            if (_table.SelectedFieldSlot.HasValue)
            {
                _actionStrip.Add(
                    MakeButton(
                        "✕",
                        "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                        delegate
                        {
                            _table.ClearSelection();
                        }
                    )
                );
            }
        }

        private void UpdateBottomDock(DuelEngine engine, PlayerBoard p1, PlayerBoard p2)
        {
            var isMyTurn =
                engine.Status == DuelStatus.InProgress
                && engine.ActivePlayer == PlayerId.PlayerOne
                && !_session.IsAiTurnRunning;
            var hasReadyAttacker = false;
            for (var a = 0; a < p1.ActiveZones.Count; a++)
            {
                var u = p1.ActiveZones[a];
                if (
                    u != null
                    && u.Position != BattlePosition.FaceDownDefense
                    && !u.HasAttackedThisTurn
                )
                {
                    hasReadyAttacker = true;
                    break;
                }
            }

            var canEnterBattle = !(engine.TurnNumber == 1 && engine.Rules.FirstPlayerSkipsBattle);
            var nextState = new DockState
            {
                Initialized = true,
                Status = engine.Status,
                IsMyTurn = isMyTurn,
                Phase = engine.CurrentPhase,
                HasReadyAttacker = hasReadyAttacker,
                CanEnterBattle = canEnterBattle,
                EnemyHasTank = p2.HasActiveTank(),
            };
            if (nextState.Equals(_lastDockState))
            {
                return;
            }

            _lastDockState = nextState;
            _bottomDockCenter.Clear();

            if (engine.Status == DuelStatus.Finished)
            {
                _bottomDockCenter.Add(
                    MakeButton(
                        "GIOCA ANCORA",
                        "bonelli-btn bonelli-btn--gold",
                        delegate
                        {
                            _session.StartNewDuel(engine.TurnNumber * 29 + 5);
                        }
                    )
                );
                return;
            }

            if (!isMyTurn)
            {
                _bottomDockCenter.Add(
                    MakeLabel("Turno dell'Avversario AI...", "action-strip-title")
                );
                return;
            }

            if (engine.CurrentPhase == DuelPhase.Draw)
            {
                _bottomDockCenter.Add(
                    MakeButton(
                        "PESCA CARTA [Spazio]",
                        "bonelli-btn bonelli-btn--gold",
                        delegate
                        {
                            _session.DrawCard();
                        }
                    )
                );
            }
            else if (engine.CurrentPhase == DuelPhase.Main)
            {
                if (canEnterBattle)
                {
                    _bottomDockCenter.Add(
                        MakeButton(
                            "FASE DI ATTACCO",
                            "bonelli-btn bonelli-btn--crimson",
                            delegate
                            {
                                _session.EnterBattlePhase();
                            }
                        )
                    );
                }

                _bottomDockCenter.Add(
                    MakeButton(
                        "FINE TURNO",
                        "bonelli-btn bonelli-btn--gold",
                        delegate
                        {
                            _table.ClearSelection();
                            _session.EndTurn();
                        }
                    )
                );
            }
            else if (engine.CurrentPhase == DuelPhase.Battle)
            {
                if (hasReadyAttacker)
                {
                    _bottomDockCenter.Add(
                        MakeButton(
                            "ATTACCA! [Spazio]",
                            "bonelli-btn bonelli-btn--crimson",
                            delegate
                            {
                                _session.DeclareAttack(_table.SelectedAttackerActiveIndex, null);
                            }
                        )
                    );
                }

                _bottomDockCenter.Add(
                    MakeButton(
                        "FINE TURNO",
                        "bonelli-btn bonelli-btn--gold",
                        delegate
                        {
                            _table.ClearSelection();
                            _session.EndTurn();
                        }
                    )
                );
            }
        }

        private void RebuildLogEntries()
        {
            _logScroll.Clear();
            var log = _session.RecentLog;
            _lastLogCount = log.Count;

            for (var i = log.Count - 1; i >= 0; i--)
            {
                var line = log[i];
                var lbl = MakeLabel(line, "log-entry");
                if (line.Contains("Anello Prismatico") || line.Contains("CAMPO"))
                {
                    lbl.AddToClassList("log-entry--transform");
                }
                else if (
                    line.Contains("danni")
                    || line.Contains("distrutto")
                    || line.Contains("TRAPPOLA")
                )
                {
                    lbl.AddToClassList("log-entry--damage");
                }
                else if (
                    line.Contains("RISONANZA")
                    || line.Contains("Precedenza")
                    || line.Contains("FINE DUELLO")
                )
                {
                    lbl.AddToClassList("log-entry--accent");
                }

                _logScroll.Add(lbl);
            }
        }

        private void BuildUiTree(VisualElement root)
        {
            _root = root;
            _root.Clear();
            _root.pickingMode = PickingMode.Ignore;
            _root.AddToClassList("hud-root");

            var sheet = Resources.Load<StyleSheet>("UI/RealitiesHud");
            if (sheet != null && !_root.styleSheets.Contains(sheet))
            {
                _root.styleSheets.Add(sheet);
            }

            _seatedLayer = MakeContainer("seated-layer", false);
            _root.Add(_seatedLayer);

            BuildTopBar(_seatedLayer);

            var statusWrap = MakeContainer("status-banner-wrap", false);
            _statusBanner = MakeLabel(string.Empty, "status-banner");
            _statusBanner.pickingMode = PickingMode.Ignore;
            statusWrap.Add(_statusBanner);
            _seatedLayer.Add(statusWrap);

            _inputWarningWrap = MakeContainer("input-warning-wrap", false);
            _inputWarningWrap.style.display = DisplayStyle.None;
            var warnLbl = MakeLabel(
                "⚠ Unity sta ancora usando il vecchio Input Manager dopo il cambio: chiudi e riapri Unity una volta (oppure menu Realities > Input > Riavvia Unity ora).",
                "input-warning-banner"
            );
            _inputWarningWrap.Add(warnLbl);
            _root.Add(_inputWarningWrap);

            _splashWrap = MakeContainer("splash-wrap", false);
            _splashWrap.style.display = DisplayStyle.None;
            _splashToast = MakeContainer("splash-toast", false);
            _splashTitle = MakeLabel(string.Empty, "splash-title");
            _splashTitle.pickingMode = PickingMode.Ignore;
            _splashSubtitle = MakeLabel(string.Empty, "splash-subtitle");
            _splashSubtitle.pickingMode = PickingMode.Ignore;
            _splashToast.Add(_splashTitle);
            _splashToast.Add(_splashSubtitle);
            _splashWrap.Add(_splashToast);
            _seatedLayer.Add(_splashWrap);

            BuildCardInspector(_seatedLayer);
            BuildActionStripAndDock(_seatedLayer);
            BuildLogDrawer(_seatedLayer);
            BuildExplorationOverlay(_root);
            BuildRulesModal(_root);
            BuildEndgameOverlay(_root);
            BuildCrtOverlay(_root);

            ResetDirtyCaches();
        }

        private void BuildTopBar(VisualElement parent)
        {
            var topBar = MakeContainer("top-bar-shell", false);

            var p1Plate = MakeContainer("duelist-plate duelist-plate--player", true);
            var p1Row = MakeContainer("duelist-header-row", true);
            p1Row.Add(MakeLabel("TU · DUELLANTE", "duelist-name"));
            _playerLpLabel = MakeLabel("4000 LP", "lp-readout");
            p1Row.Add(_playerLpLabel);
            p1Plate.Add(p1Row);

            var p1Track = MakeContainer("lp-bar-track", true);
            _playerLpFill = MakeContainer("lp-bar-fill lp-bar-fill--player", true);
            p1Track.Add(_playerLpFill);
            p1Plate.Add(p1Track);

            var p1Meta = MakeContainer("plate-meta-row", true);
            _playerDeckPill = MakeLabel("MAZZO 30", "meta-pill");
            _playerGravePill = MakeLabel("SCARTI 0", "meta-pill");
            _playerFieldPill = MakeLabel("CAMPO —", "meta-pill");
            _playerTrapPill = MakeLabel("TRAP 0", "meta-pill");
            _playerSummonPill = MakeLabel("EVOC. OK", "meta-pill meta-pill--ready");
            p1Meta.Add(_playerDeckPill);
            p1Meta.Add(_playerGravePill);
            p1Meta.Add(_playerFieldPill);
            p1Meta.Add(_playerTrapPill);
            p1Meta.Add(_playerSummonPill);
            p1Plate.Add(p1Meta);
            topBar.Add(p1Plate);

            var crest = MakeContainer("phase-crest", true);
            _turnBadge = MakeLabel("TURNO 1 · TUO TURNO", "turn-badge");
            crest.Add(_turnBadge);

            var stepper = MakeContainer("phase-stepper-row", true);
            _phaseDrawBtn = MakeButton(
                "1. PESCA",
                "phase-step",
                delegate
                {
                    if (
                        _session != null
                        && _session.Engine != null
                        && _session.Engine.CurrentPhase == DuelPhase.Draw
                    )
                    {
                        _session.DrawCard();
                    }
                }
            );
            _phaseMainBtn = MakeButton("2. PRINCIPALE", "phase-step", null);
            _phaseBattleBtn = MakeButton(
                "3. ATTACCO",
                "phase-step",
                delegate
                {
                    if (
                        _session != null
                        && _session.Engine != null
                        && _session.Engine.CurrentPhase == DuelPhase.Main
                    )
                    {
                        _session.EnterBattlePhase();
                    }
                }
            );
            _phaseEndBtn = MakeButton(
                "4. FINE",
                "phase-step",
                delegate
                {
                    if (
                        _session != null
                        && _session.Engine != null
                        && _session.Engine.ActivePlayer == PlayerId.PlayerOne
                        && (
                            _session.Engine.CurrentPhase == DuelPhase.Main
                            || _session.Engine.CurrentPhase == DuelPhase.Battle
                        )
                    )
                    {
                        if (_table != null)
                        {
                            _table.ClearSelection();
                        }

                        _session.EndTurn();
                    }
                }
            );

            stepper.Add(_phaseDrawBtn);
            stepper.Add(MakeLabel("▸", "phase-arrow"));
            stepper.Add(_phaseMainBtn);
            stepper.Add(MakeLabel("▸", "phase-arrow"));
            stepper.Add(_phaseBattleBtn);
            stepper.Add(MakeLabel("▸", "phase-arrow"));
            stepper.Add(_phaseEndBtn);
            crest.Add(stepper);
            topBar.Add(crest);

            var rightStack = MakeContainer("right-plate-stack", false);
            var p2Plate = MakeContainer("duelist-plate duelist-plate--enemy", true);
            var p2Row = MakeContainer("duelist-header-row", true);
            p2Row.Add(MakeLabel("OMBRA DI VORTON", "duelist-name"));
            _enemyLpLabel = MakeLabel("4000 LP", "lp-readout");
            p2Row.Add(_enemyLpLabel);
            p2Plate.Add(p2Row);

            var p2Track = MakeContainer("lp-bar-track", true);
            _enemyLpFill = MakeContainer("lp-bar-fill lp-bar-fill--enemy", true);
            p2Track.Add(_enemyLpFill);
            p2Plate.Add(p2Track);

            var p2Meta = MakeContainer("plate-meta-row", true);
            _enemyDeckPill = MakeLabel("MAZZO 30", "meta-pill");
            _enemyGravePill = MakeLabel("SCARTI 0", "meta-pill");
            _enemyFieldPill = MakeLabel("CAMPO —", "meta-pill");
            _enemyTrapPill = MakeLabel("TRAP 0", "meta-pill");
            p2Meta.Add(_enemyDeckPill);
            p2Meta.Add(_enemyGravePill);
            p2Meta.Add(_enemyFieldPill);
            p2Meta.Add(_enemyTrapPill);
            p2Plate.Add(p2Meta);
            rightStack.Add(p2Plate);

            var utilRow = MakeContainer("utility-row", false);
            utilRow.Add(
                MakeButton(
                    "CRT",
                    "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                    delegate
                    {
                        _showCrt = !_showCrt;
                    }
                )
            );
            _toasterBtn = MakeButton(
                _toasterMode ? "TOASTER ON" : "TOASTER",
                _toasterMode
                    ? "bonelli-btn bonelli-btn--small bonelli-btn--gold"
                    : "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                delegate
                {
                    _toasterMode = !_toasterMode;
                    if (_hideout != null)
                    {
                        _hideout.SetToasterMode(_toasterMode);
                    }

                    if (_toasterBtn != null)
                    {
                        _toasterBtn.text = _toasterMode ? "TOASTER ON" : "TOASTER";
                        _toasterBtn.EnableInClassList("bonelli-btn--gold", _toasterMode);
                        _toasterBtn.EnableInClassList("bonelli-btn--slate", !_toasterMode);
                    }
                }
            );
            utilRow.Add(_toasterBtn);
            utilRow.Add(
                MakeButton(
                    "REGOLE [H]",
                    "bonelli-btn bonelli-btn--small",
                    delegate
                    {
                        ToggleRules();
                    }
                )
            );
            utilRow.Add(
                MakeButton(
                    "LOG",
                    "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                    delegate
                    {
                        _showLog = !_showLog;
                    }
                )
            );
            utilRow.Add(
                MakeButton(
                    "NUOVO",
                    "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                    delegate
                    {
                        if (_session != null && _session.Engine != null)
                        {
                            _session.StartNewDuel(_session.Engine.TurnNumber * 37 + 11);
                        }
                    }
                )
            );
            rightStack.Add(utilRow);

            topBar.Add(rightStack);
            parent.Add(topBar);
        }

        private void BuildCardInspector(VisualElement parent)
        {
            _inspectorPanel = MakeContainer("card-inspector", true);
            _inspectorPanel.style.display = DisplayStyle.None;

            // 1. Top Header: Name (left) + Type Badge (top-right)
            var headerRow = MakeContainer("inspector-header-row", true);
            _inspectorName = MakeLabel(string.Empty, "inspector-name");
            _inspectorTypeBadge = MakeLabel("EROE", "inspector-type-badge");
            headerRow.Add(_inspectorName);
            headerRow.Add(_inspectorTypeBadge);
            _inspectorPanel.Add(headerRow);

            // 2. Summon Cost strip directly under header
            var costBar = MakeContainer("inspector-cost-bar", true);
            _inspectorCostPill = MakeLabel(string.Empty, "inspector-cost-pill");
            _inspectorUniverse = MakeLabel(string.Empty, "inspector-universe");
            costBar.Add(_inspectorCostPill);
            costBar.Add(_inspectorUniverse);
            _inspectorPanel.Add(costBar);

            // 3. Center Artwork Window
            _inspectorArtFrame = MakeContainer("inspector-art-frame", true);
            _inspectorArtImage = MakeContainer("inspector-art-image", true);
            _inspectorArtFrame.Add(_inspectorArtImage);
            _inspectorPanel.Add(_inspectorArtFrame);

            // 4. Description Box: Race · Class · Weight sub-strip + Description
            var descBox = MakeContainer("inspector-desc-box", true);
            var metaStrip = MakeContainer("inspector-meta-strip", true);
            _inspectorMetaText = MakeLabel(string.Empty, "inspector-meta-text");
            _inspectorStancePill = MakeLabel(string.Empty, "inspector-stance-pill");
            metaStrip.Add(_inspectorMetaText);
            metaStrip.Add(_inspectorStancePill);
            descBox.Add(metaStrip);
            _inspectorDesc = MakeLabel(string.Empty, "inspector-desc");
            descBox.Add(_inspectorDesc);
            _inspectorPanel.Add(descBox);

            _inspectorBonusTag = MakeLabel(string.Empty, "inspector-bonus-tag");
            _inspectorPanel.Add(_inspectorBonusTag);

            // 5. Bottom Stats Row: ATTACCO · DIFESA
            _inspectorStatsRow = MakeContainer("stats-row", true);
            var atkShield = MakeContainer("stat-shield stat-shield--atk", true);
            atkShield.Add(MakeLabel("ATTACCO", "stat-label"));
            _inspectorAtkValue = MakeLabel("0", "stat-value");
            atkShield.Add(_inspectorAtkValue);

            var defShield = MakeContainer("stat-shield stat-shield--def", true);
            defShield.Add(MakeLabel("DIFESA", "stat-label"));
            _inspectorDefValue = MakeLabel("0", "stat-value");
            defShield.Add(_inspectorDefValue);

            _inspectorStatsRow.Add(atkShield);
            _inspectorStatsRow.Add(defShield);
            _inspectorPanel.Add(_inspectorStatsRow);

            _inspectorHint = MakeLabel(string.Empty, "inspector-hint");
            _inspectorPanel.Add(_inspectorHint);

            parent.Add(_inspectorPanel);
        }

        private void BuildActionStripAndDock(VisualElement parent)
        {
            _actionStripWrap = MakeContainer("action-strip-wrap", false);
            _actionStripWrap.style.display = DisplayStyle.None;
            _actionStrip = MakeContainer("action-strip", true);
            _actionStripWrap.Add(_actionStrip);
            parent.Add(_actionStripWrap);

            var dockWrap = MakeContainer("bottom-dock-wrap", false);
            var dockLeft = MakeContainer("bottom-dock-left", false);
            dockLeft.Add(
                MakeButton(
                    "Alzati [S]",
                    "bonelli-btn bonelli-btn--slate",
                    delegate
                    {
                        if (_cameraController != null)
                        {
                            _cameraController.StandUp();
                        }
                    }
                )
            );
            dockWrap.Add(dockLeft);

            _bottomDockCenter = MakeContainer("bottom-dock-center", true);
            dockWrap.Add(_bottomDockCenter);

            var dockRight = MakeContainer("bottom-dock-right", false);
            var keybinds = MakeLabel("1-7 Mano · [R]/DX Attacco/Tank · [H] Regole", "keybind-pill");
            keybinds.pickingMode = PickingMode.Ignore;
            dockRight.Add(keybinds);
            dockWrap.Add(dockRight);

            parent.Add(dockWrap);
        }

        private void BuildLogDrawer(VisualElement parent)
        {
            _logDrawer = MakeContainer("log-drawer", true);
            _logDrawer.style.display = DisplayStyle.None;

            var header = MakeContainer("drawer-header", true);
            header.Add(MakeLabel("CRONACA DEL DUELLO", "drawer-title"));
            header.Add(
                MakeButton(
                    "✕",
                    "bonelli-btn bonelli-btn--small bonelli-btn--slate",
                    delegate
                    {
                        _showLog = false;
                    }
                )
            );
            _logDrawer.Add(header);

            _logScroll = new ScrollView(ScrollViewMode.Vertical);
            _logScroll.AddToClassList("log-scroll");
            _logDrawer.Add(_logScroll);

            parent.Add(_logDrawer);
        }

        private void BuildExplorationOverlay(VisualElement parent)
        {
            _exploreOverlay = MakeContainer("explore-overlay", false);
            _exploreOverlay.style.display = DisplayStyle.None;

            _reticle = MakeContainer("reticle", false);
            _exploreOverlay.Add(_reticle);

            var barWrap = MakeContainer("explore-bottom-wrap", false);
            var bar = MakeContainer("explore-bar", true);
            bar.Add(MakeLabel("VORTON · ABISSO", "explore-badge"));
            _exploreHint = MakeLabel(
                "WASD Cammina · Mouse Guarda · [E] Siediti · [Tab] Torna",
                "explore-hint"
            );
            bar.Add(_exploreHint);
            _exploreSitBtn = MakeButton(
                "Siediti al Tavolo [E]",
                "bonelli-btn bonelli-btn--gold",
                delegate
                {
                    if (_cameraController != null)
                    {
                        _cameraController.SitDown();
                    }
                }
            );
            bar.Add(_exploreSitBtn);
            bar.Add(
                MakeButton(
                    "Regole [H]",
                    "bonelli-btn bonelli-btn--slate",
                    delegate
                    {
                        ToggleRules();
                    }
                )
            );
            barWrap.Add(bar);
            _exploreOverlay.Add(barWrap);

            parent.Add(_exploreOverlay);
        }

        private void BuildRulesModal(VisualElement parent)
        {
            _rulesBackdrop = MakeContainer("rules-backdrop", true);
            _rulesBackdrop.style.display = DisplayStyle.None;

            var book = MakeContainer("rules-book", true);
            var header = MakeContainer("rules-header", true);
            var titleCol = MakeContainer(string.Empty, true);
            titleCol.Add(MakeLabel("MANUALE DEL DUELLANTE — REALITIES", "rules-title"));
            titleCol.Add(
                MakeLabel(
                    "5 Tipi · Costo 0–4 · 2 Attive + 4 Panchina · Tank/Attacco · Precedenza Peso",
                    "rules-subtitle"
                )
            );
            header.Add(titleCol);
            header.Add(
                MakeButton(
                    "Chiudi [Esc]",
                    "bonelli-btn bonelli-btn--crimson",
                    delegate
                    {
                        SetRulesVisible(false);
                    }
                )
            );
            book.Add(header);

            var tabsRow = MakeContainer("rules-tabs-row", true);
            _rulesTabButtons.Clear();
            string[] tabs =
            {
                "1. Carte & Tipi",
                "2. Costo 0–4",
                "3. Formazioni & Tank",
                "4. Peso & Combo",
            };
            for (var i = 0; i < tabs.Length; i++)
            {
                var idx = i;
                var tabBtn = MakeButton(
                    tabs[i],
                    "rules-tab",
                    delegate
                    {
                        _rulesTab = idx;
                        RenderRulesTab(idx);
                    }
                );
                _rulesTabButtons.Add(tabBtn);
                tabsRow.Add(tabBtn);
            }

            book.Add(tabsRow);

            _rulesScroll = new ScrollView(ScrollViewMode.Vertical);
            _rulesScroll.AddToClassList("rules-scroll");
            book.Add(_rulesScroll);

            _rulesBackdrop.Add(book);
            parent.Add(_rulesBackdrop);
        }

        private void RenderRulesTab(int tabIndex)
        {
            _lastRulesTabRendered = tabIndex;
            for (var i = 0; i < _rulesTabButtons.Count; i++)
            {
                _rulesTabButtons[i].EnableInClassList("rules-tab--active", i == tabIndex);
            }

            _rulesScroll.Clear();

            if (tabIndex == 0)
            {
                AddRulesCard(
                    "Anatomia di una Carta (dall'alto al basso)",
                    "1) Nome (sinistra) + Tipo carta (in alto a destra).\n2) Costo di evocazione (0–4 Cristalli).\n3) Artwork centrale.\n4) Riquadro descrittivo: fascia superiore con Razza · Classe · Peso, poi la descrizione.\n5) In fondo: ATTACCO · DIFESA.",
                    "rules-card"
                );
                AddRulesCard(
                    "I 5 Tipi di Carta",
                    "• EROE: unità eroiche evocabili in Attiva o Panchina.\n• CATTIVO: unità antagoniste evocabili in Attiva o Panchina.\n• MAGIA: effetto istantaneo attivato dalla mano.\n• TRAPPOLA: posata coperta, scatta automaticamente nel turno avversario.\n• CAMPO: effetto continuo sulla propria zona Campo.",
                    "rules-card rules-card--blue"
                );
                AddRulesCard(
                    "Fasi del Turno",
                    "1. Fase di Pesca ([Spazio] / Mazzo) → 2. Fase Principale (evoca 1 unità, attiva Magie/Campi, posa Trappole, trasforma, ruota o scambia) → 3. Fase di Attacco (opzionale dal Turno 2) → 4. Fine Turno.",
                    "rules-card rules-card--emerald"
                );
            }
            else if (tabIndex == 1)
            {
                AddRulesCard(
                    "Costo di Evocazione (0 – 4)",
                    "• Costo 0: nessun sacrificio richiesto!\n• Costo 1, 2 o 3: sacrifica alleati sul campo finché il valore totale raggiunge il costo.\n• Regola standard: ogni carta sacrificata vale 1 (tranne carte con effetto speciale, es. Stella Zefiro vale 2 sacrifici!).",
                    "rules-card rules-card--emerald"
                );
                AddRulesCard(
                    "Costo 4 — Evocazione Suprema",
                    "Per evocare un campione di Costo 4 (es. Figlio del Sole o Titano dell'Eclissi) devi sacrificare ENTRAMBE le 2 carte in posizione Attiva E almeno 2 carte in Panchina (valore Panchina ≥ 2).",
                    "rules-card rules-card--crimson"
                );
            }
            else if (tabIndex == 2)
            {
                AddRulesCard(
                    "2 Slot Attive + 4 Slot Panchina",
                    "Ogni giocatore controlla 2 zone ATTIVE davanti, 4 zone PANCHINA dietro, 1 zona CAMPO continua e 2 zone TRAPPOLA coperte. Le unità in Attiva possono essere usate come Attacco (verticali) o Tank/Difesa (orizzontali).",
                    "rules-card"
                );
                AddRulesCard(
                    "Formazione Dinamica Tank + Attaccante",
                    "• 1 Tank + 1 Attaccante: il Tank si posiziona ORIZZONTALMENTE davanti all'Attaccante e lo protegge (devi battere il Tank prima di colpire l'unità dietro!).\n• 2 Tank: si affiancano orizzontalmente.\n• 2 Attaccanti: si affiancano verticalmente.",
                    "rules-card rules-card--blue"
                );
                AddRulesCard(
                    "Dimezzamento & Modificatori Generici vs Espliciti",
                    "• In ATTACCO: ATK pieno + tutti i bonus generici (+X GEN). DEF dimezzata (÷2).\n• In TANK / DIFESA: DEF piena + tutti i bonus generici (+X GEN). ATK dimezzato (÷2), ma puoi comunque combattere!\n• I modificatori ESPLICITI di Magia/Trappola/Campo (es. +600 ATK o +600 DEF) restano sempre sulla statistica indicata, anche dopo il dimezzamento.",
                    "rules-card rules-card--amber"
                );
            }
            else
            {
                AddRulesCard(
                    "Peso & Precedenza in Battaglia",
                    "Il Peso determina chi colpisce per primo: l'unità PIÙ LEGGERA è la più veloce e sferra il primo colpo!\n• Se il primo colpo supera la Difesa del bersaglio, il bersaglio viene distrutto subito e non contrattacca.\n• Se il bersaglio sopravvive, contrattacca subito con il proprio Attacco!\n• I danni in eccesso colpiscono i LP solo se la carta distrutta è in Attacco (i Tank assorbono i colpi!).",
                    "rules-card rules-card--crimson"
                );
                AddRulesCard(
                    "Combo su Peso & Terreni",
                    "Usa Flusso Piuma (-35 Peso), Santuario Gravitazionale (-20 Peso alle tue unità), Caldera Abissale (+30 Peso ai nemici) o la trappola Laccio di Piombo (+50 Peso all'attaccante nemico!) per ribaltare la velocità a metà scontro!\nI biomi sotto le caselle danno bonus (+GEN / ATK / DEF / Peso) e +200 GEN di Risonanza se la Panchina condivide lo stesso bioma.",
                    "rules-card rules-card--emerald"
                );
                AddRulesCard(
                    "Comandi Rapidi",
                    "• [1]–[7]: seleziona carta dalla mano.\n• [R] o Click Destro: alterna Attacco / Tank (o annulla).\n• [Spazio] / [Invio]: Pesca o Attacca.\n• [H] Manuale · [S] / [Tab] Alzati dal Covo · [E] Siediti al tavolo · [Esc] Annulla/Chiudi.",
                    "rules-card rules-card--slate"
                );
            }
        }

        private void AddRulesCard(string heading, string body, string classNames)
        {
            var card = new VisualElement();
            var parts = classNames.Split(' ');
            for (var i = 0; i < parts.Length; i++)
            {
                if (!string.IsNullOrEmpty(parts[i]))
                {
                    card.AddToClassList(parts[i]);
                }
            }

            card.Add(MakeLabel(heading, "rules-card-heading"));
            card.Add(MakeLabel(body, "rules-card-body"));
            _rulesScroll.Add(card);
        }

        private void BuildEndgameOverlay(VisualElement parent)
        {
            _endgameBackdrop = MakeContainer("endgame-backdrop", true);
            _endgameBackdrop.style.display = DisplayStyle.None;

            var card = MakeContainer("endgame-card", true);
            _endgameTitle = MakeLabel("VITTORIA!", "endgame-title");
            _endgameReason = MakeLabel(string.Empty, "endgame-reason");
            _endgameScore = MakeLabel("4000 LP — 0 LP", "endgame-score");
            card.Add(_endgameTitle);
            card.Add(_endgameReason);
            card.Add(_endgameScore);

            var actions = MakeContainer("endgame-actions", true);
            actions.Add(
                MakeButton(
                    "NUOVA PARTITA",
                    "bonelli-btn bonelli-btn--gold",
                    delegate
                    {
                        if (_session != null && _session.Engine != null)
                        {
                            _session.StartNewDuel(_session.Engine.TurnNumber * 43 + 17);
                        }
                    }
                )
            );
            actions.Add(
                MakeButton(
                    "ESPLORA VORTON",
                    "bonelli-btn bonelli-btn--slate",
                    delegate
                    {
                        if (_cameraController != null)
                        {
                            _cameraController.StandUp();
                        }
                    }
                )
            );
            card.Add(actions);

            _endgameBackdrop.Add(card);
            parent.Add(_endgameBackdrop);
        }

        private void BuildCrtOverlay(VisualElement parent)
        {
            if (_crtScanlineTex == null)
            {
                _crtScanlineTex = CreateCrtScanlineTexture();
            }

            _crtOverlay = MakeContainer("crt-overlay", false);
            _crtOverlay.pickingMode = PickingMode.Ignore;
            _crtOverlay.style.backgroundImage = new StyleBackground(_crtScanlineTex);
            _crtOverlay.style.display = _showCrt ? DisplayStyle.Flex : DisplayStyle.None;

            _crtHumBar = MakeContainer("crt-hum-bar", false);
            _crtHumBar.pickingMode = PickingMode.Ignore;
            _crtOverlay.Add(_crtHumBar);

            parent.Add(_crtOverlay);
        }

        private static Texture2D CreateCrtScanlineTexture()
        {
            const int width = 16;
            const int height = 540;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;

            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            {
                var isScanline = (y % 2) == 0;
                var row = y * width;
                for (var x = 0; x < width; x++)
                {
                    var sub = x % 3;
                    byte r = sub == 0 ? (byte)28 : (byte)8;
                    byte g = sub == 1 ? (byte)32 : (byte)10;
                    byte b = sub == 2 ? (byte)36 : (byte)12;
                    byte a = isScanline ? (byte)155 : (byte)26;
                    pixels[row + x] = new Color32(r, g, b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private void ToggleRules()
        {
            SetRulesVisible(!_showRules);
        }

        private void SetRulesVisible(bool visible)
        {
            _showRules = visible;
            if (_showRules)
            {
                _lastRulesTabRendered = -1;
            }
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
            for (var p = 0; p < BothPlayers.Length; p++)
            {
                var board = engine.GetBoard(BothPlayers[p]);
                for (var a = 0; a < board.ActiveZones.Count; a++)
                {
                    var ac = board.ActiveZones[a];
                    if (ac != null && ac.Card.InstanceId == instanceId)
                    {
                        return ac;
                    }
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
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var ac = board.ActiveZones[a];
                if (
                    ac != null
                    && ac.Position != BattlePosition.FaceDownDefense
                    && !ac.HasTransformedThisTurn
                    && ac.Card.Definition.TransformOptionIds.Count > 0
                )
                {
                    return FieldSlot.Active(a);
                }
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var bc = board.BenchZones[b];
                if (
                    bc != null
                    && bc.Position != BattlePosition.FaceDownDefense
                    && !bc.HasTransformedThisTurn
                    && bc.Card.Definition.TransformOptionIds.Count > 0
                )
                {
                    return FieldSlot.Bench(b);
                }
            }

            return null;
        }

        private static VisualElement MakeContainer(string classes, bool pickable)
        {
            var el = new VisualElement();
            el.pickingMode = pickable ? PickingMode.Position : PickingMode.Ignore;
            if (!string.IsNullOrEmpty(classes))
            {
                var parts = classes.Split(' ');
                for (var i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                    {
                        el.AddToClassList(parts[i]);
                    }
                }
            }

            return el;
        }

        private static Label MakeLabel(string text, string classes)
        {
            var lbl = new Label(text);
            if (!string.IsNullOrEmpty(classes))
            {
                var parts = classes.Split(' ');
                for (var i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                    {
                        lbl.AddToClassList(parts[i]);
                    }
                }
            }

            return lbl;
        }

        private static Button MakeButton(string text, string classes, Action onClick)
        {
            var btn = onClick != null ? new Button(onClick) : new Button();
            btn.text = text;
            if (!string.IsNullOrEmpty(classes))
            {
                var parts = classes.Split(' ');
                for (var i = 0; i < parts.Length; i++)
                {
                    if (!string.IsNullOrEmpty(parts[i]))
                    {
                        btn.AddToClassList(parts[i]);
                    }
                }
            }

            return btn;
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }

        private static string Shorten(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLen)
            {
                return text;
            }

            return text.Substring(0, maxLen - 1) + "…";
        }
    }
}
