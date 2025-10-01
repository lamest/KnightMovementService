using System.Text.Json.Serialization;

namespace Buildin.TestTask.Dto;

public class TaskDto
{
    [JsonPropertyName("from")]
    public string From { get; set; } = "";
    
    [JsonPropertyName("to")]
    public string To { get; set; } = "";
}