#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Cards
{
    public sealed class CardDefinition
    {
        public CardDefinition(
            string id,
            string name,
            string universeId,
            CardType cardType,
            int level,
            int attack,
            int defense,
            int? tributeCostOverride,
            IReadOnlyList<string>? tags,
            string description,
            IReadOnlyList<CardEffectDefinition>? effects,
            IReadOnlyList<string>? transformOptionIds = null,
            bool isTransformForm = false
        )
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Card id cannot be null or whitespace.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Card name cannot be null or whitespace.",
                    nameof(name)
                );
            }

            if (string.IsNullOrWhiteSpace(universeId))
            {
                throw new ArgumentException(
                    "Card universeId cannot be null or whitespace.",
                    nameof(universeId)
                );
            }

            if (cardType == CardType.Character && (level < 1 || level > 12))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(level),
                    "Character cards must have a level between 1 and 12."
                );
            }

            if (cardType != CardType.Character && level != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(level),
                    "Non-character cards must have level 0."
                );
            }

            if (attack < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(attack), "Attack cannot be negative.");
            }

            if (defense < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(defense),
                    "Defense cannot be negative."
                );
            }

            if (tributeCostOverride.HasValue && tributeCostOverride.Value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tributeCostOverride),
                    "Tribute cost override cannot be negative."
                );
            }

            Id = id;
            Name = name;
            UniverseId = universeId;
            CardType = cardType;
            Level = level;
            Attack = attack;
            Defense = defense;
            TributeCostOverride = tributeCostOverride;
            Tags = CopyList(tags);
            Description = description ?? string.Empty;
            Effects = CopyList(effects);
            TransformOptionIds = CopyList(transformOptionIds);
            IsTransformForm = isTransformForm;
        }

        public string Id { get; }
        public string Name { get; }
        public string UniverseId { get; }
        public CardType CardType { get; }
        public int Level { get; }
        public int Attack { get; }
        public int Defense { get; }
        public int? TributeCostOverride { get; }
        public IReadOnlyList<string> Tags { get; }
        public string Description { get; }
        public IReadOnlyList<CardEffectDefinition> Effects { get; }
        public IReadOnlyList<string> TransformOptionIds { get; }
        public bool IsTransformForm { get; }

        private static IReadOnlyList<T> CopyList<T>(IReadOnlyList<T>? source)
        {
            if (source == null || source.Count == 0)
            {
                return Array.Empty<T>();
            }

            var copy = new List<T>(source.Count);
            for (var i = 0; i < source.Count; i++)
            {
                copy.Add(source[i]);
            }

            return new ReadOnlyCollection<T>(copy);
        }
    }
}
