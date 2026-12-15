using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using MajoSolAetherMap.Whitefang.Engine;
using MajoSolAetherMap.Whitefang.Models;
using MajoSolAetherMap.Whitefang.Rendering;
using MajoSolAetherMap.Whitefang.Services;

namespace MajoSolAetherMap.Whitefang.Windows;

public sealed class WhitefangMapWindow : Window, IDisposable
{
    private readonly Configuration configuration;
    private readonly WhitefangPreferences preferences;
    private readonly Action savePreferences;
    private readonly PlayerLocationService playerLocationService;
    private readonly WhitefangWorldDataProvider worldDataProvider;
    private readonly WhitefangRuntimeGuard runtimeGuard;
    private readonly WhitefangVectorRenderer vectorRenderer = new();
    private MapViewport viewport = new();
    private readonly HashSet<string> visibleLayers = [];
    private IDisposable? styleScope;
    private WhitefangMapDataset dataset = WhitefangMapDataset.Empty(0, 0, string.Empty);
    private PlayerLocationSnapshot player = PlayerLocationSnapshot.Unavailable;
    private MapFeature? selectedFeature;
    private string searchQuery = string.Empty;
    private double drawMilliseconds;
    private bool details;
    private bool centeredOnce;
    private Action? openSettings;
    private Action? returnClassic;

    internal void BindExperimentalControls(Action openSettings, Action returnClassic)
    {
        this.openSettings = openSettings;
        this.returnClassic = returnClassic;
    }

