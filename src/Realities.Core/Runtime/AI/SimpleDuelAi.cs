#nullable enable
using System;
using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;

namespace Realities.Core.AI
{
    public static class SimpleDuelAi
    {
        private const int MaxSpellActivationsPerTurn = 10;

        public static void PlayTurn(DuelEngine engine, PlayerId aiPlayer)
        {
            if (engine == null)
            {
                throw new ArgumentNullException(nameof(engine));
            }

            if (engine.Status != DuelStatus.InProgress || engine.ActivePlayer != aiPlayer)
            {
                return;
            }

            if (engine.CurrentPhase == DuelPhase.Draw)
            {
                engine.DrawCard(aiPlayer);
                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }
            }

            if (engine.CurrentPhase == DuelPhase.Main)
            {
                TryPromoteStrongestBench(engine, aiPlayer);
                TryPlayBestCharacter(engine, aiPlayer);
                TryActivateUsefulSpells(engine, aiPlayer);

                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                // A draw spell may have unlocked a stronger summon if we haven't summoned yet.
                TryPlayBestCharacter(engine, aiPlayer);
                TryTransformCharacters(engine, aiPlayer);
                TrySwitchStrongerBenchToActive(engine, aiPlayer);
                TryPutActiveInAttackPosition(engine, aiPlayer);
            }

            if (engine.Status != DuelStatus.InProgress)
            {
                return;
            }

            if (ShouldAttack(engine, aiPlayer))
            {
                if (engine.CurrentPhase == DuelPhase.Main)
                {
                    engine.EnterBattlePhase(aiPlayer);
                }

                if (engine.CurrentPhase == DuelPhase.Battle)
                {
                    engine.DeclareAttack(aiPlayer);
                }
            }

            if (engine.Status == DuelStatus.InProgress)
            {
                engine.EndTurn(aiPlayer);
            }
        }

        private static void TryPromoteStrongestBench(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            if (board.ActiveCharacter != null)
            {
                return;
            }

            var bestBenchIndex = -1;
            var bestAttack = -1;
            for (var i = 0; i < board.BenchZones.Count; i++)
            {
                var candidate = board.BenchZones[i];
                if (candidate != null && candidate.CurrentAttack > bestAttack)
                {
                    bestAttack = candidate.CurrentAttack;
                    bestBenchIndex = i;
                }
            }

            if (bestBenchIndex >= 0)
            {
                engine.PromoteFromBench(aiPlayer, bestBenchIndex);
            }
        }

        private static void TryPlayBestCharacter(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            if (board.NormalSummonsUsedThisTurn >= engine.Rules.NormalSummonsPerTurn)
            {
                return;
            }

            var occupiedSlots = GetOccupiedSlotsByAscendingAttack(board);
            CardInstance? bestCard = null;
            var bestAttack = -1;
            var bestRequiredTributes = 0;

            for (var i = 0; i < board.Hand.Count; i++)
            {
                var card = board.Hand[i];
                if (card.Definition.CardType != CardType.Character)
                {
                    continue;
                }

                var required = engine.Rules.GetRequiredTributes(card.Definition);
                if (required > occupiedSlots.Count)
                {
                    continue;
                }

                if (required > 0)
                {
                    var highestTributeAttack = occupiedSlots[required - 1].Attack;
                    if (card.Definition.Attack <= highestTributeAttack)
                    {
                        continue;
                    }
                }
                else if (board.ActiveCharacter != null && FindFirstEmptyBenchIndex(board) < 0)
                {
                    continue;
                }

                if (card.Definition.Attack > bestAttack)
                {
                    bestAttack = card.Definition.Attack;
                    bestCard = card;
                    bestRequiredTributes = required;
                }
            }

            if (bestCard == null)
            {
                return;
            }

            if (bestRequiredTributes == 0)
            {
                var targetSlot =
                    board.ActiveCharacter == null
                        ? FieldSlot.Active
                        : FieldSlot.Bench(FindFirstEmptyBenchIndex(board));
                engine.SummonCharacter(
                    aiPlayer,
                    bestCard.InstanceId,
                    targetSlot,
                    BattlePosition.FaceUpAttack
                );
                return;
            }

            var tributeSlots = new List<FieldSlot>(bestRequiredTributes);
            var activeWillBeTributed = false;
            for (var i = 0; i < bestRequiredTributes; i++)
            {
                var slot = occupiedSlots[i].Slot;
                tributeSlots.Add(slot);
                if (slot.IsActive)
                {
                    activeWillBeTributed = true;
                }
            }

            FieldSlot summonSlot;
            if (board.ActiveCharacter == null || activeWillBeTributed)
            {
                summonSlot = FieldSlot.Active;
            }
            else
            {
                var emptyBench = FindFirstEmptyBenchIndex(board);
                summonSlot = emptyBench >= 0 ? FieldSlot.Bench(emptyBench) : tributeSlots[0];
            }

            engine.SummonCharacter(
                aiPlayer,
                bestCard.InstanceId,
                summonSlot,
                BattlePosition.FaceUpAttack,
                tributeSlots
            );
        }

