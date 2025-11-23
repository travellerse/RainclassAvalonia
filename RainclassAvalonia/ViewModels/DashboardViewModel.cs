using System;
using System.Collections.ObjectModel;
using System.Reactive;
using System.Threading.Tasks;
using Avalonia.Threading;
using ReactiveUI;
using RainclassAvalonia.Core.Services;
using RainclassAvalonia.Core.Models;

namespace RainclassAvalonia.ViewModels;

public class DashboardViewModel : ReactiveObject
{
    private readonly LessonMonitorService _monitorService;
    private readonly IConfigurationService _configService;
    private readonly MainViewModel _mainViewModel;

    public ObservableCollection<LessonItemViewModel> ActiveLessons { get; } = new();
    public ObservableCollection<LogItemViewModel> Logs { get; } = new();

    private bool _isMonitoring;
    public bool IsMonitoring
    {
        get => _isMonitoring;
        set => this.RaiseAndSetIfChanged(ref _isMonitoring, value);
    }

    public ReactiveCommand<Unit, Unit> ToggleMonitoringCommand { get; }
    public ReactiveCommand<Unit, Unit> LogoutCommand { get; }

    public DashboardViewModel(LessonMonitorService monitorService, IConfigurationService configService, MainViewModel mainViewModel)
    {
        _monitorService = monitorService;
        _configService = configService;
        _mainViewModel = mainViewModel;

        ToggleMonitoringCommand = ReactiveCommand.CreateFromTask(ToggleMonitoringAsync);
        LogoutCommand = ReactiveCommand.Create(Logout);

        // 订阅消息流
        _monitorService.Messages.Subscribe(msg => 
        {
            Dispatcher.UIThread.Post(() =>
            {
                Logs.Insert(0, new LogItemViewModel(msg.Message, msg.Type));
                // 保持日志数量在合理范围
                if (Logs.Count > 100) Logs.RemoveAt(Logs.Count - 1);
            });
        });

        // 订阅活跃课程
        _monitorService.ActiveLessons.Subscribe(lesson =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                ActiveLessons.Add(new LessonItemViewModel(lesson));
            });
        });

        // 自动启动监控
        _ = ToggleMonitoringCommand.Execute();
    }

    private async Task ToggleMonitoringAsync()
    {
        if (IsMonitoring)
        {
            await _monitorService.StopMonitoringAsync();
            IsMonitoring = false;
        }
        else
        {
            await _monitorService.StartMonitoringAsync();
            IsMonitoring = true;
        }
    }

    private void Logout()
    {
        // 不需要 await，因为我们马上就要导航离开了
        _ = _monitorService.StopMonitoringAsync();
        _mainViewModel.NavigateToLogin();
    }
}

public class LessonItemViewModel : ViewModelBase
{
    public string LessonName { get; }
    public string TeacherName { get; }
    public string Status { get; } = "正在监听";

    public LessonItemViewModel(Lesson lesson)
    {
        LessonName = lesson.LessonName;
        TeacherName = lesson.TeacherName;
    }
}

public class LogItemViewModel
{
    public string Time { get; }
    public string Message { get; }
    public string Color { get; }

    public LogItemViewModel(string message, int type)
    {
        Time = DateTime.Now.ToString("HH:mm:ss");
        Message = message;
        Color = type switch
        {
            1 => "#00A854", // 绿色 (成功)
            4 => "#00A854",
            8 => "#F04134", // 红色 (错误)
            _ => "#333333"  // 默认黑
        };
    }
}
