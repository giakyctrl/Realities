#nullable enable
using Realities.Core.Duel;

namespace Realities.Core.Events
{
    public abstract class DuelEvent
    {
        protected DuelEvent(int sequenceNumber, int turnNumber, DuelPhase phase)
        {
            SequenceNumber = sequenceNumber;
            TurnNumber = turnNumber;
            Phase = phase;
        }

        public int SequenceNumber { get; }
        public int TurnNumber { get; }
        public DuelPhase Phase { get; }
    }

    public sealed class DuelStartedEvent : DuelEvent
    {
        public DuelStartedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            string playerOneName,
            string playerTwoName,
            int startingLifePoints
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            PlayerOneName = playerOneName;
            PlayerTwoName = playerTwoName;
            StartingLifePoints = startingLifePoints;
        }

        public string PlayerOneName { get; }
        public string PlayerTwoName { get; }
        public int StartingLifePoints { get; }
    }

    public sealed class TurnStartedEvent : DuelEvent
    {
        public TurnStartedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId activePlayer
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            ActivePlayer = activePlayer;
        }

        public PlayerId ActivePlayer { get; }
    }

    public sealed class PhaseChangedEvent : DuelEvent
    {
        public PhaseChangedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase previousPhase,
            DuelPhase newPhase
        )
            : base(sequenceNumber, turnNumber, newPhase)
        {
            PreviousPhase = previousPhase;
            NewPhase = newPhase;
        }

        public DuelPhase PreviousPhase { get; }
        public DuelPhase NewPhase { get; }
    }

    public sealed class CardDrawnEvent : DuelEvent
    {
        public CardDrawnEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
    }

    public sealed class CardTributedEvent : DuelEvent
    {
        public CardTributedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
    }

    public sealed class CharacterSummonedEvent : DuelEvent
    {
        public CharacterSummonedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            string cardId,
            BattlePosition position,
            int tributesPaid
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
            Position = position;
            TributesPaid = tributesPaid;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
        public BattlePosition Position { get; }
        public int TributesPaid { get; }
    }

    public sealed class CharacterPromotedEvent : DuelEvent
    {
        public CharacterPromotedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int fromBenchIndex,
            int toActiveIndex,
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            FromBenchIndex = fromBenchIndex;
            ToActiveIndex = toActiveIndex;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public int FromBenchIndex { get; }
        public int ToActiveIndex { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
    }

    public sealed class ActiveSwitchedEvent : DuelEvent
    {
        public ActiveSwitchedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int activeIndex,
            int benchIndex,
            int previousActiveInstanceId,
            int newActiveInstanceId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            ActiveIndex = activeIndex;
            BenchIndex = benchIndex;
            PreviousActiveInstanceId = previousActiveInstanceId;
            NewActiveInstanceId = newActiveInstanceId;
        }

        public PlayerId Player { get; }
        public int ActiveIndex { get; }
        public int BenchIndex { get; }
        public int PreviousActiveInstanceId { get; }
        public int NewActiveInstanceId { get; }
    }

    public sealed class PositionChangedEvent : DuelEvent
    {
        public PositionChangedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            BattlePosition previousPosition,
            BattlePosition newPosition
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            PreviousPosition = previousPosition;
            NewPosition = newPosition;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public BattlePosition PreviousPosition { get; }
        public BattlePosition NewPosition { get; }
    }

    public sealed class SpellActivatedEvent : DuelEvent
    {
        public SpellActivatedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int cardInstanceId,
            string cardId,
            FieldSlot? targetSlot
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
            TargetSlot = targetSlot;
        }

        public PlayerId Player { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
        public FieldSlot? TargetSlot { get; }
    }

    public sealed class FieldCardActivatedEvent : DuelEvent
    {
        public FieldCardActivatedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int cardInstanceId,
            string cardId,
            string? replacedCardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
            ReplacedCardId = replacedCardId;
        }

        public PlayerId Player { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
        public string? ReplacedCardId { get; }
    }

    public sealed class TrapSetEvent : DuelEvent
    {
        public TrapSetEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int trapZoneIndex,
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            TrapZoneIndex = trapZoneIndex;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public int TrapZoneIndex { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
    }

    public sealed class TrapTriggeredEvent : DuelEvent
    {
        public TrapTriggeredEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int trapZoneIndex,
            int cardInstanceId,
            string cardId,
            FieldSlot? targetSlot
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            TrapZoneIndex = trapZoneIndex;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
            TargetSlot = targetSlot;
        }

        public PlayerId Player { get; }
        public int TrapZoneIndex { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
        public FieldSlot? TargetSlot { get; }
    }

    public sealed class StatsModifiedEvent : DuelEvent
    {
        public StatsModifiedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            int attackDelta,
            int defenseDelta,
            int genericDelta,
            int weightDelta,
            int newAttack,
            int newDefense,
            int newWeight
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            AttackDelta = attackDelta;
            DefenseDelta = defenseDelta;
            GenericDelta = genericDelta;
            WeightDelta = weightDelta;
            NewAttack = newAttack;
            NewDefense = newDefense;
            NewWeight = newWeight;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public int AttackDelta { get; }
        public int DefenseDelta { get; }
        public int GenericDelta { get; }
        public int WeightDelta { get; }
        public int NewAttack { get; }
        public int NewDefense { get; }
        public int NewWeight { get; }
    }

    public sealed class AttackDeclaredEvent : DuelEvent
    {
        public AttackDeclaredEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId attackerPlayer,
            FieldSlot attackerSlot,
            int attackerCardInstanceId,
            bool isDirectAttack,
            FieldSlot? defenderSlot,
            int? defenderCardInstanceId,
            bool defenderStruckFirst,
            int attackerWeight,
            int? defenderWeight
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            AttackerPlayer = attackerPlayer;
            AttackerSlot = attackerSlot;
            AttackerCardInstanceId = attackerCardInstanceId;
            IsDirectAttack = isDirectAttack;
            DefenderSlot = defenderSlot;
            DefenderCardInstanceId = defenderCardInstanceId;
            DefenderStruckFirst = defenderStruckFirst;
            AttackerWeight = attackerWeight;
            DefenderWeight = defenderWeight;
        }

        public PlayerId AttackerPlayer { get; }
        public FieldSlot AttackerSlot { get; }
        public int AttackerCardInstanceId { get; }
        public bool IsDirectAttack { get; }
        public FieldSlot? DefenderSlot { get; }
        public int? DefenderCardInstanceId { get; }
        public bool DefenderStruckFirst { get; }
        public int AttackerWeight { get; }
        public int? DefenderWeight { get; }
    }

    public sealed class BattleResolvedEvent : DuelEvent
    {
        public BattleResolvedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId attackerPlayer,
            FieldSlot attackerSlot,
            FieldSlot? defenderSlot,
            bool isDirectAttack,
            bool defenderStruckFirst,
            bool attackerDestroyed,
            bool defenderDestroyed,
            int damageToAttackerPlayer,
            int damageToDefenderPlayer
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            AttackerPlayer = attackerPlayer;
            AttackerSlot = attackerSlot;
            DefenderSlot = defenderSlot;
            IsDirectAttack = isDirectAttack;
            DefenderStruckFirst = defenderStruckFirst;
            AttackerDestroyed = attackerDestroyed;
            DefenderDestroyed = defenderDestroyed;
            DamageToAttackerPlayer = damageToAttackerPlayer;
            DamageToDefenderPlayer = damageToDefenderPlayer;
        }

        public PlayerId AttackerPlayer { get; }
        public FieldSlot AttackerSlot { get; }
        public FieldSlot? DefenderSlot { get; }
        public bool IsDirectAttack { get; }
        public bool DefenderStruckFirst { get; }
        public bool AttackerDestroyed { get; }
        public bool DefenderDestroyed { get; }
        public int DamageToAttackerPlayer { get; }
        public int DamageToDefenderPlayer { get; }
    }

    public sealed class CardDestroyedEvent : DuelEvent
    {
        public CardDestroyedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public string CardId { get; }
    }

    public sealed class LifePointsChangedEvent : DuelEvent
    {
        public LifePointsChangedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            int previousLifePoints,
            int newLifePoints
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            PreviousLifePoints = previousLifePoints;
            NewLifePoints = newLifePoints;
        }

        public PlayerId Player { get; }
        public int PreviousLifePoints { get; }
        public int NewLifePoints { get; }
    }

    public sealed class DuelEndedEvent : DuelEvent
    {
        public DuelEndedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId winner,
            WinReason reason
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Winner = winner;
            Reason = reason;
        }

        public PlayerId Winner { get; }
        public WinReason Reason { get; }
    }

    public sealed class TileTerrainChangedEvent : DuelEvent
    {
        public TileTerrainChangedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            string? previousUniverseId,
            string? newUniverseId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            PreviousUniverseId = previousUniverseId;
            NewUniverseId = newUniverseId;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public string? PreviousUniverseId { get; }
        public string? NewUniverseId { get; }
    }

    public sealed class TerrainComboUpdatedEvent : DuelEvent
    {
        public TerrainComboUpdatedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            int terrainGenericBonus,
            int terrainAttackBonus,
            int terrainDefenseBonus,
            int terrainWeightModifier,
            bool hasAffinity,
            bool hasResonance
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            TerrainGenericBonus = terrainGenericBonus;
            TerrainAttackBonus = terrainAttackBonus;
            TerrainDefenseBonus = terrainDefenseBonus;
            TerrainWeightModifier = terrainWeightModifier;
            HasAffinity = hasAffinity;
            HasResonance = hasResonance;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public int TerrainGenericBonus { get; }
        public int TerrainAttackBonus { get; }
        public int TerrainDefenseBonus { get; }
        public int TerrainWeightModifier { get; }
        public bool HasAffinity { get; }
        public bool HasResonance { get; }
    }

    public sealed class CharacterTransformedEvent : DuelEvent
    {
        public CharacterTransformedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId player,
            FieldSlot slot,
            int cardInstanceId,
            string previousCardId,
            string newCardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            PreviousCardId = previousCardId;
            NewCardId = newCardId;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public string PreviousCardId { get; }
        public string NewCardId { get; }
    }
}
