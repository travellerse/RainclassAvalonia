using System;
using System.IO;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 登录服务实现
/// </summary>
public class LoginService : ILoginService, IDisposable
{
    private readonly HttpClient _httpClient;
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _cancellationTokenSource;
    private string? _ticket;

    public LoginService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Stream?> GetLoginQrCodeAsync(int region)
    {
        // 如果已经有连接，先断开
        StopWaiting();

        _cancellationTokenSource = new CancellationTokenSource();
        _webSocket = new ClientWebSocket();
        
        string wsUrl = HostHelper.GetWebSocketUrl(region);
        await _webSocket.ConnectAsync(new Uri(wsUrl), _cancellationTokenSource.Token);

        // 发送请求登录消息
        var request = new
        {
            op = "requestlogin",
            role = "web",
            version = 1.4,
            type = "qrcode",
            from = "web"
        };
        
        string json = JsonSerializer.Serialize(request);
        await _webSocket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, _cancellationTokenSource.Token);

        // 接收响应获取 ticket
        var buffer = new byte[1024 * 4];
        var result = await _webSocket.ReceiveAsync(buffer, _cancellationTokenSource.Token);
        string response = Encoding.UTF8.GetString(buffer, 0, result.Count);
        
        using var doc = JsonDocument.Parse(response);
        if (doc.RootElement.TryGetProperty("ticket", out var ticketElement))
        {
            _ticket = ticketElement.GetString();
            if (!string.IsNullOrEmpty(_ticket))
            {
                // 下载二维码图片
                var imageResponse = await _httpClient.GetAsync(_ticket);
                if (imageResponse.IsSuccessStatusCode)
                {
                    return await imageResponse.Content.ReadAsStreamAsync();
                }
            }
        }

        return null;
    }

    public async Task<string> WaitForLoginAsync(int region)
    {
        if (_webSocket == null || _webSocket.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("WebSocket not connected. Call GetLoginQrCodeAsync first.");
        }

        var buffer = new byte[1024 * 4];
        
        // 启动定时刷新线程
        _ = Task.Run(async () => await KeepAliveAsync(_cancellationTokenSource!.Token));

        while (!_cancellationTokenSource!.IsCancellationRequested)
        {
            var result = await _webSocket.ReceiveAsync(buffer, _cancellationTokenSource.Token);
            string message = Encoding.UTF8.GetString(buffer, 0, result.Count);

            using var doc = JsonDocument.Parse(message);
            if (doc.RootElement.TryGetProperty("op", out var opElement))
            {
                string op = opElement.GetString() ?? "";
                if (op == "loginsuccess")
                {
                    // UserID 可能是数字或字符串，需要兼容处理
                    string userId;
                    if (doc.RootElement.TryGetProperty("UserID", out var userIdElement))
                    {
                        userId = userIdElement.ValueKind == JsonValueKind.Number 
                            ? userIdElement.GetInt64().ToString() 
                            : userIdElement.GetString() ?? "";
                    }
                    else
                    {
                        userId = "";
                    }
                    
                    string auth = doc.RootElement.GetProperty("Auth").GetString() ?? "";
                    
                    return await PerformWebLoginAsync(userId, auth, region);
                }
            }
        }

        throw new OperationCanceledException("Login cancelled");
    }

    private async Task KeepAliveAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(60000, token); // 每60秒刷新一次
                
                if (_webSocket != null && _webSocket.State == WebSocketState.Open)
                {
                    var request = new
                    {
                        op = "requestlogin",
                        role = "web",
                        version = 1.4,
                        type = "qrcode",
                        from = "web"
                    };
                    string json = JsonSerializer.Serialize(request);
                    await _webSocket.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, token);
                }
            }
            catch
            {
                break;
            }
        }
    }

    private async Task<string> PerformWebLoginAsync(string userId, string auth, int region)
    {
        string url = $"https://{HostHelper.GetHost(region)}/pc/web_login";
        var data = new { UserID = userId, Auth = auth };
        var content = new StringContent(JsonSerializer.Serialize(data), Encoding.UTF8, "application/json");
        
        // 设置 User-Agent
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:104.0) Gecko/20100101 Firefox/104.0");

        var response = await _httpClient.PostAsync(url, content);
        
        // 从 Cookie 中提取 sessionid
        if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            foreach (var cookie in cookies)
            {
                if (cookie.Contains("sessionid="))
                {
                    var parts = cookie.Split(';');
                    foreach (var part in parts)
                    {
                        if (part.Trim().StartsWith("sessionid="))
                        {
                            return part.Trim().Substring("sessionid=".Length);
                        }
                    }
                }
            }
        }

        return string.Empty;
    }

    public void StopWaiting()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _cancellationTokenSource = null;

        if (_webSocket != null)
        {
            _webSocket.Dispose();
            _webSocket = null;
        }
    }

    public void Dispose()
    {
        StopWaiting();
    }
}
