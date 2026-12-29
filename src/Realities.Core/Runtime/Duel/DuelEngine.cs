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

        private DuelEngine(DuelRules rules, PlayerBoard playerOneBoard, PlayerBoard playerTwoBoard)
        {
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

            var engine = new DuelEngine(rules, boardOne, boardTwo);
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

            engine.DrawStartingHand(PlayerId.PlayerOne);
            if (engine.Status == DuelStatus.InProgress)
            {
                engine.DrawStartingHand(PlayerId.PlayerTwo);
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

                if (!engine.Rules.FirstPlayerSkipsDraw)
                {
                    engine.DrawCards(engine.ActivePlayer, 1);
                }
            }

            if (engine.Status == DuelStatus.InProgress)
            {
                engine.TransitionPhase(DuelPhase.Standby);
                engine.TransitionPhase(DuelPhase.Main1);
            }

            return engine;
        }

        public PlayerBoard GetBoard(PlayerId player)
        {
            return _boards[(int)player];
        }

        public ActionResult NormalSummon(
            PlayerId player,
            int handCardInstanceId,
            int targetZoneIndex,
            BattlePosition position = BattlePosition.FaceUpAttack,
            IReadOnlyList<int>? tributeZoneIndices = null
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
                    "Only character cards can be normal summoned."
                );
            }

            if (
                position != BattlePosition.FaceUpAttack
                && position != BattlePosition.FaceDownDefense
            )
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPosition,
                    "Normal summon position must be FaceUpAttack or FaceDownDefense."
                );
            }

            if (!IsValidCharacterZone(targetZoneIndex))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Target zone index {targetZoneIndex} is out of range."
                );
            }

            var requiredTributes = Rules.GetRequiredTributes(card.Definition);
            var tributes = tributeZoneIndices ?? Array.Empty<int>();
            if (tributes.Count != requiredTributes)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidTributeCount,
                    $"Card '{card.Definition.Name}' requires {requiredTributes} tribute(s), but {tributes.Count} were provided."
                );
            }

            var seenZones = new HashSet<int>();
            var targetWillBeFreed = false;
            for (var i = 0; i < tributes.Count; i++)
            {
                var tributeZone = tributes[i];
                if (!IsValidCharacterZone(tributeZone))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Tribute zone index {tributeZone} is out of range."
                    );
                }

                if (!seenZones.Add(tributeZone))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.DuplicateTributeTarget,
                        $"Tribute zone index {tributeZone} was specified more than once."
                    );
                }

                if (board.InternalCharacterZones[tributeZone] == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTributeTarget,
                        $"Tribute zone {tributeZone} does not contain a character."
                    );
                }

                if (tributeZone == targetZoneIndex)
                {
                    targetWillBeFreed = true;
                }
            }

            if (board.InternalCharacterZones[targetZoneIndex] != null && !targetWillBeFreed)
            {
                return ActionResult.Fail(
                    ActionErrorCode.ZoneOccupied,
                    $"Target zone {targetZoneIndex} is already occupied."
                );
            }

            for (var i = 0; i < tributes.Count; i++)
            {
                var tributeZone = tributes[i];
                var sacrificed = board.InternalCharacterZones[tributeZone]!;
                board.InternalCharacterZones[tributeZone] = null;
                board.InternalGraveyard.Add(sacrificed.Card);
                EmitEvent(
                    new CardTributedEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        tributeZone,
                        sacrificed.Card.InstanceId,
                        sacrificed.Card.Definition.Id
                    )
                );
            }

            board.InternalHand.RemoveAt(handIndex);
            var summoned = new FieldCharacter(card, position, TurnNumber);
            board.InternalCharacterZones[targetZoneIndex] = summoned;
            board.NormalSummonsUsedThisTurn++;

            EmitEvent(
                new CharacterSummonedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    targetZoneIndex,
                    card.InstanceId,
                    card.Definition.Id,
                    position,
                    tributes.Count
                )
            );

            if (position == BattlePosition.FaceUpAttack)
            {
                ExecuteEffects(
                    player,
                    card.Definition.Effects,
                    EffectTrigger.OnSummon,
                    targetZoneIndex
                );

                if (Status == DuelStatus.InProgress && tributes.Count > 0)
                {
                    ExecuteEffects(
                        player,
                        card.Definition.Effects,
                        EffectTrigger.OnTributeSummon,
                        targetZoneIndex
                    );
                }
            }

            return ActionResult.Ok();
        }

        public ActionResult ChangePosition(
            PlayerId player,
            int zoneIndex,
            BattlePosition newPosition
        )
        {
            var guard = ValidateActiveMainPhase(player);
            if (!guard.Success)
            {
                return guard;
            }

            if (!IsValidCharacterZone(zoneIndex))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Zone index {zoneIndex} is out of range."
                );
            }

            var board = GetBoard(player);
            var character = board.InternalCharacterZones[zoneIndex];
            if (character == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No character found in zone {zoneIndex}."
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
                    zoneIndex,
                    character.Card.InstanceId,
                    previousPosition,
                    newPosition
                )
            );

            return ActionResult.Ok();
        }

        public ActionResult ActivateSpell(
            PlayerId player,
            int handCardInstanceId,
            int? targetFriendlyZoneIndex = null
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
            for (var i = 0; i < card.Definition.Effects.Count; i++)
            {
                var effect = card.Definition.Effects[i];
                if (effect.Trigger == EffectTrigger.OnActivate && effect.RequiresFriendlyTarget)
                {
                    requiresFriendlyTarget = true;
                    break;
                }
            }

            if (requiresFriendlyTarget)
            {
                if (!targetFriendlyZoneIndex.HasValue)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        "This spell requires a friendly character target."
                    );
                }

                if (!IsValidCharacterZone(targetFriendlyZoneIndex.Value))
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidZoneIndex,
                        $"Target zone index {targetFriendlyZoneIndex.Value} is out of range."
                    );
                }

                if (board.InternalCharacterZones[targetFriendlyZoneIndex.Value] == null)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidTarget,
                        $"Target zone {targetFriendlyZoneIndex.Value} does not contain a character."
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
                    targetFriendlyZoneIndex
                )
            );

            ExecuteEffects(
                player,
                card.Definition.Effects,
                EffectTrigger.OnActivate,
                targetFriendlyZoneIndex
            );

            board.InternalGraveyard.Add(card);
            return ActionResult.Ok();
        }

        public ActionResult DeclareAttack(
            PlayerId player,
            int attackerZoneIndex,
            int? defenderZoneIndex = null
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

            if (!IsValidCharacterZone(attackerZoneIndex))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Attacker zone index {attackerZoneIndex} is out of range."
                );
            }

            var attackerBoard = GetBoard(player);
            var attacker = attackerBoard.InternalCharacterZones[attackerZoneIndex];
            if (attacker == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No attacking character found in zone {attackerZoneIndex}."
                );
            }

            if (attacker.Position != BattlePosition.FaceUpAttack)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CannotAttackInDefense,
                    "Only characters in FaceUpAttack position can attack."
                );
            }

            if (attacker.HasAttackedThisTurn)
            {
                return ActionResult.Fail(
                    ActionErrorCode.AlreadyAttacked,
                    "This character has already attacked this turn."
                );
            }

            var opponent = player.Opponent();
            var defenderBoard = GetBoard(opponent);

            if (!defenderZoneIndex.HasValue)
            {
                if (defenderBoard.HasAnyCharacters)
                {
                    return ActionResult.Fail(
                        ActionErrorCode.DirectAttackBlocked,
                        "Cannot attack directly while the opponent controls a character."
                    );
                }

                attacker.HasAttackedThisTurn = true;
                EmitEvent(
                    new AttackDeclaredEvent(
                        NextSequence(),
                        TurnNumber,
                        CurrentPhase,
                        player,
                        attackerZoneIndex,
                        attacker.Card.InstanceId,
                        null,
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
                        attackerZoneIndex,
                        null,
                        false,
                        false,
                        0,
                        directDamage
                    )
                );

                CheckLifePointVictory();
                return ActionResult.Ok();
            }

            if (!IsValidCharacterZone(defenderZoneIndex.Value))
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidZoneIndex,
                    $"Defender zone index {defenderZoneIndex.Value} is out of range."
                );
            }

            var defender = defenderBoard.InternalCharacterZones[defenderZoneIndex.Value];
            if (defender == null)
            {
                return ActionResult.Fail(
                    ActionErrorCode.CharacterNotFound,
                    $"No defending character found in zone {defenderZoneIndex.Value}."
                );
            }

            attacker.HasAttackedThisTurn = true;
            EmitEvent(
                new AttackDeclaredEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    attackerZoneIndex,
                    attacker.Card.InstanceId,
                    defenderZoneIndex.Value,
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
                        defenderZoneIndex.Value,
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
                DestroyCharacter(player, attackerZoneIndex);
            }

            if (defenderDestroyed)
            {
                DestroyCharacter(opponent, defenderZoneIndex.Value);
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
                    attackerZoneIndex,
                    defenderZoneIndex.Value,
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
                case DuelPhase.Main1:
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
                    TransitionPhase(DuelPhase.Main2);
                    break;
                case DuelPhase.Main2:
                    TransitionPhase(DuelPhase.End);
                    break;
                case DuelPhase.End:
                    BeginNextTurn();
                    break;
                default:
                    return ActionResult.Fail(
                        ActionErrorCode.InvalidPhase,
                        $"Cannot manually advance from phase {CurrentPhase}."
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

            if (CurrentPhase != DuelPhase.Main1 && CurrentPhase != DuelPhase.Main2)
            {
                return ActionResult.Fail(
                    ActionErrorCode.InvalidPhase,
                    "This action can only be performed during Main1 or Main2."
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
            DrawCards(ActivePlayer, 1);

            if (Status == DuelStatus.InProgress)
            {
                TransitionPhase(DuelPhase.Standby);
                TransitionPhase(DuelPhase.Main1);
            }
        }

        private void TransitionPhase(DuelPhase newPhase)
        {
            var previousPhase = CurrentPhase;
            CurrentPhase = newPhase;
            EmitEvent(new PhaseChangedEvent(NextSequence(), TurnNumber, previousPhase, newPhase));
        }

        private void DrawStartingHand(PlayerId player)
        {
            DrawCards(player, Rules.StartingHandSize);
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
            int? targetFriendlyZoneIndex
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
                        if (targetFriendlyZoneIndex.HasValue)
                        {
                            var board = GetBoard(owner);
                            var target = board.GetCharacter(targetFriendlyZoneIndex.Value);
                            if (target != null)
                            {
                                target.AttackModifier += effect.Amount;
                                EmitEvent(
                                    new StatsModifiedEvent(
                                        NextSequence(),
                                        TurnNumber,
                                        CurrentPhase,
                                        owner,
                                        targetFriendlyZoneIndex.Value,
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
                }
            }
        }

        private void DestroyCharacter(PlayerId player, int zoneIndex)
        {
            var board = GetBoard(player);
            var character = board.InternalCharacterZones[zoneIndex];
            if (character == null)
            {
                return;
            }

            board.InternalCharacterZones[zoneIndex] = null;
            board.InternalGraveyard.Add(character.Card);
            EmitEvent(
                new CardDestroyedEvent(
                    NextSequence(),
                    TurnNumber,
                    CurrentPhase,
                    player,
                    zoneIndex,
                    character.Card.InstanceId,
                    character.Card.Definition.Id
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

        private bool IsValidCharacterZone(int zoneIndex)
        {
            return zoneIndex >= 0 && zoneIndex < Rules.CharacterZoneCount;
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
                rules.CharacterZoneCount,
                rules.SupportZoneCount
            );

            for (var i = 0; i < setup.DeckCardIds.Count; i++)
            {
                var definition = catalog.GetCard(setup.DeckCardIds[i]);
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
