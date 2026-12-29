#nullable enable
using System;
using Realities.Core.Cards;

namespace Realities.Core.Duel
{
    public sealed class DuelRules
    {
        public DuelRules(
            int startingLifePoints = 4000,
            int benchZoneCount = 3,
            int supportZoneCount = 3,
            int startingHandSize = 4,
            int minDeckSize = 20,
            int maxDeckSize = 30,
            bool enforceDeckSize = true,
            int normalSummonsPerTurn = 1,
            int switchesPerTurn = 1,
            bool firstPlayerSkipsDraw = false,
            bool firstPlayerSkipsBattle = true,
            int oneTributeMinLevel = 5,
            int twoTributeMinLevel = 7,
            int terrainResonanceAttackBonus = 200
        )
        {
            if (startingLifePoints <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingLifePoints));
            }

            if (benchZoneCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(benchZoneCount));
            }

            if (supportZoneCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(supportZoneCount));
            }

            if (startingHandSize < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingHandSize));
            }

            if (minDeckSize < 0 || maxDeckSize < minDeckSize)
            {
                throw new ArgumentOutOfRangeException(nameof(minDeckSize));
            }

            if (normalSummonsPerTurn <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(normalSummonsPerTurn));
            }

            if (switchesPerTurn < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(switchesPerTurn));
            }

            if (oneTributeMinLevel <= 0 || twoTributeMinLevel <= oneTributeMinLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(oneTributeMinLevel));
            }

            if (terrainResonanceAttackBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(terrainResonanceAttackBonus));
            }

            StartingLifePoints = startingLifePoints;
            BenchZoneCount = benchZoneCount;
            SupportZoneCount = supportZoneCount;
            StartingHandSize = startingHandSize;
            MinDeckSize = minDeckSize;
            MaxDeckSize = maxDeckSize;
            EnforceDeckSize = enforceDeckSize;
            NormalSummonsPerTurn = normalSummonsPerTurn;
            SwitchesPerTurn = switchesPerTurn;
            FirstPlayerSkipsDraw = firstPlayerSkipsDraw;
            FirstPlayerSkipsBattle = firstPlayerSkipsBattle;
            OneTributeMinLevel = oneTributeMinLevel;
            TwoTributeMinLevel = twoTributeMinLevel;
            TerrainResonanceAttackBonus = terrainResonanceAttackBonus;
        }

        public static DuelRules SpeedDuel =>
            new DuelRules(
                startingLifePoints: 4000,
                benchZoneCount: 3,
                supportZoneCount: 3,
                startingHandSize: 4,
                minDeckSize: 20,
                maxDeckSize: 30,
                enforceDeckSize: true,
                normalSummonsPerTurn: 1,
                switchesPerTurn: 1,
                firstPlayerSkipsDraw: false,
                firstPlayerSkipsBattle: true,
                oneTributeMinLevel: 5,
                twoTributeMinLevel: 7,
                terrainResonanceAttackBonus: 200
            );

        public static DuelRules Classic =>
            new DuelRules(
                startingLifePoints: 8000,
                benchZoneCount: 4,
                supportZoneCount: 5,
                startingHandSize: 5,
                minDeckSize: 40,
                maxDeckSize: 60,
                enforceDeckSize: true,
                normalSummonsPerTurn: 1,
                switchesPerTurn: 1,
                firstPlayerSkipsDraw: false,
                firstPlayerSkipsBattle: true,
                oneTributeMinLevel: 5,
                twoTributeMinLevel: 7,
                terrainResonanceAttackBonus: 200
            );

        public int StartingLifePoints { get; }
        public int BenchZoneCount { get; }
        public int SupportZoneCount { get; }
        public int StartingHandSize { get; }
        public int MinDeckSize { get; }
        public int MaxDeckSize { get; }
        public bool EnforceDeckSize { get; }
        public int NormalSummonsPerTurn { get; }
        public int SwitchesPerTurn { get; }
        public bool FirstPlayerSkipsDraw { get; }
        public bool FirstPlayerSkipsBattle { get; }
        public int OneTributeMinLevel { get; }
        public int TwoTributeMinLevel { get; }
        public int TerrainResonanceAttackBonus { get; }

        public int GetRequiredTributes(CardDefinition card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            if (card.CardType != CardType.Character)
            {
                return 0;
            }

            if (card.TributeCostOverride.HasValue)
            {
                return card.TributeCostOverride.Value;
            }

            if (card.Level >= TwoTributeMinLevel)
            {
                return 2;
            }

            if (card.Level >= OneTributeMinLevel)
            {
                return 1;
            }

            return 0;
        }
    }
}
