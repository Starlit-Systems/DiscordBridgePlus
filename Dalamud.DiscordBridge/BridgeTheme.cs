using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace Dalamud.DiscordBridge;

internal static class BridgeTheme
{
    public static readonly Vector4 Backdrop = new(.065f, .067f, .105f, 1);
    public static readonly Vector4 Panel = new(.088f, .091f, .143f, 1);
    public static readonly Vector4 Frame = new(.145f, .146f, .225f, 1);
    public static readonly Vector4 Border = new(.255f, .23f, .36f, 1);
    public static readonly Vector4 Lavender = new(.75f, .66f, 1f, 1);
    public static readonly Vector4 Blue = new(.43f, .63f, 1f, 1);
    public static readonly Vector4 Pink = new(.97f, .49f, .79f, 1);
    public static readonly Vector4 Mint = new(.51f, .87f, .75f, 1);

    private static readonly (ImGuiCol Slot, Vector4 Color)[] Colors =
    [
        (ImGuiCol.WindowBg, Backdrop), (ImGuiCol.ChildBg, Panel), (ImGuiCol.PopupBg, Panel),
        (ImGuiCol.TitleBg, Backdrop), (ImGuiCol.TitleBgActive, Panel), (ImGuiCol.TitleBgCollapsed, Backdrop),
        (ImGuiCol.Border, Border), (ImGuiCol.Separator, Border),
        (ImGuiCol.Text, new(.93f, .92f, .98f, 1)), (ImGuiCol.TextDisabled, new(.66f, .66f, .77f, 1)),
        (ImGuiCol.FrameBg, Frame), (ImGuiCol.FrameBgHovered, new(.21f, .19f, .32f, 1)),
        (ImGuiCol.FrameBgActive, new(.26f, .22f, .39f, 1)),
        (ImGuiCol.Button, Frame), (ImGuiCol.ButtonHovered, new(.28f, .23f, .43f, 1)),
        (ImGuiCol.ButtonActive, new(.35f, .28f, .53f, 1)),
        (ImGuiCol.Header, new(.21f, .19f, .33f, 1)), (ImGuiCol.HeaderHovered, new(.28f, .25f, .42f, 1)),
        (ImGuiCol.HeaderActive, new(.32f, .27f, .50f, 1)), (ImGuiCol.CheckMark, Lavender),
        (ImGuiCol.SliderGrab, Lavender), (ImGuiCol.SliderGrabActive, Pink),
        (ImGuiCol.DragDropTarget, Pink), (ImGuiCol.NavHighlight, Blue),
        (ImGuiCol.ScrollbarBg, Panel), (ImGuiCol.ScrollbarGrab, Border),
        (ImGuiCol.ScrollbarGrabHovered, new(.34f, .30f, .47f, 1)),
        (ImGuiCol.ScrollbarGrabActive, new(.41f, .35f, .56f, 1)),
    ];

    public static float S(float size) => size * ImGuiHelpers.GlobalScale;
    public static Vector2 S(float x, float y) => new(S(x), S(y));
    public static uint U32(Vector4 value) => ImGui.GetColorU32(value);

    public static void Push()
    {
        foreach (var (slot, color) in Colors)
            ImGui.PushStyleColor(slot, color);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, S(12, 12));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, S(8, 8));
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, S(8, 5));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, S(10));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, S(6));
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, S(8));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, S(8));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, S(8));
    }

    public static void Pop()
    {
        ImGui.PopStyleVar(8);
        ImGui.PopStyleColor(Colors.Length);
    }

    public static void GradientLine()
    {
        var from = ImGui.GetCursorScreenPos();
        var to = from + new Vector2(ImGui.GetContentRegionAvail().X, S(2));
        var middle = (from.X + to.X) / 2f;
        var list = ImGui.GetWindowDrawList();
        list.AddRectFilledMultiColor(from, new Vector2(middle, to.Y), U32(Blue), U32(Lavender), U32(Lavender), U32(Blue));
        list.AddRectFilledMultiColor(new Vector2(middle, from.Y), to, U32(Lavender), U32(Pink), U32(Pink), U32(Lavender));
        ImGui.Dummy(new Vector2(0, S(2)));
    }

    public static void Section(string title, string hint)
    {
        ImGui.TextColored(Lavender, title);
        if (string.IsNullOrEmpty(hint))
            return;

        ImGui.PushTextWrapPos(0);
        ImGui.TextDisabled(hint);
        ImGui.PopTextWrapPos();
        ImGui.Spacing();
    }
}
