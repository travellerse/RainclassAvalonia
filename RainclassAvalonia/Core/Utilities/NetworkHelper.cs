using System;
using System.Net.Http;
using System.Threading.Tasks;

namespace RainclassAvalonia.Core.Utilities;

/// <summary>
/// 网络连接检测帮助类
/// </summary>
public static class NetworkHelper
{
    private static readonly HttpClient HttpClient = new();

    /// <summary>
    /// 测试网络连接
    /// </summary>
    /// <returns>网络是否可用</returns>
    public static async Task<bool> TestNetworkAsync()
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "https://pro.yuketang.cn");
            using var response = await HttpClient.SendAsync(request);
            return response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Redirect;
        }
        catch
        {
            return false;
        }
    }
}
