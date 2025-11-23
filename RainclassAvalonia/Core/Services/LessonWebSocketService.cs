using System;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Reactive.Subjects;
using System.Reactive.Linq;
using RainclassAvalonia.Core.Models;
using RainclassAvalonia.Core.Utilities;

namespace RainclassAvalonia.Core.Services;

/// <summary>
/// 课程 WebSocket 服务
/// </summary>
public class LessonWebSocketService : IDisposable
{
    private ClientWebSocket? _webSocket;
    private CancellationTokenSource? _cancellationTokenSource;
    private readonly Subject<WebSocketMessageBase> _messagesSubject = new();
    private readonly Subject<bool> _connectionStateSubject = new();
    
    public IObservable<WebSocketMessageBase> Messages => _messagesSubject.AsObservable();
    public IObservable<bool> ConnectionState => _connectionStateSubject.AsObservable();

    /// <summary>
    /// 连接到 WebSocket
    /// </summary>
    public async Task ConnectAsync(string lessonId, string userId, string auth, string sessionId, int region)
    {
        if (_webSocket != null && _webSocket.State == WebSocketState.Open)
        {
            await DisconnectAsync();
        }

        _webSocket = new ClientWebSocket();
        _cancellationTokenSource = new CancellationTokenSource();

        // 设置请求头
        _webSocket.Options.SetRequestHeader("Cookie", $"sessionid={sessionId}");
        _webSocket.Options.SetRequestHeader("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64; rv:97.0) Gecko/20100101 Firefox/97.0");

        string wsUrl = HostHelper.GetWebSocketUrl(region);
        await _webSocket.ConnectAsync(new Uri(wsUrl), _cancellationTokenSource.Token);
        _connectionStateSubject.OnNext(true);

        // 发送握手消息
        var handshake = new ClientHandshakeMessage
        {
            UserId = userId,
            Auth = auth,
            LessonId = lessonId
        };
        await SendMessageAsync(handshake);

        // 开始接收消息
        _ = Task.Run(() => ReceiveMessagesAsync(_cancellationTokenSource.Token));
    }

    /// <summary>
    /// 断开连接
    /// </summary>
    public async Task DisconnectAsync()
    {
        if (_cancellationTokenSource != null)
        {
            _cancellationTokenSource.Cancel();
            _cancellationTokenSource.Dispose();
            _cancellationTokenSource = null;
        }

        if (_webSocket != null)
        {
            if (_webSocket.State == WebSocketState.Open)
            {
                await _webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
            }
            _webSocket.Dispose();
            _webSocket = null;
        }

        _connectionStateSubject.OnNext(false);
    }

    /// <summary>
    /// 发送消息
    /// </summary>
    public async Task SendMessageAsync<T>(T message)
    {
        if (_webSocket == null || _webSocket.State != WebSocketState.Open)
        {
            throw new InvalidOperationException("WebSocket is not connected");
        }

        string json = JsonSerializer.Serialize(message);
        byte[] buffer = Encoding.UTF8.GetBytes(json);
        
        await _webSocket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    /// <summary>
    /// 接收消息循环
    /// </summary>
    private async Task ReceiveMessagesAsync(CancellationToken cancellationToken)
    {
        var buffer = new byte[1024 * 4];
        var messageBuilder = new StringBuilder();

        try
        {
            while (_webSocket != null && _webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                WebSocketReceiveResult result;
                messageBuilder.Clear();

                do
                {
                    result = await _webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await DisconnectAsync();
                        return;
                    }

                    messageBuilder.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                } while (!result.EndOfMessage);

                string message = messageBuilder.ToString();
                ProcessMessage(message);
            }
        }
        catch (OperationCanceledException)
        {
            // 正常取消，不处理
        }
        catch (Exception)
        {
            // WebSocket 错误，断开连接
            await DisconnectAsync();
        }
    }

    /// <summary>
    /// 处理接收到的消息
    /// </summary>
    private void ProcessMessage(string message)
    {
        try
        {
            // 首先解析出 operation 字段
            using var doc = JsonDocument.Parse(message);
            if (!doc.RootElement.TryGetProperty("op", out var opElement))
            {
                return;
            }

            string op = opElement.GetString() ?? string.Empty;
            WebSocketMessageBase? parsedMessage = op switch
            {
                "hello" => JsonSerializer.Deserialize<HelloMessage>(message),
                "unlockproblem" => JsonSerializer.Deserialize<UnlockProblemMessage>(message),
                "newdanmu" => JsonSerializer.Deserialize<NewDanmuMessage>(message),
                "lessonfinished" => JsonSerializer.Deserialize<LessonFinishedMessage>(message),
                "presentationupdated" => JsonSerializer.Deserialize<PresentationUpdatedMessage>(message),
                "presentationcreated" => JsonSerializer.Deserialize<PresentationCreatedMessage>(message),
                "callpaused" => JsonSerializer.Deserialize<CallPausedMessage>(message),
                "probleminfo" => JsonSerializer.Deserialize<ProblemInfoMessage>(message),
                _ => null
            };

            if (parsedMessage != null)
            {
                _messagesSubject.OnNext(parsedMessage);
            }
        }
        catch (Exception)
        {
            // 忽略解析错误
        }
    }

    public void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        _webSocket?.Dispose();
        _messagesSubject.Dispose();
        _connectionStateSubject.Dispose();
    }
}
