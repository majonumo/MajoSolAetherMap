using System;
using System.Numerics;
using Dalamud.Plugin.Services;
using Dalamud.Utility;
using Lumina.Excel.Sheets;
using MajoSolAetherMap.Whitefang.Models;

namespace MajoSolAetherMap.Whitefang.Services;

public sealed class PlayerLocationService(
    IClientState clientState,
    IObjectTable objectTable,
    IDataManager dataManager)
{
    public PlayerLocationSnapshot Capture()
    {
        var player = objectTable.LocalPlayer;
        var mapId = clientState.MapId;
        if (!clientState.IsLoggedIn || player is null || mapId == 0)
            return PlayerLocationSnapshot.Unavailable;

        var mapSheet = dataManager.GetExcelSheet<Map>();
        if (!mapSheet.TryGetRow(mapId, out var map))
            return PlayerLocationSnapshot.Unavailable;

        var worldPosition = player.Position;
        var mapPosition = MapUtil.WorldToMap(new Vector2(worldPosition.X, worldPosition.Z), map);
        return new PlayerLocationSnapshot(
            true,
            clientState.TerritoryType,
            mapId,
            worldPosition,
            mapPosition,
            player.Rotation,
            DateTimeOffset.UtcNow);
    }
}
