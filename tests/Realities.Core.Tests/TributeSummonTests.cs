using System.Linq;
using NUnit.Framework;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class TributeSummonTests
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
        public void CostThresholdsMatchZeroToFourSystem()
        {
            Assert.That(
                _rules.GetRequiredTributes(_catalog.GetCard("vp_solar_lancer")),
                Is.EqualTo(0)
            );
            Assert.That(
                _rules.GetRequiredTributes(_catalog.GetCard("vp_aegis_commander")),
                Is.EqualTo(1)
            );
            Assert.That(
                _rules.GetRequiredTributes(_catalog.GetCard("nc_eclipse_duelist")),
                Is.EqualTo(2)
            );
            Assert.That(
                _rules.GetRequiredTributes(_catalog.GetCard("vp_nova_sovereign")),
                Is.EqualTo(3)
            );
            Assert.That(
                _rules.GetRequiredTributes(_catalog.GetCard("af_monolith_titan")),
                Is.EqualTo(4)
            );
        }

        [Test]
        public void CostZeroSummonsToActiveOrBenchWithoutTributes()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone",
                "nc_alley_sleuth"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToBench(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "tr_elastic_jester").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );

            Assert.That(
                p1.GetActiveCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("vp_solar_lancer")
            );
            Assert.That(
                p1.GetBenchCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("tr_elastic_jester")
            );
        }

        [Test]
        public void CostOneRequiresOneSacrificeAndTriggersOnTributeSummon()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_aegis_commander",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            var commander = TestHelpers.FindHandCard(p1, "vp_aegis_commander");
            var missing = engine.SummonToActive(PlayerId.PlayerOne, commander.InstanceId, 0);
            Assert.That(missing.Success, Is.False);
            Assert.That(missing.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeCount));

            var handBefore = p1.Hand.Count;
            var res = engine.SummonToActive(
                PlayerId.PlayerOne,
                commander.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Bench(0) }
            );
            Assert.That(res.Success, Is.True);
            Assert.That(
                p1.GetActiveCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("vp_aegis_commander")
            );
            Assert.That(p1.GetBenchCharacter(0), Is.Null);
            Assert.That(
                p1.Graveyard.Select(c => c.Definition.Id),
                Contains.Item("vp_orbital_scout")
            );
            Assert.That(p1.Hand.Count, Is.EqualTo(handBefore));
            Assert.That(engine.EventLog.OfType<CardTributedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void CostThreeAcceptsStandardThreeUnitsOrTwoUnitsWithSpecialCatalyst()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "vp_nova_sovereign",
                "tr_star_spark", // TributeValue = 2!
                "vp_solar_lancer", // TributeValue = 1
                "tr_elastic_jester"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 12);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "tr_star_spark").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            var nova = TestHelpers.FindHandCard(p1, "vp_nova_sovereign");

            var duplicate = engine.SummonToActive(
                PlayerId.PlayerOne,
                nova.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active(0), FieldSlot.Active(0) }
            );
            Assert.That(duplicate.Success, Is.False);
            Assert.That(duplicate.ErrorCode, Is.EqualTo(ActionErrorCode.DuplicateTributeTarget));

            var res = engine.SummonToActive(
                PlayerId.PlayerOne,
                nova.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active(0), FieldSlot.Bench(0) }
            );
            Assert.That(res.Success, Is.True);
            Assert.That(
                p1.GetActiveCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("vp_nova_sovereign")
            );
            Assert.That(p2.LifePoints, Is.EqualTo(3500));
        }

        [Test]
        public void RejectsSummonBeforeDrawSecondSummonEmptyTributeAndWrongPhase()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_aegis_commander",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            var beforeDraw = engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                0
            );
            Assert.That(beforeDraw.Success, Is.False);
            Assert.That(beforeDraw.ErrorCode, Is.EqualTo(ActionErrorCode.MustDrawFirst));

            engine.DrawCard(PlayerId.PlayerOne);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );

            var secondSummon = engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(secondSummon.Success, Is.False);
            Assert.That(
                secondSummon.ErrorCode,
                Is.EqualTo(ActionErrorCode.NormalSummonLimitReached)
            );

            engine.AdvancePhase(PlayerId.PlayerOne);
            var wrongPhase = engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(wrongPhase.Success, Is.False);
            Assert.That(wrongPhase.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidPhase));

            engine.AdvancePhase(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            var emptyTribute = engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_aegis_commander").InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Bench(2) }
            );
            Assert.That(emptyTribute.Success, Is.False);
            Assert.That(emptyTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeTarget));
        }

        [Test]
        public void FaceDownTributeSetDoesNotTriggerOnTributeSummonEffect()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "tr_anvil_maestro",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            engine.SummonToActive(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                0
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            engine.DrawCard(PlayerId.PlayerOne);
            var maestro = TestHelpers.FindHandCard(p1, "tr_anvil_maestro");
            var setResult = engine.SummonToActive(
                PlayerId.PlayerOne,
                maestro.InstanceId,
                0,
                BattlePosition.FaceDownDefense,
                new[] { FieldSlot.Active(0) }
            );
            Assert.That(setResult.Success, Is.True);
            Assert.That(
                p1.GetActiveCharacter(0)!.Position,
                Is.EqualTo(BattlePosition.FaceDownDefense)
            );
            Assert.That(p2.LifePoints, Is.EqualTo(4000));
        }
    }
}
