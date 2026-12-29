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
                characterZoneCount: 3,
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
        public void Level5To6RequiresOneTributeAndTriggersOnTributeSummon()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth", // drawn when Aegis Commander triggers OnTributeSummon
                "vp_orbital_scout", // Turn 3 draw
                "vp_aegis_commander",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var scout = TestHelpers.FindHandCard(p1, "vp_orbital_scout");

            Assert.That(
                engine.NormalSummon(PlayerId.PlayerOne, scout.InstanceId, 0).Success,
                Is.True
            );
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

            var commander = TestHelpers.FindHandCard(p1, "vp_aegis_commander");
            var missingTribute = engine.NormalSummon(PlayerId.PlayerOne, commander.InstanceId, 1);
            Assert.That(missingTribute.Success, Is.False);
            Assert.That(missingTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeCount));

            var handBefore = p1.Hand.Count;
            var summonResult = engine.NormalSummon(
                PlayerId.PlayerOne,
                commander.InstanceId,
                0, // reuses the zone freed by tributing zone 0
                BattlePosition.FaceUpAttack,
                new[] { 0 }
            );
            Assert.That(summonResult.Success, Is.True);
            Assert.That(p1.GetCharacter(0)!.Card.Definition.Id, Is.EqualTo("vp_aegis_commander"));
            Assert.That(
                p1.Graveyard.Select(c => c.Definition.Id),
                Contains.Item("vp_orbital_scout")
            );
            Assert.That(p1.Hand.Count, Is.EqualTo(handBefore)); // -1 played, +1 drawn by OnTributeSummon
            Assert.That(engine.EventLog.OfType<CardTributedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Level7PlusRequiresTwoTributesOnFullBoardAndDealsBurnDamage()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "vp_nova_sovereign",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 10);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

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
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "tr_elastic_jester").InstanceId,
                        2
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

            var nova = TestHelpers.FindHandCard(p1, "vp_nova_sovereign");

            var duplicateTribute = engine.NormalSummon(
                PlayerId.PlayerOne,
                nova.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { 0, 0 }
            );
            Assert.That(duplicateTribute.Success, Is.False);
            Assert.That(
                duplicateTribute.ErrorCode,
                Is.EqualTo(ActionErrorCode.DuplicateTributeTarget)
            );

            var oneTribute = engine.NormalSummon(
                PlayerId.PlayerOne,
                nova.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { 0 }
            );
            Assert.That(oneTribute.Success, Is.False);
            Assert.That(oneTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeCount));

            var result = engine.NormalSummon(
                PlayerId.PlayerOne,
                nova.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { 0, 1 }
            );
            Assert.That(result.Success, Is.True);
            Assert.That(p1.GetCharacter(0)!.Card.Definition.Id, Is.EqualTo("vp_nova_sovereign"));
            Assert.That(p1.GetCharacter(1), Is.Null);
            Assert.That(p1.GetCharacter(2)!.Card.Definition.Id, Is.EqualTo("tr_elastic_jester"));
            Assert.That(p1.Graveyard.Count, Is.EqualTo(2));
            Assert.That(p2.LifePoints, Is.EqualTo(3500));
        }

        [Test]
        public void RejectsSecondNormalSummonEmptyTributeAndWrongPhase()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "vp_aegis_commander",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester",
                "af_ember_drone"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);

            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );

            var secondSummon = engine.NormalSummon(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                1
            );
            Assert.That(secondSummon.Success, Is.False);
            Assert.That(
                secondSummon.ErrorCode,
                Is.EqualTo(ActionErrorCode.NormalSummonLimitReached)
            );

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True); // Main1 -> End on Turn 1
            var wrongPhase = engine.NormalSummon(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_solar_lancer").InstanceId,
                1
            );
            Assert.That(wrongPhase.Success, Is.False);
            Assert.That(wrongPhase.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidPhase));

            Assert.That(engine.AdvancePhase(PlayerId.PlayerOne).Success, Is.True); // End -> P2 Turn 2
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True); // -> P1 Turn 3

            var emptyTribute = engine.NormalSummon(
                PlayerId.PlayerOne,
                TestHelpers.FindHandCard(p1, "vp_aegis_commander").InstanceId,
                1,
                BattlePosition.FaceUpAttack,
                new[] { 2 }
            );
            Assert.That(emptyTribute.Success, Is.False);
            Assert.That(emptyTribute.ErrorCode, Is.EqualTo(ActionErrorCode.InvalidTributeTarget));
        }

        [Test]
        public void FaceDownTributeSetDoesNotTriggerOnTributeSummonEffect()
        {
            var p1Deck = TestHelpers.BuildDeck(
                "nc_alley_sleuth",
                "tr_anvil_maestro",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "tr_elastic_jester"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            var engine = TestHelpers.StartUnshuffledDuel(_catalog, _rules, p1Deck, p2Deck);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            Assert.That(
                engine
                    .NormalSummon(
                        PlayerId.PlayerOne,
                        TestHelpers.FindHandCard(p1, "vp_orbital_scout").InstanceId,
                        0
                    )
                    .Success,
                Is.True
            );
            Assert.That(engine.EndTurn(PlayerId.PlayerOne).Success, Is.True);
            Assert.That(engine.EndTurn(PlayerId.PlayerTwo).Success, Is.True);

            var maestro = TestHelpers.FindHandCard(p1, "tr_anvil_maestro");
            var setResult = engine.NormalSummon(
                PlayerId.PlayerOne,
                maestro.InstanceId,
                0,
                BattlePosition.FaceDownDefense,
                new[] { 0 }
            );
            Assert.That(setResult.Success, Is.True);
            Assert.That(p1.GetCharacter(0)!.Position, Is.EqualTo(BattlePosition.FaceDownDefense));
            Assert.That(p2.LifePoints, Is.EqualTo(4000));
        }
    }
}
