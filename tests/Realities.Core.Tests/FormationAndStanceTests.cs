using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class FormationAndStanceTests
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
        public void CostFourRequiresBothActivesAndTwoBenchUnits()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "af_monolith_titan", // Cost 4
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 12);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            // Summon Active[0], Active[1], Bench[0], Bench[1] over turns
            SummonNextTurn(engine, p1, "vp_orbital_scout", FieldSlot.Active(0));
            SummonNextTurn(engine, p1, "vp_solar_lancer", FieldSlot.Active(1));
            SummonNextTurn(engine, p1, "tr_elastic_jester", FieldSlot.Bench(0));
            SummonNextTurn(engine, p1, "nc_alley_sleuth", FieldSlot.Bench(1));

            // Next turn draw and attempt Cost 4 with only 1 Active + 2 Bench -> rejected!
            engine.DrawCard(PlayerId.PlayerOne);
            var titan = TestHelpers.FindHandCard(p1, "af_monolith_titan");

            var onlyOneActive = engine.SummonToActive(
                PlayerId.PlayerOne,
                titan.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active(0), FieldSlot.Bench(0), FieldSlot.Bench(1) }
            );
            Assert.That(onlyOneActive.Success, Is.False);
            Assert.That(
                onlyOneActive.ErrorCode,
                Is.EqualTo(ActionErrorCode.CostFourRequiresBothActivesAndTwoBench)
            );

            // Attempt with 2 Active + 1 Bench -> rejected!
            var onlyOneBench = engine.SummonToActive(
                PlayerId.PlayerOne,
                titan.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active(0), FieldSlot.Active(1), FieldSlot.Bench(0) }
            );
            Assert.That(onlyOneBench.Success, Is.False);
            Assert.That(
                onlyOneBench.ErrorCode,
                Is.EqualTo(ActionErrorCode.CostFourRequiresBothActivesAndTwoBench)
            );

            // Succeed with BOTH Active slots + 2 Bench slots!
            var ok = engine.SummonToActive(
                PlayerId.PlayerOne,
                titan.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[]
                {
                    FieldSlot.Active(0),
                    FieldSlot.Active(1),
                    FieldSlot.Bench(0),
                    FieldSlot.Bench(1),
                }
            );
            Assert.That(ok.Success, Is.True);
            Assert.That(
                p1.GetActiveCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("af_monolith_titan")
            );
            Assert.That(p1.Graveyard.Count, Is.EqualTo(4));
        }

        [Test]
        public void GenericBonusFollowsStanceWhileExplicitModifiersStayOnTargetStat()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "sp_overclock_surge", // +600 explicit ATK
                "vp_orbital_scout",
                "vp_solar_lancer", // 1700 ATK / 1200 DEF, vanguard_prime (+250 GEN)
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0,
                BattlePosition.FaceUpAttack
            );
            engine.ActivateSpell(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "sp_overclock_surge").InstanceId,
                FieldSlot.Active(0)
            );

            // Attack stance: ATK = 1700 + 250(GEN) + 600(EXP) = 2550; DEF = 1200 / 2 = 600
            var unit = p1.GetActiveCharacter(0)!;
            Assert.That(unit.CurrentAttack, Is.EqualTo(2550));
            Assert.That(unit.CurrentDefense, Is.EqualTo(600));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            // Switch to Tank stance: ATK = 1700 / 2 + 600(EXP) = 1450; DEF = 1200 + 250(GEN) = 1450
            Assert.That(
                engine
                    .ChangePosition(
                        PlayerId.PlayerOne,
                        FieldSlot.Active(0),
                        BattlePosition.FaceUpDefense
                    )
                    .Success,
                Is.True
            );
            Assert.That(unit.CurrentAttack, Is.EqualTo(1450));
            Assert.That(unit.CurrentDefense, Is.EqualTo(1450));
        }

        [Test]
        public void ActiveFormationStatesAndTankShieldsAttackerBehindIt()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "nc_clockwork_warden",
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

            Assert.That(p1.GetActiveFormation(), Is.EqualTo(ActiveFormation.Empty));

            // Turn 1: P1 summons Tank in Active[0]
            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "nc_clockwork_warden").InstanceId,
                0,
                BattlePosition.FaceUpDefense
            );
            Assert.That(p1.GetActiveFormation(), Is.EqualTo(ActiveFormation.SingleTank));
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 2: P2 summons Attacker in Active[0]
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToActive(
                PlayerId.PlayerTwo,
                TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                0,
                BattlePosition.FaceUpAttack
            );
            Assert.That(p2.GetActiveFormation(), Is.EqualTo(ActiveFormation.SingleAttacker));
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 3: P1 summons Attacker in Active[1] -> TankShieldingAttacker!
            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                1,
                BattlePosition.FaceUpAttack
            );
            Assert.That(p1.GetActiveFormation(), Is.EqualTo(ActiveFormation.TankShieldingAttacker));
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 4: P2 tries to bypass Tank and target Active[1] directly -> TargetBlockedByTank!
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            var blocked = engine.DeclareAttack(PlayerId.PlayerTwo, 0, 1);
            Assert.That(blocked.Success, Is.False);
            Assert.That(blocked.ErrorCode, Is.EqualTo(ActionErrorCode.TargetBlockedByTank));
        }

        private static void SummonNextTurn(
            DuelEngine engine,
            PlayerBoard p1,
            string cardId,
            FieldSlot slot
        )
        {
            engine.DrawCard(PlayerId.PlayerOne);
            var card = TestHelpers.FindHandCard(p1, cardId);
            Assert.That(
                engine.SummonCharacter(PlayerId.PlayerOne, card.InstanceId, slot).Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
        }
    }
}
