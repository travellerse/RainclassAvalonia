using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using RainclassAvalonia.Core.Services;
using RainclassAvalonia.ViewModels;
using RainclassAvalonia.Views;
using System.Net.Http;

namespace RainclassAvalonia;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // 配置依赖注入
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = _serviceProvider.GetRequiredService<MainViewModel>()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void ConfigureServices(IServiceCollection services)
    {
        // 注册 HttpClient 作为单例
        services.AddSingleton<HttpClient>();

        // 注册核心服务
        services.AddSingleton<IConfigurationService, ConfigurationService>();
        services.AddSingleton<IRainClassroomApiService, RainClassroomApiService>();
        services.AddSingleton<ILoginService, LoginService>();
        services.AddSingleton<LessonMonitorService>();

        // 注册 ViewModels（使用 Transient 以便每次获取新实例）
        services.AddTransient<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<DashboardViewModel>();
    }
}