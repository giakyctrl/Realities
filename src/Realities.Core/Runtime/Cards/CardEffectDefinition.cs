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
            string? targetUniverseId = null
        )
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(amount),
                    "Effect amount cannot be negative."
                );
            }

            Trigger = trigger;
            Action = action;
            Amount = amount;
            RequiresFriendlyTarget = requiresFriendlyTarget;
            Description = description ?? string.Empty;
            TargetUniverseId = string.IsNullOrWhiteSpace(targetUniverseId)
                ? null
                : targetUniverseId;
        }

        public EffectTrigger Trigger { get; }
        public EffectActionType Action { get; }
        public int Amount { get; }
        public bool RequiresFriendlyTarget { get; }
        public string Description { get; }
        public string? TargetUniverseId { get; }
    }
}
