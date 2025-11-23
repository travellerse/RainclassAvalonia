using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RainclassAvalonia.Core.Models;

/// <summary>
/// 表示课程演示文稿(PPT)
/// </summary>
public class Presentation
{
    [JsonPropertyName("presentation_id")]
    public string PresentationId { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("slides")]
    public List<Slide> Slides { get; set; } = new();

    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }
}

/// <summary>
/// 表示PPT中的单页幻灯片
/// </summary>
public class Slide
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("cover")]
    public string Cover { get; set; } = string.Empty;

    [JsonPropertyName("problem")]
    public Problem? Problem { get; set; }
}
