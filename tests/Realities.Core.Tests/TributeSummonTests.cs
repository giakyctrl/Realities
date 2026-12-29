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
                benchZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 4,
                maxDeckSize: 30,
                enforceDeckSize: true
            );
        }

        [Test]
        public void TributeThresholdsMatchSpeedDuelRules()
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
                _rules.GetRequiredTributes(_catalog.GetCard("af_monolith_titan")),
                Is.EqualTo(2)
            );
        }

        [Test]
        public void Level1To4CanBeSummonedToActiveOrBenchWithZeroTributes()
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
                        TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);

            Assert.That(engine.DrawCard(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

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

            Assert.That(p1.ActiveCharacter!.Card.Definition.Id, Is.EqualTo("vp_solar_lancer"));
            Assert.That(
                p1.GetBenchCharacter(0)!.Card.Definition.Id,
                Is.EqualTo("tr_elastic_jester")
            );
        }

        [Test]
        public void Level5To6RequiresOneTributeAndTriggersOnTributeSummon()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth", // drawn when Aegis Commander triggers OnTributeSummon
                "vp_orbital_scout", // Turn 3 draw
                "vp_orbital_scout", // Turn 1 draw
                "vp_aegis_commander",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            var scout = TestHelpers.FindHandCard(p1, "vp_orbital_scout");
            Assert.That(
                engine.SummonToBench(PlayerId.PlayerOne, scout.InstanceId, 0).Success,
                Is.True
            );

            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.DrawCard(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            var commander = TestHelpers.FindHandCard(p1, "vp_aegis_commander");

            var missingTribute = engine.SummonToActive(PlayerId.PlayerOne, commander.InstanceId);
            Assert.That(missingTribute.Success, Is.False);
            Assert.That(missingTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeCount));

            var handBefore = p1.Hand.Count;
            var summonResult = engine.SummonToActive(
                PlayerId.PlayerOne,
                commander.InstanceId,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Bench(0) }
            );
            Assert.That(summonResult.Success, Is.True);
            Assert.That(p1.ActiveCharacter!.Card.Definition.Id, Is.EqualTo("vp_aegis_commander"));
            Assert.That(p1.GetBenchCharacter(0), Is.Null);
            Assert.That(
                p1.Graveyard.Select(c => c.Definition.Id),
                Contains.Item("vp_orbital_scout")
            );
            Assert.That(p1.Hand.Count, Is.EqualTo(handBefore)); // -1 played, +1 drawn by OnTributeSummon
            Assert.That(engine.EventLog.OfType<CardTributedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Level7PlusRequiresTwoTributesAcrossActiveAndBenchAndDealsBurnDamage()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_nova_sovereign",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 12);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            // Turn 1: Active
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 3: Bench[0]
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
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
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 5: Bench[1]
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToBench(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "tr_elastic_jester").InstanceId,
                        1
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            // Turn 7: Tribute Active + Bench[0] to summon Nova Sovereign into Active
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            var nova = TestHelpers.FindHandCard(p1, "vp_nova_sovereign");

            var duplicateTribute = engine.SummonToActive(
                PlayerId.PlayerOne,
                nova.InstanceId,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active, FieldSlot.Active }
            );
            Assert.That(duplicateTribute.Success, Is.False);
            Assert.That(
                duplicateTribute.ErrorCode,
                Is.EqualTo(ActionErrorCode.DuplicateTributeTarget)
            );

            var oneTribute = engine.SummonToActive(
                PlayerId.PlayerOne,
                nova.InstanceId,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active }
            );
            Assert.That(oneTribute.Success, Is.False);
            Assert.That(oneTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeCount));

            var result = engine.SummonToActive(
                PlayerId.PlayerOne,
                nova.InstanceId,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active, FieldSlot.Bench(0) }
            );
            Assert.That(result.Success, Is.True);
            Assert.That(p1.ActiveCharacter!.Card.Definition.Id, Is.EqualTo("vp_nova_sovereign"));
            Assert.That(p1.GetBenchCharacter(0), Is.Null);
            Assert.That(
                p1.GetBenchCharacter(1)!.Card.Definition.Id,
                Is.EqualTo("tr_elastic_jester")
            );
            Assert.That(p1.Graveyard.Count, Is.EqualTo(2));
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
                TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId
            );
            Assert.That(beforeDraw.Success, Is.False);
            Assert.That(beforeDraw.ErrorCode, Is.EqualTo(ActionErrorCode.MustDrawFirst));

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId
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

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True); // Main -> End on Turn 1
            var wrongPhase = engine.SummonToBench(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                0
            );
            Assert.That(wrongPhase.Success, Is.False);
            Assert.That(wrongPhase.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidPhase));

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True); // End -> P2 Draw
            Assert.That(engine.DrawCard(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);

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

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId
                    )
                    .Success,
                Is.True
            );
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);

            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);
            var maestro = TestHelpers.FindHandCard(p1, "tr_anvil_maestro");
            var setResult = engine.SummonToActive(
                PlayerId.PlayerOne,
                maestro.InstanceId,
                BattlePosition.FaceDownDefense,
                new[] { FieldSlot.Active }
            );
            Assert.That(setResult.Success, Is.True);
            Assert.That(p1.ActiveCharacter!.Position, Is.EqualTo(BattlePosition.FaceDownDefense));
            Assert.That(p2.LifePoints, Is.EqualTo(4000));
        }
    }
}
