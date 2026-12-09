using System.Text.Json.Serialization;

namespace SolidApi.Models;

public class Notification
{
    [JsonPropertyName("event")]
    public string Event { get; set; } = "";

    [JsonPropertyName("data-record")]
    public DataRecordResource DataRecord { get; set; } = new();

    [JsonPropertyName("path")]
    public string Path { get; set; } = "";
}