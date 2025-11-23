using System;
using System.IO;
using System.Threading.Tasks;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 登录服务接口
/// </summary>
public interface ILoginService
{
    /// <summary>
    /// 获取登录二维码
    /// </summary>
    /// <param name="region">区域索引</param>
    /// <returns>二维码图片数据流</returns>
    Task<Stream?> GetLoginQrCodeAsync(int region);

    /// <summary>
    /// 开始监听登录状态
    /// </summary>
    /// <param name="region">区域索引</param>
    /// <returns>登录成功后的 SessionId</returns>
    Task<string> WaitForLoginAsync(int region);

    /// <summary>
    /// 停止监听
    /// </summary>
    void StopWaiting();
}
