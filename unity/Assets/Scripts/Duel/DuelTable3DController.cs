using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;
using Realities.Unity.InputHandling;
using Realities.Unity.Visuals;
using Realities.Unity.World;
using UnityEngine;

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

        private CardInstance _selectedHandCard;
        private FieldSlot? _selectedFieldSlot;
        private CardInstance _hoveredCard;
        private BoardTile3DView _hoveredTile;
        private BattlePosition _summonPosition = BattlePosition.FaceUpAttack;
        private Vector3 _bellBaseLocalPos;
        private bool _bellBaseCaptured;
        private float _bellBounceTimer;
        private bool _modalWasOpenLastFrame;

        public CardInstance SelectedHandCard
        {
            get { return _selectedHandCard; }
        }
        public FieldSlot? SelectedFieldSlot
        {
            get { return _selectedFieldSlot; }
        }
        public CardInstance HoveredCard
        {
            get { return _hoveredCard; }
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
            RefreshHighlights();
        }

        public void ToggleSummonPosition()
        {
            _summonPosition =
                _summonPosition == BattlePosition.FaceUpAttack
                    ? BattlePosition.FaceDownDefense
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

            // Player slots (near side: -Z)
            CreateTile(PlayerId.PlayerOne, FieldSlot.Active, new Vector3(0f, y, -0.17f), "ATTIVA");
            CreateTile(
                PlayerId.PlayerOne,
                FieldSlot.Bench(0),
                new Vector3(-0.34f, y, -0.46f),
                "PANCH. 1"
            );
            CreateTile(
                PlayerId.PlayerOne,
                FieldSlot.Bench(1),
                new Vector3(0f, y, -0.46f),
                "PANCH. 2"
            );
            CreateTile(
                PlayerId.PlayerOne,
                FieldSlot.Bench(2),
                new Vector3(0.34f, y, -0.46f),
                "PANCH. 3"
            );

            // Opponent slots (far side: +Z)
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Active,
                new Vector3(0f, y, 0.17f),
                "ATTIVA AI"
            );
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Bench(0),
                new Vector3(-0.34f, y, 0.46f),
                "PANCH. 1"
            );
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Bench(1),
                new Vector3(0f, y, 0.46f),
                "PANCH. 2"
            );
            CreateTile(
                PlayerId.PlayerTwo,
                FieldSlot.Bench(2),
                new Vector3(0.34f, y, 0.46f),
                "PANCH. 3"
            );

            // Rounded beveled deck & graveyard stacks on table margins.
            _playerDeckStack = CreateCardStack(
                "PlayerDeckStack",
                new Vector3(0.72f, y, -0.34f),
                true,
                PlayerId.PlayerOne
            );
            _playerGraveStack = CreateCardStack(
                "PlayerGraveStack",
                new Vector3(-0.72f, y, -0.34f),
                false,
                PlayerId.PlayerOne
            );
            _opponentDeckStack = CreateCardStack(
                "OpponentDeckStack",
                new Vector3(-0.72f, y, 0.34f),
                true,
                PlayerId.PlayerTwo
            );
            _opponentGraveStack = CreateCardStack(
                "OpponentGraveStack",
                new Vector3(0.72f, y, 0.34f),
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

            var mesh = ProceduralMeshBuilder.GetBeveledBoxMesh(0.21f, 0.08f, 0.294f, 0.014f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().material = isDeck
                ? BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.14f, 0.16f, 0.26f),
                    0.003f,
                    0.18f
                )
                : BonelliMaterialFactory.CreateInkedMaterial(
                    new Color(0.22f, 0.18f, 0.24f),
                    0.003f,
                    0.22f
                );

            if (isDeck)
            {
                var topFace = new GameObject("DeckTopCard");
                topFace.transform.SetParent(go.transform, false);
                topFace.transform.localPosition = new Vector3(0f, 0.042f, 0f);
                topFace.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                topFace.AddComponent<MeshFilter>().sharedMesh =
                    ProceduralMeshBuilder.GetRoundedCardFaceMesh(0.204f, 0.288f, 0.014f, 5);
                topFace.AddComponent<MeshRenderer>().material =
                    BonelliMaterialFactory.CreateCardFaceMaterial(
                        ComicCardArtGenerator.GetBackTexture()
                    );

                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.22f, 0.09f, 0.30f);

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
            RefreshHighlights();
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
                    var active = _boundEngine.GetBoard(PlayerId.PlayerOne).ActiveCharacter;
                    if (
                        active != null
                        && active.Position == BattlePosition.FaceUpAttack
                        && !active.HasAttackedThisTurn
                    )
                    {
                        _session.DeclareAttack();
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
                if (card.Definition.CardType == CardType.Spell && !RequiresTarget(card.Definition))
                {
                    _session.ActivateSpell(card.InstanceId, null);
                    ClearSelection();
                }
                else
                {
                    ClearSelection();
                }

                return;
            }

            _selectedFieldSlot = null;
            _selectedHandCard = card;
            _selectedTributes.Clear();

            if (card.Definition.CardType == CardType.Spell && !RequiresTarget(card.Definition))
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

            if (_boundEngine.CurrentPhase == DuelPhase.Battle)
            {
                if (tile.Owner == PlayerId.PlayerTwo && tile.Slot.IsActive)
                {
                    _session.DeclareAttack();
                }

                return;
            }

            if (_boundEngine.CurrentPhase != DuelPhase.Main)
            {
                return;
            }

            if (tile.Owner != PlayerId.PlayerOne)
            {
                return;
            }

            var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);

            if (_selectedHandCard != null)
            {
                var def = _selectedHandCard.Definition;
                if (def.CardType == CardType.Spell)
                {
                    if (_session.ActivateSpell(_selectedHandCard.InstanceId, tile.Slot))
                    {
                        ClearSelection();
                    }

                    return;
                }

                var required = _boundEngine.Rules.GetRequiredTributes(def);
                var occupied = p1.GetCharacter(tile.Slot) != null;

                if (required > 0 && occupied && _selectedTributes.Count < required)
                {
                    if (_selectedTributes.Contains(tile.Slot))
                    {
                        _selectedTributes.Remove(tile.Slot);
                    }
                    else
                    {
                        _selectedTributes.Add(tile.Slot);
                    }

                    return;
                }

                var tributeArray = _selectedTributes.ToArray();
                bool ok;
                if (tile.Slot.IsActive)
                {
                    ok = _session.SummonToActive(
                        _selectedHandCard.InstanceId,
                        _summonPosition,
                        tributeArray
                    );
                }
                else
                {
                    ok = _session.SummonToBench(
                        _selectedHandCard.InstanceId,
                        tile.Slot.BenchIndex,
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

            // No hand card selected: first click selects friendly field card to inspect/transform/act.
            // Second click on an already-selected Bench character promotes or switches it immediately!
            var clickedChar = p1.GetCharacter(tile.Slot);
            if (clickedChar != null)
            {
                if (_selectedFieldSlot.HasValue && _selectedFieldSlot.Value == tile.Slot)
                {
                    if (tile.Slot.IsBench)
                    {
                        if (p1.ActiveCharacter == null)
                        {
                            _session.PromoteFromBench(tile.Slot.BenchIndex);
                        }
                        else
                        {
                            _session.SwitchActiveWithBench(tile.Slot.BenchIndex);
                        }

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
        }

        private void HandleDuelEvent(DuelEvent duelEvent)
        {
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
                    var color = BonelliMaterialFactory.GetUniverseColor(cardDef.UniverseId);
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
                                "EVOCAZIONE CRISTALLO!",
                                cardDef.Name + " (" + summoned.TributesPaid + " Cristalli)",
                                color
                            );
                        }
                    }
                    else
                    {
                        _animator.PlaySummonSlamEffect(
                            tile.GetCardAnchorPosition(),
                            color,
                            cardDef.Level >= 5
                        );
                        if (_hud != null && cardDef.Level >= 5)
                        {
                            _hud.ShowSplashToast("EVOCAZIONE!", cardDef.Name, color);
                        }
                    }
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
                    var targetTile = _tiles[TileKey(targetOwner, FieldSlot.Active)];
                    var targetPos = attack.IsDirectAttack
                        ? (
                            targetOwner == PlayerId.PlayerTwo
                                ? new Vector3(0f, 1.1f, 0.95f)
                                : new Vector3(0f, 1.1f, -0.95f)
                        )
                        : targetTile.GetCardAnchorPosition();
                    if (_hud != null && attack.IsDirectAttack)
                    {
                        _hud.ShowSplashToast(
                            "ATTACCO DIRETTO!",
                            attack.AttackerPlayer == PlayerId.PlayerOne
                                ? "Colpo ai Life Points avversari!"
                                : "L'avversario colpisce i tuoi LP!",
                            new Color(0.95f, 0.28f, 0.22f)
                        );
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
                        "+" + comboEvent.TerrainAttackBonus + " ATK sul campo!",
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

            var aliveIds = new HashSet<int>();
            SyncPlayerBoard(PlayerId.PlayerOne, aliveIds, animate);
            SyncPlayerBoard(PlayerId.PlayerTwo, aliveIds, animate);

            var toRemove = new List<int>();
            foreach (var kv in _cardViews)
            {
                if (!aliveIds.Contains(kv.Key))
                {
                    toRemove.Add(kv.Key);
                }
            }

            for (var i = 0; i < toRemove.Count; i++)
            {
                var view = _cardViews[toRemove[i]];
                if (view != null)
                {
                    Object.Destroy(view.gameObject);
                }

                _cardViews.Remove(toRemove[i]);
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
        }

        private void SyncPlayerBoard(PlayerId player, HashSet<int> aliveIds, bool animate)
        {
            var board = _boundEngine.GetBoard(player);

            SyncSlot(
                player,
                FieldSlot.Active,
                board.ActiveCharacter,
                board.ActiveTerrain,
                aliveIds,
                animate
            );
            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                SyncSlot(
                    player,
                    FieldSlot.Bench(b),
                    board.BenchZones[b],
                    board.BenchTerrains[b],
                    aliveIds,
                    animate
                );
            }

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
                        card.Definition.Defense
                    );
                    aliveIds.Add(card.InstanceId);
                }
            }
        }

        private void SyncSlot(
            PlayerId player,
            FieldSlot slot,
            FieldCharacter character,
            string terrainUniverseId,
            HashSet<int> aliveIds,
            bool animate
        )
        {
            var tile = _tiles[TileKey(player, slot)];
            tile.SetTerrain(terrainUniverseId, animate);

            if (character == null)
            {
                tile.SetComboState(false, false, 0, 0);
                return;
            }

            tile.SetComboState(
                character.HasTerrainAffinity,
                character.HasTerrainResonance,
                character.TerrainAttackBonus,
                character.TerrainDefenseBonus
            );

            var view = GetOrCreateCardView(character.Card);
            view.IsInHand = false;
            view.IsSelected = false;
            view.IsHovered = false;
            view.UpdateLiveStats(
                character.CurrentAttack,
                character.CurrentDefense,
                character.Card.Definition.Attack,
                character.Card.Definition.Defense
            );

            var pos = tile.GetCardAnchorPosition();
            var isFaceDown = character.Position == BattlePosition.FaceDownDefense;
            var rot = isFaceDown ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.Euler(90f, 0f, 0f);
            if (character.Position == BattlePosition.FaceUpDefense)
            {
                rot = Quaternion.Euler(90f, 90f, 0f);
            }

            view.SetTargetPose(pos, rot, Vector3.one * 0.96f, animate ? 11f : 100f);
            aliveIds.Add(character.Card.InstanceId);
        }

        private void UpdateHandCardTransforms()
        {
            if (_boundEngine == null || _cameraController == null)
            {
                return;
            }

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
                var scale = Vector3.one * 0.72f;
                if (isSelected)
                {
                    targetPos +=
                        _cameraController.ActiveCamera.transform.up * 0.09f
                        - _cameraController.ActiveCamera.transform.forward * 0.075f;
                    targetRot = Quaternion.LookRotation(
                        _cameraController.ActiveCamera.transform.forward,
                        _cameraController.ActiveCamera.transform.up
                    );
                    scale = Vector3.one * 0.85f;
                }
                else if (isHovered)
                {
                    targetPos +=
                        _cameraController.ActiveCamera.transform.up * 0.072f
                        - _cameraController.ActiveCamera.transform.forward * 0.055f;
                    targetRot = Quaternion.LookRotation(
                        _cameraController.ActiveCamera.transform.forward,
                        _cameraController.ActiveCamera.transform.up
                    );
                    scale = Vector3.one * 0.83f;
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
                    -0.78f
                );
            }

            var centerOffset = index - (count - 1) * 0.5f;
            var spacing = count > 6 ? 0.118f : 0.152f;
            var arcDip = -Mathf.Abs(centerOffset) * 0.014f;

            var basePos =
                cam.transform.position
                + cam.transform.forward * 0.75f
                - cam.transform.up * 0.205f
                + cam.transform.right * (centerOffset * spacing)
                + cam.transform.up * arcDip;

            rotation =
                Quaternion.LookRotation(cam.transform.forward, cam.transform.up)
                * Quaternion.Euler(0f, 0f, -centerOffset * 4.2f);
            return basePos;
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
                    && _selectedFieldSlot.HasValue
                    && _selectedFieldSlot.Value == tile.Slot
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

            if (_boundEngine.CurrentPhase == DuelPhase.Battle)
            {
                return tile.Owner == PlayerId.PlayerTwo && tile.Slot.IsActive;
            }

            if (
                _boundEngine.CurrentPhase == DuelPhase.Main
                && _selectedHandCard != null
                && tile.Owner == PlayerId.PlayerOne
            )
            {
                var def = _selectedHandCard.Definition;
                if (def.CardType == CardType.Spell)
                {
                    return RequiresTarget(def);
                }

                var p1 = _boundEngine.GetBoard(PlayerId.PlayerOne);
                var required = _boundEngine.Rules.GetRequiredTributes(def);
                if (_selectedTributes.Count < required)
                {
                    return p1.GetCharacter(tile.Slot) != null;
                }

                return p1.GetCharacter(tile.Slot) == null || _selectedTributes.Contains(tile.Slot);
            }

            return false;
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
                Vector3.one * 0.72f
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

        private static void UpdateStackVisual(GameObject stack, int count)
        {
            if (stack == null)
            {
                return;
            }

            stack.SetActive(count > 0);
            var h = Mathf.Clamp(0.015f + count * 0.0042f, 0.018f, 0.14f);
            stack.transform.localScale = new Vector3(1f, h / 0.08f, 1f);
            var p = stack.transform.position;
            p.y = SecretHideoutBuilder.TableSurfaceY + 0.01f + h * 0.5f;
            stack.transform.position = p;
        }

        private static bool RequiresTarget(CardDefinition def)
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

        private static string TileKey(PlayerId owner, FieldSlot slot)
        {
            return owner + "_" + slot;
        }
    }
}
