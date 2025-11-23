using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 雨课堂 API 服务实现
/// </summary>
public class RainClassroomApiService : IRainClassroomApiService
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public RainClassroomApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// 获取用户信息
    /// </summary>
    public async Task<(int Code, UserInfoResponse? Data)> GetUserInfoAsync(string sessionId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/user/basic-info";
        var request = CreateRequest(HttpMethod.Get, url, sessionId);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<UserInfoResponse>>(content, _jsonOptions);
        return (result?.Code ?? -1, result?.Data);
    }

    /// <summary>
    /// 获取正在进行的课程列表
    /// </summary>
    public async Task<List<LessonInfo>> GetOnLessonsAsync(string sessionId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/classroom/on-lesson";
        var request = CreateRequest(HttpMethod.Get, url, sessionId);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<OnLessonResponse>>(content, _jsonOptions);
        return result?.Data?.OnLessonClassrooms ?? new List<LessonInfo>();
    }

    /// <summary>
    /// 签到
    /// </summary>
    public async Task<string> CheckinClassAsync(string sessionId, string lessonId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/lesson/checkin";
        var data = new { source = 5, lessonId };
        var request = CreateRequest(HttpMethod.Post, url, sessionId, data);

        var response = await _httpClient.SendAsync(request);
        
        // 获取 Set-Auth header
        if (response.Headers.TryGetValues("Set-Auth", out var values))
        {
            foreach (var value in values)
            {
                return value;
            }
        }

        // 重试最多3次
        for (int i = 0; i < 3; i++)
        {
            await Task.Delay(1000);
            response = await _httpClient.SendAsync(request);
            if (response.Headers.TryGetValues("Set-Auth", out values))
            {
                foreach (var value in values)
                {
                    return value;
                }
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 获取课程基本信息
    /// </summary>
    public async Task<LessonBasicInfo> GetLessonBasicInfoAsync(string sessionId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/lesson/basic-info";
        var request = CreateRequest(HttpMethod.Get, url, sessionId);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<LessonBasicInfo>>(content, _jsonOptions);
        return result?.Data ?? new LessonBasicInfo();
    }

    /// <summary>
    /// 回答问题
    /// </summary>
    public async Task<bool> AnswerQuestionAsync(string sessionId, string problemId, int problemType, 
        List<string> answers, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/lesson/problem/answer";
        var data = new
        {
            problemId,
            problemType,
            dt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            result = answers
        };
        var request = CreateRequest(HttpMethod.Post, url, sessionId, data);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<object>>(content, _jsonOptions);
        return result?.Code == 0;
    }

    /// <summary>
    /// 发送弹幕
    /// </summary>
    public async Task<bool> SendDanmuAsync(string sessionId, string lessonId, string content, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/lesson/danmu/send";
        var data = new
        {
            extra = "",
            fromStart = "50",
            lessonId,
            message = content,
            requiredCensor = false,
            showStatus = true,
            target = "",
            userName = "",
            wordCloud = true
        };
        var request = CreateRequest(HttpMethod.Post, url, sessionId, data);

        var response = await _httpClient.SendAsync(request);
        string responseContent = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<object>>(responseContent, _jsonOptions);
        return result?.Code == 0;
    }

    /// <summary>
    /// 获取演示文稿（PPT）
    /// </summary>
    public async Task<Presentation> GetPresentationAsync(string sessionId, string presentationId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/api/v3/lesson/presentation/fetch?presentation_id={presentationId}";
        var request = CreateRequest(HttpMethod.Get, url, sessionId);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<Presentation>>(content, _jsonOptions);
        return result?.Data ?? new Presentation();
    }

    /// <summary>
    /// 获取用户详细信息
    /// </summary>
    public async Task<User> GetUserDetailAsync(string sessionId, string userId, string classroomId, int region)
    {
        string url = $"{HostHelper.GetApiBaseUrl(region)}/v/course_meta/fetch_user_info_new?query_user_id={userId}&classroom_id={classroomId}";
        var request = CreateRequest(HttpMethod.Get, url, sessionId);

        var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();
        
        var result = JsonSerializer.Deserialize<ApiResponse<User>>(content, _jsonOptions);
        return result?.Data ?? new User();
    }

    /// <summary>
    /// 创建 HTTP 请求
    /// </summary>
    private HttpRequestMessage CreateRequest(HttpMethod method, string url, string sessionId, object? data = null)
    {
        var request = new HttpRequestMessage(method, url);
        
        // 设置 Cookie
        request.Headers.Add("Cookie", $"sessionid={sessionId}");
        request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:97.0) Gecko/20100101 Firefox/97.0");

        // 如果有数据，序列化为 JSON
        if (data != null)
        {
            string json = JsonSerializer.Serialize(data, _jsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        return request;
    }
}
