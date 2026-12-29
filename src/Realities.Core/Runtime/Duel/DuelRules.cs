#nullable enable
using System;
using Realities.Core.Cards;

namespace Realities.Core.Duel
{
    public sealed class DuelRules
    {
        public DuelRules(
            int startingLifePoints = 4000,
            int activeZoneCount = 2,
            int benchZoneCount = 4,
            int trapZoneCount = 2,
            int startingHandSize = 4,
            int minDeckSize = 20,
            int maxDeckSize = 36,
            bool enforceDeckSize = true,
            int normalSummonsPerTurn = 1,
            int switchesPerTurn = 1,
            bool firstPlayerSkipsDraw = false,
            bool firstPlayerSkipsBattle = true,
            int terrainResonanceGenericBonus = 200
        )
        {
            if (startingLifePoints <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingLifePoints));
            }

            if (activeZoneCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(activeZoneCount));
            }

            if (benchZoneCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(benchZoneCount));
            }

            if (trapZoneCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(trapZoneCount));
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

            if (terrainResonanceGenericBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(terrainResonanceGenericBonus));
            }

            StartingLifePoints = startingLifePoints;
            ActiveZoneCount = activeZoneCount;
            BenchZoneCount = benchZoneCount;
            TrapZoneCount = trapZoneCount;
            StartingHandSize = startingHandSize;
            MinDeckSize = minDeckSize;
            MaxDeckSize = maxDeckSize;
            EnforceDeckSize = enforceDeckSize;
            NormalSummonsPerTurn = normalSummonsPerTurn;
            SwitchesPerTurn = switchesPerTurn;
            FirstPlayerSkipsDraw = firstPlayerSkipsDraw;
            FirstPlayerSkipsBattle = firstPlayerSkipsBattle;
            TerrainResonanceGenericBonus = terrainResonanceGenericBonus;
        }

        public static DuelRules SpeedDuel =>
            new DuelRules(
                startingLifePoints: 4000,
                activeZoneCount: 2,
                benchZoneCount: 4,
                trapZoneCount: 2,
                startingHandSize: 4,
                minDeckSize: 20,
                maxDeckSize: 36,
                enforceDeckSize: true,
                normalSummonsPerTurn: 1,
                switchesPerTurn: 1,
                firstPlayerSkipsDraw: false,
                firstPlayerSkipsBattle: true,
                terrainResonanceGenericBonus: 200
            );

        public static DuelRules Classic =>
            new DuelRules(
                startingLifePoints: 8000,
                activeZoneCount: 2,
                benchZoneCount: 4,
                trapZoneCount: 3,
                startingHandSize: 5,
                minDeckSize: 40,
                maxDeckSize: 60,
                enforceDeckSize: true,
                normalSummonsPerTurn: 1,
                switchesPerTurn: 1,
                firstPlayerSkipsDraw: false,
                firstPlayerSkipsBattle: true,
                terrainResonanceGenericBonus: 200
            );

        public int StartingLifePoints { get; }
        public int ActiveZoneCount { get; }
        public int BenchZoneCount { get; }
        public int TrapZoneCount { get; }
        public int StartingHandSize { get; }
        public int MinDeckSize { get; }
        public int MaxDeckSize { get; }
        public bool EnforceDeckSize { get; }
        public int NormalSummonsPerTurn { get; }
        public int SwitchesPerTurn { get; }
        public bool FirstPlayerSkipsDraw { get; }
        public bool FirstPlayerSkipsBattle { get; }
        public int TerrainResonanceGenericBonus { get; }

        public int GetRequiredTributes(CardDefinition card)
        {
            if (card == null)
            {
                throw new ArgumentNullException(nameof(card));
            }

            return card.IsUnit ? card.SummonCost : 0;
        }
    }
}
