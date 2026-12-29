#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Duel
{
    public sealed class PlayerSetup
    {
        public PlayerSetup(string name, IReadOnlyList<string> deckCardIds)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException(
                    "Player name cannot be null or whitespace.",
                    nameof(name)
                );
            }

            if (deckCardIds == null)
            {
                throw new ArgumentNullException(nameof(deckCardIds));
            }

            var copy = new List<string>(deckCardIds.Count);
            for (var i = 0; i < deckCardIds.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(deckCardIds[i]))
                {
                    throw new ArgumentException(
                        $"Deck card id at index {i} cannot be null or whitespace.",
                        nameof(deckCardIds)
                    );
                }

                copy.Add(deckCardIds[i]);
            }

            Name = name;
            DeckCardIds = new ReadOnlyCollection<string>(copy);
        }

        public string Name { get; }
        public IReadOnlyList<string> DeckCardIds { get; }
    }
}
