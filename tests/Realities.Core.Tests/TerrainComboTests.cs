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
                benchZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
                enforceDeckSize: true,
                terrainResonanceAttackBonus: 200
            );
        }

        [Test]
        public void SummoningOnNeutralTileTerraformsAndGrantsUniverseBonus()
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
                engine.SummonToActive(PlayerId.PlayerOne, lancer.InstanceId).Success,
                Is.True
            );

            Assert.That(p1.ActiveTerrain, Is.EqualTo("vanguard_prime"));
            Assert.That(p1.ActiveCharacter!.HasTerrainAffinity, Is.True);
            Assert.That(p1.ActiveCharacter.HasTerrainResonance, Is.False);
            Assert.That(p1.ActiveCharacter.TerrainAttackBonus, Is.EqualTo(300));
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2000));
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
                "vp_solar_lancer", // vanguard_prime (+300 ATK)
                "af_ember_drone", // abyssal_forge (+400 ATK, -100 DEF)
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId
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
            Assert.That(p1.GetBenchCharacter(0)!.CurrentDefense, Is.EqualTo(800));

            // Swap onto each other's terrain: bonuses vanish!
            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0).Success, Is.True);
            Assert.That(p1.ActiveCharacter!.HasTerrainAffinity, Is.False);
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(1400));
            Assert.That(p1.ActiveCharacter.CurrentDefense, Is.EqualTo(900));
            Assert.That(p1.GetBenchCharacter(0)!.HasTerrainAffinity, Is.False);
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(1700));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            // Swap back: bonuses return!
            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0).Success, Is.True);
            Assert.That(p1.ActiveCharacter!.HasTerrainAffinity, Is.True);
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2000));
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(1800));
        }

        [Test]
        public void TerrainResonanceGrantsExtraActiveAttackWhenBenchSharesSameBiome()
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
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId
            );
            Assert.That(p1.ActiveCharacter!.CurrentAttack, Is.EqualTo(2000)); // +300 affinity only

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                1
            );

            Assert.That(p1.ActiveCharacter.HasTerrainResonance, Is.True);
            Assert.That(p1.ActiveCharacter.TerrainAttackBonus, Is.EqualTo(500)); // +300 affinity + 200 resonance
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2200));
        }

        [Test]
        public void TributeSummonOverwritesExistingTerrainWithBossUniverse()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "af_magma_breaker", // Lv 6 abyssal_forge (1 tribute)
                "vp_orbital_scout",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 10);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId
            );
            Assert.That(p1.ActiveTerrain, Is.EqualTo("vanguard_prime"));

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
                        BattlePosition.FaceUpAttack,
                        new[] { FieldSlot.Active }
                    )
                    .Success,
                Is.True
            );

            Assert.That(p1.ActiveTerrain, Is.EqualTo("abyssal_forge"));
            Assert.That(p1.ActiveCharacter!.HasTerrainAffinity, Is.True);
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2750)); // 2350 + 400
            Assert.That(p1.ActiveCharacter.CurrentDefense, Is.EqualTo(1800)); // 1900 - 100
        }

        [Test]
        public void TerraformSpellTransformsEmptyOrOccupiedSlotAndTriggersCombo()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "sp_magma_eruption", // Terraform abyssal_forge + 300 damage
                "sp_orbital_beacon", // Terraform vanguard_prime + draw 1
                "vp_solar_lancer",
                "vp_orbital_scout",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);

            // Terraform EMPTY Bench[0] to vanguard_prime before summoning!
            var beacon = TestHelpers.FindHandCard(p1, "sp_orbital_beacon");
            Assert.That(
                engine
                    .ActivateSpell(PlayerId.PlayerOne, beacon.InstanceId, FieldSlot.Bench(0))
                    .Success,
                Is.True
            );
            Assert.That(p1.GetTerrain(FieldSlot.Bench(0)), Is.EqualTo("vanguard_prime"));

            // Summon Solar Lancer to Active (vanguard_prime) -> immediately gets Resonance from Bench[0]!
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId
            );
            Assert.That(p1.ActiveCharacter!.HasTerrainResonance, Is.True);
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2200));

            // Overwrite Active terrain to abyssal_forge -> loses affinity and resonance, deals 300 damage!
            var eruption = TestHelpers.FindHandCard(p1, "sp_magma_eruption");
            Assert.That(
                engine
                    .ActivateSpell(PlayerId.PlayerOne, eruption.InstanceId, FieldSlot.Active)
                    .Success,
                Is.True
            );
            Assert.That(p1.ActiveTerrain, Is.EqualTo("abyssal_forge"));
            Assert.That(p1.ActiveCharacter.HasTerrainAffinity, Is.False);
            Assert.That(p1.ActiveCharacter.HasTerrainResonance, Is.False);
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(1700));
            Assert.That(p2.LifePoints, Is.EqualTo(3700));
        }
    }
}
