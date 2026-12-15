using System.Text.RegularExpressions;

namespace DiscordBridgePlus.Core;

/// <summary>
/// A tell recipient in the form the game accepts: Forename Surname@World.
/// </summary>
public sealed partial class TellAddress
{
    public required string Forename { get; init; }
    public required string Surname { get; init; }
    public required string World { get; init; }

    public string Target => Forename + " " + Surname + "@" + World;

    public string ToCommand(string message) => "/tell " + Target + " " + message;

    public static bool TryParseMessage(string? text, out TellAddress address, out string body)
    {
        address = null!;
        body = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var match = MessagePattern().Match(text.Trim());
        if (!match.Success)
            return false;

        address = From(match);
        body = match.Groups["body"].Success ? match.Groups["body"].Value.Trim() : string.Empty;
        return body.Length > 0;
    }

    public static bool TryParseIdentity(string? text, out TellAddress address)
    {
        address = null!;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var match = IdentityPattern().Match(text.Trim());
        if (!match.Success)
            return false;

        address = From(match);
        return true;
    }

    public static bool TryFindIdentity(string? text, out TellAddress address)
    {
        address = null!;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var match = IdentitySearchPattern().Match(text);
        if (!match.Success)
            return false;

        address = From(match);
        return true;
    }

    public static bool LooksLikeTellRelay(string? text)
    {
        return !string.IsNullOrEmpty(text) && TellLabelPattern().IsMatch(text);
    }

    public static string WithRecipient(string slug, string? recipient)
    {
        if (string.IsNullOrWhiteSpace(slug))
            slug = "tell";
        if (string.IsNullOrWhiteSpace(recipient))
            return slug.Trim();
        return slug.Trim() + " " + recipient.Trim();
    }

    public static bool TryReadLabeledRecipient(string? text, out TellAddress address)
    {
        address = null!;
        if (string.IsNullOrEmpty(text))
            return false;

        var match = LabeledRecipientPattern().Match(text);
        if (!match.Success)
            return false;

        address = From(match);
        return true;
    }

    private static TellAddress From(Match match) => new()
    {
        Forename = match.Groups["first"].Value,
        Surname = match.Groups["last"].Value,
        World = match.Groups["world"].Value,
    };

    [GeneratedRegex(@"^(?<first>[A-Za-z]{2,15}) (?<last>[A-Za-z]{2,15})[@＠](?<world>[A-Za-z]{2,32})(?:\s+(?<body>.+))?$", RegexOptions.CultureInvariant)]
    private static partial Regex MessagePattern();

    [GeneratedRegex(@"^(?<first>[A-Za-z]{2,15}) (?<last>[A-Za-z]{2,15})[@＠](?<world>[A-Za-z]{2,32})$", RegexOptions.CultureInvariant)]
    private static partial Regex IdentityPattern();

    [GeneratedRegex(@"(?<![A-Za-z])(?<first>[A-Za-z]{2,15}) (?<last>[A-Za-z]{2,15})[@＠](?<world>[A-Za-z]{2,32})(?![A-Za-z])", RegexOptions.CultureInvariant)]
    private static partial Regex IdentitySearchPattern();

    [GeneratedRegex(@"\[\s*tell(?:\s+[^\]]+)?\s*\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TellLabelPattern();

    [GeneratedRegex(@"\[\s*tell\s+(?<first>[A-Za-z]{2,15}) (?<last>[A-Za-z]{2,15})[@＠](?<world>[A-Za-z]{2,32})\s*\]", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LabeledRecipientPattern();
}
