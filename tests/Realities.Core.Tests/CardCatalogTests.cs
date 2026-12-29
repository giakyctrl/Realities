using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Serialization;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class CardCatalogTests
    {
        [Test]
        public void LoadsStarterPackWithAllFiveCardTypesAndNewMetadata()
        {
            var catalog = TestHelpers.LoadStarterCatalog();

            Assert.That(catalog.AllUniverses.Count, Is.EqualTo(4));
            Assert.That(catalog.AllCards.Count, Is.EqualTo(33));
            Assert.That(catalog.TryGetUniverse("vanguard_prime", out var vanguard), Is.True);
            Assert.That(vanguard!.DisplayName, Is.EqualTo("Terra Nova"));
            Assert.That(vanguard.TerrainName, Is.EqualTo("Piattaforma Cosmica"));
            Assert.That(vanguard.TerrainGenericBonus, Is.EqualTo(250));
            Assert.That(vanguard.TerrainWeightModifier, Is.EqualTo(-5));

            foreach (var universe in catalog.AllUniverses)
            {
                Assert.That(string.IsNullOrWhiteSpace(universe.TerrainName), Is.False);
            }

            Assert.That(
                catalog.AllCards.Count(c => c.IsUnit && !c.IsTransformForm && c.SummonCost == 0),
                Is.EqualTo(9)
            );
            Assert.That(
                catalog.AllCards.Count(c => c.IsUnit && !c.IsTransformForm && c.SummonCost == 1),
                Is.EqualTo(2)
            );
            Assert.That(
                catalog.AllCards.Count(c => c.IsUnit && !c.IsTransformForm && c.SummonCost == 2),
                Is.EqualTo(2)
            );
            Assert.That(
                catalog.AllCards.Count(c => c.IsUnit && !c.IsTransformForm && c.SummonCost == 3),
                Is.EqualTo(1)
            );
            Assert.That(
                catalog.AllCards.Count(c => c.IsUnit && !c.IsTransformForm && c.SummonCost == 4),
                Is.EqualTo(2)
            );
            Assert.That(catalog.AllCards.Count(c => c.IsTransformForm), Is.EqualTo(2));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Hero), Is.EqualTo(14));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Villain), Is.EqualTo(4));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Spell), Is.EqualTo(9));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Trap), Is.EqualTo(3));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Field), Is.EqualTo(3));

            Assert.That(catalog.TryGetCard("tr_star_spark", out var starSpark), Is.True);
            Assert.That(starSpark!.TributeValue, Is.EqualTo(2));

            foreach (var unit in catalog.AllCards.Where(c => c.IsUnit))
            {
                Assert.That(string.IsNullOrWhiteSpace(unit.Race), Is.False, unit.Id);
                Assert.That(string.IsNullOrWhiteSpace(unit.CardClass), Is.False, unit.Id);
                Assert.That(unit.Weight, Is.GreaterThanOrEqualTo(1), unit.Id);
            }
        }

        [Test]
        public void UnityStreamingAssetsStarterPackMatchesDataStarterPack()
        {
            var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (
                directory != null && !File.Exists(Path.Combine(directory.FullName, "Realities.sln"))
            )
            {
                directory = directory.Parent;
            }

            Assert.That(directory, Is.Not.Null);
            var repoRoot = directory!.FullName;
            var dataPath = Path.Combine(repoRoot, "data", "cards", "starter_pack.json");
            var unityPath = Path.Combine(
                repoRoot,
                "unity",
                "Assets",
                "StreamingAssets",
                "Cards",
                "starter_pack.json"
            );

            Assert.That(File.Exists(dataPath), Is.True);
            Assert.That(File.Exists(unityPath), Is.True);
            Assert.That(File.ReadAllText(unityPath), Is.EqualTo(File.ReadAllText(dataPath)));
        }

        [Test]
        public void RejectsDuplicateCardIdsAcrossPacks()
        {
            var path = Path.Combine(
                TestContext.CurrentContext.TestDirectory,
                "data",
                "cards",
                "starter_pack.json"
            );
            var pack = JsonCardPackLoader.LoadFromFile(path);

            var universe = new UniverseDefinition("custom_u", "Custom", "desc", "#112233");
            var duplicateCard = new CardDefinition(
                "vp_orbital_scout",
                "Duplicate",
                "custom_u",
                CardType.Hero,
                0,
                1000,
                1000,
                "Umano",
                "Test",
                30,
                null,
                "Duplicate card",
                null
            );
            var secondPack = new CardPack(
                "pack_2",
                "Second Pack",
                "0.1.0",
                new[] { universe },
                new[] { duplicateCard }
            );

            var catalog = CardCatalog.FromPacks(pack);
            Assert.Throws<InvalidOperationException>(() => catalog.RegisterPack(secondPack));
        }

        [Test]
        public void RejectsUnknownUniverseReference()
        {
            var card = new CardDefinition(
                "orphan_card",
                "Orphan",
                "missing_universe",
                CardType.Villain,
                0,
                1000,
                1000,
                "Demone",
                "Test",
                40,
                null,
                "desc",
                null
            );
            var pack = new CardPack(
                "bad_pack",
                "Bad",
                "0.1.0",
                Array.Empty<UniverseDefinition>(),
                new[] { card }
            );

            Assert.Throws<InvalidOperationException>(() => CardCatalog.FromPacks(pack));
        }

        [Test]
        public void RejectsInvalidSummonCostWeightAndNegativeStats()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CardDefinition(
                    "bad_cost_high",
                    "Bad Cost",
                    "u",
                    CardType.Hero,
                    5,
                    1000,
                    1000,
                    "Umano",
                    "Test",
                    30,
                    null,
                    "desc",
                    null
                )
            );

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CardDefinition(
                    "bad_cost_neg",
                    "Bad Cost Neg",
                    "u",
                    CardType.Hero,
                    -1,
                    1000,
                    1000,
                    "Umano",
                    "Test",
                    30,
                    null,
                    "desc",
                    null
                )
            );

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CardDefinition(
                    "bad_weight",
                    "Bad Weight",
                    "u",
                    CardType.Hero,
                    0,
                    1000,
                    1000,
                    "Umano",
                    "Test",
                    0,
                    null,
                    "desc",
                    null
                )
            );

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CardDefinition(
                    "bad_atk",
                    "Bad ATK",
                    "u",
                    CardType.Hero,
                    0,
                    -100,
                    1000,
                    "Umano",
                    "Test",
                    30,
                    null,
                    "desc",
                    null
                )
            );
        }

        [Test]
        public void RejectsMalformedJsonAndMissingFields()
        {
            Assert.Throws<FormatException>(() =>
                JsonCardPackLoader.LoadFromJson("{ not valid json")
            );
            Assert.Throws<FormatException>(() => JsonCardPackLoader.LoadFromJson("   "));
            Assert.Throws<FormatException>(() =>
                JsonCardPackLoader.LoadFromJson(@"{ ""packId"": ""p1"", ""name"": ""Pack 1"" }")
            );
        }
    }
}
