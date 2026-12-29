using System;
using System.Linq;
using NUnit.Framework;
using Realities.Core.AI;
using Realities.Core.Duel;
using Realities.Core.Events;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class TransformationTests
    {
        private static DuelRules TestRules()
        {
            return new DuelRules(
                startingLifePoints: 4000,
                activeZoneCount: 2,
                benchZoneCount: 4,
                trapZoneCount: 2,
                startingHandSize: 4,
                enforceDeckSize: false,
                firstPlayerSkipsDraw: false,
                firstPlayerSkipsBattle: true
            );
        }

        [Test]
        public void TransformCharacter_SwapsFormStatsTriggersOnTransformAndUpdatesTerrainCombo()
        {
            var catalog = TestHelpers.LoadStarterCatalog();
            var rules = TestRules();
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "tr_ink_courier",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(catalog, rules, p1Deck, p2Deck);
            engine.DrawCard(PlayerId.PlayerOne);

            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);
            var leo = TestHelpers.FindHandCard(p1, "tr_ink_courier");

            Assert.That(
                engine.SummonToActive(PlayerId.PlayerOne, leo.InstanceId, 0).Success,
                Is.True
            );
            // toon_rift grants +200 GEN, -10 Weight. Leo Attack: 1500+200=1700 ATK, 1500/2=750 DEF, W:30
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(1700));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(750));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(30));

            var transformResult = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active(0),
                "tr_leo_pyro"
            );
            Assert.That(transformResult.Success, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.Card.IsTransformed, Is.True);
            Assert.That(p1.GetActiveCharacter(0)!.Card.Definition.Id, Is.EqualTo("tr_leo_pyro"));
            Assert.That(
                p1.GetActiveCharacter(0)!.Card.BaseDefinition.Id,
                Is.EqualTo("tr_ink_courier")
            );
            // Pyro-Vortex (2100/1300 W:30) + toon_rift -> 2300 ATK, 650 DEF, W:20
            Assert.That(p1.GetActiveCharacter(0)!.CurrentAttack, Is.EqualTo(2300));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentDefense, Is.EqualTo(650));
            Assert.That(p1.GetActiveCharacter(0)!.CurrentWeight, Is.EqualTo(20));
            Assert.That(p2.LifePoints, Is.EqualTo(3700));
            Assert.That(engine.EventLog.OfType<CharacterTransformedEvent>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void TransformCharacter_EnforcesOncePerTurnAndFaceUpRequirement()
        {
            var catalog = TestHelpers.LoadStarterCatalog();
            var rules = TestRules();
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "tr_ink_courier",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(catalog, rules, p1Deck, p2Deck);
            engine.DrawCard(PlayerId.PlayerOne);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var leo = TestHelpers.FindHandCard(p1, "tr_ink_courier");

            engine.SummonToActive(
                PlayerId.PlayerOne,
                leo.InstanceId,
                0,
                BattlePosition.FaceDownDefense
            );
            var faceDownAttempt = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active(0),
                "tr_leo_pyro"
            );
            Assert.That(faceDownAttempt.Success, Is.False);
            Assert.That(faceDownAttempt.ErrorCode, Is.EqualTo(ActionErrorCode.CannotTransform));

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            engine.ChangePosition(
                PlayerId.PlayerOne,
                FieldSlot.Active(0),
                BattlePosition.FaceUpAttack
            );
            Assert.That(
                engine
                    .TransformCharacter(PlayerId.PlayerOne, FieldSlot.Active(0), "tr_leo_crystal")
                    .Success,
                Is.True
            );
            Assert.That(p1.LifePoints, Is.EqualTo(4300));

            var invalidTarget = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active(0),
                "tr_leo_pyro"
            );
            Assert.That(invalidTarget.Success, Is.False);
            Assert.That(
                invalidTarget.ErrorCode,
                Is.EqualTo(ActionErrorCode.AlreadyTransformedThisTurn)
            );
        }

        [Test]
        public void TransformCharacter_RevertsToBaseDefinitionWhenDestroyedOrTributed()
        {
            var catalog = TestHelpers.LoadStarterCatalog();
            var rules = TestRules();
            var p1Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_aegis_commander",
                "tr_ink_courier",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(catalog, rules, p1Deck, p2Deck);
            engine.DrawCard(PlayerId.PlayerOne);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var leo = TestHelpers.FindHandCard(p1, "tr_ink_courier");
            engine.SummonToActive(PlayerId.PlayerOne, leo.InstanceId, 0);
            engine.TransformCharacter(PlayerId.PlayerOne, FieldSlot.Active(0), "tr_leo_pyro");

            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            var commander = TestHelpers.FindHandCard(p1, "vp_aegis_commander");
            engine.SummonToActive(
                PlayerId.PlayerOne,
                commander.InstanceId,
                0,
                BattlePosition.FaceUpAttack,
                new[] { FieldSlot.Active(0) }
            );

            Assert.That(p1.Graveyard.Count, Is.EqualTo(1));
            Assert.That(p1.Graveyard[0].Definition.Id, Is.EqualTo("tr_ink_courier"));
            Assert.That(p1.Graveyard[0].IsTransformed, Is.False);
        }

        [Test]
        public void DuelEngineStart_RejectsTransformFormInMainDeck()
        {
            var catalog = TestHelpers.LoadStarterCatalog();
            var rules = TestRules();
            var badDeck = TestHelpers.RepeatCard("tr_leo_pyro", 6);
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 6);

            Assert.Throws<InvalidOperationException>(() =>
                TestHelpers.StartUnshuffledDuel(catalog, rules, badDeck, p2Deck)
            );
        }

        [Test]
        public void SimpleDuelAi_TransformsLeoPrismaDuringMainPhase()
        {
            var catalog = TestHelpers.LoadStarterCatalog();
            var rules = TestRules();
            var p1Deck = TestHelpers.RepeatCard("vp_orbital_scout", 8);
            var p2Deck = TestHelpers.BuildDeck(
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_orbital_scout",
                "tr_ink_courier",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );

            var engine = TestHelpers.StartUnshuffledDuel(catalog, rules, p1Deck, p2Deck);
            engine.DrawCard(PlayerId.PlayerOne);
            engine.EndTurn(PlayerId.PlayerOne);

            SimpleDuelAi.PlayTurn(engine, PlayerId.PlayerTwo);

            Assert.That(
                engine
                    .EventLog.OfType<CharacterTransformedEvent>()
                    .Any(e => e.Player == PlayerId.PlayerTwo && e.NewCardId == "tr_leo_pyro"),
                Is.True
            );
        }
    }
}
