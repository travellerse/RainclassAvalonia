using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 配置管理服务实现
/// </summary>
public class ConfigurationService : IConfigurationService
{
    private readonly JsonSerializerOptions _jsonOptions;

    public ConfigurationService()
    {
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
    }

    /// <summary>
    /// 加载配置
    /// </summary>
    public async Task<AppConfiguration> LoadConfigurationAsync()
    {
        string configPath = PathHelper.GetConfigPath();

        if (!File.Exists(configPath))
        {
            // 如果配置文件不存在，创建默认配置
            var defaultConfig = GetDefaultConfiguration();
            await SaveConfigurationAsync(defaultConfig);
            return defaultConfig;
        }

        try
        {
            string json = await File.ReadAllTextAsync(configPath);
            var config = JsonSerializer.Deserialize<AppConfiguration>(json, _jsonOptions);
            
            if (config == null)
            {
                // 如果反序列化失败，返回默认配置
                var defaultConfig = GetDefaultConfiguration();
                await SaveConfigurationAsync(defaultConfig);
                return defaultConfig;
            }

            // 验证配置完整性，如果缺少字段则用默认值补充
            return ValidateAndMergeConfig(config);
        }
        catch (Exception)
        {
            // 配置文件损坏，使用默认配置
            var defaultConfig = GetDefaultConfiguration();
            await SaveConfigurationAsync(defaultConfig);
            return defaultConfig;
        }
    }

    /// <summary>
    /// 保存配置
    /// </summary>
    public async Task SaveConfigurationAsync(AppConfiguration config)
    {
        string configPath = PathHelper.GetConfigPath();
        string json = JsonSerializer.Serialize(config, _jsonOptions);
        await File.WriteAllTextAsync(configPath, json);
    }

    /// <summary>
    /// 获取默认配置
    /// </summary>
    public AppConfiguration GetDefaultConfiguration()
    {
        return new AppConfiguration
        {
            SessionId = string.Empty,
            Region = "1",
            AutoDanmu = false,
            DanmuConfig = new DanmuConfig
            {
                DanmuLimit = 5
            },
            AudioOn = true,
            AudioConfig = new AudioConfig
            {
                AudioType = new AudioTypeConfig
                {
                    SendDanmu = false,
                    OthersDanmu = false,
                    ReceiveProblem = true,
                    AnswerResult = true,
                    ImCalled = true,
                    OthersCalled = true,
                    CourseInfo = true,
                    NetworkInfo = true
                }
            },
            AutoAnswer = true,
            AnswerConfig = new AnswerConfig
            {
                AnswerDelay = new AnswerDelayConfig
                {
                    Type = 1,
                    Custom = new CustomDelayConfig
                    {
                        Percent = 50
                    }
                }
            },
            SignConfig = new SignConfig
            {
                DelayTime = new DelayTimeConfig
                {
                    Type = 1,
                    Custom = new CustomSignDelayConfig
                    {
                        Time = 120,
                        Cutoff = 120
                    }
                }
            }
        };
    }

    /// <summary>
    /// 验证并合并配置（用默认值补充缺失的字段）
    /// </summary>
    private AppConfiguration ValidateAndMergeConfig(AppConfiguration config)
    {
        var defaultConfig = GetDefaultConfiguration();

        // 确保所有嵌套对象不为null
        config.DanmuConfig ??= defaultConfig.DanmuConfig;
        config.AudioConfig ??= defaultConfig.AudioConfig;
        config.AudioConfig.AudioType ??= defaultConfig.AudioConfig.AudioType;
        config.AnswerConfig ??= defaultConfig.AnswerConfig;
        config.AnswerConfig.AnswerDelay ??= defaultConfig.AnswerConfig.AnswerDelay;
        config.AnswerConfig.AnswerDelay.Custom ??= defaultConfig.AnswerConfig.AnswerDelay.Custom;
        config.SignConfig ??= defaultConfig.SignConfig;
        config.SignConfig.DelayTime ??= defaultConfig.SignConfig.DelayTime;
        config.SignConfig.DelayTime.Custom ??= defaultConfig.SignConfig.DelayTime.Custom;

        return config;
    }
}
