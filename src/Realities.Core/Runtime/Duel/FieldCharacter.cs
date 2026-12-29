#nullable enable
using System;

namespace Realities.Core.Duel
{
    public sealed class FieldCharacter
    {
        public FieldCharacter(CardInstance card, BattlePosition position, int summonedTurn)
        {
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Position = position;
            SummonedTurn = summonedTurn;
        }

        public CardInstance Card { get; }
        public BattlePosition Position { get; internal set; }
        public bool IsOnActiveSlot { get; internal set; }
        public bool IsTank =>
            Position == BattlePosition.FaceUpDefense || Position == BattlePosition.FaceDownDefense;
        public bool IsAttacker => Position == BattlePosition.FaceUpAttack;
        public int EffectiveTributeValue => Math.Max(1, Card.Definition.TributeValue);

        // Explicit Spell/Trap modifiers
        public int ExplicitAttackModifier { get; internal set; }
        public int ExplicitDefenseModifier { get; internal set; }
        public int ExplicitGenericModifier { get; internal set; }
        public int ExplicitWeightModifier { get; internal set; }

        // Recomputed Terrain modifiers
        public int TerrainGenericBonus { get; internal set; }
        public int TerrainAttackBonus { get; internal set; }
        public int TerrainDefenseBonus { get; internal set; }
        public int TerrainWeightModifier { get; internal set; }
        public bool HasTerrainAffinity { get; internal set; }
        public bool HasTerrainResonance { get; internal set; }

        // Recomputed Continuous Field Card modifiers
        public int FieldGenericBonus { get; internal set; }
        public int FieldAttackBonus { get; internal set; }
        public int FieldDefenseBonus { get; internal set; }
        public int FieldWeightModifier { get; internal set; }

        public int TotalGenericBonus =>
            ExplicitGenericModifier + TerrainGenericBonus + FieldGenericBonus;
        public int TotalExplicitAttackBonus =>
            ExplicitAttackModifier + TerrainAttackBonus + FieldAttackBonus;
        public int TotalExplicitDefenseBonus =>
            ExplicitDefenseModifier + TerrainDefenseBonus + FieldDefenseBonus;
        public int TotalWeightModifier =>
            ExplicitWeightModifier + TerrainWeightModifier + FieldWeightModifier;

        public int CurrentAttack
        {
            get
            {
                if (IsOnActiveSlot && IsTank)
                {
                    return Math.Max(0, (Card.Definition.Attack / 2) + TotalExplicitAttackBonus);
                }

                if (IsOnActiveSlot && IsAttacker)
                {
                    return Math.Max(
                        0,
                        Card.Definition.Attack + TotalGenericBonus + TotalExplicitAttackBonus
                    );
                }

                return Math.Max(
                    0,
                    Card.Definition.Attack
                        + TotalExplicitAttackBonus
                        + (IsAttacker ? TotalGenericBonus : 0)
                );
            }
        }

        public int CurrentDefense
        {
            get
            {
                if (IsOnActiveSlot && IsAttacker)
                {
                    return Math.Max(0, (Card.Definition.Defense / 2) + TotalExplicitDefenseBonus);
                }

                if (IsOnActiveSlot && IsTank)
                {
                    return Math.Max(
                        0,
                        Card.Definition.Defense + TotalGenericBonus + TotalExplicitDefenseBonus
                    );
                }

                return Math.Max(
                    0,
                    Card.Definition.Defense
                        + TotalExplicitDefenseBonus
                        + (IsTank ? TotalGenericBonus : 0)
                );
            }
        }

        public int CurrentWeight => Math.Max(1, Card.Definition.Weight + TotalWeightModifier);

        public int SummonedTurn { get; }
        public bool HasAttackedThisTurn { get; internal set; }
        public bool HasChangedPositionThisTurn { get; internal set; }
        public bool HasTransformedThisTurn { get; internal set; }
    }
}
