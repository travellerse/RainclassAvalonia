using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RainclassAvalonia.Core.Models;

/// <summary>
/// API 响应基类
/// </summary>
/// <typeparam name="T"></typeparam>
public class ApiResponse<T>
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("msg")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public T? Data { get; set; }
}

/// <summary>
/// 用户信息响应
/// </summary>
public class UserInfoResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// 课程列表响应
/// </summary>
public class OnLessonResponse
{
    [JsonPropertyName("onLessonClassrooms")]
    public List<LessonInfo> OnLessonClassrooms { get; set; } = new();
}

/// <summary>
/// 签到响应
/// </summary>
public class CheckinResponse
{
    [JsonPropertyName("lessonToken")]
    public string LessonToken { get; set; } = string.Empty;
}
