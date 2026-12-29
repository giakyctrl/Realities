using System;

namespace Realities.Core.Cards
{
    public sealed class UniverseDefinition
    {
        public UniverseDefinition(
            string id,
            string displayName,
            string description,
            string accentColorHex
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
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public string AccentColorHex { get; }
    }
}
