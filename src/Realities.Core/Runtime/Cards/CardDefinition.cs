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
            int summonCost,
            int attack,
            int defense,
            string? race,
            string? cardClass,
            int weight,
            IReadOnlyList<string>? tags,
            string description,
            IReadOnlyList<CardEffectDefinition>? effects,
            int? tributeValue = null,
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

            var isUnit = cardType.IsUnit();
            var resolvedTributeValue = tributeValue ?? (isUnit ? 1 : 0);

            if (isUnit && (summonCost < 0 || summonCost > 4))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(summonCost),
                    "Unit cards must have a summon cost between 0 and 4."
                );
            }

            if (!isUnit && summonCost != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(summonCost),
                    "Non-unit cards must have summon cost 0."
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

            if (!isUnit && (attack != 0 || defense != 0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(attack),
                    "Non-unit cards must have 0 attack and 0 defense."
                );
            }

            if (isUnit && weight < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weight),
                    "Unit cards must have weight >= 1."
                );
            }

            if (!isUnit && weight != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(weight),
                    "Non-unit cards must have weight 0."
                );
            }

            if (isUnit && resolvedTributeValue < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tributeValue),
                    "Unit cards must have tributeValue >= 1."
                );
            }

            if (!isUnit && resolvedTributeValue != 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tributeValue),
                    "Non-unit cards must have tributeValue 0."
                );
            }

            Id = id;
            Name = name;
            UniverseId = universeId;
            CardType = cardType;
            SummonCost = summonCost;
            Attack = attack;
            Defense = defense;
            Race = race ?? string.Empty;
            CardClass = cardClass ?? string.Empty;
            Weight = weight;
            TributeValue = resolvedTributeValue;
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
        public bool IsUnit => CardType.IsUnit();
        public int SummonCost { get; }
        public int Attack { get; }
        public int Defense { get; }
        public string Race { get; }
        public string CardClass { get; }
        public int Weight { get; }
        public int TributeValue { get; }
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
