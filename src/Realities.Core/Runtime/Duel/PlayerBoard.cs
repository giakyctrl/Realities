#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Duel
{
    public sealed class PlayerBoard
    {
        private readonly List<CardInstance> _deck = new List<CardInstance>();
        private readonly List<CardInstance> _hand = new List<CardInstance>();
        private readonly FieldCharacter?[] _benchZones;
        private readonly string?[] _benchTerrains;
        private readonly CardInstance?[] _supportZones;
        private readonly List<CardInstance> _graveyard = new List<CardInstance>();
        private readonly List<CardInstance> _banished = new List<CardInstance>();

        public PlayerBoard(
            PlayerId playerId,
            string playerName,
            int startingLifePoints,
            int benchZoneCount,
            int supportZoneCount
        )
        {
            PlayerId = playerId;
            PlayerName = playerName ?? throw new ArgumentNullException(nameof(playerName));
            LifePoints = startingLifePoints;
            _benchZones = new FieldCharacter?[benchZoneCount];
            _benchTerrains = new string?[benchZoneCount];
            _supportZones = new CardInstance?[supportZoneCount];

            Deck = new ReadOnlyCollection<CardInstance>(_deck);
            Hand = new ReadOnlyCollection<CardInstance>(_hand);
            BenchZones = Array.AsReadOnly(_benchZones);
            BenchTerrains = Array.AsReadOnly(_benchTerrains);
            SupportZones = Array.AsReadOnly(_supportZones);
            Graveyard = new ReadOnlyCollection<CardInstance>(_graveyard);
            Banished = new ReadOnlyCollection<CardInstance>(_banished);
        }

        public PlayerId PlayerId { get; }
        public string PlayerName { get; }
        public int LifePoints { get; internal set; }
        public IReadOnlyList<CardInstance> Deck { get; }
        public IReadOnlyList<CardInstance> Hand { get; }
        public FieldCharacter? ActiveCharacter { get; internal set; }
        public string? ActiveTerrain { get; internal set; }
        public IReadOnlyList<FieldCharacter?> BenchZones { get; }
        public IReadOnlyList<string?> BenchTerrains { get; }
        public IReadOnlyList<CardInstance?> SupportZones { get; }
        public IReadOnlyList<CardInstance> Graveyard { get; }
        public IReadOnlyList<CardInstance> Banished { get; }
        public bool HasDrawnThisTurn { get; internal set; }
        public int NormalSummonsUsedThisTurn { get; internal set; }
        public int SwitchesUsedThisTurn { get; internal set; }

        public bool HasAnyBenchCharacters
        {
            get
            {
                for (var i = 0; i < _benchZones.Length; i++)
                {
                    if (_benchZones[i] != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool HasAnyCharacters => ActiveCharacter != null || HasAnyBenchCharacters;

        public FieldCharacter? GetBenchCharacter(int benchIndex)
        {
            if (benchIndex < 0 || benchIndex >= _benchZones.Length)
            {
                return null;
            }

            return _benchZones[benchIndex];
        }

        public FieldCharacter? GetCharacter(FieldSlot slot)
        {
            return slot.IsActive ? ActiveCharacter : GetBenchCharacter(slot.BenchIndex);
        }

        public string? GetTerrain(FieldSlot slot)
        {
            if (slot.IsActive)
            {
                return ActiveTerrain;
            }

            if (slot.BenchIndex < 0 || slot.BenchIndex >= _benchTerrains.Length)
            {
                return null;
            }

            return _benchTerrains[slot.BenchIndex];
        }

        internal List<CardInstance> InternalDeck => _deck;
        internal List<CardInstance> InternalHand => _hand;
        internal FieldCharacter?[] InternalBenchZones => _benchZones;
        internal CardInstance?[] InternalSupportZones => _supportZones;
        internal List<CardInstance> InternalGraveyard => _graveyard;
        internal List<CardInstance> InternalBanished => _banished;

        internal void SetCharacter(FieldSlot slot, FieldCharacter? character)
        {
            if (slot.IsActive)
            {
                ActiveCharacter = character;
            }
            else
            {
                _benchZones[slot.BenchIndex] = character;
            }
        }

        internal void SetTerrain(FieldSlot slot, string? universeId)
        {
            if (slot.IsActive)
            {
                ActiveTerrain = universeId;
            }
            else
            {
                _benchTerrains[slot.BenchIndex] = universeId;
            }
        }

        internal void ResetTurnFlags()
        {
            HasDrawnThisTurn = false;
            NormalSummonsUsedThisTurn = 0;
            SwitchesUsedThisTurn = 0;

            if (ActiveCharacter != null)
            {
                ActiveCharacter.HasAttackedThisTurn = false;
                ActiveCharacter.HasChangedPositionThisTurn = false;
                ActiveCharacter.HasTransformedThisTurn = false;
            }

            for (var i = 0; i < _benchZones.Length; i++)
            {
                var character = _benchZones[i];
                if (character != null)
                {
                    character.HasAttackedThisTurn = false;
                    character.HasChangedPositionThisTurn = false;
                    character.HasTransformedThisTurn = false;
                }
            }
        }
    }
}
