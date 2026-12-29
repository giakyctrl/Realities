using System.Collections.Generic;
using NUnit.Framework;
using Realities.Core.AI;
using Realities.Core.Cards;
using Realities.Core.Duel;

namespace Realities.Core.Tests
{
    [TestFixture]
    public sealed class SimpleDuelAiTests
    {
        private CardCatalog _catalog = null!;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestHelpers.LoadStarterCatalog();
        }

        [Test]
        public void AiCompletesTurnAndHandsControlBackInDrawPhase()
        {
            var deck = BuildBalancedStarterDeck();
            var engine = DuelEngine.Start(
                _catalog,
                DuelRules.SpeedDuel,
                new PlayerSetup("Player One", deck),
                new PlayerSetup("AI", deck),
                new SeededRandomSource(42)
            );

            SimpleDuelAi.PlayTurn(engine, PlayerId.PlayerOne);

            Assert.That(engine.Status, Is.EqualTo(DuelStatus.InProgress));
            Assert.That(engine.ActivePlayer, Is.EqualTo(PlayerId.PlayerTwo));
            Assert.That(engine.CurrentPhase, Is.EqualTo(DuelPhase.Draw));
            Assert.That(engine.TurnNumber, Is.EqualTo(2));
        }

        [Test]
        public void AiVsAiFullMatchFinishesCleanlyWithinTurnCap()
        {
            var deck = BuildBalancedStarterDeck();
            var engine = DuelEngine.Start(
                _catalog,
                DuelRules.SpeedDuel,
                new PlayerSetup("AI One", deck),
                new PlayerSetup("AI Two", deck),
                new SeededRandomSource(2026)
            );

            const int maxTurns = 80;
            var turnsPlayed = 0;
            while (engine.Status == DuelStatus.InProgress && turnsPlayed < maxTurns)
            {
                SimpleDuelAi.PlayTurn(engine, engine.ActivePlayer);
                turnsPlayed++;
            }

            Assert.That(
                engine.Status,
                Is.EqualTo(DuelStatus.Finished),
                $"Expected match to finish within {maxTurns} turns."
            );
            Assert.That(engine.Winner, Is.Not.Null);
            Assert.That(engine.WinReason, Is.Not.EqualTo(WinReason.None));
        }

        private static List<string> BuildBalancedStarterDeck()
        {
            return new List<string>
            {
                "vp_orbital_scout",
                "vp_solar_lancer",
                "vp_aegis_commander",
                "vp_nova_sovereign",
                "nc_alley_sleuth",
                "nc_clockwork_warden",
                "nc_eclipse_duelist",
                "nc_solar_paragon",
                "tr_elastic_jester",
                "tr_star_spark",
                "tr_ink_courier",
                "tr_anvil_maestro",
                "af_ember_drone",
                "af_basalt_raider",
                "af_magma_breaker",
                "af_monolith_titan",
                "sp_rift_research",
                "sp_overclock_surge",
                "sp_feather_flux",
                "sp_orbital_beacon",
                "sp_noir_downpour",
                "fd_gravity_sanctum",
                "fd_noir_metropolis",
                "tp_lead_snare",
                "tp_aegis_counter",
                "tp_rift_ambush",
            };
        }
    }
}
