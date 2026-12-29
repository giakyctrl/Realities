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
                characterZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
                enforceDeckSize: true
            );
        }

        [Test]
        public void FirstTurnSkipsDrawAndBattlePhase()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 6);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);

            Assert.That(engine.TurnNumber, Is.EqualTo(1));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main1));
            Assert.That(engine.GetBoard(PlayerId.PlayerOne).Hand.Count, Is.EqualTo(4));

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));
        }

        [Test]
        public void AttackVsAttackResolvesWinTieAndRecoil()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer", // 1700 ATK
                "af_ember_drone", // 1400 ATK
                "tr_elastic_jester", // 1100 ATK
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone", // 1400 ATK
                "af_ember_drone", // 1400 ATK
                "af_basalt_raider", // 1650 ATK
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // Turn 1: P1 summons 1700 ATK
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 2: P2 summons 1400 ATK and loses against 1700 ATK (300 recoil)
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.AdvancePhase(PlayerId.PlayerTwo); // Battle
            var blockedDirect = engine.DeclareAttack(PlayerId.PlayerTwo, 0, null);
            Assert.That(blockedDirect.Success, Is.False);
            Assert.That(blockedDirect.ErrorCode, Is.EqualTo(ActionErrorCode.DirectAttackBlocked));

            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);
            Assert.That(p2.GetCharacter(0), Is.Null);
            Assert.That(p1.GetCharacter(0), Is.Not.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3700));
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 3: P1 attacks directly for 1700 and cannot attack twice
            engine.AdvancePhase(PlayerId.PlayerOne); // Battle
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne, 0, null).Success, Is.True);
            Assert.That(p2.LifePoints, Is.EqualTo(2000));
            var secondAttack = engine.DeclareAttack(PlayerId.PlayerOne, 0, null);
            Assert.That(secondAttack.Success, Is.False);
            Assert.That(secondAttack.ErrorCode, Is.EqualTo(ActionErrorCode.AlreadyAttacked));
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 4: P2 summons 1650 ATK (Wait: P1 still has 1700), P1 ends, P2 ends -> test mutual destruction
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_basalt_raider").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 5: P1 destroys 1650 with 1700 (50 damage)
            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne, 0, 0).Success, Is.True);
            Assert.That(p2.LifePoints, Is.EqualTo(1950));
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 6: P2 summons 1400, P1 will trade 1400 vs 1400 on Turn 7
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "af_ember_drone").InstanceId,
                        1
                    )
                    .Success,
                Is.True
            );
            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne, 1, 0).Success, Is.True);
            Assert.That(p1.GetCharacter(1), Is.Null);
            Assert.That(p2.GetCharacter(0), Is.Null);
            Assert.That(p1.LifePoints, Is.EqualTo(4000));
            Assert.That(p2.LifePoints, Is.EqualTo(1950));
        }

        [Test]
        public void AttackVsFaceDownDefenseFlipsAndAppliesRecoilOrDestroysWithoutDamage()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer", // 1700 ATK
                "nc_clockwork_warden", // 2000 DEF
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone", // 1400 ATK
                "nc_clockwork_warden", // 2000 DEF
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // P1 sets Clockwork Warden (2000 DEF) face-down
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "nc_clockwork_warden").InstanceId,
                        0,
                        BattlePosition.FaceDownDefense
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);

            // P2 summons Ember Drone (1400 ATK) and attacks face-down 2000 DEF -> flips + 600 recoil
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo, 0, 0).Success, Is.True);
            Assert.That(p1.GetCharacter(0)!.Position, Is.EqualTo(BattlePosition.FaceUpDefense));
            Assert.That(p2.LifePoints, Is.EqualTo(3400));
            Assert.That(engine.EventLog.OfType<PositionChangedEvent>().Count(), Is.EqualTo(1));
            engine.EndTurn(PlayerId.PlayerTwo);

            // P1 changes Clockwork Warden to FaceUpAttack (allowed after summoning turn)
            Assert.That(
                engine.ChangePosition(PlayerId.PlayerOne, 0, BattlePosition.FaceUpAttack).Success,
                Is.True
            );
            var changeTwice = engine.ChangePosition(
                PlayerId.PlayerOne,
                0,
                BattlePosition.FaceUpDefense
            );
            Assert.That(changeTwice.Success, Is.False);
            Assert.That(changeTwice.ErrorCode, Is.EqualTo(ActionErrorCode.PositionAlreadyChanged));

            // P1 summons Solar Lancer (1700 ATK) and cannot change position on same turn
            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                        1
                    )
                    .Success,
                Is.True
            );
            var sameTurnChange = engine.ChangePosition(
                PlayerId.PlayerOne,
                1,
                BattlePosition.FaceUpDefense
            );
            Assert.That(sameTurnChange.Success, Is.False);
            Assert.That(
                sameTurnChange.ErrorCode,
                Is.EqualTo(ActionErrorCode.CannotChangePositionSameTurn)
            );

            // P1 destroys Ember Drone (900 DEF) via Solar Lancer -> Wait, Ember Drone is in FaceUpAttack; test DEF kill on P2 turn 4
            engine.EndTurn(PlayerId.PlayerOne);
            Assert.That(
                engine.ChangePosition(PlayerId.PlayerTwo, 0, BattlePosition.FaceUpDefense).Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne, 1, 0).Success, Is.True);
            Assert.That(p2.GetCharacter(0), Is.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3400)); // 0 LP damage against defense position
        }

        [Test]
        public void DirectAttackDepletingLifePointsEndsDuel()
        {
            var shortRules = new DuelRules(
                startingLifePoints: 1500,
                characterZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
                enforceDeckSize: true
            );

            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 6);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, shortRules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.NormalSummon(PlayerId.PlayerOne, p1.Hand[0].InstanceId, 0);
            engine.EndTurn(PlayerId.PlayerOne);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.AdvancePhase(PlayerId.PlayerOne); // Battle on Turn 3
            var attack = engine.DeclareAttack(PlayerId.PlayerOne, 0, null);
            Assert.That(attack.Success, Is.True);
            Assert.That(engine.Status, Is.EqualTo(DuelStatus.Finished));
            Assert.That(engine.Winner, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(engine.WinReason, Is.EqualTo(WinReason.LifePointsDepleted));
            Assert.That(engine.GetBoard(PlayerId.PlayerTwo).LifePoints, Is.EqualTo(0));
            Assert.That(engine.EventLog.OfType<DuelEndedEvent>().Count(), Is.EqualTo(1));
        }
    }
}
