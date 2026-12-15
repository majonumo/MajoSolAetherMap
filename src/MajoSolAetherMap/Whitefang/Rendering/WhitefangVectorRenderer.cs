using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using MajoSolAetherMap.Whitefang.Engine;
using MajoSolAetherMap.Whitefang.Models;

namespace MajoSolAetherMap.Whitefang.Rendering;

public sealed class WhitefangVectorRenderer
{
    private readonly List<(Vector2 Min, Vector2 Max)> labels = [];

    public void Draw(
        ImDrawListPtr drawList,
        WhitefangMapDataset dataset,
        MapViewport viewport,
        Vector2 canvasMinimum,
        Vector2 canvasSize,
        IReadOnlySet<string> visibleLayers,
        WhitefangPalette palette)
    {
        labels.Clear();
        foreach (var feature in dataset.Features)
        {
            if (!visibleLayers.Contains(feature.LayerId) ||
                viewport.Zoom < feature.MinimumZoom ||
                viewport.Zoom > feature.MaximumZoom)
                continue;

            switch (feature.Geometry)
            {
                case MapPointGeometry point when viewport.IsVisible(point.Position, canvasMinimum, canvasSize):
                    DrawPoint(drawList, feature, point, viewport, canvasMinimum, canvasSize);
                    break;
                case MapLabelGeometry label when viewport.IsVisible(label.Position, canvasMinimum, canvasSize, 100f):
                    DrawLabel(drawList, feature, label, viewport, canvasMinimum, canvasSize, palette);
                    break;
                case MapPolylineGeometry polyline:
                    DrawPolyline(drawList, feature, polyline, viewport, canvasMinimum, canvasSize);
                    break;
                case MapPolygonGeometry polygon:
                    DrawPolygon(drawList, feature, polygon, viewport, canvasMinimum, canvasSize);
                    break;
            }
        }
    }

    private static void DrawPoint(
        ImDrawListPtr drawList,
        MapFeature feature,
        MapPointGeometry point,
        MapViewport viewport,
        Vector2 canvasMinimum,
        Vector2 canvasSize)
    {
        var screen = viewport.MapToScreen(point.Position, canvasMinimum, canvasSize);
        var radius = feature.Style.PointRadius;
        drawList.AddCircleFilled(screen, radius, Color(feature.Style.FillColor), 20);
        drawList.AddCircle(screen, radius, Color(feature.Style.StrokeColor), 20, feature.Style.StrokeWidth);
        drawList.AddCircleFilled(screen, radius * 0.32f, Color(feature.Style.StrokeColor), 12);
    }

    private void DrawLabel(
        ImDrawListPtr drawList,
        MapFeature feature,
        MapLabelGeometry label,
        MapViewport viewport,
        Vector2 canvasMinimum,
        Vector2 canvasSize,
        WhitefangPalette palette)
    {
        var screen = viewport.MapToScreen(label.Position, canvasMinimum, canvasSize) + new Vector2(10f, -8f);
        var end = screen + ImGui.CalcTextSize(feature.Label);
        foreach (var box in labels)
            if (screen.X < box.Max.X && end.X > box.Min.X && screen.Y < box.Max.Y && end.Y > box.Min.Y)
                return;

        labels.Add((screen - new Vector2(4), end + new Vector2(4)));
        drawList.AddRectFilled(screen - new Vector2(3), end + new Vector2(3), Color(palette.Panel), 4f);
        drawList.AddText(screen + Vector2.One, Color(new Vector4(palette.Canvas.X, palette.Canvas.Y, palette.Canvas.Z, 0.9f)), feature.Label);
        drawList.AddText(screen, Color(palette.Text), feature.Label);
    }

    private static void DrawPolyline(
        ImDrawListPtr drawList,
        MapFeature feature,
        MapPolylineGeometry polyline,
        MapViewport viewport,
        Vector2 canvasMinimum,
        Vector2 canvasSize)
    {
        if (polyline.Points.Count < 2)
            return;

        foreach (var point in polyline.Points)
            drawList.PathLineTo(viewport.MapToScreen(point, canvasMinimum, canvasSize));
        drawList.PathStroke(Color(feature.Style.StrokeColor), ImDrawFlags.None, feature.Style.StrokeWidth);
    }

    private static void DrawPolygon(
        ImDrawListPtr drawList,
        MapFeature feature,
        MapPolygonGeometry polygon,
        MapViewport viewport,
        Vector2 canvasMinimum,
        Vector2 canvasSize)
    {
        if (polygon.Points.Count < 3)
            return;

        foreach (var point in polygon.Points)
            drawList.PathLineTo(viewport.MapToScreen(point, canvasMinimum, canvasSize));
        drawList.PathFillConvex(Color(feature.Style.FillColor));
        foreach (var point in polygon.Points)
            drawList.PathLineTo(viewport.MapToScreen(point, canvasMinimum, canvasSize));
        drawList.PathStroke(Color(feature.Style.StrokeColor), ImDrawFlags.Closed, feature.Style.StrokeWidth);
    }

    private static uint Color(Vector4 color) => ImGui.ColorConvertFloat4ToU32(color);
}
