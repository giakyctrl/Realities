#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Realities.Core.Cards;
using Realities.Core.Events;

namespace Realities.Core.Duel
{
    public sealed class DuelEngine
    {
        private readonly PlayerBoard[] _boards;
        private readonly List<DuelEvent> _eventLog = new List<DuelEvent>();
        private int _nextEventSequence = 1;

        private DuelEngine(
            CardCatalog catalog,
            DuelRules rules,
            PlayerBoard playerOneBoard,
            PlayerBoard playerTwoBoard
        )
        {
            Catalog = catalog;
            Rules = rules;
            _boards = new PlayerBoard[] { playerOneBoard, playerTwoBoard };
            EventLog = new ReadOnlyCollection<DuelEvent>(_eventLog);
            Status = DuelStatus.InProgress;
            Winner = null;
            WinReason = WinReason.None;
            TurnNumber = 1;
            ActivePlayer = PlayerId.PlayerOne;
            CurrentPhase = DuelPhase.Draw;
        }

        public CardCatalog Catalog { get; }
        public DuelRules Rules { get; }
        public DuelStatus Status { get; private set; }
        public PlayerId? Winner { get; private set; }
        public WinReason WinReason { get; private set; }
        public int TurnNumber { get; private set; }
        public PlayerId ActivePlayer { get; private set; }
        public DuelPhase CurrentPhase { get; private set; }
        public IReadOnlyList<DuelEvent> EventLog { get; }

        public event Action<DuelEvent>? OnEvent;

        public static DuelEngine Start(
            CardCatalog catalog,
            DuelRules rules,
            PlayerSetup playerOne,
            PlayerSetup playerTwo,
            IRandomSource? random = null,
            bool shuffleDecks = true
        )
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (playerOne == null)
            {
                throw new ArgumentNullException(nameof(playerOne));
            }

            if (playerTwo == null)
            {
                throw new ArgumentNullException(nameof(playerTwo));
            }

            ValidateDeckSize(playerOne, rules);
            ValidateDeckSize(playerTwo, rules);

            var nextInstanceId = 1;
            var boardOne = BuildBoard(
                catalog,
                rules,
                PlayerId.PlayerOne,
                playerOne,
                ref nextInstanceId
            );
            var boardTwo = BuildBoard(
                catalog,
                rules,
                PlayerId.PlayerTwo,
                playerTwo,
                ref nextInstanceId
            );

            if (shuffleDecks)
            {
                var rng = random ?? new SeededRandomSource(0);
                SeededRandomSource.Shuffle(boardOne.InternalDeck, rng);
                SeededRandomSource.Shuffle(boardTwo.InternalDeck, rng);
            }

            var engine = new DuelEngine(catalog, rules, boardOne, boardTwo);
            engine.EmitEvent(
                new DuelStartedEvent(
                    engine.NextSequence(),
                    engine.TurnNumber,
                    engine.CurrentPhase,
                    playerOne.Name,
                    playerTwo.Name,
                    rules.StartingLifePoints
                )
            );

            engine.DrawCards(PlayerId.PlayerOne, rules.StartingHandSize);
            if (engine.Status == DuelStatus.InProgress)
            {
                engine.DrawCards(PlayerId.PlayerTwo, rules.StartingHandSize);
            }

            if (engine.Status == DuelStatus.InProgress)
            {
                engine.EmitEvent(
                    new TurnStartedEvent(
                        engine.NextSequence(),
                        engine.TurnNumber,
                        engine.CurrentPhase,
                        engine.ActivePlayer
                    )
                );

                if (engine.Rules.FirstPlayerSkipsDraw)
                {
                    engine.GetBoard(engine.ActivePlayer).HasDrawnThisTurn = true;
                    engine.TransitionPhase(DuelPhase.Main);
                }
            }

            return engine;
        }

        public PlayerBoard GetBoard(PlayerId player)
        {
            return _boards[(int)player];
        }

