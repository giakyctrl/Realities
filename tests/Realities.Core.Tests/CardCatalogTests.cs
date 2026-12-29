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
        public void LoadsStarterPackWithExpectedUniversesAndCards()
        {
            var catalog = TestHelpers.LoadStarterCatalog();

            Assert.That(catalog.AllUniverses.Count, Is.EqualTo(4));
            Assert.That(catalog.AllCards.Count, Is.EqualTo(26));
            Assert.That(catalog.TryGetUniverse("vanguard_prime", out var vanguard), Is.True);
            Assert.That(vanguard!.DisplayName, Is.EqualTo("Terra Nova"));
            Assert.That(vanguard.TerrainName, Is.EqualTo("Piattaforma Cosmica"));
            Assert.That(vanguard.TerrainAttackBonus, Is.EqualTo(300));

            foreach (var universe in catalog.AllUniverses)
            {
                Assert.That(string.IsNullOrWhiteSpace(universe.TerrainName), Is.False);
            }

            Assert.That(
                catalog.AllCards.Count(c =>
                    c.CardType == CardType.Character && !c.IsTransformForm && c.Level <= 4
                ),
                Is.EqualTo(9)
            );
            Assert.That(
                catalog.AllCards.Count(c =>
                    c.CardType == CardType.Character
                    && !c.IsTransformForm
                    && c.Level >= 5
                    && c.Level <= 6
                ),
                Is.EqualTo(4)
            );
            Assert.That(
                catalog.AllCards.Count(c =>
                    c.CardType == CardType.Character && !c.IsTransformForm && c.Level >= 7
                ),
                Is.EqualTo(3)
            );
            Assert.That(catalog.AllCards.Count(c => c.IsTransformForm), Is.EqualTo(2));
            Assert.That(catalog.AllCards.Count(c => c.CardType == CardType.Spell), Is.EqualTo(8));

            Assert.That(catalog.TryGetCard("tr_ink_courier", out var leo), Is.True);
            Assert.That(leo!.TransformOptionIds.Count, Is.EqualTo(2));

            var vanguardCards = catalog.GetCardsByUniverse("vanguard_prime");
            Assert.That(vanguardCards.Count, Is.GreaterThanOrEqualTo(4));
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

            Assert.That(
                directory,
                Is.Not.Null,
                "Could not locate repository root (Realities.sln)."
            );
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

            Assert.That(File.Exists(dataPath), Is.True, $"Missing {dataPath}");
            Assert.That(File.Exists(unityPath), Is.True, $"Missing {unityPath}");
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
                CardType.Character,
                3,
                1000,
                1000,
                null,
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
                CardType.Character,
                3,
                1000,
                1000,
                null,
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
        public void RejectsInvalidCharacterLevelAndNegativeStats()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new CardDefinition(
                    "bad_level",
                    "Bad Level",
                    "u",
                    CardType.Character,
                    0,
                    1000,
                    1000,
                    null,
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
                    CardType.Character,
                    4,
                    -100,
                    1000,
                    null,
                    null,
                    "desc",
                    null
                )
            );
        }

        [Test]
        public void RejectsMalformedJson()
        {
            Assert.Throws<FormatException>(() =>
                JsonCardPackLoader.LoadFromJson("{ not valid json")
            );
            Assert.Throws<FormatException>(() => JsonCardPackLoader.LoadFromJson("   "));
        }

        [Test]
        public void RejectsMissingRequiredJsonFields()
        {
            var json = @"{ ""packId"": ""p1"", ""name"": ""Pack 1"" }";
            Assert.Throws<FormatException>(() => JsonCardPackLoader.LoadFromJson(json));
        }
    }
}
