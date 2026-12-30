using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;
using Realities.Unity.InputHandling;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Realities.Unity.Duel
{
    public sealed class DuelTableDeckInteractable : MonoBehaviour
    {
        public PlayerId Owner { get; set; }
    }

    public sealed class DuelTable3DController : MonoBehaviour
    {
        private DuelSessionController _session;
        private SecretHideoutBuilder _hideout;
        private HideoutCameraAndPlayerController _cameraController;
        private DuelAnimationDirector _animator;
        private DuelTableHud _hud;
        private DuelEngine _boundEngine;

        private Transform _tableRoot;
        private GameObject _playerDeckStack;
        private GameObject _opponentDeckStack;
        private GameObject _playerGraveStack;
        private GameObject _opponentGraveStack;
        private Transform _handAnchorRoot;

        private readonly Dictionary<string, BoardTile3DView> _tiles =
            new Dictionary<string, BoardTile3DView>();
        private readonly Dictionary<int, Card3DView> _cardViews = new Dictionary<int, Card3DView>();
        private readonly List<FieldSlot> _selectedTributes = new List<FieldSlot>();
        private readonly List<Vector3> _pendingTributeWorldPositions = new List<Vector3>();
        private readonly HashSet<int> _aliveIdsScratch = new HashSet<int>();
        private readonly List<int> _toRemoveScratch = new List<int>();

        private CardInstance _selectedHandCard;
        private FieldSlot? _selectedFieldSlot;
        private int _selectedAttackerActiveIndex = -1;
        private CardInstance _hoveredCard;
        private BoardTile3DView _hoveredTile;
        private BattlePosition _summonPosition = BattlePosition.FaceUpAttack;
        private Vector3 _bellBaseLocalPos;
        private bool _bellBaseCaptured;
        private float _bellBounceTimer;
        private bool _modalWasOpenLastFrame;

        private bool _highlightsDirty = true;
        private BoardTile3DView _lastHlHoverTile;
        private DuelPhase _lastHlPhase;
        private int _lastHlTurnNumber = -1;
        private PlayerId _lastHlActivePlayer;
        private DuelStatus _lastHlStatus;
        private bool _lastHlAiRunning;
        private int _lastHlSelectedHandId = -1;
        private bool _lastHlHasSelectedField;
        private FieldSlot _lastHlSelectedField;
        private int _lastHlSelectedAttacker = -1;
        private int _lastHlSelectedTributeCount = -1;

        public CardInstance SelectedHandCard
        {
            get { return _selectedHandCard; }
        }
        public FieldSlot? SelectedFieldSlot
        {
            get { return _selectedFieldSlot; }
        }
        public int SelectedAttackerActiveIndex
        {
            get { return _selectedAttackerActiveIndex; }
        }
        public CardInstance HoveredCard
        {
            get { return _hoveredCard; }
        }
        public BoardTile3DView HoveredTile
        {
            get { return _hoveredTile; }
        }
        public IReadOnlyList<FieldSlot> SelectedTributes
        {
            get { return _selectedTributes; }
        }
        public BattlePosition SummonPosition
        {
            get { return _summonPosition; }
            set { _summonPosition = value; }
        }

        public void Initialize(
            DuelSessionController session,
            SecretHideoutBuilder hideout,
            HideoutCameraAndPlayerController cameraController,
            DuelAnimationDirector animator
        )
        {
            _session = session;
            _hideout = hideout;
            _cameraController = cameraController;
            _animator = animator;

            BuildTableLayout();
            _session.OnDuelRestarted += HandleDuelRestarted;
            BindEngine(_session.Engine);
        }

        public void SetHud(DuelTableHud hud)
        {
            _hud = hud;
        }

        public void ClearSelection()
        {
            _selectedHandCard = null;
            _selectedFieldSlot = null;
            _selectedTributes.Clear();
            _highlightsDirty = true;
            RefreshHighlights();
        }

        public void SelectAttackerActiveIndex(int activeIndex)
        {
            _selectedAttackerActiveIndex = activeIndex;
            _highlightsDirty = true;
            RefreshHighlights();
        }

        public void ToggleSummonPosition()
        {
            _summonPosition =
                _summonPosition == BattlePosition.FaceUpAttack
                    ? BattlePosition.FaceUpDefense
                    : BattlePosition.FaceUpAttack;
        }

        public void SelectHandCardByIndex(int index)
        {
            if (_boundEngine == null || index < 0)
            {
                return;
            }

            var hand = _boundEngine.GetBoard(PlayerId.PlayerOne).Hand;
            if (index >= hand.Count)
            {
                return;
            }

            HandleHandCardClicked(hand[index]);
            _highlightsDirty = true;
            RefreshHighlights();
        }

        public void TriggerBellBounce()
        {
            if (_hideout == null || _hideout.BellObject == null)
            {
                return;
            }

            if (!_bellBaseCaptured)
            {
                _bellBaseLocalPos = _hideout.BellObject.transform.localPosition;
                _bellBaseCaptured = true;
            }

            _bellBounceTimer = 0.22f;
        }

        private void OnDestroy()
        {
            if (_session != null)
            {
                _session.OnDuelRestarted -= HandleDuelRestarted;
            }

            if (_boundEngine != null)
            {
                _boundEngine.OnEvent -= HandleDuelEvent;
            }
        }

        private void HandleDuelRestarted()
        {
            ClearSelection();
            _selectedAttackerActiveIndex = -1;
            ClearAllCardViews();
            BindEngine(_session.Engine);
        }

        private void BindEngine(DuelEngine engine)
        {
            if (_boundEngine != null)
            {
                _boundEngine.OnEvent -= HandleDuelEvent;
            }

            _boundEngine = engine;
            if (_boundEngine == null)
            {
                return;
            }

            _boundEngine.OnEvent += HandleDuelEvent;
            SyncFullBoard(false);
        }

        private void BuildTableLayout()
        {
            _tableRoot = new GameObject("DuelTable3DRoot").transform;
            _tableRoot.SetParent(transform, false);
            var y = SecretHideoutBuilder.TableSurfaceY + 0.022f;

            float[] benchXs = { -0.405f, -0.135f, 0.135f, 0.405f };

            // PlayerOne (near side: -Z)
            CreateTile(
                PlayerId.PlayerOne,
                FieldSlot.Active(0),
                new Vector3(-0.16f, y, -0.22f),
                "ATTIVA 1"
            );
            CreateTile(
                PlayerId.PlayerOne,
                FieldSlot.Active(1),
                new Vector3(0.16f, y, -0.22f),
                "ATTIVA 2"
            );
            for (var b = 0; b < 4; b++)
            {
                CreateTile(
                    PlayerId.PlayerOne,
                    FieldSlot.Bench(b),
                    new Vector3(benchXs[b], y, -0.61f),
                    "PANCH. " + (b + 1)
                );
            }

            // PlayerTwo (far side: +Z)
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Active(0),
                new Vector3(-0.16f, y, 0.22f),
                "ATTIVA 1 AI"
            );
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Active(1),
                new Vector3(0.16f, y, 0.22f),
                "ATTIVA 2 AI"
            );
            for (var b = 0; b < 4; b++)
            {
                CreateTile(
                    PlayerId.PlayerTwo,
                    FieldSlot.Bench(b),
                    new Vector3(benchXs[b], y, 0.61f),
                    "PANCH. " + (b + 1)
                );
            }

            // Field & Trap decorative zone pedestals
            CreateZonePad(
                "PlayerFieldPad",
                new Vector3(-0.77f, y - 0.008f, -0.22f),
                0.23f,
                0.26f,
                new Color(0.26f, 0.78f, 0.86f),
                "CAMPO"
            );
            CreateZonePad(
                "EnemyFieldPad",
                new Vector3(0.77f, y - 0.008f, 0.22f),
                0.23f,
                0.26f,
                new Color(0.90f, 0.60f, 0.22f),
                "CAMPO AI"
            );

            CreateZonePad(
                "PlayerTrapPad_0",
                new Vector3(-0.88f, y - 0.008f, -0.575f),
                0.175f,
                0.21f,
                new Color(0.58f, 0.34f, 0.88f),
                "TRAP 1"
            );
            CreateZonePad(
                "PlayerTrapPad_1",
                new Vector3(-0.66f, y - 0.008f, -0.575f),
                0.175f,
                0.21f,
                new Color(0.58f, 0.34f, 0.88f),
                "TRAP 2"
            );
            CreateZonePad(
                "EnemyTrapPad_0",
                new Vector3(0.66f, y - 0.008f, 0.575f),
                0.175f,
                0.21f,
                new Color(0.66f, 0.24f, 0.42f),
                "TRAP 1"
            );
            CreateZonePad(
                "EnemyTrapPad_1",
                new Vector3(0.88f, y - 0.008f, 0.575f),
                0.175f,
                0.21f,
                new Color(0.66f, 0.24f, 0.42f),
                "TRAP 2"
            );

            // Deck & Graveyard stacks cleanly on outer table margins
            _playerDeckStack = CreateCardStack(
                "PlayerDeckStack",
                new Vector3(0.95f, y, -0.54f),
                true,
                PlayerId.PlayerOne
            );
            _playerGraveStack = CreateCardStack(
                "PlayerGraveStack",
                new Vector3(0.70f, y, -0.54f),
                false,
                PlayerId.PlayerOne
            );
            _opponentDeckStack = CreateCardStack(
                "OpponentDeckStack",
                new Vector3(-0.95f, y, 0.54f),
                true,
                PlayerId.PlayerTwo
            );
            _opponentGraveStack = CreateCardStack(
                "OpponentGraveStack",
                new Vector3(-0.70f, y, 0.54f),
                false,
                PlayerId.PlayerTwo
            );

            _handAnchorRoot = new GameObject("PlayerHand3DRoot").transform;
            _handAnchorRoot.SetParent(transform, false);
        }

        private void CreateTile(PlayerId owner, FieldSlot slot, Vector3 worldPos, string label)
        {
            var go = new GameObject("Tile_" + owner + "_" + slot);
            go.transform.SetParent(_tableRoot, false);
            go.transform.position = worldPos;
            var view = go.AddComponent<BoardTile3DView>();
            view.Initialize(owner, slot, label);
            _tiles[TileKey(owner, slot)] = view;
        }

        private void CreateZonePad(
            string goName,
            Vector3 worldPos,
            float width,
            float depth,
            Color rimColor,
            string label
        )
        {
            var go = new GameObject(goName);
            go.transform.SetParent(_tableRoot, false);
            go.transform.position = worldPos;
            go.AddComponent<MeshFilter>().sharedMesh = ProceduralMeshBuilder.GetChamferedTileMesh(
                width,
                depth,
                0.014f,
                0.018f
            );
            var darkRim = Color.Lerp(rimColor, new Color(0.08f, 0.09f, 0.12f), 0.56f);
            var padMr = go.AddComponent<MeshRenderer>();
            padMr.sharedMaterial = BonelliMaterialFactory.CreateAnalogMaterial(
                BonelliMaterialFactory.GetVortonStoneTexture(),
                darkRim,
                new Vector2(1.2f, 1.2f),
                0.002f,
                0.26f,
                0.22f,
                140f,
                26f,
                null,
                rimColor * 0.22f,
                0.26f
            );

            var studsGo = new GameObject("PadCornerStuds");
            studsGo.transform.SetParent(go.transform, false);
            studsGo.transform.localPosition = new Vector3(0f, 0.009f, 0f);
            studsGo.AddComponent<MeshFilter>().sharedMesh =
                ProceduralMeshBuilder.GetCornerStudsQuadMesh(
                    width * 0.42f,
                    depth * 0.42f,
                    0.009f,
                    0.007f,
                    8
                );
            var studsMr = studsGo.AddComponent<MeshRenderer>();
            studsMr.sharedMaterial = BonelliMaterialFactory.GetSharedTranslucentStudMaterial(
                rimColor,
                1.5f
            );
            studsMr.shadowCastingMode = ShadowCastingMode.Off;

            var textGo = new GameObject("PadLabel");
            textGo.transform.SetParent(go.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.011f, -depth * 0.36f);
            textGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var mesh = textGo.AddComponent<TextMesh>();
            mesh.text = label;
            mesh.fontSize = 64;
            mesh.characterSize = 0.0025f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = new Color(0.84f, 0.80f, 0.70f, 0.90f);
            var textMr = textGo.GetComponent<MeshRenderer>();
            if (textMr != null)
            {
                textMr.shadowCastingMode = ShadowCastingMode.Off;
                textMr.receiveShadows = false;
            }
        }

        private GameObject CreateCardStack(
            string name,
            Vector3 worldPos,
            bool isDeck,
            PlayerId owner
        )
        {
            var go = new GameObject(name);
            go.transform.SetParent(_tableRoot, false);
            go.transform.position = worldPos;

            var mesh = ProceduralMeshBuilder.GetBeveledBoxMesh(0.185f, 0.08f, 0.258f, 0.008f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var stackMr = go.AddComponent<MeshRenderer>();
            stackMr.sharedMaterial = isDeck
                ? BonelliMaterialFactory.GetSharedDeckStackMaterial()
                : BonelliMaterialFactory.GetSharedGraveStackMaterial();

            if (isDeck)
            {
                var topFace = new GameObject("DeckTopCard");
                topFace.transform.SetParent(go.transform, false);
                topFace.transform.localPosition = new Vector3(0f, 0.042f, 0f);
                topFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                topFace.AddComponent<MeshFilter>().sharedMesh =
                    ProceduralMeshBuilder.GetRoundedCardFaceMesh(0.180f, 0.252f, 0.012f, 5);
                var topMr = topFace.AddComponent<MeshRenderer>();
                topMr.sharedMaterial = BonelliMaterialFactory.CreateCardFaceMaterial(
                    ComicCardArtGenerator.GetBackTexture()
                );
                topMr.shadowCastingMode = ShadowCastingMode.Off;

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.195f, 0.09f, 0.27f);

                var deckTag = go.AddComponent<DuelTableDeckInteractable>();
                deckTag.Owner = owner;
            }

            return go;
        }

        private void Update()
        {
            if (_boundEngine == null || _cameraController == null)
            {
                return;
            }

            UpdateHandCardTransforms();
            UpdateBellBounce();

            var modalOpen = _hud != null && _hud.IsModalOpen;
            var blockEscapeThisFrame = modalOpen || _modalWasOpenLastFrame;
            _modalWasOpenLastFrame = modalOpen;

            if (!_cameraController.IsSeated || _cameraController.IsTransitioning || modalOpen)
            {
                _hoveredCard = null;
                _hoveredTile = null;
                return;
            }

            HandleSeatedHotkeys(blockEscapeThisFrame);
            HandlePointerRaycast();
            RefreshHighlightsIfDirty();
        }

        private void UpdateBellBounce()
        {
            if (_bellBounceTimer <= 0f || _hideout == null || _hideout.BellObject == null)
            {
                return;
            }

            _bellBounceTimer -= Time.deltaTime;
            var progress = 1f - Mathf.Clamp01(_bellBounceTimer / 0.22f);
            var dip = -Mathf.Sin(progress * Mathf.PI) * 0.016f;
            _hideout.BellObject.transform.localPosition =
                _bellBaseLocalPos + new Vector3(0f, dip, 0f);
            if (_bellBounceTimer <= 0f)
            {
                _hideout.BellObject.transform.localPosition = _bellBaseLocalPos;
            }
        }

        private void HandleSeatedHotkeys(bool blockEscapeThisFrame)
        {
            if (!blockEscapeThisFrame && RealitiesInput.WasEscapePressed())
            {
                if (
                    _selectedHandCard != null
                    || _selectedFieldSlot.HasValue
                    || _selectedTributes.Count > 0
                )
                {
                    ClearSelection();
                }
            }

            if (RealitiesInput.WasTogglePositionKeyPressed() && _selectedHandCard != null)
            {
                ToggleSummonPosition();
            }

            if (
                _boundEngine.Status != DuelStatus.InProgress
                || _boundEngine.ActivePlayer != PlayerId.PlayerOne
                || _session.IsAiTurnRunning
            )
            {
                return;
            }

            if (_boundEngine.CurrentPhase == DuelPhase.Main)
            {
                var handIdx = RealitiesInput.GetPressedHandCardNumber();
                if (handIdx >= 0)
                {
                    SelectHandCardByIndex(handIdx);
                }
            }

            if (RealitiesInput.WasPrimaryActionKeyPressed())
            {
                if (_boundEngine.CurrentPhase == DuelPhase.Draw)
                {
                    _session.DrawCard();
                }
                else if (_boundEngine.CurrentPhase == DuelPhase.Battle)
                {
                    var attackerIdx = ResolveSelectedAttackerIndex(
                        _boundEngine.GetBoard(PlayerId.PlayerOne)
                    );
                    if (attackerIdx >= 0)
                    {
                        _session.DeclareAttack(attackerIdx, null);
                    }
                }
            }
        }

        private void HandlePointerRaycast()
        {
            _hoveredCard = null;
            _hoveredTile = null;

            var mousePos = RealitiesInput.GetMousePosition();
            if (_hud != null && _hud.IsPointerOverUi(mousePos))
            {
                return;
            }

            var cam = _cameraController.ActiveCamera;
            if (cam == null)
            {
                return;
            }

            var ray = cam.ScreenPointToRay(mousePos);
            Card3DView hitCard = null;
            BoardTile3DView hitTile = null;

            if (Physics.Raycast(ray, out var hit, 12f))
            {
                hitCard = hit.collider.GetComponentInParent<Card3DView>();
                if (hitCard != null)
                {
                    _hoveredCard = hitCard.Card;
                }

                hitTile = hit.collider.GetComponentInParent<BoardTile3DView>();
                if (hitTile != null)
                {
                    _hoveredTile = hitTile;
                }

                if (RealitiesInput.WasRightMousePressedThisFrame())
                {
                    HandleRightClick(hitCard);
                    return;
                }

                if (!RealitiesInput.WasLeftMousePressedThisFrame())
                {
                    return;
                }

                if (hit.collider.GetComponentInParent<TableBellInteractable>() != null)
                {
                    HandleBellClicked();
                    return;
                }

                var hitDeck = hit.collider.GetComponentInParent<DuelTableDeckInteractable>();
                if (hitDeck != null && hitDeck.Owner == PlayerId.PlayerOne)
                {
                    if (_boundEngine.CurrentPhase == DuelPhase.Draw)
                    {
                        _session.DrawCard();
                    }

                    return;
                }

                if (hitCard != null && hitCard.IsInHand && hitCard.Card.Owner == PlayerId.PlayerOne)
                {
                    HandleHandCardClicked(hitCard.Card);
                    return;
                }

                if (hitTile != null)
                {
                    HandleTileClicked(hitTile);
                }
            }
            else if (RealitiesInput.WasRightMousePressedThisFrame())
            {
                HandleRightClick(null);
            }
        }

        private void HandleRightClick(Card3DView hitCard)
        {
            if (_selectedHandCard != null)
            {
                if (
                    hitCard != null
                    && hitCard.IsInHand
                    && hitCard.Card.InstanceId == _selectedHandCard.InstanceId
                )
                {
                    ToggleSummonPosition();
                }
                else
                {
                    ClearSelection();
                }

                return;
            }

            if (_selectedFieldSlot.HasValue)
            {
                ClearSelection();
            }
        }

        private void HandleBellClicked()
        {
            TriggerBellBounce();

            if (_boundEngine.Status != DuelStatus.InProgress || _session.IsAiTurnRunning)
            {
                return;
            }

            if (_boundEngine.ActivePlayer != PlayerId.PlayerOne)
            {
                return;
            }

            if (_boundEngine.CurrentPhase == DuelPhase.Draw)
            {
                _session.DrawCard();
            }
            else
            {
                ClearSelection();
                _session.EndTurn();
            }
        }

        private void HandleHandCardClicked(CardInstance card)
        {
            if (
                _boundEngine.Status != DuelStatus.InProgress
                || _boundEngine.ActivePlayer != PlayerId.PlayerOne
                || _boundEngine.CurrentPhase != DuelPhase.Main
                || _session.IsAiTurnRunning
            )
            {
                return;
            }

            if (_selectedHandCard != null && _selectedHandCard.InstanceId == card.InstanceId)
            {
                ClearSelection();
                return;
            }

            _selectedFieldSlot = null;
            _selectedHandCard = card;
            _selectedTributes.Clear();

            var def = card.Definition;
            if (def.CardType == CardType.Field)
            {
                _session.ActivateFieldCard(card.InstanceId);
                ClearSelection();
            }
            else if (def.CardType == CardType.Trap)
            {
                _session.SetTrap(card.InstanceId);
                ClearSelection();
            }
            else if (
                def.CardType == CardType.Spell
                && !RequiresFriendlyTarget(def)
                && !RequiresEnemyTarget(def)
            )
            {
                _session.ActivateSpell(card.InstanceId, null);
                ClearSelection();
            }
        }

        private void HandleTileClicked(BoardTile3DView tile)
        {
            if (
                _boundEngine.Status != DuelStatus.InProgress
                || _boundEngine.ActivePlayer != PlayerId.PlayerOne
                || _session.IsAiTurnRunning
            )
            {
                return;
            }

            var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);
            var p2 = _boundEngine.GetBoard(PlayerId.PlayerTwo);

            if (_boundEngine.CurrentPhase == DuelPhase.Battle)
            {
                if (tile.Owner == PlayerId.PlayerOne && tile.Slot.IsActive)
                {
                    var unit = p1.GetCharacter(tile.Slot);
                    if (
                        unit != null
                        && unit.Position != BattlePosition.FaceDownDefense
                        && !unit.HasAttackedThisTurn
                    )
                    {
                        _selectedAttackerActiveIndex = tile.Slot.Index;
                    }

                    return;
                }

                if (tile.Owner == PlayerId.PlayerTwo && tile.Slot.IsActive)
                {
                    var attackerIdx = ResolveSelectedAttackerIndex(p1);
                    if (attackerIdx < 0)
                    {
                        return;
                    }

                    if (!HasAnyActiveUnit(p2))
                    {
                        _session.DeclareAttack(attackerIdx, null);
                    }
                    else
                    {
                        _session.DeclareAttack(attackerIdx, tile.Slot.Index);
                    }
                }

                return;
            }

            if (_boundEngine.CurrentPhase != DuelPhase.Main)
            {
                return;
            }

            if (_selectedHandCard != null)
            {
                var def = _selectedHandCard.Definition;
                if (def.CardType == CardType.Spell)
                {
                    var wantsEnemy = RequiresEnemyTarget(def);
                    if (wantsEnemy && tile.Owner == PlayerId.PlayerTwo)
                    {
                        if (_session.ActivateSpell(_selectedHandCard.InstanceId, tile.Slot))
                        {
                            ClearSelection();
                        }

                        return;
                    }

                    if (!wantsEnemy && tile.Owner == PlayerId.PlayerOne)
                    {
                        if (_session.ActivateSpell(_selectedHandCard.InstanceId, tile.Slot))
                        {
                            ClearSelection();
                        }

                        return;
                    }

                    return;
                }

                if (tile.Owner != PlayerId.PlayerOne || !def.IsUnit)
                {
                    return;
                }

                var required = _boundEngine.Rules.GetRequiredTributes(def);
                var occupied = p1.GetCharacter(tile.Slot) != null;

                var satisfied = AreSelectedTributesSatisfied(p1, required);
                if (required > 0 && occupied && !satisfied)
                {
                    if (_selectedTributes.Contains(tile.Slot))
                    {
                        _selectedTributes.Remove(tile.Slot);
                    }
                    else
                    {
                        _selectedTributes.Add(tile.Slot);
                    }

                    _highlightsDirty = true;
                    return;
                }

                if (required > 0 && _selectedTributes.Contains(tile.Slot) && !satisfied)
                {
                    _selectedTributes.Remove(tile.Slot);
                    _highlightsDirty = true;
                    return;
                }

                var tributeArray = _selectedTributes.ToArray();
                bool ok;
                if (tile.Slot.IsActive)
                {
                    ok = _session.SummonToActive(
                        _selectedHandCard.InstanceId,
                        tile.Slot.Index,
                        _summonPosition,
                        tributeArray
                    );
                }
                else
                {
                    ok = _session.SummonToBench(
                        _selectedHandCard.InstanceId,
                        tile.Slot.Index,
                        _summonPosition,
                        tributeArray
                    );
                }

                if (ok)
                {
                    ClearSelection();
                }

                return;
            }

            if (tile.Owner != PlayerId.PlayerOne)
            {
                return;
            }

            var clickedChar = p1.GetCharacter(tile.Slot);
            if (clickedChar != null)
            {
                if (_selectedFieldSlot.HasValue && _selectedFieldSlot.Value == tile.Slot)
                {
                    if (tile.Slot.IsBench && p1.FindFirstEmptyActiveIndex() >= 0)
                    {
                        _session.PromoteFromBench(tile.Slot.Index);
                        _selectedFieldSlot = null;
                    }
                    else
                    {
                        _selectedFieldSlot = null;
                    }
                }
                else
                {
                    _selectedFieldSlot = tile.Slot;
                }
            }
            else
            {
                _selectedFieldSlot = null;
            }

            _highlightsDirty = true;
        }

        public bool EvaluateSelectedTributes(
            PlayerBoard board,
            int requiredCost,
            out int totalValue,
            out int activeCount,
            out int benchValue
        )
        {
            totalValue = 0;
            activeCount = 0;
            benchValue = 0;

            if (requiredCost <= 0)
            {
                return true;
            }

            for (var i = 0; i < _selectedTributes.Count; i++)
            {
                var slot = _selectedTributes[i];
                var unit = board.GetCharacter(slot);
                if (unit == null)
                {
                    continue;
                }

                var v = unit.EffectiveTributeValue;
                totalValue += v;
                if (slot.IsActive)
                {
                    activeCount++;
                }
                else
                {
                    benchValue += v;
                }
            }

            if (requiredCost == 4)
            {
                return activeCount >= _boundEngine.Rules.ActiveZoneCount && benchValue >= 2;
            }

            return totalValue >= requiredCost;
        }

        private bool AreSelectedTributesSatisfied(PlayerBoard board, int requiredCost)
        {
            return EvaluateSelectedTributes(board, requiredCost, out _, out _, out _);
        }

        private void HandleDuelEvent(DuelEvent duelEvent)
        {
            _highlightsDirty = true;
            if (duelEvent is CardTributedEvent tributed)
            {
                if (_tiles.TryGetValue(TileKey(tributed.Player, tributed.Slot), out var tribTile))
                {
                    _pendingTributeWorldPositions.Add(tribTile.GetCardAnchorPosition());
                }
            }
            else if (duelEvent is CharacterSummonedEvent summoned)
            {
                SyncFullBoard(true);
                if (_tiles.TryGetValue(TileKey(summoned.Player, summoned.Slot), out var tile))
                {
                    var cardDef = _session.Catalog.GetCard(summoned.CardId);
                    var color = ComicCardArtGenerator.GetCardTypeColor(
                        cardDef.CardType,
                        cardDef.UniverseId
                    );
                    if (summoned.TributesPaid > 0 && _pendingTributeWorldPositions.Count > 0)
                    {
                        _animator.PlayTributeSacrificeEffect(
                            new List<Vector3>(_pendingTributeWorldPositions),
                            tile.GetCardAnchorPosition(),
                            color
                        );
                        _pendingTributeWorldPositions.Clear();
                        if (_hud != null)
                        {
                            _hud.ShowSplashToast(
                                cardDef.SummonCost == 4
                                    ? "EVOCAZIONE SUPREMA!"
                                    : "EVOCAZIONE SACRIFICIO!",
                                cardDef.Name + " (Costo " + cardDef.SummonCost + ")",
                                color
                            );
                        }
                    }
                    else
                    {
                        _animator.PlaySummonSlamEffect(
                            tile.GetCardAnchorPosition(),
                            color,
                            cardDef.SummonCost >= 2
                        );
                    }
                }
            }
            else if (duelEvent is FieldCardActivatedEvent fieldAct)
            {
                SyncFullBoard(true);
                if (_hud != null)
                {
                    var def = _session.Catalog.GetCard(fieldAct.CardId);
                    _hud.ShowSplashToast(
                        "CAMPO ATTIVO!",
                        def.Name,
                        ComicCardArtGenerator.GetCardTypeColor(CardType.Field, def.UniverseId)
                    );
                }
            }
            else if (duelEvent is TrapTriggeredEvent trapTrig)
            {
                SyncFullBoard(true);
                if (_hud != null)
                {
                    var def = _session.Catalog.GetCard(trapTrig.CardId);
                    _hud.ShowSplashToast(
                        "⚡ TRAPPOLA SCATTATA!",
                        def.Name,
                        ComicCardArtGenerator.GetCardTypeColor(CardType.Trap, def.UniverseId)
                    );
                }
            }
            else if (duelEvent is CharacterTransformedEvent transformed)
            {
                if (_cardViews.TryGetValue(transformed.CardInstanceId, out var view))
                {
                    var newDef = _session.Catalog.GetCard(transformed.NewCardId);
                    var req = _boundEngine.Rules.GetRequiredTributes(newDef);
                    var energyColor =
                        transformed.NewCardId == "tr_leo_pyro"
                            ? new Color(1.0f, 0.48f, 0.16f)
                            : new Color(0.24f, 0.96f, 0.62f);

                    if (_hud != null)
                    {
                        _hud.ShowSplashToast("ANELLO PRISMATICO!", newDef.Name, energyColor);
                    }

                    _animator.PlayTransformAnimation(
                        view,
                        energyColor,
                        delegate
                        {
                            view.RefreshDefinition(newDef, req);
                            SyncFullBoard(true);
                        }
                    );
                }
                else
                {
                    SyncFullBoard(true);
                }
            }
            else if (duelEvent is TileTerrainChangedEvent terrain)
            {
                if (_tiles.TryGetValue(TileKey(terrain.Player, terrain.Slot), out var tile))
                {
                    tile.SetTerrain(terrain.NewUniverseId, true);
                    _animator.PlayTerrainMorphEffect(
                        tile.GetCardAnchorPosition(),
                        BonelliMaterialFactory.GetUniverseColor(terrain.NewUniverseId)
                    );
                }
            }
            else if (duelEvent is CardDrawnEvent drawn)
            {
                SyncFullBoard(true);
                if (
                    drawn.Player == PlayerId.PlayerOne
                    && _cardViews.TryGetValue(drawn.CardInstanceId, out var view)
                )
                {
                    var hand = _boundEngine.GetBoard(PlayerId.PlayerOne).Hand;
                    var idx = Mathf.Max(0, hand.Count - 1);
                    for (var i = 0; i < hand.Count; i++)
                    {
                        if (hand[i].InstanceId == drawn.CardInstanceId)
                        {
                            idx = i;
                            break;
                        }
                    }

                    var handPos = ComputeHandTargetPosition(
                        idx,
                        Mathf.Max(1, hand.Count),
                        out var handRot
                    );
                    _animator.PlayDrawArc(
                        view,
                        _playerDeckStack.transform.position + Vector3.up * 0.06f,
                        handPos,
                        handRot
                    );
                }
            }
            else if (duelEvent is AttackDeclaredEvent attack)
            {
                if (_cardViews.TryGetValue(attack.AttackerCardInstanceId, out var attackerView))
                {
                    var targetOwner = attack.AttackerPlayer.Opponent();
                    var targetPos =
                        attack.IsDirectAttack || !attack.DefenderSlot.HasValue
                            ? (
                                targetOwner == PlayerId.PlayerTwo
                                    ? new Vector3(0f, 1.1f, 1.05f)
                                    : new Vector3(0f, 1.1f, -1.05f)
                            )
                            : _tiles[TileKey(targetOwner, attack.DefenderSlot.Value)]
                                .GetCardAnchorPosition();

                    if (_hud != null)
                    {
                        if (attack.IsDirectAttack)
                        {
                            _hud.ShowSplashToast(
                                "ATTACCO DIRETTO!",
                                attack.AttackerPlayer == PlayerId.PlayerOne
                                    ? "Colpo ai Life Points avversari!"
                                    : "L'avversario colpisce i tuoi LP!",
                                new Color(0.95f, 0.28f, 0.22f)
                            );
                        }
                        else if (attack.DefenderStruckFirst)
                        {
                            _hud.ShowSplashToast(
                                "⚡ PRECEDENZA PESO!",
                                "Difensore più veloce ("
                                    + attack.DefenderWeight
                                    + " < "
                                    + attack.AttackerWeight
                                    + ") colpisce per primo!",
                                new Color(0.28f, 0.90f, 1.0f)
                            );
                        }
                    }

                    _animator.PlayAttackSequence(
                        attackerView,
                        targetPos,
                        attack.IsDirectAttack,
                        false
                    );
                }
            }
            else if (duelEvent is TerrainComboUpdatedEvent comboEvent)
            {
                SyncFullBoard(true);
                if (comboEvent.HasResonance && _hud != null)
                {
                    _hud.ShowSplashToast(
                        "RISONANZA!",
                        "+" + comboEvent.TerrainGenericBonus + " GEN sul campo!",
                        new Color(0.98f, 0.80f, 0.24f)
                    );
                }
            }
            else if (
                duelEvent is StatsModifiedEvent
                || duelEvent is CharacterPromotedEvent
                || duelEvent is ActiveSwitchedEvent
                || duelEvent is PositionChangedEvent
                || duelEvent is CardDestroyedEvent
                || duelEvent is SpellActivatedEvent
                || duelEvent is TrapSetEvent
                || duelEvent is DuelEndedEvent
            )
            {
                SyncFullBoard(true);
            }
        }

        private void SyncFullBoard(bool animate)
        {
            if (_boundEngine == null)
            {
                return;
            }

            _highlightsDirty = true;
            _aliveIdsScratch.Clear();
            SyncPlayerBoard(PlayerId.PlayerOne, _aliveIdsScratch, animate);
            SyncPlayerBoard(PlayerId.PlayerTwo, _aliveIdsScratch, animate);

            _toRemoveScratch.Clear();
            foreach (var kv in _cardViews)
            {
                if (!_aliveIdsScratch.Contains(kv.Key))
                {
                    _toRemoveScratch.Add(kv.Key);
                }
            }

            for (var i = 0; i < _toRemoveScratch.Count; i++)
            {
                var view = _cardViews[_toRemoveScratch[i]];
                if (view != null)
                {
                    Object.Destroy(view.gameObject);
                }

                _cardViews.Remove(_toRemoveScratch[i]);
            }

            UpdateStackVisual(
                _playerDeckStack,
                _boundEngine.GetBoard(PlayerId.PlayerOne).Deck.Count
            );
            UpdateStackVisual(
                _opponentDeckStack,
                _boundEngine.GetBoard(PlayerId.PlayerTwo).Deck.Count
            );
            UpdateStackVisual(
                _playerGraveStack,
                _boundEngine.GetBoard(PlayerId.PlayerOne).Graveyard.Count
            );
            UpdateStackVisual(
                _opponentGraveStack,
                _boundEngine.GetBoard(PlayerId.PlayerTwo).Graveyard.Count
            );

            var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);
            if (
                _selectedAttackerActiveIndex < 0
                || _selectedAttackerActiveIndex >= p1.ActiveZones.Count
                || p1.ActiveZones[_selectedAttackerActiveIndex] == null
                || p1.ActiveZones[_selectedAttackerActiveIndex].HasAttackedThisTurn
            )
            {
                _selectedAttackerActiveIndex = FindFirstReadyActiveIndex(p1);
            }
        }

        private void SyncPlayerBoard(PlayerId player, HashSet<int> aliveIds, bool animate)
        {
            var board = _boundEngine.GetBoard(player);
            var y = SecretHideoutBuilder.TableSurfaceY + 0.022f;
            var sign = player == PlayerId.PlayerOne ? -1f : 1f;

            // 1. Dynamic Active Formation positioning
            SyncActiveFormation(player, board, y, sign, aliveIds, animate);

            // 2. 4 Bench slots
            float[] benchXs = { -0.405f, -0.135f, 0.135f, 0.405f };
            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var slot = FieldSlot.Bench(b);
                var tile = _tiles[TileKey(player, slot)];
                tile.SetDynamicTargetPosition(new Vector3(benchXs[b], y, sign * 0.61f), animate);
                SyncSlot(
                    player,
                    slot,
                    board.BenchZones[b],
                    board.BenchTerrains[b],
                    new Vector3(benchXs[b], y + 0.032f, sign * 0.61f),
                    0.72f,
                    aliveIds,
                    animate
                );
            }

            // 3. Field card face-up on Field pedestal
            if (board.FieldCard != null)
            {
                var view = GetOrCreateCardView(board.FieldCard);
                view.IsInHand = false;
                view.IsSelected = false;
                view.IsHovered = false;
                var fieldPos =
                    player == PlayerId.PlayerOne
                        ? new Vector3(-0.77f, y + 0.024f, -0.22f)
                        : new Vector3(0.77f, y + 0.024f, 0.22f);
                view.SetTargetPose(
                    fieldPos,
                    Quaternion.Euler(90f, 0f, 0f),
                    Vector3.one * 0.72f,
                    animate ? 11f : 100f
                );
                aliveIds.Add(board.FieldCard.InstanceId);
            }

            // 4. Set Traps face-down on Trap pedestals
            for (var t = 0; t < board.TrapZones.Count; t++)
            {
                var trap = board.TrapZones[t];
                if (trap == null)
                {
                    continue;
                }

                var view = GetOrCreateCardView(trap);
                view.IsInHand = false;
                view.IsSelected = false;
                view.IsHovered = false;
                var tx =
                    player == PlayerId.PlayerOne
                        ? (t == 0 ? -0.88f : -0.66f)
                        : (t == 0 ? 0.66f : 0.88f);
                var trapPos = new Vector3(tx, y + 0.024f, sign * 0.575f);
                view.SetTargetPose(
                    trapPos,
                    Quaternion.Euler(-90f, 0f, 0f),
                    Vector3.one * 0.60f,
                    animate ? 11f : 100f
                );
                aliveIds.Add(trap.InstanceId);
            }

            // 5. PlayerOne Hand
            if (player == PlayerId.PlayerOne)
            {
                for (var i = 0; i < board.Hand.Count; i++)
                {
                    var card = board.Hand[i];
                    var view = GetOrCreateCardView(card);
                    view.IsInHand = true;
                    view.UpdateLiveStats(
                        card.Definition.Attack,
                        card.Definition.Defense,
                        card.Definition.Attack,
                        card.Definition.Defense,
                        card.Definition.Weight,
                        card.Definition.Weight
                    );
                    aliveIds.Add(card.InstanceId);
                }
            }
        }

        private void SyncActiveFormation(
            PlayerId player,
            PlayerBoard board,
            float y,
            float sign,
            HashSet<int> aliveIds,
            bool animate
        )
        {
            var formation = board.GetActiveFormation();
            var u0 = board.GetActiveCharacter(0);
            var u1 = board.GetActiveCharacter(1);

            Vector3 pos0;
            Vector3 pos1;
            float scale0 = 0.84f;
            float scale1 = 0.84f;

            if (formation == ActiveFormation.TankShieldingAttacker && u0 != null && u1 != null)
            {
                // Tank horizontally in FRONT (closer to center Z = 0), Attacker vertically BEHIND it!
                var tankPos = new Vector3(0f, y, sign * 0.125f);
                var atkPos = new Vector3(0f, y, sign * 0.355f);
                if (u0.IsTank)
                {
                    pos0 = tankPos;
                    pos1 = atkPos;
                    scale0 = 0.82f;
                    scale1 = 0.80f;
                }
                else
                {
                    pos0 = atkPos;
                    pos1 = tankPos;
                    scale0 = 0.80f;
                    scale1 = 0.82f;
                }
            }
            else if (formation == ActiveFormation.DualTanks)
            {
                pos0 = new Vector3(-0.165f, y, sign * 0.22f);
                pos1 = new Vector3(0.165f, y, sign * 0.22f);
                scale0 = 0.82f;
                scale1 = 0.82f;
            }
            else if (formation == ActiveFormation.DualAttackers)
            {
                pos0 = new Vector3(-0.145f, y, sign * 0.24f);
                pos1 = new Vector3(0.145f, y, sign * 0.24f);
                scale0 = 0.84f;
                scale1 = 0.84f;
            }
            else
            {
                pos0 = new Vector3(-0.16f, y, sign * 0.22f);
                pos1 = new Vector3(0.16f, y, sign * 0.22f);
            }

            var tile0 = _tiles[TileKey(player, FieldSlot.Active(0))];
            var tile1 = _tiles[TileKey(player, FieldSlot.Active(1))];
            tile0.SetDynamicTargetPosition(pos0, animate);
            tile1.SetDynamicTargetPosition(pos1, animate);

            SyncSlot(
                player,
                FieldSlot.Active(0),
                u0,
                board.ActiveTerrains[0],
                pos0 + new Vector3(0f, 0.032f, 0f),
                scale0,
                aliveIds,
                animate
            );
            SyncSlot(
                player,
                FieldSlot.Active(1),
                u1,
                board.ActiveTerrains[1],
                pos1 + new Vector3(0f, 0.032f, 0f),
                scale1,
                aliveIds,
                animate
            );
        }

        private void SyncSlot(
            PlayerId player,
            FieldSlot slot,
            FieldCharacter character,
            string terrainUniverseId,
            Vector3 cardAnchorPos,
            float cardScale,
            HashSet<int> aliveIds,
            bool animate
        )
        {
            var tile = _tiles[TileKey(player, slot)];
            tile.SetTerrain(terrainUniverseId, animate);

            if (character == null)
            {
                tile.SetComboState(false, false, 0, 0, 0, 0);
                return;
            }

            tile.SetComboState(
                character.HasTerrainAffinity,
                character.HasTerrainResonance,
                character.TerrainGenericBonus,
                character.TerrainAttackBonus,
                character.TerrainDefenseBonus,
                character.TerrainWeightModifier
            );

            var view = GetOrCreateCardView(character.Card);
            view.IsInHand = false;
            view.IsSelected = false;
            view.IsHovered = false;
            view.UpdateLiveStats(
                character.CurrentAttack,
                character.CurrentDefense,
                character.Card.Definition.Attack,
                character.Card.Definition.Defense,
                character.CurrentWeight,
                character.Card.Definition.Weight
            );

            var isFaceDown = character.Position == BattlePosition.FaceDownDefense;
            var rot = isFaceDown
                ? Quaternion.Euler(-90f, 0f, 0f)
                : (
                    character.Position == BattlePosition.FaceUpDefense
                        ? Quaternion.Euler(90f, 90f, 0f)
                        : Quaternion.Euler(90f, 0f, 0f)
                );

            view.SetTargetPose(cardAnchorPos, rot, Vector3.one * cardScale, animate ? 11f : 100f);
            aliveIds.Add(character.Card.InstanceId);
        }

        private void UpdateHandCardTransforms()
        {
            if (_boundEngine == null || _cameraController == null)
            {
                return;
            }

            var cam = _cameraController.ActiveCamera;
            var camTransform = cam != null ? cam.transform : null;
            var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);
            var count = p1.Hand.Count;
            for (var i = 0; i < count; i++)
            {
                var card = p1.Hand[i];
                if (!_cardViews.TryGetValue(card.InstanceId, out var view))
                {
                    continue;
                }

                var isSelected =
                    _selectedHandCard != null && _selectedHandCard.InstanceId == card.InstanceId;
                var isHovered = _hoveredCard != null && _hoveredCard.InstanceId == card.InstanceId;
                view.IsSelected = isSelected;
                view.IsHovered = isHovered;

                var targetPos = ComputeHandTargetPosition(i, count, out var targetRot);
                var scale = Vector3.one * 0.68f;
                if (isSelected && camTransform != null)
                {
                    targetPos += camTransform.up * 0.09f - camTransform.forward * 0.075f;
                    targetRot = Quaternion.LookRotation(camTransform.forward, camTransform.up);
                    scale = Vector3.one * 0.82f;
                }
                else if (isHovered && camTransform != null)
                {
                    targetPos += camTransform.up * 0.072f - camTransform.forward * 0.055f;
                    targetRot = Quaternion.LookRotation(camTransform.forward, camTransform.up);
                    scale = Vector3.one * 0.80f;
                }

                view.SetTargetPose(targetPos, targetRot, scale, 14f);
            }
        }

        private Vector3 ComputeHandTargetPosition(int index, int count, out Quaternion rotation)
        {
            var cam = _cameraController.ActiveCamera;
            if (cam == null || !_cameraController.IsSeated)
            {
                rotation = Quaternion.Euler(45f, 0f, 0f);
                var spreadFallback = (index - (count - 1) * 0.5f) * 0.16f;
                return new Vector3(
                    spreadFallback,
                    SecretHideoutBuilder.TableSurfaceY + 0.18f,
                    -0.88f
                );
            }

            var camTransform = cam.transform;
            var centerOffset = index - (count - 1) * 0.5f;
            var spacing = count > 6 ? 0.114f : 0.148f;
            var arcDip = -Mathf.Abs(centerOffset) * 0.013f;

            var basePos =
                camTransform.position
                + camTransform.forward * 0.76f
                - camTransform.up * 0.21f
                + camTransform.right * (centerOffset * spacing)
                + camTransform.up * arcDip;

            rotation =
                Quaternion.LookRotation(camTransform.forward, camTransform.up)
                * Quaternion.Euler(0f, 0f, -centerOffset * 4.0f);
            return basePos;
        }

        private void RefreshHighlightsIfDirty()
        {
            var selectedHandId = _selectedHandCard != null ? _selectedHandCard.InstanceId : -1;
            var hasSelectedField = _selectedFieldSlot.HasValue;
            var selectedField = hasSelectedField ? _selectedFieldSlot.Value : default(FieldSlot);
            var tributeCount = _selectedTributes.Count;

            if (
                !_highlightsDirty
                && _lastHlHoverTile == _hoveredTile
                && _lastHlPhase == _boundEngine.CurrentPhase
                && _lastHlTurnNumber == _boundEngine.TurnNumber
                && _lastHlActivePlayer == _boundEngine.ActivePlayer
                && _lastHlStatus == _boundEngine.Status
                && _lastHlAiRunning == _session.IsAiTurnRunning
                && _lastHlSelectedHandId == selectedHandId
                && _lastHlHasSelectedField == hasSelectedField
                && (!hasSelectedField || _lastHlSelectedField == selectedField)
                && _lastHlSelectedAttacker == _selectedAttackerActiveIndex
                && _lastHlSelectedTributeCount == tributeCount
            )
            {
                return;
            }

            _highlightsDirty = false;
            _lastHlHoverTile = _hoveredTile;
            _lastHlPhase = _boundEngine.CurrentPhase;
            _lastHlTurnNumber = _boundEngine.TurnNumber;
            _lastHlActivePlayer = _boundEngine.ActivePlayer;
            _lastHlStatus = _boundEngine.Status;
            _lastHlAiRunning = _session.IsAiTurnRunning;
            _lastHlSelectedHandId = selectedHandId;
            _lastHlHasSelectedField = hasSelectedField;
            _lastHlSelectedField = selectedField;
            _lastHlSelectedAttacker = _selectedAttackerActiveIndex;
            _lastHlSelectedTributeCount = tributeCount;

            RefreshHighlights();
        }

        private void RefreshHighlights()
        {
            foreach (var kv in _tiles)
            {
                var tile = kv.Value;
                if (tile.Owner == PlayerId.PlayerOne && _selectedTributes.Contains(tile.Slot))
                {
                    tile.SetHighlight(TileHighlightState.TributeSelected);
                }
                else if (
                    tile.Owner == PlayerId.PlayerOne
                    && (
                        (_selectedFieldSlot.HasValue && _selectedFieldSlot.Value == tile.Slot)
                        || (
                            _boundEngine.CurrentPhase == DuelPhase.Battle
                            && tile.Slot.IsActive
                            && tile.Slot.Index == _selectedAttackerActiveIndex
                        )
                    )
                )
                {
                    tile.SetHighlight(TileHighlightState.FieldSelected);
                }
                else if (IsValidTargetForCurrentState(tile))
                {
                    tile.SetHighlight(TileHighlightState.ValidTarget);
                }
                else if (_hoveredTile == tile)
                {
                    tile.SetHighlight(TileHighlightState.Hover);
                }
                else
                {
                    tile.SetHighlight(TileHighlightState.None);
                }
            }
        }

        private bool IsValidTargetForCurrentState(BoardTile3DView tile)
        {
            if (
                _boundEngine.Status != DuelStatus.InProgress
                || _boundEngine.ActivePlayer != PlayerId.PlayerOne
                || _session.IsAiTurnRunning
            )
            {
                return false;
            }

            var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);
            var p2 = _boundEngine.GetBoard(PlayerId.PlayerTwo);

            if (_boundEngine.CurrentPhase == DuelPhase.Battle)
            {
                if (tile.Owner != PlayerId.PlayerTwo || !tile.Slot.IsActive)
                {
                    return false;
                }

                return IsValidAttackTargetSlot(p2, tile.Slot);
            }

            if (_boundEngine.CurrentPhase == DuelPhase.Main && _selectedHandCard != null)
            {
                var def = _selectedHandCard.Definition;
                if (def.CardType == CardType.Spell)
                {
                    if (RequiresEnemyTarget(def))
                    {
                        return tile.Owner == PlayerId.PlayerTwo
                            && p2.GetCharacter(tile.Slot) != null;
                    }

                    return tile.Owner == PlayerId.PlayerOne && RequiresFriendlyTarget(def);
                }

                if (tile.Owner != PlayerId.PlayerOne || !def.IsUnit)
                {
                    return false;
                }

                var required = _boundEngine.Rules.GetRequiredTributes(def);
                if (!AreSelectedTributesSatisfied(p1, required))
                {
                    return p1.GetCharacter(tile.Slot) != null;
                }

                return p1.GetCharacter(tile.Slot) == null || _selectedTributes.Contains(tile.Slot);
            }

            return false;
        }

        private static bool HasAnyActiveUnit(PlayerBoard board)
        {
            var activeZones = board.ActiveZones;
            for (var i = 0; i < activeZones.Count; i++)
            {
                if (activeZones[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsValidAttackTargetSlot(PlayerBoard enemyBoard, FieldSlot slot)
        {
            var hasAnyActive = false;
            var hasTank = false;
            var activeZones = enemyBoard.ActiveZones;
            for (var i = 0; i < activeZones.Count; i++)
            {
                var unit = activeZones[i];
                if (unit == null)
                {
                    continue;
                }

                hasAnyActive = true;
                if (unit.IsTank)
                {
                    hasTank = true;
                    break;
                }
            }

            if (!hasAnyActive)
            {
                return true;
            }

            var target = enemyBoard.GetCharacter(slot);
            if (target == null)
            {
                return false;
            }

            return !hasTank || target.IsTank;
        }

        private Card3DView GetOrCreateCardView(CardInstance card)
        {
            if (_cardViews.TryGetValue(card.InstanceId, out var existing) && existing != null)
            {
                return existing;
            }

            var go = new GameObject();
            go.transform.SetParent(_tableRoot, false);
            var view = go.AddComponent<Card3DView>();
            var req = _boundEngine.Rules.GetRequiredTributes(card.Definition);
            view.Initialize(card, req);
            view.SnapToPose(
                _playerDeckStack.transform.position + Vector3.up * 0.05f,
                Quaternion.Euler(-90f, 0f, 0f),
                Vector3.one * 0.68f
            );
            _cardViews[card.InstanceId] = view;
            return view;
        }

        private void ClearAllCardViews()
        {
            foreach (var kv in _cardViews)
            {
                if (kv.Value != null)
                {
                    Object.Destroy(kv.Value.gameObject);
                }
            }

            _cardViews.Clear();
            _pendingTributeWorldPositions.Clear();
        }

        private int ResolveSelectedAttackerIndex(PlayerBoard p1)
        {
            if (
                _selectedAttackerActiveIndex >= 0
                && _selectedAttackerActiveIndex < p1.ActiveZones.Count
            )
            {
                var unit = p1.ActiveZones[_selectedAttackerActiveIndex];
                if (
                    unit != null
                    && unit.Position != BattlePosition.FaceDownDefense
                    && !unit.HasAttackedThisTurn
                )
                {
                    return _selectedAttackerActiveIndex;
                }
            }

            var found = FindFirstReadyActiveIndex(p1);
            _selectedAttackerActiveIndex = found;
            return found;
        }

        private static int FindFirstReadyActiveIndex(PlayerBoard board)
        {
            var bestIdx = -1;
            var bestWeight = int.MaxValue;
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (
                    unit != null
                    && unit.Position != BattlePosition.FaceDownDefense
                    && !unit.HasAttackedThisTurn
                    && unit.CurrentWeight < bestWeight
                )
                {
                    bestWeight = unit.CurrentWeight;
                    bestIdx = a;
                }
            }

            return bestIdx;
        }

        private static void UpdateStackVisual(GameObject stack, int count)
        {
            if (stack == null)
            {
                return;
            }

            stack.SetActive(count > 0);
            var h = Mathf.Clamp(0.015f + count * 0.0040f, 0.018f, 0.14f);
            stack.transform.localScale = new Vector3(1f, h / 0.08f, 1f);
            var p = stack.transform.position;
            p.y = SecretHideoutBuilder.TableSurfaceY + 0.01f + h * 0.5f;
            stack.transform.position = p;
        }

        private static bool RequiresFriendlyTarget(CardDefinition def)
        {
            for (var i = 0; i < def.Effects.Count; i++)
            {
                if (
                    def.Effects[i].Trigger == EffectTrigger.OnActivate
                    && def.Effects[i].RequiresFriendlyTarget
                )
                {
                    return true;
                }
            }

            return false;
        }

        private static bool RequiresEnemyTarget(CardDefinition def)
        {
            for (var i = 0; i < def.Effects.Count; i++)
            {
                if (
                    def.Effects[i].Trigger == EffectTrigger.OnActivate
                    && def.Effects[i].RequiresEnemyTarget
                )
                {
                    return true;
                }
            }

            return false;
        }

        private static string TileKey(PlayerId owner, FieldSlot slot)
        {
            return owner + "_" + slot;
        }
    }
}
