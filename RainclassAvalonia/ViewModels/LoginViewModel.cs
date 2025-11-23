using System;
using System.IO;
using System.Reactive;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using ReactiveUI;
using RainclassAvalonia.Core.Services;
using RainclassAvalonia.Core.Models;

namespace RainclassAvalonia.ViewModels;

public class LoginViewModel : ViewModelBase
{
    private readonly ILoginService _loginService;
    private readonly IConfigurationService _configService;
    private readonly MainViewModel _mainViewModel;

    private Bitmap? _qrCodeImage;
    public Bitmap? QrCodeImage
    {
        get => _qrCodeImage;
        set => this.RaiseAndSetIfChanged(ref _qrCodeImage, value);
    }

    private string _statusMessage = "请选择区域并点击获取二维码";
    public string StatusMessage
    {
        get => _statusMessage;
        set => this.RaiseAndSetIfChanged(ref _statusMessage, value);
    }

    private int _selectedRegionIndex = 0;
    public int SelectedRegionIndex
    {
        get => _selectedRegionIndex;
        set => this.RaiseAndSetIfChanged(ref _selectedRegionIndex, value);
    }

    public ReactiveCommand<Unit, Unit> GetQrCodeCommand { get; }

    public LoginViewModel(ILoginService loginService, IConfigurationService configService, MainViewModel mainViewModel)
    {
        _loginService = loginService;
        _configService = configService;
        _mainViewModel = mainViewModel;

        GetQrCodeCommand = ReactiveCommand.CreateFromTask(GetQrCodeAsync);
    }

    private async Task GetQrCodeAsync()
    {
        try
        {
            StatusMessage = "正在获取二维码...";
            var stream = await _loginService.GetLoginQrCodeAsync(SelectedRegionIndex);
            
            if (stream != null)
            {
                QrCodeImage = new Bitmap(stream);
                StatusMessage = "请使用微信扫码登录";
                
                // 开始等待登录
                _ = WaitForLoginAsync();
            }
            else
            {
                StatusMessage = "获取二维码失败，请重试";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"错误: {ex.Message}";
        }
    }

    private async Task WaitForLoginAsync()
    {
        try
        {
            string sessionId = await _loginService.WaitForLoginAsync(SelectedRegionIndex);
            
            // 保存配置
            var config = await _configService.LoadConfigurationAsync();
            config.SessionId = sessionId;
            config.Region = SelectedRegionIndex.ToString();
            await _configService.SaveConfigurationAsync(config);

            StatusMessage = "登录成功！";
            await Task.Delay(1000);
            
            // 跳转到仪表盘
            _mainViewModel.NavigateToDashboard();
        }
        catch (Exception ex)
        {
            StatusMessage = $"登录失败: {ex.Message}";
        }
    }
}
