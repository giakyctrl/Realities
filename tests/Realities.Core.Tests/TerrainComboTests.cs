using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class TerrainComboTests
    {
        private CardCatalog _catalog = null!;
        private DuelRules _rules = null!;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestHelpers.LoadStarterCatalog();
            _rules = new DuelRules(
                startingLifePoints: 4000,
                activeZoneCount: 2,
                benchZoneCount: 4,
                trapZoneCount: 2,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 36,
                enforceDeckSize: true,
                terrainResonanceGenericBonus: 200
            );
        }

        [Test]
        public void SummoningOnNeutralTileTerraformsAndGrantsGenericAndWeightBonus()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerOne);

            var lancer = TestHelpers.FindHandCard(p1, "vp_solar_lancer");
            Assert.That(
                engine.SummonToActive(PlayerId.PlayerOne, lancer.InstanceId, 0).Success,
                Is.True
            );

            Assert.That(p1.ActiveTerrains[0], Is.EqualTo("vanguard_prime"));
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainAffinity, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainResonance, Is.False);
            Assert.That(p1.GetActiveCharacter(0)!.TerrainGenericBonus, Is.EqualTo(250));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1950));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(50)); // 55 - 5
            Assert.That(engine.EventLog.OfType<TileTerrainChangedEvent>().Count(), Is.EqualTo(1));
            Assert.That(engine.EventLog.OfType<TerrainComboUpdatedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void SwitchingCharacterToMismatchedTerrainRemovesBonusAndMatchingRestoresIt()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "af_ember_drone",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "af_ember_drone").InstanceId,
                0
            );
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(1800));
            Assert.That(p1.GetBenchCharacter(0)!.CurrentDefense, Is.EqualTo(800)); // Bench not halved: 900 - 100

            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0, 0).Success, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainAffinity, Is.False);
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1400));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(450)); // Active Attack halved!
            Assert.That(p1.GetBenchCharacter(0)!.HasTerrainAffinity, Is.False);
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(1700));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0, 0).Success, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainAffinity, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1950));
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(1800));
        }

        [Test]
        public void TerrainResonanceGrantsExtraGenericBonusWhenBenchSharesSameBiome()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "vp_orbital_scout",
                "nc_alley_sleuth",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1950));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                1
            );

            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainResonance, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.TerrainGenericBonus, Is.EqualTo(450)); // 250 + 200 resonance
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2150));
        }

        [Test]
        public void TributeSummonOverwritesExistingTerrainWithBossUniverse()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "af_magma_breaker", // Cost 2 Villain abyssal_forge
                "tr_star_spark", // TributeValue = 2!
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 10);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "tr_star_spark").InstanceId,
                0
            );
            Assert.That(p1.ActiveTerrains[0], Is.EqualTo("toon_rift"));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            var breaker = TestHelpers.FindHandCard(p1, "af_magma_breaker");
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        breaker.InstanceId,
                        0,
                        BattlePosition.FaceUpAttack,
                        new[] { FieldSlot.Active(0) }
                    )
                    .Success,
                Is.True
            );

            Assert.That(p1.ActiveTerrains[0], Is.EqualTo("abyssal_forge"));
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainAffinity, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2750)); // 2350 + 400
            Assert.That(p1.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(850)); // 1900/2 - 100
        }

        [Test]
        public void TerraformSpellTransformsEmptyOrOccupiedSlotAndTriggersCombo()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "sp_magma_eruption",
                "sp_orbital_beacon",
                "vp_solar_lancer",
                "vp_orbital_scout",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);

            var beacon = TestHelpers.FindHandCard(p1, "sp_orbital_beacon");
            Assert.That(
                engine
                    .ActivateSpell(PlayerId.PlayerOne, beacon.InstanceId, FieldSlot.Bench(0))
                    .Success,
                Is.True
            );
            Assert.That(p1.GetTerrain(FieldSlot.Bench(0)), Is.EqualTo("vanguard_prime"));

            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainResonance, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2150));

            var eruption = TestHelpers.FindHandCard(p1, "sp_magma_eruption");
            Assert.That(
                engine
                    .ActivateSpell(PlayerId.PlayerOne, eruption.InstanceId, FieldSlot.Active(0))
                    .Success,
                Is.True
            );
            Assert.That(p1.ActiveTerrains[0], Is.EqualTo("abyssal_forge"));
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainAffinity, Is.False);
            Assert.That(p1.GetActiveCharacter(0)!.HasTerrainResonance, Is.False);
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1700));
            Assert.That(p2.LifePoints, Is.EqualTo(3700));
        }
    }
}
