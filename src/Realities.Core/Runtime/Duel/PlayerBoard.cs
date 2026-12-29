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
        private readonly FieldCharacter?[] _activeZones;
        private readonly string?[] _activeTerrains;
        private readonly FieldCharacter?[] _benchZones;
        private readonly string?[] _benchTerrains;
        private readonly CardInstance?[] _trapZones;
        private readonly int[] _trapSetTurns;
        private readonly List<CardInstance> _graveyard = new List<CardInstance>();
        private readonly List<CardInstance> _banished = new List<CardInstance>();

        public PlayerBoard(
            PlayerId playerId,
            string playerName,
            int startingLifePoints,
            int activeZoneCount,
            int benchZoneCount,
            int trapZoneCount
        )
        {
            PlayerId = playerId;
            PlayerName = playerName ?? throw new ArgumentNullException(nameof(playerName));
            LifePoints = startingLifePoints;
            _activeZones = new FieldCharacter?[activeZoneCount];
            _activeTerrains = new string?[activeZoneCount];
            _benchZones = new FieldCharacter?[benchZoneCount];
            _benchTerrains = new string?[benchZoneCount];
            _trapZones = new CardInstance?[trapZoneCount];
            _trapSetTurns = new int[trapZoneCount];

            Deck = new ReadOnlyCollection<CardInstance>(_deck);
            Hand = new ReadOnlyCollection<CardInstance>(_hand);
            ActiveZones = Array.AsReadOnly(_activeZones);
            ActiveTerrains = Array.AsReadOnly(_activeTerrains);
            BenchZones = Array.AsReadOnly(_benchZones);
            BenchTerrains = Array.AsReadOnly(_benchTerrains);
            TrapZones = Array.AsReadOnly(_trapZones);
            Graveyard = new ReadOnlyCollection<CardInstance>(_graveyard);
            Banished = new ReadOnlyCollection<CardInstance>(_banished);
        }

        public PlayerId PlayerId { get; }
        public string PlayerName { get; }
        public int LifePoints { get; internal set; }
        public IReadOnlyList<CardInstance> Deck { get; }
        public IReadOnlyList<CardInstance> Hand { get; }
        public IReadOnlyList<FieldCharacter?> ActiveZones { get; }
        public IReadOnlyList<string?> ActiveTerrains { get; }
        public IReadOnlyList<FieldCharacter?> BenchZones { get; }
        public IReadOnlyList<string?> BenchTerrains { get; }
        public IReadOnlyList<CardInstance?> TrapZones { get; }
        public CardInstance? FieldCard { get; internal set; }
        public IReadOnlyList<CardInstance> Graveyard { get; }
        public IReadOnlyList<CardInstance> Banished { get; }
        public bool HasDrawnThisTurn { get; internal set; }
        public int NormalSummonsUsedThisTurn { get; internal set; }
        public int SwitchesUsedThisTurn { get; internal set; }

        public bool HasAnyActiveCharacters
        {
            get
            {
                for (var i = 0; i < _activeZones.Length; i++)
                {
                    if (_activeZones[i] != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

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

        public bool HasAnyCharacters => HasAnyActiveCharacters || HasAnyBenchCharacters;

        public FieldCharacter? GetActiveCharacter(int activeIndex)
        {
            if (activeIndex < 0 || activeIndex >= _activeZones.Length)
            {
                return null;
            }

            return _activeZones[activeIndex];
        }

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
            return slot.IsActive ? GetActiveCharacter(slot.Index) : GetBenchCharacter(slot.Index);
        }

        public string? GetTerrain(FieldSlot slot)
        {
            if (slot.IsActive)
            {
                if (slot.Index < 0 || slot.Index >= _activeTerrains.Length)
                {
                    return null;
                }

                return _activeTerrains[slot.Index];
            }

            if (slot.Index < 0 || slot.Index >= _benchTerrains.Length)
            {
                return null;
            }

            return _benchTerrains[slot.Index];
        }

        public bool HasActiveTank()
        {
            for (var i = 0; i < _activeZones.Length; i++)
            {
                var unit = _activeZones[i];
                if (unit != null && unit.IsTank)
                {
                    return true;
                }
            }

            return false;
        }

        public int FindFirstEmptyActiveIndex()
        {
            for (var i = 0; i < _activeZones.Length; i++)
            {
                if (_activeZones[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FindFirstEmptyBenchIndex()
        {
            for (var i = 0; i < _benchZones.Length; i++)
            {
                if (_benchZones[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        public int FindFirstEmptyTrapIndex()
        {
            for (var i = 0; i < _trapZones.Length; i++)
            {
                if (_trapZones[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        public bool IsTrapArmed(int trapIndex, int currentTurn)
        {
            if (trapIndex < 0 || trapIndex >= _trapZones.Length)
            {
                return false;
            }

            return _trapZones[trapIndex] != null && _trapSetTurns[trapIndex] < currentTurn;
        }

        public ActiveFormation GetActiveFormation()
        {
            var occupiedCount = 0;
            var tankCount = 0;
            var attackerCount = 0;

            for (var i = 0; i < _activeZones.Length; i++)
            {
                var unit = _activeZones[i];
                if (unit == null)
                {
                    continue;
                }

                occupiedCount++;
                if (unit.IsTank)
                {
                    tankCount++;
                }
                else
                {
                    attackerCount++;
                }
            }

            if (occupiedCount == 0)
            {
                return ActiveFormation.Empty;
            }

            if (occupiedCount == 1)
            {
                return tankCount == 1 ? ActiveFormation.SingleTank : ActiveFormation.SingleAttacker;
            }

            if (tankCount == occupiedCount)
            {
                return ActiveFormation.DualTanks;
            }

            if (attackerCount == occupiedCount)
            {
                return ActiveFormation.DualAttackers;
            }

            return ActiveFormation.TankShieldingAttacker;
        }

        public IReadOnlyList<FieldSlot> GetValidAttackTargetSlots()
        {
            var allActive = new List<FieldSlot>(_activeZones.Length);
            var tanks = new List<FieldSlot>(_activeZones.Length);

            for (var i = 0; i < _activeZones.Length; i++)
            {
                var unit = _activeZones[i];
                if (unit == null)
                {
                    continue;
                }

                var slot = FieldSlot.Active(i);
                allActive.Add(slot);
                if (unit.IsTank)
                {
                    tanks.Add(slot);
                }
            }

            return tanks.Count > 0 ? tanks : allActive;
        }

        internal List<CardInstance> InternalDeck => _deck;
        internal List<CardInstance> InternalHand => _hand;
        internal FieldCharacter?[] InternalActiveZones => _activeZones;
        internal FieldCharacter?[] InternalBenchZones => _benchZones;
        internal CardInstance?[] InternalTrapZones => _trapZones;
        internal int[] InternalTrapSetTurns => _trapSetTurns;
        internal List<CardInstance> InternalGraveyard => _graveyard;
        internal List<CardInstance> InternalBanished => _banished;

        internal void SetCharacter(FieldSlot slot, FieldCharacter? character)
        {
            if (character != null)
            {
                character.IsOnActiveSlot = slot.IsActive;
            }

            if (slot.IsActive)
            {
                _activeZones[slot.Index] = character;
            }
            else
            {
                _benchZones[slot.Index] = character;
            }
        }

        internal void SetTerrain(FieldSlot slot, string? universeId)
        {
            if (slot.IsActive)
            {
                _activeTerrains[slot.Index] = universeId;
            }
            else
            {
                _benchTerrains[slot.Index] = universeId;
            }
        }

        internal void ResetTurnFlags()
        {
            HasDrawnThisTurn = false;
            NormalSummonsUsedThisTurn = 0;
            SwitchesUsedThisTurn = 0;

            for (var i = 0; i < _activeZones.Length; i++)
            {
                var character = _activeZones[i];
                if (character != null)
                {
                    character.HasAttackedThisTurn = false;
                    character.HasChangedPositionThisTurn = false;
                    character.HasTransformedThisTurn = false;
                }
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
