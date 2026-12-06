namespace HandMouse.Core.Protocol;

/// <summary>
/// Constants of the app ↔ gesture service protocol (docs/protocol.md, ADR 0008).
/// </summary>
public static class ProtocolInfo
{
    /// <summary>Protocol version the app understands; compared with <c>hello.protocol_version</c>.</summary>
    public const int Version = 3;

    /// <summary>Default WebSocket port passed to the service via <c>--port</c>.</summary>
    public const int DefaultPort = 8765;
}
