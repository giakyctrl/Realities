using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public sealed class DuelPrototypeHud : MonoBehaviour
    {
        private DuelSessionController _controller;
        private readonly List<FieldSlot> _selectedTributes = new List<FieldSlot>();
        private Vector2 _logScroll;
        private Vector2 _handScroll;
        private Vector2 _mainScroll;

        private void Awake()
        {
            _controller = GetComponent<DuelSessionController>();
        }

        private void OnGUI()
        {
            if (_controller == null || _controller.Engine == null)
            {
                GUILayout.Label("Inizializzazione di Realities...");
                return;
            }

            var engine = _controller.Engine;
            var p1 = engine.GetBoard(PlayerId.PlayerOne);
            var p2 = engine.GetBoard(PlayerId.PlayerTwo);

            GUILayout.BeginArea(new Rect(12, 12, Screen.width - 24, Screen.height - 24));
            _mainScroll = GUILayout.BeginScrollView(_mainScroll);

            DrawHeader(engine, p1, p2);
            GUILayout.Space(6);

            DrawOpponentBoard(p2);
            GUILayout.Space(6);

            DrawPlayerBoard(engine, p1);
            GUILayout.Space(6);

            DrawPhaseControls(engine, p1);
            GUILayout.Space(6);

            DrawPlayerHand(engine, p1);
            GUILayout.Space(6);

            DrawLog();

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private void DrawHeader(DuelEngine engine, PlayerBoard p1, PlayerBoard p2)
        {
            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "REALITIES — Prototipo Duello | Turno "
                    + engine.TurnNumber
                    + " | "
                    + _controller.GetPhaseDisplayName(engine.CurrentPhase)
            );
            if (GUILayout.Button("Nuovo Duello", GUILayout.Width(130)))
            {
                _selectedTributes.Clear();
                _controller.StartNewDuel(engine.TurnNumber * 31 + 7);
            }

            if (
                engine.Status == DuelStatus.InProgress
                && GUILayout.Button("Arrenditi", GUILayout.Width(100))
            )
            {
                _selectedTributes.Clear();
                _controller.Surrender();
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(
                "Giocatore LP: "
                    + p1.LifePoints
                    + " | Mazzo: "
                    + p1.Deck.Count
                    + " | Cimitero: "
                    + p1.Graveyard.Count
            );
            GUILayout.Label(
                "Avversario AI LP: "
                    + p2.LifePoints
                    + " | Mazzo: "
                    + p2.Deck.Count
                    + " | Cimitero: "
                    + p2.Graveyard.Count
            );
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(_controller.LastStatusMessage))
            {
                GUILayout.Label("Stato: " + _controller.LastStatusMessage);
            }

            GUILayout.EndVertical();
        }

        private void DrawOpponentBoard(PlayerBoard p2)
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label("CAMPO AVVERSARIO AI");
            GUILayout.BeginHorizontal();
            DrawSlotSummary("ATTIVA", p2.ActiveCharacter, true);
            for (var i = 0; i < p2.BenchZones.Count; i++)
            {
                DrawSlotSummary("PANCHINA " + (i + 1), p2.BenchZones[i], true);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawPlayerBoard(DuelEngine engine, PlayerBoard p1)
        {
            var canManageBoard =
                engine.Status == DuelStatus.InProgress
                && engine.ActivePlayer == PlayerId.PlayerOne
                && engine.CurrentPhase == DuelPhase.Main;

            GUILayout.BeginVertical("box");
            GUILayout.BeginHorizontal();
            GUILayout.Label("TUO CAMPO (Tributi selezionati: " + _selectedTributes.Count + ")");
            if (
                _selectedTributes.Count > 0
                && GUILayout.Button("Azzera Tributi", GUILayout.Width(120))
            )
            {
                _selectedTributes.Clear();
            }

            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            DrawPlayerSlot(
                engine,
                p1,
                FieldSlot.Active,
                "ATTIVA",
                p1.ActiveCharacter,
                canManageBoard
            );
            for (var i = 0; i < p1.BenchZones.Count; i++)
            {
                DrawPlayerSlot(
                    engine,
                    p1,
                    FieldSlot.Bench(i),
                    "PANCHINA " + (i + 1),
                    p1.BenchZones[i],
                    canManageBoard
                );
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        private void DrawPlayerSlot(
            DuelEngine engine,
            PlayerBoard p1,
            FieldSlot slot,
            string title,
            FieldCharacter character,
            bool canManageBoard
        )
        {
            GUILayout.BeginVertical("box", GUILayout.Width(220), GUILayout.MinHeight(115));
            GUILayout.Label(title);

            if (character == null)
            {
                GUILayout.Label("(Vuoto)");
            }
            else
            {
                var def = character.Card.Definition;
                GUILayout.Label(def.Name + " [Lv." + def.Level + "]");
                GUILayout.Label(
                    "ATK "
                        + character.CurrentAttack
                        + " / DEF "
                        + character.CurrentDefense
                        + " ("
                        + FormatPosition(character.Position)
                        + ")"
                );

                if (canManageBoard)
                {
                    var isSelected = _selectedTributes.Contains(slot);
                    var toggleLabel = isSelected ? "Deseleziona Tributo" : "Segna come Tributo";
                    if (GUILayout.Button(toggleLabel))
                    {
                        if (isSelected)
                        {
                            _selectedTributes.Remove(slot);
                        }
                        else
                        {
                            _selectedTributes.Add(slot);
                        }
                    }

                    if (slot.IsBench && p1.ActiveCharacter == null)
                    {
                        if (GUILayout.Button("Promuovi ad Attiva"))
                        {
                            _selectedTributes.Clear();
                            _controller.PromoteFromBench(slot.BenchIndex);
                        }
                    }
                    else if (
                        slot.IsBench
                        && p1.ActiveCharacter != null
                        && p1.SwitchesUsedThisTurn < engine.Rules.SwitchesPerTurn
                    )
                    {
                        if (GUILayout.Button("Scambia con Attiva"))
                        {
                            _selectedTributes.Clear();
                            _controller.SwitchActiveWithBench(slot.BenchIndex);
                        }
                    }

                    if (
                        character.SummonedTurn < engine.TurnNumber
                        && !character.HasChangedPositionThisTurn
                    )
                    {
                        var nextPosition =
                            character.Position == BattlePosition.FaceUpAttack
                                ? BattlePosition.FaceUpDefense
                                : BattlePosition.FaceUpAttack;
                        var label =
                            nextPosition == BattlePosition.FaceUpAttack
                                ? "Metti in Attacco"
                                : "Metti in Difesa";
                        if (GUILayout.Button(label))
                        {
                            _controller.ChangePosition(slot, nextPosition);
                        }
                    }
                }
            }

            GUILayout.EndVertical();
        }

        private void DrawSlotSummary(string title, FieldCharacter character, bool hideFaceDown)
        {
            GUILayout.BeginVertical("box", GUILayout.Width(220), GUILayout.MinHeight(80));
            GUILayout.Label(title);
            if (character == null)
            {
                GUILayout.Label("(Vuoto)");
            }
            else if (hideFaceDown && character.Position == BattlePosition.FaceDownDefense)
            {
                GUILayout.Label("Carta Coperta");
            }
            else
            {
                var def = character.Card.Definition;
                GUILayout.Label(def.Name + " [Lv." + def.Level + "]");
                GUILayout.Label(
                    "ATK "
                        + character.CurrentAttack
                        + " / DEF "
                        + character.CurrentDefense
                        + " ("
                        + FormatPosition(character.Position)
                        + ")"
                );
            }

            GUILayout.EndVertical();
        }

        private void DrawPhaseControls(DuelEngine engine, PlayerBoard p1)
        {
            GUILayout.BeginHorizontal("box");

            if (engine.Status == DuelStatus.Finished)
            {
                GUILayout.Label(_controller.FormatDuelEnded());
                if (GUILayout.Button("Gioca Ancora", GUILayout.Width(140)))
                {
                    _selectedTributes.Clear();
                    _controller.StartNewDuel(engine.TurnNumber * 17 + 99);
                }

                GUILayout.EndHorizontal();
                return;
            }

            if (engine.ActivePlayer != PlayerId.PlayerOne)
            {
                GUILayout.Label("Turno Avversario AI in corso...");
                GUILayout.EndHorizontal();
                return;
            }

            if (engine.CurrentPhase == DuelPhase.Draw)
            {
                if (GUILayout.Button("Pesca Carta dal Mazzo", GUILayout.Height(36)))
                {
                    _controller.DrawCard();
                }
            }
            else if (engine.CurrentPhase == DuelPhase.Main)
            {
                if (
                    !(engine.TurnNumber == 1 && engine.Rules.FirstPlayerSkipsBattle)
                    && GUILayout.Button("Vai a Fase di Attacco", GUILayout.Height(32))
                )
                {
                    _controller.EnterBattlePhase();
                }

                if (GUILayout.Button("Fine Turno", GUILayout.Height(32)))
                {
                    _selectedTributes.Clear();
                    _controller.EndTurn();
                }
            }
            else if (engine.CurrentPhase == DuelPhase.Battle)
            {
                var active = p1.ActiveCharacter;
                if (
                    active != null
                    && active.Position == BattlePosition.FaceUpAttack
                    && !active.HasAttackedThisTurn
                    && GUILayout.Button("Attacca con Carta Attiva!", GUILayout.Height(36))
                )
                {
                    _controller.DeclareAttack();
                }

                if (GUILayout.Button("Fine Turno", GUILayout.Height(36)))
                {
                    _selectedTributes.Clear();
                    _controller.EndTurn();
                }
            }
            else
            {
                if (GUILayout.Button("Fine Turno", GUILayout.Height(32)))
                {
                    _selectedTributes.Clear();
                    _controller.EndTurn();
                }
            }

            GUILayout.EndHorizontal();
        }

        private void DrawPlayerHand(DuelEngine engine, PlayerBoard p1)
        {
            var canPlayCards =
                engine.Status == DuelStatus.InProgress
                && engine.ActivePlayer == PlayerId.PlayerOne
                && engine.CurrentPhase == DuelPhase.Main;

            GUILayout.BeginVertical("box");
            GUILayout.Label("TUA MANO (" + p1.Hand.Count + " carte)");
            _handScroll = GUILayout.BeginScrollView(_handScroll, GUILayout.Height(185));
            GUILayout.BeginHorizontal();

            for (var i = 0; i < p1.Hand.Count; i++)
            {
                var card = p1.Hand[i];
                var def = card.Definition;
                var requiredTributes = engine.Rules.GetRequiredTributes(def);

                GUILayout.BeginVertical("box", GUILayout.Width(210), GUILayout.MinHeight(155));
                GUILayout.Label(def.Name);
                GUILayout.Label("Universo: " + def.UniverseId);

                if (def.CardType == CardType.Character)
                {
                    GUILayout.Label(
                        "Lv." + def.Level + " | ATK " + def.Attack + " / DEF " + def.Defense
                    );
                    if (requiredTributes > 0)
                    {
                        GUILayout.Label("Tributi richiesti: " + requiredTributes);
                    }

                    if (
                        canPlayCards
                        && p1.NormalSummonsUsedThisTurn < engine.Rules.NormalSummonsPerTurn
                    )
                    {
                        var tributes = BuildTributeArray();
                        if (GUILayout.Button("Evoca come Attiva"))
                        {
                            _controller.SummonToActive(
                                card.InstanceId,
                                BattlePosition.FaceUpAttack,
                                tributes
                            );
                            _selectedTributes.Clear();
                        }

                        if (GUILayout.Button("Attiva (Difesa)"))
                        {
                            _controller.SummonToActive(
                                card.InstanceId,
                                BattlePosition.FaceDownDefense,
                                tributes
                            );
                            _selectedTributes.Clear();
                        }

                        GUILayout.BeginHorizontal();
                        for (var b = 0; b < p1.BenchZones.Count; b++)
                        {
                            if (GUILayout.Button("P" + (b + 1)))
                            {
                                _controller.SummonToBench(
                                    card.InstanceId,
                                    b,
                                    BattlePosition.FaceUpAttack,
                                    tributes
                                );
                                _selectedTributes.Clear();
                            }
                        }

                        GUILayout.EndHorizontal();
                    }
                }
                else
                {
                    GUILayout.Label("Tipo: Magia");
                    GUILayout.Label(def.Description);
                    if (canPlayCards)
                    {
                        var needsTarget = SpellRequiresFriendlyTarget(def);
                        if (needsTarget)
                        {
                            if (p1.ActiveCharacter != null && GUILayout.Button("Usa su Attiva"))
                            {
                                _controller.ActivateSpell(card.InstanceId, FieldSlot.Active);
                            }

                            GUILayout.BeginHorizontal();
                            for (var b = 0; b < p1.BenchZones.Count; b++)
                            {
                                if (p1.BenchZones[b] != null && GUILayout.Button("P" + (b + 1)))
                                {
                                    _controller.ActivateSpell(card.InstanceId, FieldSlot.Bench(b));
                                }
                            }

                            GUILayout.EndHorizontal();
                        }
                        else if (GUILayout.Button("Attiva Magia"))
                        {
                            _controller.ActivateSpell(card.InstanceId, null);
                        }
                    }
                }

                GUILayout.EndVertical();
            }

            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private void DrawLog()
        {
            GUILayout.BeginVertical("box");
            GUILayout.Label("REGISTRO EVENTI");
            _logScroll = GUILayout.BeginScrollView(_logScroll, GUILayout.Height(140));
            var log = _controller.RecentLog;
            for (var i = log.Count - 1; i >= 0; i--)
            {
                GUILayout.Label(log[i]);
            }

            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }

        private FieldSlot[] BuildTributeArray()
        {
            return _selectedTributes.ToArray();
        }

        private static bool SpellRequiresFriendlyTarget(CardDefinition def)
        {
            for (var i = 0; i < def.Effects.Count; i++)
            {
                if (
                    def.Effects[i].Trigger == EffectTrigger.OnActivate
                    && def.Effects[i].RequiresFriendlyTarget
                )
                {
                    return true;
                }
            }

            return false;
        }

        private static string FormatPosition(BattlePosition position)
        {
            switch (position)
            {
                case BattlePosition.FaceUpAttack:
                    return "ATK";
                case BattlePosition.FaceUpDefense:
                    return "DEF";
                case BattlePosition.FaceDownDefense:
                    return "Coperta";
                default:
                    return position.ToString();
            }
        }
    }
}
