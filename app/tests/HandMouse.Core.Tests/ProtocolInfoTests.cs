using HandMouse.Core.Protocol;

namespace HandMouse.Core.Tests;

public class ProtocolInfoTests
{
    [Fact]
    public void Version_matches_protocol_document()
    {
        Assert.Equal(2, ProtocolInfo.Version);
    }

    [Fact]
    public void Default_port_is_8765()
    {
        Assert.Equal(8765, ProtocolInfo.DefaultPort);
    }
}
