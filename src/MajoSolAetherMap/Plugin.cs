using System;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using MajoSolAetherMap.Windows;
using MajoSolAetherMap.Services;
using MajoSolAetherMap.Whitefang;

namespace MajoSolAetherMap;

public sealed class Plugin : IDalamudPlugin
{
    private const string StableCommandName = "/aethermap";
    private const string ExperimentalCommandName = "/whitefang";
    private const string ExperimentalInternalName = "MajoSolAetherMapWhitefang";

    [PluginService]
    internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;

    [PluginService]
    internal static ICommandManager CommandManager { get; private set; } = null!;

    [PluginService]
    internal static IPluginLog Log { get; private set; } = null!;

    [PluginService]
    internal static IDataManager DataManager { get; private set; } = null!;

    [PluginService]
    internal static IClientState ClientState { get; private set; } = null!;

    [PluginService]
    internal static IGameGui GameGui { get; private set; } = null!;

    [PluginService]
    internal static IFramework Framework { get; private set; } = null!;

    [PluginService]
    internal static ITextureProvider TextureProvider { get; private set; } = null!;

    [PluginService]
    internal static IObjectTable ObjectTable { get; private set; } = null!;

#pragma warning disable Dalamud001
    [PluginService]
    internal static IUnlockState UnlockState { get; private set; } = null!;
#pragma warning restore Dalamud001

    private readonly WindowSystem windowSystem;
    private readonly string commandName;
    private readonly bool isExperimental;
    private readonly AetherCurrentService aetherCurrentService;
    private readonly MapOverlayRenderer mapOverlayRenderer;
    private readonly MainWindow mainWindow;
    private readonly SettingsWindow settingsWindow;
    private readonly AboutWindow aboutWindow;
    private readonly WhitefangPreferencesStore whitefangPreferencesStore;
    private readonly WhitefangPreferences whitefangPreferences;
    private readonly WhitefangController? whitefangController;

    internal Configuration Configuration { get; }

    public Plugin()
    {
        isExperimental = string.Equals(
            PluginInterface.InternalName,
            ExperimentalInternalName,
            StringComparison.Ordinal);
        commandName = isExperimental ? ExperimentalCommandName : StableCommandName;
        windowSystem = new WindowSystem(isExperimental ? ExperimentalInternalName : "MajoSolAetherMap");
        var windowIdSuffix = isExperimental ? "WhitefangExperimental" : string.Empty;

        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (Configuration.Upgrade())
            Configuration.Save();
        whitefangPreferencesStore = new WhitefangPreferencesStore(PluginInterface.ConfigFile, Log);
        whitefangPreferences = whitefangPreferencesStore.Load();
        aetherCurrentService = new AetherCurrentService(
            DataManager,
            ClientState,
            UnlockState,
            Framework,
            GameGui,
            Log);
        mapOverlayRenderer = new MapOverlayRenderer(
            GameGui,
            aetherCurrentService,
            Configuration,
            Log);
        aboutWindow = new AboutWindow(Configuration, TextureProvider, windowIdSuffix);
        mainWindow = new MainWindow(
            aetherCurrentService,
            TextureProvider,
            Configuration,
            ToggleSettingsWindow,
            ToggleAboutWindow,
            windowIdSuffix);
        try
        {
            whitefangController = new WhitefangController(
                Configuration,
                whitefangPreferences,
                SaveWhitefangPreferences,
                ClientState,
                ObjectTable,
                DataManager,
                Log,
                OnWhitefangFailure);
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Whitefang GPS no pudo inicializarse; se mantendrá Classic Map.");
            if (whitefangPreferences.SelectedMapEngine == MapEngineMode.Whitefang)
                PersistClassicFallback();
        }
        settingsWindow = new SettingsWindow(
            Configuration,
            mapOverlayRenderer,
            whitefangPreferences,
            TrySelectMapEngine,
            windowIdSuffix,
            !isExperimental);
        windowSystem.AddWindow(mainWindow);
        windowSystem.AddWindow(settingsWindow);
        windowSystem.AddWindow(aboutWindow);
        if (whitefangController is not null)
        {
            if (isExperimental)
                whitefangController.Window.BindExperimentalControls(
                    () => settingsWindow.IsOpen = true,
                    () => TrySelectMapEngine(MapEngineMode.Classic));
            windowSystem.AddWindow(whitefangController.Window);
        }

        CommandManager.AddHandler(commandName, new CommandInfo(OnCommand)
        {
            HelpMessage = isExperimental
                ? Localization.Text(Configuration, UiText.ExperimentalCommandHelp)
                : "Abre o cierra Majo & Sol Aether Map.",
            ShowInHelp = true,
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        if (!isExperimental)
            PluginInterface.UiBuilder.Draw += mapOverlayRenderer.Draw;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainWindow;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleSettingsWindow;

        Log.Information(
            isExperimental
                ? "Majo & Sol Aether Map Whitefang cargado correctamente."
                : "Majo & Sol Aether Map cargado correctamente.");
    }

    public void Dispose()
    {
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        if (!isExperimental)
            PluginInterface.UiBuilder.Draw -= mapOverlayRenderer.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainWindow;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettingsWindow;
        CommandManager.RemoveHandler(commandName);

        windowSystem.RemoveAllWindows();
        mainWindow.Dispose();
        settingsWindow.Dispose();
        aboutWindow.Dispose();
        whitefangController?.Dispose();
        aetherCurrentService.Dispose();
    }

    private void OnCommand(string command, string arguments) => ToggleMainWindow();

    private void ToggleMainWindow()
    {
        if (whitefangPreferences.SelectedMapEngine == MapEngineMode.Whitefang && whitefangController is not null)
        {
            mainWindow.IsOpen = false;
            whitefangController.Toggle();
            return;
        }

        whitefangController?.Close();
        mainWindow.Toggle();
    }

    private void ToggleSettingsWindow() => settingsWindow.Toggle();

    private void ToggleAboutWindow() => aboutWindow.Toggle();

    private bool TrySelectMapEngine(MapEngineMode mode)
    {
        if (mode == MapEngineMode.Whitefang && whitefangController is null)
            return false;

        whitefangPreferences.SelectedMapEngine = mode;
        SaveWhitefangPreferences();
        if (mode == MapEngineMode.Whitefang)
        {
            mainWindow.IsOpen = false;
            whitefangController!.Open();
        }
        else
        {
            whitefangController?.Close();
            mainWindow.IsOpen = true;
        }

        return true;
    }

    private void OnWhitefangFailure(Exception exception)
    {
        Log.Error(exception, "Whitefang GPS falló durante la ejecución; se restaurará Classic Map.");
        PersistClassicFallback();
        whitefangController?.Close();
        mainWindow.IsOpen = true;
    }

    private void PersistClassicFallback()
    {
        whitefangPreferences.SelectedMapEngine = MapEngineMode.Classic;
        SaveWhitefangPreferences();
    }

    private void SaveWhitefangPreferences() => whitefangPreferencesStore.Save(whitefangPreferences);
}
