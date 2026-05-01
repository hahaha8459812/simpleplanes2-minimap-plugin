using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System.IO;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class SimplePlanes2MinimapPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.codex.simpleplanes2.minimap";
        public const string PluginName = "SimplePlanes 2 Minimap";
        public const string PluginVersion = "0.1.0";

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<KeyCode> _toggleKey;
        private ConfigEntry<float> _windowXRatio;
        private ConfigEntry<float> _windowYRatio;
        private ConfigEntry<float> _buttonXRatio;
        private ConfigEntry<float> _buttonYRatio;
        private ConfigEntry<float> _windowWidth;
        private ConfigEntry<float> _windowHeight;
        private ConfigEntry<float> _dataBarHeight;
        private ConfigEntry<float> _zoom;
        private ConfigEntry<bool> _debugMode;
        private ConfigEntry<int> _terrainMapTextureSize;
        private ConfigEntry<float> _terrainMapRefreshIntervalSeconds;
        private ConfigEntry<float> _terrainMapBufferMultiplier;
        private ConfigEntry<float> _terrainMapEdgeRefreshRatio;
        private ConfigEntry<float> _mapRotationDegrees;
        private ConfigEntry<bool> _excludeEntitiesFromTerrainMap;
        private ConfigEntry<bool> _anchorRight;
        private ConfigEntry<bool> _lockPanelPosition;
        private ConfigEntry<bool> _collapsed;
        private ConfigEntry<string> _language;
        private ConfigEntry<bool> _useImperialUnits;
        private ConfigEntry<bool> _useAlternateSpeedUnit;
        private ConfigEntry<bool> _showAircraftCarriers;
        private ConfigEntry<bool> _showStaticEntities;
        private ConfigEntry<bool> _showRoadVehicles;
        private ConfigEntry<bool> _showHarborSubmarines;
        private ConfigEntry<float> _entityMarkerRefreshIntervalSeconds;
        private ConfigEntry<bool> _clampOutOfRangeEntityMarkersToEdge;
        private ConfigEntry<string> _aircraftCarrierColor;
        private ConfigEntry<string> _staticEntityColor;
        private ConfigEntry<string> _roadVehicleColor;
        private ConfigEntry<string> _harborSubmarineColor;
        private ConfigEntry<float> _largeMapWindowXRatio;
        private ConfigEntry<float> _largeMapWindowYRatio;
        private ConfigEntry<float> _largeMapWindowWidth;
        private ConfigEntry<float> _largeMapWindowHeight;
        private ConfigEntry<float> _largeMapZoom;
        private ConfigEntry<float> _largeMapRenderScale;
        private ConfigEntry<float> _largeMapRotationDegrees;
        private ConfigEntry<bool> _largeMapHasSavedCenter;
        private ConfigEntry<float> _largeMapCenterX;
        private ConfigEntry<float> _largeMapCenterY;
        private ConfigEntry<float> _largeMapCenterZ;
        private ConfigEntry<int> _routeLineColorIndex;
        private ConfigEntry<float> _largeMapIconRefreshIntervalSeconds;
        private ConfigEntry<bool> _largeMapExcludeEntitiesFromBaseMap;
        private ConfigEntry<bool> _largeMapShowGrid;
        private ConfigEntry<bool> _largeMapShowPlayerMarker;
        private ConfigEntry<bool> _largeMapShowIcons;
        private ConfigEntry<bool> _largeMapShowAircraftCarriers;
        private ConfigEntry<bool> _largeMapShowStaticEntities;
        private ConfigEntry<bool> _largeMapShowRoadVehicles;
        private ConfigEntry<bool> _largeMapShowHarborSubmarines;
        private GameSceneDetector _sceneDetector;
        private FlightTargetLocator _flightTargetLocator;
        private WorldEntityLocator _worldEntityLocator;
        private TerrainMapRenderer _terrainMapRenderer;
        private MinimapWindow _window;
        private LargeMapWindow _largeMapWindow;
        private Harmony _harmony;
        private bool _isVisible;
        private MinimapTargetState _targetState;
        private bool _hasTargetState;
        private MapEntityMarker[] _entityMarkers = new MapEntityMarker[0];
        private RoutePlanner _routePlanner;
        private bool _isConfigSaveRequested;
        private float _nextConfigSaveTime;
        private float _nextConfigReloadCheckTime;
        private string _configFilePath;
        private System.DateTime _lastConfigWriteTimeUtc;
        private const float ConfigSaveDelaySeconds = 0.25f;

        private void Awake()
        {
            Config.SaveOnConfigSet = false;
            BindConfig();
            InitializeConfigHotReload();
            SaveConfigNow();
            UnityObjectFinder.SetLogger(Logger);
            _isVisible = _enabled.Value;
            _sceneDetector = new GameSceneDetector(Logger);
            _flightTargetLocator = new FlightTargetLocator(Logger);
            _worldEntityLocator = new WorldEntityLocator(Logger);
            _terrainMapRenderer = new TerrainMapRenderer(Logger);
            _routePlanner = new RoutePlanner();
            _window = new MinimapWindow(
                _windowXRatio,
                _windowYRatio,
                _buttonXRatio,
                _buttonYRatio,
                _windowWidth,
                _windowHeight,
                _dataBarHeight,
                _zoom,
                _debugMode,
                _terrainMapTextureSize,
                _terrainMapRefreshIntervalSeconds,
                _terrainMapBufferMultiplier,
                _terrainMapEdgeRefreshRatio,
                _mapRotationDegrees,
                _excludeEntitiesFromTerrainMap,
                _anchorRight,
                _lockPanelPosition,
                _collapsed,
                _language,
                _useImperialUnits,
                _useAlternateSpeedUnit,
                _showAircraftCarriers,
                _showStaticEntities,
                _showRoadVehicles,
                _showHarborSubmarines,
                _entityMarkerRefreshIntervalSeconds,
                _clampOutOfRangeEntityMarkersToEdge,
                _aircraftCarrierColor,
                _staticEntityColor,
                _roadVehicleColor,
                _harborSubmarineColor,
                _routeLineColorIndex,
                _routePlanner,
                OpenLargeMap,
                RequestConfigSave);
            _largeMapWindow = new LargeMapWindow(
                Logger,
                _largeMapWindowXRatio,
                _largeMapWindowYRatio,
                _largeMapWindowWidth,
                _largeMapWindowHeight,
                _largeMapZoom,
                _largeMapRenderScale,
                _largeMapRotationDegrees,
                _largeMapHasSavedCenter,
                _largeMapCenterX,
                _largeMapCenterY,
                _largeMapCenterZ,
                _routeLineColorIndex,
                _largeMapIconRefreshIntervalSeconds,
                _largeMapExcludeEntitiesFromBaseMap,
                _largeMapShowGrid,
                _largeMapShowPlayerMarker,
                _largeMapShowIcons,
                _largeMapShowAircraftCarriers,
                _largeMapShowStaticEntities,
                _largeMapShowRoadVehicles,
                _largeMapShowHarborSubmarines,
                _aircraftCarrierColor,
                _staticEntityColor,
                _roadVehicleColor,
                _harborSubmarineColor,
                _language,
                _routePlanner,
                RequestConfigSave);
            _harmony = new Harmony(PluginGuid);
            HarmonyInputPatch.Install(_harmony, Logger);
            Logger.LogInfo(PluginName + " " + PluginVersion + " loaded.");
        }

        private void Update()
        {
            if (_sceneDetector != null)
            {
                _sceneDetector.Update();
            }

            ReloadConfigIfChanged();

            if (Input.GetKeyDown(_toggleKey.Value))
            {
                _isVisible = !_isVisible;
                _enabled.Value = _isVisible;
                RequestConfigSave();
            }

            if (!ShouldDrawMinimap())
            {
                InputCapture.SetPointerOverMinimap(false);
                InputCapture.SetLargeMapKeyboardActive(false);
                if (_terrainMapRenderer != null)
                {
                    _terrainMapRenderer.ReleaseMap();
                }

                if (_largeMapWindow != null)
                {
                    _largeMapWindow.Close();
                }

                _hasTargetState = false;
                _entityMarkers = new MapEntityMarker[0];
                SavePendingConfigIfDue();
                return;
            }

            _hasTargetState = TryReadTargetState(out _targetState);
            if (_hasTargetState && _terrainMapRenderer != null && ShouldUpdateMinimapMap())
            {
                _terrainMapRenderer.UpdateMap(
                    _targetState,
                    Mathf.Clamp(_zoom.Value, 0.5f, 80f),
                    _window != null ? _window.GetCurrentMapAspectHeightRatio() : 1f,
                    _terrainMapTextureSize.Value,
                    _terrainMapRefreshIntervalSeconds.Value,
                    _terrainMapBufferMultiplier.Value,
                    _terrainMapEdgeRefreshRatio.Value,
                    _mapRotationDegrees.Value,
                    _excludeEntitiesFromTerrainMap.Value);
            }
            else if (_terrainMapRenderer != null && !ShouldUpdateMinimapMap())
            {
                _terrainMapRenderer.ReleaseMap();
            }

            if (_worldEntityLocator != null && ShouldScanMinimapEntityMarkers())
            {
                _worldEntityLocator.Update(_entityMarkerRefreshIntervalSeconds.Value);
                _entityMarkers = _worldEntityLocator.CurrentMarkers;
            }
            else
            {
                _entityMarkers = new MapEntityMarker[0];
            }

            if (_largeMapWindow != null)
            {
                _largeMapWindow.Update(_targetState);
            }

            SavePendingConfigIfDue();
        }

        private void OnGUI()
        {
            if (!ShouldDrawMinimap())
            {
                InputCapture.SetPointerOverMinimap(false);
                return;
            }

            _window.Draw(
                _hasTargetState,
                _targetState,
                _entityMarkers,
                _terrainMapRenderer != null ? _terrainMapRenderer.CurrentMapFrame : new MapTextureFrame(),
                _terrainMapRenderer != null ? _terrainMapRenderer.RenderCount : 0,
                _terrainMapRenderer != null ? _terrainMapRenderer.TextureSize : 0);

            if (_largeMapWindow != null)
            {
                _largeMapWindow.Draw();
            }
        }

        private void OnDestroy()
        {
            SaveConfigNow();
            InputCapture.SetPointerOverMinimap(false);
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
            }

            if (_terrainMapRenderer != null)
            {
                _terrainMapRenderer.Dispose();
                _terrainMapRenderer = null;
            }

            if (_largeMapWindow != null)
            {
                _largeMapWindow.Dispose();
                _largeMapWindow = null;
            }
        }

        private void BindConfig()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the minimap while the flight scene is active.");
            _toggleKey = Config.Bind("General", "ToggleKey", KeyCode.F9, "Toggles the minimap window.");
            _windowXRatio = Config.Bind("Window", "XRatio", 0.98f, "Minimap window horizontal screen position ratio.");
            _windowYRatio = Config.Bind("Window", "YRatio", 0.08f, "Minimap window vertical screen position ratio.");
            _buttonXRatio = Config.Bind("Window", "ButtonXRatio", 0.98f, "Collapsed button horizontal screen position ratio.");
            _buttonYRatio = Config.Bind("Window", "ButtonYRatio", 0.08f, "Collapsed button vertical screen position ratio.");
            _windowWidth = Config.Bind("Window", "Width", 320f, "Minimap window width.");
            _windowHeight = Config.Bind("Window", "Height", 320f, "Minimap window height.");
            _dataBarHeight = Config.Bind("Window", "DataBarHeight", 88f, "Minimap data panel height.");
            _zoom = Config.Bind("Window", "Zoom", 6f, "Minimap zoom level.");
            _debugMode = Config.Bind("General", "DebugMode", false, "Shows minimap debug values in the data panel.");
            _terrainMapTextureSize = Config.Bind("MapRendering", "TextureSize", 512, "Terrain map render texture size. Supported values: 256, 512, 1024.");
            _terrainMapRefreshIntervalSeconds = Config.Bind("MapRendering", "RefreshIntervalSeconds", 0.25f, "Minimum interval between terrain map camera refreshes after the target reaches the buffered map edge.");
            _terrainMapBufferMultiplier = Config.Bind("MapRendering", "BufferMultiplier", 1.75f, "How much larger than the visible map area the terrain camera renders.");
            _terrainMapEdgeRefreshRatio = Config.Bind("MapRendering", "EdgeRefreshRatio", 0.75f, "How far toward the buffered map edge the target can move before forcing a refresh.");
            _mapRotationDegrees = Config.Bind("MapRendering", "RotationDegrees", 0f, "Minimap rotation angle in degrees.");
            _excludeEntitiesFromTerrainMap = Config.Bind("MapRendering", "ExcludeEntities", true, "Temporarily hides known entities while rendering the terrain map.");
            _anchorRight = Config.Bind("Window", "AnchorRight", true, "Use the top-right corner as the minimap position anchor.");
            _lockPanelPosition = Config.Bind("Window", "LockPanelPosition", false, "Prevents dragging the minimap panel and collapsed button.");
            _collapsed = Config.Bind("Window", "Collapsed", false, "Starts the minimap as a collapsed button.");
            _language = Config.Bind("General", "Language", "zh-CN", "Display language. Supported values: zh-CN, en-US.");
            _useImperialUnits = Config.Bind("Units", "UseImperialUnits", false, "Use imperial units for altitude and speed values.");
            _useAlternateSpeedUnit = Config.Bind("Units", "UseAlternateSpeedUnit", false, "Metric: km/h instead of m/s. Imperial: mph instead of ft/s.");
            _showAircraftCarriers = Config.Bind("EntityMarkers", "ShowAircraftCarriers", true, "Show aircraft carrier markers.");
            _showStaticEntities = Config.Bind("EntityMarkers", "ShowStaticEntities", true, "Show static world entity markers.");
            _showRoadVehicles = Config.Bind("EntityMarkers", "ShowRoadVehicles", true, "Show regular road vehicle markers.");
            _showHarborSubmarines = Config.Bind("EntityMarkers", "ShowHarborSubmarines", true, "Show harbor submarine markers.");
            _entityMarkerRefreshIntervalSeconds = Config.Bind("EntityMarkers", "RefreshIntervalSeconds", 1f, "How often entity markers are scanned and refreshed.");
            _clampOutOfRangeEntityMarkersToEdge = Config.Bind("EntityMarkers", "ClampOutOfRangeMarkersToEdge", false, "Shows out-of-range entity markers on the minimap edge instead of hiding them.");
            _aircraftCarrierColor = Config.Bind("EntityMarkers", "AircraftCarrierColor", "#ff5a5f", "Aircraft carrier marker color in #RRGGBB or #RRGGBBAA format.");
            _staticEntityColor = Config.Bind("EntityMarkers", "StaticEntityColor", "#ffd166", "Static entity marker color in #RRGGBB or #RRGGBBAA format.");
            _roadVehicleColor = Config.Bind("EntityMarkers", "RoadVehicleColor", "#06d6a0", "Road vehicle marker color in #RRGGBB or #RRGGBBAA format.");
            _harborSubmarineColor = Config.Bind("EntityMarkers", "HarborSubmarineColor", "#4dabf7", "Harbor submarine marker color in #RRGGBB or #RRGGBBAA format.");
            _largeMapWindowXRatio = Config.Bind("LargeMap", "WindowXRatio", 0.14f, "Large map window horizontal screen position ratio.");
            _largeMapWindowYRatio = Config.Bind("LargeMap", "WindowYRatio", 0.14f, "Large map window vertical screen position ratio.");
            _largeMapWindowWidth = Config.Bind("LargeMap", "WindowWidth", 1100f, "Large map window width.");
            _largeMapWindowHeight = Config.Bind("LargeMap", "WindowHeight", 680f, "Large map window height.");
            _largeMapZoom = Config.Bind("LargeMap", "Zoom", 20f, "Large map zoom level.");
            _largeMapRenderScale = Config.Bind("LargeMap", "RenderScale", 1f, "Large map realtime render texture scale. Supported range: 0.25 to 2.");
            _largeMapRotationDegrees = Config.Bind("LargeMap", "RotationDegrees", 0f, "Large map rotation angle in degrees.");
            _largeMapHasSavedCenter = Config.Bind("LargeMap", "HasSavedCenter", false, "Whether the large map has a saved camera center.");
            _largeMapCenterX = Config.Bind("LargeMap", "CenterX", 0f, "Large map saved camera center X coordinate.");
            _largeMapCenterY = Config.Bind("LargeMap", "CenterY", 0f, "Large map saved camera center Y coordinate.");
            _largeMapCenterZ = Config.Bind("LargeMap", "CenterZ", 0f, "Large map saved camera center Z coordinate.");
            _routeLineColorIndex = Config.Bind("Route", "LineColorIndex", 0, "Route line preset color index, from 0 to 15.");
            _largeMapIconRefreshIntervalSeconds = Config.Bind("LargeMap", "IconRefreshIntervalSeconds", 1f, "How often large map entity icons are refreshed.");
            _largeMapExcludeEntitiesFromBaseMap = Config.Bind("LargeMap", "ExcludeEntitiesFromBaseMap", true, "Temporarily hides known entities while rendering the large map base image.");
            _largeMapShowGrid = Config.Bind("LargeMap", "ShowGrid", true, "Shows grid lines on the large map.");
            _largeMapShowPlayerMarker = Config.Bind("LargeMap", "ShowPlayerMarker", true, "Shows the player marker on the large map.");
            _largeMapShowIcons = Config.Bind("LargeMap", "ShowIcons", true, "Shows entity icons on the large map.");
            _largeMapShowAircraftCarriers = Config.Bind("LargeMap", "ShowAircraftCarriers", true, "Shows aircraft carrier icons on the large map.");
            _largeMapShowStaticEntities = Config.Bind("LargeMap", "ShowStaticEntities", true, "Shows static entity icons on the large map.");
            _largeMapShowRoadVehicles = Config.Bind("LargeMap", "ShowRoadVehicles", true, "Shows road vehicle icons on the large map.");
            _largeMapShowHarborSubmarines = Config.Bind("LargeMap", "ShowHarborSubmarines", true, "Shows harbor submarine icons on the large map.");
        }

        private void InitializeConfigHotReload()
        {
            _configFilePath = Config.ConfigFilePath;
            if (File.Exists(_configFilePath))
            {
                _lastConfigWriteTimeUtc = File.GetLastWriteTimeUtc(_configFilePath);
            }
        }

        private void ReloadConfigIfChanged()
        {
            System.DateTime currentWriteTimeUtc;

            if (_isConfigSaveRequested ||
                string.IsNullOrEmpty(_configFilePath) ||
                Time.unscaledTime < _nextConfigReloadCheckTime)
            {
                return;
            }

            _nextConfigReloadCheckTime = Time.unscaledTime + 1f;
            if (!File.Exists(_configFilePath))
            {
                return;
            }

            currentWriteTimeUtc = File.GetLastWriteTimeUtc(_configFilePath);
            if (currentWriteTimeUtc == _lastConfigWriteTimeUtc)
            {
                return;
            }

            _lastConfigWriteTimeUtc = currentWriteTimeUtc;
            Config.Reload();
            _isVisible = _enabled.Value;
            if (_window != null)
            {
                _window.ReloadLayoutFromConfig();
            }

            if (_largeMapWindow != null)
            {
                _largeMapWindow.ReloadLayoutFromConfig();
            }
        }

        private void RequestConfigSave()
        {
            _isConfigSaveRequested = true;
            _nextConfigSaveTime = Time.unscaledTime + ConfigSaveDelaySeconds;
        }

        private void SavePendingConfigIfDue()
        {
            if (!_isConfigSaveRequested || Time.unscaledTime < _nextConfigSaveTime)
            {
                return;
            }

            SaveConfigNow();
        }

        private void SaveConfigNow()
        {
            if (Config == null)
            {
                return;
            }

            try
            {
                Config.Save();
                _isConfigSaveRequested = false;
                if (!string.IsNullOrEmpty(_configFilePath) && File.Exists(_configFilePath))
                {
                    _lastConfigWriteTimeUtc = File.GetLastWriteTimeUtc(_configFilePath);
                }
            }
            catch (System.Exception exception)
            {
                _nextConfigSaveTime = Time.unscaledTime + 2f;
                Logger.LogWarning("Failed to save minimap config: " + exception.Message);
            }
        }

        private bool ShouldDrawMinimap()
        {
            return _isVisible &&
                   _sceneDetector != null &&
                   _sceneDetector.CurrentSceneMode == SceneMode.Flight;
        }

        private bool ShouldUpdateMinimapMap()
        {
            return _window == null || !_window.IsCollapsed;
        }

        private bool TryReadTargetState(out MinimapTargetState targetState)
        {
            targetState = new MinimapTargetState();
            if (_sceneDetector == null)
            {
                return false;
            }

            if (_sceneDetector.CurrentSceneMode == SceneMode.Flight)
            {
                return _flightTargetLocator != null && _flightTargetLocator.TryReadTargetState(out targetState);
            }

            return false;
        }

        private bool ShouldScanMinimapEntityMarkers()
        {
            return ShouldUpdateMinimapMap() &&
                   (_showAircraftCarriers.Value ||
                    _showStaticEntities.Value ||
                    _showRoadVehicles.Value ||
                    _showHarborSubmarines.Value);
        }

        private void OpenLargeMap()
        {
            if (_largeMapWindow != null)
            {
                _largeMapWindow.Open(_targetState);
            }
        }

    }
}
