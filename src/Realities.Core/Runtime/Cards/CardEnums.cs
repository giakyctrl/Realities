#nullable enable
namespace Realities.Core.Cards
{
    public enum CardType
    {
        Hero = 0,
        Villain = 1,
        Spell = 2,
        Trap = 3,
        Field = 4,
    }

    public static class CardTypeExtensions
    {
        public static bool IsUnit(this CardType type)
        {
            return type == CardType.Hero || type == CardType.Villain;
        }

        public static string ToItalianLabel(this CardType type)
        {
            switch (type)
            {
                case CardType.Hero:
                    return "EROE";
                case CardType.Villain:
                    return "CATTIVO";
                case CardType.Spell:
                    return "MAGIA";
                case CardType.Trap:
                    return "TRAPPOLA";
                case CardType.Field:
                    return "CAMPO";
                default:
                    return type.ToString().ToUpperInvariant();
            }
        }
    }

    public enum EffectTrigger
    {
        None = 0,
        OnSummon = 1,
        OnTributeSummon = 2,
        OnActivate = 3,
        OnTransform = 4,
        OnOpponentAttack = 5,
        OnOpponentSummon = 6,
        PassiveField = 7,
    }

    public enum EffectActionType
    {
        None = 0,
        DrawCards = 1,
        DealDamage = 2,
        HealLifePoints = 3,
        BoostAttack = 4,
        TerraformSlot = 5,
        BoostDefense = 6,
        ModifyGeneric = 7,
        ModifyWeight = 8,
        ModifyOpponentAttack = 9,
        ModifyOpponentDefense = 10,
        ModifyOpponentWeight = 11,
    }
}
