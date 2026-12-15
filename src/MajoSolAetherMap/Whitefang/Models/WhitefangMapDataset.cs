using System.Collections.Generic;

namespace MajoSolAetherMap.Whitefang.Models;

public sealed record WhitefangMapDataset(
    uint TerritoryId,
    uint MapId,
    string TerritoryName,
    string Revision,
    IReadOnlyList<MapLayerDefinition> Layers,
    IReadOnlyList<MapFeature> Features,
    bool HasVerifiedVectorCoverage)
{
    public static WhitefangMapDataset Empty(uint territoryId, uint mapId, string territoryName) =>
        new(territoryId, mapId, territoryName, "none", [], [], false);
}
