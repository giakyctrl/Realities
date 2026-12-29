#nullable enable
using System;

namespace Realities.Core.Cards
{
    public sealed class CardEffectDefinition
    {
        public CardEffectDefinition(
            EffectTrigger trigger,
            EffectActionType action,
            int amount,
            bool requiresFriendlyTarget,
            string description,
            string? targetUniverseId = null,
            bool requiresEnemyTarget = false,
            string? targetRace = null
        )
        {
            if (
                amount < 0
                && (
                    action == EffectActionType.DrawCards
                    || action == EffectActionType.DealDamage
                    || action == EffectActionType.HealLifePoints
                )
            )
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    $"Effect amount cannot be negative for action '{action}'."
                );
            }

            Trigger = trigger;
            Action = action;
            Amount = amount;
            RequiresFriendlyTarget = requiresFriendlyTarget;
            RequiresEnemyTarget = requiresEnemyTarget;
            Description = description ?? string.Empty;
            TargetUniverseId = string.IsNullOrWhiteSpace(targetUniverseId)
                ? null
                : targetUniverseId;
            TargetRace = string.IsNullOrWhiteSpace(targetRace) ? null : targetRace;
        }

        public EffectTrigger Trigger { get; }
        public EffectActionType Action { get; }
        public int Amount { get; }
        public bool RequiresFriendlyTarget { get; }
        public bool RequiresEnemyTarget { get; }
        public string Description { get; }
        public string? TargetUniverseId { get; }
        public string? TargetRace { get; }
    }
}
