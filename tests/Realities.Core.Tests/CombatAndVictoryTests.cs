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
                benchZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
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
        public void ActiveVsActiveResolvesWinTieAndRecoil()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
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
                "af_ember_drone",
                "af_ember_drone", // 1800 ATK on abyssal_forge
                "af_ember_drone", // 1800 ATK on abyssal_forge
                "vp_orbital_scout", // 1300 ATK on abyssal_forge (mismatched terrain)
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // Turn 1: P1 draws and puts Solar Lancer in Active (vanguard_prime: 2000 ATK)
            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 2: P2 summons Ember Drone in Active (abyssal_forge: 1800 ATK) and loses to 2000 ATK (200 recoil)
            engine.DrawCard(PlayerId.PlayerTwo);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.EnterBattlePhase(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(p2.ActiveCharacter, Is.Null);
            Assert.That(p1.ActiveCharacter, Is.Not.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3800));
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 3: P1 attacks directly for 2000 and cannot attack twice
            engine.DrawCard(PlayerId.PlayerOne);
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(p2.LifePoints, Is.EqualTo(1800));
            var secondAttack = engine.DeclareAttack(PlayerId.PlayerOne);
            Assert.That(secondAttack.Success, Is.False);
            Assert.That(secondAttack.ErrorCode, Is.EqualTo(ActionErrorCode.AlreadyAttacked));
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 4: P2 summons Orbital Scout onto abyssal_forge (mismatched terrain -> 1300 ATK)
            engine.DrawCard(PlayerId.PlayerTwo);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "vp_orbital_scout").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 5: P1 destroys 1300 with 2000 (700 damage)
            engine.DrawCard(PlayerId.PlayerOne);
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(p2.LifePoints, Is.EqualTo(1100));
            Assert.That(p2.ActiveCharacter, Is.Null);
            engine.EndTurn(PlayerId.PlayerOne);

            // Turn 6: P2 summons Ember Drone in Active (abyssal_forge -> 1800 ATK)
            engine.DrawCard(PlayerId.PlayerTwo);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 7: P1 summons Ember Drone to Bench (abyssal_forge -> 1800 ATK), switches onto vanguard_prime Active (1400) — Wait: use second scout? No, test Active(1400) vs Active(1800) recoil!
            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(
                engine
                    .SummonToBench(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "af_ember_drone").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0).Success, Is.True);
            Assert.That(p1.ActiveCharacter!.CurrentAttack, Is.EqualTo(1400)); // off-biome on vanguard_prime
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(p1.ActiveCharacter, Is.Null); // 1400 < 1800
            Assert.That(p2.ActiveCharacter, Is.Not.Null);
            Assert.That(p1.GetBenchCharacter(0)!.Card.Definition.Id, Is.EqualTo("vp_solar_lancer"));
            Assert.That(p1.LifePoints, Is.EqualTo(3600)); // 400 recoil
            Assert.That(p2.LifePoints, Is.EqualTo(1100));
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
                "vp_solar_lancer", // 1700 base ATK
                "nc_clockwork_warden", // 2300 DEF on noir_citadel
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.BuildDeck(
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone",
                "af_ember_drone", // 1800 ATK / 800 DEF on abyssal_forge
                "nc_clockwork_warden",
                "af_ember_drone"
            );

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // P1 sets Clockwork Warden face-down as Active (noir_citadel -> 2300 DEF)
            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "nc_clockwork_warden").InstanceId,
                        BattlePosition.FaceDownDefense
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);

            // P2 summons Ember Drone (abyssal_forge -> 1800 ATK) and attacks face-down 2300 DEF -> flips + 500 recoil
            engine.DrawCard(PlayerId.PlayerTwo);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerTwo,
                        TestHelpers.FindHandCard(p2, "af_ember_drone").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(p1.ActiveCharacter!.Position, Is.EqualTo(BattlePosition.FaceUpDefense));
            Assert.That(p2.LifePoints, Is.EqualTo(3500));
            Assert.That(engine.EventLog.OfType<PositionChangedEvent>().Count(), Is.EqualTo(1));
            engine.EndTurn(PlayerId.PlayerTwo);

            // P1 changes Clockwork Warden to FaceUpAttack (allowed after summoning turn)
            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(
                engine
                    .ChangePosition(
                        PlayerId.PlayerOne,
                        FieldSlot.Active,
                        BattlePosition.FaceUpAttack
                    )
                    .Success,
                Is.True
            );
            var changeTwice = engine.ChangePosition(
                PlayerId.PlayerOne,
                FieldSlot.Active,
                BattlePosition.FaceUpDefense
            );
            Assert.That(changeTwice.Success, Is.False);
            Assert.That(changeTwice.ErrorCode, Is.EqualTo(ActionErrorCode.PositionAlreadyChanged));

            // P1 puts Solar Lancer (1700 ATK) on Bench and cannot change its position on summon turn
            Assert.That(
                engine
                    .SummonToBench(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            var sameTurnChange = engine.ChangePosition(
                PlayerId.PlayerOne,
                FieldSlot.Bench(0),
                BattlePosition.FaceUpDefense
            );
            Assert.That(sameTurnChange.Success, Is.False);
            Assert.That(
                sameTurnChange.ErrorCode,
                Is.EqualTo(ActionErrorCode.CannotChangePositionSameTurn)
            );
            Assert.That(engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0).Success, Is.True);
            var switchTwice = engine.SwitchActiveWithBench(PlayerId.PlayerOne, 0);
            Assert.That(switchTwice.Success, Is.False);
            Assert.That(switchTwice.ErrorCode, Is.EqualTo(ActionErrorCode.SwitchLimitReached));
            engine.EndTurn(PlayerId.PlayerOne);

            // P2 turns Ember Drone (900 DEF) to FaceUpDefense
            engine.DrawCard(PlayerId.PlayerTwo);
            Assert.That(
                engine
                    .ChangePosition(
                        PlayerId.PlayerTwo,
                        FieldSlot.Active,
                        BattlePosition.FaceUpDefense
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerTwo);

            // P1 destroys Ember Drone in defense with Solar Lancer -> 0 LP damage
            engine.DrawCard(PlayerId.PlayerOne);
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            Assert.That(engine.DeclareAttack(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(p2.ActiveCharacter, Is.Null);
            Assert.That(p2.LifePoints, Is.EqualTo(3500));
        }

        [Test]
        public void DirectAttackSucceedsEvenWhenOpponentHasBenchAndDepletingLifePointsEndsDuel()
        {
            var shortRules = new DuelRules(
                startingLifePoints: 1500,
                benchZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
                enforceDeckSize: true
            );

            var p1Deck = TestHelpers.RepeatCard("vp_solar_lancer", 8);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, shortRules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(PlayerId.PlayerOne, p1.Hand[0].InstanceId);
            engine.EndTurn(PlayerId.PlayerOne);

            // P2 puts a monster on Bench only (leaving Active empty!)
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.SummonToBench(PlayerId.PlayerTwo, p2.Hand[0].InstanceId, 0);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.EnterBattlePhase(PlayerId.PlayerOne);
            var attack = engine.DeclareAttack(PlayerId.PlayerOne);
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
            Assert.That(p1.ActiveCharacter, Is.Not.Null);
            Assert.That(p1.GetBenchCharacter(1), Is.Null);
            Assert.That(p1.NormalSummonsUsedThisTurn, Is.EqualTo(0));
            Assert.That(p1.SwitchesUsedThisTurn, Is.EqualTo(0));
            Assert.That(engine.EventLog.OfType<CharacterPromotedEvent>().Count(), Is.EqualTo(1));

            // Normal Summon to Bench is still available in the same turn!
            Assert.That(
                engine.SummonToBench(PlayerId.PlayerOne, p1.Hand[0].InstanceId, 0).Success,
                Is.True
            );
        }
    }
}
