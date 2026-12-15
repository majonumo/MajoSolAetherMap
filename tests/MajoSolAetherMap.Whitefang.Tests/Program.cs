using System.Numerics;
using System.Text.Json;
using MajoSolAetherMap;
using MajoSolAetherMap.Whitefang;
using MajoSolAetherMap.Whitefang.Engine;
using MajoSolAetherMap.Whitefang.Models;

var tests = new (string Name, Action Run)[]
{
    ("Stable configuration remains version 2", StableConfigurationRemainsVersion2),
    ("Configuration v2 keeps all stable values", ConfigurationV2Compatibility),
    ("Whitefang preferences default to Classic", WhitefangPreferencesDefaultToClassic),
    ("Whitefang preferences round-trip independently", WhitefangPreferencesRoundTrip),
    ("Whitefang preferences reject invalid enum values", WhitefangPreferencesRejectInvalidEnums),
    ("Whitefang preferences use a separate file", WhitefangPreferencesUseSeparateFile),
    ("All six localization catalogs are complete", LocalizationCatalogsAreComplete),
    ("Viewport map/screen transforms round-trip", ViewportRoundTrip),
    ("Viewport zoom preserves cursor anchor", ViewportZoomAnchor),
    ("Runtime guard falls back once", RuntimeGuardFallback),
    ("Transient Draw failure recovers on next frame", RuntimeGuardRecovery),
    ("Diagnostic fallback permits repeated reopen", RuntimeGuardDiagnostic),
    ("Disposed runtime guard rejects work", RuntimeGuardDisposal),
    ("Vector model accepts every geometry kind", VectorGeometryKinds),
    ("Pilot pixel origin and axis directions", PilotProjection),
    ("Pilot labels, zoom and invalid points", PilotLayers),
};

var failures = new List<string>();
foreach (var test in tests)
{
    try
    {
        test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception exception)
    {
        failures.Add($"{test.Name}: {exception.Message}");
        Console.WriteLine($"FAIL {test.Name}: {exception.Message}");
    }
}

if (failures.Count == 0)
{
    Console.WriteLine($"PASS {tests.Length}/{tests.Length} Whitefang checks");
    return 0;
}

Console.Error.WriteLine($"FAIL {failures.Count}/{tests.Length} Whitefang checks");
return 1;

static void StableConfigurationRemainsVersion2()
{
    var configuration = new Configuration();
    Equal(2, configuration.Version);
    var json = JsonSerializer.Serialize(configuration);
    False(json.Contains("SelectedMapEngine", StringComparison.Ordinal));
    False(json.Contains("WhitefangTheme", StringComparison.Ordinal));
}

static void ConfigurationV2Compatibility()
{
    const string json = """
        {
          "Version": 2,
          "OverlayEnabled": false,
          "ShowPendingCurrents": false,
          "MarkerSize": 23.0,
          "MarkerOpacity": 0.7,
          "Language": 5,
          "FollowClientLanguage": false,
          "WindowBackgroundOpacity": 0.75,
          "CardBackgroundOpacity": 0.8,
          "SelectedTerritoryId": 813
        }
        """;
    var configuration = JsonSerializer.Deserialize<Configuration>(json) ?? throw new InvalidOperationException("Deserialization failed.");
    False(configuration.Upgrade());
    Equal(2, configuration.Version);
    False(configuration.OverlayEnabled);
    False(configuration.ShowPendingCurrents);
    Equal(23f, configuration.MarkerSize);
    Equal(0.7f, configuration.MarkerOpacity);
    Equal(InterfaceLanguage.Japanese, configuration.Language);
    False(configuration.FollowClientLanguage);
    Equal(0.75f, configuration.WindowBackgroundOpacity);
    Equal(0.8f, configuration.CardBackgroundOpacity);
    Equal(813u, configuration.SelectedTerritoryId);
}

static void WhitefangPreferencesDefaultToClassic()
{
    var preferences = new WhitefangPreferences();
    Equal(1, preferences.Version);
    Equal(MapEngineMode.Classic, preferences.SelectedMapEngine);
    Equal(WhitefangThemeMode.Dark, preferences.Theme);
}

static void WhitefangPreferencesRoundTrip()
{
    var source = new WhitefangPreferences
    {
        SelectedMapEngine = MapEngineMode.Whitefang,
        Theme = WhitefangThemeMode.Light,
    };
    var restored = WhitefangPreferencesStore.Deserialize(WhitefangPreferencesStore.Serialize(source));
    False(restored.Normalize());
    Equal(MapEngineMode.Whitefang, restored.SelectedMapEngine);
    Equal(WhitefangThemeMode.Light, restored.Theme);
}

static void WhitefangPreferencesRejectInvalidEnums()
{
    var preferences = new WhitefangPreferences
    {
        SelectedMapEngine = (MapEngineMode)999,
        Theme = (WhitefangThemeMode)999,
    };
    True(preferences.Normalize());
    Equal(MapEngineMode.Classic, preferences.SelectedMapEngine);
    Equal(WhitefangThemeMode.Dark, preferences.Theme);
}

