using System.Numerics;

namespace MajoSolAetherMap.Whitefang.Models;

public sealed record MapFeatureStyle(
    Vector4 StrokeColor,
    Vector4 FillColor,
    float StrokeWidth,
    float PointRadius);

public sealed record MapFeature(
    string Id,
    string LayerId,
    string Label,
    MapGeometry Geometry,
    MapFeatureStyle Style,
    float MinimumZoom,
    float MaximumZoom,
    string Provenance);

public sealed record MapLayerDefinition(
    string Id,
    UiText Label,
    bool VisibleByDefault);
