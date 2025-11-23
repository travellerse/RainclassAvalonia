using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 课程监听器，处理单个课程的业务逻辑
/// </summary>
public class LessonMonitor : IDisposable
{
    private readonly Lesson _lesson;
    private readonly AppConfiguration _config;
    private readonly IRainClassroomApiService _apiService;
    private readonly LessonWebSocketService _webSocketService;
    private readonly Action<string, int> _onMessage;
    private IDisposable? _messageSubscription;

    public Lesson Lesson => _lesson;

    public LessonMonitor(
        Lesson lesson,
        AppConfiguration config,
        IRainClassroomApiService apiService,
        Action<string, int> onMessage)
    {
        _lesson = lesson;
        _config = config;
        _apiService = apiService;
        _onMessage = onMessage;
        _webSocketService = new LessonWebSocketService();
    }

    /// <summary>
    /// 启动课程监听
    /// </summary>
    public async Task StartAsync(int delaySeconds)
    {
        // 获取课程基本信息
        var basicInfo = await _apiService.GetLessonBasicInfoAsync(_config.SessionId, int.Parse(_config.Region));
        _lesson.Title = basicInfo.Title;
        _lesson.TeacherName = basicInfo.Teacher.Name;
        _lesson.StartTime = basicInfo.StartTime;

        // 检查是否为测试课程
        if (_lesson.LessonName.Contains("清华实践"))
        {
            _onMessage($"{_lesson.LessonName} 测试课程，不进行监听", 7);
            return;
        }

        // 延迟签到
        if (delaySeconds > 0)
        {
            long timestamp = _lesson.StartTime / 1000;
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int cutoff = _config.SignConfig.DelayTime.Custom.Cutoff;

            if (currentTime - timestamp <= cutoff)
            {
                _onMessage($"检测到课程 {_lesson.LessonName} 正在上课，将于 {delaySeconds} 秒后加入监听列表", 7);
                await Task.Delay(delaySeconds * 1000);
            }
            else
            {
                _onMessage($"检测到课程 {_lesson.LessonName} 正在上课，已加入监听列表", 7);
            }
        }
        else
        {
            _onMessage($"检测到课程 {_lesson.LessonName} 正在上课，已加入监听列表", 7);
        }

        // 签到获取 auth token
        string auth = await _apiService.CheckinClassAsync(_config.SessionId, _lesson.LessonId, int.Parse(_config.Region));

        // 连接 WebSocket
        await _webSocketService.ConnectAsync(_lesson.LessonId, _lesson.UserId, auth, _config.SessionId, int.Parse(_config.Region));

        // 订阅消息
        _messageSubscription = _webSocketService.Messages.Subscribe(OnWebSocketMessage);
    }

    /// <summary>
    /// 停止监听
    /// </summary>
    public async Task StopAsync()
    {
        _messageSubscription?.Dispose();
        await _webSocketService.DisconnectAsync();
        _onMessage($"{_lesson.LessonName} 监听结束", 7);
    }

    /// <summary>
    /// 处理 WebSocket 消息
    /// </summary>
    private async void OnWebSocketMessage(WebSocketMessageBase message)
    {
        try
        {
            switch (message)
            {
                case HelloMessage hello:
                    await OnHelloMessageAsync(hello);
                    break;
                case UnlockProblemMessage unlock:
                    await OnUnlockProblemAsync(unlock);
                    break;
                case NewDanmuMessage danmu:
                    await OnNewDanmuAsync(danmu);
                    break;
                case LessonFinishedMessage:
                    await OnLessonFinishedAsync();
                    break;
                case PresentationUpdatedMessage updated:
                    await OnPresentationUpdatedAsync(updated.Presentation);
                    break;
                case PresentationCreatedMessage created:
                    await OnPresentationCreatedAsync(created.Presentation);
                    break;
                case CallPausedMessage call:
                    OnCallPaused(call);
                    break;
                case ProblemInfoMessage problemInfo:
                    await OnProblemInfoAsync(problemInfo);
                    break;
            }
        }
        catch (Exception)
        {
            // 忽略处理错误
        }
    }

