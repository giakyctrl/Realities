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
                TryPlayFieldCard(engine, aiPlayer);
                TrySetTraps(engine, aiPlayer);
                TryPromoteStrongestBench(engine, aiPlayer);
                TryPlayBestCharacter(engine, aiPlayer);
                TryActivateUsefulSpells(engine, aiPlayer);

                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                TryPlayFieldCard(engine, aiPlayer);
                TrySetTraps(engine, aiPlayer);
                TryPromoteStrongestBench(engine, aiPlayer);
                TryPlayBestCharacter(engine, aiPlayer);
                TryTransformCharacters(engine, aiPlayer);
                TrySwitchStrongerBenchToActive(engine, aiPlayer);
                TryOptimizeActiveStances(engine, aiPlayer);
            }

            if (engine.Status != DuelStatus.InProgress)
            {
                return;
            }

            TryPerformAttacks(engine, aiPlayer);

            if (engine.Status == DuelStatus.InProgress)
            {
                engine.EndTurn(aiPlayer);
            }
        }

        private static void TryPlayFieldCard(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            if (board.FieldCard != null)
            {
                return;
            }

            for (var i = 0; i < board.Hand.Count; i++)
            {
                var card = board.Hand[i];
                if (card.Definition.CardType == CardType.Field)
                {
                    engine.ActivateFieldCard(aiPlayer, card.InstanceId);
                    return;
                }
            }
        }

        private static void TrySetTraps(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            while (board.FindFirstEmptyTrapIndex() >= 0)
            {
                CardInstance? trap = null;
                for (var i = 0; i < board.Hand.Count; i++)
                {
                    if (board.Hand[i].Definition.CardType == CardType.Trap)
                    {
                        trap = board.Hand[i];
                        break;
                    }
                }

                if (trap == null)
                {
                    return;
                }

                var result = engine.SetTrap(aiPlayer, trap.InstanceId);
                if (!result.Success)
                {
                    return;
                }
            }
        }

        private static void TryPromoteStrongestBench(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            while (board.FindFirstEmptyActiveIndex() >= 0)
            {
                var bestBenchIndex = -1;
                var bestScore = -1;
                for (var i = 0; i < board.BenchZones.Count; i++)
                {
                    var candidate = board.BenchZones[i];
                    if (candidate == null)
                    {
                        continue;
                    }

                    var score = Math.Max(candidate.CurrentAttack, candidate.CurrentDefense);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestBenchIndex = i;
                    }
                }

                if (bestBenchIndex < 0)
                {
                    return;
                }

                var res = engine.PromoteFromBench(aiPlayer, bestBenchIndex);
                if (!res.Success)
                {
                    return;
                }
            }
        }

        private static void TryPlayBestCharacter(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            if (board.NormalSummonsUsedThisTurn >= engine.Rules.NormalSummonsPerTurn)
            {
                return;
            }

            CardInstance? bestCard = null;
            List<FieldSlot>? bestTributes = null;
            var bestScore = -1;

            for (var i = 0; i < board.Hand.Count; i++)
            {
                var card = board.Hand[i];
                if (!card.Definition.IsUnit)
                {
                    continue;
                }

                var required = engine.Rules.GetRequiredTributes(card.Definition);
                if (!TryBuildTributes(board, engine.Rules, required, out var tributes))
                {
                    continue;
                }

                if (
                    required == 0
                    && board.FindFirstEmptyActiveIndex() < 0
                    && board.FindFirstEmptyBenchIndex() < 0
                )
                {
                    continue;
                }

                if (required > 0 && tributes != null)
                {
                    var maxSacrificePower = 0;
                    for (var t = 0; t < tributes.Count; t++)
                    {
                        var unit = board.GetCharacter(tributes[t]);
                        if (unit != null)
                        {
                            var pwr = Math.Max(
                                unit.Card.Definition.Attack,
                                unit.Card.Definition.Defense
                            );
                            if (pwr > maxSacrificePower)
                            {
                                maxSacrificePower = pwr;
                            }
                        }
                    }

                    var newPower = Math.Max(card.Definition.Attack, card.Definition.Defense);
                    if (newPower <= maxSacrificePower && required < 4)
                    {
                        continue;
                    }
                }

                var score =
                    Math.Max(card.Definition.Attack, card.Definition.Defense) + required * 100;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCard = card;
                    bestTributes = tributes;
                }
            }

            if (bestCard == null)
            {
                return;
            }

            FieldSlot targetSlot;
            var emptyActive = board.FindFirstEmptyActiveIndex();
            var emptyBench = board.FindFirstEmptyBenchIndex();

            if (bestTributes != null && bestTributes.Count > 0)
            {
                FieldSlot? freedActive = null;
                for (var i = 0; i < bestTributes.Count; i++)
                {
                    if (bestTributes[i].IsActive)
                    {
                        freedActive = bestTributes[i];
                        break;
                    }
                }

                if (emptyActive >= 0)
                {
                    targetSlot = FieldSlot.Active(emptyActive);
                }
                else if (freedActive.HasValue)
                {
                    targetSlot = freedActive.Value;
                }
                else if (emptyBench >= 0)
                {
                    targetSlot = FieldSlot.Bench(emptyBench);
                }
                else
                {
                    targetSlot = bestTributes[0];
                }
            }
            else
            {
                targetSlot =
                    emptyActive >= 0 ? FieldSlot.Active(emptyActive) : FieldSlot.Bench(emptyBench);
            }

            var hasOtherActive = false;
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                if (board.ActiveZones[a] != null && (!targetSlot.IsActive || targetSlot.Index != a))
                {
                    hasOtherActive = true;
                    break;
                }
            }

            var preferTank =
                targetSlot.IsActive
                && bestCard.Definition.Defense >= bestCard.Definition.Attack + 300
                && (hasOtherActive || board.LifePoints <= 2000);
            var pos = preferTank ? BattlePosition.FaceUpDefense : BattlePosition.FaceUpAttack;

            engine.SummonCharacter(aiPlayer, bestCard.InstanceId, targetSlot, pos, bestTributes);
        }

        private static bool TryBuildTributes(
            PlayerBoard board,
            DuelRules rules,
            int requiredCost,
            out List<FieldSlot>? tributes
        )
        {
            tributes = null;
            if (requiredCost == 0)
            {
                tributes = new List<FieldSlot>();
                return true;
            }

            var actives = new List<SlotEntry>();
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (unit != null)
                {
                    actives.Add(
                        new SlotEntry(
                            FieldSlot.Active(a),
                            Math.Max(unit.CurrentAttack, unit.CurrentDefense),
                            unit.EffectiveTributeValue
                        )
                    );
                }
            }

            var benches = new List<SlotEntry>();
            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var unit = board.BenchZones[b];
                if (unit != null)
                {
                    benches.Add(
                        new SlotEntry(
                            FieldSlot.Bench(b),
                            Math.Max(unit.CurrentAttack, unit.CurrentDefense),
                            unit.EffectiveTributeValue
                        )
                    );
                }
            }

            benches.Sort((x, y) => x.Power.CompareTo(y.Power));
            actives.Sort((x, y) => x.Power.CompareTo(y.Power));

            if (requiredCost == 4)
            {
                if (actives.Count < rules.ActiveZoneCount)
                {
                    return false;
                }

                var selected = new List<FieldSlot>(actives.Count + 2);
                for (var i = 0; i < actives.Count; i++)
                {
                    selected.Add(actives[i].Slot);
                }

                var benchVal = 0;
                for (var i = 0; i < benches.Count && benchVal < 2; i++)
                {
                    selected.Add(benches[i].Slot);
                    benchVal += benches[i].TributeValue;
                }

                if (benchVal < 2)
                {
                    return false;
                }

                tributes = selected;
                return true;
            }

            // Prefer bench fodder first, then weakest active units; never exceed requiredCost unnecessarily.
            var candidates = new List<SlotEntry>(benches.Count + actives.Count);
            candidates.AddRange(benches);
            candidates.AddRange(actives);

            // Try exact single TributeValue match first if available
            for (var i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].TributeValue >= requiredCost)
                {
                    tributes = new List<FieldSlot> { candidates[i].Slot };
                    return true;
                }
            }

            var chosen = new List<SlotEntry>();
            var sum = 0;
            for (var i = 0; i < candidates.Count && sum < requiredCost; i++)
            {
                chosen.Add(candidates[i]);
                sum += candidates[i].TributeValue;
            }

            if (sum < requiredCost)
            {
                return false;
            }

            // Trim redundant entries from lowest index so ExcessTributesProvided never fires
            for (var i = chosen.Count - 1; i >= 0; i--)
            {
                if (sum - chosen[i].TributeValue >= requiredCost)
                {
                    sum -= chosen[i].TributeValue;
                    chosen.RemoveAt(i);
                }
            }

            tributes = new List<FieldSlot>(chosen.Count);
            for (var i = 0; i < chosen.Count; i++)
            {
                tributes.Add(chosen[i].Slot);
            }

            return true;
        }

        private static void TryActivateUsefulSpells(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            var oppBoard = engine.GetBoard(aiPlayer.Opponent());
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

                    if (ShouldActivateSpell(engine, board, oppBoard, card, out var desiredTarget))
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
            PlayerBoard oppBoard,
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

                if (effect.RequiresFriendlyTarget || effect.RequiresEnemyTarget)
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
                    case EffectActionType.ModifyGeneric:
                        var firstActive = FindFirstOccupiedActiveSlot(board);
                        if (firstActive.HasValue)
                        {
                            targetSlot = firstActive.Value;
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.BoostDefense:
                        var tankSlot = FindBestFriendlyTankSlot(board);
                        if (tankSlot.HasValue)
                        {
                            targetSlot = tankSlot.Value;
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.ModifyWeight:
                        if (effect.Amount < 0)
                        {
                            var heaviest = FindHeaviestFriendlyActiveSlot(board);
                            if (heaviest.HasValue)
                            {
                                targetSlot = heaviest.Value;
                                isUseful = true;
                            }
                        }

                        break;
                    case EffectActionType.ModifyOpponentAttack:
                    case EffectActionType.ModifyOpponentDefense:
                    case EffectActionType.ModifyOpponentWeight:
                        var oppTarget = FindFirstOccupiedActiveSlot(oppBoard);
                        if (oppTarget.HasValue)
                        {
                            targetSlot = oppTarget.Value;
                            isUseful = true;
                        }

                        break;
                    case EffectActionType.TerraformSlot:
                        var desiredUniverse = !string.IsNullOrWhiteSpace(effect.TargetUniverseId)
                            ? effect.TargetUniverseId
                            : spell.Definition.UniverseId;
                        var terraformTarget = FindTerraformTarget(board, desiredUniverse);
                        if (terraformTarget.HasValue)
                        {
                            targetSlot = terraformTarget.Value;
                            isUseful = true;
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

        private static FieldSlot? FindTerraformTarget(PlayerBoard board, string? desiredUniverse)
        {
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (
                    unit != null
                    && string.Equals(
                        unit.Card.Definition.UniverseId,
                        desiredUniverse,
                        StringComparison.Ordinal
                    )
                    && !string.Equals(
                        board.ActiveTerrains[a],
                        desiredUniverse,
                        StringComparison.Ordinal
                    )
                )
                {
                    return FieldSlot.Active(a);
                }
            }

            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var unit = board.BenchZones[b];
                if (
                    unit != null
                    && string.Equals(
                        unit.Card.Definition.UniverseId,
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
                    return FieldSlot.Bench(b);
                }
            }

            var emptyActive = board.FindFirstEmptyActiveIndex();
            if (
                emptyActive >= 0
                && !string.Equals(
                    board.ActiveTerrains[emptyActive],
                    desiredUniverse,
                    StringComparison.Ordinal
                )
            )
            {
                return FieldSlot.Active(emptyActive);
            }

            return null;
        }

        private static void TryTransformCharacters(DuelEngine engine, PlayerId aiPlayer)
        {
            if (engine.Status != DuelStatus.InProgress)
            {
                return;
            }

            var board = engine.GetBoard(aiPlayer);
            var oppBoard = engine.GetBoard(aiPlayer.Opponent());
            var oppMaxAtk = 0;
            for (var a = 0; a < oppBoard.ActiveZones.Count; a++)
            {
                var opp = oppBoard.ActiveZones[a];
                if (opp != null && opp.Position != BattlePosition.FaceDownDefense)
                {
                    if (opp.CurrentAttack > oppMaxAtk)
                    {
                        oppMaxAtk = opp.CurrentAttack;
                    }
                }
            }

            var preferDefense = board.LifePoints <= 1600 && oppMaxAtk > 0;

            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                TryTransformSlot(engine, aiPlayer, board, FieldSlot.Active(a), preferDefense);
            }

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
                || character.Position == BattlePosition.FaceDownDefense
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
            if (board.SwitchesUsedThisTurn >= engine.Rules.SwitchesPerTurn)
            {
                return;
            }

            var weakestActiveIndex = -1;
            var weakestActiveAtk = int.MaxValue;
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (unit != null && unit.CurrentAttack < weakestActiveAtk)
                {
                    weakestActiveAtk = unit.CurrentAttack;
                    weakestActiveIndex = a;
                }
            }

            if (weakestActiveIndex < 0)
            {
                return;
            }

            var bestBenchIndex = -1;
            var bestAttack = weakestActiveAtk;
            for (var b = 0; b < board.BenchZones.Count; b++)
            {
                var benchCard = board.BenchZones[b];
                if (benchCard != null && benchCard.CurrentAttack > bestAttack + 150)
                {
                    bestAttack = benchCard.CurrentAttack;
                    bestBenchIndex = b;
                }
            }

            if (bestBenchIndex >= 0)
            {
                engine.SwitchActiveWithBench(aiPlayer, bestBenchIndex, weakestActiveIndex);
            }
        }

        private static void TryOptimizeActiveStances(DuelEngine engine, PlayerId aiPlayer)
        {
            var board = engine.GetBoard(aiPlayer);
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (
                    unit == null
                    || unit.SummonedTurn >= engine.TurnNumber
                    || unit.HasChangedPositionThisTurn
                )
                {
                    continue;
                }

                if (unit.Position == BattlePosition.FaceDownDefense)
                {
                    var nextPos =
                        unit.Card.Definition.Defense >= unit.Card.Definition.Attack + 300
                            ? BattlePosition.FaceUpDefense
                            : BattlePosition.FaceUpAttack;
                    engine.ChangePosition(aiPlayer, FieldSlot.Active(a), nextPos);
                }
                else if (
                    unit.Position == BattlePosition.FaceUpDefense
                    && unit.Card.Definition.Attack > unit.Card.Definition.Defense
                )
                {
                    engine.ChangePosition(
                        aiPlayer,
                        FieldSlot.Active(a),
                        BattlePosition.FaceUpAttack
                    );
                }
            }
        }

        private static void TryPerformAttacks(DuelEngine engine, PlayerId aiPlayer)
        {
            if (engine.TurnNumber == 1 && engine.Rules.FirstPlayerSkipsBattle)
            {
                return;
            }

            var board = engine.GetBoard(aiPlayer);
            var oppBoard = engine.GetBoard(aiPlayer.Opponent());

            // Collect ready attackers sorted lightest (fastest) first!
            var ready = new List<SlotEntry>();
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (
                    unit != null
                    && unit.Position != BattlePosition.FaceDownDefense
                    && !unit.HasAttackedThisTurn
                )
                {
                    ready.Add(
                        new SlotEntry(
                            FieldSlot.Active(a),
                            unit.CurrentWeight,
                            unit.EffectiveTributeValue
                        )
                    );
                }
            }

            ready.Sort((x, y) => x.Power.CompareTo(y.Power));

            for (var i = 0; i < ready.Count; i++)
            {
                if (engine.Status != DuelStatus.InProgress)
                {
                    return;
                }

                var slot = ready[i].Slot;
                var attacker = board.GetCharacter(slot);
                if (
                    attacker == null
                    || attacker.HasAttackedThisTurn
                    || attacker.Position == BattlePosition.FaceDownDefense
                )
                {
                    continue;
                }

                var validTargets = oppBoard.GetValidAttackTargetSlots();
                int? chosenTargetIdx = null;
                var shouldAttack = false;

                if (validTargets.Count == 0)
                {
                    shouldAttack = attacker.CurrentAttack > 0;
                }
                else
                {
                    for (var t = 0; t < validTargets.Count; t++)
                    {
                        var defSlot = validTargets[t];
                        var defender = oppBoard.GetCharacter(defSlot);
                        if (defender == null)
                        {
                            continue;
                        }

                        if (defender.Position == BattlePosition.FaceDownDefense)
                        {
                            chosenTargetIdx = defSlot.Index;
                            shouldAttack = true;
                            break;
                        }

                        SimulateClash(
                            attacker,
                            defender,
                            out var attackerDies,
                            out var defenderDies
                        );
                        if (defenderDies && !attackerDies)
                        {
                            chosenTargetIdx = defSlot.Index;
                            shouldAttack = true;
                            break;
                        }

                        if (
                            defenderDies
                            && attackerDies
                            && defender.CurrentAttack > attacker.CurrentAttack
                        )
                        {
                            chosenTargetIdx = defSlot.Index;
                            shouldAttack = true;
                            break;
                        }
                    }
                }

                if (!shouldAttack)
                {
                    continue;
                }

                if (engine.CurrentPhase == DuelPhase.Main)
                {
                    engine.EnterBattlePhase(aiPlayer);
                }

                if (engine.CurrentPhase == DuelPhase.Battle)
                {
                    engine.DeclareAttack(aiPlayer, slot.Index, chosenTargetIdx);
                }
            }
        }

        private static void SimulateClash(
            FieldCharacter attacker,
            FieldCharacter defender,
            out bool attackerDies,
            out bool defenderDies
        )
        {
            attackerDies = false;
            defenderDies = false;

            var defFirst = defender.CurrentWeight < attacker.CurrentWeight;
            var first = defFirst ? defender : attacker;
            var second = defFirst ? attacker : defender;

            var firstDies = false;
            var secondDies = false;

            if (first.CurrentAttack > second.CurrentDefense)
            {
                secondDies = true;
            }
            else if (second.CurrentAttack > first.CurrentDefense)
            {
                firstDies = true;
            }

            attackerDies = defFirst ? firstDies : secondDies;
            defenderDies = defFirst ? secondDies : firstDies;
        }

        private static FieldSlot? FindFirstOccupiedActiveSlot(PlayerBoard board)
        {
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                if (board.ActiveZones[a] != null)
                {
                    return FieldSlot.Active(a);
                }
            }

            return null;
        }

        private static FieldSlot? FindBestFriendlyTankSlot(PlayerBoard board)
        {
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (unit != null && unit.IsTank)
                {
                    return FieldSlot.Active(a);
                }
            }

            return FindFirstOccupiedActiveSlot(board);
        }

        private static FieldSlot? FindHeaviestFriendlyActiveSlot(PlayerBoard board)
        {
            FieldSlot? best = null;
            var maxWeight = -1;
            for (var a = 0; a < board.ActiveZones.Count; a++)
            {
                var unit = board.ActiveZones[a];
                if (unit != null && unit.CurrentWeight > maxWeight)
                {
                    maxWeight = unit.CurrentWeight;
                    best = FieldSlot.Active(a);
                }
            }

            return best;
        }

        private readonly struct SlotEntry
        {
            public SlotEntry(FieldSlot slot, int power, int tributeValue)
            {
                Slot = slot;
                Power = power;
                TributeValue = tributeValue;
            }

            public FieldSlot Slot { get; }
            public int Power { get; }
            public int TributeValue { get; }
        }
    }
}
