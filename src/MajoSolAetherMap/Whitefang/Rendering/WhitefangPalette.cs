using System.Numerics;

namespace MajoSolAetherMap.Whitefang.Rendering;

public sealed record WhitefangPalette(
    Vector4 Window,
    Vector4 Canvas,
    Vector4 Panel,
    Vector4 Grid,
    Vector4 Border,
    Vector4 Text,
    Vector4 Muted,
    Vector4 Accent,
    Vector4 Gold)
{
    public static WhitefangPalette Dark { get; } = new(
        new Vector4(0.07f, 0.09f, 0.11f, 1f),
        new Vector4(0.10f, 0.13f, 0.14f, 1f),
        new Vector4(0.13f, 0.17f, 0.19f, 1f),
        new Vector4(0.22f, 0.28f, 0.29f, 0.55f),
        new Vector4(0.25f, 0.32f, 0.34f, 1f),
        new Vector4(0.93f, 0.94f, 0.94f, 1f),
        new Vector4(0.62f, 0.67f, 0.69f, 1f),
        new Vector4(0.32f, 0.85f, 0.76f, 1f),
        new Vector4(0.92f, 0.76f, 0.36f, 1f));

    public static WhitefangPalette Light { get; } = new(
        new Vector4(0.92f, 0.94f, 0.92f, 1f),
        new Vector4(0.84f, 0.88f, 0.84f, 1f),
        new Vector4(0.97f, 0.98f, 0.96f, 1f),
        new Vector4(0.54f, 0.61f, 0.56f, 0.42f),
        new Vector4(0.55f, 0.62f, 0.57f, 1f),
        new Vector4(0.10f, 0.15f, 0.14f, 1f),
        new Vector4(0.31f, 0.39f, 0.36f, 1f),
        new Vector4(0.04f, 0.55f, 0.47f, 1f),
        new Vector4(0.62f, 0.42f, 0.05f, 1f));
}
