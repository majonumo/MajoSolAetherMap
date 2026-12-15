using System;
using System.IO;
using System.Text.Json;
using Dalamud.Plugin.Services;

namespace MajoSolAetherMap.Whitefang;

public sealed class WhitefangPreferences
{
    public int Version { get; set; } = 1;

    public MapEngineMode SelectedMapEngine { get; set; } = MapEngineMode.Classic;

    public WhitefangThemeMode Theme { get; set; } = WhitefangThemeMode.Dark;

    public bool Normalize()
    {
        var changed = false;
        if (Version != 1)
        {
            Version = 1;
            changed = true;
        }

        if (!Enum.IsDefined(SelectedMapEngine))
        {
            SelectedMapEngine = MapEngineMode.Classic;
            changed = true;
        }

        if (!Enum.IsDefined(Theme))
        {
            Theme = WhitefangThemeMode.Dark;
            changed = true;
        }

        return changed;
    }
}

public sealed class WhitefangPreferencesStore
{
    public const string FileSuffix = ".whitefang.experimental.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
    };

    private readonly FileInfo file;
    private readonly IPluginLog log;

    public WhitefangPreferencesStore(FileInfo stableConfigFile, IPluginLog log)
    {
        file = GetExperimentalFile(stableConfigFile);
        this.log = log;
    }

    public static FileInfo GetExperimentalFile(FileInfo stableConfigFile)
    {
        var directory = stableConfigFile.Directory ??
                        throw new InvalidOperationException("The stable plugin configuration has no parent directory.");
        var stableName = Path.GetFileNameWithoutExtension(stableConfigFile.Name);
        return new FileInfo(Path.Combine(directory.FullName, stableName + FileSuffix));
    }

    public WhitefangPreferences Load()
    {
        if (!file.Exists)
            return new WhitefangPreferences();

        try
        {
            var preferences = Deserialize(File.ReadAllText(file.FullName));
            if (preferences.Normalize())
                Save(preferences);
            return preferences;
        }
        catch (Exception exception)
        {
            log.Error(exception, "No se pudieron cargar las preferencias experimentales de Whitefang; se usará Classic Map.");
            return new WhitefangPreferences();
        }
    }

    public void Save(WhitefangPreferences preferences)
    {
        try
        {
            file.Directory?.Create();
            var temporaryPath = file.FullName + ".tmp";
            File.WriteAllText(temporaryPath, Serialize(preferences));
            File.Move(temporaryPath, file.FullName, true);
        }
        catch (Exception exception)
        {
            log.Error(exception, "No se pudieron guardar las preferencias experimentales de Whitefang.");
        }
    }

    public static string Serialize(WhitefangPreferences preferences) =>
        JsonSerializer.Serialize(preferences, SerializerOptions);

    public static WhitefangPreferences Deserialize(string json) =>
        JsonSerializer.Deserialize<WhitefangPreferences>(json, SerializerOptions) ?? new WhitefangPreferences();
}
