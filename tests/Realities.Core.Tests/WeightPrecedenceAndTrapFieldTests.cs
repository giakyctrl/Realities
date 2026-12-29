using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class WeightPrecedenceAndTrapFieldTests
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
                startingHandSize: 5,
                enforceDeckSize: false
            );
        }

        [Test]
        public void LighterDefenderStrikesFirstAndDestroysHeavierAttackerBeforeItHits()
        {
            // P1: Raggio Scarlatto (1200/1600, W:20) in Attack on noir_citadel -> 1400 ATK / 950 DEF / W:20
            // P2: Ferro Vermiglio (1700/1200, W:55) in Attack on vanguard_prime -> 1950 ATK / 600 DEF / W:50
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "nc_alley_sleuth").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "vp_solar_lancer").InstanceId,
                0
            );
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);

            var atkEvent = engine.EventLog.OfType<AttackDeclaredEvent>().Last();
            Assert.That(atkEvent.DefenderStruckFirst, Is.True);
            Assert.That(p2.GetActiveCharacter(0), Is.Null); // Destroyed by faster defender (1400 > 600)!
            Assert.That(p1.GetActiveCharacter(0), Is.Not.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3200)); // 4000 - (1400 - 600)
        }

        [Test]
        public void FieldCardAppliesContinuousModifiersAndReplacesPreviousField()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "fd_abyssal_caldera",
                "fd_gravity_sanctum",
                "vp_solar_lancer",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            engine.ActivateFieldCard(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "fd_gravity_sanctum").InstanceId
            );
            // 1700 + 250(terrain GEN) + 250(field GEN) = 2200 ATK, Weight 55 - 5 - 20 = 30
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2200));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(30));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            // Replace with Caldera Abissale (+350 ATK friendly, +30 Weight enemy!)
            engine.ActivateFieldCard(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "fd_abyssal_caldera").InstanceId
            );
            Assert.That(
                p1.Graveyard.Select(c => c.Definition.Id),
                Contains.Item("fd_gravity_sanctum")
            );
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2300)); // 1700 + 250 + 350
            Assert.That(p2.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(72)); // 32 + 10(terrain) + 30(field)
        }

        [Test]
        public void LeadSnareTrapFlipsWeightPrecedenceMidAttack()
        {
            // P1: Ferro Vermiglio (1950 ATK / 600 DEF / W:50) + armed tp_lead_snare (+50 W, -300 ATK on attacker)
            // P2: Tessitore Urbano (1550 ATK / 550 DEF / W:23) attacks -> snared to 1250 ATK / W:73!
            // P1 now strikes FIRST (W:50 < W:73): 1950 > 550 -> destroys P2!
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "tp_lead_snare",
                "vp_solar_lancer",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(
                engine
                    .SetTrap(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "tp_lead_snare").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "vp_orbital_scout").InstanceId,
                0
            );
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);

            Assert.That(engine.EventLog.OfType<TrapTriggeredEvent>().Count(), Is.EqualTo(1));
            var atkEvent = engine.EventLog.OfType<AttackDeclaredEvent>().Last();
            Assert.That(atkEvent.DefenderStruckFirst, Is.True);
            Assert.That(atkEvent.AttackerWeight, Is.EqualTo(73)); // 23 + 50 from trap!
            Assert.That(p2.GetActiveCharacter(0), Is.Null);
            Assert.That(p1.GetActiveCharacter(0), Is.Not.Null);
        }

        [Test]
        public void FeatherFluxSpellReducesWeightAndGrantsExplicitAttack()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "sp_feather_flux",
                "vp_solar_lancer",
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
            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_feather_flux").InstanceId,
                        FieldSlot.Active(0)
                    )
                    .Success,
                Is.True
            );
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(15)); // 55 - 5 - 35
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2150)); // 1700 + 250 + 200
        }

        [Test]
        public void RiftAmbushTrapTriggersOnOpponentFaceUpSummon()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "tp_rift_ambush",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SetTrap(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "tp_rift_ambush").InstanceId
            );
            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "vp_orbital_scout").InstanceId,
                0
            );

            Assert.That(engine.EventLog.OfType<TrapTriggeredEvent>().Count(), Is.EqualTo(1));
            Assert.That(p2.LifePoints, Is.EqualTo(3600));
            Assert.That(p2.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(48)); // 28 - 5 + 25
        }
    }
}
