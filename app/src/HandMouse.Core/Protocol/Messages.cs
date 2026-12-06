namespace HandMouse.Core.Protocol;

/// <summary>Gesture names of the protocol (docs/protocol.md).</summary>
public static class GestureNames
{
    public const string OpenPalm = "open_palm";
    public const string SwipeLeft = "swipe_left";
    public const string SwipeRight = "swipe_right";
    public const string SwipeUp = "swipe_up";
    public const string SwipeDown = "swipe_down";
    public const string ThumbsUp = "thumbs_up";
    public const string ThumbsDown = "thumbs_down";
    public const string Heart = "heart";
    public const string Cross = "cross";
    public const string FixikiClick = "fixiki_click";
    public const string MiddleFinger = "middle_finger";
    public const string Digit = "digit";

    /// <summary>Secret two-hand "T": opens TikTok (Q14, ADR 0030). Not in the help, not a settings
    /// toggle: the app always enables it.</summary>
    public const string TPose = "t_pose";

    public static readonly IReadOnlyList<string> Mandatory =
    [
        OpenPalm, SwipeLeft, SwipeRight, SwipeUp, SwipeDown, ThumbsUp, ThumbsDown, Heart,
    ];
}

public enum CameraState
{
    Off,
    On,
    Unavailable,
}

public enum ZoomPhase
{
    Start,
    Update,
    End,
}

// --- service -> app ----------------------------------------------------------------------------

public abstract record ServiceMessage(long Timestamp);

public sealed record HelloMessage(long Timestamp, int ProtocolVersion, string ServiceVersion)
    : ServiceMessage(Timestamp);

public sealed record GestureMessage(
    long Timestamp,
    string Gesture,
    string Hand,
    double Confidence,
    double X,
    double Y,
    int? Value = null) : ServiceMessage(Timestamp);

public sealed record ZoomMessage(long Timestamp, ZoomPhase Phase, double Scale, double X, double Y)
    : ServiceMessage(Timestamp);

public sealed record CursorMessage(long Timestamp, double X, double Y, string Hand)
    : ServiceMessage(Timestamp);

public sealed record ServiceError(string Code, string Message);

public sealed record StatusMessage(
    long Timestamp,
    CameraState Camera,
    bool HandPresent,
    bool LowLight,
    ServiceError? Error) : ServiceMessage(Timestamp);

public sealed record CameraInfo(int Index, string Name);

public sealed record CamerasMessage(long Timestamp, IReadOnlyList<CameraInfo> Cameras)
    : ServiceMessage(Timestamp);

/// <summary>A message type this app version does not know (newer service); ignored.</summary>
public sealed record UnknownMessage(long Timestamp, string Type) : ServiceMessage(Timestamp);

// --- app -> service ----------------------------------------------------------------------------

/// <summary>Recognition settings sent in the <c>config</c> message (ADR 0007).</summary>
public sealed record ServiceConfig(
    int CameraIndex,
    double ConfidenceThreshold,
    int HoldMs,
    int CooldownMs,
    IReadOnlyList<string> EnabledGestures,
    bool ZoomEnabled,
    bool CursorStream,
    bool Preview)
{
    public static ServiceConfig Default { get; } = new(
        CameraIndex: 0,
        ConfidenceThreshold: 0.7,
        HoldMs: 500,
        CooldownMs: 1000,
        EnabledGestures: [.. GestureNames.Mandatory, GestureNames.TPose],
        ZoomEnabled: true,
        CursorStream: false,
        Preview: false);
}

public sealed class ProtocolException(string message, Exception? inner = null)
    : Exception(message, inner);
