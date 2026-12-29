#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Cards
{
    public sealed class CardCatalog
    {
        private readonly Dictionary<string, UniverseDefinition> _universes = new Dictionary<
            string,
            UniverseDefinition
        >(StringComparer.Ordinal);
        private readonly Dictionary<string, CardDefinition> _cards = new Dictionary<
            string,
            CardDefinition
        >(StringComparer.Ordinal);
        private readonly List<UniverseDefinition> _universeList = new List<UniverseDefinition>();
        private readonly List<CardDefinition> _cardList = new List<CardDefinition>();

        public CardCatalog()
        {
            AllUniverses = new ReadOnlyCollection<UniverseDefinition>(_universeList);
            AllCards = new ReadOnlyCollection<CardDefinition>(_cardList);
        }

        public IReadOnlyList<UniverseDefinition> AllUniverses { get; }
        public IReadOnlyList<CardDefinition> AllCards { get; }

        public static CardCatalog FromPacks(params CardPack[] packs)
        {
            if (packs == null)
            {
                throw new ArgumentNullException(nameof(packs));
            }

            var catalog = new CardCatalog();
            for (var i = 0; i < packs.Length; i++)
            {
                catalog.RegisterPack(packs[i]);
            }

            return catalog;
        }

        public void RegisterPack(CardPack pack)
        {
            if (pack == null)
            {
                throw new ArgumentNullException(nameof(pack));
            }

            for (var i = 0; i < pack.Universes.Count; i++)
            {
                var universe = pack.Universes[i];
                if (_universes.ContainsKey(universe.Id))
                {
                    throw new InvalidOperationException(
                        $"Duplicate universe id '{universe.Id}' while registering pack '{pack.PackId}'."
                    );
                }
            }

            for (var i = 0; i < pack.Cards.Count; i++)
            {
                var card = pack.Cards[i];
                if (_cards.ContainsKey(card.Id))
                {
                    throw new InvalidOperationException(
                        $"Duplicate card id '{card.Id}' while registering pack '{pack.PackId}'."
                    );
                }

                var universeDefinedInPack = false;
                for (var u = 0; u < pack.Universes.Count; u++)
                {
                    if (
                        string.Equals(
                            pack.Universes[u].Id,
                            card.UniverseId,
                            StringComparison.Ordinal
                        )
                    )
                    {
                        universeDefinedInPack = true;
                        break;
                    }
                }

                if (!_universes.ContainsKey(card.UniverseId) && !universeDefinedInPack)
                {
                    throw new InvalidOperationException(
                        $"Card '{card.Id}' references unknown universe '{card.UniverseId}'."
                    );
                }
            }

            for (var i = 0; i < pack.Universes.Count; i++)
            {
                var universe = pack.Universes[i];
                _universes.Add(universe.Id, universe);
                _universeList.Add(universe);
            }

            for (var i = 0; i < pack.Cards.Count; i++)
            {
                var card = pack.Cards[i];
                _cards.Add(card.Id, card);
                _cardList.Add(card);
            }
        }

        public CardDefinition GetCard(string cardId)
        {
            if (cardId != null && _cards.TryGetValue(cardId, out var card))
            {
                return card;
            }

            throw new KeyNotFoundException($"Card '{cardId}' was not found in catalog.");
        }

        public bool TryGetCard(string cardId, out CardDefinition? card)
        {
            if (cardId == null)
            {
                card = null;
                return false;
            }

            return _cards.TryGetValue(cardId, out card);
        }

        public UniverseDefinition GetUniverse(string universeId)
        {
            if (universeId != null && _universes.TryGetValue(universeId, out var universe))
            {
                return universe;
            }

            throw new KeyNotFoundException($"Universe '{universeId}' was not found in catalog.");
        }

        public bool TryGetUniverse(string universeId, out UniverseDefinition? universe)
        {
            if (universeId == null)
            {
                universe = null;
                return false;
            }

            return _universes.TryGetValue(universeId, out universe);
        }

        public IReadOnlyList<CardDefinition> GetCardsByUniverse(string universeId)
        {
            if (string.IsNullOrWhiteSpace(universeId))
            {
                throw new ArgumentException(
                    "Universe id cannot be null or whitespace.",
                    nameof(universeId)
                );
            }

            var result = new List<CardDefinition>();
            for (var i = 0; i < _cardList.Count; i++)
            {
                if (string.Equals(_cardList[i].UniverseId, universeId, StringComparison.Ordinal))
                {
                    result.Add(_cardList[i]);
                }
            }

            return new ReadOnlyCollection<CardDefinition>(result);
        }
    }
}
