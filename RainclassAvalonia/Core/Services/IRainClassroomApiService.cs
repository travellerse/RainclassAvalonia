using System.Collections.Generic;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 雨课堂 API 服务接口
/// </summary>
public interface IRainClassroomApiService
{
    /// <summary>
    /// 获取用户信息
    /// </summary>
    Task<(int Code, UserInfoResponse? Data)> GetUserInfoAsync(string sessionId, int region);

    /// <summary>
    /// 获取正在进行的课程列表
    /// </summary>
    Task<List<LessonInfo>> GetOnLessonsAsync(string sessionId, int region);

    /// <summary>
    /// 签到
    /// </summary>
    Task<string> CheckinClassAsync(string sessionId, string lessonId, int region);

    /// <summary>
    /// 获取课程基本信息
    /// </summary>
    Task<LessonBasicInfo> GetLessonBasicInfoAsync(string sessionId, int region);

    /// <summary>
    /// 回答问题
    /// </summary>
    Task<bool> AnswerQuestionAsync(string sessionId, string problemId, int problemType, 
        List<string> answers, int region);

    /// <summary>
    /// 发送弹幕
    /// </summary>
    Task<bool> SendDanmuAsync(string sessionId, string lessonId, string content, int region);

    /// <summary>
    /// 获取演示文稿（PPT）
    /// </summary>
    Task<Presentation> GetPresentationAsync(string sessionId, string presentationId, int region);

    /// <summary>
    /// 获取用户详细信息
    /// </summary>
    Task<User> GetUserDetailAsync(string sessionId, string userId, string classroomId, int region);
}
