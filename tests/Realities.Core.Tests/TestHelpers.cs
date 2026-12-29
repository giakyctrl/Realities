using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Serialization;

namespace Realities.Core.Tests
{
    internal static class TestHelpers
    {
        public static CardCatalog LoadStarterCatalog()
        {
            var path = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "data",
                "cards",
                "starter_pack.json"
            );
            var pack = JsonCardPackLoader.LoadFromFile(path);
            return CardCatalog.FromPacks(pack);
        }

        public static List<string> BuildDeck(params string[] bottomToTop)
        {
            // Deck draws from the end of the list, so passing bottom-to-top keeps setup readable.
            return new List<string>(bottomToTop);
        }

        public static List<string> RepeatCard(string cardId, int count)
        {
            return Enumerable.Repeat(cardId, count).ToList();
        }

        public static DuelEngine StartUnshuffledDuel(
            CardCatalog catalog,
            DuelRules rules,
            IReadOnlyList<string> playerOneDeck,
            IReadOnlyList<string> playerTwoDeck
        )
        {
            return DuelEngine.Start(
                catalog,
                rules,
                new PlayerSetup("Player One", playerOneDeck),
                new PlayerSetup("Player Two", playerTwoDeck),
                shuffleDecks: false
            );
        }

        public static CardInstance FindHandCard(PlayerBoard board, string cardId)
        {
            var card = board.Hand.FirstOrDefault(c => c.Definition.Id == cardId);
            Assert.That(card, Is.Not.Null, $"Expected card '{cardId}' in {board.PlayerId}'s hand.");
            return card!;
        }
    }
}
