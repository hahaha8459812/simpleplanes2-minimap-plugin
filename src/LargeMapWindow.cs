using BepInEx.Configuration;
using BepInEx.Logging;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class LargeMapWindow
    {
        private const int WindowId = 620205;
        private const float HeaderHeight = 32f;
        private const float FooterHeight = 48f;
        private const float SidebarWidth = 190f;
        private const float MinimumWindowWidth = 560f;
        private const float MinimumWindowHeight = 360f;
        private const float ResizeGripSize = 18f;
        private const float MinimumZoom = 0.05f;
        private const float MaximumZoom = 1000f;
        private const float MinimumRenderScale = 0.25f;
        private const float MaximumRenderScale = 2f;
        private const float MinimumIconRefreshIntervalSeconds = 0.05f;
        private const float MaximumIconRefreshIntervalSeconds = 60f;
        private const float MapBaseSpanMeters = 120f;
        private const float BaseMapRefreshIntervalSeconds = 0.1f;
        private const float CapturePositionToleranceMeters = 0.5f;
        private const float CaptureZoomTolerance = 0.001f;
        private const float CaptureRotationToleranceDegrees = 0.1f;
        private const float CenterSaveIntervalSeconds = 0.5f;
        private readonly ConfigEntry<float> _windowXRatio;
        private readonly ConfigEntry<float> _windowYRatio;
        private readonly ConfigEntry<float> _windowWidth;
        private readonly ConfigEntry<float> _windowHeight;
        private readonly ConfigEntry<float> _zoomConfig;
        private readonly ConfigEntry<float> _renderScale;
        private readonly ConfigEntry<float> _rotationDegrees;
        private readonly ConfigEntry<bool> _hasSavedCenter;
        private readonly ConfigEntry<float> _centerX;
        private readonly ConfigEntry<float> _centerY;
        private readonly ConfigEntry<float> _centerZ;
        private readonly ConfigEntry<int> _routeLineColorIndex;
        private readonly ConfigEntry<float> _iconRefreshIntervalSeconds;
        private readonly ConfigEntry<bool> _excludeEntitiesFromBaseMap;
        private readonly ConfigEntry<bool> _showGrid;
        private readonly ConfigEntry<bool> _showPlayerMarker;
        private readonly ConfigEntry<bool> _showIcons;
        private readonly ConfigEntry<bool> _showAircraftCarriers;
        private readonly ConfigEntry<bool> _showStaticEntities;
        private readonly ConfigEntry<bool> _showRoadVehicles;
        private readonly ConfigEntry<bool> _showHarborSubmarines;
        private readonly ConfigEntry<string> _aircraftCarrierColor;
        private readonly ConfigEntry<string> _staticEntityColor;
        private readonly ConfigEntry<string> _roadVehicleColor;
        private readonly ConfigEntry<string> _harborSubmarineColor;
        private readonly ConfigEntry<string> _language;
        private readonly RoutePlanner _routePlanner;
        private readonly Action _requestConfigSave;
        private readonly TerrainMapCapture _mapCapture;
        private readonly WorldEntityLocator _entityLocator;
        private Rect _windowRect;
        private RenderTexture _mapTexture;
        private MapTextureFrame _mapFrame;
        private MinimapTargetState _lastTargetState;
        private MapEntityMarker[] _entityMarkers = new MapEntityMarker[0];
        private Texture2D _pixelTexture;
        private GUIStyle _windowStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _smallLabelStyle;
        private Vector3 _centerPosition;
        private float _zoom = 20f;
        private bool _isOpen;
        private bool _hasCenterPosition;
        private bool _isKeyboardActive;
        private bool _isResizingWindow;
        private Vector2 _resizeStartMousePosition;
        private float _resizeStartWindowWidth;
        private float _resizeStartWindowHeight;
        private float _contentWidth;
        private float _contentHeight;
        private float _lastCaptureZoom;
        private float _lastCaptureRotationDegrees;
        private float _lastCaptureRenderScale;
        private Vector3 _lastCaptureCenterPosition;
        private bool _hasCaptureState;
        private float _nextBaseMapRenderTime;
        private float _nextCenterSaveTime;
        private bool _isCenterSavePending;
        private int _renderCount;
        private bool _isRouteEditMode;

        public LargeMapWindow(
            ManualLogSource logger,
            ConfigEntry<float> windowXRatio,
            ConfigEntry<float> windowYRatio,
            ConfigEntry<float> windowWidth,
            ConfigEntry<float> windowHeight,
            ConfigEntry<float> zoomConfig,
            ConfigEntry<float> renderScale,
            ConfigEntry<float> rotationDegrees,
            ConfigEntry<bool> hasSavedCenter,
            ConfigEntry<float> centerX,
            ConfigEntry<float> centerY,
            ConfigEntry<float> centerZ,
            ConfigEntry<int> routeLineColorIndex,
            ConfigEntry<float> iconRefreshIntervalSeconds,
            ConfigEntry<bool> excludeEntitiesFromBaseMap,
            ConfigEntry<bool> showGrid,
            ConfigEntry<bool> showPlayerMarker,
            ConfigEntry<bool> showIcons,
            ConfigEntry<bool> showAircraftCarriers,
            ConfigEntry<bool> showStaticEntities,
            ConfigEntry<bool> showRoadVehicles,
            ConfigEntry<bool> showHarborSubmarines,
            ConfigEntry<string> aircraftCarrierColor,
            ConfigEntry<string> staticEntityColor,
            ConfigEntry<string> roadVehicleColor,
            ConfigEntry<string> harborSubmarineColor,
            ConfigEntry<string> language,
            RoutePlanner routePlanner,
            Action requestConfigSave)
        {
            _windowXRatio = windowXRatio;
            _windowYRatio = windowYRatio;
            _windowWidth = windowWidth;
            _windowHeight = windowHeight;
            _zoomConfig = zoomConfig;
            _renderScale = renderScale;
            _rotationDegrees = rotationDegrees;
            _hasSavedCenter = hasSavedCenter;
            _centerX = centerX;
            _centerY = centerY;
            _centerZ = centerZ;
            _routeLineColorIndex = routeLineColorIndex;
            _iconRefreshIntervalSeconds = iconRefreshIntervalSeconds;
            _excludeEntitiesFromBaseMap = excludeEntitiesFromBaseMap;
            _showGrid = showGrid;
            _showPlayerMarker = showPlayerMarker;
            _showIcons = showIcons;
            _showAircraftCarriers = showAircraftCarriers;
            _showStaticEntities = showStaticEntities;
            _showRoadVehicles = showRoadVehicles;
            _showHarborSubmarines = showHarborSubmarines;
            _aircraftCarrierColor = aircraftCarrierColor;
            _staticEntityColor = staticEntityColor;
            _roadVehicleColor = roadVehicleColor;
            _harborSubmarineColor = harborSubmarineColor;
            _language = language;
            _routePlanner = routePlanner;
            _requestConfigSave = requestConfigSave;
            _mapCapture = new TerrainMapCapture(logger, "SimplePlanes2LargeMapCamera");
            _entityLocator = new WorldEntityLocator(logger);
            _zoom = Mathf.Clamp(_zoomConfig.Value, MinimumZoom, MaximumZoom);
            LoadSavedCenterFromConfig();
            _windowRect = CreateWindowRect();
        }

        public bool IsOpen
        {
            get { return _isOpen; }
        }

        public void Open(MinimapTargetState targetState)
        {
            _isOpen = true;
            _zoom = Mathf.Clamp(_zoomConfig.Value, MinimumZoom, MaximumZoom);
            if (_hasSavedCenter.Value)
            {
                LoadSavedCenterFromConfig();
            }
            else if (targetState.HasFocusPosition)
            {
                _centerPosition = targetState.FocusPosition;
                _hasCenterPosition = true;
                SaveCenterPosition();
                _lastTargetState = targetState;
            }
            _windowRect = ClampWindowRectToScreen(_windowRect);
        }

        public void ReloadLayoutFromConfig()
        {
            _zoom = Mathf.Clamp(_zoomConfig.Value, MinimumZoom, MaximumZoom);
            LoadSavedCenterFromConfig();
            _windowRect = CreateWindowRect();
        }

        public void Update(MinimapTargetState targetState)
        {
            if (!_isOpen)
            {
                InputCapture.SetLargeMapKeyboardActive(false);
                _entityMarkers = new MapEntityMarker[0];
                return;
            }

            if (targetState.HasFocusPosition)
            {
                _lastTargetState = targetState;
                if (!_hasCenterPosition)
                {
                    _centerPosition = targetState.FocusPosition;
                    _hasCenterPosition = true;
                }
            }

            UpdateEntityMarkers();
            UpdateKeyboardNavigation();
            SavePendingCenterPositionIfDue();
            UpdateRealtimeMap();
            InputCapture.SetLargeMapKeyboardActive(_isKeyboardActive);
        }

        private void UpdateEntityMarkers()
        {
            if (!_showIcons.Value || !ShouldScanAnyEntityKind())
            {
                _entityMarkers = new MapEntityMarker[0];
                return;
            }

            _entityLocator.Update(_iconRefreshIntervalSeconds.Value);
            _entityMarkers = _entityLocator.CurrentMarkers;
        }

        private bool ShouldScanAnyEntityKind()
        {
            return _showAircraftCarriers.Value ||
                   _showStaticEntities.Value ||
                   _showRoadVehicles.Value ||
                   _showHarborSubmarines.Value;
        }

        public void Draw()
        {
            Rect previousRect;

            if (!_isOpen)
            {
                return;
            }

            _windowRect = ClampWindowRectToScreen(_windowRect);
            previousRect = _windowRect;
            _windowRect = GUI.Window(WindowId, _windowRect, DrawWindowContents, GUIContent.none, GetWindowStyle());
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowLayoutIfChanged(previousRect, _windowRect);
        }

        public void Dispose()
        {
            Close();
            _mapCapture.Dispose();
        }

        public void Close()
        {
            if (!_isOpen)
            {
                InputCapture.SetLargeMapKeyboardActive(false);
                ReleaseMapTexture();
                _entityMarkers = new MapEntityMarker[0];
                return;
            }

            SavePendingCenterPosition();
            _isOpen = false;
            _isKeyboardActive = false;
            InputCapture.SetLargeMapKeyboardActive(false);
            ReleaseMapTexture();
            _entityMarkers = new MapEntityMarker[0];
        }

        private void DrawWindowContents(int windowId)
        {
            Rect headerRect = new Rect(0f, 0f, _windowRect.width, HeaderHeight);
            Rect contentRect = new Rect(8f, HeaderHeight + 6f, _windowRect.width - SidebarWidth - 18f, _windowRect.height - HeaderHeight - FooterHeight - 16f);
            Rect sidebarRect = new Rect(contentRect.xMax + 8f, HeaderHeight + 6f, SidebarWidth - 8f, contentRect.height);
            Rect footerRect = new Rect(8f, _windowRect.height - FooterHeight - 6f, _windowRect.width - 16f, FooterHeight);
            Event currentEvent = Event.current;

            DrawRect(new Rect(0f, 0f, _windowRect.width, _windowRect.height), ColorFromHex(0x20, 0x49, 0x83, 1f));
            DrawRect(new Rect(4f, 4f, _windowRect.width - 8f, _windowRect.height - 8f), ColorFromHex(0x18, 0x3a, 0x70, 0.98f));
            DrawRect(headerRect, ColorFromHex(0x28, 0x59, 0x9e, 0.96f));
            GUI.Label(new Rect(12f, 2f, _windowRect.width - 220f, HeaderHeight - 4f), Translate("Large Map", "大地图"), GetTitleStyle());

            if (GUI.Button(new Rect(_windowRect.width - 172f, 5f, 58f, 22f), Translate("Player", "玩家"), GetButtonStyle()))
            {
                MoveToPlayer();
            }

            if (GUI.Button(new Rect(_windowRect.width - 56f, 5f, 44f, 22f), "X", GetButtonStyle()))
            {
                Close();
                currentEvent.Use();
                return;
            }

            DrawLargeMapContent(contentRect);
            DrawSidebar(sidebarRect);
            DrawFooter(footerRect);
            HandleMouseInput(currentEvent, contentRect);
            DrawResizeGrip();
            GUI.DragWindow(headerRect);
            _isKeyboardActive = IsMouseInsideWindow(currentEvent) || _isResizingWindow;
            InputCapture.SetPointerOverMinimap(InputCapture.PointerOverMinimap || _isKeyboardActive);
        }

        private void DrawLargeMapContent(Rect contentRect)
        {
            _contentWidth = contentRect.width;
            _contentHeight = contentRect.height;
            DrawRect(contentRect, new Color(0.02f, 0.08f, 0.12f, 1f));
            if (_mapFrame.IsValid)
            {
                GUI.DrawTextureWithTexCoords(contentRect, _mapFrame.Texture, GetLargeMapTexCoords());
            }

            if (_showGrid.Value)
            {
                DrawGrid(contentRect);
            }

            DrawRouteLine(contentRect);

            if (_showIcons.Value)
            {
                DrawEntityMarkers(contentRect);
            }

            if (_showPlayerMarker.Value && _lastTargetState.HasFocusPosition)
            {
                DrawPlayerMarker(contentRect);
            }

            DrawNorthMarker(contentRect, GetClampedRotationDegrees());
            DrawScaleBar(contentRect);

            DrawRect(new Rect(contentRect.x, contentRect.y, contentRect.width, 1f), new Color(0.55f, 0.75f, 0.8f, 0.75f));
            DrawRect(new Rect(contentRect.x, contentRect.yMax - 1f, contentRect.width, 1f), new Color(0f, 0f, 0f, 0.75f));
            DrawRect(new Rect(contentRect.x, contentRect.y, 1f, contentRect.height), new Color(0.55f, 0.75f, 0.8f, 0.75f));
            DrawRect(new Rect(contentRect.xMax - 1f, contentRect.y, 1f, contentRect.height), new Color(0f, 0f, 0f, 0.75f));
        }

        private void DrawSidebar(Rect sidebarRect)
        {
            float rowY = sidebarRect.y + 4f;

            DrawRect(sidebarRect, new Color(0.08f, 0.16f, 0.26f, 0.78f));
            SetConfigValue(_showGrid, GUI.Toggle(new Rect(sidebarRect.x + 8f, rowY, sidebarRect.width - 16f, 22f), _showGrid.Value, Translate("Grid", "网格"), GetToggleStyle()));
            rowY += 26f;
            SetConfigValue(_showPlayerMarker, GUI.Toggle(new Rect(sidebarRect.x + 8f, rowY, sidebarRect.width - 16f, 22f), _showPlayerMarker.Value, Translate("Player marker", "玩家标记"), GetToggleStyle()));
            rowY += 26f;
            SetConfigValue(_excludeEntitiesFromBaseMap, GUI.Toggle(new Rect(sidebarRect.x + 8f, rowY, sidebarRect.width - 16f, 22f), _excludeEntitiesFromBaseMap.Value, Translate("Exclude models", "底图排除模型"), GetToggleStyle()));
            rowY += 32f;
            SetConfigValue(_showIcons, GUI.Toggle(new Rect(sidebarRect.x + 8f, rowY, sidebarRect.width - 16f, 22f), _showIcons.Value, Translate("Icons", "图标"), GetToggleStyle()));
            rowY += 26f;
            SetConfigValue(_showAircraftCarriers, GUI.Toggle(new Rect(sidebarRect.x + 18f, rowY, sidebarRect.width - 26f, 22f), _showAircraftCarriers.Value, Translate("Carriers", "航母"), GetToggleStyle()));
            rowY += 24f;
            SetConfigValue(_showStaticEntities, GUI.Toggle(new Rect(sidebarRect.x + 18f, rowY, sidebarRect.width - 26f, 22f), _showStaticEntities.Value, Translate("Static", "静态实体"), GetToggleStyle()));
            rowY += 24f;
            SetConfigValue(_showRoadVehicles, GUI.Toggle(new Rect(sidebarRect.x + 18f, rowY, sidebarRect.width - 26f, 22f), _showRoadVehicles.Value, Translate("Road cars", "道路车辆"), GetToggleStyle()));
            rowY += 24f;
            SetConfigValue(_showHarborSubmarines, GUI.Toggle(new Rect(sidebarRect.x + 18f, rowY, sidebarRect.width - 26f, 22f), _showHarborSubmarines.Value, Translate("Submarine", "海港潜艇"), GetToggleStyle()));
            rowY += 34f;

            DrawSidebarStepperRow(
                sidebarRect,
                rowY,
                Translate("Render scale", "渲染倍率") + " " + FormatNumber(GetClampedRenderScale()),
                DecreaseRenderScale,
                IncreaseRenderScale);
            rowY += 34f;

            DrawSidebarStepperRow(
                sidebarRect,
                rowY,
                Translate("Rotation", "旋转") + " " + FormatNumber(GetClampedRotationDegrees()),
                RotateCounterclockwise,
                RotateClockwise);
            rowY += 34f;

            DrawSidebarStepperRow(
                sidebarRect,
                rowY,
                Translate("Icon refresh", "图标刷新") + " " + FormatNumber(_iconRefreshIntervalSeconds.Value),
                DecreaseIconRefreshInterval,
                IncreaseIconRefreshInterval);
            rowY += 34f;
            DrawRouteSection(sidebarRect, rowY);
        }

        private void DrawSidebarStepperRow(Rect sidebarRect, float rowY, string label, Action decrease, Action increase)
        {
            const float buttonWidth = 28f;
            const float buttonGap = 4f;
            float rightPadding = 8f;
            float decreaseButtonX = sidebarRect.xMax - rightPadding - buttonWidth * 2f - buttonGap;
            float increaseButtonX = sidebarRect.xMax - rightPadding - buttonWidth;
            float labelWidth = Mathf.Max(40f, decreaseButtonX - sidebarRect.x - 12f);

            GUI.Label(new Rect(sidebarRect.x + 8f, rowY, labelWidth, 22f), label, GetSmallLabelStyle());
            if (GUI.Button(new Rect(decreaseButtonX, rowY, buttonWidth, 22f), "-", GetButtonStyle()))
            {
                decrease();
            }

            if (GUI.Button(new Rect(increaseButtonX, rowY, buttonWidth, 22f), "+", GetButtonStyle()))
            {
                increase();
            }
        }

        private void DecreaseRenderScale()
        {
            SetFloatConfigValue(_renderScale, Mathf.Clamp(_renderScale.Value - 0.25f, MinimumRenderScale, MaximumRenderScale));
        }

        private void IncreaseRenderScale()
        {
            SetFloatConfigValue(_renderScale, Mathf.Clamp(_renderScale.Value + 0.25f, MinimumRenderScale, MaximumRenderScale));
        }

        private void RotateCounterclockwise()
        {
            SetFloatConfigValue(_rotationDegrees, NormalizeDegrees(_rotationDegrees.Value - 15f));
        }

        private void RotateClockwise()
        {
            SetFloatConfigValue(_rotationDegrees, NormalizeDegrees(_rotationDegrees.Value + 15f));
        }

        private void DecreaseIconRefreshInterval()
        {
            SetFloatConfigValue(
                _iconRefreshIntervalSeconds,
                Mathf.Clamp(
                    _iconRefreshIntervalSeconds.Value - GetIconRefreshStep(),
                    MinimumIconRefreshIntervalSeconds,
                    MaximumIconRefreshIntervalSeconds));
        }

        private void IncreaseIconRefreshInterval()
        {
            SetFloatConfigValue(
                _iconRefreshIntervalSeconds,
                Mathf.Clamp(
                    _iconRefreshIntervalSeconds.Value + GetIconRefreshStep(),
                    MinimumIconRefreshIntervalSeconds,
                    MaximumIconRefreshIntervalSeconds));
        }

        private void DrawFooter(Rect footerRect)
        {
            DrawRect(footerRect, new Color(0.08f, 0.16f, 0.26f, 0.78f));
            GUI.Label(
                new Rect(footerRect.x + 8f, footerRect.y + 4f, footerRect.width - 16f, 18f),
                string.Format(
                    "Zoom {0:0.##}  Scale {1:0.##}  Render {2}  X:{3:0} Z:{4:0}",
                    _zoom,
                    GetClampedRenderScale(),
                    _renderCount,
                    _centerPosition.x,
                    _centerPosition.z),
                GetSmallLabelStyle());
            GUI.Label(
                new Rect(footerRect.x + 8f, footerRect.y + 24f, footerRect.width - 16f, 18f),
                FormatRouteDistanceSummary(),
                GetSmallLabelStyle());
        }

        private void HandleMouseInput(Event currentEvent, Rect contentRect)
        {
            if (currentEvent == null || !contentRect.Contains(currentEvent.mousePosition))
            {
                return;
            }

            if (currentEvent.type == EventType.ScrollWheel)
            {
                float zoomFactor = currentEvent.delta.y > 0f ? 1.15f : 1f / 1.15f;
                _zoom = Mathf.Clamp(_zoom * zoomFactor, MinimumZoom, MaximumZoom);
                SetFloatConfigValue(_zoomConfig, _zoom);
                currentEvent.Use();
                return;
            }

            if (_isRouteEditMode && currentEvent.type == EventType.MouseDown && currentEvent.button == 0)
            {
                AddRouteWaypointFromMap(contentRect, currentEvent.mousePosition);
                currentEvent.Use();
            }
        }

        private void DrawResizeGrip()
        {
            Rect gripRect = new Rect(_windowRect.width - ResizeGripSize - 6f, _windowRect.height - ResizeGripSize - 6f, ResizeGripSize, ResizeGripSize);
            Event currentEvent = Event.current;

            DrawRect(new Rect(gripRect.x + 4f, gripRect.yMax - 4f, gripRect.width - 4f, 2f), new Color(0.86f, 0.94f, 1f, 0.7f));
            DrawRect(new Rect(gripRect.xMax - 4f, gripRect.y + 4f, 2f, gripRect.height - 4f), new Color(0.86f, 0.94f, 1f, 0.7f));
            DrawRect(new Rect(gripRect.x + 8f, gripRect.yMax - 9f, gripRect.width - 8f, 2f), new Color(0.86f, 0.94f, 1f, 0.5f));
            DrawRect(new Rect(gripRect.xMax - 9f, gripRect.y + 8f, 2f, gripRect.height - 8f), new Color(0.86f, 0.94f, 1f, 0.5f));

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
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseDrag && _isResizingWindow)
            {
                SetWindowSize(
                    _resizeStartWindowWidth + currentEvent.mousePosition.x - _resizeStartMousePosition.x,
                    _resizeStartWindowHeight + currentEvent.mousePosition.y - _resizeStartMousePosition.y);
                currentEvent.Use();
                return;
            }

            if (currentEvent.type == EventType.MouseUp && _isResizingWindow)
            {
                _isResizingWindow = false;
                currentEvent.Use();
            }
        }

        private void UpdateKeyboardNavigation()
        {
            float panDistance;
            Vector3 previousCenterPosition;

            if (!_isKeyboardActive || !_hasCenterPosition)
            {
                return;
            }

            previousCenterPosition = _centerPosition;
            panDistance = GetVisibleWidthMeters() * 0.65f * Time.unscaledDeltaTime;
            InputCapture.BeginInternalInputRead();
            try
            {
                Vector2 mapOffset = Vector2.zero;
                if (Input.GetKey(KeyCode.W))
                {
                    mapOffset.y += panDistance;
                }

                if (Input.GetKey(KeyCode.S))
                {
                    mapOffset.y -= panDistance;
                }

                if (Input.GetKey(KeyCode.A))
                {
                    mapOffset.x -= panDistance;
                }

                if (Input.GetKey(KeyCode.D))
                {
                    mapOffset.x += panDistance;
                }

                if (mapOffset.sqrMagnitude > 0f)
                {
                    Vector2 worldOffset = UnrotateMapOffset(mapOffset, GetClampedRotationDegrees());
                    _centerPosition.x += worldOffset.x;
                    _centerPosition.z += worldOffset.y;
                }
            }
            finally
            {
                InputCapture.EndInternalInputRead();
            }

            if (Vector3.Distance(previousCenterPosition, _centerPosition) > 0.01f)
            {
                RequestCenterSave();
            }
        }

        private void UpdateRealtimeMap()
        {
            if (!ShouldCaptureMap())
            {
                return;
            }

            CaptureMap();
        }

        private bool ShouldCaptureMap()
        {
            int textureWidth;
            int textureHeight;
            float renderScale;
            float rotationDegrees;
            bool captureSettingsChanged;

            if (!_hasCenterPosition || _contentWidth <= 1f || _contentHeight <= 1f)
            {
                return false;
            }

            renderScale = GetClampedRenderScale();
            rotationDegrees = GetClampedRotationDegrees();
            textureWidth = GetCaptureTextureWidth(renderScale);
            textureHeight = GetCaptureTextureHeight(renderScale);

            if (!_mapFrame.IsValid || _mapTexture == null || _mapTexture.width != textureWidth || _mapTexture.height != textureHeight)
            {
                return true;
            }

            captureSettingsChanged =
                Mathf.Abs(_lastCaptureZoom - _zoom) > CaptureZoomTolerance ||
                Mathf.Abs(_lastCaptureRenderScale - renderScale) > CaptureZoomTolerance ||
                Mathf.Abs(Mathf.DeltaAngle(_lastCaptureRotationDegrees, rotationDegrees)) > CaptureRotationToleranceDegrees;
            if (captureSettingsChanged)
            {
                return true;
            }

            if (!_hasCaptureState)
            {
                return true;
            }

            if (Vector3.Distance(_lastCaptureCenterPosition, _centerPosition) <= CapturePositionToleranceMeters)
            {
                return false;
            }

            return Time.unscaledTime >= _nextBaseMapRenderTime;
        }

        private void CaptureMap()
        {
            int textureWidth;
            int textureHeight;
            float renderScale;
            float rotationDegrees;

            renderScale = GetClampedRenderScale();
            rotationDegrees = GetClampedRotationDegrees();
            textureWidth = GetCaptureTextureWidth(renderScale);
            textureHeight = GetCaptureTextureHeight(renderScale);
            EnsureMapTexture(textureWidth, textureHeight);
            _mapFrame = _mapCapture.Capture(
                _mapTexture,
                _centerPosition,
                GetVisibleWidthMeters(),
                GetVisibleHeightMeters(_contentWidth, _contentHeight),
                rotationDegrees,
                _excludeEntitiesFromBaseMap.Value);
            _lastCaptureCenterPosition = _centerPosition;
            _lastCaptureZoom = _zoom;
            _lastCaptureRotationDegrees = rotationDegrees;
            _lastCaptureRenderScale = renderScale;
            _hasCaptureState = true;
            _nextBaseMapRenderTime = Time.unscaledTime + BaseMapRefreshIntervalSeconds;
            _renderCount++;
        }

        private int GetCaptureTextureWidth(float renderScale)
        {
            return Mathf.Clamp(Mathf.RoundToInt(_contentWidth * renderScale), 128, 4096);
        }

        private int GetCaptureTextureHeight(float renderScale)
        {
            return Mathf.Clamp(Mathf.RoundToInt(_contentHeight * renderScale), 128, 4096);
        }

        private void EnsureMapTexture(int textureWidth, int textureHeight)
        {
            if (_mapTexture != null && _mapTexture.width == textureWidth && _mapTexture.height == textureHeight)
            {
                return;
            }

            ReleaseMapTexture();
            _mapTexture = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32);
            _mapTexture.name = "SimplePlanes2LargeMapTexture";
            _mapTexture.filterMode = FilterMode.Bilinear;
            _mapTexture.wrapMode = TextureWrapMode.Clamp;
            _mapTexture.Create();
        }

        private void ReleaseMapTexture()
        {
            if (_mapTexture == null)
            {
                return;
            }

            _mapTexture.Release();
            UnityEngine.Object.Destroy(_mapTexture);
            _mapTexture = null;
            _mapFrame = new MapTextureFrame();
        }

        private void MoveToPlayer()
        {
            if (!_lastTargetState.HasFocusPosition)
            {
                return;
            }

            _centerPosition = _lastTargetState.FocusPosition;
            _hasCenterPosition = true;
            SaveCenterPosition();
        }

        private Rect GetLargeMapTexCoords()
        {
            float visibleWidthMeters = GetVisibleWidthMeters();
            float visibleHeightMeters = visibleWidthMeters * Mathf.Max(0.01f, _mapFrame.GetHeightMeters() / _mapFrame.GetWidthMeters());
            float normalizedWidth = Mathf.Clamp01(visibleWidthMeters / _mapFrame.GetWidthMeters());
            float normalizedHeight = Mathf.Clamp01(visibleHeightMeters / _mapFrame.GetHeightMeters());
            Vector3 offset = _centerPosition - _mapFrame.CenterPosition;
            Vector2 mapOffset = RotateWorldOffset(offset, _mapFrame.RotationDegrees);
            float centerX = 0.5f + mapOffset.x / _mapFrame.GetWidthMeters();
            float centerY = 0.5f + mapOffset.y / _mapFrame.GetHeightMeters();

            return new Rect(
                Mathf.Clamp(centerX - normalizedWidth * 0.5f, 0f, 1f - normalizedWidth),
                Mathf.Clamp(centerY - normalizedHeight * 0.5f, 0f, 1f - normalizedHeight),
                normalizedWidth,
                normalizedHeight);
        }

        private void DrawGrid(Rect contentRect)
        {
            float visibleWidthMeters = GetVisibleWidthMeters();
            float visibleHeightMeters = GetVisibleHeightMeters(contentRect);
            float gridStepMeters = MapGridSpacing.GetStepMeters(visibleWidthMeters, contentRect.width);
            int gridRadius = Mathf.CeilToInt(Mathf.Max(visibleWidthMeters, visibleHeightMeters) / gridStepMeters) + 2;
            int centerGridX = Mathf.RoundToInt(_centerPosition.x / gridStepMeters);
            int centerGridZ = Mathf.RoundToInt(_centerPosition.z / gridStepMeters);
            float gridWorldHalfSpan = gridRadius * gridStepMeters;
            Color gridColor = new Color(0.5f, 0.78f, 0.82f, 0.28f);

            for (int xIndex = centerGridX - gridRadius; xIndex <= centerGridX + gridRadius; xIndex++)
            {
                float worldX = xIndex * gridStepMeters;
                Vector2 start = GetWorldPositionOnMap(contentRect, new Vector3(worldX, _centerPosition.y, _centerPosition.z - gridWorldHalfSpan));
                Vector2 end = GetWorldPositionOnMap(contentRect, new Vector3(worldX, _centerPosition.y, _centerPosition.z + gridWorldHalfSpan));
                DrawClippedLine(contentRect, start, end, 1f, gridColor);
            }

            for (int zIndex = centerGridZ - gridRadius; zIndex <= centerGridZ + gridRadius; zIndex++)
            {
                float worldZ = zIndex * gridStepMeters;
                Vector2 start = GetWorldPositionOnMap(contentRect, new Vector3(_centerPosition.x - gridWorldHalfSpan, _centerPosition.y, worldZ));
                Vector2 end = GetWorldPositionOnMap(contentRect, new Vector3(_centerPosition.x + gridWorldHalfSpan, _centerPosition.y, worldZ));
                DrawClippedLine(contentRect, start, end, 1f, gridColor);
            }
        }

        private void DrawEntityMarkers(Rect contentRect)
        {
            for (int markerIndex = 0; markerIndex < _entityMarkers.Length; markerIndex++)
            {
                MapEntityMarker marker = _entityMarkers[markerIndex];
                Vector2 markerPosition;
                if (!ShouldDrawEntityKind(marker.Kind) ||
                    !TryGetWorldPositionOnMap(contentRect, marker.Position, 5f, out markerPosition))
                {
                    continue;
                }

                DrawFilledCircle(markerPosition, 5f, GetMarkerColor(marker.Kind));
            }
        }

        private void DrawPlayerMarker(Rect contentRect)
        {
            Vector2 markerPosition;
            if (!TryGetWorldPositionOnMap(contentRect, _lastTargetState.FocusPosition, 6f, out markerPosition))
            {
                return;
            }

            DrawRect(new Rect(markerPosition.x - 4f, markerPosition.y - 4f, 8f, 8f), new Color(0.95f, 0.78f, 0.24f, 1f));
        }

        private bool TryGetWorldPositionOnMap(Rect contentRect, Vector3 worldPosition, float edgePadding, out Vector2 mapPosition)
        {
            mapPosition = GetWorldPositionOnMap(contentRect, worldPosition);

            if (mapPosition.x < contentRect.x + edgePadding ||
                mapPosition.x > contentRect.xMax - edgePadding ||
                mapPosition.y < contentRect.y + edgePadding ||
                mapPosition.y > contentRect.yMax - edgePadding)
            {
                mapPosition = Vector2.zero;
                return false;
            }

            return true;
        }

        private Vector2 GetWorldPositionOnMap(Rect contentRect, Vector3 worldPosition)
        {
            float pixelsPerMeter = contentRect.width / GetVisibleWidthMeters();
            Vector3 offset = worldPosition - _centerPosition;
            Vector2 mapOffset = RotateWorldOffset(offset, GetClampedRotationDegrees());
            return new Vector2(
                contentRect.x + contentRect.width * 0.5f + mapOffset.x * pixelsPerMeter,
                contentRect.y + contentRect.height * 0.5f - mapOffset.y * pixelsPerMeter);
        }

        private void DrawRouteSection(Rect sidebarRect, float rowY)
        {
            const float buttonGap = 6f;
            float buttonWidth = Mathf.Floor((sidebarRect.width - 16f - buttonGap * 2f) / 3f);
            float buttonX = sidebarRect.x + 8f;

            GUI.Label(new Rect(sidebarRect.x + 8f, rowY, sidebarRect.width - 16f, 20f), Translate("Route", "路径"), GetSmallLabelStyle());
            rowY += 22f;

            if (GUI.Button(new Rect(buttonX, rowY, buttonWidth, 22f), _isRouteEditMode ? Translate("Editing", "编辑中") : Translate("Edit", "编辑"), GetButtonStyle()))
            {
                _isRouteEditMode = !_isRouteEditMode;
            }

            buttonX += buttonWidth + buttonGap;
            if (GUI.Button(new Rect(buttonX, rowY, buttonWidth, 22f), Translate("Undo", "撤销"), GetButtonStyle()) && _routePlanner != null)
            {
                _routePlanner.RemoveLastWaypoint();
            }

            buttonX += buttonWidth + buttonGap;
            if (GUI.Button(new Rect(buttonX, rowY, buttonWidth, 22f), Translate("Clear", "清空"), GetButtonStyle()) && _routePlanner != null)
            {
                _routePlanner.Clear();
            }

            rowY += 26f;
            DrawRect(new Rect(sidebarRect.x + 8f, rowY + 4f, 18f, 14f), GetRouteLineColor());
            if (GUI.Button(new Rect(sidebarRect.x + 32f, rowY, 86f, 22f), Translate("Color", "颜色"), GetButtonStyle()))
            {
                SetConfigValue(_routeLineColorIndex, GetNextRouteLineColorIndex());
            }

            GUI.Label(new Rect(sidebarRect.x + 124f, rowY + 2f, sidebarRect.width - 132f, 18f), GetRouteWaypointCountText(), GetSmallLabelStyle());
        }

        private void DrawRouteLine(Rect contentRect)
        {
            if (_routePlanner == null || _routePlanner.Count < 2)
            {
                return;
            }

            Color routeColor = GetRouteLineColor();
            for (int waypointIndex = 1; waypointIndex < _routePlanner.Waypoints.Count; waypointIndex++)
            {
                Vector2 start = GetWorldPositionOnMap(contentRect, _routePlanner.Waypoints[waypointIndex - 1]);
                Vector2 end = GetWorldPositionOnMap(contentRect, _routePlanner.Waypoints[waypointIndex]);
                Vector2 clippedStart;
                Vector2 clippedEnd;
                if (MapLineClipper.TryClipLineToRect(contentRect, start, end, out clippedStart, out clippedEnd))
                {
                    DrawLine(clippedStart, clippedEnd, 3f, routeColor);
                }
            }
        }

        private void DrawNorthMarker(Rect contentRect, float rotationDegrees)
        {
            Vector2 markerCenter = new Vector2(contentRect.xMax - 24f, contentRect.y + 26f);
            Vector2 northEnd = markerCenter + GetNorthDirection(rotationDegrees) * 18f;
            DrawLine(markerCenter, northEnd, 2f, Color.white);
            DrawFilledCircle(northEnd, 3f, Color.white);
            GUI.Label(new Rect(markerCenter.x - 8f, markerCenter.y - 24f, 16f, 16f), "N", GetSmallLabelStyle());
        }

        private void DrawScaleBar(Rect contentRect)
        {
            float scaleMeters = GetNiceScaleDistanceMeters(GetVisibleWidthMeters() * 0.25f);
            float pixelsPerMeter = contentRect.width / GetVisibleWidthMeters();
            float scaleWidthPixels = Mathf.Clamp(scaleMeters * pixelsPerMeter, 48f, contentRect.width * 0.45f);
            float x = contentRect.xMax - scaleWidthPixels - 12f;
            float y = contentRect.yMax - 18f;

            DrawLine(new Vector2(x, y), new Vector2(x + scaleWidthPixels, y), 2f, Color.white);
            DrawLine(new Vector2(x, y - 4f), new Vector2(x, y + 4f), 2f, Color.white);
            DrawLine(new Vector2(x + scaleWidthPixels, y - 4f), new Vector2(x + scaleWidthPixels, y + 4f), 2f, Color.white);
            GUI.Label(new Rect(x, y - 20f, scaleWidthPixels + 24f, 16f), FormatDistance(scaleMeters), GetSmallLabelStyle());
        }

        private void AddRouteWaypointFromMap(Rect contentRect, Vector2 mousePosition)
        {
            if (_routePlanner == null)
            {
                return;
            }

            _routePlanner.AddWaypoint(GetWorldPositionFromMap(contentRect, mousePosition));
        }

        private Vector3 GetWorldPositionFromMap(Rect contentRect, Vector2 mapPosition)
        {
            float metersPerPixel = GetVisibleWidthMeters() / Mathf.Max(1f, contentRect.width);
            Vector2 mapOffset = new Vector2(
                (mapPosition.x - contentRect.x - contentRect.width * 0.5f) * metersPerPixel,
                -(mapPosition.y - contentRect.y - contentRect.height * 0.5f) * metersPerPixel);
            Vector2 worldOffset = UnrotateMapOffset(mapOffset, GetClampedRotationDegrees());
            return new Vector3(_centerPosition.x + worldOffset.x, _centerPosition.y, _centerPosition.z + worldOffset.y);
        }

        private string FormatRouteDistanceSummary()
        {
            if (_routePlanner == null || _routePlanner.Count < 2)
            {
                return Translate("Route --", "路径 --");
            }

            string text = Translate("Route ", "路径 ");
            int segmentCount = Mathf.Min(_routePlanner.Count - 1, 4);
            for (int waypointIndex = 1; waypointIndex <= segmentCount; waypointIndex++)
            {
                if (waypointIndex > 1)
                {
                    text += "  ";
                }

                text += waypointIndex.ToString() +
                        "-" +
                        (waypointIndex + 1).ToString() +
                        ":" +
                        FormatDistance(RoutePlanner.GetHorizontalDistanceMeters(_routePlanner.Waypoints[waypointIndex - 1], _routePlanner.Waypoints[waypointIndex]));
            }

            if (_routePlanner.Count - 1 > segmentCount)
            {
                text += " ...";
            }

            return text + "  " + Translate("Total ", "总计 ") + FormatDistance(_routePlanner.GetTotalDistanceMeters());
        }

        private string GetRouteWaypointCountText()
        {
            int waypointCount = _routePlanner != null ? _routePlanner.Count : 0;
            return waypointCount.ToString();
        }

        private Color GetRouteLineColor()
        {
            int colorIndex = GetRouteLineColorIndex();
            Color routeColor;
            return TryParseHtmlColor(RoutePlanner.LineColorPresets[colorIndex], out routeColor) ? routeColor : Color.white;
        }

        private int GetNextRouteLineColorIndex()
        {
            return (GetRouteLineColorIndex() + 1) % RoutePlanner.LineColorPresets.Length;
        }

        private int GetRouteLineColorIndex()
        {
            return Mathf.Clamp(_routeLineColorIndex != null ? _routeLineColorIndex.Value : 0, 0, RoutePlanner.LineColorPresets.Length - 1);
        }

        private bool ShouldDrawEntityKind(MapEntityKind kind)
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

        private float GetVisibleWidthMeters()
        {
            return MapBaseSpanMeters * Mathf.Clamp(_zoom, MinimumZoom, MaximumZoom);
        }

        private float GetVisibleHeightMeters(Rect contentRect)
        {
            return GetVisibleWidthMeters() * Mathf.Max(0.01f, contentRect.height / contentRect.width);
        }

        private float GetVisibleHeightMeters(float contentWidth, float contentHeight)
        {
            return GetVisibleWidthMeters() * Mathf.Max(0.01f, contentHeight / Mathf.Max(1f, contentWidth));
        }

        private Rect CreateWindowRect()
        {
            float width = Mathf.Clamp(_windowWidth.Value, MinimumWindowWidth, GetMaximumWindowWidth());
            float height = Mathf.Clamp(_windowHeight.Value, MinimumWindowHeight, GetMaximumWindowHeight());
            return ClampWindowRectToScreen(new Rect(
                GetXFromRatio(_windowXRatio.Value, width),
                GetYFromRatio(_windowYRatio.Value, height),
                width,
                height));
        }

        private static Rect ClampWindowRectToScreen(Rect rect)
        {
            rect.width = Mathf.Clamp(rect.width, MinimumWindowWidth, GetMaximumWindowWidth());
            rect.height = Mathf.Clamp(rect.height, MinimumWindowHeight, GetMaximumWindowHeight());
            rect.x = Mathf.Clamp(rect.x, 0f, Mathf.Max(0f, Screen.width - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0f, Mathf.Max(0f, Screen.height - rect.height));
            return rect;
        }

        private bool IsMouseInsideWindow(Event currentEvent)
        {
            if (currentEvent == null)
            {
                return false;
            }

            return new Rect(0f, 0f, _windowRect.width, _windowRect.height).Contains(currentEvent.mousePosition);
        }

        private void SetWindowSize(float width, float height)
        {
            _windowRect.width = Mathf.Clamp(width, MinimumWindowWidth, GetMaximumWindowWidth());
            _windowRect.height = Mathf.Clamp(height, MinimumWindowHeight, GetMaximumWindowHeight());
            _windowRect = ClampWindowRectToScreen(_windowRect);
            SaveWindowLayout();
        }

        private void SaveWindowLayoutIfChanged(Rect previousRect, Rect currentRect)
        {
            if (Mathf.Abs(previousRect.x - currentRect.x) <= 0.5f &&
                Mathf.Abs(previousRect.y - currentRect.y) <= 0.5f &&
                Mathf.Abs(previousRect.width - currentRect.width) <= 0.5f &&
                Mathf.Abs(previousRect.height - currentRect.height) <= 0.5f)
            {
                return;
            }

            SaveWindowLayout();
        }

        private void SaveWindowLayout()
        {
            SetFloatConfigValue(_windowXRatio, GetXRatio(_windowRect.x, _windowRect.width));
            SetFloatConfigValue(_windowYRatio, GetYRatio(_windowRect.y, _windowRect.height));
            SetFloatConfigValue(_windowWidth, _windowRect.width);
            SetFloatConfigValue(_windowHeight, _windowRect.height);
        }

        private void LoadSavedCenterFromConfig()
        {
            if (!_hasSavedCenter.Value)
            {
                return;
            }

            _centerPosition = new Vector3(_centerX.Value, _centerY.Value, _centerZ.Value);
            _hasCenterPosition = true;
        }

        private void SaveCenterPosition()
        {
            SetConfigValue(_hasSavedCenter, true);
            SetFloatConfigValue(_centerX, _centerPosition.x);
            SetFloatConfigValue(_centerY, _centerPosition.y);
            SetFloatConfigValue(_centerZ, _centerPosition.z);
            _isCenterSavePending = false;
            _nextCenterSaveTime = Time.unscaledTime + CenterSaveIntervalSeconds;
        }

        private void RequestCenterSave()
        {
            _isCenterSavePending = true;
            if (Time.unscaledTime < _nextCenterSaveTime)
            {
                return;
            }

            SaveCenterPosition();
        }

        private void SavePendingCenterPosition()
        {
            if (!_isCenterSavePending)
            {
                return;
            }

            SaveCenterPosition();
        }

        private void SavePendingCenterPositionIfDue()
        {
            if (!_isCenterSavePending || Time.unscaledTime < _nextCenterSaveTime)
            {
                return;
            }

            SaveCenterPosition();
        }

        private static float GetMaximumWindowWidth()
        {
            return Mathf.Max(MinimumWindowWidth, Screen.width);
        }

        private static float GetMaximumWindowHeight()
        {
            return Mathf.Max(MinimumWindowHeight, Screen.height);
        }

        private static float GetXFromRatio(float ratio, float width)
        {
            return Mathf.Clamp01(ratio) * Mathf.Max(0f, Screen.width - width);
        }

        private static float GetYFromRatio(float ratio, float height)
        {
            return Mathf.Clamp01(ratio) * Mathf.Max(0f, Screen.height - height);
        }

        private static float GetXRatio(float x, float width)
        {
            float availableWidth = Mathf.Max(1f, Screen.width - width);
            return Mathf.Clamp01(x / availableWidth);
        }

        private static float GetYRatio(float y, float height)
        {
            float availableHeight = Mathf.Max(1f, Screen.height - height);
            return Mathf.Clamp01(y / availableHeight);
        }

        private float GetClampedRenderScale()
        {
            return Mathf.Clamp(_renderScale.Value, MinimumRenderScale, MaximumRenderScale);
        }

        private float GetClampedRotationDegrees()
        {
            return NormalizeDegrees(_rotationDegrees != null ? _rotationDegrees.Value : 0f);
        }

        private float GetIconRefreshStep()
        {
            return _iconRefreshIntervalSeconds.Value <= 1f ? 0.05f : 0.25f;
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

        private static Vector2 UnrotateMapOffset(Vector2 mapOffset, float rotationDegrees)
        {
            float angleRadians = rotationDegrees * Mathf.Deg2Rad;
            float cosine = Mathf.Cos(angleRadians);
            float sine = Mathf.Sin(angleRadians);
            return new Vector2(
                mapOffset.x * cosine - mapOffset.y * sine,
                mapOffset.x * sine + mapOffset.y * cosine);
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

        private void DrawLine(Vector2 start, Vector2 end, float width, Color color)
        {
            if (Mathf.Abs(end.x - start.x) <= 0.01f)
            {
                float yMin = Mathf.Min(start.y, end.y);
                float yMax = Mathf.Max(start.y, end.y);
                DrawRect(new Rect(start.x - width * 0.5f, yMin, width, yMax - yMin), color);
                return;
            }

            if (Mathf.Abs(end.y - start.y) <= 0.01f)
            {
                float xMin = Mathf.Min(start.x, end.x);
                float xMax = Mathf.Max(start.x, end.x);
                DrawRect(new Rect(xMin, start.y - width * 0.5f, xMax - xMin, width), color);
                return;
            }

            Matrix4x4 previousMatrix = GUI.matrix;
            float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;
            float length = Vector2.Distance(start, end);

            GUIUtility.RotateAroundPivot(angle, start);
            DrawRect(new Rect(start.x, start.y - width * 0.5f, length, width), color);
            GUI.matrix = previousMatrix;
        }

        private void DrawClippedLine(Rect clipRect, Vector2 start, Vector2 end, float width, Color color)
        {
            Vector2 clippedStart;
            Vector2 clippedEnd;
            if (!MapLineClipper.TryClipLineToRect(clipRect, start, end, out clippedStart, out clippedEnd))
            {
                return;
            }

            DrawLine(clippedStart, clippedEnd, width, color);
        }

        private void DrawRect(Rect rect, Color color)
        {
            Color previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, GetPixelTexture());
            GUI.color = previousColor;
        }

        private void DrawFilledCircle(Vector2 center, float radius, Color color)
        {
            int roundedRadius = Mathf.CeilToInt(radius);
            for (int y = -roundedRadius; y <= roundedRadius; y++)
            {
                float halfWidth = Mathf.Sqrt(Mathf.Max(0f, radius * radius - y * y));
                DrawRect(new Rect(center.x - halfWidth, center.y + y, halfWidth * 2f, 1f), color);
            }
        }

        private Texture2D GetPixelTexture()
        {
            if (_pixelTexture == null)
            {
                _pixelTexture = new Texture2D(1, 1);
                _pixelTexture.SetPixel(0, 0, Color.white);
                _pixelTexture.Apply();
            }

            return _pixelTexture;
        }

        private GUIStyle GetWindowStyle()
        {
            if (_windowStyle == null)
            {
                _windowStyle = new GUIStyle();
            }

            return _windowStyle;
        }

        private GUIStyle GetTitleStyle()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label);
                _titleStyle.normal.textColor = Color.white;
                _titleStyle.alignment = TextAnchor.MiddleCenter;
                _titleStyle.fontStyle = FontStyle.Bold;
                _titleStyle.fontSize = 18;
            }

            return _titleStyle;
        }

        private GUIStyle GetButtonStyle()
        {
            if (_buttonStyle == null)
            {
                _buttonStyle = new GUIStyle(GUI.skin.button);
                _buttonStyle.fontStyle = FontStyle.Bold;
                _buttonStyle.alignment = TextAnchor.MiddleCenter;
            }

            return _buttonStyle;
        }

        private GUIStyle GetToggleStyle()
        {
            GUIStyle style = GUI.skin.toggle;
            style.normal.textColor = Color.white;
            style.onNormal.textColor = Color.white;
            return style;
        }

        private GUIStyle GetSmallLabelStyle()
        {
            if (_smallLabelStyle == null)
            {
                _smallLabelStyle = new GUIStyle(GUI.skin.label);
                _smallLabelStyle.normal.textColor = new Color(0.86f, 0.94f, 0.96f, 1f);
                _smallLabelStyle.fontSize = 11;
                _smallLabelStyle.clipping = TextClipping.Clip;
            }

            return _smallLabelStyle;
        }

        private string Translate(string englishText, string chineseText)
        {
            return _language == null || string.IsNullOrEmpty(_language.Value) || _language.Value == "zh-CN"
                ? chineseText
                : englishText;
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

        private void SetFloatConfigValue(ConfigEntry<float> configEntry, float value)
        {
            if (Mathf.Abs(configEntry.Value - value) <= 0.01f)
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

        private static string FormatNumber(float value)
        {
            return Mathf.Abs(value - Mathf.Round(value)) <= 0.01f ? value.ToString("0") : value.ToString("0.##");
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
    }
}
