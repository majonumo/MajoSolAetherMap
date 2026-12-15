using System.Collections.Generic;
using System.Numerics;

namespace MajoSolAetherMap.Whitefang.Models;

public abstract record MapGeometry;

public sealed record MapPointGeometry(Vector2 Position) : MapGeometry;

public sealed record MapPolylineGeometry(IReadOnlyList<Vector2> Points) : MapGeometry;

public sealed record MapPolygonGeometry(IReadOnlyList<Vector2> Points) : MapGeometry;

public sealed record MapLabelGeometry(Vector2 Position) : MapGeometry;
