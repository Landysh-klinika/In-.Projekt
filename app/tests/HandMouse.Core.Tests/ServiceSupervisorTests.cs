using System.Collections.Concurrent;
using System.Text.Json.Nodes;
using HandMouse.Core.Protocol;
using HandMouse.Core.Service;

namespace HandMouse.Core.Tests;

/// <summary>Supervisor logic with fake processes and connections (no Python, no sockets).</summary>
public sealed class ServiceSupervisorTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private sealed class FakeProcess : IServiceProcess
    {
        public TaskCompletionSource ExitedSource { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task Exited => ExitedSource.Task;
        public IReadOnlyList<string> RecentOutput { get; init; } = ["fake output"];
        public bool Disposed { get; private set; }
        public void Dispose() => Disposed = true;
    }

    private sealed class FakeLauncher : IServiceLauncher
    {
        public List<FakeProcess> Started { get; } = [];
        public List<int> Ports { get; } = [];

        public IServiceProcess Start(int port)
        {
            var p = new FakeProcess();
            lock (Started)
            {
                Started.Add(p);
                Ports.Add(port);
            }
            return p;
        }
    }

    private sealed class FakeConnection : IServiceConnection
    {
        public TaskCompletionSource Lost { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ConcurrentQueue<string> Sent { get; } = new();
        public event Action<ServiceMessage>? MessageReceived;
        public Task Completion => Lost.Task;

        public Task SendAsync(string json, CancellationToken ct = default)
        {
            Sent.Enqueue(json);
            return Task.CompletedTask;
        }

        public void Receive(ServiceMessage m) => MessageReceived?.Invoke(m);

        public ValueTask DisposeAsync()
        {
            Lost.TrySetResult();
            return ValueTask.CompletedTask;
        }

        public IEnumerable<string> SentTypes =>
            Sent.Select(s => JsonNode.Parse(s)!["type"]!.GetValue<string>() + (JsonNode.Parse(s)!["action"] is { } a ? ":" + a.GetValue<string>() : ""));
    }

    /// <summary>Each connect returns a new connection that says hello with the given version.</summary>
    private sealed class FakeConnector(int version = ProtocolInfo.Version, bool fail = false) : IServiceConnector
    {
        public List<FakeConnection> Connections { get; } = [];

        public Task<IServiceConnection> ConnectAsync(int port, Task processExited, CancellationToken ct)
        {
            if (fail)
                throw new IOException("cannot connect");
            var c = new FakeConnection();
            lock (Connections)
                Connections.Add(c);
            _ = Task.Run(async () =>
            {
                await Task.Delay(20, ct);
                c.Receive(new HelloMessage(1, version, "test"));
            }, ct);
            return Task.FromResult<IServiceConnection>(c);
        }

        public FakeConnection Last
        {
            get
            {
                lock (Connections)
                    return Connections[^1];
            }
        }
    }

    private static ServiceSupervisor Make(IServiceLauncher? launcher, IServiceConnector connector, bool recognition = true) =>
        new(launcher, connector, ServiceConfig.Default, recognition)
        {
            RestartDelay = TimeSpan.Zero,
        };

    private static async Task Until(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Wait;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "condition not met in time");
            await Task.Delay(10);
        }
    }

    [Fact]
    public async Task Connects_and_sends_config_cameras_and_start()
    {
        var launcher = new FakeLauncher();
        var connector = new FakeConnector();
        await using var sup = Make(launcher, connector);
        sup.Start();
        await Until(() => sup.State == ServiceState.Connected);
        Assert.Equal(["config", "list_cameras", "control:start"], connector.Last.SentTypes);
        Assert.True(launcher.Ports[0] > 0); // a free port was chosen
    }

    [Fact]
    public async Task Recognition_off_at_start_does_not_send_start_and_toggle_sends_control()
    {
        var connector = new FakeConnector();
        await using var sup = Make(new FakeLauncher(), connector, recognition: false);
        sup.Start();
        await Until(() => sup.State == ServiceState.Connected);
        Assert.Equal(["config", "list_cameras"], connector.Last.SentTypes);
        await sup.SetRecognitionAsync(true);
        await sup.SetRecognitionAsync(false);
        Assert.Equal(["config", "list_cameras", "control:start", "control:stop"], connector.Last.SentTypes);
    }

    [Fact]
    public async Task Messages_are_forwarded_as_events()
    {
        var connector = new FakeConnector();
        await using var sup = Make(new FakeLauncher(), connector);
        GestureMessage? gesture = null;
        StatusMessage? status = null;
        sup.GestureReceived += g => gesture = g;
        sup.StatusReceived += s => status = s;
        sup.Start();
        await Until(() => sup.State == ServiceState.Connected);
        connector.Last.Receive(new GestureMessage(5, GestureNames.Heart, "right", 1, 0.5, 0.5));
        connector.Last.Receive(new StatusMessage(6, CameraState.On, true, false, null));
        Assert.Equal(GestureNames.Heart, gesture?.Gesture);
        Assert.Equal(CameraState.On, status?.Camera);
    }

    [Fact]
    public async Task Lost_connection_restarts_at_most_three_times_then_fails()
    {
        var launcher = new FakeLauncher();
        var connector = new FakeConnector();
        await using var sup = Make(launcher, connector);
        sup.Start();
        for (var i = 0; i <= ServiceSupervisor.MaxRestarts; i++)
        {
            await Until(() => sup.State == ServiceState.Connected && connector.Connections.Count == i + 1);
            connector.Last.Lost.TrySetResult(); // the service crashed
        }

        await Until(() => sup.State == ServiceState.Failed);
        Assert.Equal(ServiceFailure.ConnectionLost, sup.Failure);
        Assert.Equal(1 + ServiceSupervisor.MaxRestarts, launcher.Started.Count);
        Assert.All(launcher.Started, p => Assert.True(p.Disposed)); // every process cleaned up
    }

    [Fact]
    public async Task Manual_restart_after_failure_starts_again()
    {
        var launcher = new FakeLauncher();
        var connector = new FakeConnector();
        await using var sup = Make(launcher, connector);
        sup.Start();
        for (var i = 0; i <= ServiceSupervisor.MaxRestarts; i++)
        {
            await Until(() => sup.State == ServiceState.Connected && connector.Connections.Count == i + 1);
            connector.Last.Lost.TrySetResult();
        }

        await Until(() => sup.State == ServiceState.Failed);
        sup.RestartManually();
        await Until(() => sup.State == ServiceState.Connected && connector.Connections.Count == 5);
    }

    [Fact]
    public async Task Process_exit_counts_as_lost_connection()
    {
        var launcher = new FakeLauncher();
        var connector = new FakeConnector();
        await using var sup = Make(launcher, connector);
        sup.Start();
        await Until(() => sup.State == ServiceState.Connected);
        launcher.Started[0].ExitedSource.TrySetResult();
        await Until(() => launcher.Started.Count == 2);
    }

    [Fact]
    public async Task Version_mismatch_fails_without_restarts()
    {
        var launcher = new FakeLauncher();
        await using var sup = Make(launcher, new FakeConnector(version: ProtocolInfo.Version + 1));
        sup.Start();
        await Until(() => sup.State == ServiceState.Failed);
        Assert.Equal(ServiceFailure.VersionMismatch, sup.Failure);
        Assert.Single(launcher.Started);
    }

    [Fact]
    public async Task Missing_service_fails_immediately()
    {
        await using var sup = Make(null, new FakeConnector());
        sup.Start();
        await Until(() => sup.State == ServiceState.Failed);
        Assert.Equal(ServiceFailure.NotFound, sup.Failure);
    }

    [Fact]
    public async Task Connect_failure_is_retried_then_fails_with_output()
    {
        var launcher = new FakeLauncher();
        await using var sup = Make(launcher, new FakeConnector(fail: true));
        sup.Start();
        await Until(() => sup.State == ServiceState.Failed);
        Assert.Equal(ServiceFailure.StartFailed, sup.Failure);
        Assert.Equal(1 + ServiceSupervisor.MaxRestarts, launcher.Started.Count);
        Assert.Equal(["fake output"], sup.FailureOutput);
    }

    [Fact]
    public async Task Dispose_stops_and_cleans_up()
    {
        var launcher = new FakeLauncher();
        var connector = new FakeConnector();
        var sup = Make(launcher, connector);
        sup.Start();
        await Until(() => sup.State == ServiceState.Connected);
        await sup.DisposeAsync();
        Assert.Equal(ServiceState.Stopped, sup.State);
        Assert.True(launcher.Started[0].Disposed);
    }
}
