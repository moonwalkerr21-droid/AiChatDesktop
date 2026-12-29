using System.Runtime.CompilerServices;
using System.Text;

namespace AiChatDesktop.Services.Context;

internal sealed class TextInfoCache
{
    private static readonly ConditionalWeakTable<string, TextInfoCache> Cache = new();
    private readonly Lazy<string> _excerpt;
    private readonly Lazy<int> _tokens;

    private TextInfoCache(string text)
    {
        _tokens = new Lazy<int>(() => (Encoding.UTF8.GetByteCount(text) + 2) / 3);
        _excerpt = new Lazy<string>(() => Extract(text));
    }

    private static TextInfoCache Get(string value) =>
        Cache.GetValue(value, static s => new TextInfoCache(s));

    public static int Estimate(string? text) => string.IsNullOrEmpty(text) ? 0 : Get(text)._tokens.Value;

    public static string Excerpt(string text) => Get(text)._excerpt.Value;

    private static string Extract(string text)
    {
        var clean = text.Trim();
        if (clean.Length > 240)
        {
            var end = char.IsHighSurrogate(clean[149]) ? 149 : 150;
            var start = clean.Length - 80;
            if (char.IsLowSurrogate(clean[start]))
            {
                start++;
            }

            clean = clean[..end] + " … " + clean[start..];
        }

        return clean.ReplaceLineEndings(" ");
    }
}
