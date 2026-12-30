using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Realities.Core.AI;
using Realities.Core.Cards;
using Realities.Core.Duel;
using Realities.Core.Events;
using Realities.Core.Serialization;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class DuelSessionController : MonoBehaviour
    {
        private const int MaxLogEntries = 80;
        private static readonly WaitForSeconds AiTurnDelay = new WaitForSeconds(0.42f);
        private readonly List<string> _recentLog = new List<string>();
        private int _seedCounter = 1;
        private bool _aiTurnRunning;

        public CardCatalog Catalog { get; private set; }
        public DuelEngine Engine { get; private set; }
        public IReadOnlyList<string> RecentLog
        {
            get { return _recentLog; }
        }
        public string LastStatusMessage { get; private set; } = string.Empty;
        public bool IsAiTurnRunning
        {
            get { return _aiTurnRunning; }
        }

        public event Action OnDuelRestarted;

        private void Awake()
        {
            LoadCatalogAndStartDuel();
        }

        public void LoadCatalogAndStartDuel()
        {
            if (Catalog == null)
            {
                var path = Path.Combine(
                    Application.streamingAssetsPath,
                    "Cards",
                    "starter_pack.json"
                );
                var pack = JsonCardPackLoader.LoadFromFile(path);
                Catalog = CardCatalog.FromPacks(pack);
            }

            StartNewDuel(_seedCounter++);
        }

        public void StartNewDuel(int seed)
        {
            StopAllCoroutines();
            _aiTurnRunning = false;
            _recentLog.Clear();

            var playerDeck = BuildStarterDeck();
            var aiDeck = BuildStarterDeck();

            if (Engine != null)
            {
                Engine.OnEvent -= HandleDuelEvent;
            }

            Engine = DuelEngine.Start(
                Catalog,
                DuelRules.SpeedDuel,
                new PlayerSetup("Giocatore", playerDeck),
                new PlayerSetup("Avversario AI", aiDeck),
                new SeededRandomSource(seed)
            );
            Engine.OnEvent += HandleDuelEvent;

            AddLog("Nuovo duello avviato (seed " + seed + "). Inizia nella Fase di Pesca!");
            LastStatusMessage = "Clicca il Mazzo o premi 'Pesca Carta' per iniziare il turno.";

            if (OnDuelRestarted != null)
            {
                OnDuelRestarted.Invoke();
            }
        }

        public void DrawCard()
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return;
            }

            ApplyResult(
                Engine.DrawCard(PlayerId.PlayerOne),
                "Carta pescata! Clicca una carta in mano e poi uno slot sul tavolo."
            );
        }

        public bool SummonToActive(
            int handCardInstanceId,
            int activeIndex,
            BattlePosition position,
            IReadOnlyList<FieldSlot> tributeSlots
        )
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            var stance =
                position == BattlePosition.FaceUpDefense
                    ? "Tank / Difesa"
                    : (position == BattlePosition.FaceDownDefense ? "Coperta" : "Attacco");
            return ApplyResult(
                Engine.SummonToActive(
                    PlayerId.PlayerOne,
                    handCardInstanceId,
                    activeIndex,
                    position,
                    tributeSlots
                ),
                "Unità evocata in Attiva " + (activeIndex + 1) + " (" + stance + ")!"
            );
        }

        public bool SummonToBench(
            int handCardInstanceId,
            int benchIndex,
            BattlePosition position,
            IReadOnlyList<FieldSlot> tributeSlots
        )
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.SummonToBench(
                    PlayerId.PlayerOne,
                    handCardInstanceId,
                    benchIndex,
                    position,
                    tributeSlots
                ),
                "Unità posizionata in Panchina " + (benchIndex + 1) + "!"
            );
        }

        public bool PromoteFromBench(int benchIndex, int targetActiveIndex = -1)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.PromoteFromBench(PlayerId.PlayerOne, benchIndex, targetActiveIndex),
                "Unità promossa dalla Panchina " + (benchIndex + 1) + " in prima linea."
            );
        }

        public bool SwitchActiveWithBench(int benchIndex, int activeIndex = 0)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.SwitchActiveWithBench(PlayerId.PlayerOne, benchIndex, activeIndex),
                "Attiva " + (activeIndex + 1) + " scambiata con Panchina " + (benchIndex + 1) + "."
            );
        }

        public bool ChangePosition(FieldSlot slot, BattlePosition newPosition)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            var label =
                newPosition == BattlePosition.FaceUpDefense
                    ? "Posizione cambiata in TANK / DIFESA (ATK ÷2)."
                    : "Posizione cambiata in ATTACCO (DEF ÷2).";
            return ApplyResult(Engine.ChangePosition(PlayerId.PlayerOne, slot, newPosition), label);
        }

        public bool ActivateSpell(int handCardInstanceId, FieldSlot? targetSlot)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.ActivateSpell(PlayerId.PlayerOne, handCardInstanceId, targetSlot),
                "Magia attivata!"
            );
        }

        public bool ActivateFieldCard(int handCardInstanceId)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.ActivateFieldCard(PlayerId.PlayerOne, handCardInstanceId),
                "Carta Campo attivata! Effetti continui applicati."
            );
        }

        public bool SetTrap(int handCardInstanceId, int trapZoneIndex = -1)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.SetTrap(PlayerId.PlayerOne, handCardInstanceId, trapZoneIndex),
                "Trappola posata coperta! Si armerà nel turno avversario."
            );
        }

        public bool TransformCharacter(FieldSlot slot, string targetCardId)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.TransformCharacter(PlayerId.PlayerOne, slot, targetCardId),
                "Anello Prismatico attivato: trasformazione completata!"
            );
        }

        public bool EnterBattlePhase()
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.EnterBattlePhase(PlayerId.PlayerOne),
                "Fase di Attacco! Scegli la tua Attiva e il bersaglio avversario."
            );
        }

        public bool DeclareAttack(int attackerActiveIndex = -1, int? defenderActiveIndex = null)
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return false;
            }

            return ApplyResult(
                Engine.DeclareAttack(PlayerId.PlayerOne, attackerActiveIndex, defenderActiveIndex),
                "Attacco eseguito!"
            );
        }

        public void EndTurn()
        {
            if (!EnsureReady() || _aiTurnRunning)
            {
                return;
            }

            var result = Engine.EndTurn(PlayerId.PlayerOne);
            if (!result.Success)
            {
                LastStatusMessage = "Azione non valida: " + result.ErrorMessage;
                return;
            }

            if (Engine.Status == DuelStatus.InProgress && Engine.ActivePlayer == PlayerId.PlayerTwo)
            {
                StartCoroutine(RunAiTurnRoutine());
            }
            else if (Engine.Status == DuelStatus.Finished)
            {
                LastStatusMessage = FormatDuelEnded();
            }
        }

        public void Surrender()
        {
            if (!EnsureReady())
            {
                return;
            }

            StopAllCoroutines();
            _aiTurnRunning = false;
            ApplyResult(Engine.Surrender(PlayerId.PlayerOne), FormatDuelEnded());
        }

        public string GetPhaseDisplayName(DuelPhase phase)
        {
            switch (phase)
            {
                case DuelPhase.Draw:
                    return "Fase di Pesca";
                case DuelPhase.Main:
                    return "Fase Principale";
                case DuelPhase.Battle:
                    return "Fase di Attacco";
                case DuelPhase.End:
                    return "Fine del Turno";
                default:
                    return phase.ToString();
            }
        }

        public string FormatDuelEnded()
        {
            if (Engine == null || Engine.Status != DuelStatus.Finished)
            {
                return string.Empty;
            }

            var winnerLabel = Engine.Winner == PlayerId.PlayerOne ? "Giocatore" : "Avversario AI";
            return "Duello terminato! Vincitore: " + winnerLabel + " (" + Engine.WinReason + ").";
        }

        private IEnumerator RunAiTurnRoutine()
        {
            _aiTurnRunning = true;
            LastStatusMessage = "Turno dell'Avversario AI...";
            AddLog("--- Turno dell'Avversario AI ---");
            yield return AiTurnDelay;

            if (Engine != null && Engine.Status == DuelStatus.InProgress)
            {
                SimpleDuelAi.PlayTurn(Engine, PlayerId.PlayerTwo);
            }

            _aiTurnRunning = false;
            if (Engine != null && Engine.Status == DuelStatus.Finished)
            {
                LastStatusMessage = FormatDuelEnded();
            }
            else
            {
                LastStatusMessage = "Tocca a te! Fase di Pesca: clicca il Mazzo per pescare.";
            }
        }

        private bool EnsureReady()
        {
            return Engine != null && Catalog != null;
        }

        private bool ApplyResult(ActionResult result, string successMessage)
        {
            if (!result.Success)
            {
                LastStatusMessage = "Azione non valida: " + result.ErrorMessage;
                return false;
            }

            if (Engine.Status == DuelStatus.Finished)
            {
                LastStatusMessage = FormatDuelEnded();
            }
            else
            {
                LastStatusMessage = successMessage;
            }

            return true;
        }

        private void HandleDuelEvent(DuelEvent duelEvent)
        {
            var message = FormatEvent(duelEvent);
            if (!string.IsNullOrEmpty(message))
            {
                AddLog(message);
            }
        }

        private string FormatEvent(DuelEvent duelEvent)
        {
            if (duelEvent is CardDrawnEvent drawn)
            {
                var who = FormatPlayer(drawn.Player);
                var name = drawn.Player == PlayerId.PlayerOne ? GetCardName(drawn.CardId) : "carta";
                return "[T" + drawn.TurnNumber + "] " + who + " pesca: " + name + ".";
            }

            if (duelEvent is CardTributedEvent tributed)
            {
                return "[T"
                    + tributed.TurnNumber
                    + "] "
                    + FormatPlayer(tributed.Player)
                    + " sacrifica "
                    + GetCardName(tributed.CardId)
                    + " ("
                    + FormatSlot(tributed.Slot)
                    + ").";
            }

            if (duelEvent is CharacterSummonedEvent summoned)
            {
                var posTxt =
                    summoned.Position == BattlePosition.FaceUpDefense
                        ? " [TANK]"
                        : (summoned.Position == BattlePosition.FaceDownDefense ? " [COPERTA]" : "");
                return "[T"
                    + summoned.TurnNumber
                    + "] "
                    + FormatPlayer(summoned.Player)
                    + " evoca "
                    + GetCardName(summoned.CardId)
                    + posTxt
                    + " in "
                    + FormatSlot(summoned.Slot)
                    + (summoned.TributesPaid > 0 ? " (" + summoned.TributesPaid + " sacr.)" : "")
                    + ".";
            }

            if (duelEvent is FieldCardActivatedEvent fieldAct)
            {
                return "[T"
                    + fieldAct.TurnNumber
                    + "] "
                    + FormatPlayer(fieldAct.Player)
                    + " attiva CAMPO: "
                    + GetCardName(fieldAct.CardId)
                    + "!";
            }

            if (duelEvent is TrapSetEvent trapSet)
            {
                var name =
                    trapSet.Player == PlayerId.PlayerOne ? GetCardName(trapSet.CardId) : "coperta";
                return "[T"
                    + trapSet.TurnNumber
                    + "] "
                    + FormatPlayer(trapSet.Player)
                    + " posa TRAPPOLA ("
                    + name
                    + ").";
            }

            if (duelEvent is TrapTriggeredEvent trapTrig)
            {
                return "[T"
                    + trapTrig.TurnNumber
                    + "] ⚡ TRAPPOLA ATTIVATA! "
                    + FormatPlayer(trapTrig.Player)
                    + ": "
                    + GetCardName(trapTrig.CardId)
                    + "!";
            }

            if (duelEvent is TileTerrainChangedEvent terrainChanged)
            {
                return "[T"
                    + terrainChanged.TurnNumber
                    + "] Terreno "
                    + FormatPlayer(terrainChanged.Player)
                    + " ("
                    + FormatSlot(terrainChanged.Slot)
                    + ") -> "
                    + GetTerrainName(terrainChanged.NewUniverseId)
                    + "!";
            }

            if (duelEvent is TerrainComboUpdatedEvent combo)
            {
                if (!combo.HasAffinity)
                {
                    return string.Empty;
                }

                var parts = "";
                if (combo.TerrainGenericBonus != 0)
                {
                    parts += FormatSigned(combo.TerrainGenericBonus) + " GEN ";
                }

                if (combo.TerrainAttackBonus != 0)
                {
                    parts += FormatSigned(combo.TerrainAttackBonus) + " ATK ";
                }

                if (combo.TerrainDefenseBonus != 0)
                {
                    parts += FormatSigned(combo.TerrainDefenseBonus) + " DEF ";
                }

                if (combo.TerrainWeightModifier != 0)
                {
                    parts += FormatSigned(combo.TerrainWeightModifier) + " Peso";
                }

                return "[T"
                    + combo.TurnNumber
                    + "] Combo Terreno "
                    + FormatSlot(combo.Slot)
                    + (combo.HasResonance ? " (RISONANZA!)" : "")
                    + ": "
                    + parts.Trim()
                    + ".";
            }

            if (duelEvent is CharacterPromotedEvent promoted)
            {
                return "[T"
                    + promoted.TurnNumber
                    + "] "
                    + FormatPlayer(promoted.Player)
                    + " promuove "
                    + GetCardName(promoted.CardId)
                    + " (P"
                    + (promoted.FromBenchIndex + 1)
                    + " -> A"
                    + (promoted.ToActiveIndex + 1)
                    + ").";
            }

            if (duelEvent is ActiveSwitchedEvent switched)
            {
                return "[T"
                    + switched.TurnNumber
                    + "] "
                    + FormatPlayer(switched.Player)
                    + " scambia Attiva "
                    + (switched.ActiveIndex + 1)
                    + " con Panchina "
                    + (switched.BenchIndex + 1)
                    + ".";
            }

            if (duelEvent is CharacterTransformedEvent transformed)
            {
                return "[T"
                    + transformed.TurnNumber
                    + "] "
                    + FormatPlayer(transformed.Player)
                    + ": "
                    + GetCardName(transformed.PreviousCardId)
                    + " attiva l'Anello Prismatico -> "
                    + GetCardName(transformed.NewCardId)
                    + "!";
            }

            if (duelEvent is SpellActivatedEvent spell)
            {
                return "[T"
                    + spell.TurnNumber
                    + "] "
                    + FormatPlayer(spell.Player)
                    + " attiva MAGIA: "
                    + GetCardName(spell.CardId)
                    + ".";
            }

            if (duelEvent is AttackDeclaredEvent attack)
            {
                var who = FormatPlayer(attack.AttackerPlayer);
                if (!attack.IsDirectAttack && attack.DefenderStruckFirst)
                {
                    return "[T"
                        + attack.TurnNumber
                        + "] ⚡ Precedenza! Difensore più leggero (Peso "
                        + attack.DefenderWeight
                        + " < "
                        + attack.AttackerWeight
                        + ") colpisce per primo!";
                }

                if (!attack.IsDirectAttack && attack.DefenderWeight.HasValue)
                {
                    return "[T"
                        + attack.TurnNumber
                        + "] "
                        + who
                        + " attacca per primo (Peso "
                        + attack.AttackerWeight
                        + " vs "
                        + attack.DefenderWeight.Value
                        + ").";
                }

                return string.Empty;
            }

            if (duelEvent is BattleResolvedEvent battle)
            {
                var who = FormatPlayer(battle.AttackerPlayer);
                if (battle.IsDirectAttack)
                {
                    return "[T"
                        + battle.TurnNumber
                        + "] "
                        + who
                        + " attacca direttamente per "
                        + battle.DamageToDefenderPlayer
                        + " danni!";
                }

                return "[T"
                    + battle.TurnNumber
                    + "] Battaglia risolta: "
                    + who
                    + " (danni inflitti: "
                    + battle.DamageToDefenderPlayer
                    + ", subiti: "
                    + battle.DamageToAttackerPlayer
                    + ").";
            }

            if (duelEvent is CardDestroyedEvent destroyed)
            {
                return "[T"
                    + destroyed.TurnNumber
                    + "] "
                    + GetCardName(destroyed.CardId)
                    + " di "
                    + FormatPlayer(destroyed.Player)
                    + " viene distrutto.";
            }

            if (duelEvent is LifePointsChangedEvent lp)
            {
                return "[T"
                    + lp.TurnNumber
                    + "] LP "
                    + FormatPlayer(lp.Player)
                    + ": "
                    + lp.PreviousLifePoints
                    + " -> "
                    + lp.NewLifePoints
                    + ".";
            }

            if (duelEvent is DuelEndedEvent ended)
            {
                return "=== FINE DUELLO: vince "
                    + FormatPlayer(ended.Winner)
                    + " ("
                    + ended.Reason
                    + ") ===";
            }

            return string.Empty;
        }

        private string GetCardName(string cardId)
        {
            if (Catalog != null && Catalog.TryGetCard(cardId, out var card))
            {
                return card.Name;
            }

            return cardId;
        }

        private string GetTerrainName(string universeId)
        {
            if (
                !string.IsNullOrEmpty(universeId)
                && Catalog != null
                && Catalog.TryGetUniverse(universeId, out var universe)
            )
            {
                return string.IsNullOrEmpty(universe.TerrainName)
                    ? universe.DisplayName
                    : universe.TerrainName;
            }

            return "Neutrale";
        }

        private static string FormatPlayer(PlayerId player)
        {
            return player == PlayerId.PlayerOne ? "Giocatore" : "Avversario AI";
        }

        private static string FormatSlot(FieldSlot slot)
        {
            return slot.IsActive ? "Attiva " + (slot.Index + 1) : "Panchina " + (slot.Index + 1);
        }

        private static string FormatSigned(int value)
        {
            return value >= 0 ? "+" + value : value.ToString();
        }

        private void AddLog(string message)
        {
            _recentLog.Add(message);
            if (_recentLog.Count > MaxLogEntries)
            {
                _recentLog.RemoveAt(0);
            }
        }

        private static List<string> BuildStarterDeck()
        {
            return new List<string>
            {
                "vp_orbital_scout",
                "vp_orbital_scout",
                "vp_solar_lancer",
                "vp_aegis_commander",
                "vp_nova_sovereign",
                "nc_alley_sleuth",
                "nc_alley_sleuth",
                "nc_clockwork_warden",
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
                "sp_cometic_spark",
                "sp_orbital_beacon",
                "sp_noir_downpour",
                "fd_gravity_sanctum",
                "fd_noir_metropolis",
                "tp_lead_snare",
                "tp_aegis_counter",
                "tp_rift_ambush",
            };
        }

        private void OnDestroy()
        {
            if (Engine != null)
            {
                Engine.OnEvent -= HandleDuelEvent;
            }
        }
    }
}
