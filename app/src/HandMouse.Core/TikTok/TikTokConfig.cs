using System.Text.Json;
using System.Text.Json.Serialization;

namespace HandMouse.Core.TikTok;

/// <summary>
/// TikTok page address and element selectors (REQ §4.3, ADR 0026). Kept in <c>tiktok.json</c> so
/// they can be updated without rebuilding when TikTok changes its markup. Each list is tried in
/// order; the first selector that matches wins.
/// </summary>
public sealed record TikTokConfig
{
    public string Url { get; init; } = "https://www.tiktok.com/foryou";

    /// <summary>"Next video" button.</summary>
    public IReadOnlyList<string> Next { get; init; } = ["[data-e2e='feed-navigation-next']", "button[aria-label*='next' i]"];

    /// <summary>"Previous video" button.</summary>
    public IReadOnlyList<string> Previous { get; init; } = ["[data-e2e='feed-navigation-prev']", "button[aria-label*='prev' i]"];

    /// <summary>Like button inside the current feed item.</summary>
    public IReadOnlyList<string> Like { get; init; } = ["[data-e2e='like-icon']", "button[aria-label*='like' i]"];

    /// <summary>A feed item (one video with its buttons); used to find the current one and to scroll.</summary>
    public IReadOnlyList<string> FeedItem { get; init; } = ["[data-e2e='recommend-list-item-container']", "article"];

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>
    /// The first readable file of <paramref name="paths"/> (user override first, then the copy next
    /// to the app); built-in defaults if none can be read. Missing fields keep their defaults.
    /// </summary>
    public static TikTokConfig Load(params string[] paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (File.Exists(path) && JsonSerializer.Deserialize<TikTokConfig>(File.ReadAllText(path), Options) is { } config)
                    return config;
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
            {
                // a broken override must not break TikTok: try the next file
            }
        }

        return new TikTokConfig();
    }

    public string ToJson() => JsonSerializer.Serialize(this, Options);
}

public enum TikTokAction
{
    Next,
    Previous,
    TogglePause,
    Like,
}

/// <summary>JavaScript run in the TikTok page for each gesture action (REQ §4.2).</summary>
public static class TikTokScripts
{
    /// <summary>
    /// A self-contained script; returns a short result string ("ok:...", "none") for logging.
    /// Selectors are embedded as JSON, so quotes in them cannot break the script.
    /// </summary>
    public static string For(TikTokAction action, TikTokConfig config)
    {
        var items = JsonSerializer.Serialize(config.FeedItem);
        var body = action switch
        {
            TikTokAction.Next => $"return click({JsonSerializer.Serialize(config.Next)}, document) || scrollBy(+1);",
            TikTokAction.Previous => $"return click({JsonSerializer.Serialize(config.Previous)}, document) || scrollBy(-1);",
            TikTokAction.Like => $"const it = current(); return it ? (click({JsonSerializer.Serialize(config.Like)}, it) || 'none') : 'none';",
            _ => "const v = currentVideo(); if (!v) return 'none'; if (v.paused) { v.play(); return 'ok:play'; } v.pause(); return 'ok:pause';",
        };
        return $$"""
            (() => {
              const itemSel = {{items}};
              const visible = el => { const r = el.getBoundingClientRect(); return Math.max(0, Math.min(r.bottom, innerHeight) - Math.max(r.top, 0)); };
              const all = () => { for (const s of itemSel) { const l = [...document.querySelectorAll(s)]; if (l.length) return l; } return []; };
              const current = () => all().sort((a, b) => visible(b) - visible(a))[0] || null;
              const currentVideo = () => { const it = current(); const v = it && it.querySelector('video'); return v || [...document.querySelectorAll('video')].sort((a, b) => visible(b) - visible(a))[0] || null; };
              const click = (sels, root) => { for (const s of sels) { const el = root.querySelector(s); if (el) { (el.closest('button') || el).click(); return 'ok:' + s; } } return null; };
              const scrollBy = d => { const l = all(); const i = l.indexOf(current()); const t = l[i + d]; if (!t) return 'none'; t.scrollIntoView({ behavior: 'smooth', block: 'start' }); return 'ok:scroll'; };
              {{body}}
            })()
            """;
    }
}
