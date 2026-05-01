using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed partial class MinimapWindow
    {
        private const int WindowId = 620204;
        private const float HeaderHeight = 32f;
        private const float MinimumDataBarHeight = 88f;
        private const float MaximumDataBarHeight = 160f;
        private const float ControlBarHeight = 28f;
        private const float MinimumWindowWidth = 220f;
        private const float MinimumWindowHeight = 220f;
        private const float MapBaseSpanMeters = 120f;
        private const float MinimumZoom = 0.5f;
        private const float MaximumZoom = 80f;
        private const float ButtonSize = 64f;
        private const float ResizeGripSize = 18f;
        private const float MinimumEntityMarkerRefreshIntervalSeconds = 0.05f;
        private const float MaximumEntityMarkerRefreshIntervalSeconds = 60f;
        private static readonly Color BorderColor = ColorFromHex(0x20, 0x49, 0x83, 1f);
        private static readonly Color PanelColor = ColorFromHex(0x28, 0x59, 0x9e, 0.96f);
        private static readonly Color PanelDarkColor = ColorFromHex(0x18, 0x3a, 0x70, 0.98f);
        private static readonly Color MapBackgroundColor = new Color(0.06f, 0.08f, 0.09f, 0.94f);
        private static readonly string[] MarkerColorPresets =
        {
            "#ff5a5f",
            "#ffd166",
            "#06d6a0",
            "#4dabf7",
            "#b197fc",
            "#f783ac",
            "#f59f00",
            "#69db7c"
        };
        private readonly ConfigEntry<float> _windowXRatio;
        private readonly ConfigEntry<float> _windowYRatio;
        private readonly ConfigEntry<float> _buttonXRatio;
        private readonly ConfigEntry<float> _buttonYRatio;
        private readonly ConfigEntry<float> _windowWidth;
        private readonly ConfigEntry<float> _windowHeight;
        private readonly ConfigEntry<float> _dataBarHeight;
        private readonly ConfigEntry<float> _zoom;
        private readonly ConfigEntry<bool> _debugMode;
        private readonly ConfigEntry<int> _terrainMapTextureSize;
        private readonly ConfigEntry<float> _terrainMapRefreshIntervalSeconds;
        private readonly ConfigEntry<float> _terrainMapBufferMultiplier;
        private readonly ConfigEntry<float> _terrainMapEdgeRefreshRatio;
        private readonly ConfigEntry<float> _mapRotationDegrees;
        private readonly ConfigEntry<bool> _excludeEntitiesFromTerrainMap;
        private readonly ConfigEntry<bool> _anchorRight;
        private readonly ConfigEntry<bool> _lockPanelPosition;
        private readonly ConfigEntry<bool> _collapsed;
        private readonly ConfigEntry<string> _language;
        private readonly ConfigEntry<bool> _useImperialUnits;
        private readonly ConfigEntry<bool> _useAlternateSpeedUnit;
        private readonly ConfigEntry<bool> _showAircraftCarriers;
        private readonly ConfigEntry<bool> _showStaticEntities;
        private readonly ConfigEntry<bool> _showRoadVehicles;
        private readonly ConfigEntry<bool> _showHarborSubmarines;
        private readonly ConfigEntry<float> _entityMarkerRefreshIntervalSeconds;
        private readonly ConfigEntry<bool> _clampOutOfRangeEntityMarkersToEdge;
        private readonly ConfigEntry<string> _aircraftCarrierColor;
        private readonly ConfigEntry<string> _staticEntityColor;
        private readonly ConfigEntry<string> _roadVehicleColor;
        private readonly ConfigEntry<string> _harborSubmarineColor;
        private readonly ConfigEntry<int> _routeLineColorIndex;
        private readonly RoutePlanner _routePlanner;
        private readonly Action _openLargeMap;
        private readonly Action _requestConfigSave;
        private Rect _windowRect;
        private Rect _buttonRect;
        private Texture2D _pixelTexture;
        private Texture2D _buttonTexture;
        private Texture2D _buttonActiveTexture;
        private GUIStyle _windowStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _collapsedButtonTopStyle;
        private GUIStyle _collapsedButtonBottomStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallLabelStyle;
        private GUIStyle _tinyLabelStyle;
        private GUIStyle _centerLabelStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _toolbarButtonStyle;
        private GUIStyle _toggleStyle;
        private MinimapTargetState _targetState;
        private MapEntityMarker[] _entityMarkers;
        private MapTextureFrame _terrainMapFrame;
        private int _terrainMapRenderCount;
        private int _terrainMapTextureSizeValue;
        private bool _hasTargetState;
        private bool _showSettingsPage;
        private bool _showMapRenderingHelp;
        private bool _isButtonDragging;
        private bool _buttonMoved;
        private bool _isAnchorSelectorOpen;
        private Vector2 _settingsScrollPosition;
        private Vector2 _buttonDragOffset;
        private bool _isResizingWindow;
        private Vector2 _resizeStartMousePosition;
        private float _resizeStartWindowWidth;
        private float _resizeStartWindowHeight;
        private float _resizeStartWindowRight;
        private float _resizeStartWindowTop;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        public MinimapWindow(
            ConfigEntry<float> windowXRatio,
            ConfigEntry<float> windowYRatio,
            ConfigEntry<float> buttonXRatio,
            ConfigEntry<float> buttonYRatio,
            ConfigEntry<float> windowWidth,
            ConfigEntry<float> windowHeight,
            ConfigEntry<float> dataBarHeight,
            ConfigEntry<float> zoom,
            ConfigEntry<bool> debugMode,
            ConfigEntry<int> terrainMapTextureSize,
            ConfigEntry<float> terrainMapRefreshIntervalSeconds,
            ConfigEntry<float> terrainMapBufferMultiplier,
            ConfigEntry<float> terrainMapEdgeRefreshRatio,
            ConfigEntry<float> mapRotationDegrees,
            ConfigEntry<bool> excludeEntitiesFromTerrainMap,
            ConfigEntry<bool> anchorRight,
            ConfigEntry<bool> lockPanelPosition,
            ConfigEntry<bool> collapsed,
            ConfigEntry<string> language,
            ConfigEntry<bool> useImperialUnits,
            ConfigEntry<bool> useAlternateSpeedUnit,
            ConfigEntry<bool> showAircraftCarriers,
            ConfigEntry<bool> showStaticEntities,
            ConfigEntry<bool> showRoadVehicles,
            ConfigEntry<bool> showHarborSubmarines,
            ConfigEntry<float> entityMarkerRefreshIntervalSeconds,
            ConfigEntry<bool> clampOutOfRangeEntityMarkersToEdge,
            ConfigEntry<string> aircraftCarrierColor,
            ConfigEntry<string> staticEntityColor,
            ConfigEntry<string> roadVehicleColor,
            ConfigEntry<string> harborSubmarineColor,
            ConfigEntry<int> routeLineColorIndex,
            RoutePlanner routePlanner,
            Action openLargeMap,
            Action requestConfigSave)
        {
            _windowXRatio = windowXRatio;
            _windowYRatio = windowYRatio;
            _buttonXRatio = buttonXRatio;
            _buttonYRatio = buttonYRatio;
            _windowWidth = windowWidth;
            _windowHeight = windowHeight;
            _dataBarHeight = dataBarHeight;
            _zoom = zoom;
            _debugMode = debugMode;
            _terrainMapTextureSize = terrainMapTextureSize;
            _terrainMapRefreshIntervalSeconds = terrainMapRefreshIntervalSeconds;
            _terrainMapBufferMultiplier = terrainMapBufferMultiplier;
            _terrainMapEdgeRefreshRatio = terrainMapEdgeRefreshRatio;
            _mapRotationDegrees = mapRotationDegrees;
            _excludeEntitiesFromTerrainMap = excludeEntitiesFromTerrainMap;
            _anchorRight = anchorRight;
            _lockPanelPosition = lockPanelPosition;
            _collapsed = collapsed;
            _language = language;
            _useImperialUnits = useImperialUnits;
            _useAlternateSpeedUnit = useAlternateSpeedUnit;
            _showAircraftCarriers = showAircraftCarriers;
            _showStaticEntities = showStaticEntities;
            _showRoadVehicles = showRoadVehicles;
            _showHarborSubmarines = showHarborSubmarines;
            _entityMarkerRefreshIntervalSeconds = entityMarkerRefreshIntervalSeconds;
            _clampOutOfRangeEntityMarkersToEdge = clampOutOfRangeEntityMarkersToEdge;
            _aircraftCarrierColor = aircraftCarrierColor;
            _staticEntityColor = staticEntityColor;
            _roadVehicleColor = roadVehicleColor;
            _harborSubmarineColor = harborSubmarineColor;
            _routeLineColorIndex = routeLineColorIndex;
            _routePlanner = routePlanner;
            _openLargeMap = openLargeMap;
            _requestConfigSave = requestConfigSave;
            _entityMarkers = new MapEntityMarker[0];
            _windowRect = CreateWindowRect();
            _buttonRect = CreateButtonRect();
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
        }

        public void Draw(
            bool hasTargetState,
            MinimapTargetState targetState,
            MapEntityMarker[] entityMarkers,
            MapTextureFrame terrainMapFrame,
            int terrainMapRenderCount,
            int terrainMapTextureSizeValue)
        {
            _hasTargetState = hasTargetState;
            _targetState = targetState;
            _entityMarkers = entityMarkers ?? new MapEntityMarker[0];
            _terrainMapFrame = terrainMapFrame;
            _terrainMapRenderCount = terrainMapRenderCount;
            _terrainMapTextureSizeValue = terrainMapTextureSizeValue;
            RefreshRectsWhenScreenSizeChanged();

            if (_collapsed.Value)
            {
                DrawCollapsedButton();
                return;
            }

            DrawExpandedWindow();
        }

        public bool IsCollapsed
        {
            get { return _collapsed.Value; }
        }

        public void ReloadLayoutFromConfig()
        {
            _windowRect = CreateWindowRect();
            _buttonRect = CreateButtonRect();
        }

        private void DrawExpandedWindow()
        {
            Rect previousRect;

            _windowRect = ClampWindowRectToScreen(_windowRect);
            previousRect = _windowRect;
            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindowContents, GUIContent.none, GetWindowStyle());
            _windowRect = ClampWindowRectToScreen(_windowRect);

            if (HasRectMoved(previousRect, _windowRect))
            {
                SaveWindowPositionRatio();
            }

            InputCapture.SetPointerOverMinimap(_windowRect.Contains(Event.current.mousePosition) || _isResizingWindow);
        }

        private void DrawCollapsedButton()
        {
            Event currentEvent = Event.current;

            _buttonRect = ClampButtonRectToScreen(_buttonRect);
            if (currentEvent != null)
            {
                UpdateCollapsedButtonDrag(currentEvent);
            }

            GUI.DrawTexture(_buttonRect, _buttonRect.Contains(Event.current.mousePosition) ? GetCollapsedButtonActiveTexture() : GetCollapsedButtonTexture());
            GUI.Label(new Rect(_buttonRect.x, _buttonRect.y + _buttonRect.height * 0.16f, _buttonRect.width, _buttonRect.height * 0.34f), "SP2", GetCollapsedButtonTopStyle());
            GUI.Label(new Rect(_buttonRect.x, _buttonRect.y + _buttonRect.height * 0.52f, _buttonRect.width, _buttonRect.height * 0.28f), Translate("Map", "地图"), GetCollapsedButtonBottomStyle());

            if (currentEvent != null &&
                currentEvent.type == EventType.MouseUp &&
                currentEvent.button == 0 &&
                _buttonRect.Contains(currentEvent.mousePosition) &&
                !_buttonMoved)
            {
                MoveWindowToButton();
                SetConfigValue(_collapsed, false);
                currentEvent.Use();
            }

            InputCapture.SetPointerOverMinimap(_buttonRect.Contains(Event.current.mousePosition) || _isButtonDragging);
        }

        private void UpdateCollapsedButtonDrag(Event currentEvent)
        {
            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && _buttonRect.Contains(currentEvent.mousePosition))
            {
                _isButtonDragging = true;
                _buttonMoved = false;
                _buttonDragOffset = currentEvent.mousePosition - new Vector2(_buttonRect.x, _buttonRect.y);
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && _isButtonDragging)
            {
                if (!_lockPanelPosition.Value)
                {
                    _buttonRect.x = currentEvent.mousePosition.x - _buttonDragOffset.x;
                    _buttonRect.y = currentEvent.mousePosition.y - _buttonDragOffset.y;
                    _buttonRect = ClampButtonRectToScreen(_buttonRect);
                    SaveButtonPositionRatio();
                    _buttonMoved = true;
                }

                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseUp && _isButtonDragging)
            {
                _isButtonDragging = false;
            }
        }

        public float GetCurrentMapAspectHeightRatio()
        {
            return GetMapAspectHeightRatio();
        }

        private void DrawWindowContents(int windowId)
        {
            Rect headerRect = new Rect(0f, 0f, _windowRect.width, HeaderHeight);
            Rect bodyRect = new Rect(4f, HeaderHeight, _windowRect.width - 8f, _windowRect.height - HeaderHeight - 4f);

            DrawPanelBackground(_windowRect);
            DrawRect(headerRect, PanelColor);
            GUI.Label(new Rect(12f, 2f, _windowRect.width - 210f, HeaderHeight - 4f), Translate("SP2 Minimap", "SP2 小地图"), GetTitleStyle());

            if (GUI.Button(new Rect(_windowRect.width - 172f, 5f, 52f, 22f), Translate("Large", "大图"), GetToolbarButtonStyle()))
            {
                OpenLargeMap();
            }

            if (GUI.Button(new Rect(_windowRect.width - 116f, 5f, 52f, 22f), _showSettingsPage ? Translate("Map", "地图") : Translate("Set", "设置"), GetToolbarButtonStyle()))
            {
                _showSettingsPage = !_showSettingsPage;
            }

            if (GUI.Button(new Rect(_windowRect.width - 60f, 5f, 48f, 22f), Translate("Hide", "折叠"), GetToolbarButtonStyle()))
            {
                SetConfigValue(_collapsed, true);
                SaveButtonPositionFromWindow();
            }

            if (_showSettingsPage)
            {
                DrawSettingsPage(bodyRect);
            }
            else
            {
                DrawMapPage(bodyRect);
            }

            if (!_lockPanelPosition.Value)
            {
                GUI.DragWindow(headerRect);
            }

            DrawResizeGrip();
        }

        private void DrawMapPage(Rect bodyRect)
        {
            float footerHeight = GetFooterHeight();
            Rect contentRect = new Rect(bodyRect.x + 4f, bodyRect.y + 4f, bodyRect.width - 8f, bodyRect.height - footerHeight - 8f);
            Rect footerRect = new Rect(bodyRect.x + 4f, bodyRect.yMax - footerHeight, bodyRect.width - 8f, footerHeight - 4f);

            DrawMapBackground(contentRect);
            if (_hasTargetState)
            {
                DrawGrid(contentRect, _targetState.FocusPosition, GetClampedZoom());
                DrawRouteLine(contentRect, _targetState.FocusPosition);
                DrawEntityMarkers(contentRect, _targetState.FocusPosition);
                DrawDirectionMarker(contentRect, _targetState);
                DrawNorthMarker(contentRect, GetClampedMapRotationDegrees());
                DrawScaleBar(contentRect, GetClampedZoom());
            }
            else
            {
                GUI.Label(contentRect, Translate("Waiting for flight target", "等待飞行目标"), GetCenterLabelStyle());
            }

            DrawFooter(footerRect);
        }

        private void DrawSettingsPage(Rect bodyRect)
        {
            Rect scrollViewRect = new Rect(bodyRect.x + 10f, bodyRect.y + 12f, bodyRect.width - 20f, bodyRect.height - 24f);
            Rect settingsRect = new Rect(0f, 0f, Mathf.Max(360f, scrollViewRect.width - 18f), 820f);
            float rowY = settingsRect.y;

            _settingsScrollPosition = GUI.BeginScrollView(scrollViewRect, _settingsScrollPosition, settingsRect);
            DrawRect(settingsRect, new Color(0.08f, 0.16f, 0.26f, 0.72f));
            GUI.Label(new Rect(settingsRect.x + 10f, rowY + 8f, settingsRect.width - 20f, 22f), Translate("Settings", "设置"), GetTitleStyle());
            rowY += 42f;

            DrawSettingsSectionTitle(settingsRect, rowY, Translate("Layout", "布局"));
            rowY += 28f;
            SetConfigValue(_lockPanelPosition, GUI.Toggle(
                new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, 24f),
                _lockPanelPosition.Value,
                Translate("Lock panel position", "锁定面板位置"),
                GetToggleStyle()));
            rowY += 34f;

            rowY += DrawAnchorSelector(settingsRect, rowY);

            GUI.Label(new Rect(settingsRect.x + 12f, rowY, 96f, 24f), Translate("Zoom", "缩放") + " " + GetClampedZoom().ToString("0.0"), GetLabelStyle());
            if (GUI.Button(new Rect(settingsRect.x + 112f, rowY, 34f, 24f), "-", GetButtonStyle()))
            {
                SetFloatConfigValue(_zoom, Mathf.Clamp(_zoom.Value - GetZoomStep(), MinimumZoom, MaximumZoom));
            }

            if (GUI.Button(new Rect(settingsRect.x + 152f, rowY, 34f, 24f), "+", GetButtonStyle()))
            {
                SetFloatConfigValue(_zoom, Mathf.Clamp(_zoom.Value + GetZoomStep(), MinimumZoom, MaximumZoom));
            }

            rowY += 34f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Width", "宽度"), _windowWidth.Value, DecreaseWidth, IncreaseWidth);
            rowY += 34f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Height", "高度"), _windowHeight.Value, DecreaseHeight, IncreaseHeight);
            rowY += 34f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Data panel", "数据板"), GetDataBarHeight(), DecreaseDataBarHeight, IncreaseDataBarHeight);
            rowY += 40f;

            if (GUI.Button(new Rect(settingsRect.x + 12f, rowY, 96f, 26f), Translate("Collapse", "折叠"), GetButtonStyle()))
            {
                SetConfigValue(_collapsed, true);
                SaveButtonPositionFromWindow();
            }

            if (GUI.Button(new Rect(settingsRect.x + 118f, rowY, 116f, 26f), Translate("Top Right", "移到右上"), GetButtonStyle()))
            {
                MoveToTopRight();
            }

            rowY += 42f;

            DrawSettingsSectionTitle(settingsRect, rowY, Translate("Map rendering", "地图渲染"));
            if (GUI.Button(new Rect(settingsRect.xMax - 52f, rowY, 40f, 22f), _showMapRenderingHelp ? Translate("Hide", "收起") : "?", GetToolbarButtonStyle()))
            {
                _showMapRenderingHelp = !_showMapRenderingHelp;
            }

            rowY += 28f;
            if (_showMapRenderingHelp)
            {
                rowY += DrawMapRenderingHelp(settingsRect, rowY);
            }

            SetConfigValue(_debugMode, GUI.Toggle(
                new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, 24f),
                _debugMode.Value,
                Translate("Debug data panel", "数据板调试信息"),
                GetToggleStyle()));
            rowY += 32f;
            DrawTextureSizeSettingRow(settingsRect, rowY);
            rowY += 32f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Min refresh", "最小刷新"), _terrainMapRefreshIntervalSeconds.Value, DecreaseTerrainMapRefreshInterval, IncreaseTerrainMapRefreshInterval);
            rowY += 32f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Buffer", "缓冲倍率"), _terrainMapBufferMultiplier.Value, DecreaseTerrainMapBufferMultiplier, IncreaseTerrainMapBufferMultiplier);
            rowY += 32f;
            DrawNumericSettingRow(settingsRect, rowY, Translate("Edge refresh", "边缘刷新"), _terrainMapEdgeRefreshRatio.Value, DecreaseTerrainMapEdgeRefreshRatio, IncreaseTerrainMapEdgeRefreshRatio);
            rowY += 32f;
            SetConfigValue(_excludeEntitiesFromTerrainMap, GUI.Toggle(
                new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, 24f),
                _excludeEntitiesFromTerrainMap.Value,
                Translate("Exclude entities from map", "底图排除实体"),
                GetToggleStyle()));
            rowY += 42f;

            DrawSettingsSectionTitle(settingsRect, rowY, Translate("Units", "单位"));
            rowY += 28f;
            GUI.Label(new Rect(settingsRect.x + 12f, rowY, 96f, 24f), Translate("Language", "语言"), GetLabelStyle());
            if (GUI.Button(new Rect(settingsRect.x + 112f, rowY, 84f, 24f), IsChinese() ? "中文" : "English", GetButtonStyle()))
            {
                SetConfigValue(_language, IsChinese() ? "en-US" : "zh-CN");
            }

            rowY += 34f;
            SetConfigValue(_useImperialUnits, GUI.Toggle(
                new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, 24f),
                _useImperialUnits.Value,
                Translate("Imperial units", "英制单位"),
                GetToggleStyle()));
            rowY += 42f;

            DrawEntityMarkerSettings(settingsRect, rowY);
            GUI.EndScrollView();
        }

        private void DrawSettingsSectionTitle(Rect settingsRect, float rowY, string title)
        {
            GUI.Label(new Rect(settingsRect.x + 10f, rowY, settingsRect.width - 20f, 22f), title, GetTitleStyle());
        }

        private float DrawMapRenderingHelp(Rect settingsRect, float rowY)
        {
            Rect helpRect = new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, IsChinese() ? 96f : 126f);
            GUIStyle helpStyle = new GUIStyle(GetSmallLabelStyle());
            helpStyle.wordWrap = true;

            DrawRect(helpRect, new Color(0.05f, 0.12f, 0.2f, 0.78f));
            GUI.Label(
                new Rect(helpRect.x + 8f, helpRect.y + 6f, helpRect.width - 16f, helpRect.height - 12f),
                GetMapRenderingHelpText(),
                helpStyle);
            return helpRect.height + 10f;
        }

        private string GetMapRenderingHelpText()
        {
            return Translate(
                "Min refresh: minimum time between terrain camera renders after the target reaches the buffered edge.\n" +
                "Buffer: terrain camera renders a larger area than the visible map; higher is smoother but less detailed.\n" +
                "Edge refresh: how close to the buffered edge before a new terrain image is rendered.",
                "最小刷新：目标接近缓冲边缘后，两次底图相机重渲染的最小间隔。\n" +
                "缓冲倍率：底图相机渲染比可见地图更大的区域；越大越平滑，但细节会少。\n" +
                "边缘刷新：目标靠近缓冲图边缘到什么程度时，触发新的底图渲染。");
        }

        private float DrawAnchorSelector(Rect settingsRect, float rowY)
        {
            Rect selectorRect = new Rect(settingsRect.x + 112f, rowY, 134f, 24f);

            GUI.Label(new Rect(settingsRect.x + 12f, rowY, 96f, 24f), Translate("Anchor", "原点"), GetLabelStyle());
            if (GUI.Button(selectorRect, _anchorRight.Value ? Translate("Top right", "右上角") : Translate("Top left", "左上角"), GetButtonStyle()))
            {
                _isAnchorSelectorOpen = !_isAnchorSelectorOpen;
            }

            if (!_isAnchorSelectorOpen)
            {
                return 34f;
            }

            DrawRect(new Rect(selectorRect.x, selectorRect.yMax + 2f, selectorRect.width, 52f), new Color(0.07f, 0.14f, 0.24f, 0.96f));
            if (GUI.Button(new Rect(selectorRect.x + 2f, selectorRect.yMax + 4f, selectorRect.width - 4f, 22f), Translate("Top left", "左上角"), GetButtonStyle()))
            {
                SetConfigValue(_anchorRight, false);
                SaveWindowPositionRatio();
                _isAnchorSelectorOpen = false;
            }

            if (GUI.Button(new Rect(selectorRect.x + 2f, selectorRect.yMax + 28f, selectorRect.width - 4f, 22f), Translate("Top right", "右上角"), GetButtonStyle()))
            {
                SetConfigValue(_anchorRight, true);
                SaveWindowPositionRatio();
                _isAnchorSelectorOpen = false;
            }

            return 90f;
        }

        private void DrawEntityMarkerSettings(Rect settingsRect, float rowY)
        {
            GUI.Label(new Rect(settingsRect.x + 10f, rowY, settingsRect.width - 20f, 22f), Translate("Entity markers", "实体标记"), GetTitleStyle());
            rowY += 30f;

            DrawNumericSettingRow(settingsRect, rowY, Translate("Refresh", "刷新"), _entityMarkerRefreshIntervalSeconds.Value, DecreaseEntityMarkerRefreshInterval, IncreaseEntityMarkerRefreshInterval);
            rowY += 28f;
            SetConfigValue(_clampOutOfRangeEntityMarkersToEdge, GUI.Toggle(
                new Rect(settingsRect.x + 12f, rowY, settingsRect.width - 24f, 24f),
                _clampOutOfRangeEntityMarkersToEdge.Value,
                Translate("Show out-of-range markers on edge", "超出范围标记显示在边缘"),
                GetToggleStyle()));
            rowY += 32f;

            DrawEntityMarkerSettingRow(settingsRect, rowY, Translate("Aircraft carrier", "航母"), _showAircraftCarriers, _aircraftCarrierColor);
            rowY += 28f;
            DrawEntityMarkerSettingRow(settingsRect, rowY, Translate("Static entity", "静态实体"), _showStaticEntities, _staticEntityColor);
            rowY += 28f;
            DrawEntityMarkerSettingRow(settingsRect, rowY, Translate("Road vehicle", "道路车辆"), _showRoadVehicles, _roadVehicleColor);
            rowY += 28f;
            DrawEntityMarkerSettingRow(settingsRect, rowY, Translate("Harbor submarine", "海港潜艇"), _showHarborSubmarines, _harborSubmarineColor);
        }

        private void DrawEntityMarkerSettingRow(Rect settingsRect, float rowY, string label, ConfigEntry<bool> visibleEntry, ConfigEntry<string> colorEntry)
        {
            Rect colorButtonRect = new Rect(settingsRect.xMax - 88f, rowY, 76f, 24f);
            Rect swatchRect = new Rect(colorButtonRect.x - 34f, rowY + 3f, 28f, 18f);
            Rect toggleRect = new Rect(settingsRect.x + 12f, rowY, Mathf.Max(96f, swatchRect.x - settingsRect.x - 18f), 24f);

            SetConfigValue(visibleEntry, GUI.Toggle(toggleRect, visibleEntry.Value, label, GetToggleStyle()));
            DrawRect(swatchRect, GetMarkerColor(colorEntry));
            if (GUI.Button(colorButtonRect, Translate("Color", "颜色"), GetButtonStyle()))
            {
                SetConfigValue(colorEntry, GetNextMarkerColor(colorEntry.Value));
            }
        }

        private void DrawTextureSizeSettingRow(Rect settingsRect, float rowY)
        {
            const float buttonWidth = 54f;
            const float buttonGap = 6f;
            float firstButtonX = settingsRect.xMax - 12f - buttonWidth * 3f - buttonGap * 2f;
            GUI.Label(new Rect(settingsRect.x + 12f, rowY, Mathf.Max(96f, firstButtonX - settingsRect.x - 18f), 24f), Translate("Resolution", "分辨率") + " " + GetClampedTextureSize(_terrainMapTextureSize.Value), GetLabelStyle());
            if (GUI.Button(new Rect(firstButtonX, rowY, buttonWidth, 24f), "256", GetButtonStyle()))
            {
                SetConfigValue(_terrainMapTextureSize, 256);
            }

            if (GUI.Button(new Rect(firstButtonX + buttonWidth + buttonGap, rowY, buttonWidth, 24f), "512", GetButtonStyle()))
            {
                SetConfigValue(_terrainMapTextureSize, 512);
            }

            if (GUI.Button(new Rect(firstButtonX + (buttonWidth + buttonGap) * 2f, rowY, buttonWidth, 24f), "1024", GetButtonStyle()))
            {
                SetConfigValue(_terrainMapTextureSize, 1024);
            }
        }

        private void DrawMapBackground(Rect contentRect)
        {
            DrawRect(contentRect, MapBackgroundColor);
            DrawMapTexture(contentRect, _terrainMapFrame);
            DrawRect(new Rect(contentRect.x, contentRect.y, contentRect.width, 1f), new Color(0.35f, 0.48f, 0.52f, 0.85f));
            DrawRect(new Rect(contentRect.x, contentRect.yMax - 1f, contentRect.width, 1f), new Color(0.02f, 0.03f, 0.04f, 0.9f));
            DrawRect(new Rect(contentRect.x, contentRect.y, 1f, contentRect.height), new Color(0.35f, 0.48f, 0.52f, 0.85f));
            DrawRect(new Rect(contentRect.xMax - 1f, contentRect.y, 1f, contentRect.height), new Color(0.02f, 0.03f, 0.04f, 0.9f));
        }

        private void DrawMapTexture(Rect contentRect, MapTextureFrame mapFrame)
        {
            Color previousColor;

            if (!mapFrame.IsValid || !_hasTargetState)
            {
                return;
            }

            previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(contentRect, mapFrame.Texture, GetMapTextureCoords(mapFrame));
            GUI.color = previousColor;
        }

        private Rect GetMapTextureCoords(MapTextureFrame mapFrame)
        {
            float viewportWidthMeters = MapBaseSpanMeters * GetClampedZoom();
            float viewportHeightMeters = viewportWidthMeters * GetMapAspectHeightRatio();
            float mapFrameWidthMeters = mapFrame.GetWidthMeters();
            float mapFrameHeightMeters = mapFrame.GetHeightMeters();
            float normalizedViewportWidth = Mathf.Clamp01(viewportWidthMeters / mapFrameWidthMeters);
            float normalizedViewportHeight = Mathf.Clamp01(viewportHeightMeters / mapFrameHeightMeters);
            Vector3 positionOffset = _targetState.FocusPosition - mapFrame.CenterPosition;
            Vector2 mapOffset = RotateWorldOffset(positionOffset, mapFrame.RotationDegrees);
            float normalizedCenterX = 0.5f + mapOffset.x / mapFrameWidthMeters;
            float normalizedCenterY = 0.5f + mapOffset.y / mapFrameHeightMeters;
            float textureX = Mathf.Clamp(normalizedCenterX - normalizedViewportWidth * 0.5f, 0f, 1f - normalizedViewportWidth);
            float textureY = Mathf.Clamp(normalizedCenterY - normalizedViewportHeight * 0.5f, 0f, 1f - normalizedViewportHeight);

            return new Rect(textureX, textureY, normalizedViewportWidth, normalizedViewportHeight);
        }

        private float GetMapAspectHeightRatio()
        {
            float footerHeight = GetFooterHeight();
            float mapWidth = Mathf.Max(1f, _windowRect.width - 16f);
            float mapHeight = Mathf.Max(1f, _windowRect.height - HeaderHeight - footerHeight - 16f);
            return mapHeight / mapWidth;
        }

        private void DrawGrid(Rect contentRect, Vector3 centerPosition, float zoom)
        {
            float visibleWidthMeters = MapBaseSpanMeters * Mathf.Clamp(zoom, MinimumZoom, MaximumZoom);
            float visibleHeightMeters = visibleWidthMeters * Mathf.Max(0.01f, contentRect.height / contentRect.width);
            float gridStepMeters = MapGridSpacing.GetStepMeters(visibleWidthMeters, contentRect.width);
            int gridRadius = Mathf.CeilToInt(Mathf.Max(visibleWidthMeters, visibleHeightMeters) / gridStepMeters) + 2;
            int centerGridX = Mathf.RoundToInt(centerPosition.x / gridStepMeters);
            int centerGridZ = Mathf.RoundToInt(centerPosition.z / gridStepMeters);
            float gridWorldHalfSpan = gridRadius * gridStepMeters;
            Color majorGridColor = new Color(0.28f, 0.43f, 0.45f, 0.35f);
            Color axisColor = new Color(0.58f, 0.78f, 0.78f, 0.55f);

            for (int xIndex = centerGridX - gridRadius; xIndex <= centerGridX + gridRadius; xIndex++)
            {
                float worldX = xIndex * gridStepMeters;
                Vector2 start = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, new Vector3(worldX, centerPosition.y, centerPosition.z - gridWorldHalfSpan));
                Vector2 end = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, new Vector3(worldX, centerPosition.y, centerPosition.z + gridWorldHalfSpan));
                DrawClippedLine(contentRect, start, end, 1f, Mathf.Abs(worldX) <= 0.1f ? axisColor : majorGridColor);
            }

            for (int zIndex = centerGridZ - gridRadius; zIndex <= centerGridZ + gridRadius; zIndex++)
            {
                float worldZ = zIndex * gridStepMeters;
                Vector2 start = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, new Vector3(centerPosition.x - gridWorldHalfSpan, centerPosition.y, worldZ));
                Vector2 end = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, new Vector3(centerPosition.x + gridWorldHalfSpan, centerPosition.y, worldZ));
                DrawClippedLine(contentRect, start, end, 1f, Mathf.Abs(worldZ) <= 0.1f ? axisColor : majorGridColor);
            }
        }

        private void DrawDirectionMarker(Rect contentRect, MinimapTargetState targetState)
        {
            Vector2 markerPosition = GetMarkerPosition(contentRect, targetState);
            float headingRadians = (targetState.HeadingDegrees - GetClampedMapRotationDegrees()) * Mathf.Deg2Rad;
            Vector2 heading = new Vector2(Mathf.Sin(headingRadians), -Mathf.Cos(headingRadians));
            Color markerColor = targetState.HasAircraftPosition
                ? new Color(0.95f, 0.78f, 0.24f, 1f)
                : new Color(0.42f, 0.82f, 1f, 1f);

            DrawRect(new Rect(markerPosition.x - 4f, markerPosition.y - 4f, 8f, 8f), markerColor);
            if (targetState.HasHeading)
            {
                DrawLine(markerPosition, markerPosition + heading * 22f, 3f, markerColor);
            }
        }

        private void DrawEntityMarkers(Rect contentRect, Vector3 centerPosition)
        {
            for (int index = 0; index < _entityMarkers.Length; index++)
            {
                MapEntityMarker entityMarker = _entityMarkers[index];
                if (!ShouldDrawEntityMarker(entityMarker.Kind))
                {
                    continue;
                }

                DrawEntityMarker(contentRect, centerPosition, entityMarker);
            }
        }

        private void DrawEntityMarker(Rect contentRect, Vector3 centerPosition, MapEntityMarker entityMarker)
        {
            Vector2 markerPosition;
            if (!TryGetEntityMarkerPosition(contentRect, centerPosition, entityMarker.Position, 5f, out markerPosition))
            {
                return;
            }

            DrawFilledCircle(markerPosition, 5f, GetMarkerColor(entityMarker.Kind));
            DrawFilledCircle(markerPosition, 2f, new Color(0f, 0f, 0f, 0.32f));
        }

        private bool ShouldDrawEntityMarker(MapEntityKind kind)
        {
            if (kind == MapEntityKind.AircraftCarrier)
            {
                return _showAircraftCarriers.Value;
            }

            if (kind == MapEntityKind.StaticEntity)
            {
                return _showStaticEntities.Value;
            }

            if (kind == MapEntityKind.RoadVehicle)
            {
                return _showRoadVehicles.Value;
            }

            return _showHarborSubmarines.Value;
        }

        private Color GetMarkerColor(MapEntityKind kind)
        {
            if (kind == MapEntityKind.AircraftCarrier)
            {
                return GetMarkerColor(_aircraftCarrierColor);
            }

            if (kind == MapEntityKind.StaticEntity)
            {
                return GetMarkerColor(_staticEntityColor);
            }

            if (kind == MapEntityKind.RoadVehicle)
            {
                return GetMarkerColor(_roadVehicleColor);
            }

            return GetMarkerColor(_harborSubmarineColor);
        }

        private Color GetMarkerColor(ConfigEntry<string> colorEntry)
        {
            Color color;
            if (TryParseHtmlColor(colorEntry.Value, out color))
            {
                return color;
            }

            return Color.white;
        }

        private Vector2 GetMarkerPosition(Rect contentRect, MinimapTargetState targetState)
        {
            Vector3 markerWorldPosition = targetState.HasAircraftPosition ? targetState.AircraftPosition : targetState.FocusPosition;
            return GetWorldPositionOnMap(contentRect, targetState.FocusPosition, markerWorldPosition, 6f);
        }

        private Vector2 GetWorldPositionOnMap(Rect contentRect, Vector3 centerPosition, Vector3 markerWorldPosition, float edgePadding)
        {
            Vector3 relativePosition = markerWorldPosition - centerPosition;
            float pixelsPerMeter = GetPixelsPerMeter(contentRect, GetClampedZoom());
            Vector2 mapOffset = RotateWorldOffset(relativePosition, GetClampedMapRotationDegrees());
            float markerX = contentRect.x + contentRect.width * 0.5f + mapOffset.x * pixelsPerMeter;
            float markerY = contentRect.y + contentRect.height * 0.5f - mapOffset.y * pixelsPerMeter;

            markerX = Mathf.Clamp(markerX, contentRect.x + edgePadding, contentRect.xMax - edgePadding);
            markerY = Mathf.Clamp(markerY, contentRect.y + edgePadding, contentRect.yMax - edgePadding);
            return new Vector2(markerX, markerY);
        }

        private bool TryGetEntityMarkerPosition(Rect contentRect, Vector3 centerPosition, Vector3 markerWorldPosition, float edgePadding, out Vector2 markerPosition)
        {
            Vector3 relativePosition = markerWorldPosition - centerPosition;
            float pixelsPerMeter = GetPixelsPerMeter(contentRect, GetClampedZoom());
            Vector2 mapOffset = RotateWorldOffset(relativePosition, GetClampedMapRotationDegrees());
            float markerX = contentRect.x + contentRect.width * 0.5f + mapOffset.x * pixelsPerMeter;
            float markerY = contentRect.y + contentRect.height * 0.5f - mapOffset.y * pixelsPerMeter;

            if (_clampOutOfRangeEntityMarkersToEdge.Value)
            {
                markerPosition = new Vector2(
                    Mathf.Clamp(markerX, contentRect.x + edgePadding, contentRect.xMax - edgePadding),
                    Mathf.Clamp(markerY, contentRect.y + edgePadding, contentRect.yMax - edgePadding));
                return true;
            }

            if (markerX < contentRect.x + edgePadding ||
                markerX > contentRect.xMax - edgePadding ||
                markerY < contentRect.y + edgePadding ||
                markerY > contentRect.yMax - edgePadding)
            {
                markerPosition = Vector2.zero;
                return false;
            }

            markerPosition = new Vector2(markerX, markerY);
            return true;
        }

        private void DrawRouteLine(Rect contentRect, Vector3 centerPosition)
        {
            if (_routePlanner == null || _routePlanner.Count < 2)
            {
                return;
            }

            Color routeColor = GetRouteLineColor();
            for (int waypointIndex = 1; waypointIndex < _routePlanner.Waypoints.Count; waypointIndex++)
            {
                Vector2 start = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, _routePlanner.Waypoints[waypointIndex - 1]);
                Vector2 end = GetWorldPositionOnMapUnclamped(contentRect, centerPosition, _routePlanner.Waypoints[waypointIndex]);
                Vector2 clippedStart;
                Vector2 clippedEnd;
                if (MapLineClipper.TryClipLineToRect(contentRect, start, end, out clippedStart, out clippedEnd))
                {
                    DrawLine(clippedStart, clippedEnd, 3f, routeColor);
                }
            }
        }

        private Vector2 GetWorldPositionOnMapUnclamped(Rect contentRect, Vector3 centerPosition, Vector3 markerWorldPosition)
        {
            Vector3 relativePosition = markerWorldPosition - centerPosition;
            float pixelsPerMeter = GetPixelsPerMeter(contentRect, GetClampedZoom());
            Vector2 mapOffset = RotateWorldOffset(relativePosition, GetClampedMapRotationDegrees());
            return new Vector2(
                contentRect.x + contentRect.width * 0.5f + mapOffset.x * pixelsPerMeter,
                contentRect.y + contentRect.height * 0.5f - mapOffset.y * pixelsPerMeter);
        }

        private void DrawNorthMarker(Rect contentRect, float rotationDegrees)
        {
            Vector2 markerCenter = new Vector2(contentRect.xMax - 22f, contentRect.y + 24f);
            Vector2 northEnd = markerCenter + GetNorthDirection(rotationDegrees) * 16f;
            DrawLine(markerCenter, northEnd, 2f, Color.white);
            DrawFilledCircle(northEnd, 3f, Color.white);
            GUI.Label(new Rect(markerCenter.x - 8f, markerCenter.y - 22f, 16f, 16f), "N", GetSmallLabelStyle());
        }

        private void DrawScaleBar(Rect contentRect, float zoom)
        {
            float visibleWidthMeters = MapBaseSpanMeters * Mathf.Clamp(zoom, MinimumZoom, MaximumZoom);
            float scaleMeters = GetNiceScaleDistanceMeters(visibleWidthMeters * 0.25f);
            float pixelsPerMeter = GetPixelsPerMeter(contentRect, zoom);
            float scaleWidthPixels = Mathf.Clamp(scaleMeters * pixelsPerMeter, 32f, contentRect.width * 0.45f);
            float x = contentRect.xMax - scaleWidthPixels - 12f;
            float y = contentRect.yMax - 18f;

            DrawLine(new Vector2(x, y), new Vector2(x + scaleWidthPixels, y), 2f, Color.white);
            DrawLine(new Vector2(x, y - 4f), new Vector2(x, y + 4f), 2f, Color.white);
            DrawLine(new Vector2(x + scaleWidthPixels, y - 4f), new Vector2(x + scaleWidthPixels, y + 4f), 2f, Color.white);
            GUI.Label(new Rect(x, y - 20f, scaleWidthPixels + 20f, 16f), FormatDistance(scaleMeters), GetSmallLabelStyle());
        }

        private Color GetRouteLineColor()
        {
            int colorIndex = Mathf.Clamp(_routeLineColorIndex != null ? _routeLineColorIndex.Value : 0, 0, RoutePlanner.LineColorPresets.Length - 1);
            Color routeColor;
            return TryParseHtmlColor(RoutePlanner.LineColorPresets[colorIndex], out routeColor) ? routeColor : Color.white;
        }

        private void DrawFooter(Rect footerRect)
        {
            float nextZoom;
            float dataBarHeight = GetDataBarHeight();
            Rect dataRect = new Rect(footerRect.x, footerRect.y, footerRect.width, dataBarHeight);
            Rect controlsRect = new Rect(footerRect.x, footerRect.y + dataBarHeight + 2f, footerRect.width, ControlBarHeight);
            Event currentEvent = Event.current;

            DrawRect(dataRect, new Color(0.08f, 0.16f, 0.26f, 0.78f));
            if (_hasTargetState)
            {
                DrawDataBar(dataRect, _targetState);
            }
            else
            {
                GUI.Label(dataRect, Translate("Waiting for flight target", "等待飞行目标"), GetCenterLabelStyle());
            }

            if (currentEvent != null &&
                currentEvent.type == EventType.MouseUp &&
                currentEvent.button == 0 &&
                dataRect.Contains(currentEvent.mousePosition))
            {
                SetConfigValue(_useAlternateSpeedUnit, !_useAlternateSpeedUnit.Value);
                currentEvent.Use();
            }

            GUI.Label(new Rect(controlsRect.x, controlsRect.y + 4f, 86f, controlsRect.height - 8f), Translate("Zoom", "缩放") + " " + GetClampedZoom().ToString("0.0"), GetLabelStyle());
            if (GUI.Button(new Rect(controlsRect.x + 88f, controlsRect.y + 3f, 30f, controlsRect.height - 8f), "-", GetButtonStyle()))
            {
                nextZoom = Mathf.Clamp(_zoom.Value - GetZoomStep(), MinimumZoom, MaximumZoom);
                SetFloatConfigValue(_zoom, nextZoom);
            }

            if (GUI.Button(new Rect(controlsRect.x + 122f, controlsRect.y + 3f, 30f, controlsRect.height - 8f), "+", GetButtonStyle()))
            {
                nextZoom = Mathf.Clamp(_zoom.Value + GetZoomStep(), MinimumZoom, MaximumZoom);
                SetFloatConfigValue(_zoom, nextZoom);
            }

            GUI.Label(new Rect(controlsRect.x + 158f, controlsRect.y + 4f, 44f, controlsRect.height - 8f), Translate("Rot", "旋转"), GetLabelStyle());
            if (GUI.Button(new Rect(controlsRect.x + 204f, controlsRect.y + 3f, 30f, controlsRect.height - 8f), "<", GetButtonStyle()))
            {
                SetFloatConfigValue(_mapRotationDegrees, NormalizeDegrees(_mapRotationDegrees.Value - 15f));
            }

            if (GUI.Button(new Rect(controlsRect.x + 238f, controlsRect.y + 3f, 30f, controlsRect.height - 8f), ">", GetButtonStyle()))
            {
                SetFloatConfigValue(_mapRotationDegrees, NormalizeDegrees(_mapRotationDegrees.Value + 15f));
            }

            if (GUI.Button(new Rect(controlsRect.xMax - 62f, controlsRect.y + 3f, 58f, controlsRect.height - 8f), Translate("Set", "设置"), GetButtonStyle()))
            {
                _showSettingsPage = true;
            }
        }

        private void DrawResizeGrip()
        {
            Rect gripRect = GetResizeGripRect();
            Event currentEvent = Event.current;

            if (_lockPanelPosition.Value)
            {
                _isResizingWindow = false;
                return;
            }

            DrawResizeGripLines(gripRect);

            if (currentEvent == null)
            {
                return;
            }

            if (currentEvent.type == EventType.MouseDown && currentEvent.button == 0 && gripRect.Contains(currentEvent.mousePosition))
            {
                _isResizingWindow = true;
                _resizeStartMousePosition = currentEvent.mousePosition;
                _resizeStartWindowWidth = _windowRect.width;
                _resizeStartWindowHeight = _windowRect.height;
                _resizeStartWindowRight = _windowRect.xMax;
                _resizeStartWindowTop = _windowRect.y;
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && _isResizingWindow)
            {
                float nextWidth = _anchorRight.Value
                    ? _resizeStartWindowWidth + (_resizeStartMousePosition.x - currentEvent.mousePosition.x)
                    : _resizeStartWindowWidth + (currentEvent.mousePosition.x - _resizeStartMousePosition.x);
                float nextHeight = _resizeStartWindowHeight + (currentEvent.mousePosition.y - _resizeStartMousePosition.y);
                SetWindowSizeFromBottomGrip(nextWidth, nextHeight, _resizeStartWindowRight, _resizeStartWindowTop);
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseUp && _isResizingWindow)
            {
                _isResizingWindow = false;
                currentEvent.Use();
            }
        }

        private Rect GetResizeGripRect()
        {
            float x = _anchorRight.Value ? 4f : _windowRect.width - ResizeGripSize - 4f;
            return new Rect(x, _windowRect.height - ResizeGripSize - 4f, ResizeGripSize, ResizeGripSize);
        }

        private void DrawResizeGripLines(Rect gripRect)
        {
            if (_anchorRight.Value)
            {
                DrawLine(new Vector2(gripRect.x + 3f, gripRect.y + 5f), new Vector2(gripRect.xMax - 5f, gripRect.yMax - 3f), 2f, new Color(0.86f, 0.94f, 1f, 0.7f));
                DrawLine(new Vector2(gripRect.x + 3f, gripRect.y + 10f), new Vector2(gripRect.xMax - 10f, gripRect.yMax - 3f), 2f, new Color(0.86f, 0.94f, 1f, 0.55f));
                return;
            }

            DrawLine(new Vector2(gripRect.xMax - 3f, gripRect.y + 5f), new Vector2(gripRect.x + 5f, gripRect.yMax - 3f), 2f, new Color(0.86f, 0.94f, 1f, 0.7f));
            DrawLine(new Vector2(gripRect.xMax - 3f, gripRect.y + 10f), new Vector2(gripRect.x + 10f, gripRect.yMax - 3f), 2f, new Color(0.86f, 0.94f, 1f, 0.55f));
        }

        private void SetWindowSizeFromBottomGrip(float width, float height, float rightEdge, float topEdge)
        {
            _windowRect.width = Mathf.Clamp(width, MinimumWindowWidth, GetMaximumWindowWidth());
            _windowRect.height = Mathf.Clamp(height, MinimumWindowHeight, GetMaximumWindowHeight());
            if (_anchorRight.Value)
            {
                _windowRect.x = rightEdge - _windowRect.width;
            }

            _windowRect.y = topEdge;
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowSize();
            SaveWindowPositionRatio();
        }

        private void DrawNumericSettingRow(Rect settingsRect, float rowY, string label, float value, System.Action decrease, System.Action increase)
        {
            const float buttonWidth = 34f;
            const float buttonGap = 6f;
            float decreaseButtonX = settingsRect.xMax - 12f - buttonWidth * 2f - buttonGap;
            float increaseButtonX = settingsRect.xMax - 12f - buttonWidth;

            GUI.Label(new Rect(settingsRect.x + 12f, rowY, Mathf.Max(96f, decreaseButtonX - settingsRect.x - 18f), 24f), label + " " + FormatNumericSettingValue(value), GetLabelStyle());
            if (GUI.Button(new Rect(decreaseButtonX, rowY, buttonWidth, 24f), "-", GetButtonStyle()))
            {
                decrease();
            }

            if (GUI.Button(new Rect(increaseButtonX, rowY, buttonWidth, 24f), "+", GetButtonStyle()))
            {
                increase();
            }
        }

        private static string FormatNumericSettingValue(float value)
        {
            if (Mathf.Abs(value - Mathf.Round(value)) <= 0.01f)
            {
                return value.ToString("0");
            }

            return value.ToString("0.##");
        }

        private static int GetClampedTextureSize(int textureSize)
        {
            if (textureSize <= 384)
            {
                return 256;
            }

            if (textureSize <= 768)
            {
                return 512;
            }

            return 1024;
        }

        private void DecreaseWidth()
        {
            SetWindowWidth(_windowRect.width - 20f);
        }

        private void IncreaseWidth()
        {
            SetWindowWidth(_windowRect.width + 20f);
        }

        private void DecreaseHeight()
        {
            SetWindowHeight(_windowRect.height - 20f);
        }

        private void IncreaseHeight()
        {
            SetWindowHeight(_windowRect.height + 20f);
        }

        private void DecreaseDataBarHeight()
        {
            SetFloatConfigValue(_dataBarHeight, Mathf.Clamp(_dataBarHeight.Value - 8f, MinimumDataBarHeight, MaximumDataBarHeight));
        }

        private void IncreaseDataBarHeight()
        {
            SetFloatConfigValue(_dataBarHeight, Mathf.Clamp(_dataBarHeight.Value + 8f, MinimumDataBarHeight, MaximumDataBarHeight));
        }

        private void DecreaseEntityMarkerRefreshInterval()
        {
            SetFloatConfigValue(
                _entityMarkerRefreshIntervalSeconds,
                Mathf.Clamp(
                    _entityMarkerRefreshIntervalSeconds.Value - GetEntityMarkerRefreshStep(),
                    MinimumEntityMarkerRefreshIntervalSeconds,
                    MaximumEntityMarkerRefreshIntervalSeconds));
        }

        private void IncreaseEntityMarkerRefreshInterval()
        {
            SetFloatConfigValue(
                _entityMarkerRefreshIntervalSeconds,
                Mathf.Clamp(
                    _entityMarkerRefreshIntervalSeconds.Value + GetEntityMarkerRefreshStep(),
                    MinimumEntityMarkerRefreshIntervalSeconds,
                    MaximumEntityMarkerRefreshIntervalSeconds));
        }

        private float GetEntityMarkerRefreshStep()
        {
            return _entityMarkerRefreshIntervalSeconds.Value <= 1f ? 0.05f : 0.25f;
        }

        private void DecreaseTerrainMapRefreshInterval()
        {
            SetFloatConfigValue(_terrainMapRefreshIntervalSeconds, Mathf.Clamp(_terrainMapRefreshIntervalSeconds.Value - 0.05f, 0.05f, 2f));
        }

        private void IncreaseTerrainMapRefreshInterval()
        {
            SetFloatConfigValue(_terrainMapRefreshIntervalSeconds, Mathf.Clamp(_terrainMapRefreshIntervalSeconds.Value + 0.05f, 0.05f, 2f));
        }

        private void DecreaseTerrainMapBufferMultiplier()
        {
            SetFloatConfigValue(_terrainMapBufferMultiplier, Mathf.Clamp(_terrainMapBufferMultiplier.Value - 0.25f, 1.25f, 3f));
        }

        private void IncreaseTerrainMapBufferMultiplier()
        {
            SetFloatConfigValue(_terrainMapBufferMultiplier, Mathf.Clamp(_terrainMapBufferMultiplier.Value + 0.25f, 1.25f, 3f));
        }

        private void DecreaseTerrainMapEdgeRefreshRatio()
        {
            SetFloatConfigValue(_terrainMapEdgeRefreshRatio, Mathf.Clamp(_terrainMapEdgeRefreshRatio.Value - 0.05f, 0.1f, 0.95f));
        }

        private void IncreaseTerrainMapEdgeRefreshRatio()
        {
            SetFloatConfigValue(_terrainMapEdgeRefreshRatio, Mathf.Clamp(_terrainMapEdgeRefreshRatio.Value + 0.05f, 0.1f, 0.95f));
        }

        private void SetWindowWidth(float width)
        {
            float rightEdge = _windowRect.xMax;
            _windowRect.width = Mathf.Clamp(width, MinimumWindowWidth, GetMaximumWindowWidth());
            if (_anchorRight.Value)
            {
                _windowRect.x = rightEdge - _windowRect.width;
            }

            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowSize();
            SaveWindowPositionRatio();
        }

        private void SetWindowHeight(float height)
        {
            _windowRect.height = Mathf.Clamp(height, MinimumWindowHeight, GetMaximumWindowHeight());
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowSize();
            SaveWindowPositionRatio();
        }

        private void MoveToTopRight()
        {
            _windowRect.x = Mathf.Max(0f, Screen.width - _windowRect.width - 24f);
            _windowRect.y = 24f;
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowPositionRatio();
        }

        private void SaveButtonPositionFromWindow()
        {
            _buttonRect.x = Mathf.Clamp(_windowRect.xMax - ButtonSize, 0f, Mathf.Max(0f, Screen.width - ButtonSize));
            _buttonRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - ButtonSize));
            SaveButtonPositionRatio();
        }

        private void MoveWindowToButton()
        {
            _windowRect.width = Mathf.Clamp(_windowWidth.Value, MinimumWindowWidth, GetMaximumWindowWidth());
            _windowRect.height = Mathf.Clamp(_windowHeight.Value, MinimumWindowHeight, GetMaximumWindowHeight());
            _windowRect.x = _buttonRect.xMax - _windowRect.width;
            _windowRect.y = _buttonRect.y;
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowPositionRatio();
        }

        private void RefreshRectsWhenScreenSizeChanged()
        {
            if (_lastScreenWidth == Screen.width && _lastScreenHeight == Screen.height)
            {
                return;
            }

            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            _windowRect = CreateWindowRect();
            _buttonRect = CreateButtonRect();
        }

        private void SaveWindowPositionRatio()
        {
            SetFloatConfigValue(_windowXRatio, GetXRatio(_windowRect.x, _windowRect.width, _anchorRight.Value));
            SetFloatConfigValue(_windowYRatio, GetYRatio(_windowRect.y, _windowRect.height));
        }

        private void SaveWindowSize()
        {
            SetFloatConfigValue(_windowWidth, _windowRect.width);
            SetFloatConfigValue(_windowHeight, _windowRect.height);
        }

        private void SaveButtonPositionRatio()
        {
            SetFloatConfigValue(_buttonXRatio, GetXRatio(_buttonRect.x, _buttonRect.width));
            SetFloatConfigValue(_buttonYRatio, GetYRatio(_buttonRect.y, _buttonRect.height));
        }

        private float GetPixelsPerMeter(Rect contentRect, float zoom)
        {
            return contentRect.width / (MapBaseSpanMeters * Mathf.Clamp(zoom, MinimumZoom, MaximumZoom));
        }

        private float GetClampedMapRotationDegrees()
        {
            return NormalizeDegrees(_mapRotationDegrees != null ? _mapRotationDegrees.Value : 0f);
        }

        private static Vector2 RotateWorldOffset(Vector3 worldOffset, float rotationDegrees)
        {
            float angleRadians = -rotationDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(angleRadians);
            float sine = Mathf.Sin(angleRadians);
            return new Vector2(
                worldOffset.x * cosine - worldOffset.z * sine,
                worldOffset.x * sine + worldOffset.z * cosine);
        }

        private static Vector2 GetNorthDirection(float rotationDegrees)
        {
            Vector2 northOffset = RotateWorldOffset(Vector3.forward, rotationDegrees);
            return new Vector2(northOffset.x, -northOffset.y).normalized;
        }

        private static float NormalizeDegrees(float degrees)
        {
            float normalizedDegrees = degrees % 360f;
            return normalizedDegrees < 0f ? normalizedDegrees + 360f : normalizedDegrees;
        }

        private static float GetNiceScaleDistanceMeters(float targetMeters)
        {
            if (targetMeters <= 0f)
            {
                return 10f;
            }

            float magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(targetMeters)));
            float normalized = targetMeters / magnitude;
            if (normalized >= 5f)
            {
                return 5f * magnitude;
            }

            if (normalized >= 2f)
            {
                return 2f * magnitude;
            }

            return magnitude;
        }

        private static string FormatDistance(float meters)
        {
            if (meters >= 1000f)
            {
                return (meters / 1000f).ToString("0.#") + " km";
            }

            return meters.ToString("0") + " m";
        }

        private float GetZoomStep()
        {
            float clampedZoom = GetClampedZoom();
            if (clampedZoom < 2f)
            {
                return 0.25f;
            }

            if (clampedZoom < 20f)
            {
                return 1f;
            }

            return 5f;
        }

        private float GetClampedZoom()
        {
            return Mathf.Clamp(_zoom.Value, MinimumZoom, MaximumZoom);
        }

        private Rect CreateWindowRect()
        {
            float width = Mathf.Clamp(_windowWidth.Value, MinimumWindowWidth, GetMaximumWindowWidth());
            float height = Mathf.Clamp(_windowHeight.Value, MinimumWindowHeight, GetMaximumWindowHeight());
            return ClampWindowRectToScreen(new Rect(
                GetXFromRatio(_windowXRatio.Value, width, _anchorRight.Value),
                GetYFromRatio(_windowYRatio.Value, height),
                width,
                height));
        }

        private Rect CreateButtonRect()
        {
            return ClampButtonRectToScreen(new Rect(
                GetXFromRatio(_buttonXRatio.Value, ButtonSize),
                GetYFromRatio(_buttonYRatio.Value, ButtonSize),
                ButtonSize,
                ButtonSize));
        }

        private static Rect ClampWindowRectToScreen(Rect rect)
        {
            rect.width = Mathf.Clamp(rect.width, MinimumWindowWidth, GetMaximumWindowWidth());
            rect.height = Mathf.Clamp(rect.height, MinimumWindowHeight, GetMaximumWindowHeight());
            rect.x = Mathf.Clamp(rect.x, 0f, Mathf.Max(0f, Screen.width - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, Screen.height - rect.height));
            return rect;
        }

        private static float GetMaximumWindowWidth()
        {
            return Mathf.Max(MinimumWindowWidth, Screen.width);
        }

        private static float GetMaximumWindowHeight()
        {
            return Mathf.Max(MinimumWindowHeight, Screen.height);
        }

        private static Rect ClampButtonRectToScreen(Rect rect)
        {
            rect.width = ButtonSize;
            rect.height = ButtonSize;
            rect.x = Mathf.Clamp(rect.x, 0f, Mathf.Max(0f, Screen.width - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, Screen.height - rect.height));
            return rect;
        }

        private static bool HasRectMoved(Rect previousRect, Rect currentRect)
        {
            return Mathf.Abs(previousRect.x - currentRect.x) > 0.5f ||
                   Mathf.Abs(previousRect.y - currentRect.y) > 0.5f;
        }

        private float GetFooterHeight()
        {
            return GetDataBarHeight() + ControlBarHeight + 4f;
        }

        private float GetDataBarHeight()
        {
            return Mathf.Clamp(_dataBarHeight.Value, MinimumDataBarHeight, MaximumDataBarHeight);
        }

        private static float GetXFromRatio(float ratio, float width, bool anchorRight)
        {
            float availableWidth = Mathf.Max(0f, Screen.width - width);
            if (anchorRight)
            {
                return availableWidth - Mathf.Clamp01(ratio) * availableWidth;
            }

            return Mathf.Clamp01(ratio) * availableWidth;
        }

        private static float GetXFromRatio(float ratio, float width)
        {
            return GetXFromRatio(ratio, width, false);
        }

        private static float GetYFromRatio(float ratio, float height)
        {
            return Mathf.Clamp01(ratio) * Mathf.Max(0f, Screen.height - height);
        }

        private static float GetXRatio(float x, float width, bool anchorRight)
        {
            float availableWidth = Mathf.Max(1f, Screen.width - width);
            if (anchorRight)
            {
                return Mathf.Clamp01((Screen.width - x - width) / availableWidth);
            }

            return Mathf.Clamp01(x / availableWidth);
        }

        private static float GetXRatio(float x, float width)
        {
            return GetXRatio(x, width, false);
        }

        private static float GetYRatio(float y, float height)
        {
            float availableHeight = Mathf.Max(1f, Screen.height - height);
            return Mathf.Clamp01(y / availableHeight);
        }

        private static Color ColorFromHex(byte red, byte green, byte blue, float alpha)
        {
            return new Color(red / 255f, green / 255f, blue / 255f, alpha);
        }

        private static bool TryParseHtmlColor(string htmlColor, out Color color)
        {
            byte red;
            byte green;
            byte blue;
            byte alpha;
            string colorText = htmlColor;

            color = Color.white;
            if (string.IsNullOrEmpty(colorText))
            {
                return false;
            }

            if (colorText.StartsWith("#", StringComparison.Ordinal))
            {
                colorText = colorText.Substring(1);
            }

            if (colorText.Length != 6 && colorText.Length != 8)
            {
                return false;
            }

            if (!TryParseHexByte(colorText.Substring(0, 2), out red) ||
                !TryParseHexByte(colorText.Substring(2, 2), out green) ||
                !TryParseHexByte(colorText.Substring(4, 2), out blue))
            {
                return false;
            }

            alpha = 255;
            if (colorText.Length == 8 && !TryParseHexByte(colorText.Substring(6, 2), out alpha))
            {
                return false;
            }

            color = new Color(red / 255f, green / 255f, blue / 255f, alpha / 255f);
            return true;
        }

        private static bool TryParseHexByte(string text, out byte value)
        {
            return byte.TryParse(
                text,
                System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture,
                out value);
        }

        private static string GetNextMarkerColor(string currentColor)
        {
            int currentIndex = GetMarkerColorPresetIndex(currentColor);
            return MarkerColorPresets[(currentIndex + 1) % MarkerColorPresets.Length];
        }

        private static int GetMarkerColorPresetIndex(string currentColor)
        {
            for (int index = 0; index < MarkerColorPresets.Length; index++)
            {
                if (string.Equals(currentColor, MarkerColorPresets[index], StringComparison.OrdinalIgnoreCase))
                {
                    return index;
                }
            }

            return -1;
        }

        private bool IsChinese()
        {
            return _language == null ||
                   string.IsNullOrEmpty(_language.Value) ||
                   _language.Value == "zh-CN";
        }

        private string Translate(string englishText, string chineseText)
        {
            return IsChinese() ? chineseText : englishText;
        }

        private void SetFloatConfigValue(ConfigEntry<float> configEntry, float value)
        {
            if (Mathf.Abs(configEntry.Value - value) <= 0.01f)
            {
                return;
            }

            configEntry.Value = value;
            RequestConfigSave();
        }

        private void SetConfigValue<T>(ConfigEntry<T> configEntry, T value)
        {
            if (EqualityComparer<T>.Default.Equals(configEntry.Value, value))
            {
                return;
            }

            configEntry.Value = value;
            RequestConfigSave();
        }

        private void RequestConfigSave()
        {
            if (_requestConfigSave != null)
            {
                _requestConfigSave();
            }
        }

        private void OpenLargeMap()
        {
            if (_openLargeMap != null)
            {
                _openLargeMap();
            }
        }

    }
}

