#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Realities.Core.Cards;

namespace Realities.Core.Serialization
{
    public static class JsonCardPackLoader
    {
        public static CardPack LoadFromFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException(
                    "File path cannot be null or whitespace.",
                    nameof(filePath)
                );
            }

            var json = File.ReadAllText(filePath);
            return LoadFromJson(json);
        }

        public static CardPack LoadFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException("Card pack JSON cannot be empty.");
            }

            CardPackDto? dto;
            try
            {
                dto = JsonConvert.DeserializeObject<CardPackDto>(json, CreateSettings());
            }
            catch (JsonException ex)
            {
                throw new FormatException($"Failed to parse card pack JSON: {ex.Message}", ex);
            }

            if (dto == null)
            {
                throw new FormatException("Card pack JSON deserialized to null.");
            }

            if (string.IsNullOrWhiteSpace(dto.PackId))
            {
                throw new FormatException("Card pack is missing required field 'packId'.");
            }

            if (string.IsNullOrWhiteSpace(dto.Name))
            {
                throw new FormatException("Card pack is missing required field 'name'.");
            }

            if (string.IsNullOrWhiteSpace(dto.Version))
            {
                throw new FormatException("Card pack is missing required field 'version'.");
            }

            var universes = new List<UniverseDefinition>();
            if (dto.Universes != null)
            {
                for (var i = 0; i < dto.Universes.Count; i++)
                {
                    var u = dto.Universes[i];
                    if (string.IsNullOrWhiteSpace(u.Id) || string.IsNullOrWhiteSpace(u.DisplayName))
                    {
                        throw new FormatException(
                            $"Universe entry at index {i} is missing required 'id' or 'displayName'."
                        );
                    }

                    universes.Add(
                        new UniverseDefinition(
                            u.Id!,
                            u.DisplayName!,
                            u.Description ?? string.Empty,
                            u.AccentColorHex ?? "#FFFFFF",
                            u.TerrainName ?? string.Empty,
                            u.TerrainAttackBonus,
                            u.TerrainDefenseBonus,
                            u.TerrainDescription ?? string.Empty
                        )
                    );
                }
            }

            var cards = new List<CardDefinition>();
            if (dto.Cards != null)
            {
                for (var i = 0; i < dto.Cards.Count; i++)
                {
                    var c = dto.Cards[i];
                    if (
                        string.IsNullOrWhiteSpace(c.Id)
                        || string.IsNullOrWhiteSpace(c.Name)
                        || string.IsNullOrWhiteSpace(c.UniverseId)
                    )
                    {
                        throw new FormatException(
                            $"Card entry at index {i} is missing required 'id', 'name', or 'universeId'."
                        );
                    }

                    if (!c.CardType.HasValue)
                    {
                        throw new FormatException(
                            $"Card '{c.Id}' is missing required field 'cardType'."
                        );
                    }

                    var effects = new List<CardEffectDefinition>();
                    if (c.Effects != null)
                    {
                        for (var e = 0; e < c.Effects.Count; e++)
                        {
                            var eff = c.Effects[e];
                            if (!eff.Trigger.HasValue || !eff.Action.HasValue)
                            {
                                throw new FormatException(
                                    $"Effect at index {e} on card '{c.Id}' is missing 'trigger' or 'action'."
                                );
                            }

                            effects.Add(
                                new CardEffectDefinition(
                                    eff.Trigger.Value,
                                    eff.Action.Value,
                                    eff.Amount,
                                    eff.RequiresFriendlyTarget,
                                    eff.Description ?? string.Empty,
                                    eff.TargetUniverseId
                                )
                            );
                        }
                    }

                    try
                    {
                        cards.Add(
                            new CardDefinition(
                                c.Id!,
                                c.Name!,
                                c.UniverseId!,
                                c.CardType.Value,
                                c.Level,
                                c.Attack,
                                c.Defense,
                                c.TributeCostOverride,
                                c.Tags,
                                c.Description ?? string.Empty,
                                effects,
                                c.TransformOptionIds,
                                c.IsTransformForm
                            )
                        );
                    }
                    catch (ArgumentException ex)
                    {
                        throw new InvalidOperationException(
                            $"Card '{c.Id}' failed validation: {ex.Message}",
                            ex
                        );
                    }
                }
            }

            return new CardPack(dto.PackId!, dto.Name!, dto.Version!, universes, cards);
        }

        private static JsonSerializerSettings CreateSettings()
        {
            var settings = new JsonSerializerSettings
            {
                MissingMemberHandling = MissingMemberHandling.Ignore,
            };
            settings.Converters.Add(new StringEnumConverter());
            return settings;
        }

        private sealed class CardPackDto
        {
            [JsonProperty("packId")]
            public string? PackId { get; set; }

            [JsonProperty("name")]
            public string? Name { get; set; }

            [JsonProperty("version")]
            public string? Version { get; set; }

            [JsonProperty("universes")]
            public List<UniverseDto>? Universes { get; set; }

            [JsonProperty("cards")]
            public List<CardDto>? Cards { get; set; }
        }

        private sealed class UniverseDto
        {
            [JsonProperty("id")]
            public string? Id { get; set; }

            [JsonProperty("displayName")]
            public string? DisplayName { get; set; }

            [JsonProperty("description")]
            public string? Description { get; set; }

            [JsonProperty("accentColorHex")]
            public string? AccentColorHex { get; set; }

            [JsonProperty("terrainName")]
            public string? TerrainName { get; set; }

            [JsonProperty("terrainAttackBonus")]
            public int TerrainAttackBonus { get; set; }

            [JsonProperty("terrainDefenseBonus")]
            public int TerrainDefenseBonus { get; set; }

            [JsonProperty("terrainDescription")]
            public string? TerrainDescription { get; set; }
        }

        private sealed class CardDto
        {
            [JsonProperty("id")]
            public string? Id { get; set; }

            [JsonProperty("name")]
            public string? Name { get; set; }

            [JsonProperty("universeId")]
            public string? UniverseId { get; set; }

            [JsonProperty("cardType")]
            public CardType? CardType { get; set; }

            [JsonProperty("level")]
            public int Level { get; set; }

            [JsonProperty("attack")]
            public int Attack { get; set; }

            [JsonProperty("defense")]
            public int Defense { get; set; }

            [JsonProperty("tributeCostOverride")]
            public int? TributeCostOverride { get; set; }

            [JsonProperty("tags")]
            public List<string>? Tags { get; set; }

            [JsonProperty("description")]
            public string? Description { get; set; }

            [JsonProperty("effects")]
            public List<CardEffectDto>? Effects { get; set; }

            [JsonProperty("transformOptionIds")]
            public List<string>? TransformOptionIds { get; set; }

            [JsonProperty("isTransformForm")]
            public bool IsTransformForm { get; set; }
        }

        private sealed class CardEffectDto
        {
            [JsonProperty("trigger")]
            public EffectTrigger? Trigger { get; set; }

            [JsonProperty("action")]
            public EffectActionType? Action { get; set; }

            [JsonProperty("amount")]
            public int Amount { get; set; }

            [JsonProperty("requiresFriendlyTarget")]
            public bool RequiresFriendlyTarget { get; set; }

            [JsonProperty("description")]
            public string? Description { get; set; }

            [JsonProperty("targetUniverseId")]
            public string? TargetUniverseId { get; set; }
        }
    }
}
