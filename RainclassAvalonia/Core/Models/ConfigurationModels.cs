using System.Text.Json.Serialization;

namespace RainclassAvalonia.Core.Models;

/// <summary>
/// 应用配置
/// </summary>
public class AppConfiguration
{
    [JsonPropertyName("sessionid")]
    public string SessionId { get; set; } = string.Empty;

    [JsonPropertyName("region")]
    public string Region { get; set; } = "1";

    [JsonPropertyName("auto_danmu")]
    public bool AutoDanmu { get; set; } = false;

    [JsonPropertyName("danmu_config")]
    public DanmuConfig DanmuConfig { get; set; } = new();

    [JsonPropertyName("audio_on")]
    public bool AudioOn { get; set; } = true;

    [JsonPropertyName("audio_config")]
    public AudioConfig AudioConfig { get; set; } = new();

    [JsonPropertyName("auto_answer")]
    public bool AutoAnswer { get; set; } = true;

    [JsonPropertyName("answer_config")]
    public AnswerConfig AnswerConfig { get; set; } = new();

    [JsonPropertyName("sign_config")]
    public SignConfig SignConfig { get; set; } = new();
}

/// <summary>
/// 弹幕配置
/// </summary>
public class DanmuConfig
{
    [JsonPropertyName("danmu_limit")]
    public int DanmuLimit { get; set; } = 5;
}

/// <summary>
/// 音频配置
/// </summary>
public class AudioConfig
{
    [JsonPropertyName("audio_type")]
    public AudioTypeConfig AudioType { get; set; } = new();
}

/// <summary>
/// 音频类型配置
/// </summary>
public class AudioTypeConfig
{
    [JsonPropertyName("send_danmu")]
    public bool SendDanmu { get; set; } = false;

    [JsonPropertyName("others_danmu")]
    public bool OthersDanmu { get; set; } = false;

    [JsonPropertyName("receive_problem")]
    public bool ReceiveProblem { get; set; } = true;

    [JsonPropertyName("answer_result")]
    public bool AnswerResult { get; set; } = true;

    [JsonPropertyName("im_called")]
    public bool ImCalled { get; set; } = true;

    [JsonPropertyName("others_called")]
    public bool OthersCalled { get; set; } = true;

    [JsonPropertyName("course_info")]
    public bool CourseInfo { get; set; } = true;

    [JsonPropertyName("network_info")]
    public bool NetworkInfo { get; set; } = true;
}

/// <summary>
/// 答题配置
/// </summary>
public class AnswerConfig
{
    [JsonPropertyName("answer_delay")]
    public AnswerDelayConfig AnswerDelay { get; set; } = new();
}

/// <summary>
/// 答题延迟配置
/// </summary>
public class AnswerDelayConfig
{
    /// <summary>
    /// 延迟类型：1=中庸, 2=激进, 3=保守, 4=自定义
    /// </summary>
    [JsonPropertyName("type")]
    public int Type { get; set; } = 1;

    [JsonPropertyName("custom")]
    public CustomDelayConfig Custom { get; set; } = new();
}

/// <summary>
/// 自定义延迟配置
/// </summary>
public class CustomDelayConfig
{
    [JsonPropertyName("percent")]
    public int Percent { get; set; } = 50;
}

/// <summary>
/// 签到配置
/// </summary>
public class SignConfig
{
    [JsonPropertyName("delay_time")]
    public DelayTimeConfig DelayTime { get; set; } = new();
}

/// <summary>
/// 签到延迟时间配置
/// </summary>
public class DelayTimeConfig
{
    /// <summary>
    /// 延迟类型：0=无延迟, 1=随机延迟
    /// </summary>
    [JsonPropertyName("type")]
    public int Type { get; set; } = 1;

    [JsonPropertyName("custom")]
    public CustomSignDelayConfig Custom { get; set; } = new();
}

/// <summary>
/// 自定义签到延迟配置
/// </summary>
public class CustomSignDelayConfig
{
    [JsonPropertyName("time")]
    public int Time { get; set; } = 120;

    [JsonPropertyName("cutoff")]
    public int Cutoff { get; set; } = 120;
}
