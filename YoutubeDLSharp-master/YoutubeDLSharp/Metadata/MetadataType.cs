
using System.Text.Json.Serialization;

namespace YoutubeDLSharp.Metadata
{
    /// <summary>
    /// Possible types of media fetched by youtube-dl.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter<MetadataType>))]
    public enum MetadataType
    {
        [JsonStringEnumMemberName("video")]
        Video,
        [JsonStringEnumMemberName("playlist")]
        Playlist,
        [JsonStringEnumMemberName("multi_video")]
        MultiVideo,
        [JsonStringEnumMemberName("url")]
        Url,
        [JsonStringEnumMemberName("url_transparent")]
        UrlTransparent
    }
}
