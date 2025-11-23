using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 配置管理服务接口
/// </summary>
public interface IConfigurationService
{
    /// <summary>
    /// 加载配置
    /// </summary>
    Task<AppConfiguration> LoadConfigurationAsync();

    /// <summary>
    /// 保存配置
    /// </summary>
    Task SaveConfigurationAsync(AppConfiguration config);

    /// <summary>
    /// 获取默认配置
    /// </summary>
    AppConfiguration GetDefaultConfiguration();
}