        public ActionResult DrawCard(PlayerId player)
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            if (player != ActivePlayer)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NotActivePlayer,
                    "It is not this player's turn."
                );
            }

            if (CurrentPhase != DuelPhase.Draw)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPhase,
                    "You can only draw your turn card during the Draw phase."
                );
            }

            DrawCards(player, 1);
            if (Status == DuelStatus.InProgress)
            {
                GetBoard(player).HasDrawnThisTurn = true;
                TransitionPhase(DuelPhase.Main);
            }

            return ActionResult.Ok();
        }

        public ActionResult SummonToActive(
            PlayerId player,
            int handCardInstanceId,
            int activeIndex = 0,
            BattlePosition position = BattlePosition.FaceUpAttack,
            IReadOnlyList<FieldSlot>? tributeSlots = null
        )
        {
            if (activeIndex < 0 || activeIndex >= Rules.ActiveZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Active index {activeIndex} is out of range."
                );
            }

            return SummonCharacter(
                player,
                handCardInstanceId,
                FieldSlot.Active(activeIndex),
                position,
                tributeSlots
            );
        }

        public ActionResult SummonToBench(
            PlayerId player,
            int handCardInstanceId,
            int benchIndex,
            BattlePosition position = BattlePosition.FaceUpAttack,
            IReadOnlyList<FieldSlot>? tributeSlots = null
        )
        {
            if (benchIndex < 0 || benchIndex >= Rules.BenchZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Bench index {benchIndex} is out of range."
                );
            }

            return SummonCharacter(
                player,
                handCardInstanceId,
                FieldSlot.Bench(benchIndex),
                position,
                tributeSlots
            );
        }

        public ActionResult SummonCharacter(
            PlayerId player,
            int handCardInstanceId,
            FieldSlot targetSlot,
            BattlePosition position = BattlePosition.FaceUpAttack,
            IReadOnlyList<FieldSlot>? tributeSlots = null
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            if (board.NormalSummonsUsedThisTurn >= Rules.NormalSummonsPerTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NormalSummonLimitReached,
                    "Normal summon limit reached for this turn."
                );
            }

            var handIndex = FindCardIndex(board.InternalHand, handCardInstanceId);
            if (handIndex < 0)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CardNotInHand,
                    $"Card instance {handCardInstanceId} is not in {player}'s hand."
                );
            }

            var card = board.InternalHand[handIndex];
            if (!card.Definition.IsUnit)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only Hero or Villain cards can be summoned."
                );
            }

            if (
                position != BattlePosition.FaceUpAttack
                && position != BattlePosition.FaceUpDefense
                && position != BattlePosition.FaceDownDefense
            )
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPosition,
                    "Summon position must be FaceUpAttack, FaceUpDefense, or FaceDownDefense."
                );
            }

            if (!IsValidSlot(targetSlot))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Target slot {targetSlot} is out of range."
                );
            }

            var requiredCost = Rules.GetRequiredTributes(card.Definition);
            var tributes = tributeSlots ?? Array.Empty<FieldSlot>();
            var tributeCheck = ValidateTributes(board, card.Definition, requiredCost, tributes);
            if (!tributeCheck.Success)
            {
                return tributeCheck;
            }

            var targetWillBeFreed = false;
            for (var i = 0; i < tributes.Count; i++)
            {
                if (tributes[i] == targetSlot)
                {
                    targetWillBeFreed = true;
                    break;
                }
            }

            if (board.GetCharacter(targetSlot) != null && !targetWillBeFreed)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ZoneOccupied,
                    $"Target slot {targetSlot} is already occupied."
                );
            }

            for (var i = 0; i < tributes.Count; i++)
            {
                var tributeSlot = tributes[i];
                var sacrificed = board.GetCharacter(tributeSlot)!;
                board.SetCharacter(tributeSlot, null);
                var sacrificedCardId = sacrificed.Card.Definition.Id;
                sacrificed.Card.RevertToBase();
                board.InternalGraveyard.Add(sacrificed.Card);
                EmitEvent(
                    new CardTributedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        tributeSlot,
                        sacrificed.Card.InstanceId,
                        sacrificedCardId
                    )
                );
            }

            board.InternalHand.RemoveAt(handIndex);
            var summoned = new FieldCharacter(card, position, TurnNumber);
            board.SetCharacter(targetSlot, summoned);
            board.NormalSummonsUsedThisTurn++;

            EmitEvent(
                new CharacterSummonedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    targetSlot,
                    card.InstanceId,
                    card.Definition.Id,
                    position,
                    tributes.Count
                )
            );

            if (board.GetTerrain(targetSlot) == null || tributes.Count > 0)
            {
                SetSlotTerrain(player, targetSlot, card.Definition.UniverseId);
            }

            RecalculateAllBoardModifiers();

            var isFaceUp =
                position == BattlePosition.FaceUpAttack || position == BattlePosition.FaceUpDefense;
            if (isFaceUp)
            {
                ExecuteEffects(
                    player,
                    card.Definition.Effects,
                    EffectTrigger.OnSummon,
                    targetSlot,
                    null,
                    card.Definition.UniverseId
                );

                if (Status == DuelStatus.InProgress && tributes.Count > 0)
                {
                    ExecuteEffects(
                        player,
                        card.Definition.Effects,
                        EffectTrigger.OnTributeSummon,
                        targetSlot,
                        null,
                        card.Definition.UniverseId
                    );
                }

                if (Status == DuelStatus.InProgress)
                {
                    TryTriggerTraps(
                        player.Opponent(),
                        EffectTrigger.OnOpponentSummon,
                        targetSlot,
                        null
                    );
                }
            }

            return ActionResult.Ok();
        }

        public ActionResult PromoteFromBench(
            PlayerId player,
            int benchIndex,
            int targetActiveIndex = -1
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            var activeIdx = targetActiveIndex;
            if (activeIdx < 0)
            {
                activeIdx = board.FindFirstEmptyActiveIndex();
                if (activeIdx < 0)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.ActiveSlotOccupied,
                        "All Active slots are already occupied. Use SwitchActiveWithBench instead."
                    );
                }
            }
            else if (activeIdx >= Rules.ActiveZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Active index {activeIdx} is out of range."
                );
            }
            else if (board.GetActiveCharacter(activeIdx) != null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotOccupied,
                    $"Active[{activeIdx}] is already occupied. Use SwitchActiveWithBench instead."
                );
            }

            if (benchIndex < 0 || benchIndex >= Rules.BenchZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Bench index {benchIndex} is out of range."
                );
            }

            var candidate = board.InternalBenchZones[benchIndex];
            if (candidate == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No character found in Bench[{benchIndex}]."
                );
            }

            board.SetCharacter(FieldSlot.Bench(benchIndex), null);
            board.SetCharacter(FieldSlot.Active(activeIdx), candidate);

            EmitEvent(
                new CharacterPromotedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    benchIndex,
                    activeIdx,
                    candidate.Card.InstanceId,
                    candidate.Card.Definition.Id
                )
            );

            RecalculateAllBoardModifiers();
            return ActionResult.Ok();
        }

        public ActionResult SwitchActiveWithBench(
            PlayerId player,
            int benchIndex,
            int activeIndex = 0
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            if (activeIndex < 0 || activeIndex >= Rules.ActiveZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Active index {activeIndex} is out of range."
                );
            }

            var previousActive = board.GetActiveCharacter(activeIndex);
            if (previousActive == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotEmpty,
                    $"Active[{activeIndex}] is empty. Use PromoteFromBench instead."
                );
            }

            if (benchIndex < 0 || benchIndex >= Rules.BenchZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Bench index {benchIndex} is out of range."
                );
            }

            var benchCharacter = board.InternalBenchZones[benchIndex];
            if (benchCharacter == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No character found in Bench[{benchIndex}]."
                );
            }

            if (board.SwitchesUsedThisTurn >= Rules.SwitchesPerTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.SwitchLimitReached,
                    "Active/Bench switch limit reached for this turn."
                );
            }

            board.SetCharacter(FieldSlot.Active(activeIndex), benchCharacter);
            board.SetCharacter(FieldSlot.Bench(benchIndex), previousActive);
            board.SwitchesUsedThisTurn++;

            EmitEvent(
                new ActiveSwitchedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    activeIndex,
                    benchIndex,
                    previousActive.Card.InstanceId,
                    benchCharacter.Card.InstanceId
                )
            );

            RecalculateAllBoardModifiers();
            return ActionResult.Ok();
        }

        public ActionResult ChangePosition(
            PlayerId player,
            FieldSlot slot,
            BattlePosition newPosition
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            if (!IsValidSlot(slot))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Slot {slot} is out of range."
                );
            }

            var board = GetBoard(player);
            var character = board.GetCharacter(slot);
            if (character == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No character found in slot {slot}."
                );
            }

            if (character.SummonedTurn == TurnNumber)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CannotChangePositionSameTurn,
                    "A character cannot change battle position on the turn it was summoned."
                );
            }

            if (character.HasChangedPositionThisTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.PositionAlreadyChanged,
                    "This character has already changed position this turn."
                );
            }

            if (newPosition == BattlePosition.FaceDownDefense || newPosition == character.Position)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPosition,
                    $"Cannot change position from {character.Position} to {newPosition}."
                );
            }

            var previousPosition = character.Position;
            character.Position = newPosition;
            character.HasChangedPositionThisTurn = true;

            EmitEvent(
                new PositionChangedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    slot,
                    character.Card.InstanceId,
                    previousPosition,
                    newPosition
                )
            );

            RecalculateAllBoardModifiers();
            return ActionResult.Ok();
        }

        public ActionResult TransformCharacter(PlayerId player, FieldSlot slot, string targetCardId)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            if (!IsValidSlot(slot))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Slot {slot} is out of range."
                );
            }

            var board = GetBoard(player);
            var character = board.GetCharacter(slot);
            if (character == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No character found in slot {slot}."
                );
            }

            if (character.Position == BattlePosition.FaceDownDefense)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CannotTransform,
                    "Only a face-up character can transform."
                );
            }

            if (character.HasTransformedThisTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.AlreadyTransformedThisTurn,
                    "This character has already transformed this turn."
                );
            }

            var options = character.Card.Definition.TransformOptionIds;
            var allowed = false;
            if (!string.IsNullOrWhiteSpace(targetCardId))
            {
                for (var i = 0; i < options.Count; i++)
                {
                    if (string.Equals(options[i], targetCardId, StringComparison.Ordinal))
                    {
                        allowed = true;
                        break;
                    }
                }
            }

            if (
                !allowed
                || !Catalog.TryGetCard(targetCardId, out var targetDef)
                || targetDef == null
                || !targetDef.IsUnit
            )
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidTransformTarget,
                    $"Card '{targetCardId}' is not a valid transformation form for '{character.Card.Definition.Name}'."
                );
            }

            var previousCardId = character.Card.Definition.Id;
            character.Card.TransformTo(targetDef);
            character.HasTransformedThisTurn = true;

            EmitEvent(
                new CharacterTransformedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    slot,
                    character.Card.InstanceId,
                    previousCardId,
                    targetDef.Id
                )
            );

            RecalculateAllBoardModifiers();

            if (targetDef.IsTransformForm)
            {
                ExecuteEffects(
                    player,
                    targetDef.Effects,
                    EffectTrigger.OnTransform,
                    slot,
                    null,
                    targetDef.UniverseId
                );
            }

            CheckLifePointVictory();
            return ActionResult.Ok();
        }

        public ActionResult ActivateFieldCard(PlayerId player, int handCardInstanceId)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            var handIndex = FindCardIndex(board.InternalHand, handCardInstanceId);
            if (handIndex < 0)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CardNotInHand,
                    $"Card instance {handCardInstanceId} is not in {player}'s hand."
                );
            }

            var card = board.InternalHand[handIndex];
            if (card.Definition.CardType != CardType.Field)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only Field cards can be placed in the Field zone."
                );
            }

            board.InternalHand.RemoveAt(handIndex);
            string? replacedId = null;
            if (board.FieldCard != null)
            {
                replacedId = board.FieldCard.Definition.Id;
                board.InternalGraveyard.Add(board.FieldCard);
            }

            board.FieldCard = card;
            EmitEvent(
                new FieldCardActivatedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    card.InstanceId,
                    card.Definition.Id,
                    replacedId
                )
            );

            ExecuteEffects(
                player,
                card.Definition.Effects,
                EffectTrigger.OnActivate,
                null,
                null,
                card.Definition.UniverseId
            );

            RecalculateAllBoardModifiers();
            CheckLifePointVictory();
            return ActionResult.Ok();
        }

        public ActionResult SetTrap(PlayerId player, int handCardInstanceId, int trapZoneIndex = -1)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            var handIndex = FindCardIndex(board.InternalHand, handCardInstanceId);
            if (handIndex < 0)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CardNotInHand,
                    $"Card instance {handCardInstanceId} is not in {player}'s hand."
                );
            }

            var card = board.InternalHand[handIndex];
            if (card.Definition.CardType != CardType.Trap)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only Trap cards can be set in Trap zones."
                );
            }

            var idx = trapZoneIndex;
            if (idx < 0)
            {
                idx = board.FindFirstEmptyTrapIndex();
                if (idx < 0)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.TrapZoneFull,
                        "All Trap zones are already occupied."
                    );
                }
            }
            else if (idx >= Rules.TrapZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Trap zone index {idx} is out of range."
                );
            }
            else if (board.InternalTrapZones[idx] != null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ZoneOccupied,
                    $"Trap zone {idx} is already occupied."
                );
            }

            board.InternalHand.RemoveAt(handIndex);
            board.InternalTrapZones[idx] = card;
            board.InternalTrapSetTurns[idx] = TurnNumber;

            EmitEvent(
                new TrapSetEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    idx,
                    card.InstanceId,
                    card.Definition.Id
                )
            );

            return ActionResult.Ok();
        }

        public ActionResult ActivateSpell(
            PlayerId player,
            int handCardInstanceId,
            FieldSlot? targetSlot = null
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            var opponentBoard = GetBoard(player.Opponent());
            var handIndex = FindCardIndex(board.InternalHand, handCardInstanceId);
            if (handIndex < 0)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CardNotInHand,
                    $"Card instance {handCardInstanceId} is not in {player}'s hand."
                );
            }

            var card = board.InternalHand[handIndex];
            if (card.Definition.CardType != CardType.Spell)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only spell cards can be activated."
                );
            }

            var requiresFriendlyTarget = false;
            var requiresOccupiedFriendly = false;
            var requiresEnemyTarget = false;
            for (var i = 0; i < card.Definition.Effects.Count; i++)
            {
                var effect = card.Definition.Effects[i];
                if (effect.Trigger != EffectTrigger.OnActivate)
                {
                    continue;
                }

                if (effect.RequiresFriendlyTarget)
                {
                    requiresFriendlyTarget = true;
                    if (
                        effect.Action == EffectActionType.BoostAttack
                        || effect.Action == EffectActionType.BoostDefense
                        || effect.Action == EffectActionType.ModifyGeneric
                        || effect.Action == EffectActionType.ModifyWeight
                    )
                    {
                        requiresOccupiedFriendly = true;
                    }
                }

                if (effect.RequiresEnemyTarget)
                {
                    requiresEnemyTarget = true;
                }
            }

            FieldSlot? friendlySlot = null;
            FieldSlot? enemySlot = null;

            if (requiresFriendlyTarget)
            {
                if (!targetSlot.HasValue)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        "This spell requires a friendly field slot target."
                    );
                }

                if (!IsValidSlot(targetSlot.Value))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Target slot {targetSlot.Value} is out of range."
                    );
                }

                if (requiresOccupiedFriendly && board.GetCharacter(targetSlot.Value) == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        $"Target slot {targetSlot.Value} does not contain a character."
                    );
                }

                friendlySlot = targetSlot.Value;
            }

            if (requiresEnemyTarget)
            {
                if (!targetSlot.HasValue)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        "This spell requires an opponent field slot target."
                    );
                }

                if (!IsValidSlot(targetSlot.Value))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Target slot {targetSlot.Value} is out of range."
                    );
                }

                if (opponentBoard.GetCharacter(targetSlot.Value) == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        $"Opponent slot {targetSlot.Value} does not contain a character."
                    );
                }

                enemySlot = targetSlot.Value;
            }

            board.InternalHand.RemoveAt(handIndex);
            EmitEvent(
                new SpellActivatedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    card.InstanceId,
                    card.Definition.Id,
                    targetSlot
                )
            );

            ExecuteEffects(
                player,
                card.Definition.Effects,
                EffectTrigger.OnActivate,
                friendlySlot,
                enemySlot,
                card.Definition.UniverseId
            );

            board.InternalGraveyard.Add(card);
            RecalculateAllBoardModifiers();
            CheckLifePointVictory();
            return ActionResult.Ok();
        }

        public ActionResult EnterBattlePhase(PlayerId player)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            if (TurnNumber == 1 && Rules.FirstPlayerSkipsBattle)
            {
                return ActionResult.Fail(
                    ActionErrorCode.BattleNotAllowedOnFirstTurn,
                    "Attacks are not allowed on the first turn of the duel."
                );
            }

            TransitionPhase(DuelPhase.Battle);
            return ActionResult.Ok();
        }

        public ActionResult DeclareAttack(
            PlayerId player,
            int attackerActiveIndex = -1,
            int? defenderActiveIndex = null
        )
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            if (player != ActivePlayer)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NotActivePlayer,
                    "It is not this player's turn."
                );
            }

            if (CurrentPhase != DuelPhase.Battle)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPhase,
                    "Attacks can only be declared during the Battle phase."
                );
            }

            if (TurnNumber == 1 && Rules.FirstPlayerSkipsBattle)
            {
                return ActionResult.Fail(
                    ActionErrorCode.BattleNotAllowedOnFirstTurn,
                    "Attacks are not allowed on the first turn of the duel."
                );
            }

            var attackerBoard = GetBoard(player);
            var resolvedAttackerIndex = attackerActiveIndex;
            if (resolvedAttackerIndex < 0)
            {
                resolvedAttackerIndex = FindLightestReadyActiveIndex(attackerBoard);
                if (resolvedAttackerIndex < 0)
                {
                    if (!attackerBoard.HasAnyActiveCharacters)
                    {
                        return ActionResult.Fail(
                            ActionErrorCode.ActiveSlotEmpty,
                            "You need an Active character to declare an attack."
                        );
                    }

                    return ActionResult.Fail(
                        ActionErrorCode.AlreadyAttacked,
                        "No Active face-up character can attack right now."
                    );
                }
            }
            else if (resolvedAttackerIndex >= Rules.ActiveZoneCount)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Active index {resolvedAttackerIndex} is out of range."
                );
            }

            var attackerSlot = FieldSlot.Active(resolvedAttackerIndex);
            var attacker = attackerBoard.GetCharacter(attackerSlot);
            if (attacker == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotEmpty,
                    $"No character found in {attackerSlot}."
                );
            }

            if (attacker.Position == BattlePosition.FaceDownDefense)
            {
                return ActionResult.Fail(
                    ActionErrorCode.FaceDownCannotAttack,
                    "A face-down character cannot declare an attack."
                );
            }

            if (attacker.HasAttackedThisTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.AlreadyAttacked,
                    "This Active character has already attacked this turn."
                );
            }

            var opponent = player.Opponent();
            var defenderBoard = GetBoard(opponent);
            var validTargets = defenderBoard.GetValidAttackTargetSlots();

            if (validTargets.Count == 0)
            {
                attacker.HasAttackedThisTurn = true;
                TryTriggerTraps(opponent, EffectTrigger.OnOpponentAttack, attackerSlot, null);

                attacker = attackerBoard.GetCharacter(attackerSlot);
                if (Status != DuelStatus.InProgress || attacker == null)
                {
                    return ActionResult.Ok();
                }

                var directWeight = attacker.CurrentWeight;
                EmitEvent(
                    new AttackDeclaredEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        attackerSlot,
                        attacker.Card.InstanceId,
                        true,
                        null,
                        null,
                        false,
                        directWeight,
                        null
                    )
                );

                var directDamage = attacker.CurrentAttack;
                if (directDamage > 0)
                {
                    ChangeLifePoints(opponent, -directDamage);
                }

                EmitEvent(
                    new BattleResolvedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        attackerSlot,
                        null,
                        true,
                        false,
                        false,
                        false,
                        0,
                        directDamage
                    )
                );

                CheckLifePointVictory();
                return ActionResult.Ok();
            }

            FieldSlot defenderSlot;
            if (defenderActiveIndex.HasValue)
            {
                if (
                    defenderActiveIndex.Value < 0
                    || defenderActiveIndex.Value >= Rules.ActiveZoneCount
                )
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Target active index {defenderActiveIndex.Value} is out of range."
                    );
                }

                defenderSlot = FieldSlot.Active(defenderActiveIndex.Value);
                if (!ContainsSlot(validTargets, defenderSlot))
                {
                    if (defenderBoard.GetCharacter(defenderSlot) != null)
                    {
                        return ActionResult.Fail(
                            ActionErrorCode.TargetBlockedByTank,
                            "You must defeat the opponent's Tank in front before attacking the Attacker behind it."
                        );
                    }

                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        $"Opponent slot {defenderSlot} is empty."
                    );
                }
            }
            else
            {
                defenderSlot = validTargets[0];
            }

            var defender = defenderBoard.GetCharacter(defenderSlot)!;
            if (defender.Position == BattlePosition.FaceDownDefense)
            {
                defender.Position = BattlePosition.FaceUpDefense;
                EmitEvent(
                    new PositionChangedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        opponent,
                        defenderSlot,
                        defender.Card.InstanceId,
                        BattlePosition.FaceDownDefense,
                        BattlePosition.FaceUpDefense
                    )
                );
                RecalculateAllBoardModifiers();
            }

            attacker.HasAttackedThisTurn = true;
            TryTriggerTraps(opponent, EffectTrigger.OnOpponentAttack, attackerSlot, defenderSlot);

            if (Status != DuelStatus.InProgress)
            {
                return ActionResult.Ok();
            }

            attacker = attackerBoard.GetCharacter(attackerSlot);
            defender = defenderBoard.GetCharacter(defenderSlot);
            if (attacker == null || defender == null)
            {
                return ActionResult.Ok();
            }

            var attackerWeight = attacker.CurrentWeight;
            var defenderWeight = defender.CurrentWeight;
            var defenderStruckFirst = defenderWeight < attackerWeight;

            EmitEvent(
                new AttackDeclaredEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    attackerSlot,
                    attacker.Card.InstanceId,
                    false,
                    defenderSlot,
                    defender.Card.InstanceId,
                    defenderStruckFirst,
                    attackerWeight,
                    defenderWeight
                )
            );

            var first = defenderStruckFirst ? defender : attacker;
            var second = defenderStruckFirst ? attacker : defender;

            var firstDestroyed = false;
            var secondDestroyed = false;
            var damageToFirstOwner = 0;
            var damageToSecondOwner = 0;

            // Strike 1: lighter (faster) unit attacks first!
            if (first.CurrentAttack > second.CurrentDefense)
            {
                secondDestroyed = true;
                if (second.IsAttacker)
                {
                    damageToSecondOwner = first.CurrentAttack - second.CurrentDefense;
                }
            }
            else if (second.CurrentAttack > first.CurrentDefense)
            {
                // Strike 2: surviving unit counter-strikes!
                firstDestroyed = true;
                if (first.IsAttacker)
                {
                    damageToFirstOwner = second.CurrentAttack - first.CurrentDefense;
                }
            }

            var attackerDestroyed = defenderStruckFirst ? secondDestroyed : firstDestroyed;
            var defenderDestroyed = defenderStruckFirst ? firstDestroyed : secondDestroyed;
            var damageToAttackerPlayer = defenderStruckFirst
                ? damageToSecondOwner
                : damageToFirstOwner;
            var damageToDefenderPlayer = defenderStruckFirst
                ? damageToFirstOwner
                : damageToSecondOwner;

            if (attackerDestroyed)
            {
                DestroyCharacter(player, attackerSlot);
            }

            if (defenderDestroyed)
            {
                DestroyCharacter(opponent, defenderSlot);
            }

            if (damageToAttackerPlayer > 0)
            {
                ChangeLifePoints(player, -damageToAttackerPlayer);
            }

            if (damageToDefenderPlayer > 0)
            {
                ChangeLifePoints(opponent, -damageToDefenderPlayer);
            }

            EmitEvent(
                new BattleResolvedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    attackerSlot,
                    defenderSlot,
                    false,
                    defenderStruckFirst,
                    attackerDestroyed,
                    defenderDestroyed,
                    damageToAttackerPlayer,
                    damageToDefenderPlayer
                )
            );

            RecalculateAllBoardModifiers();
            CheckLifePointVictory();
            return ActionResult.Ok();
        }

        public ActionResult AdvancePhase(PlayerId player)
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            if (player != ActivePlayer)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NotActivePlayer,
                    "It is not this player's turn."
                );
            }

            switch (CurrentPhase)
            {
                case DuelPhase.Draw:
                    return DrawCard(player);
                case DuelPhase.Main:
                    if (TurnNumber == 1 && Rules.FirstPlayerSkipsBattle)
                    {
                        TransitionPhase(DuelPhase.End);
                    }
                    else
                    {
                        TransitionPhase(DuelPhase.Battle);
                    }

                    break;
                case DuelPhase.Battle:
                    TransitionPhase(DuelPhase.End);
                    break;
                case DuelPhase.End:
                    BeginNextTurn();
                    break;
                default:
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidPhase,
                        $"Cannot advance from phase {CurrentPhase}."
                    );
            }

            return ActionResult.Ok();
        }

        public ActionResult EndTurn(PlayerId player)
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            if (player != ActivePlayer)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NotActivePlayer,
                    "It is not this player's turn."
                );
            }

            if (CurrentPhase == DuelPhase.Draw)
            {
                return ActionResult.Fail(
                    ActionErrorCode.MustDrawFirst,
                    "Devi prima pescare una carta nella Fase di Pesca."
                );
            }

            if (CurrentPhase != DuelPhase.End)
            {
                TransitionPhase(DuelPhase.End);
            }

            BeginNextTurn();
            return ActionResult.Ok();
        }

        public ActionResult Surrender(PlayerId player)
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            FinishDuel(player.Opponent(), WinReason.Surrender);
            return ActionResult.Ok();
        }

        private ActionResult ValidateTributes(
            PlayerBoard board,
            CardDefinition card,
            int requiredCost,
            IReadOnlyList<FieldSlot> tributes
        )
        {
            if (requiredCost == 0)
            {
                if (tributes.Count != 0)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTributeCount,
                        $"Card '{card.Name}' has cost 0 and does not accept sacrifices."
                    );
                }

                return ActionResult.Ok();
            }

            var seenSlots = new HashSet<FieldSlot>();
            var values = new List<int>(tributes.Count);
            var isActiveFlags = new List<bool>(tributes.Count);
            var totalValue = 0;
            var activeCount = 0;
            var benchValue = 0;

            for (var i = 0; i < tributes.Count; i++)
            {
                var tributeSlot = tributes[i];
                if (!IsValidSlot(tributeSlot))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Tribute slot {tributeSlot} is out of range."
                    );
                }

                if (!seenSlots.Add(tributeSlot))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.DuplicateTributeTarget,
                        $"Tribute slot {tributeSlot} was specified more than once."
                    );
                }

                var unit = board.GetCharacter(tributeSlot);
                if (unit == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTributeTarget,
                        $"Tribute slot {tributeSlot} does not contain a character."
                    );
                }

                var val = unit.EffectiveTributeValue;
                values.Add(val);
                isActiveFlags.Add(tributeSlot.IsActive);
                totalValue += val;
                if (tributeSlot.IsActive)
                {
                    activeCount++;
                }
                else
                {
                    benchValue += val;
                }
            }

            if (requiredCost == 4 && (activeCount < Rules.ActiveZoneCount || benchValue < 2))
            {
                return ActionResult.Fail(
                    ActionErrorCode.CostFourRequiresBothActivesAndTwoBench,
                    $"Card '{card.Name}' (Cost 4) requires sacrificing BOTH Active cards and at least 2 Bench cards (total Bench value >= 2)."
                );
            }

            if (totalValue < requiredCost)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidTributeCount,
                    $"Card '{card.Name}' requires {requiredCost} sacrifice value, but only {totalValue} was provided."
                );
            }

            for (var i = 0; i < tributes.Count; i++)
            {
                var valWithout = totalValue - values[i];
                var activeWithout = activeCount - (isActiveFlags[i] ? 1 : 0);
                var benchWithout = benchValue - (isActiveFlags[i] ? 0 : values[i]);

                var satisfiesWithout = valWithout >= requiredCost;
                if (satisfiesWithout && requiredCost == 4)
                {
                    satisfiesWithout = activeWithout >= Rules.ActiveZoneCount && benchWithout >= 2;
                }

                if (satisfiesWithout)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.ExcessTributesProvided,
                        $"Too many sacrifices provided for '{card.Name}'."
                    );
                }
            }

            return ActionResult.Ok();
        }

        private ActionResult ValidateActiveMainPhase(PlayerId player)
        {
            if (Status == DuelStatus.Finished)
            {
                return ActionResult.Fail(
                    ActionErrorCode.DuelAlreadyFinished,
                    "The duel has already finished."
                );
            }

            if (player != ActivePlayer)
            {
                return ActionResult.Fail(
                    ActionErrorCode.NotActivePlayer,
                    "It is not this player's turn."
                );
            }

            if (CurrentPhase == DuelPhase.Draw)
            {
                return ActionResult.Fail(
                    ActionErrorCode.MustDrawFirst,
                    "Devi prima pescare una carta nella Fase di Pesca."
                );
            }

            if (CurrentPhase != DuelPhase.Main)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPhase,
                    "This action can only be performed during the Main phase."
                );
            }

            return ActionResult.Ok();
        }

        private void BeginNextTurn()
        {
            ActivePlayer = ActivePlayer.Opponent();
            TurnNumber++;
            GetBoard(ActivePlayer).ResetTurnFlags();

            EmitEvent(new TurnStartedEvent(NextSequence(), TurnNumber, CurrentPhase, ActivePlayer));

            TransitionPhase(DuelPhase.Draw);
        }

        private void TransitionPhase(DuelPhase newPhase)
        {
            var previousPhase = CurrentPhase;
            CurrentPhase = newPhase;
            EmitEvent(new PhaseChangedEvent(NextSequence(), TurnNumber, previousPhase, newPhase));
        }

        private void DrawCards(PlayerId player, int count)
        {
            var board = GetBoard(player);
            for (var i = 0; i < count; i++)
            {
                if (Status == DuelStatus.Finished)
                {
                    return;
                }

                if (board.InternalDeck.Count == 0)
                {
                    FinishDuel(player.Opponent(), WinReason.DeckOut);
                    return;
                }

                var topIndex = board.InternalDeck.Count - 1;
                var card = board.InternalDeck[topIndex];
                board.InternalDeck.RemoveAt(topIndex);
                board.InternalHand.Add(card);

                EmitEvent(
                    new CardDrawnEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        card.InstanceId,
                        card.Definition.Id
                    )
                );
            }
        }

        private void TryTriggerTraps(
            PlayerId trapOwner,
            EffectTrigger trigger,
            FieldSlot? enemySlot,
            FieldSlot? friendlySlot
        )
        {
            if (Status != DuelStatus.InProgress)
            {
                return;
            }

            var board = GetBoard(trapOwner);
            var enemyBoard = GetBoard(trapOwner.Opponent());

            for (var i = 0; i < board.InternalTrapZones.Length; i++)
            {
                if (!board.IsTrapArmed(i, TurnNumber))
                {
                    continue;
                }

                var trap = board.InternalTrapZones[i]!;
                var matchesTrigger = false;
                var targetsValid = true;
                for (var e = 0; e < trap.Definition.Effects.Count; e++)
                {
                    var eff = trap.Definition.Effects[e];
                    if (eff.Trigger != trigger)
                    {
                        continue;
                    }

                    matchesTrigger = true;
                    if (
                        eff.RequiresFriendlyTarget
                        && (
                            !friendlySlot.HasValue || board.GetCharacter(friendlySlot.Value) == null
                        )
                    )
                    {
                        targetsValid = false;
                        break;
                    }

                    if (
                        eff.RequiresEnemyTarget
                        && (!enemySlot.HasValue || enemyBoard.GetCharacter(enemySlot.Value) == null)
                    )
                    {
                        targetsValid = false;
                        break;
                    }
                }

                if (!matchesTrigger || !targetsValid)
                {
                    continue;
                }

                board.InternalTrapZones[i] = null;
                board.InternalTrapSetTurns[i] = 0;

                EmitEvent(
                    new TrapTriggeredEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        trapOwner,
                        i,
                        trap.InstanceId,
                        trap.Definition.Id,
                        friendlySlot ?? enemySlot
                    )
                );

                ExecuteEffects(
                    trapOwner,
                    trap.Definition.Effects,
                    trigger,
                    friendlySlot,
                    enemySlot,
                    trap.Definition.UniverseId
                );

                board.InternalGraveyard.Add(trap);
                RecalculateAllBoardModifiers();
                CheckLifePointVictory();
                return;
            }
        }

        private void ExecuteEffects(
            PlayerId owner,
            IReadOnlyList<CardEffectDefinition> effects,
            EffectTrigger trigger,
            FieldSlot? targetFriendlySlot,
            FieldSlot? targetEnemySlot,
            string? sourceUniverseId
        )
        {
            var friendlyBoard = GetBoard(owner);
            var enemyBoard = GetBoard(owner.Opponent());

            for (var i = 0; i < effects.Count; i++)
            {
                if (Status == DuelStatus.Finished)
                {
                    return;
                }

                var effect = effects[i];
                if (effect.Trigger != trigger)
                {
                    continue;
                }

                switch (effect.Action)
                {
                    case EffectActionType.DrawCards:
                        DrawCards(owner, effect.Amount);
                        break;
                    case EffectActionType.DealDamage:
                        ChangeLifePoints(owner.Opponent(), -effect.Amount);
                        CheckLifePointVictory();
                        break;
                    case EffectActionType.HealLifePoints:
                        ChangeLifePoints(owner, effect.Amount);
                        break;
                    case EffectActionType.BoostAttack:
                        if (targetFriendlySlot.HasValue)
                        {
                            ApplyModifier(
                                owner,
                                friendlyBoard,
                                targetFriendlySlot.Value,
                                atkDelta: effect.Amount,
                                defDelta: 0,
                                genDelta: 0,
                                weightDelta: 0
                            );
                        }

                        break;
                    case EffectActionType.BoostDefense:
                        if (targetFriendlySlot.HasValue)
                        {
                            ApplyModifier(
                                owner,
                                friendlyBoard,
                                targetFriendlySlot.Value,
                                atkDelta: 0,
                                defDelta: effect.Amount,
                                genDelta: 0,
                                weightDelta: 0
                            );
                        }

                        break;
                    case EffectActionType.ModifyGeneric:
                        if (targetFriendlySlot.HasValue)
                        {
                            ApplyModifier(
                                owner,
                                friendlyBoard,
                                targetFriendlySlot.Value,
                                atkDelta: 0,
                                defDelta: 0,
                                genDelta: effect.Amount,
                                weightDelta: 0
                            );
                        }

                        break;
                    case EffectActionType.ModifyWeight:
                        if (targetFriendlySlot.HasValue)
                        {
                            ApplyModifier(
                                owner,
                                friendlyBoard,
                                targetFriendlySlot.Value,
                                atkDelta: 0,
                                defDelta: 0,
                                genDelta: 0,
                                weightDelta: effect.Amount
                            );
                        }

                        break;
                    case EffectActionType.ModifyOpponentAttack:
                        if (targetEnemySlot.HasValue)
                        {
                            ApplyModifier(
                                owner.Opponent(),
                                enemyBoard,
                                targetEnemySlot.Value,
                                atkDelta: effect.Amount,
                                defDelta: 0,
                                genDelta: 0,
                                weightDelta: 0
                            );
                        }

                        break;
                    case EffectActionType.ModifyOpponentDefense:
                        if (targetEnemySlot.HasValue)
                        {
                            ApplyModifier(
                                owner.Opponent(),
                                enemyBoard,
                                targetEnemySlot.Value,
                                atkDelta: 0,
                                defDelta: effect.Amount,
                                genDelta: 0,
                                weightDelta: 0
                            );
                        }

                        break;
                    case EffectActionType.ModifyOpponentWeight:
                        if (targetEnemySlot.HasValue)
                        {
                            ApplyModifier(
                                owner.Opponent(),
                                enemyBoard,
                                targetEnemySlot.Value,
                                atkDelta: 0,
                                defDelta: 0,
                                genDelta: 0,
                                weightDelta: effect.Amount
                            );
                        }

                        break;
                    case EffectActionType.TerraformSlot:
                        if (targetFriendlySlot.HasValue)
                        {
                            var newUniverse = !string.IsNullOrWhiteSpace(effect.TargetUniverseId)
                                ? effect.TargetUniverseId
                                : sourceUniverseId;
                            SetSlotTerrain(owner, targetFriendlySlot.Value, newUniverse);
                            RecalculateAllBoardModifiers();
                        }

                        break;
                }
            }
        }

        private void ApplyModifier(
            PlayerId targetOwner,
            PlayerBoard targetBoard,
            FieldSlot slot,
            int atkDelta,
            int defDelta,
            int genDelta,
            int weightDelta
        )
        {
            var target = targetBoard.GetCharacter(slot);
            if (target == null)
            {
                return;
            }

            target.ExplicitAttackModifier += atkDelta;
            target.ExplicitDefenseModifier += defDelta;
            target.ExplicitGenericModifier += genDelta;
            target.ExplicitWeightModifier += weightDelta;

            EmitEvent(
                new StatsModifiedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    targetOwner,
                    slot,
                    target.Card.InstanceId,
                    atkDelta,
                    defDelta,
                    genDelta,
                    weightDelta,
                    target.CurrentAttack,
                    target.CurrentDefense,
                    target.CurrentWeight
                )
            );
        }

        private void SetSlotTerrain(PlayerId player, FieldSlot slot, string? newUniverseId)
        {
            var board = GetBoard(player);
            var previousUniverseId = board.GetTerrain(slot);
            if (string.Equals(previousUniverseId, newUniverseId, StringComparison.Ordinal))
            {
                return;
            }

            board.SetTerrain(slot, newUniverseId);
            EmitEvent(
                new TileTerrainChangedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    slot,
                    previousUniverseId,
                    newUniverseId
                )
            );
        }

        private void RecalculateAllBoardModifiers()
        {
            ClearFieldModifiers(_boards[0]);
            ClearFieldModifiers(_boards[1]);

            ApplyFieldCardPassives(PlayerId.PlayerOne);
            ApplyFieldCardPassives(PlayerId.PlayerTwo);

            RecalculateTerrainCombos(PlayerId.PlayerOne);
            RecalculateTerrainCombos(PlayerId.PlayerTwo);
        }

        private static void ClearFieldModifiers(PlayerBoard board)
        {
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (unit != null)
                {
                    unit.FieldGenericBonus = 0;
                    unit.FieldAttackBonus = 0;
                    unit.FieldDefenseBonus = 0;
                    unit.FieldWeightModifier = 0;
                }
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var unit = board.BenchZones[b];
                if (unit != null)
                {
                    unit.FieldGenericBonus = 0;
                    unit.FieldAttackBonus = 0;
                    unit.FieldDefenseBonus = 0;
                    unit.FieldWeightModifier = 0;
                }
            }
        }

        private void ApplyFieldCardPassives(PlayerId owner)
        {
            var ownerBoard = GetBoard(owner);
            var fieldCard = ownerBoard.FieldCard;
            if (fieldCard == null)
            {
                return;
            }

            var opponentBoard = GetBoard(owner.Opponent());
            var effects = fieldCard.Definition.Effects;
            for (var i = 0; i < effects.Count; i++)
            {
                var eff = effects[i];
                if (eff.Trigger != EffectTrigger.PassiveField)
                {
                    continue;
                }

                var isEnemyEffect =
                    eff.Action == EffectActionType.ModifyOpponentAttack
                    || eff.Action == EffectActionType.ModifyOpponentDefense
                    || eff.Action == EffectActionType.ModifyOpponentWeight;

                var targetBoard = isEnemyEffect ? opponentBoard : ownerBoard;
                ApplyPassiveToBoard(targetBoard, eff);
            }
        }

        private static void ApplyPassiveToBoard(PlayerBoard board, CardEffectDefinition eff)
        {
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                ApplyPassiveToUnit(board.ActiveZones[a], eff);
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                ApplyPassiveToUnit(board.BenchZones[b], eff);
            }
        }

        private static void ApplyPassiveToUnit(FieldCharacter? unit, CardEffectDefinition eff)
        {
            if (unit == null)
            {
                return;
            }

            if (
                !string.IsNullOrEmpty(eff.TargetUniverseId)
                && !string.Equals(
                    unit.Card.Definition.UniverseId,
                    eff.TargetUniverseId,
                    StringComparison.Ordinal
                )
            )
            {
                return;
            }

            if (
                !string.IsNullOrEmpty(eff.TargetRace)
                && !string.Equals(
                    unit.Card.Definition.Race,
                    eff.TargetRace,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return;
            }

            switch (eff.Action)
            {
                case EffectActionType.BoostAttack:
                case EffectActionType.ModifyOpponentAttack:
                    unit.FieldAttackBonus += eff.Amount;
                    break;
                case EffectActionType.BoostDefense:
                case EffectActionType.ModifyOpponentDefense:
                    unit.FieldDefenseBonus += eff.Amount;
                    break;
                case EffectActionType.ModifyGeneric:
                    unit.FieldGenericBonus += eff.Amount;
                    break;
                case EffectActionType.ModifyWeight:
                case EffectActionType.ModifyOpponentWeight:
                    unit.FieldWeightModifier += eff.Amount;
                    break;
            }
        }

        private void RecalculateTerrainCombos(PlayerId player)
        {
            var board = GetBoard(player);
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                RecalculateSlotCombo(player, board, FieldSlot.Active(a));
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                RecalculateSlotCombo(player, board, FieldSlot.Bench(b));
            }
        }

        private void RecalculateSlotCombo(PlayerId player, PlayerBoard board, FieldSlot slot)
        {
            var character = board.GetCharacter(slot);
            if (character == null)
            {
                return;
            }

            var slotTerrain = board.GetTerrain(slot);
            var hasAffinity =
                !string.IsNullOrEmpty(slotTerrain)
                && string.Equals(
                    slotTerrain,
                    character.Card.Definition.UniverseId,
                    StringComparison.Ordinal
                );

            var genBonus = 0;
            var atkBonus = 0;
            var defBonus = 0;
            var weightMod = 0;
            var hasResonance = false;

            if (
                hasAffinity
                && Catalog.TryGetUniverse(slotTerrain!, out var universe)
                && universe != null
            )
            {
                genBonus = universe.TerrainGenericBonus;
                atkBonus = universe.TerrainAttackBonus;
                defBonus = universe.TerrainDefenseBonus;
                weightMod = universe.TerrainWeightModifier;

                if (slot.IsActive)
                {
                    for (var b = 0; b < board.BenchTerrains.Count; b++)
                    {
                        if (
                            string.Equals(
                                board.BenchTerrains[b],
                                slotTerrain,
                                StringComparison.Ordinal
                            )
                        )
                        {
                            hasResonance = true;
                            genBonus += Rules.TerrainResonanceGenericBonus;
                            break;
                        }
                    }
                }
            }

            if (
                character.TerrainGenericBonus != genBonus
                || character.TerrainAttackBonus != atkBonus
                || character.TerrainDefenseBonus != defBonus
                || character.TerrainWeightModifier != weightMod
                || character.HasTerrainAffinity != hasAffinity
                || character.HasTerrainResonance != hasResonance
            )
            {
                character.TerrainGenericBonus = genBonus;
                character.TerrainAttackBonus = atkBonus;
                character.TerrainDefenseBonus = defBonus;
                character.TerrainWeightModifier = weightMod;
                character.HasTerrainAffinity = hasAffinity;
                character.HasTerrainResonance = hasResonance;

                EmitEvent(
                    new TerrainComboUpdatedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        slot,
                        character.Card.InstanceId,
                        genBonus,
                        atkBonus,
                        defBonus,
                        weightMod,
                        hasAffinity,
                        hasResonance
                    )
                );
            }
        }

        private void DestroyCharacter(PlayerId player, FieldSlot slot)
        {
            var board = GetBoard(player);
            var character = board.GetCharacter(slot);
            if (character == null)
            {
                return;
            }

            board.SetCharacter(slot, null);
            var destroyedCardId = character.Card.Definition.Id;
            character.Card.RevertToBase();
            board.InternalGraveyard.Add(character.Card);
            EmitEvent(
                new CardDestroyedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    slot,
                    character.Card.InstanceId,
                    destroyedCardId
                )
            );
        }

        private void ChangeLifePoints(PlayerId player, int delta)
        {
            var board = GetBoard(player);
            var previous = board.LifePoints;
            var updated = Math.Max(0, previous + delta);
            board.LifePoints = updated;
            EmitEvent(
                new LifePointsChangedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    previous,
                    updated
                )
            );
        }

        private void CheckLifePointVictory()
        {
            if (Status == DuelStatus.Finished)
            {
                return;
            }

            if (_boards[(int)PlayerId.PlayerOne].LifePoints <= 0)
            {
                FinishDuel(PlayerId.PlayerTwo, WinReason.LifePointsDepleted);
            }
            else if (_boards[(int)PlayerId.PlayerTwo].LifePoints <= 0)
            {
                FinishDuel(PlayerId.PlayerOne, WinReason.LifePointsDepleted);
            }
        }

        private void FinishDuel(PlayerId winner, WinReason reason)
        {
            Status = DuelStatus.Finished;
            Winner = winner;
            WinReason = reason;
            EmitEvent(new DuelEndedEvent(NextSequence(), TurnNumber, CurrentPhase, winner, reason));
        }

        private bool IsValidSlot(FieldSlot slot)
        {
            if (slot.IsActive)
            {
                return slot.Index >= 0 && slot.Index < Rules.ActiveZoneCount;
            }

            return slot.Index >= 0 && slot.Index < Rules.BenchZoneCount;
        }

        private static int FindLightestReadyActiveIndex(PlayerBoard board)
        {
            var bestIndex = -1;
            var bestWeight = int.MaxValue;
            for (var i = 0; i < board.ActiveZones.Count; i++)
            {
                var unit = board.ActiveZones[i];
                if (
                    unit != null
                    && unit.Position != BattlePosition.FaceDownDefense
                    && !unit.HasAttackedThisTurn
                    && unit.CurrentWeight < bestWeight
                )
                {
                    bestWeight = unit.CurrentWeight;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static bool ContainsSlot(IReadOnlyList<FieldSlot> slots, FieldSlot target)
        {
            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i] == target)
                {
                    return true;
                }
            }

            return false;
        }

        private int NextSequence()
        {
            return _nextEventSequence++;
        }

        private void EmitEvent(DuelEvent duelEvent)
        {
            _eventLog.Add(duelEvent);
            OnEvent?.Invoke(duelEvent);
        }

        private static void ValidateDeckSize(PlayerSetup setup, DuelRules rules)
        {
            if (!rules.EnforceDeckSize)
            {
                return;
            }

            var count = setup.DeckCardIds.Count;
            if (count < rules.MinDeckSize || count > rules.MaxDeckSize)
            {
                throw new ArgumentException(
                    $"Player '{setup.Name}' deck must contain between {rules.MinDeckSize} and {rules.MaxDeckSize} cards (found {count})."
                );
            }
        }

        private static PlayerBoard BuildBoard(
            CardCatalog catalog,
            DuelRules rules,
            PlayerId playerId,
            PlayerSetup setup,
            ref int nextInstanceId
        )
        {
            var board = new PlayerBoard(
                playerId,
                setup.Name,
                rules.StartingLifePoints,
                rules.ActiveZoneCount,
                rules.BenchZoneCount,
                rules.TrapZoneCount
            );

            for (var i = 0; i < setup.DeckCardIds.Count; i++)
            {
                var cardId = setup.DeckCardIds[i];
                var definition = catalog.GetCard(cardId);
                if (definition.IsTransformForm)
                {
                    throw new InvalidOperationException(
                        $"Card '{cardId}' is a transformation form and cannot be placed in a main deck."
                    );
                }

                board.InternalDeck.Add(new CardInstance(nextInstanceId++, definition, playerId));
            }

            return board;
        }

        private static int FindCardIndex(IReadOnlyList<CardInstance> cards, int instanceId)
        {
            for (var i = 0; i < cards.Count; i++)
            {
                if (cards[i].InstanceId == instanceId)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
