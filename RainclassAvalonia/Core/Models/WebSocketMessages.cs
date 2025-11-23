using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RainclassAvalonia.Core.Models;

/// <summary>
/// WebSocket 消息基类
/// </summary>
public class WebSocketMessageBase
{
    [JsonPropertyName("op")]
    public string Operation { get; set; } = string.Empty;
}

/// <summary>
/// Hello 握手消息（服务器响应）
/// </summary>
public class HelloMessage : WebSocketMessageBase
{
    [JsonPropertyName("timeline")]
    public List<TimelineItem> Timeline { get; set; } = new();

    [JsonPropertyName("presentation")]
    public string Presentation { get; set; } = string.Empty;

    [JsonPropertyName("unlockedproblem")]
    public List<string> UnlockedProblem { get; set; } = new();
}

/// <summary>
/// 时间线项
/// </summary>
public class TimelineItem
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("pres")]
    public string? Pres { get; set; }
}

/// <summary>
/// 客户端握手消息
/// </summary>
public class ClientHandshakeMessage
{
    [JsonPropertyName("op")]
    public string Op { get; set; } = "hello";

    [JsonPropertyName("userid")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("role")]
    public string Role { get; set; } = "student";

    [JsonPropertyName("auth")]
    public string Auth { get; set; } = string.Empty;

    [JsonPropertyName("lessonid")]
    public string LessonId { get; set; } = string.Empty;
}

/// <summary>
/// 解锁问题消息
/// </summary>
public class UnlockProblemMessage : WebSocketMessageBase
{
    [JsonPropertyName("problem")]
    public UnlockedProblemInfo Problem { get; set; } = new();
}

/// <summary>
/// 解锁的问题信息
/// </summary>
public class UnlockedProblemInfo
{
    [JsonPropertyName("sid")]
    public string Sid { get; set; } = string.Empty;

    [JsonPropertyName("limit")]
    public int Limit { get; set; }
}

/// <summary>
/// 新弹幕消息
/// </summary>
public class NewDanmuMessage : WebSocketMessageBase
{
    [JsonPropertyName("danmu")]
    public string Danmu { get; set; } = string.Empty;

    [JsonPropertyName("userid")]
    public string UserId { get; set; } = string.Empty;
}

/// <summary>
/// 课程结束消息
/// </summary>
public class LessonFinishedMessage : WebSocketMessageBase
{
}

/// <summary>
/// PPT更新消息
/// </summary>
public class PresentationUpdatedMessage : WebSocketMessageBase
{
    [JsonPropertyName("presentation")]
    public string Presentation { get; set; } = string.Empty;
}

/// <summary>
/// PPT创建消息
/// </summary>
public class PresentationCreatedMessage : WebSocketMessageBase
{
    [JsonPropertyName("presentation")]
    public string Presentation { get; set; } = string.Empty;
}

/// <summary>
/// 点名暂停消息
/// </summary>
public class CallPausedMessage : WebSocketMessageBase
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// 问题信息消息（查询问题详情的响应）
/// </summary>
public class ProblemInfoMessage : WebSocketMessageBase
{
    [JsonPropertyName("problemid")]
    public string ProblemId { get; set; } = string.Empty;

    [JsonPropertyName("limit")]
    public int Limit { get; set; }

    [JsonPropertyName("dt")]
    public long Dt { get; set; }

    [JsonPropertyName("now")]
    public long Now { get; set; }
}

/// <summary>
/// 查询问题信息请求
/// </summary>
public class QueryProblemInfoMessage
{
    [JsonPropertyName("op")]
    public string Op { get; set; } = "probleminfo";

    [JsonPropertyName("lessonid")]
    public string LessonId { get; set; } = string.Empty;

    [JsonPropertyName("problemid")]
    public string ProblemId { get; set; } = string.Empty;

    [JsonPropertyName("msgid")]
    public int MsgId { get; set; } = 1;
}
