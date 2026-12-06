using System.Net.WebSockets;
using System.Text;
using HandMouse.Core.Protocol;

namespace HandMouse.Core.Service;

/// <summary>Connects with <see cref="ClientWebSocket"/>, retrying while the service starts up.</summary>
public sealed class WebSocketServiceConnector : IServiceConnector
{
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(300);

    public async Task<IServiceConnection> ConnectAsync(int port, Task processExited, CancellationToken ct)
    {
        var uri = new Uri($"ws://127.0.0.1:{port}");
        var deadline = DateTime.UtcNow + Timeout;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            if (processExited.IsCompleted)
                throw new IOException("the service process exited during start-up");
            var socket = new ClientWebSocket();
            try
            {
                await socket.ConnectAsync(uri, ct).ConfigureAwait(false);
                return new Connection(socket);
            }
            catch (WebSocketException) when (DateTime.UtcNow < deadline)
            {
                socket.Dispose();
                await Task.Delay(RetryDelay, ct).ConfigureAwait(false);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }
    }

    private sealed class Connection : IServiceConnection
    {
        private readonly ClientWebSocket _socket;
        private readonly SemaphoreSlim _sendLock = new(1, 1);
        private readonly CancellationTokenSource _cts = new();

        public Connection(ClientWebSocket socket)
        {
            _socket = socket;
            Completion = Task.Run(ReceiveLoop);
        }

        public event Action<ServiceMessage>? MessageReceived;

        public Task Completion { get; }

        public async Task SendAsync(string json, CancellationToken ct = default)
        {
            var bytes = Encoding.UTF8.GetBytes(json);
            await _sendLock.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await _socket.SendAsync(bytes, WebSocketMessageType.Text, endOfMessage: true, ct)
                    .ConfigureAwait(false);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        private async Task ReceiveLoop()
        {
            var buffer = new byte[16 * 1024];
            var message = new MemoryStream();
            try
            {
                while (_socket.State == WebSocketState.Open)
                {
                    var result = await _socket.ReceiveAsync(buffer, _cts.Token).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                        break;
                    message.Write(buffer, 0, result.Count);
                    if (!result.EndOfMessage)
                        continue;
                    var text = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);
                    message.SetLength(0);
                    ServiceMessage parsed;
                    try
                    {
                        parsed = ProtocolSerializer.Parse(text);
                    }
                    catch (ProtocolException)
                    {
                        continue; // a malformed message is skipped, the connection stays
                    }

                    MessageReceived?.Invoke(parsed);
                }
            }
            catch (Exception e) when (e is WebSocketException or OperationCanceledException or IOException)
            {
                // connection lost or closed by us
            }
        }

        public async ValueTask DisposeAsync()
        {
            await _cts.CancelAsync().ConfigureAwait(false);
            try
            {
                if (_socket.State == WebSocketState.Open)
                {
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                    await _socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", timeout.Token)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception e) when (e is WebSocketException or OperationCanceledException)
            {
                // ignore: the socket is going away anyway
            }

            await Completion.ConfigureAwait(false);
            _socket.Dispose();
            _cts.Dispose();
            _sendLock.Dispose();
        }
    }
}