    public WhitefangMapWindow(
        Configuration configuration,
        WhitefangPreferences preferences,
        Action savePreferences,
        PlayerLocationService playerLocationService,
        WhitefangWorldDataProvider worldDataProvider,
        Dalamud.Plugin.Services.IPluginLog log,
        Action<Exception> onFailure)
        : base("Whitefang GPS##MajoSolAetherMapWhitefang",
            ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse)
    {
        this.configuration = configuration;
        this.preferences = preferences;
        this.savePreferences = savePreferences;
        this.playerLocationService = playerLocationService;
        this.worldDataProvider = worldDataProvider;
        runtimeGuard = new WhitefangRuntimeGuard(onFailure, exception =>
        {
            ResetContext();
            if (exception is not WhitefangFallbackDiagnosticException)
                log.Warning(exception, "Whitefang Draw failed. Cartographic context reset.");
        });
        Size = new Vector2(920f, 680f);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(520f, 500f),
            MaximumSize = new Vector2(1800f, 1200f),
        };
    }

    public override void PreDraw()
    {
        var palette = Palette;
        styleScope = new WhitefangStyleScope(palette, configuration.WindowBackgroundOpacity);
    }

    public override void PostDraw()
    {
        styleScope?.Dispose();
        styleScope = null;
    }

    public override void OnOpen() => runtimeGuard.BeginSession();

    private void ResetContext()
    {
        worldDataProvider.Invalidate();
        dataset = WhitefangMapDataset.Empty(0, 0, string.Empty);
        player = PlayerLocationSnapshot.Unavailable;
        selectedFeature = null;
        visibleLayers.Clear();
        viewport = new MapViewport();
        centeredOnce = false;
        drawMilliseconds = 0;
    }

    public override void Draw() => runtimeGuard.TryExecute(DrawCore);

    public void Dispose()
    {
        styleScope?.Dispose();
        styleScope = null;
        runtimeGuard.Dispose();
    }

    private WhitefangPalette Palette => preferences.Theme == WhitefangThemeMode.Light
        ? WhitefangPalette.Light
        : WhitefangPalette.Dark;

    private void DrawCore()
    {
        RefreshState();
        if (openSettings != null && returnClassic != null && DrawExperimentalControls(openSettings, returnClassic))
            return;
        DrawToolbar();
        ImGui.Spacing();

        var available = ImGui.GetContentRegionAvail();
        if (!details)
            DrawCanvas(available);
        else if (available.X >= 760f && ImGui.BeginTable("##WhitefangLayout", 2, ImGuiTableFlags.SizingStretchProp))
        {
            try
            {
                ImGui.TableSetupColumn("Canvas", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("Details", ImGuiTableColumnFlags.WidthFixed, 250f);
                ImGui.TableNextColumn();
                DrawCanvas(new Vector2(ImGui.GetContentRegionAvail().X, available.Y));
                ImGui.TableNextColumn();
                DrawContextPanel(new Vector2(0f, available.Y));
            }
            finally
            {
                ImGui.EndTable();
            }
        }
        else
        {
            var canvasHeight = MathF.Max(280f, available.Y * 0.62f);
            DrawCanvas(new Vector2(available.X, canvasHeight));
            ImGui.Spacing();
            DrawContextPanel(Vector2.Zero);
        }
    }

    private void RefreshState()
    {
        player = playerLocationService.Capture();
        var territoryId = player.IsAvailable ? player.TerritoryId : 0;
        var mapId = player.IsAvailable ? player.MapId : 0;
        if (dataset.TerritoryId != territoryId || dataset.MapId != mapId)
        {
            dataset = worldDataProvider.GetDataset(territoryId, mapId);
            visibleLayers.Clear();
            foreach (var layer in dataset.Layers.Where(layer => layer.VisibleByDefault))
                visibleLayers.Add(layer.Id);
            selectedFeature = null;
            centeredOnce = false;
        }

        if (!centeredOnce && player.IsAvailable)
        {
            viewport.CenterOn(player.MapPosition);
            centeredOnce = true;
        }
    }

    private bool DrawExperimentalControls(Action showSettings, Action selectClassic)
    {
        if (ImGui.SmallButton($"{T(UiText.Settings)}##WhitefangSettings"))
            showSettings();

        var debugLabel = T(UiText.DebugMode);
        ContinueRowIfFits(debugLabel, ImGui.GetFrameHeight());
        var debug = configuration.DebugMode;
        if (ImGui.Checkbox($"{debugLabel}##WhitefangDebug", ref debug))
        {
            configuration.DebugMode = debug;
            configuration.Save();
        }

        var classicLabel = T(UiText.ReturnClassic);
        ContinueRowIfFits(classicLabel);
        if (ImGui.SmallButton($"{classicLabel}##WhitefangClassic"))
        {
            selectClassic();
            return true;
        }

        if (debug)
            DrawDiagnostics();
        return false;
    }

    private static void ContinueRowIfFits(string label, float extraWidth = 0f)
    {
        var style = ImGui.GetStyle();
        var width = ImGui.CalcTextSize(label).X + extraWidth + 2 * style.FramePadding.X + style.ItemSpacing.X;
        if (ImGui.GetItemRectMax().X + width <= ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X)
            ImGui.SameLine();
    }

    private void DrawDiagnostics()
    {
        ImGui.TextDisabled($"Whitefang · {drawMilliseconds:F3} ms · {ImGui.GetIO().Framerate:F0} FPS");
        ContinueRowIfFits(T(UiText.TestFallback));
        if (ImGui.Button($"{T(UiText.TestFallback)}##WhitefangFallbackTest"))
            throw new WhitefangFallbackDiagnosticException();
    }

    private void DrawToolbar()
    {
        ImGui.TextColored(Palette.Accent, "WHITEFANG GPS");
        ImGui.SameLine();
        ImGui.TextDisabled($"· {T(UiText.Experimental)}");
        ImGui.SameLine();
        if (ImGui.SmallButton("−##ZoomOut"))
            viewport.ZoomAt(-2, Vector2.Zero, Vector2.Zero, Vector2.Zero);
        ImGui.SameLine();
        if (ImGui.SmallButton("+##ZoomIn"))
            viewport.ZoomAt(2, Vector2.Zero, Vector2.Zero, Vector2.Zero);
        ImGui.SameLine();
        if (ImGui.SmallButton($"{T(UiText.Layers)}##WhitefangLayers"))
            ImGui.OpenPopup("##LayersPopup");
        if (ImGui.BeginPopup("##LayersPopup"))
        {
            try
            {
                DrawLayers();
            }
            finally
            {
                ImGui.EndPopup();
            }
        }
        ImGui.SameLine();
        if (ImGui.SmallButton($"{T(UiText.MapDetails)}##WhitefangPanel"))
            details = !details;
    }

    private void DrawFloatingBar(Vector2 origin, Vector2 size)
    {
        var previous = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(origin + new Vector2(8));
        ImGui.BeginChild("##WhitefangControls", new Vector2(size.X - 16, ImGui.GetFrameHeight() + 12),
            false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        try
        {
            DrawControls();
        }
        finally
        {
            ImGui.EndChild();
            ImGui.SetCursorScreenPos(previous);
        }
    }

    private void DrawControls()
    {
        var buttonWidth = 128f;
        var themeWidth = 105f;
        var searchWidth = MathF.Max(60f, ImGui.GetContentRegionAvail().X - buttonWidth - themeWidth - 24f);
        ImGui.SetNextItemWidth(searchWidth);
        ImGui.InputTextWithHint("##WhitefangSearch", T(UiText.SearchPlaceholder), ref searchQuery, 128);
        ImGui.SameLine();
        if (ImGui.Button($"{T(UiText.CenterOnPlayer)}##WhitefangCenter", new Vector2(buttonWidth, 0f)) && player.IsAvailable)
            viewport.CenterOn(player.MapPosition);
        ImGui.SameLine();
        var themeLabel = preferences.Theme == WhitefangThemeMode.Dark
            ? T(UiText.LightTheme)
            : T(UiText.DarkTheme);
        if (ImGui.Button($"{themeLabel}##WhitefangTheme", new Vector2(themeWidth, 0f)))
        {
            preferences.Theme = preferences.Theme == WhitefangThemeMode.Dark
                ? WhitefangThemeMode.Light
                : WhitefangThemeMode.Dark;
            savePreferences();
        }
    }

    private void DrawCanvas(Vector2 size)
    {
        size.X = MathF.Max(200f, size.X);
        size.Y = MathF.Max(260f, size.Y);
        var canvasMinimum = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##WhitefangCanvas", size, ImGuiButtonFlags.MouseButtonLeft);
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var io = ImGui.GetIO();
        if (hovered && io.MouseWheel != 0f)
            viewport.ZoomAt(io.MouseWheel, io.MousePos, canvasMinimum, size);
        if (active && ImGui.IsMouseDragging(ImGuiMouseButton.Left, 2f))
            viewport.PanByPixels(io.MouseDelta, size);

        var drawList = ImGui.GetWindowDrawList();
        var canvasMaximum = canvasMinimum + size;
        drawList.AddRectFilled(canvasMinimum, canvasMaximum, Color(Palette.Canvas), 8f);
        drawList.AddRect(canvasMinimum, canvasMaximum, Color(Palette.Border), 8f);
        drawList.PushClipRect(canvasMinimum, canvasMaximum, true);
        try
        {
            if (!dataset.HasVerifiedVectorCoverage || visibleLayers.Contains("grid"))
                DrawReferenceGrid(drawList, canvasMinimum, size);
            var started = System.Diagnostics.Stopwatch.GetTimestamp();
            vectorRenderer.Draw(drawList, dataset, viewport, canvasMinimum, size, visibleLayers, Palette);
            drawMilliseconds = System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            if (player.IsAvailable)
                DrawPlayer(drawList, canvasMinimum, size);
            DrawCoverageNotice(drawList, canvasMinimum, size);
        }
        finally
        {
            drawList.PopClipRect();
        }

        DrawFloatingBar(canvasMinimum, size);
        if (hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left) &&
            !ImGui.IsMouseDragging(ImGuiMouseButton.Left, 2f))
            SelectMarkerAt(io.MousePos, canvasMinimum, size);
    }

    private void DrawReferenceGrid(ImDrawListPtr drawList, Vector2 canvasMinimum, Vector2 canvasSize)
    {
        for (var coordinate = 5; coordinate <= 40; coordinate += 5)
        {
            var verticalStart = viewport.MapToScreen(new Vector2(coordinate, 1f), canvasMinimum, canvasSize);
            var verticalEnd = viewport.MapToScreen(new Vector2(coordinate, 42f), canvasMinimum, canvasSize);
            var horizontalStart = viewport.MapToScreen(new Vector2(1f, coordinate), canvasMinimum, canvasSize);
            var horizontalEnd = viewport.MapToScreen(new Vector2(42f, coordinate), canvasMinimum, canvasSize);
            drawList.AddLine(verticalStart, verticalEnd, Color(Palette.Grid), 1f);
            drawList.AddLine(horizontalStart, horizontalEnd, Color(Palette.Grid), 1f);
        }
    }

    private void DrawPlayer(ImDrawListPtr drawList, Vector2 canvasMinimum, Vector2 canvasSize)
    {
        var center = viewport.MapToScreen(player.MapPosition, canvasMinimum, canvasSize);
        var direction = new Vector2(MathF.Sin(player.Heading), MathF.Cos(player.Heading));
        var side = new Vector2(-direction.Y, direction.X);
        var tip = center + direction * 13f;
        var left = center - direction * 7f + side * 7f;
        var right = center - direction * 7f - side * 7f;
        drawList.AddCircleFilled(center, 19f, Color(Palette.Panel), 32);
        drawList.AddCircle(center, 19f, Color(Palette.Accent), 32, 2f);
        drawList.AddTriangleFilled(tip, left, right, Color(Palette.Accent));
        drawList.AddTriangle(tip, left, right, Color(Palette.Text), 1.5f);
    }

    private void DrawCoverageNotice(ImDrawListPtr drawList, Vector2 canvasMinimum, Vector2 canvasSize)
    {
        if (dataset.HasVerifiedVectorCoverage)
            return;

        var text = T(UiText.VectorCoverageUnavailable);
        var textSize = ImGui.CalcTextSize(text);
        var position = canvasMinimum + new Vector2(12f, canvasSize.Y - textSize.Y - 12f);
        drawList.AddRectFilled(position - new Vector2(6f, 4f), position + textSize + new Vector2(6f, 4f),
            Color(new Vector4(Palette.Panel.X, Palette.Panel.Y, Palette.Panel.Z, 0.92f)), 5f);
        drawList.AddText(position, Color(Palette.Muted), text);
    }

    private void DrawContextPanel(Vector2 size)
    {
        ImGui.BeginChild("##WhitefangDetails", size, true);
        try
        {
            ImGui.TextColored(Palette.Gold, T(UiText.MapDetails));
            ImGui.Separator();
            ImGui.TextWrapped(string.IsNullOrWhiteSpace(dataset.TerritoryName)
                ? T(UiText.WaitingForCharacter)
                : dataset.TerritoryName);
            if (player.IsAvailable)
            {
                var prefix = dataset.HasVerifiedVectorCoverage ? T(UiText.TerritoryPilot) : "ID";
                ImGui.TextDisabled($"{prefix} · {dataset.TerritoryId}/{dataset.MapId}");
            }
            ImGui.TextDisabled($"{T(UiText.Zoom)} · {viewport.Zoom:0.00}×");
            if (player.IsAvailable)
                ImGui.TextDisabled($"{T(UiText.CurrentPosition)} · X {player.MapPosition.X:0.0} · Y {player.MapPosition.Y:0.0}");

            ImGui.Spacing();
            ImGui.TextColored(Palette.Gold, T(UiText.Layers));
            DrawLayers();

            DrawSearchResults();
            ImGui.Spacing();
            ImGui.TextColored(Palette.Gold, T(UiText.MapDetails));
            if (selectedFeature is null)
            {
                ImGui.TextWrapped(T(UiText.NoSelection));
            }
            else
            {
                ImGui.TextWrapped(selectedFeature.Label);
                if (selectedFeature.Geometry is MapPointGeometry point)
                    ImGui.TextDisabled($"X {point.Position.X:0.0} · Y {point.Position.Y:0.0}");
                ImGui.TextDisabled($"{T(UiText.DataSourceLocal)}: {selectedFeature.Provenance}");
            }
            if (configuration.DebugMode && openSettings == null)
            {
                ImGui.Spacing();
                DrawDiagnostics();
            }
        }
        finally
        {
            ImGui.EndChild();
        }
    }

    private void DrawLayers()
    {
        foreach (var layer in dataset.Layers)
        {
            var visible = visibleLayers.Contains(layer.Id);
            if (!ImGui.Checkbox($"{T(layer.Label)}##Layer_{layer.Id}", ref visible))
                continue;
            if (visible)
                visibleLayers.Add(layer.Id);
            else
                visibleLayers.Remove(layer.Id);
        }
    }

    private void DrawSearchResults()
    {
        if (string.IsNullOrWhiteSpace(searchQuery))
            return;

        ImGui.Spacing();
        ImGui.TextColored(Palette.Gold, T(UiText.Search));
        foreach (var feature in SearchableFeatures()
                     .Where(feature => feature.Label.Contains(searchQuery, StringComparison.CurrentCultureIgnoreCase))
                     .Take(8))
        {
            if (!ImGui.Selectable($"{feature.Label}##Search_{feature.Id}", selectedFeature?.Id == feature.Id))
                continue;
            selectedFeature = feature;
            if (feature.Geometry is MapPointGeometry point)
                viewport.CenterOn(point.Position);
        }
    }

    private void SelectMarkerAt(Vector2 mousePosition, Vector2 canvasMinimum, Vector2 canvasSize)
    {
        selectedFeature = SearchableFeatures()
            .Where(feature => visibleLayers.Contains(feature.LayerId))
            .Select(feature => (Feature: feature, Point: (MapPointGeometry)feature.Geometry))
            .Select(candidate => (candidate.Feature,
                Distance: Vector2.DistanceSquared(
                    viewport.MapToScreen(candidate.Point.Position, canvasMinimum, canvasSize),
                    mousePosition)))
            .Where(candidate => candidate.Distance <= 14f * 14f)
            .OrderBy(candidate => candidate.Distance)
            .Select(candidate => candidate.Feature)
            .FirstOrDefault();
        if (selectedFeature != null)
            details = true;
    }

    private IEnumerable<MapFeature> SearchableFeatures() =>
        dataset.Features.Where(feature => feature.Geometry is MapPointGeometry);

    private string T(UiText key) => Localization.Text(configuration, key);

    private static uint Color(Vector4 color) => ImGui.ColorConvertFloat4ToU32(color);
}
