using System.Buffers;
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
                return " ";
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
        for (var i = 0; i < text.Length;)
        {
            if (TryConsumeEmoji(text, i, out var emoticon, out var consumed))
            {
                builder.Append(emoticon);
                i += consumed;
                continue;
            }

            var ch = text[i];
            if (ch is '\u200B' or '\u200C' or '\u200D' or '\uFEFF' or '\u2060' or '\u180E' or '\uFE0E' or '\uFE0F')
            {
                i++;
                continue;
            }

            if (char.IsControl(ch))
            {
                i++;
                continue;
            }

            builder.Append(ch);
            i++;
        }

        text = Whitespace().Replace(builder.ToString(), " ").Trim();
        if (text.Length == 0)
            return SanitizeResult.Failure(OutgoingReasons.Empty);

        return SanitizeResult.Success(text);
    }

    private static bool TryConsumeEmoji(string text, int index, out string emoticon, out int consumed)
    {
        emoticon = string.Empty;
        consumed = 0;
        if (TryConsumeKeycap(text, index, out consumed))
            return true;

        if (Rune.DecodeFromUtf16(text.AsSpan(index), out var rune, out var charCount) != OperationStatus.Done)
            return false;
        if (IsAcceptedGameSymbol(rune.Value))
            return false;
        if (!IsEmojiBase(rune.Value) && !IsRewrittenSymbol(rune.Value) && !IsLegacySymbolBlock(rune.Value))
            return false;

        var end = ConsumeEmojiTail(text, index + charCount, allowZwj: true);
        emoticon = end > index + charCount && HasZwj(text, index + charCount, end)
            ? string.Empty
            : EmoticonFor(rune.Value);
        consumed = end - index;
        return true;
    }

    private static bool TryConsumeKeycap(string text, int index, out int consumed)
    {
        consumed = 0;
        var ch = text[index];
        if (ch is not (>= '0' and <= '9' or '#' or '*'))
            return false;

        var cursor = index + 1;
        if (cursor < text.Length && text[cursor] == '\uFE0F')
            cursor++;
        if (cursor >= text.Length || text[cursor] != '\u20E3')
            return false;

        consumed = cursor + 1 - index;
        return true;
    }

    private static int ConsumeEmojiTail(string text, int index, bool allowZwj)
    {
        while (index < text.Length)
        {
            if (Rune.DecodeFromUtf16(text.AsSpan(index), out var rune, out var charCount) != OperationStatus.Done)
                break;

            var value = rune.Value;
            if (value is 0xFE0F or 0xFE0E || value is >= 0x1F3FB and <= 0x1F3FF)
            {
                index += charCount;
                continue;
            }

            if (allowZwj && value == 0x200D)
            {
                var next = index + charCount;
                if (Rune.DecodeFromUtf16(text.AsSpan(next), out var joined, out var joinedCount) != OperationStatus.Done
                    || !IsEmojiBase(joined.Value))
                    break;

                index = ConsumeEmojiTail(text, next + joinedCount, allowZwj: true);
                continue;
            }

            break;
        }

        return index;
    }

    private static bool HasZwj(string text, int start, int end)
    {
        for (var i = start; i < end; i++)
        {
            if (text[i] == '\u200D')
                return true;
        }

        return false;
    }

    private static string EmoticonFor(int value) => value switch
    {
        0x1F642 or 0x1F60A or 0x263A => ":)",
        0x1F600 or 0x1F603 or 0x1F604 or 0x1F601 or 0x1F606 => ":D",
        0x1F641 or 0x1F61E or 0x1F61F or 0x2639 => ":(",
        0x1F622 or 0x1F62D => ":'(",
        0x1F609 => ";)",
        0x1F61B or 0x1F61D => ":P",
        0x1F61C => ";P",
        0x1F62E or 0x1F62F => ":o",
        0x1F610 or 0x1F611 => ":|",
        0x1F615 or 0x1F612 => ":/",
        0x1F617 or 0x1F618 => ":*",
        0x2764 or 0x1F60D => "\u2665",
        0x1F494 => "</3",
        0x1F60E => "B)",
        0x1F602 or 0x1F605 or 0x1F923 => ":')",
        _ => string.Empty,
    };

    private static bool IsEmojiBase(int value) => value is
        >= 0x1F300 and <= 0x1F5FF
        or >= 0x1F600 and <= 0x1F64F
        or >= 0x1F680 and <= 0x1F6FF
        or >= 0x1F900 and <= 0x1F9FF
        or >= 0x1FA70 and <= 0x1FAFF
        or >= 0x1F1E6 and <= 0x1F1FF;

    // Symbols from the in-game set posted at
    // https://na.finalfantasyxiv.com/lodestone/character/12444232/blog/5384056/
    // Only the ones in the miscellaneous-symbol and dingbat blocks are listed here.
    // The rest of that post already passes through. The Alt+3 heart is U+2665.
    private static bool IsAcceptedGameSymbol(int value) => value is
        0x2600 or 0x2601 or 0x2602 or 0x2603 or 0x2605 or 0x2606
        or 0x2640 or 0x2642
        or 0x2660 or 0x2661 or 0x2662 or 0x2663 or 0x2664 or 0x2665 or 0x2666 or 0x2667
        or 0x266A or 0x266D or 0x266F
        or 0x2713;

    private static bool IsRewrittenSymbol(int value) => value is 0x263A or 0x2639 or 0x2764;

    private static bool IsLegacySymbolBlock(int value) => value is
        >= 0x2600 and <= 0x26FF
        or >= 0x2700 and <= 0x27BF;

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
