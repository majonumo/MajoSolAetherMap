using System;
using System.Numerics;

namespace MajoSolAetherMap.Whitefang.Models;

public sealed record PlayerLocationSnapshot(
    bool IsAvailable,
    uint TerritoryId,
    uint MapId,
    Vector3 WorldPosition,
    Vector2 MapPosition,
    float Heading,
    DateTimeOffset CapturedAt)
{
    public static PlayerLocationSnapshot Unavailable { get; } =
        new(false, 0, 0, Vector3.Zero, Vector2.Zero, 0f, DateTimeOffset.MinValue);
}
