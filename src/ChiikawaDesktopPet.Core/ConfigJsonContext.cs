using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ChiikawaDesktopPet.Core;

[JsonSourceGenerationOptions(WriteIndented = true, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(Dictionary<string, CharacterConfig>))]
[JsonSerializable(typeof(PetProfile))]
[JsonSerializable(typeof(CharacterProfileItem))]
[JsonSerializable(typeof(List<CharacterProfileItem>))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(BongoConfig))]
[JsonSerializable(typeof(ActivityStatsSettings))]
[JsonSerializable(typeof(HealthReminderSettings))]
[JsonSerializable(typeof(AppQuotaRule))]
[JsonSerializable(typeof(List<AppQuotaRule>))]
[JsonSerializable(typeof(BongoProfileState))]
[JsonSerializable(typeof(BongoSkinManifest))]
public sealed partial class ConfigJsonContext : JsonSerializerContext
{
}

[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(BananaEatLogEntry))]
public sealed partial class BananaLogJsonContext : JsonSerializerContext
{
}

