using System.Text.Json.Nodes;
using HandMouse.Core.Protocol;

namespace HandMouse.Core.Tests;

/// <summary>Contract tests on the shared examples in docs/protocol-examples (ADR 0005).</summary>
public class ProtocolContractTests
{
    private static string Example(string name) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "protocol-examples", name + ".json"));

    [Fact]
    public void Hello()
    {
        var m = Assert.IsType<HelloMessage>(ProtocolSerializer.Parse(Example("hello")));
        Assert.Equal(ProtocolInfo.Version, m.ProtocolVersion);
        Assert.Equal("0.1.0", m.ServiceVersion);
    }

    [Fact]
    public void Gesture()
    {
        var m = Assert.IsType<GestureMessage>(ProtocolSerializer.Parse(Example("gesture")));
        Assert.Equal((GestureNames.ThumbsUp, "right", 0.92, 0.51, 0.42), (m.Gesture, m.Hand, m.Confidence, m.X, m.Y));
        Assert.Null(m.Value);
    }

    [Fact]
    public void Zoom()
    {
        var m = Assert.IsType<ZoomMessage>(ProtocolSerializer.Parse(Example("zoom")));
        Assert.Equal((ZoomPhase.Update, 1.35, 0.52, 0.44), (m.Phase, m.Scale, m.X, m.Y));
    }

    [Fact]
    public void Cursor()
    {
        var m = Assert.IsType<CursorMessage>(ProtocolSerializer.Parse(Example("cursor")));
        Assert.Equal((0.63, 0.28, "right"), (m.X, m.Y, m.Hand));
    }

    [Fact]
    public void Status()
    {
        var m = Assert.IsType<StatusMessage>(ProtocolSerializer.Parse(Example("status")));
        Assert.Equal(CameraState.Unavailable, m.Camera);
        Assert.False(m.HandPresent);
        Assert.Equal("camera_busy", m.Error?.Code);
    }

    [Fact]
    public void Cameras()
    {
        var m = Assert.IsType<CamerasMessage>(ProtocolSerializer.Parse(Example("cameras")));
        Assert.Equal([new CameraInfo(0, "Integrated Camera"), new CameraInfo(1, "USB Webcam")], m.Cameras);
    }

    [Fact]
    public void Config_matches_example()
    {
        var expected = JsonNode.Parse(Example("config"))!.AsObject();
        var actual = JsonNode.Parse(ProtocolSerializer.Config(ServiceConfig.Default, expected["timestamp"]!.GetValue<long>()))!;
        Assert.True(JsonNode.DeepEquals(expected, actual), actual.ToJsonString());
    }

    [Fact]
    public void Control_and_list_cameras_match_examples()
    {
        var control = JsonNode.Parse(Example("control"))!;
        Assert.True(JsonNode.DeepEquals(control, JsonNode.Parse(ProtocolSerializer.Control(false, control["timestamp"]!.GetValue<long>()))));
        var list = JsonNode.Parse(Example("list_cameras"))!;
        Assert.True(JsonNode.DeepEquals(list, JsonNode.Parse(ProtocolSerializer.ListCameras(list["timestamp"]!.GetValue<long>()))));
    }

    [Fact]
    public void Unknown_type_is_tolerated()
    {
        Assert.IsType<UnknownMessage>(ProtocolSerializer.Parse("""{"type":"future","timestamp":1}"""));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"type":"gesture","timestamp":1}""")]
    [InlineData("""{"type":"status","timestamp":1,"camera":"broken","hand_present":true,"low_light":false,"error":null}""")]
    public void Malformed_messages_throw(string json)
    {
        Assert.Throws<ProtocolException>(() => ProtocolSerializer.Parse(json));
    }
}
