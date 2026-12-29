using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Realities.Core.Duel
{
    public sealed class PlayerBoard
    {
        private readonly List<CardInstance> _deck = new List<CardInstance>();
        private readonly List<CardInstance> _hand = new List<CardInstance>();
        private readonly FieldCharacter?[] _characterZones;
        private readonly CardInstance?[] _supportZones;
        private readonly List<CardInstance> _graveyard = new List<CardInstance>();
        private readonly List<CardInstance> _banished = new List<CardInstance>();

        public PlayerBoard(
            PlayerId playerId,
            string playerName,
            int startingLifePoints,
            int characterZoneCount,
            int supportZoneCount
        )
        {
            PlayerId = playerId;
            PlayerName = playerName ?? throw new ArgumentNullException(nameof(playerName));
            LifePoints = startingLifePoints;
            _characterZones = new FieldCharacter?[characterZoneCount];
            _supportZones = new CardInstance?[supportZoneCount];

            Deck = new ReadOnlyCollection<CardInstance>(_deck);
            Hand = new ReadOnlyCollection<CardInstance>(_hand);
            CharacterZones = Array.AsReadOnly(_characterZones);
            SupportZones = Array.AsReadOnly(_supportZones);
            Graveyard = new ReadOnlyCollection<CardInstance>(_graveyard);
            Banished = new ReadOnlyCollection<CardInstance>(_banished);
        }

        public PlayerId PlayerId { get; }
        public string PlayerName { get; }
        public int LifePoints { get; internal set; }
        public IReadOnlyList<CardInstance> Deck { get; }
        public IReadOnlyList<CardInstance> Hand { get; }
        public IReadOnlyList<FieldCharacter?> CharacterZones { get; }
        public IReadOnlyList<CardInstance?> SupportZones { get; }
        public IReadOnlyList<CardInstance> Graveyard { get; }
        public IReadOnlyList<CardInstance> Banished { get; }
        public int NormalSummonsUsedThisTurn { get; internal set; }

        public bool HasAnyCharacters
        {
            get
            {
                for (var i = 0; i < _characterZones.Length; i++)
                {
                    if (_characterZones[i] != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public FieldCharacter? GetCharacter(int zoneIndex)
        {
            if (zoneIndex < 0 || zoneIndex >= _characterZones.Length)
            {
                return null;
            }

            return _characterZones[zoneIndex];
        }

        internal List<CardInstance> InternalDeck => _deck;
        internal List<CardInstance> InternalHand => _hand;
        internal FieldCharacter?[] InternalCharacterZones => _characterZones;
        internal CardInstance?[] InternalSupportZones => _supportZones;
        internal List<CardInstance> InternalGraveyard => _graveyard;
        internal List<CardInstance> InternalBanished => _banished;

        internal void ResetTurnFlags()
        {
            NormalSummonsUsedThisTurn = 0;
            for (var i = 0; i < _characterZones.Length; i++)
            {
                var character = _characterZones[i];
                if (character != null)
                {
                    character.HasAttackedThisTurn = false;
                    character.HasChangedPositionThisTurn = false;
                }
            }
        }
    }
}
