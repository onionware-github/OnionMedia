using System.Text.Json.Serialization;
using OnionMedia.Core.Models;
using OnionMedia.Core.ViewModels.Dialogs;

namespace OnionMedia.Core;

[JsonSerializable(typeof(IEnumerable<ConversionPreset>))]
[JsonSerializable(typeof(FFmpegCodecConfig))]
[JsonSerializable(typeof(FlatPlaylistEntry))]
[JsonSerializable(typeof(Dictionary<string, System.Text.Json.JsonElement>))]
[JsonSerializable(typeof(Dictionary<string, object?>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
// Settings are stored as object values; the runtime types must be known to the generator.
[JsonSerializable(typeof(System.Text.Json.JsonElement))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(string))]
public sealed partial class OnionMediaJsonContext : JsonSerializerContext;
