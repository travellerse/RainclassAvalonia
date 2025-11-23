using ReactiveUI;
using System.Reactive;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Services;
using RainclassAvalonia.Core.Models;

namespace RainclassAvalonia.ViewModels;

public class MainViewModel : ViewModelBase
{
    private readonly IConfigurationService _configService;
    private readonly ILoginService _loginService;
    private readonly IRainClassroomApiService _apiService;
    private readonly LessonMonitorService _monitorService;
    
    private object? _currentView;
    public object? CurrentView
    {
        get => _currentView;
        set => this.RaiseAndSetIfChanged(ref _currentView, value);
    }

    public MainViewModel(
        IConfigurationService configService,
        ILoginService loginService,
        IRainClassroomApiService apiService,
        LessonMonitorService monitorService)
    {
        _configService = configService;
        _loginService = loginService;
        _apiService = apiService;
        _monitorService = monitorService;

        // 使用占位符，初始化时异步加载
        _currentView = null;
        
        InitializeAsync();
    }

    private async void InitializeAsync()
    {
        var config = await _configService.LoadConfigurationAsync();
        if (!string.IsNullOrEmpty(config.SessionId))
        {
            // 验证 SessionId 是否有效
            var (code, _) = await _apiService.GetUserInfoAsync(config.SessionId, int.Parse(config.Region));
            if (code == 0)
            {
                NavigateToDashboard();
                return;
            }
        }
        
        NavigateToLogin();
    }

    public void NavigateToLogin()
    {
        CurrentView = new LoginViewModel(_loginService, _configService, this);
    }

    public void NavigateToDashboard()
    {
        CurrentView = new DashboardViewModel(_monitorService, _configService, this);
    }
}