static void WhitefangPreferencesUseSeparateFile()
{
    var stableFile = new FileInfo(Path.Combine("pluginConfigs", "MajoSolAetherMap.json"));
    var experimentalFile = WhitefangPreferencesStore.GetExperimentalFile(stableFile);
    Equal("MajoSolAetherMap.whitefang.experimental.json", experimentalFile.Name);
    False(experimentalFile.FullName.Equals(stableFile.FullName, StringComparison.OrdinalIgnoreCase));
}

static void LocalizationCatalogsAreComplete()
{
    Equal(6, Localization.SupportedLanguages.Count);
    foreach (var language in Localization.SupportedLanguages)
        Equal(0, Localization.MissingKeys(language).Count);
}

static void ViewportRoundTrip()
{
    var viewport = new MapViewport();
    viewport.CenterOn(new Vector2(19.5f, 23.25f));
    var minimum = new Vector2(100f, 80f);
    var size = new Vector2(720f, 520f);
    var map = new Vector2(12.7f, 31.2f);
    var restored = viewport.ScreenToMap(viewport.MapToScreen(map, minimum, size), minimum, size);
    Near(map.X, restored.X);
    Near(map.Y, restored.Y);
}

static void ViewportZoomAnchor()
{
    var viewport = new MapViewport();
    var minimum = new Vector2(40f, 30f);
    var size = new Vector2(800f, 600f);
    var cursor = new Vector2(270f, 240f);
    var before = viewport.ScreenToMap(cursor, minimum, size);
    viewport.ZoomAt(2f, cursor, minimum, size);
    var after = viewport.ScreenToMap(cursor, minimum, size);
    Near(before.X, after.X);
    Near(before.Y, after.Y);
}

static void RuntimeGuardRecovery()
{
    var failures = 0;
    var resets = 0;
    using var guard = new WhitefangRuntimeGuard(_ => failures++, _ => resets++);
    False(guard.TryExecute(() => throw new InvalidOperationException("Transient")));
    True(guard.TryExecute(() => { }));
    Equal(1, resets);
    Equal(0, failures);
}

static void RuntimeGuardDiagnostic()
{
    var failures = 0;
    var resets = 0;
    using var guard = new WhitefangRuntimeGuard(_ => failures++, _ => resets++);
    for (var i = 1; i <= 3; i++)
    {
        False(guard.TryExecute(() => throw new WhitefangFallbackDiagnosticException()));
        Equal(i, failures);
        Equal(i, resets);
        False(guard.IsAvailable);
        guard.BeginSession();
        True(guard.TryExecute(() => { }));
    }
}

static void RuntimeGuardFallback()
{
    var failures = 0;
    using var guard = new WhitefangRuntimeGuard(_ => failures++, _ => { });
    False(guard.TryExecute(() => throw new InvalidOperationException("First failure.")));
    Equal(0, failures);
    False(guard.TryExecute(() => throw new InvalidOperationException("Expected test failure.")));
    Equal(1, failures);
    False(guard.TryExecute(() => failures++));
    Equal(1, failures);
}

static void RuntimeGuardDisposal()
{
    var executed = false;
    var guard = new WhitefangRuntimeGuard(_ => { }, _ => { });
    guard.Dispose();
    guard.BeginSession();
    False(guard.IsAvailable);
    False(guard.TryExecute(() => executed = true));
    False(executed);
}

static void VectorGeometryKinds()
{
    MapGeometry[] geometries =
    [
        new MapPointGeometry(new Vector2(1f, 2f)),
        new MapPolylineGeometry([Vector2.Zero, Vector2.One]),
        new MapPolygonGeometry([Vector2.Zero, Vector2.UnitX, Vector2.UnitY]),
        new MapLabelGeometry(new Vector2(3f, 4f)),
    ];
    Equal(4, geometries.Length);
}

static void True(bool value)
{
    if (!value)
        throw new InvalidOperationException("Expected true.");
}

static void False(bool value) => True(!value);

static void PilotProjection()
{
    Equal(Vector2.Zero, PilotCartography.ToWorld(1024, 1024));
    Equal(new Vector2(-1, 1), PilotCartography.ToWorld(1023, 1025));
}

static void PilotLayers()
{
    var features = new List<MapFeature>();
    PilotCartography.Add(features, LandmarkKind.Region, Vector2.One, "A", "1");
    PilotCartography.Add(features, LandmarkKind.Landmark, Vector2.One, "", "2");
    PilotCartography.Add(features, LandmarkKind.Landmark, new Vector2(float.NaN), "B", "3");
    Equal(1, features.Count);
    Equal("labels", features[0].LayerId);
    PilotCartography.Add(features, LandmarkKind.Aetheryte, Vector2.One, "C", "4");
    PilotCartography.Add(features, LandmarkKind.Landmark, Vector2.One, "D", "5");
    Equal(5, features.Count);
    Equal("aetheryte", features[1].LayerId);
    Equal("poi", features[3].LayerId);
    True(features[2].MinimumZoom < features[4].MinimumZoom);
}

static void Equal<T>(T expected, T actual)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual))
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}

static void Near(float expected, float actual)
{
    if (MathF.Abs(expected - actual) > 0.0001f)
        throw new InvalidOperationException($"Expected {expected}, got {actual}.");
}
