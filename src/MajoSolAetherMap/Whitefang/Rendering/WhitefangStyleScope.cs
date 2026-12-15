using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace MajoSolAetherMap.Whitefang.Rendering;

public sealed class WhitefangStyleScope : IDisposable
{
    private const int ColorCount = 11;
    private const int StyleCount = 4;

    public WhitefangStyleScope(WhitefangPalette palette, float windowOpacity)
    {
        ImGui.PushStyleColor(ImGuiCol.WindowBg, new Vector4(palette.Window.X, palette.Window.Y, palette.Window.Z, windowOpacity));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, palette.Panel);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, palette.Panel);
        ImGui.PushStyleColor(ImGuiCol.Text, palette.Text);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, palette.Muted);
        ImGui.PushStyleColor(ImGuiCol.Border, palette.Border);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, palette.Canvas);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, new Vector4(palette.Accent.X, palette.Accent.Y, palette.Accent.Z, 0.20f));
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(palette.Accent.X, palette.Accent.Y, palette.Accent.Z, 0.18f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(palette.Accent.X, palette.Accent.Y, palette.Accent.Z, 0.32f));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(palette.Accent.X, palette.Accent.Y, palette.Accent.Z, 0.45f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 8f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 18f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12f, 10f));
    }

    public void Dispose()
    {
        ImGui.PopStyleVar(StyleCount);
        ImGui.PopStyleColor(ColorCount);
    }
}
