using System.Text;
using System.Text.RegularExpressions;

namespace DiscordBridgePlus.Core;

public readonly record struct SanitizeResult(bool Ok, string Text, string? Error)
{
    public static SanitizeResult Success(string text) => new(true, text, null);
    public static SanitizeResult Failure(string error) => new(false, string.Empty, error);
}

public static partial class MessageSanitizer
{
    public static SanitizeResult Sanitize(string? content)
    {
        if (string.IsNullOrEmpty(content))
            return SanitizeResult.Failure(OutgoingReasons.Empty);

        var lines = LineBreaks().Split(content);
        for (var i = 1; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.StartsWith('/') || trimmed.StartsWith('!'))
                return SanitizeResult.Failure(OutgoingReasons.Injection);
        }

        var text = LineBreaks().Replace(content, " ");
        text = MentionsAndEmoji().Replace(text, match =>
        {
            if (match.Groups["emoji"].Success)
                return ":" + match.Groups["emoji"].Value + ":";
            if (match.Groups["user"].Success)
                return "@user";
            if (match.Groups["role"].Success)
                return "@role";
            if (match.Groups["channel"].Success)
                return "#channel";
            return match.Value;
        });
        text = MarkdownLink().Replace(text, "$1");
        text = text.Replace("```", " ", StringComparison.Ordinal);
        text = Bold().Replace(text, "$1");
        text = Strike().Replace(text, "$1");
        text = Spoiler().Replace(text, "$1");
        text = InlineCode().Replace(text, "$1");

        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            if (ch is '\u200B' or '\u200C' or '\u200D' or '\uFEFF' or '\u2060' or '\u180E')
                continue;
            if (char.IsControl(ch))
                continue;
            builder.Append(ch);
        }

        text = Whitespace().Replace(builder.ToString(), " ").Trim();
        if (text.Length == 0)
            return SanitizeResult.Failure(OutgoingReasons.Empty);

        return SanitizeResult.Success(text);
    }

    public static string NormalizeForEcho(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        return Whitespace().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"\r\n|\n|\r|\u2028|\u2029")]
    private static partial Regex LineBreaks();

    [GeneratedRegex(@"<a?:(?<emoji>[A-Za-z0-9_]+):\d+>|<@!?(?<user>\d+)>|<@&(?<role>\d+)>|<#(?<channel>\d+)>")]
    private static partial Regex MentionsAndEmoji();

    [GeneratedRegex(@"\[([^\]]+)\]\((https?://[^\s)]+)\)")]
    private static partial Regex MarkdownLink();

    [GeneratedRegex(@"\*\*([^*]+)\*\*")]
    private static partial Regex Bold();

    [GeneratedRegex(@"~~([^~]+)~~")]
    private static partial Regex Strike();

    [GeneratedRegex(@"\|\|([^|]+)\|\|")]
    private static partial Regex Spoiler();

    [GeneratedRegex(@"`([^`]+)`")]
    private static partial Regex InlineCode();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
