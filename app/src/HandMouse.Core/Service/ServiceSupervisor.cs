using System.Net;
using System.Net.Sockets;
using HandMouse.Core.Protocol;

namespace HandMouse.Core.Service;

/// <summary>
/// Owns the gesture service: starts the process, connects, sends config / control, and restarts
/// it when the connection is lost - at most <see cref="MaxRestarts"/> times in a row, then
/// <see cref="ServiceState.Failed"/> until <see cref="RestartManually"/> (REQ §1.2, §1.3).
/// Events are raised on background threads.
/// </summary>
public sealed class ServiceSupervisor : IAsyncDisposable
{
    public const int MaxRestarts = 3;

    private readonly IServiceLauncher? _launcher;
    private readonly IServiceConnector _connector;
    private readonly object _gate = new();
    private CancellationTokenSource _cts = new();
    private Task _loop = Task.CompletedTask;
    private TaskCompletionSource _manualRestart = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private IServiceConnection? _connection;
    private ServiceConfig _config;
    private bool _recognitionEnabled;

    /// <param name="launcher">null when the service was not found.</param>
    public ServiceSupervisor(IServiceLauncher? launcher, IServiceConnector connector, ServiceConfig config, bool recognitionEnabled)
    {
        _launcher = launcher;
        _connector = connector;
        _config = config;
        _recognitionEnabled = recognitionEnabled;
    }

    public event Action? StateChanged;
    public event Action<StatusMessage>? StatusReceived;
    public event Action<GestureMessage>? GestureReceived;
    public event Action<ZoomMessage>? ZoomReceived;
    public event Action<CursorMessage>? CursorReceived;
    public event Action<CamerasMessage>? CamerasReceived;

    public ServiceState State { get; private set; } = ServiceState.Stopped;

    public ServiceFailure Failure { get; private set; }

    /// <summary>Restart number of the current start-up (0 = first start).</summary>
    public int Attempt { get; private set; }

    /// <summary>Last lines of service output when it failed (for the error dialog).</summary>
    public IReadOnlyList<string> FailureOutput { get; private set; } = [];

    /// <summary>Port chooser; 0 = any free port. Fixed port from settings otherwise.</summary>
    public int Port { get; init; }

    public TimeSpan RestartDelay { get; init; } = TimeSpan.FromSeconds(1);

    /// <summary>A connection that lived this long resets the restart counter.</summary>
    public TimeSpan StableConnection { get; init; } = TimeSpan.FromSeconds(60);

    public bool RecognitionEnabled => _recognitionEnabled;

    public void Start()
    {
        lock (_gate)
        {
            if (!_loop.IsCompleted)
                return;
            _cts = new CancellationTokenSource();
            _loop = Task.Run(() => RunAsync(_cts.Token));
        }
    }

    /// <summary>Retry after <see cref="ServiceState.Failed"/> (the "restart" button).</summary>
    public void RestartManually()
    {
        if (State == ServiceState.Failed)
            _manualRestart.TrySetResult();
    }

    public async Task SetRecognitionAsync(bool enabled)
    {
        _recognitionEnabled = enabled;
        await SendAsync(ProtocolSerializer.Control(enabled, ProtocolSerializer.NowMs())).ConfigureAwait(false);
    }

    public async Task ApplyConfigAsync(ServiceConfig config)
    {
        _config = config;
        await SendAsync(ProtocolSerializer.Config(config, ProtocolSerializer.NowMs())).ConfigureAwait(false);
    }

    public Task RequestCamerasAsync() => SendAsync(ProtocolSerializer.ListCameras(ProtocolSerializer.NowMs()));

    private async Task SendAsync(string json)
    {
        var connection = _connection;
        if (connection is null || State != ServiceState.Connected)
            return; // sent on the next connect
        try
        {
            await connection.SendAsync(json).ConfigureAwait(false);
        }
        catch (Exception e) when (e is IOException or System.Net.WebSockets.WebSocketException or ObjectDisposedException or InvalidOperationException)
        {
            // the connection is going away; the loop restarts the service
        }
    }

    private void SetState(ServiceState state, ServiceFailure failure = ServiceFailure.None)
    {
        State = state;
        Failure = failure;
        StateChanged?.Invoke();
    }

