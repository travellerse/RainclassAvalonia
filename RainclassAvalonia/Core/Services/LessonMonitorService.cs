using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using System.Threading;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 课程监控服务，负责监控所有正在进行的课程
/// </summary>
public class LessonMonitorService : IDisposable
{
    private readonly IConfigurationService _configService;
    private readonly IRainClassroomApiService _apiService;
    private readonly List<LessonMonitor> _activeLessonMonitors = new();
    private readonly Subject<(string Message, int Type)> _messagesSubject = new();
    private readonly Subject<Lesson> _activeLessonsSubject = new();
    private CancellationTokenSource? _cancellationTokenSource;
    private Task? _monitorTask;
    private AppConfiguration? _config;
    private User? _currentUser;

    public IObservable<(string Message, int Type)> Messages => _messagesSubject.AsObservable();
    public IObservable<Lesson> ActiveLessons => _activeLessonsSubject.AsObservable();
    public bool IsMonitoring => _monitorTask != null && !_monitorTask.IsCompleted;

    public LessonMonitorService(IConfigurationService configService, IRainClassroomApiService apiService)
    {
        _configService = configService;
        _apiService = apiService;
    }

    /// <summary>
    /// 启动监控
    /// </summary>
    public async Task StartMonitoringAsync()
    {
        if (IsMonitoring)
        {
            AddMessage("监控已在运行中", 0);
            return;
        }

        // 加载配置
        _config = await _configService.LoadConfigurationAsync();

        // 验证登录状态
        var (code, userInfo) = await _apiService.GetUserInfoAsync(_config.SessionId, int.Parse(_config.Region));
        if (code != 0 || userInfo == null)
        {
            AddMessage("登录状态无效，请重新登录", 8);
            return;
        }

        _currentUser = new User
        {
            UserId = userInfo.Id,
            Name = userInfo.Name
        };

        AddMessage($"登录成功，当前登录用户：{_currentUser.Name}", 0);
        AddMessage($"当前登录：{HostHelper.GetName(int.Parse(_config.Region))}", 0);
        AddMessage("启动监控成功", 0);

        _cancellationTokenSource = new CancellationTokenSource();
        _monitorTask = Task.Run(() => MonitorLoopAsync(_cancellationTokenSource.Token));
    }

    /// <summary>
    /// 停止监控
    /// </summary>
    public async Task StopMonitoringAsync()
    {
        if (!IsMonitoring)
        {
            return;
        }

        AddMessage("正在停止监控...", 0);

        _cancellationTokenSource?.Cancel();

        // 停止所有课程监听
        foreach (var monitor in _activeLessonMonitors.ToList())
        {
            await monitor.StopAsync();
            monitor.Dispose();
        }
        _activeLessonMonitors.Clear();

        if (_monitorTask != null)
        {
            await _monitorTask;
        }

        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;
        _monitorTask = null;

        AddMessage("监控已停止", 0);
    }

    /// <summary>
    /// 监控循环
    /// </summary>
    private async Task MonitorLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // 获取课程列表
                var lessons = await _apiService.GetOnLessonsAsync(_config!.SessionId, int.Parse(_config.Region));

                foreach (var lessonInfo in lessons)
                {
                    // 检查是否已经在监听
                    if (_activeLessonMonitors.Any(m => m.Lesson.LessonId == lessonInfo.LessonId))
                    {
                        continue;
                    }

                    // 创建新的课程对象
                    var lesson = new Lesson
                    {
                        LessonId = lessonInfo.LessonId,
                        LessonName = lessonInfo.CourseName,
                        ClassroomId = lessonInfo.ClassroomId,
                        UserId = _currentUser!.UserId,
                        UserName = _currentUser.Name
                    };

                    // 计算延迟时间
                    int delayTime = 0;
                    if (_config.SignConfig.DelayTime.Type == 1)
                    {
                        var random = new Random();
                        int maxTime = Math.Max(10, _config.SignConfig.DelayTime.Custom.Time);
                        delayTime = random.Next(10, maxTime);
                    }

                    // 创建监听器
                    var monitor = new LessonMonitor(lesson, _config, _apiService, AddMessage);
                    _activeLessonMonitors.Add(monitor);
                    _activeLessonsSubject.OnNext(lesson);

                    // 启动监听（异步，不等待）
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await monitor.StartAsync(delayTime);
                        }
                        catch (Exception ex)
                        {
                            AddMessage($"课程 {lesson.LessonName} 监听出错: {ex.Message}", 8);
                        }
                        finally
                        {
                            _activeLessonMonitors.Remove(monitor);
                            monitor.Dispose();
                        }
                    }, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                // 网络异常处理
                AddMessage($"网络异常：{ex.Message}", 8);
                
                // 等待网络恢复
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(5000, cancellationToken);
                    
                    bool networkOk = await NetworkHelper.TestNetworkAsync();
                    if (networkOk)
                    {
                        AddMessage("网络已恢复，监听继续", 8);
                        break;
                    }
                }
            }

            // 等待30秒后继续下一次检查
            try
            {
                await Task.Delay(30000, cancellationToken);
            }
            catch (TaskCanceledException)
            {
                break;
            }
        }

        // 清理所有监听器
        foreach (var monitor in _activeLessonMonitors.ToList())
        {
            try
            {
                await monitor.StopAsync();
            }
            catch
            {
                // 忽略停止错误
            }
            monitor.Dispose();
        }
        _activeLessonMonitors.Clear();
    }

    /// <summary>
    /// 添加消息
    /// </summary>
    private void AddMessage(string message, int type)
    {
        _messagesSubject.OnNext((message, type));
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        
        foreach (var monitor in _activeLessonMonitors)
        {
            monitor.Dispose();
        }
        _activeLessonMonitors.Clear();
        
        _messagesSubject.Dispose();
        _activeLessonsSubject.Dispose();
    }
}
