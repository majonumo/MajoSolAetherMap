using System.Collections.Generic;
using System.Numerics;
using MajoSolAetherMap.Whitefang.Models;

namespace MajoSolAetherMap.Whitefang.Engine;

public enum LandmarkKind { Region, Landmark, Settlement, Exit, Aetheryte }

public static class PilotCartography
{
    // Only f1f1/00 at 100% scale with zero offsets. Pixel Y increases towards world +Z.
    public static Vector2 ToWorld(float x, float y) => new(x - 1024f, y - 1024f);

    public static void Add(List<MapFeature> features, LandmarkKind kind, Vector2 position,
        string name, string source)
    {
        if (string.IsNullOrWhiteSpace(name) || !float.IsFinite(position.X) || !float.IsFinite(position.Y))
            return;

        var (fill, radius, labelZoom) = kind switch
        {
            LandmarkKind.Aetheryte => (new Vector4(0.32f, 0.85f, 0.76f, 1), 7f, 0.55f),
            LandmarkKind.Settlement => (new Vector4(1, 0.74f, 0.32f, 1), 6f, 0.8f),
            LandmarkKind.Exit => (new Vector4(0.66f, 0.60f, 1, 1), 5f, 1.1f),
            LandmarkKind.Region => (Vector4.Zero, 0f, 0.55f),
            _ => (new Vector4(0.48f, 0.74f, 1, 1), 4f, 1.7f),
        };
        var style = new MapFeatureStyle(new Vector4(0.09f, 0.20f, 0.30f, 1), fill, 1.5f, radius);
        if (radius > 0)
            features.Add(new(source, kind == LandmarkKind.Aetheryte ? "aetheryte" : "poi",
                name, new MapPointGeometry(position), style, 0.55f, 8f, source));
        features.Add(new(source + "-label", "labels", name, new MapLabelGeometry(position),
            style, labelZoom, 8f, source));
    }
}
