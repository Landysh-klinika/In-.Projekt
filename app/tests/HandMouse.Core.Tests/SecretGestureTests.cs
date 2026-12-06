using HandMouse.Core.Protocol;
using HandMouse.Core.Settings;

namespace HandMouse.Core.Tests;

/// <summary>The secret two-hand "T" that opens TikTok is always enabled (ADR 0030).</summary>
public class SecretGestureTests
{
    [Fact]
    public void T_pose_is_sent_even_when_not_in_the_saved_list()
    {
        var settings = new AppSettings { EnabledGestures = [GestureNames.ThumbsUp] };
        Assert.Equal([GestureNames.ThumbsUp, GestureNames.TPose], settings.ToServiceConfig().EnabledGestures);
    }

    [Fact]
    public void T_pose_is_not_duplicated()
    {
        var settings = new AppSettings { EnabledGestures = [GestureNames.Heart, GestureNames.TPose] };
        Assert.Equal([GestureNames.Heart, GestureNames.TPose], settings.ToServiceConfig().EnabledGestures);
    }

    [Fact]
    public void T_pose_is_not_a_settings_toggle()
    {
        Assert.DoesNotContain(GestureNames.TPose, GestureNames.Mandatory);
    }
}
