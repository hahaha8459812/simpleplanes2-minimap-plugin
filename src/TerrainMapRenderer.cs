using BepInEx.Logging;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class TerrainMapRenderer
    {
        private const float MinimumMapSpanMeters = 120f;
        private const float MinimumBufferMultiplier = 1.25f;
        private const float MinimumHighZoomBufferMultiplier = 1.08f;
        private const float MaximumBufferedCaptureSpanMeters = 9000f;
        private const float MinimumRefreshMarginMeters = 60f;
        private const float SpanChangeToleranceMeters = 0.5f;
        private const float RotationChangeToleranceDegrees = 0.1f;
        private readonly TerrainMapCapture _mapCapture;
        private RenderTexture _renderTexture;
        private MapTextureFrame _liveMapFrame;
        private float _nextRenderTime;

        public TerrainMapRenderer(ManualLogSource logger)
        {
            _mapCapture = new TerrainMapCapture(logger, "SimplePlanes2MinimapTerrainCamera");
        }

        public MapTextureFrame CurrentMapFrame
        {
            get { return _liveMapFrame; }
        }

        public int RenderCount { get; private set; }

        public int TextureSize
        {
            get { return _renderTexture != null ? _renderTexture.width : 0; }
        }

        public void ReleaseMap()
        {
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                UnityEngine.Object.Destroy(_renderTexture);
                _renderTexture = null;
            }

            _liveMapFrame = new MapTextureFrame();
        }

        public void UpdateMap(
            MinimapTargetState targetState,
            float zoom,
            float viewportAspectHeightRatio,
            int textureSize,
            float refreshIntervalSeconds,
            float bufferMultiplier,
            float edgeRefreshRatio,
            float rotationDegrees,
            bool excludeEntityRenderers)
        {
            int clampedTextureSize = ClampTextureSize(textureSize);
            float clampedRefreshIntervalSeconds = Mathf.Clamp(refreshIntervalSeconds, 0.02f, 2f);
            float clampedBufferMultiplier = Mathf.Clamp(bufferMultiplier, MinimumBufferMultiplier, 3f);
            float clampedEdgeRefreshRatio = Mathf.Clamp(edgeRefreshRatio, 0.1f, 0.95f);
            float viewportWidthMeters = GetViewportWidthMeters(zoom);
            float viewportHeightMeters = GetViewportHeightMeters(viewportWidthMeters, viewportAspectHeightRatio);
            float bufferedWidthMeters = GetBufferedCaptureSpanMeters(viewportWidthMeters, clampedBufferMultiplier);
            float bufferedHeightMeters = GetBufferedCaptureSpanMeters(viewportHeightMeters, clampedBufferMultiplier);

            if (!targetState.HasFocusPosition)
            {
                return;
            }

            if (!ShouldRenderMap(
                    targetState.FocusPosition,
                    clampedRefreshIntervalSeconds,
                    viewportWidthMeters,
                    viewportHeightMeters,
                    bufferedWidthMeters,
                    bufferedHeightMeters,
                    clampedEdgeRefreshRatio,
                    rotationDegrees,
                    clampedTextureSize))
            {
                return;
            }

            _nextRenderTime = Time.unscaledTime + clampedRefreshIntervalSeconds;
            EnsureRenderTexture(clampedTextureSize);
            _liveMapFrame = _mapCapture.Capture(
                _renderTexture,
                targetState.FocusPosition,
                bufferedWidthMeters,
                bufferedHeightMeters,
                rotationDegrees,
                excludeEntityRenderers);
            RenderCount++;
        }

        public void Dispose()
        {
            ReleaseMap();
            _mapCapture.Dispose();
        }

        private void EnsureRenderTexture(int textureSize)
        {
            if (_renderTexture != null &&
                _renderTexture.width == textureSize &&
                _renderTexture.height == textureSize)
            {
                return;
            }

            if (_renderTexture != null)
            {
                _renderTexture.Release();
                UnityEngine.Object.Destroy(_renderTexture);
            }

            _renderTexture = CreateRenderTexture(textureSize, "SimplePlanes2MinimapTerrainTexture");
            _renderTexture.Create();
        }

        private static RenderTexture CreateRenderTexture(int size, string textureName)
        {
            RenderTexture texture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            texture.name = textureName;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return texture;
        }

        private static float GetViewportWidthMeters(float zoom)
        {
            return MinimumMapSpanMeters * Mathf.Max(0.01f, zoom);
        }

        private static float GetViewportHeightMeters(float viewportWidthMeters, float viewportAspectHeightRatio)
        {
            return viewportWidthMeters * Mathf.Clamp(viewportAspectHeightRatio, 0.05f, 5f);
        }

        private static float GetBufferedCaptureSpanMeters(float viewportSpanMeters, float bufferMultiplier)
        {
            float requestedSpanMeters = viewportSpanMeters * bufferMultiplier;
            float minimumBufferedSpanMeters = viewportSpanMeters * MinimumHighZoomBufferMultiplier;

            if (requestedSpanMeters <= MaximumBufferedCaptureSpanMeters)
            {
                return requestedSpanMeters;
            }

            return Mathf.Max(minimumBufferedSpanMeters, MaximumBufferedCaptureSpanMeters);
        }

        private bool ShouldRenderMap(
            Vector3 focusPosition,
            float refreshIntervalSeconds,
            float viewportWidthMeters,
            float viewportHeightMeters,
            float bufferedWidthMeters,
            float bufferedHeightMeters,
            float edgeRefreshRatio,
            float rotationDegrees,
            int textureSize)
        {
            if (!_liveMapFrame.IsValid)
            {
                return true;
            }

            if (_renderTexture == null ||
                _renderTexture.width != textureSize ||
                _renderTexture.height != textureSize)
            {
                return true;
            }

            if (Mathf.Abs(_liveMapFrame.GetWidthMeters() - bufferedWidthMeters) > SpanChangeToleranceMeters ||
                Mathf.Abs(_liveMapFrame.GetHeightMeters() - bufferedHeightMeters) > SpanChangeToleranceMeters)
            {
                return true;
            }

            if (Mathf.Abs(Mathf.DeltaAngle(_liveMapFrame.RotationDegrees, rotationDegrees)) > RotationChangeToleranceDegrees)
            {
                return true;
            }

            if (HasMovedOutsideBufferedMap(focusPosition, viewportWidthMeters, viewportHeightMeters, _liveMapFrame))
            {
                return true;
            }

            if (HasMovedNearBufferedMapEdge(focusPosition, viewportWidthMeters, viewportHeightMeters, _liveMapFrame, edgeRefreshRatio))
            {
                return Time.unscaledTime >= _nextRenderTime ||
                       refreshIntervalSeconds <= 0.02f;
            }

            return false;
        }

        private static bool HasMovedNearBufferedMapEdge(
            Vector3 focusPosition,
            float viewportWidthMeters,
            float viewportHeightMeters,
            MapTextureFrame mapFrame,
            float edgeRefreshRatio)
        {
            float halfBufferXMeters = Mathf.Max(0f, (mapFrame.GetWidthMeters() - viewportWidthMeters) * 0.5f);
            float halfBufferYMeters = Mathf.Max(0f, (mapFrame.GetHeightMeters() - viewportHeightMeters) * 0.5f);
            float safeOffsetXMeters = GetRefreshOffsetMeters(halfBufferXMeters, edgeRefreshRatio);
            float safeOffsetYMeters = GetRefreshOffsetMeters(halfBufferYMeters, edgeRefreshRatio);
            Vector3 positionOffset = focusPosition - mapFrame.CenterPosition;
            Vector2 mapOffset = RotateWorldOffset(positionOffset, mapFrame.RotationDegrees);

            return Mathf.Abs(mapOffset.x) >= safeOffsetXMeters ||
                   Mathf.Abs(mapOffset.y) >= safeOffsetYMeters;
        }

        private static float GetRefreshOffsetMeters(float halfBufferMeters, float edgeRefreshRatio)
        {
            float requestedOffsetMeters = halfBufferMeters * edgeRefreshRatio;
            if (halfBufferMeters <= MinimumRefreshMarginMeters * 2f)
            {
                return requestedOffsetMeters;
            }

            return Mathf.Min(requestedOffsetMeters, halfBufferMeters - MinimumRefreshMarginMeters);
        }

        private static bool HasMovedOutsideBufferedMap(
            Vector3 focusPosition,
            float viewportWidthMeters,
            float viewportHeightMeters,
            MapTextureFrame mapFrame)
        {
            float halfAvailableWidthMeters = Mathf.Max(0f, (mapFrame.GetWidthMeters() - viewportWidthMeters) * 0.5f);
            float halfAvailableHeightMeters = Mathf.Max(0f, (mapFrame.GetHeightMeters() - viewportHeightMeters) * 0.5f);
            Vector3 positionOffset = focusPosition - mapFrame.CenterPosition;
            Vector2 mapOffset = RotateWorldOffset(positionOffset, mapFrame.RotationDegrees);

            return Mathf.Abs(mapOffset.x) > halfAvailableWidthMeters ||
                   Mathf.Abs(mapOffset.y) > halfAvailableHeightMeters;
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

        private static int ClampTextureSize(int textureSize)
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
    }
}
