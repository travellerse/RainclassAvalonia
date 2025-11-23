using System;

namespace RainclassAvalonia.Core.Utilities;

/// <summary>
/// 雨课堂主机地址帮助类
/// </summary>
public static class HostHelper
{
    private static readonly string[] Hosts = new[]
    {
        "www.yuketang.cn",
        "pro.yuketang.cn",
        "changjiang.yuketang.cn",
        "huanghe.yuketang.cn"
    };

    private static readonly string[] Names = new[]
    {
        "雨课堂",
        "荷塘雨课堂",
        "长江雨课堂",
        "黄河雨课堂"
    };

    /// <summary>
    /// 根据区域索引获取主机地址
    /// </summary>
    /// <param name="region">区域索引 (0-3)</param>
    /// <returns>主机地址</returns>
    public static string GetHost(int region)
    {
        if (region < 0 || region >= Hosts.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(region), $"Region must be between 0 and {Hosts.Length - 1}");
        }
        return Hosts[region];
    }

    /// <summary>
    /// 根据区域索引获取名称
    /// </summary>
    /// <param name="region">区域索引 (0-3)</param>
    /// <returns>雨课堂名称</returns>
    public static string GetName(int region)
    {
        if (region < 0 || region >= Names.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(region), $"Region must be between 0 and {Names.Length - 1}");
        }
        return Names[region];
    }

    /// <summary>
    /// 获取 WebSocket URL
    /// </summary>
    /// <param name="region">区域索引</param>
    /// <returns>WebSocket URL</returns>
    public static string GetWebSocketUrl(int region)
    {
        return $"wss://{GetHost(region)}/wsapp/";
    }

    /// <summary>
    /// 获取 API 基础 URL
    /// </summary>
    /// <param name="region">区域索引</param>
    /// <returns>API 基础 URL</returns>
    public static string GetApiBaseUrl(int region)
    {
        return $"https://{GetHost(region)}";
    }
}
