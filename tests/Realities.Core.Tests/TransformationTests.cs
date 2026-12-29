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
                benchZoneCount: 3,
                supportZoneCount: 3,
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
            Assert.That(engine.DrawCard(PlayerId.PlayerOne).Success, Is.True);

            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);
            var leo = TestHelpers.FindHandCard(p1, "tr_ink_courier");

            Assert.That(engine.SummonToActive(PlayerId.PlayerOne, leo.InstanceId).Success, Is.True);
            // toon_rift terrain grants +250 ATK / +250 DEF to Leo Prisma (1500/1500 -> 1750/1750)
            Assert.That(p1.ActiveCharacter!.CurrentAttack, Is.EqualTo(1750));
            Assert.That(p1.ActiveCharacter.CurrentDefense, Is.EqualTo(1750));

            var transformResult = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active,
                "tr_leo_pyro"
            );
            Assert.That(transformResult.Success, Is.True);
            Assert.That(p1.ActiveCharacter.Card.IsTransformed, Is.True);
            Assert.That(p1.ActiveCharacter.Card.Definition.Id, Is.EqualTo("tr_leo_pyro"));
            Assert.That(p1.ActiveCharacter.Card.BaseDefinition.Id, Is.EqualTo("tr_ink_courier"));
            // Pyro-Vortex (2100/1300) + toon_rift terrain (+250/+250) -> 2350/1550
            Assert.That(p1.ActiveCharacter.CurrentAttack, Is.EqualTo(2350));
            Assert.That(p1.ActiveCharacter.CurrentDefense, Is.EqualTo(1550));
            // OnTransform deals 300 damage to opponent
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

            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        leo.InstanceId,
                        BattlePosition.FaceDownDefense
                    )
                    .Success,
                Is.True
            );
            var faceDownAttempt = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active,
                "tr_leo_pyro"
            );
            Assert.That(faceDownAttempt.Success, Is.False);
            Assert.That(faceDownAttempt.ErrorCode, Is.EqualTo(ActionErrorCode.CannotTransform));

            // Next turn flip face-up, then transform once (succeeds), second attempt same turn fails
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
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
            Assert.That(
                engine
                    .TransformCharacter(PlayerId.PlayerOne, FieldSlot.Active, "tr_leo_crystal")
                    .Success,
                Is.True
            );
            Assert.That(p1.LifePoints, Is.EqualTo(4300));

            var invalidTarget = engine.TransformCharacter(
                PlayerId.PlayerOne,
                FieldSlot.Active,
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
                "vp_aegis_commander", // 1 tribute
                "tr_ink_courier",
                "vp_orbital_scout",
                "vp_orbital_scout"
            );
            var p2Deck = TestHelpers.RepeatCard("af_ember_drone", 8);

            var engine = TestHelpers.StartUnshuffledDuel(catalog, rules, p1Deck, p2Deck);
            engine.DrawCard(PlayerId.PlayerOne);
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var leo = TestHelpers.FindHandCard(p1, "tr_ink_courier");
            Assert.That(engine.SummonToActive(PlayerId.PlayerOne, leo.InstanceId).Success, Is.True);
            Assert.That(
                engine
                    .TransformCharacter(PlayerId.PlayerOne, FieldSlot.Active, "tr_leo_pyro")
                    .Success,
                Is.True
            );

            // End turn and return so we can tribute Leo Prisma (currently Pyro-Vortex)
            engine.EndTurn(PlayerId.PlayerOne);
            engine.DrawCard(PlayerId.PlayerTwo);
            engine.EndTurn(PlayerId.PlayerTwo);
            engine.DrawCard(PlayerId.PlayerOne);

            var commander = TestHelpers.FindHandCard(p1, "vp_aegis_commander");
            Assert.That(
                engine
                    .SummonToActive(
                        PlayerId.PlayerOne,
                        commander.InstanceId,
                        BattlePosition.FaceUpAttack,
                        new[] { FieldSlot.Active }
                    )
                    .Success,
                Is.True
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

            // AI draws, summons Leo Prisma, and transforms it to Pyro-Vortex!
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
