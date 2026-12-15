using System;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using DiscordBridgePlus.Core;

namespace Dalamud.DiscordBridge.Outgoing;

internal sealed class FrameworkGameChatSender : IChatSubmitter
{
    public unsafe void Submit(string chatLine)
    {
        if (string.IsNullOrWhiteSpace(chatLine) || chatLine.Length > OutgoingDestinationCatalog.MaxChatBoxCharacters)
            throw new InvalidOperationException("Refusing to submit a chat line that failed validation.");

        var uiModule = UIModule.Instance();
        if (uiModule == null)
            throw new InvalidOperationException("The game UI is not available.");

        // ProcessChatBoxEntry is the game's own chat-box entry point. The line is always
        // one allowlisted channel command plus sanitized text, and it is only called on
        // the framework thread. saveToHistory is false so this does not become a client macro.
        using var encoded = new Utf8String(chatLine);
        uiModule->ProcessChatBoxEntry(&encoded, IntPtr.Zero, false);
    }
}

internal static class GameReadinessProbe
{
    public static GameReadiness Capture()
    {
        try
        {
            if (!Service.State.IsLoggedIn || !Service.PlayerState.IsLoaded)
                return GameReadiness.Offline;

            var name = Service.PlayerState.CharacterName ?? string.Empty;
            var world = string.Empty;
            try
            {
                world = Service.PlayerState.HomeWorld.Value.Name.ToString() ?? string.Empty;
            }
            catch (Exception)
            {
                world = string.Empty;
            }

            return new GameReadiness
            {
                LoggedIn = true,
                CharacterName = name,
                HomeWorld = world,
                ContentId = Service.PlayerState.ContentId,
                InParty = Service.PartyList.Length > 0,
                InAlliance = Service.PartyList.Length > 0 && Service.PartyList.IsAlliance,
                InFreeCompany = ReadFreeCompany(),
                CrossWorldLinkshells = ReadCrossWorldLinkshells(),
                Linkshells = ReadLinkshells(),
            };
        }
        catch (Exception ex)
        {
            Service.Logger.Warning(ex, "Could not read game readiness for outgoing chat.");
            return GameReadiness.Offline;
        }
    }

    private static unsafe bool? ReadFreeCompany()
    {
        try
        {
            var proxy = InfoProxyFreeCompany.Instance();
            if (proxy != null)
            {
                if (proxy->Id != 0)
                    return true;

                if (!string.IsNullOrWhiteSpace(proxy->NameString))
                    return true;
            }
        }
        catch (Exception)
        {
            return null;
        }

        // The nameplate tag is optional. An empty tag does not mean the character left the company.
        if (Service.ObjectTable.LocalPlayer is ICharacter character
            && !string.IsNullOrWhiteSpace(character.CompanyTag.TextValue))
            return true;

        return null;
    }

    private static unsafe bool?[] ReadCrossWorldLinkshells()
    {
        try
        {
            var proxy = InfoProxyCrossWorldLinkshell.Instance();
            if (proxy == null)
                return UnknownSlots();

            var occupied = new bool[8];
            for (var i = 0; i < occupied.Length; i++)
            {
                var name = proxy->GetCrossworldLinkshellName((uint)i);
                occupied[i] = name != null && name->Length > 0;
            }

            return KnownOrUnknown(occupied);
        }
        catch (Exception)
        {
            return UnknownSlots();
        }
    }

    private static unsafe bool?[] ReadLinkshells()
    {
        try
        {
            var proxy = InfoProxyLinkshell.Instance();
            if (proxy == null)
                return UnknownSlots();

            var occupied = new bool[8];
            for (var i = 0; i < occupied.Length; i++)
            {
                var info = proxy->GetLinkshellInfo((uint)i);
                occupied[i] = info != null && info->Id != 0;
            }

            return KnownOrUnknown(occupied);
        }
        catch (Exception)
        {
            return UnknownSlots();
        }
    }

    /// <summary>
    /// An info proxy that has not been populated looks the same as a character with no
    /// linkshells. Treat "all empty" as unknown so a cold proxy cannot block a real channel.
    /// When at least one slot is occupied, the empty slots are treated as unused.
    /// </summary>
    private static bool?[] KnownOrUnknown(bool[] occupied)
    {
        var any = false;
        foreach (var slot in occupied)
            any |= slot;
        if (!any)
            return UnknownSlots();

        var result = new bool?[occupied.Length];
        for (var i = 0; i < occupied.Length; i++)
            result[i] = occupied[i];
        return result;
    }

    private static bool?[] UnknownSlots() => new bool?[8];
}