        private static void TryActivateUsefulSpells(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            for (var attempt = 0; attempt < MaxSpellActivationsPerTurn; attempt++)
            {
                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                CardInstance? spellToPlay = null;
                FieldSlot? targetSlot = null;

                for (var i = 0; i < board.Hand.Count; i++)
                {
                    var card = board.Hand[i];
                    if (card.Definition.CardType != CardType.Spell)
                    {
                        continue;
                    }

                    if (ShouldActivateSpell(engine, board, card, out var desiredTarget))
                    {
                        spellToPlay = card;
                        targetSlot = desiredTarget;
                        break;
                    }
                }

                if (spellToPlay == null)
                {
                    return;
                }

                var result = engine.ActivateSpell(aiPlayer, spellToPlay.InstanceId, targetSlot);
                if (!result.Success)
                {
                    return;
                }
            }
        }

        private static bool ShouldActivateSpell(
            DuelEngine engine,
            PlayerBoard board,
            CardInstance spell,
            out FieldSlot? targetSlot
        )
        {
            targetSlot = null;
            var requiresTarget = false;
            var isUseful = false;

            for (var i = 0; i < spell.Definition.Effects.Count; i++)
            {
                var effect = spell.Definition.Effects[i];
                if (effect.Trigger != EffectTrigger.OnActivate)
                {
                    continue;
                }

                if (effect.RequiresFriendlyTarget)
                {
                    requiresTarget = true;
                }

                switch (effect.Action)
                {
                    case EffectActionType.DrawCards:
                        if (board.Deck.Count >= effect.Amount)
                        {
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.DealDamage:
                        isUseful = true;
                        break;
                    case EffectActionType.HealLifePoints:
                        if (board.LifePoints < engine.Rules.StartingLifePoints)
                        {
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.BoostAttack:
                        if (board.ActiveCharacter != null)
                        {
                            targetSlot = FieldSlot.Active;
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.TerraformSlot:
                        var desiredUniverse = !string.IsNullOrWhiteSpace(effect.TargetUniverseId)
                            ? effect.TargetUniverseId
                            : spell.Definition.UniverseId;
                        if (
                            board.ActiveCharacter != null
                            && string.Equals(
                                board.ActiveCharacter.Card.Definition.UniverseId,
                                desiredUniverse,
                                StringComparison.Ordinal
                            )
                            && !string.Equals(
                                board.ActiveTerrain,
                                desiredUniverse,
                                StringComparison.Ordinal
                            )
                        )
                        {
                            targetSlot = FieldSlot.Active;
                            isUseful = true;
                        }
                        else
                        {
                            for (var b = 0; b < board.BenchZones.Count; b++)
                            {
                                var benchChar = board.BenchZones[b];
                                if (
                                    benchChar != null
                                    && string.Equals(
                                        benchChar.Card.Definition.UniverseId,
                                        desiredUniverse,
                                        StringComparison.Ordinal
                                    )
                                    && !string.Equals(
                                        board.BenchTerrains[b],
                                        desiredUniverse,
                                        StringComparison.Ordinal
                                    )
                                )
                                {
                                    targetSlot = FieldSlot.Bench(b);
                                    isUseful = true;
                                    break;
                                }
                            }

                            if (
                                !targetSlot.HasValue
                                && board.ActiveCharacter == null
                                && !string.Equals(
                                    board.ActiveTerrain,
                                    desiredUniverse,
                                    StringComparison.Ordinal
                                )
                            )
                            {
                                targetSlot = FieldSlot.Active;
                                isUseful = true;
                            }
                        }

                        break;
                }
            }

            if (requiresTarget && !targetSlot.HasValue)
            {
                return false;
            }

            return isUseful;
        }

        private static void TryTransformCharacters(DuelEngine engine, PlayerId aiPlayer)
        {
            if (engine.Status != DuelStatus.InProgress)
            {
                return;
            }

            var board = engine.GetBoard(aiPlayer);
            var oppBoard = engine.GetBoard(aiPlayer.Opponent());
            var oppActiveAtk =
                oppBoard.ActiveCharacter != null
                && oppBoard.ActiveCharacter.Position == BattlePosition.FaceUpAttack
                    ? oppBoard.ActiveCharacter.CurrentAttack
                    : 0;
            var preferDefense = board.LifePoints <= 1600 && oppActiveAtk > 0;

            TryTransformSlot(engine, aiPlayer, board, FieldSlot.Active, preferDefense);
            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                TryTransformSlot(engine, aiPlayer, board, FieldSlot.Bench(b), preferDefense);
            }
        }

        private static void TryTransformSlot(
            DuelEngine engine,
            PlayerId aiPlayer,
            PlayerBoard board,
            FieldSlot slot,
            bool preferDefense
        )
        {
            var character = board.GetCharacter(slot);
            if (
                character == null
                || character.Position != BattlePosition.FaceUpAttack
                || character.HasTransformedThisTurn
            )
            {
                return;
            }

            var options = character.Card.Definition.TransformOptionIds;
            if (options.Count == 0)
            {
                return;
            }

            var currentDef = character.Card.Definition;
            string? bestId = null;
            var bestScore = preferDefense ? currentDef.Defense : currentDef.Attack;

            for (var i = 0; i < options.Count; i++)
            {
                if (
                    !engine.Catalog.TryGetCard(options[i], out var candidate)
                    || candidate == null
                    || !candidate.IsTransformForm
                )
                {
                    continue;
                }

                var score = preferDefense ? candidate.Defense : candidate.Attack;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestId = candidate.Id;
                }
            }

            if (bestId != null)
            {
                engine.TransformCharacter(aiPlayer, slot, bestId);
            }
        }

        private static void TrySwitchStrongerBenchToActive(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            if (
                board.ActiveCharacter == null
                || board.SwitchesUsedThisTurn >= engine.Rules.SwitchesPerTurn
            )
            {
                return;
            }

            var bestBenchIndex = -1;
            var bestAttack = board.ActiveCharacter.CurrentAttack;
            for (var i = 0; i < board.BenchZones.Count; i++)
            {
                var benchCard = board.BenchZones[i];
                if (benchCard != null && benchCard.CurrentAttack > bestAttack)
                {
                    bestAttack = benchCard.CurrentAttack;
                    bestBenchIndex = i;
                }
            }

            if (bestBenchIndex >= 0)
            {
                engine.SwitchActiveWithBench(aiPlayer, bestBenchIndex);
            }
        }

        private static void TryPutActiveInAttackPosition(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            var active = board.ActiveCharacter;
            if (
                active != null
                && active.Position != BattlePosition.FaceUpAttack
                && active.SummonedTurn < engine.TurnNumber
                && !active.HasChangedPositionThisTurn
            )
            {
                engine.ChangePosition(aiPlayer, FieldSlot.Active, BattlePosition.FaceUpAttack);
            }
        }

        private static bool ShouldAttack(DuelEngine engine, PlayerId aiPlayer)
        {
            if (engine.TurnNumber == 1 && engine.Rules.FirstPlayerSkipsBattle)
            {
                return false;
            }

            var attacker = engine.GetBoard(aiPlayer).ActiveCharacter;
            if (
                attacker == null
                || attacker.Position != BattlePosition.FaceUpAttack
                || attacker.HasAttackedThisTurn
            )
            {
                return false;
            }

            var defender = engine.GetBoard(aiPlayer.Opponent()).ActiveCharacter;
            if (defender == null || defender.Position == BattlePosition.FaceDownDefense)
            {
                return true;
            }

            if (defender.Position == BattlePosition.FaceUpAttack)
            {
                return attacker.CurrentAttack >= defender.CurrentAttack;
            }

            return attacker.CurrentAttack > defender.CurrentDefense;
        }

        private static List<SlotEntry> GetOccupiedSlotsByAscendingAttack(PlayerBoard board)
        {
            var entries = new List<SlotEntry>();
            if (board.ActiveCharacter != null)
            {
                entries.Add(new SlotEntry(FieldSlot.Active, board.ActiveCharacter.CurrentAttack));
            }

            for (var i = 0; i < board.BenchZones.Count; i++)
            {
                var benchCard = board.BenchZones[i];
                if (benchCard != null)
                {
                    entries.Add(new SlotEntry(FieldSlot.Bench(i), benchCard.CurrentAttack));
                }
            }

            entries.Sort((a, b) => a.Attack.CompareTo(b.Attack));
            return entries;
        }

        private static int FindFirstEmptyBenchIndex(PlayerBoard board)
        {
            for (var i = 0; i < board.BenchZones.Count; i++)
            {
                if (board.BenchZones[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        private readonly struct SlotEntry
        {
            public SlotEntry(FieldSlot slot, int attack)
            {
                Slot = slot;
                Attack = attack;
            }

            public FieldSlot Slot { get; }
            public int Attack { get; }
        }
    }
}