    private async Task OnHelloMessageAsync(HelloMessage message)
    {
        // 获取所有演示文稿ID
        var presentationIds = message.Timeline
            .Where(t => t.Type == "slide" && !string.IsNullOrEmpty(t.Pres))
            .Select(t => t.Pres!)
            .Distinct()
            .ToList();

        if (!string.IsNullOrEmpty(message.Presentation) && !presentationIds.Contains(message.Presentation))
        {
            presentationIds.Add(message.Presentation);
        }

        // 下载所有PPT并获取题目
        foreach (var presId in presentationIds)
        {
            await LoadPresentationAsync(presId);
        }

        // 检查未锁定的题目
        _lesson.UnlockedProblems = message.UnlockedProblem;
        foreach (var problemId in _lesson.UnlockedProblems)
        {
            await QueryProblemInfoAsync(problemId);
        }
    }

    private async Task OnUnlockProblemAsync(UnlockProblemMessage message)
    {
        await StartAnswerAsync(message.Problem.Sid, message.Problem.Limit);
    }

    private async Task OnNewDanmuAsync(NewDanmuMessage message)
    {
        if (!_config.AutoDanmu) return;

        string content = message.Danmu.ToLower();
        string userId = message.UserId;

        // 查找或创建用户
        var user = _lesson.Classmates.FirstOrDefault(u => u.UserId == userId);
        if (user == null)
        {
            user = await _apiService.GetUserDetailAsync(_config.SessionId, userId, _lesson.ClassroomId, int.Parse(_config.Region));
            _lesson.Classmates.Add(user);
        }

        _onMessage($"{_lesson.LessonName} 课程的 {user.SchoolNumber}{user.Name} 发送了弹幕：{message.Danmu}", 2);

        // 弹幕跟风逻辑
        double now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        if (!_lesson.DanmuDict.ContainsKey(content))
        {
            _lesson.DanmuDict[content] = new List<double>();
        }

        var sameContentList = _lesson.DanmuDict[content];
        
        // 清除超过60秒的记录
        sameContentList.RemoveAll(t => now - t > 60);

        // 检查是否需要发送弹幕
        bool shouldSend = !_lesson.SentDanmuDict.ContainsKey(content) || now - _lesson.SentDanmuDict[content] > 60;
        
        if (shouldSend && sameContentList.Count + 1 >= _config.DanmuConfig.DanmuLimit)
        {
            await _apiService.SendDanmuAsync(_config.SessionId, _lesson.LessonId, content, int.Parse(_config.Region));
            _lesson.SentDanmuDict[content] = now;
            _lesson.DanmuDict[content] = new List<double>();
            _onMessage($"{_lesson.LessonName} 弹幕发送成功！内容：{content}", 1);
        }
        else
        {
            sameContentList.Add(now);
        }
    }

    private async Task OnLessonFinishedAsync()
    {
        _onMessage($"{_lesson.LessonName} 下课了", 7);
        await StopAsync();
    }

    private async Task OnPresentationUpdatedAsync(string presentationId)
    {
        await LoadPresentationAsync(presentationId);
    }

    private async Task OnPresentationCreatedAsync(string presentationId)
    {
        await LoadPresentationAsync(presentationId);
    }

    private void OnCallPaused(CallPausedMessage message)
    {
        string msg = $"{_lesson.LessonName} 点名了，点到了：{message.Name}";
        int type = _lesson.UserName == message.Name ? 5 : 6;
        _onMessage(msg, type);
    }

    private async Task OnProblemInfoAsync(ProblemInfoMessage message)
    {
        if (!_config.AutoAnswer)
        {
            _onMessage($"{_lesson.LessonName} 检测到问题，但未开启自动回答", 3);
            return;
        }

        int timeLeft = message.Limit;
        if (message.Limit != -1)
        {
            long elapsed = (message.Now - message.Dt) / 1000;
            timeLeft = message.Limit - (int)elapsed;
        }

        if (timeLeft > 0 || timeLeft == -1)
        {
            await StartAnswerAsync(message.ProblemId, timeLeft);
        }
    }

