using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class SpellAndTurnFlowTests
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
        public void SpellsExecuteDrawBoostDamageAndHealEffects()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "tr_ink_courier",
                "vp_orbital_scout", // drawn by Rift Research
                "sp_rift_research", // draw 2
                "sp_overclock_surge", // +600 ATK to friendly target
                "sp_cometic_spark", // 600 damage
                "sp_lantern_tonic" // +800 LP
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_cometic_spark").InstanceId
                    )
                    .Success,
                Is.True
            );
            Assert.That(p2.LifePoints, Is.EqualTo(3400));

            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_lantern_tonic").InstanceId
                    )
                    .Success,
                Is.True
            );
            Assert.That(p1.LifePoints, Is.EqualTo(4800));

            var boostNoTarget = engine.ActivateSpell(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "sp_overclock_surge").InstanceId
            );
            Assert.That(boostNoTarget.Success, Is.False);
            Assert.That(boostNoTarget.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTarget));

            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_rift_research").InstanceId
                    )
                    .Success,
                Is.True
            );
            var scout = TestHelpers.FindHandCard(p1, "vp_orbital_scout");
            Assert.That(
                engine.NormalSummon(PlayerId.PlayerOne, scout.InstanceId, 0).Success,
                Is.True
            );

            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_overclock_surge").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            Assert.That(p1.GetCharacter(0)!.CurrentAttack, Is.EqualTo(1900)); // 1300 + 600
            Assert.That(p1.Graveyard.Count, Is.EqualTo(4));
        }

        [Test]
        public void PhaseCycleFollowsExpectedOrder()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_orbital_scout", 6);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);

            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main1));

            // Turn 1 skips Battle
            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));

            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(engine.TurnNumber, Is.EqualTo(2));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main1));

            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Battle));

            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main2));

            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));
        }

        [Test]
        public void DeckOutAndSurrenderEndDuelCleanly()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_orbital_scout", 4);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 4);

            var deckOutEngine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            Assert.That(deckOutEngine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(deckOutEngine.Status, Is.EqualTo(DuelStatus.Finished));
            Assert.That(deckOutEngine.Winner, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(deckOutEngine.WinReason, Is.EqualTo(WinReason.DeckOut));

            var surrenderEngine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            Assert.That(surrenderEngine.Surrender(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(surrenderEngine.Status, Is.EqualTo(DuelStatus.Finished));
            Assert.That(surrenderEngine.Winner, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(surrenderEngine.WinReason, Is.EqualTo(WinReason.Surrender));

            var afterEnd = surrenderEngine.EndTurn(PlayerId.PlayerTwo);
            Assert.That(afterEnd.Success, Is.False);
            Assert.That(afterEnd.ErrorCode, Is.EqualTo(ActionErrorCode.DuelAlreadyFinished));
        }

        [Test]
        public void IdenticalSeedAndActionsProduceIdenticalEventLogAndState()
        {
            var deck = TestHelpers
                .RepeatCard("vp_solar_lancer", 5)
                .Concat(TestHelpers.RepeatCard("vp_orbital_scout", 5))
                .Concat(TestHelpers.RepeatCard("sp_cometic_spark", 5))
                .Concat(TestHelpers.RepeatCard("sp_lantern_tonic", 5))
                .ToList();

            var run1 = RunDeterministicScript(deck, seed: 1337);
            var run2 = RunDeterministicScript(deck, seed: 1337);

            Assert.That(run1.EventLog.Count, Is.EqualTo(run2.EventLog.Count));
            for (var i = 0; i < run1.EventLog.Count; i++)
            {
                Assert.That(run1.EventLog[i].GetType(), Is.EqualTo(run2.EventLog[i].GetType()));
                Assert.That(
                    run1.EventLog[i].SequenceNumber,
                    Is.EqualTo(run2.EventLog[i].SequenceNumber)
                );
                Assert.That(run1.EventLog[i].TurnNumber, Is.EqualTo(run2.EventLog[i].TurnNumber));
                Assert.That(run1.EventLog[i].Phase, Is.EqualTo(run2.EventLog[i].Phase));
            }

            Assert.That(
                run1.GetBoard(PlayerId.PlayerOne).LifePoints,
                Is.EqualTo(run2.GetBoard(PlayerId.PlayerOne).LifePoints)
            );
            Assert.That(
                run1.GetBoard(PlayerId.PlayerTwo).LifePoints,
                Is.EqualTo(run2.GetBoard(PlayerId.PlayerTwo).LifePoints)
            );
        }

        private DuelEngine RunDeterministicScript(
            System.Collections.Generic.List<string> deck,
            int seed
        )
        {
            var engine = DuelEngine.Start(
                _catalog,
                DuelRules.SpeedDuel,
                new PlayerSetup("A", deck),
                new PlayerSetup("B", deck),
                new SeededRandomSource(seed)
            );

            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p1Monster = p1.Hand.FirstOrDefault(c =>
                c.Definition.CardType == CardType.Character
            );
            if (p1Monster != null)
            {
                engine.NormalSummon(PlayerId.PlayerOne, p1Monster.InstanceId, 0);
            }

            var p1Burn = p1.Hand.FirstOrDefault(c => c.Definition.Id == "sp_cometic_spark");
            if (p1Burn != null)
            {
                engine.ActivateSpell(PlayerId.PlayerOne, p1Burn.InstanceId);
            }

            engine.EndTurn(PlayerId.PlayerOne);

            var p2 = engine.GetBoard(PlayerId.PlayerTwo);
            var p2Monster = p2.Hand.FirstOrDefault(c =>
                c.Definition.CardType == CardType.Character
            );
            if (p2Monster != null)
            {
                engine.NormalSummon(PlayerId.PlayerTwo, p2Monster.InstanceId, 0);
            }

            engine.EndTurn(PlayerId.PlayerTwo);
            return engine;
        }
    }
}
