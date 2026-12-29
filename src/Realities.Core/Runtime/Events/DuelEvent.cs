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
            int cardInstanceId,
            string cardId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            FromBenchIndex = fromBenchIndex;
            CardInstanceId = cardInstanceId;
            CardId = cardId;
        }

        public PlayerId Player { get; }
        public int FromBenchIndex { get; }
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
            int benchIndex,
            int previousActiveInstanceId,
            int newActiveInstanceId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            BenchIndex = benchIndex;
            PreviousActiveInstanceId = previousActiveInstanceId;
            NewActiveInstanceId = newActiveInstanceId;
        }

        public PlayerId Player { get; }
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
            int newAttack,
            int newDefense
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            AttackDelta = attackDelta;
            DefenseDelta = defenseDelta;
            NewAttack = newAttack;
            NewDefense = newDefense;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public int AttackDelta { get; }
        public int DefenseDelta { get; }
        public int NewAttack { get; }
        public int NewDefense { get; }
    }

    public sealed class AttackDeclaredEvent : DuelEvent
    {
        public AttackDeclaredEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId attackerPlayer,
            int attackerCardInstanceId,
            bool isDirectAttack,
            int? defenderCardInstanceId
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            AttackerPlayer = attackerPlayer;
            AttackerCardInstanceId = attackerCardInstanceId;
            IsDirectAttack = isDirectAttack;
            DefenderCardInstanceId = defenderCardInstanceId;
        }

        public PlayerId AttackerPlayer { get; }
        public int AttackerCardInstanceId { get; }
        public bool IsDirectAttack { get; }
        public int? DefenderCardInstanceId { get; }
    }

    public sealed class BattleResolvedEvent : DuelEvent
    {
        public BattleResolvedEvent(
            int sequenceNumber,
            int turnNumber,
            DuelPhase phase,
            PlayerId attackerPlayer,
            bool isDirectAttack,
            bool attackerDestroyed,
            bool defenderDestroyed,
            int damageToAttackerPlayer,
            int damageToDefenderPlayer
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            AttackerPlayer = attackerPlayer;
            IsDirectAttack = isDirectAttack;
            AttackerDestroyed = attackerDestroyed;
            DefenderDestroyed = defenderDestroyed;
            DamageToAttackerPlayer = damageToAttackerPlayer;
            DamageToDefenderPlayer = damageToDefenderPlayer;
        }

        public PlayerId AttackerPlayer { get; }
        public bool IsDirectAttack { get; }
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
            int terrainAttackBonus,
            int terrainDefenseBonus,
            bool hasAffinity,
            bool hasResonance
        )
            : base(sequenceNumber, turnNumber, phase)
        {
            Player = player;
            Slot = slot;
            CardInstanceId = cardInstanceId;
            TerrainAttackBonus = terrainAttackBonus;
            TerrainDefenseBonus = terrainDefenseBonus;
            HasAffinity = hasAffinity;
            HasResonance = hasResonance;
        }

        public PlayerId Player { get; }
        public FieldSlot Slot { get; }
        public int CardInstanceId { get; }
        public int TerrainAttackBonus { get; }
        public int TerrainDefenseBonus { get; }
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