    private async Task RunAsync(CancellationToken ct)
    {
        if (_launcher is null)
        {
            SetState(ServiceState.Failed, ServiceFailure.NotFound);
            return;
        }

        var restarts = 0;
        while (!ct.IsCancellationRequested)
        {
            Attempt = restarts;
            SetState(ServiceState.Starting);
            var (failure, lived, output) = await RunOnceAsync(ct).ConfigureAwait(false);
            if (ct.IsCancellationRequested)
                break;

            if (lived >= StableConnection)
                restarts = 0;
            if (failure != ServiceFailure.VersionMismatch && restarts < MaxRestarts)
            {
                restarts++;
                await Task.Delay(RestartDelay, ct).ConfigureAwait(false);
                continue;
            }

            FailureOutput = output;
            _manualRestart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            SetState(ServiceState.Failed, failure);
            await _manualRestart.Task.WaitAsync(ct).ConfigureAwait(false);
            restarts = 0;
        }
    }

    /// <summary>One process lifetime. Returns why it ended and how long it was connected.</summary>
    private async Task<(ServiceFailure Failure, TimeSpan Lived, IReadOnlyList<string> Output)> RunOnceAsync(CancellationToken ct)
    {
        var port = Port != 0 ? Port : FreePort();
        IServiceProcess process;
        try
        {
            process = _launcher!.Start(port);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return (ServiceFailure.StartFailed, TimeSpan.Zero, [e.Message]);
        }

        using (process)
        {
            IServiceConnection connection;
            try
            {
                connection = await _connector.ConnectAsync(port, process.Exited, ct).ConfigureAwait(false);
            }
            catch (Exception e) when (e is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                return (ServiceFailure.StartFailed, TimeSpan.Zero, process.RecentOutput);
            }
            catch (OperationCanceledException)
            {
                return (ServiceFailure.None, TimeSpan.Zero, []);
            }

            await using (connection)
            {
                var hello = new TaskCompletionSource<HelloMessage>(TaskCreationOptions.RunContinuationsAsynchronously);
                connection.MessageReceived += message => OnMessage(message, hello);
                _connection = connection;
                try
                {
                    var first = await Task.WhenAny(hello.Task, connection.Completion, Task.Delay(TimeSpan.FromSeconds(10), ct))
                        .ConfigureAwait(false);
                    if (first != hello.Task)
                        return (ServiceFailure.ConnectionLost, TimeSpan.Zero, process.RecentOutput);
                    if (hello.Task.Result.ProtocolVersion != ProtocolInfo.Version)
                        return (ServiceFailure.VersionMismatch, TimeSpan.Zero, [$"service protocol v{hello.Task.Result.ProtocolVersion}, app v{ProtocolInfo.Version}"]);

                    await connection.SendAsync(ProtocolSerializer.Config(_config, ProtocolSerializer.NowMs()), ct).ConfigureAwait(false);
                    await connection.SendAsync(ProtocolSerializer.ListCameras(ProtocolSerializer.NowMs()), ct).ConfigureAwait(false);
                    if (_recognitionEnabled)
                        await connection.SendAsync(ProtocolSerializer.Control(true, ProtocolSerializer.NowMs()), ct).ConfigureAwait(false);

                    var since = DateTime.UtcNow;
                    SetState(ServiceState.Connected);
                    await Task.WhenAny(connection.Completion, process.Exited, Task.Delay(Timeout.Infinite, ct)).ConfigureAwait(false);
                    return (ServiceFailure.ConnectionLost, DateTime.UtcNow - since, process.RecentOutput);
                }
                catch (OperationCanceledException)
                {
                    return (ServiceFailure.None, TimeSpan.Zero, []);
                }
                catch (Exception e) when (e is IOException or System.Net.WebSockets.WebSocketException)
                {
                    return (ServiceFailure.ConnectionLost, TimeSpan.Zero, process.RecentOutput);
                }
                finally
                {
                    _connection = null;
                }
            }
        }
    }

    private void OnMessage(ServiceMessage message, TaskCompletionSource<HelloMessage> hello)
    {
        switch (message)
        {
            case HelloMessage h:
                hello.TrySetResult(h);
                break;
            case StatusMessage s:
                StatusReceived?.Invoke(s);
                break;
            case GestureMessage g:
                GestureReceived?.Invoke(g);
                break;
            case ZoomMessage z:
                ZoomReceived?.Invoke(z);
                break;
            case CursorMessage c:
                CursorReceived?.Invoke(c);
                break;
            case CamerasMessage c:
                CamerasReceived?.Invoke(c);
                break;
        }
    }

    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync().ConfigureAwait(false);
        try
        {
            await _loop.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // expected
        }

        _cts.Dispose();
        State = ServiceState.Stopped;
    }
}
