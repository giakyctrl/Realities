#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Cards
{
    public sealed class CardPack
    {
        public CardPack(
            string packId,
            string name,
            string version,
            IReadOnlyList<UniverseDefinition>? universes,
            IReadOnlyList<CardDefinition>? cards
        )
        {
            if (string.IsNullOrWhiteSpace(packId))
            {
                throw new ArgumentException(
                    "Pack id cannot be null or whitespace.",
                    nameof(packId)
                );
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Pack name cannot be null or whitespace.",
                    nameof(name)
                );
            }

            if (string.IsNullOrWhiteSpace(version))
            {
                throw new ArgumentException(
                    "Pack version cannot be null or whitespace.",
                    nameof(version)
                );
            }

            PackId = packId;
            Name = name;
            Version = version;
            Universes = CopyList(universes);
            Cards = CopyList(cards);
        }

        public string PackId { get; }
        public string Name { get; }
        public string Version { get; }
        public IReadOnlyList<UniverseDefinition> Universes { get; }
        public IReadOnlyList<CardDefinition> Cards { get; }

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
