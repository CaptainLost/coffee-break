using System.Text.Json.Serialization;

namespace CoffeeBreak;

[JsonSerializable(typeof(Settings))]
internal sealed partial class SettingsJsonContext : JsonSerializerContext;
