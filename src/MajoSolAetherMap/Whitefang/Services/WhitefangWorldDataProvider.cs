using System;
using System.Collections.Generic;
using MajoSolAetherMap.Whitefang.Engine;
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
    private Lazy<WhitefangMapDataset> centralShroud;

    public WhitefangWorldDataProvider(IDataManager dataManager, IPluginLog log)
    {
        this.dataManager = dataManager;
        this.log = log;
        centralShroud = new(BuildCentralShroud);
    }

    public void Invalidate() => centralShroud = new(BuildCentralShroud);

    public WhitefangMapDataset GetDataset(uint territoryId, uint mapId)
    {
        if (territoryId == CentralShroudTerritoryId && mapId == CentralShroudMapId)
            return centralShroud.Value;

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

            if (map.TerritoryType.RowId != CentralShroudTerritoryId || map.Id.ToString() != "f1f1/00" ||
                map.SizeFactor != 100 || map.OffsetX != 0 || map.OffsetY != 0)
                return CreateDataset(territoryName, features);

            var markers = dataManager.GetSubrowExcelSheet<MapMarker>().GetRow(map.MapMarkerRange);
            var crystals = dataManager.GetExcelSheet<Aetheryte>();
            foreach (var marker in markers)
            {
                if (marker.X <= 0 || marker.Y <= 0 || marker.X >= 2048 || marker.Y >= 2048)
                    continue;

                var source = $"MapMarker {marker.RowId}/{marker.SubrowId}";
                var name = marker.PlaceNameSubtext.IsValid ? marker.PlaceNameSubtext.Value.Name.ToString() : string.Empty;
                var kind = marker.Type == 1 || (marker.Icon == 0 && marker.DataType == 0)
                    ? LandmarkKind.Region
                    : marker.DataType == 1 ? LandmarkKind.Exit
                    : marker.Icon == 60448 ? LandmarkKind.Settlement : LandmarkKind.Landmark;
                if (marker.DataType == 3)
                {
                    if (!crystals.TryGetRow(marker.DataKey.RowId, out var crystal) || !crystal.IsAetheryte ||
                        crystal.Territory.RowId != CentralShroudTerritoryId || !crystal.PlaceName.IsValid)
                        continue;
                    kind = LandmarkKind.Aetheryte;
                    name = crystal.PlaceName.Value.Name.ToString();
                    source += $" / Aetheryte {crystal.RowId}";
                }

                var world = PilotCartography.ToWorld(marker.X, marker.Y);
                PilotCartography.Add(features, kind, MapUtil.WorldToMap(world, map), name, source);
            }
            features.Sort((a, b) => a.MinimumZoom.CompareTo(b.MinimumZoom));
        }
        catch (Exception exception)
        {
            features.Clear();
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
                new MapLayerDefinition("aetheryte", UiText.Aetheryte, true),
                new MapLayerDefinition("grid", UiText.ReferenceGrid, false),
                new MapLayerDefinition(PointsLayer, UiText.PointsOfInterest, true),
                new MapLayerDefinition(LabelsLayer, UiText.Labels, true),
            ],
            features,
            features.Count > 0);
}
