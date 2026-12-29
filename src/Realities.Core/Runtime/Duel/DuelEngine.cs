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
            BattlePosition position = BattlePosition.FaceUpAttack,
            IReadOnlyList<FieldSlot>? tributeSlots = null
        )
        {
            return SummonCharacter(
                player,
                handCardInstanceId,
                FieldSlot.Active,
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
            if (card.Definition.CardType != CardType.Character)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only character cards can be summoned."
                );
            }

            if (
                position != BattlePosition.FaceUpAttack
                && position != BattlePosition.FaceDownDefense
            )
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPosition,
                    "Summon position must be FaceUpAttack or FaceDownDefense."
                );
            }

            if (!IsValidSlot(targetSlot))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Target slot {targetSlot} is out of range."
                );
            }

            var requiredTributes = Rules.GetRequiredTributes(card.Definition);
            var tributes = tributeSlots ?? Array.Empty<FieldSlot>();
            if (tributes.Count != requiredTributes)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidTributeCount,
                    $"Card '{card.Definition.Name}' requires {requiredTributes} tribute(s), but {tributes.Count} were provided."
                );
            }

            var seenSlots = new HashSet<FieldSlot>();
            var targetWillBeFreed = false;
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

                if (board.GetCharacter(tributeSlot) == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTributeTarget,
                        $"Tribute slot {tributeSlot} does not contain a character."
                    );
                }

                if (tributeSlot == targetSlot)
                {
                    targetWillBeFreed = true;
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

            RecalculateTerrainCombos(player);

            if (position == BattlePosition.FaceUpAttack)
            {
                ExecuteEffects(
                    player,
                    card.Definition.Effects,
                    EffectTrigger.OnSummon,
                    targetSlot,
                    card.Definition.UniverseId
                );

                if (Status == DuelStatus.InProgress && tributes.Count > 0)
                {
                    ExecuteEffects(
                        player,
                        card.Definition.Effects,
                        EffectTrigger.OnTributeSummon,
                        targetSlot,
                        card.Definition.UniverseId
                    );
                }
            }

            return ActionResult.Ok();
        }

        public ActionResult PromoteFromBench(PlayerId player, int benchIndex)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            if (board.ActiveCharacter != null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotOccupied,
                    "The Active slot is already occupied. Use SwitchActiveWithBench instead."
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

            board.InternalBenchZones[benchIndex] = null;
            board.ActiveCharacter = candidate;

            EmitEvent(
                new CharacterPromotedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    benchIndex,
                    candidate.Card.InstanceId,
                    candidate.Card.Definition.Id
                )
            );

            RecalculateTerrainCombos(player);
            return ActionResult.Ok();
        }

        public ActionResult SwitchActiveWithBench(PlayerId player, int benchIndex)
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            var board = GetBoard(player);
            if (board.ActiveCharacter == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotEmpty,
                    "The Active slot is empty. Use PromoteFromBench instead."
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

            var previousActive = board.ActiveCharacter;
            board.ActiveCharacter = benchCharacter;
            board.InternalBenchZones[benchIndex] = previousActive;
            board.SwitchesUsedThisTurn++;

            EmitEvent(
                new ActiveSwitchedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    benchIndex,
                    previousActive.Card.InstanceId,
                    benchCharacter.Card.InstanceId
                )
            );

            RecalculateTerrainCombos(player);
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

            if (character.Position != BattlePosition.FaceUpAttack)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CannotTransform,
                    "Only a face-up character in Attack position can transform."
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
                || targetDef.CardType != CardType.Character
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

            RecalculateTerrainCombos(player);

            if (targetDef.IsTransformForm)
            {
                ExecuteEffects(
                    player,
                    targetDef.Effects,
                    EffectTrigger.OnTransform,
                    slot,
                    targetDef.UniverseId
                );
            }

            CheckLifePointVictory();
            return ActionResult.Ok();
        }

        public ActionResult ActivateSpell(
            PlayerId player,
            int handCardInstanceId,
            FieldSlot? targetFriendlySlot = null
        )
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
            if (card.Definition.CardType != CardType.Spell)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidCardType,
                    "Only spell cards can be activated."
                );
            }

            var requiresFriendlyTarget = false;
            var requiresOccupiedCharacter = false;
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
                }

                if (effect.Action == EffectActionType.BoostAttack)
                {
                    requiresOccupiedCharacter = true;
                }
            }

            if (requiresFriendlyTarget)
            {
                if (!targetFriendlySlot.HasValue)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        "This spell requires a friendly field slot target."
                    );
                }

                if (!IsValidSlot(targetFriendlySlot.Value))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Target slot {targetFriendlySlot.Value} is out of range."
                    );
                }

                if (
                    requiresOccupiedCharacter
                    && board.GetCharacter(targetFriendlySlot.Value) == null
                )
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        $"Target slot {targetFriendlySlot.Value} does not contain a character."
                    );
                }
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
                    targetFriendlySlot
                )
            );

            ExecuteEffects(
                player,
                card.Definition.Effects,
                EffectTrigger.OnActivate,
                targetFriendlySlot,
                card.Definition.UniverseId
            );

            board.InternalGraveyard.Add(card);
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

        public ActionResult DeclareAttack(PlayerId player)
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
            var attacker = attackerBoard.ActiveCharacter;
            if (attacker == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ActiveSlotEmpty,
                    "You need an Active character to declare an attack."
                );
            }

            if (attacker.Position != BattlePosition.FaceUpAttack)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CannotAttackInDefense,
                    "Only an Active character in FaceUpAttack position can attack."
                );
            }

            if (attacker.HasAttackedThisTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.AlreadyAttacked,
                    "Your Active character has already attacked this turn."
                );
            }

            var opponent = player.Opponent();
            var defenderBoard = GetBoard(opponent);
            var defender = defenderBoard.ActiveCharacter;

            if (defender == null)
            {
                attacker.HasAttackedThisTurn = true;
                EmitEvent(
                    new AttackDeclaredEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        attacker.Card.InstanceId,
                        true,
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
                        true,
                        false,
                        false,
                        0,
                        directDamage
                    )
                );

                CheckLifePointVictory();
                return ActionResult.Ok();
            }

            attacker.HasAttackedThisTurn = true;
            EmitEvent(
                new AttackDeclaredEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    attacker.Card.InstanceId,
                    false,
                    defender.Card.InstanceId
                )
            );

            if (defender.Position == BattlePosition.FaceDownDefense)
            {
                defender.Position = BattlePosition.FaceUpDefense;
                EmitEvent(
                    new PositionChangedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        opponent,
                        FieldSlot.Active,
                        defender.Card.InstanceId,
                        BattlePosition.FaceDownDefense,
                        BattlePosition.FaceUpDefense
                    )
                );
            }

            var attackerDestroyed = false;
            var defenderDestroyed = false;
            var damageToAttackerPlayer = 0;
            var damageToDefenderPlayer = 0;
            var attackerAtk = attacker.CurrentAttack;

            if (defender.Position == BattlePosition.FaceUpAttack)
            {
                var defenderAtk = defender.CurrentAttack;
                if (attackerAtk > defenderAtk)
                {
                    defenderDestroyed = true;
                    damageToDefenderPlayer = attackerAtk - defenderAtk;
                }
                else if (attackerAtk < defenderAtk)
                {
                    attackerDestroyed = true;
                    damageToAttackerPlayer = defenderAtk - attackerAtk;
                }
                else if (attackerAtk > 0)
                {
                    attackerDestroyed = true;
                    defenderDestroyed = true;
                }
            }
            else
            {
                var defenderDef = defender.CurrentDefense;
                if (attackerAtk > defenderDef)
                {
                    defenderDestroyed = true;
                }
                else if (attackerAtk < defenderDef)
                {
                    damageToAttackerPlayer = defenderDef - attackerAtk;
                }
            }

            if (attackerDestroyed)
            {
                DestroyCharacter(player, FieldSlot.Active);
            }

            if (defenderDestroyed)
            {
                DestroyCharacter(opponent, FieldSlot.Active);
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
                    false,
                    attackerDestroyed,
                    defenderDestroyed,
                    damageToAttackerPlayer,
                    damageToDefenderPlayer
                )
            );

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

        private void ExecuteEffects(
            PlayerId owner,
            IReadOnlyList<CardEffectDefinition> effects,
            EffectTrigger trigger,
            FieldSlot? targetFriendlySlot,
            string? sourceUniverseId
        )
        {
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
                            var board = GetBoard(owner);
                            var target = board.GetCharacter(targetFriendlySlot.Value);
                            if (target != null)
                            {
                                target.AttackModifier += effect.Amount;
                                EmitEvent(
                                    new StatsModifiedEvent(
                                        NextSequence(),
                                        TurnNumber,
                                        CurrentPhase,
                                        owner,
                                        targetFriendlySlot.Value,
                                        target.Card.InstanceId,
                                        effect.Amount,
                                        0,
                                        target.CurrentAttack,
                                        target.CurrentDefense
                                    )
                                );
                            }
                        }

                        break;
                    case EffectActionType.TerraformSlot:
                        if (targetFriendlySlot.HasValue)
                        {
                            var newUniverse = !string.IsNullOrWhiteSpace(effect.TargetUniverseId)
                                ? effect.TargetUniverseId
                                : sourceUniverseId;
                            SetSlotTerrain(owner, targetFriendlySlot.Value, newUniverse);
                            RecalculateTerrainCombos(owner);
                        }

                        break;
                }
            }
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

        private void RecalculateTerrainCombos(PlayerId player)
        {
            var board = GetBoard(player);
            RecalculateSlotCombo(player, board, FieldSlot.Active);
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

            var atkBonus = 0;
            var defBonus = 0;
            var hasResonance = false;

            if (
                hasAffinity
                && Catalog.TryGetUniverse(slotTerrain!, out var universe)
                && universe != null
            )
            {
                atkBonus = universe.TerrainAttackBonus;
                defBonus = universe.TerrainDefenseBonus;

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
                            atkBonus += Rules.TerrainResonanceAttackBonus;
                            break;
                        }
                    }
                }
            }

            if (
                character.TerrainAttackBonus != atkBonus
                || character.TerrainDefenseBonus != defBonus
                || character.HasTerrainAffinity != hasAffinity
                || character.HasTerrainResonance != hasResonance
            )
            {
                character.TerrainAttackBonus = atkBonus;
                character.TerrainDefenseBonus = defBonus;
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
                        atkBonus,
                        defBonus,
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
            return slot.IsActive
                || (slot.BenchIndex >= 0 && slot.BenchIndex < Rules.BenchZoneCount);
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
                rules.BenchZoneCount,
                rules.SupportZoneCount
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
