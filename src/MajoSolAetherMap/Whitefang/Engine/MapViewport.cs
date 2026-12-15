using System;
using System.Numerics;

namespace MajoSolAetherMap.Whitefang.Engine;

public sealed class MapViewport
{
    private const float MapMinimum = 1f;
    private const float MapMaximum = 42f;

    public Vector2 Center { get; private set; } = new(21.5f, 21.5f);

    public float Zoom { get; private set; } = 1f;

    public void CenterOn(Vector2 mapPosition) => Center = mapPosition;

    public float PixelsPerMapUnit(Vector2 canvasSize) =>
        MathF.Max(1f, MathF.Min(canvasSize.X, canvasSize.Y) / (MapMaximum - MapMinimum) * Zoom);

    public Vector2 MapToScreen(Vector2 mapPosition, Vector2 canvasMinimum, Vector2 canvasSize) =>
        canvasMinimum + canvasSize * 0.5f + (mapPosition - Center) * PixelsPerMapUnit(canvasSize);

    public Vector2 ScreenToMap(Vector2 screenPosition, Vector2 canvasMinimum, Vector2 canvasSize) =>
        Center + (screenPosition - canvasMinimum - canvasSize * 0.5f) / PixelsPerMapUnit(canvasSize);

    public void PanByPixels(Vector2 screenDelta, Vector2 canvasSize) =>
        Center -= screenDelta / PixelsPerMapUnit(canvasSize);

    public void ZoomAt(float wheelDelta, Vector2 anchorScreen, Vector2 canvasMinimum, Vector2 canvasSize)
    {
        if (wheelDelta == 0f)
            return;

        var anchorMap = ScreenToMap(anchorScreen, canvasMinimum, canvasSize);
        Zoom = Math.Clamp(Zoom * MathF.Exp(wheelDelta * 0.15f), 0.55f, 8f);
        var anchorAfterZoom = ScreenToMap(anchorScreen, canvasMinimum, canvasSize);
        Center += anchorMap - anchorAfterZoom;
    }

    public bool IsVisible(Vector2 mapPosition, Vector2 canvasMinimum, Vector2 canvasSize, float marginPixels = 16f)
    {
        var screen = MapToScreen(mapPosition, canvasMinimum, canvasSize);
        return screen.X >= canvasMinimum.X - marginPixels &&
               screen.X <= canvasMinimum.X + canvasSize.X + marginPixels &&
               screen.Y >= canvasMinimum.Y - marginPixels &&
               screen.Y <= canvasMinimum.Y + canvasSize.Y + marginPixels;
    }
}
