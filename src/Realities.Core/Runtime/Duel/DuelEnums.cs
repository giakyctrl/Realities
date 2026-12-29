#nullable enable
namespace Realities.Core.Duel
{
    public enum PlayerId
    {
        PlayerOne = 0,
        PlayerTwo = 1,
    }

    public static class PlayerIdExtensions
    {
        public static PlayerId Opponent(this PlayerId player)
        {
            return player == PlayerId.PlayerOne ? PlayerId.PlayerTwo : PlayerId.PlayerOne;
        }
    }

    public enum DuelPhase
    {
        Draw = 0,
        Main = 1,
        Battle = 2,
        End = 3,
    }

    public enum BattlePosition
    {
        FaceUpAttack = 0,
        FaceUpDefense = 1,
        FaceDownDefense = 2,
    }

    public enum ActiveFormation
    {
        Empty = 0,
        SingleAttacker = 1,
        SingleTank = 2,
        TankShieldingAttacker = 3,
        DualTanks = 4,
        DualAttackers = 5,
    }

    public enum DuelStatus
    {
        InProgress = 0,
        Finished = 1,
    }

    public enum WinReason
    {
        None = 0,
        LifePointsDepleted = 1,
        DeckOut = 2,
        Surrender = 3,
    }

    public enum ActionErrorCode
    {
        None = 0,
        DuelAlreadyFinished = 1,
        NotActivePlayer = 2,
        InvalidPhase = 3,
        BattleNotAllowedOnFirstTurn = 4,
        NormalSummonLimitReached = 5,
        CardNotInHand = 6,
        InvalidCardType = 7,
        InvalidPosition = 8,
        InvalidZoneIndex = 9,
        ZoneOccupied = 10,
        InvalidTributeCount = 11,
        InvalidTributeTarget = 12,
        DuplicateTributeTarget = 13,
        CharacterNotFound = 14,
        AlreadyAttacked = 15,
        CannotAttackInDefense = 16,
        DirectAttackBlocked = 17,
        CannotChangePositionSameTurn = 18,
        PositionAlreadyChanged = 19,
        InvalidTarget = 20,
        MustDrawFirst = 21,
        ActiveSlotOccupied = 22,
        ActiveSlotEmpty = 23,
        SwitchLimitReached = 24,
        CannotTransform = 25,
        AlreadyTransformedThisTurn = 26,
        InvalidTransformTarget = 27,
        CostFourRequiresBothActivesAndTwoBench = 28,
        TargetBlockedByTank = 29,
        TrapZoneFull = 30,
        CannotAttackFromBench = 31,
        FaceDownCannotAttack = 32,
        ExcessTributesProvided = 33,
    }
}
