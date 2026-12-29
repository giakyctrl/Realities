using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class CombatAndVictoryTests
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
                enforceDeckSize: true
            );
        }

        [Test]
        public void FirstTurnStartsInDrawPhaseAndSkipsBattlePhase()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 6);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);

            Assert.That(engine.TurnNumber, Is.EqualTo(1));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));
            Assert.That(engine.GetBoard(PlayerId.PlayerOne).Hand.Count, Is.EqualTo(4));

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main));
            Assert.That(engine.GetBoard(PlayerId.PlayerOne).Hand.Count, Is.EqualTo(5));

            var battleTurn1 = engine.EnterBattlePhase(PlayerId.PlayerOne);
            Assert.That(battleTurn1.Success, Is.False);
            Assert.That(
                battleTurn1.ErrorCode,
                Is.EqualTo(ActionErrorCode.BattleNotAllowedOnFirstTurn)
            );

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));
        }

        [Test]
        public void ActiveVsActiveUsesWeightPrecedenceAndStanceHalving()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer", // 1700/1200 W:55 -> vanguard_prime: 1950 ATK / 600 DEF / W:50
                "tr_elastic_jester",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone", // 1400/900 W:32 -> abyssal_forge: 1800 ATK / 350 DEF / W:42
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
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1950));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(600));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(50));
            engine.EndTurn(PlayerId.PlayerOne);

            // Ember Drone (W:42) is LIGHTER than Solar Lancer (W:50) -> strikes first: 1800 > 600 DEF -> destroys Lancer!
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                0
            );
            Assert.That(p2.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1800));
            Assert.That(p2.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(350));
            Assert.That(p2.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(42));

            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);
            Assert.That(p1.GetActiveCharacter(0), Is.Null);
            Assert.That(p2.GetActiveCharacter(0), Is.Not.Null);
            Assert.That(p1.LifePoints, Is.EqualTo(2800)); // 4000 - (1800 - 600)
            var secondAttack = engine.DeclareAttack(PlayerId.PlayerTwo, 0, null);
            Assert.That(secondAttack.Success, Is.False);
            Assert.That(secondAttack.ErrorCode, Is.EqualTo(ActionErrorCode.AlreadyAttacked));
        }

        [Test]
        public void AttackVsFaceDownTankFlipsSurvivesAndCounterStrikesWithHalvedAttack()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "nc_clockwork_warden", // 1000/2000 W:58 -> Tank noir_citadel: 500 ATK / 2350 DEF
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone", // 1800 ATK / 350 DEF / W:42 on abyssal_forge
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "nc_clockwork_warden").InstanceId,
                0,
                BattlePosition.FaceDownDefense
            );
            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                0
            );
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);

            // Warden flips FaceUpDefense (2350 DEF >= 1800 ATK), survives, counter-strikes with halved 500 ATK > 350 DEF!
            Assert.That(p1.GetActiveCharacter(0), Is.Not.Null);
            Assert.That(
                p1.GetActiveCharacter(0)!.Position,
                Is.EqualTo(BattlePosition.FaceUpDefense)
            );
            Assert.That(p2.GetActiveCharacter(0), Is.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3850)); // 4000 - (500 - 350)
            Assert.That(engine.EventLog.OfType<PositionChangedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void DirectAttackSucceedsEvenWhenOpponentHasBenchAndDepletingLifePointsEndsDuel()
        {
            var shortRules = new DuelRules(
                startingLifePoints: 1500,
                activeZoneCount: 2,
                benchZoneCount: 4,
                trapZoneCount: 2,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 36,
                enforceDeckSize: true
            );

            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 8);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, shortRules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(PlayerId.PlayerOne, p1.Hand[0].InstanceId, 0);
            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToBench(PlayerId.PlayerTwo, p2.Hand[0].InstanceId, 0);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            var attack = engine.DeclareAttack(PlayerId.PlayerOne, 0, null);
            Assert.That(attack.Success, Is.True);
            Assert.That(engine.Status, Is.EqualTo(DuelStatus.Finished));
            Assert.That(engine.Winner, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(engine.WinReason, Is.EqualTo(WinReason.LifePointsDepleted));
            Assert.That(p2.LifePoints, Is.EqualTo(0));
            Assert.That(engine.EventLog.OfType<DuelEndedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void PromoteFromBenchMovesCharacterToEmptyActiveWithoutUsingNormalSummon()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 8);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(PlayerId.PlayerOne, p1.Hand[0].InstanceId, 1);
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(engine.PromoteFromBench(PlayerId.PlayerOne, 1).Success, Is.True);
            Assert.That(p1.GetActiveCharacter(0), Is.Not.Null);
            Assert.That(p1.GetBenchCharacter(1), Is.Null);
            Assert.That(p1.NormalSummonsUsedThisTurn, Is.EqualTo(0));
            Assert.That(p1.SwitchesUsedThisTurn, Is.EqualTo(0));
            Assert.That(engine.EventLog.OfType<CharacterPromotedEvent>().Count(), Is.EqualTo(1));

            Assert.That(
                engine.SummonToBench(PlayerId.PlayerOne, p1.Hand[0].InstanceId, 0).Success,
                Is.True
            );
        }
    }
}
