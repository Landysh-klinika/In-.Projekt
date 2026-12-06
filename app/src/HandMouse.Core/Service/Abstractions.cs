using HandMouse.Core.Protocol;

namespace HandMouse.Core.Service;

/// <summary>Starts the gesture service process on a given port.</summary>
public interface IServiceLauncher
{
    IServiceProcess Start(int port);
}

/// <summary>A running service process. Disposing it closes its stdin and kills it.</summary>
public interface IServiceProcess : IDisposable
{
    /// <summary>Completes when the process exits.</summary>
    Task Exited { get; }

    /// <summary>Last lines the service wrote to stderr (for error messages).</summary>
    IReadOnlyList<string> RecentOutput { get; }
}

/// <summary>Connects to the service's WebSocket.</summary>
public interface IServiceConnector
{
    Task<IServiceConnection> ConnectAsync(int port, Task processExited, CancellationToken ct);
}

/// <summary>An open connection; <see cref="Completion"/> ends when the connection is lost.</summary>
public interface IServiceConnection : IAsyncDisposable
{
    event Action<ServiceMessage>? MessageReceived;

    Task Completion { get; }

    Task SendAsync(string json, CancellationToken ct = default);
}

public enum ServiceState
{
    /// <summary>Not started yet or disposed.</summary>
    Stopped,

    /// <summary>Starting the process and connecting (also after a crash, see Attempt).</summary>
    Starting,

    /// <summary>Connected and version checked.</summary>
    Connected,

    /// <summary>Gave up after the allowed restarts; manual restart needed (REQ §1.3).</summary>
    Failed,
}

public enum ServiceFailure
{
    None,
    NotFound,
    StartFailed,
    ConnectionLost,
    VersionMismatch,
}
