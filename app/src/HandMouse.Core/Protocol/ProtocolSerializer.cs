using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HandMouse.Core.Protocol;

/// <summary>JSON (de)serialization of protocol messages (docs/protocol.md).</summary>
public static class ProtocolSerializer
{
    public static ServiceMessage Parse(string json)
    {
        JsonElement root;
        try
        {
            using var doc = JsonDocument.Parse(json);
            root = doc.RootElement.Clone();
        }
        catch (JsonException e)
        {
            throw new ProtocolException($"invalid JSON: {e.Message}", e);
        }

        if (root.ValueKind != JsonValueKind.Object)
            throw new ProtocolException("message must be a JSON object");

        try
        {
            var type = root.GetProperty("type").GetString() ?? "";
            var ts = root.TryGetProperty("timestamp", out var t) ? t.GetInt64() : 0;
            return type switch
            {
                "hello" => new HelloMessage(
                    ts,
                    root.GetProperty("protocol_version").GetInt32(),
                    root.GetProperty("service_version").GetString() ?? ""),
                "gesture" => new GestureMessage(
                    ts,
                    Str(root, "gesture"),
                    Str(root, "hand"),
                    root.GetProperty("confidence").GetDouble(),
                    root.GetProperty("position").GetProperty("x").GetDouble(),
                    root.GetProperty("position").GetProperty("y").GetDouble(),
                    root.TryGetProperty("value", out var v) ? v.GetInt32() : null),
                "zoom" => new ZoomMessage(
                    ts,
                    ParseEnum<ZoomPhase>(Str(root, "phase")),
                    root.GetProperty("scale").GetDouble(),
                    root.GetProperty("center").GetProperty("x").GetDouble(),
                    root.GetProperty("center").GetProperty("y").GetDouble()),
                "cursor" => new CursorMessage(
                    ts,
                    root.GetProperty("x").GetDouble(),
                    root.GetProperty("y").GetDouble(),
                    Str(root, "hand")),
                "status" => new StatusMessage(
                    ts,
                    ParseEnum<CameraState>(Str(root, "camera")),
                    root.GetProperty("hand_present").GetBoolean(),
                    root.GetProperty("low_light").GetBoolean(),
                    ParseError(root.GetProperty("error"))),
                "cameras" => new CamerasMessage(
                    ts,
                    root.GetProperty("cameras").EnumerateArray()
                        .Select(c => new CameraInfo(c.GetProperty("index").GetInt32(), Str(c, "name")))
                        .ToList()),
                _ => new UnknownMessage(ts, type),
            };
        }
        catch (Exception e) when (e is KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new ProtocolException($"malformed message: {e.Message}", e);
        }
    }

    public static string Config(ServiceConfig c, long timestamp) => Write(new JsonObject
    {
        ["type"] = "config",
        ["timestamp"] = timestamp,
        ["camera_index"] = c.CameraIndex,
        ["confidence_threshold"] = c.ConfidenceThreshold,
        ["hold_ms"] = c.HoldMs,
        ["cooldown_ms"] = c.CooldownMs,
        ["enabled_gestures"] = new JsonArray(c.EnabledGestures.Select(g => (JsonNode)g!).ToArray()),
        ["zoom_enabled"] = c.ZoomEnabled,
        ["cursor_stream"] = c.CursorStream,
        ["preview"] = c.Preview,
    });

    public static string Control(bool start, long timestamp) => Write(new JsonObject
    {
        ["type"] = "control",
        ["timestamp"] = timestamp,
        ["action"] = start ? "start" : "stop",
    });

    public static string ListCameras(long timestamp) => Write(new JsonObject
    {
        ["type"] = "list_cameras",
        ["timestamp"] = timestamp,
    });

    public static long NowMs() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static string Write(JsonObject o) => o.ToJsonString();

    private static string Str(JsonElement e, string name) =>
        e.GetProperty(name).GetString() ?? throw new FormatException($"{name} is null");

    private static T ParseEnum<T>(string value) where T : struct, Enum =>
        Enum.TryParse<T>(value, ignoreCase: true, out var result)
            ? result
            : throw new FormatException(string.Create(CultureInfo.InvariantCulture, $"unknown {typeof(T).Name}: {value}"));

    private static ServiceError? ParseError(JsonElement e) =>
        e.ValueKind == JsonValueKind.Null ? null : new ServiceError(Str(e, "code"), Str(e, "message"));
}