    private async Task LoadPresentationAsync(string presentationId)
    {
        var presentation = await _apiService.GetPresentationAsync(_config.SessionId, presentationId, int.Parse(_config.Region));
        
        // 提取题目
        foreach (var slide in presentation.Slides.Where(s => s.Problem != null))
        {
            var problem = slide.Problem!;
            problem.Index = slide.Index;
            
            if (!_lesson.Problems.Any(p => p.ProblemId == problem.ProblemId))
            {
                _lesson.Problems.Add(problem);
                _lesson.ProblemsDict[problem.Index] = problem.Answers;
            }
        }

        // 打印答案
        var answers = new Dictionary<int, List<string>>();
        foreach (var problem in _lesson.Problems)
        {
            answers[problem.Index] = problem.Answers;
        }
        _onMessage($"{_lesson.LessonName}:{presentation.Title} 的答案为 {string.Join(", ", answers.Select(kv => $"{kv.Key}:{string.Join(",", kv.Value)}"))}", 0);

        // TODO: 下载PPT (将在后续实现)
    }

    private async Task StartAnswerAsync(string problemId, int limit)
    {
        var problem = _lesson.Problems.FirstOrDefault(p => p.ProblemId == problemId);
        if (problem == null)
        {
            string msg = limit == -1
                ? $"{_lesson.LessonName} 的问题没有找到答案，该题不限时，请尽快前往雨课堂回答"
                : $"{_lesson.LessonName} 的问题没有找到答案，请在 {limit} 秒内前往雨课堂回答";
            _onMessage(msg, 4);
            return;
        }

        // 如果已经回答过，跳过
        if (problem.Result != null) return;

        // 准备答案
        List<string> answers = new();
        if (problem.Blanks != null && problem.Blanks.Count > 0)
        {
            // 填空题从每个空中随机选择一个答案
            var random = new Random();
            foreach (var blank in problem.Blanks)
            {
                if (blank.Answers.Count > 0)
                {
                    answers.Add(blank.Answers[random.Next(blank.Answers.Count)]);
                }
            }
        }
        else
        {
            answers = problem.Answers;
        }

        // 如果没有答案或者是填空题（type=3），不自动回答
        if (answers.Count == 0 || problem.ProblemType == 3)
        {
            string msg = limit == -1
                ? $"{_lesson.LessonName} 的问题没有找到答案，该题不限时，请尽快前往雨课堂回答"
                : $"{_lesson.LessonName} 的问题没有找到答案，请在 {limit} 秒内前往雨课堂回答";
            _onMessage(msg, 4);
            return;
        }

        // 计算延迟
        int waitTime = AnswerDelayCalculator.CalculateWaitTime(
            limit,
            _config.AnswerConfig.AnswerDelay.Type,
            _config.AnswerConfig.AnswerDelay.Custom.Percent);

        if (waitTime > 0)
        {
            _onMessage($"{_lesson.LessonName} 检测到问题，将在 {waitTime} 秒后自动回答，答案为 {string.Join(",", answers)}", 3);
            await Task.Delay(waitTime * 1000);
        }
        else
        {
            _onMessage($"{_lesson.LessonName} 检测到问题，剩余时间小于15秒，将立即自动回答，答案为 {string.Join(",", answers)}", 3);
        }

        // 回答问题
        bool success = await _apiService.AnswerQuestionAsync(
            _config.SessionId,
            problem.ProblemId,
            problem.ProblemType,
            answers,
            int.Parse(_config.Region));

        string resultMsg = success
            ? $"{_lesson.LessonName} 自动回答成功"
            : $"{_lesson.LessonName} 自动回答失败";
        _onMessage(resultMsg, 4);
    }

    private async Task QueryProblemInfoAsync(string problemId)
    {
        var query = new QueryProblemInfoMessage
        {
            LessonId = _lesson.LessonId,
            ProblemId = problemId
        };
        await _webSocketService.SendMessageAsync(query);
    }

    public void Dispose()
    {
        _messageSubscription?.Dispose();
        _webSocketService?.Dispose();
    }
}
