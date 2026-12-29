#nullable enable
namespace Realities.Core.Cards
{
    public enum CardType
    {
        Character = 0,
        Spell = 1,
        Trap = 2,
    }

    public enum EffectTrigger
    {
        None = 0,
        OnSummon = 1,
        OnTributeSummon = 2,
        OnActivate = 3,
        OnTransform = 4,
    }

    public enum EffectActionType
    {
        None = 0,
        DrawCards = 1,
        DealDamage = 2,
        HealLifePoints = 3,
        BoostAttack = 4,
        TerraformSlot = 5,
    }
}
