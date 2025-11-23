using System;
using System.IO;

namespace RainclassAvalonia.Core.Utilities;

/// <summary>
/// 文件路径帮助类
/// </summary>
public static class PathHelper
{
    /// <summary>
    /// 获取配置文件目录
    /// </summary>
    /// <returns>配置文件目录路径</returns>
    public static string GetConfigDir()
    {
        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string configDir = Path.Combine(appDataPath, "RainclassAvalonia");
        
        // 确保目录存在
        if (!Directory.Exists(configDir))
        {
            Directory.CreateDirectory(configDir);
        }
        
        return configDir;
    }

    /// <summary>
    /// 获取配置文件路径
    /// </summary>
    /// <returns>配置文件完整路径</returns>
    public static string GetConfigPath()
    {
        return Path.Combine(GetConfigDir(), "config.json");
    }

    /// <summary>
    /// 获取下载目录
    /// </summary>
    /// <returns>下载目录路径</returns>
    public static string GetDownloadDir()
    {
        string configDir = GetConfigDir();
        string downloadDir = Path.Combine(configDir, "downloads");
        
        if (!Directory.Exists(downloadDir))
        {
            Directory.CreateDirectory(downloadDir);
        }
        
        return downloadDir;
    }

    /// <summary>
    /// 获取缓存目录
    /// </summary>
    /// <returns>缓存目录路径</returns>
    public static string GetCacheDir()
    {
        string configDir = GetConfigDir();
        string cacheDir = Path.Combine(configDir, "cache");
        
        if (!Directory.Exists(cacheDir))
        {
            Directory.CreateDirectory(cacheDir);
        }
        
        return cacheDir;
    }

    /// <summary>
    /// 验证并清理文件名中的非法字符
    /// </summary>
    /// <param name="fileName">原始文件名</param>
    /// <returns>清理后的文件名</returns>
    public static string SanitizeFileName(string fileName)
    {
        char[] invalidChars = Path.GetInvalidFileNameChars();
        foreach (char c in invalidChars)
        {
            fileName = fileName.Replace(c, '_');
        }
        return fileName;
    }
}
