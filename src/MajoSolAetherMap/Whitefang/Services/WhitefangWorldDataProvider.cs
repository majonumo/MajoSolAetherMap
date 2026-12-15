using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using Lumina.Excel.Sheets;
using MajoSolAetherMap.Whitefang.Models;

namespace MajoSolAetherMap.Whitefang.Services;

public sealed class WhitefangWorldDataProvider
{
    public const uint CentralShroudTerritoryId = 148;
    public const uint CentralShroudMapId = 4;

    private const string PointsLayer = "poi";
    private const string LabelsLayer = "labels";
    private readonly IDataManager dataManager;
    private readonly IPluginLog log;
    private readonly WhitefangMapDataset centralShroud;

    public WhitefangWorldDataProvider(IDataManager dataManager, IPluginLog log)
    {
        this.dataManager = dataManager;
        this.log = log;
        centralShroud = BuildCentralShroud();
    }

    public WhitefangMapDataset GetDataset(uint territoryId, uint mapId)
    {
        if (territoryId == CentralShroudTerritoryId && mapId == CentralShroudMapId)
            return centralShroud;

        var territoryName = string.Empty;
        var territorySheet = dataManager.GetExcelSheet<TerritoryType>();
        if (territorySheet.TryGetRow(territoryId, out var territory) && territory.PlaceName.IsValid)
            territoryName = territory.PlaceName.Value.Name.ToString();
        return WhitefangMapDataset.Empty(territoryId, mapId, territoryName);
    }

    private WhitefangMapDataset BuildCentralShroud()
    {
        var features = new List<MapFeature>();
        var territoryName = "Central Shroud";
        try
        {
            var territorySheet = dataManager.GetExcelSheet<TerritoryType>();
            if (territorySheet.TryGetRow(CentralShroudTerritoryId, out var territory) && territory.PlaceName.IsValid)
                territoryName = territory.PlaceName.Value.Name.ToString();

            var mapSheet = dataManager.GetExcelSheet<Map>();
            if (!mapSheet.TryGetRow(CentralShroudMapId, out var map))
                return CreateDataset(territoryName, features);

            foreach (var aetheryte in dataManager.GetExcelSheet<Aetheryte>()
                         .Where(row => row.Territory.RowId == CentralShroudTerritoryId && row.IsAetheryte))
            {
                var levelReference = aetheryte.Level.FirstOrDefault(level => level.IsValid);
                if (!levelReference.IsValid)
                    continue;

                var level = levelReference.Value;
                if (level.Map.RowId != CentralShroudMapId || !aetheryte.PlaceName.IsValid)
                    continue;

                var label = aetheryte.PlaceName.Value.Name.ToString();
                var position = MapUtil.WorldToMap(new Vector2(level.X, level.Z), map);
                var provenance = $"Lumina Aetheryte {aetheryte.RowId} / Level {level.RowId}";
                features.Add(new MapFeature(
                    $"aetheryte-{aetheryte.RowId}",
                    PointsLayer,
                    label,
                    new MapPointGeometry(position),
                    new MapFeatureStyle(
                        new Vector4(0.09f, 0.25f, 0.30f, 1f),
                        new Vector4(0.32f, 0.85f, 0.76f, 1f),
                        2f,
                        7f),
                    0.55f,
                    8f,
                    provenance));
                features.Add(new MapFeature(
                    $"aetheryte-label-{aetheryte.RowId}",
                    LabelsLayer,
                    label,
                    new MapLabelGeometry(position),
                    new MapFeatureStyle(Vector4.One, Vector4.Zero, 1f, 0f),
                    0.8f,
                    8f,
                    provenance));
            }
        }
        catch (Exception exception)
        {
            log.Error(exception, "Whitefang no pudo indexar los POI locales de Central Shroud.");
        }

        return CreateDataset(territoryName, features);
    }

    private static WhitefangMapDataset CreateDataset(string territoryName, IReadOnlyList<MapFeature> features) =>
        new(
            CentralShroudTerritoryId,
            CentralShroudMapId,
            territoryName,
            "lumina-local-api15",
            [
                new MapLayerDefinition(PointsLayer, UiText.PointsOfInterest, true),
                new MapLayerDefinition(LabelsLayer, UiText.Labels, true),
            ],
            features,
            false);
}
