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
        public int AttackModifier { get; internal set; }
        public int DefenseModifier { get; internal set; }
        public int CurrentAttack => Math.Max(0, Card.Definition.Attack + AttackModifier);
        public int CurrentDefense => Math.Max(0, Card.Definition.Defense + DefenseModifier);
        public int SummonedTurn { get; }
        public bool HasAttackedThisTurn { get; internal set; }
        public bool HasChangedPositionThisTurn { get; internal set; }
    }
}
