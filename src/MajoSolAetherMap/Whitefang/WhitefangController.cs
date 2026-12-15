using System;
using Dalamud.Plugin.Services;
using MajoSolAetherMap.Whitefang.Services;
using MajoSolAetherMap.Whitefang.Windows;

namespace MajoSolAetherMap.Whitefang;

public sealed class WhitefangController : IDisposable
{
    public WhitefangController(
        Configuration configuration,
        WhitefangPreferences preferences,
        Action savePreferences,
        IClientState clientState,
        IObjectTable objectTable,
        IDataManager dataManager,
        IPluginLog log,
        Action<Exception> onFailure)
    {
        var playerLocationService = new PlayerLocationService(clientState, objectTable, dataManager);
        var worldDataProvider = new WhitefangWorldDataProvider(dataManager, log);
        Window = new WhitefangMapWindow(
            configuration,
            preferences,
            savePreferences,
            playerLocationService,
            worldDataProvider,
            log,
            onFailure);
    }

    public WhitefangMapWindow Window { get; }

    public void Open() => Window.IsOpen = true;

    public void Close() => Window.IsOpen = false;

    public void Toggle() => Window.Toggle();

    public void Dispose() => Window.Dispose();
}
