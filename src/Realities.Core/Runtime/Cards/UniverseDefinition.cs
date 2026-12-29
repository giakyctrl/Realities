#nullable enable
using System;

namespace Realities.Core.Cards
{
    public sealed class UniverseDefinition
    {
        public UniverseDefinition(
            string id,
            string displayName,
            string description,
            string accentColorHex,
            string terrainName = "",
            int terrainAttackBonus = 0,
            int terrainDefenseBonus = 0,
            string terrainDescription = "",
            int terrainGenericBonus = 0,
            int terrainWeightModifier = 0
        )
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException(
                    "Universe id cannot be null or whitespace.",
                    nameof(id)
                );
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException(
                    "Universe display name cannot be null or whitespace.",
                    nameof(displayName)
                );
            }

            Id = id;
            DisplayName = displayName;
            Description = description ?? string.Empty;
            AccentColorHex = string.IsNullOrWhiteSpace(accentColorHex) ? "#FFFFFF" : accentColorHex;
            TerrainName = terrainName ?? string.Empty;
            TerrainAttackBonus = terrainAttackBonus;
            TerrainDefenseBonus = terrainDefenseBonus;
            TerrainGenericBonus = terrainGenericBonus;
            TerrainWeightModifier = terrainWeightModifier;
            TerrainDescription = terrainDescription ?? string.Empty;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string AccentColorHex { get; }
        public string TerrainName { get; }
        public int TerrainAttackBonus { get; }
        public int TerrainDefenseBonus { get; }
        public int TerrainGenericBonus { get; }
        public int TerrainWeightModifier { get; }
        public string TerrainDescription { get; }
    }
}
