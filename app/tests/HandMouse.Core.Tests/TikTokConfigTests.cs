using HandMouse.Core.TikTok;

namespace HandMouse.Core.Tests;

public sealed class TikTokConfigTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("hm-tiktok-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Defaults_without_files()
    {
        var c = TikTokConfig.Load(Path.Combine(_dir, "missing.json"));
        Assert.Equal("https://www.tiktok.com/foryou", c.Url);
        Assert.Contains("[data-e2e='feed-navigation-next']", c.Next);
    }

    [Fact]
    public void First_readable_file_wins_and_missing_fields_keep_defaults()
    {
        var user = Path.Combine(_dir, "user.json");
        var app = Path.Combine(_dir, "app.json");
        File.WriteAllText(user, """{ "like": ["#my-like"] }""");
        File.WriteAllText(app, """{ "url": "https://example.test/" }""");
        var c = TikTokConfig.Load(user, app);
        Assert.Equal(["#my-like"], c.Like);
        Assert.Equal("https://www.tiktok.com/foryou", c.Url); // from defaults, not from app.json
    }

    [Fact]
    public void Broken_file_falls_through_to_the_next()
    {
        var user = Path.Combine(_dir, "user.json");
        var app = Path.Combine(_dir, "app.json");
        File.WriteAllText(user, "{ broken");
        File.WriteAllText(app, """{ "url": "https://example.test/", /* comment */ }""");
        Assert.Equal("https://example.test/", TikTokConfig.Load(user, app).Url);
    }

    [Fact]
    public void Json_roundtrip()
    {
        var path = Path.Combine(_dir, "tiktok.json");
        File.WriteAllText(path, new TikTokConfig().ToJson());
        Assert.Equal(new TikTokConfig().Next, TikTokConfig.Load(path).Next);
    }

    [Theory]
    [InlineData(TikTokAction.Next, "feed-navigation-next")]
    [InlineData(TikTokAction.Previous, "feed-navigation-prev")]
    [InlineData(TikTokAction.Like, "like-icon")]
    [InlineData(TikTokAction.TogglePause, "v.pause()")]
    public void Scripts_use_the_configured_selectors(TikTokAction action, string expected)
    {
        var script = TikTokScripts.For(action, new TikTokConfig());
        Assert.Contains(expected, script);
        Assert.StartsWith("(() => {", script.Trim());
    }

    [Theory]
    [InlineData(true, "window.__handMouseSound = true;")]
    [InlineData(false, "window.__handMouseSound = false;")]
    public void Sound_script_sets_the_flag_and_installs_the_timer_once(bool on, string flag)
    {
        var script = TikTokScripts.Sound(on);
        Assert.Contains(flag, script);
        Assert.Contains("if (!window.__handMouseSoundTimer)", script);
        Assert.StartsWith("(() => {", script.Trim());
    }

    [Fact]
    public void Closing_silences_all_videos_and_opening_resumes_the_one_in_view()
    {
        var silence = TikTokScripts.Silence();
        Assert.Contains("v.pause(); v.muted = true;", silence);
        Assert.Contains("window.__handMouseSound = false;", silence);
        var resume = TikTokScripts.Resume(new TikTokConfig());
        Assert.Contains("v.play(); return 'ok:play';", resume);
        Assert.DoesNotContain("v.pause()", resume);
    }

    [Fact]
    public void Quotes_in_selectors_cannot_break_the_script()
    {
        var script = TikTokScripts.For(TikTokAction.Like, new TikTokConfig { Like = ["a[title=\"x'); alert(1); ('\"]"] });
        Assert.Contains("\"a[title=\\u0022x\\u0027); alert(1); (\\u0027\\u0022]\"", script);
    }
}
