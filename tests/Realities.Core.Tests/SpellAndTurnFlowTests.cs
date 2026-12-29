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
        public void SpellsExecuteDrawBoostDamageAndHealEffects()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "tr_ink_courier",
                "vp_orbital_scout",
                "sp_rift_research",
                "sp_overclock_surge",
                "sp_cometic_spark",
                "sp_lantern_tonic",
                "vp_solar_lancer"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);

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
            engine.SummonToBench(PlayerId.PlayerOne, scout.InstanceId, 0);

            Assert.That(
                engine
                    .ActivateSpell(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "sp_overclock_surge").InstanceId,
                        FieldSlot.Bench(0)
                    )
                    .Success,
                Is.True
            );
            Assert.That(p1.GetBenchCharacter(0)!.CurrentAttack, Is.EqualTo(2150)); // 1300 + 250 GEN + 600 ATK
            Assert.That(p1.Graveyard.Count, Is.EqualTo(4));
        }

        [Test]
        public void PhaseCycleFollowsExplicitDrawMainOptionalBattleAndEndOrder()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_orbital_scout", 8);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);

            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));

            var endBeforeDraw = engine.EndTurn(PlayerId.PlayerOne);
            Assert.That(endBeforeDraw.Success, Is.False);
            Assert.That(endBeforeDraw.ErrorCode, Is.EqualTo(ActionErrorCode.MustDrawFirst));

            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Main));
            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));

            engine.AdvancePhase(PlayerId.PlayerOne);
            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(engine.TurnNumber, Is.EqualTo(2));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));

            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EnterBattlePhase(PlayerId.PlayerTwo);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Battle));

            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.End));

            engine.AdvancePhase(PlayerId.PlayerTwo);
            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerOne));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));
            engine.DrawCard(PlayerId.PlayerOne);
            engine.EndTurn(PlayerId.PlayerOne);
            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));
        }

        [Test]
        public void DeckOutAndSurrenderEndDuelCleanly()
        {
            var p1Deck = TestHelpers.RepeatCard("vp_orbital_scout", 4);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 4);

            var deckOutEngine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            deckOutEngine.DrawCard(PlayerId.PlayerOne);
            Assert.That(deckOutEngine.Status, Is.EqualTo(DuelStatus.Finished));
            Assert.That(deckOutEngine.Winner, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(deckOutEngine.WinReason, Is.EqualTo(WinReason.DeckOut));

            var surrenderEngine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            surrenderEngine.Surrender(PlayerId.PlayerOne);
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

            engine.DrawCard(PlayerId.PlayerOne);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p1Monster = p1.Hand.FirstOrDefault(c => c.Definition.IsUnit);
            if (p1Monster != null)
            {
                engine.SummonToActive(PlayerId.PlayerOne, p1Monster.InstanceId, 0);
            }

            var p1Burn = p1.Hand.FirstOrDefault(c => c.Definition.Id == "sp_cometic_spark");
            if (p1Burn != null)
            {
                engine.ActivateSpell(PlayerId.PlayerOne, p1Burn.InstanceId);
            }

            engine.EndTurn(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerTwo);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);
            var p2Monster = p2.Hand.FirstOrDefault(c => c.Definition.IsUnit);
            if (p2Monster != null)
            {
                engine.SummonToActive(PlayerId.PlayerTwo, p2Monster.InstanceId, 0);
            }

            engine.EndTurn(PlayerId.PlayerTwo);
            return engine;
        }
    }
}
