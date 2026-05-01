using BepInEx.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class TerrainMapCapture
    {
        private const float CameraHeightAboveTarget = 4200f;
        private const float MinimumCameraWorldY = 3600f;
        private const float CameraFarClipPlane = 10000f;
        private const float TerrainDepthPaddingMeters = 2000f;
        private const float LargeSpanCameraHeightPaddingMeters = 2500f;
        private const float ExcludedRendererCacheSeconds = 2f;
        private static readonly string[] ExcludedEntityTypeNames =
        {
            "Assets.Scripts.Craft.AircraftScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Air.BlimpScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Land.ApcGroundVehicleScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Land.ParkedCarScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Land.SimpleGroundVehicleScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.AircraftCarrierScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.BuoyantVehicleScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.DestroyerScript",
            "Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.NetworkedShipScript"
        };
        private readonly ManualLogSource _logger;
        private readonly string _cameraName;
        private GameObject _cameraObject;
        private Camera _camera;
        private Type[] _excludedEntityTypes;
        private readonly List<Renderer> _cachedExcludedRenderers = new List<Renderer>();
        private float _nextExcludedRendererCacheRefreshTime;
        private bool _hasLoggedCaptureCreated;

        public TerrainMapCapture(ManualLogSource logger, string cameraName)
        {
            _logger = logger;
            _cameraName = string.IsNullOrEmpty(cameraName) ? "SimplePlanes2MinimapTerrainCamera" : cameraName;
        }

        public MapTextureFrame Capture(
            RenderTexture targetTexture,
            Vector3 centerPosition,
            float widthMeters,
            float heightMeters,
            float rotationDegrees,
            bool excludeEntityRenderers)
        {
            List<Renderer> disabledEntityRenderers;
            RenderTexture previousActiveTexture;
            RenderTexture previousCameraTargetTexture;

            if (targetTexture == null || widthMeters <= 0f || heightMeters <= 0f || !EnsureCameraCreated())
            {
                return new MapTextureFrame();
            }

            previousActiveTexture = RenderTexture.active;
            previousCameraTargetTexture = _camera.targetTexture;
            _camera.transform.position = new Vector3(centerPosition.x, GetCameraWorldY(centerPosition.y, widthMeters, heightMeters), centerPosition.z);
            _camera.transform.rotation = Quaternion.Euler(90f, rotationDegrees, 0f);
            _camera.orthographicSize = heightMeters * 0.5f;
            _camera.aspect = Mathf.Max(0.01f, widthMeters / heightMeters);
            _camera.farClipPlane = GetFarClipPlane(_camera.transform.position.y);
            _camera.targetTexture = targetTexture;

            disabledEntityRenderers = excludeEntityRenderers
                ? DisableEntityRenderersForMapCapture()
                : new List<Renderer>();
            try
            {
                _camera.Render();
            }
            finally
            {
                RestoreEntityRenderers(disabledEntityRenderers);
                _camera.targetTexture = previousCameraTargetTexture;
                RenderTexture.active = previousActiveTexture;
            }

            return new MapTextureFrame
            {
                Texture = targetTexture,
                CenterPosition = centerPosition,
                SpanMeters = widthMeters,
                WidthMeters = widthMeters,
                HeightMeters = heightMeters,
                RotationDegrees = rotationDegrees
            };
        }

        private static float GetCameraWorldY(float centerWorldY, float widthMeters, float heightMeters)
        {
            float spanBasedHeight = Mathf.Max(widthMeters, heightMeters) + LargeSpanCameraHeightPaddingMeters;
            return Mathf.Max(MinimumCameraWorldY, centerWorldY + CameraHeightAboveTarget, spanBasedHeight);
        }

        private static float GetFarClipPlane(float cameraWorldY)
        {
            return Mathf.Max(CameraFarClipPlane, cameraWorldY + TerrainDepthPaddingMeters);
        }

        public void Dispose()
        {
            if (_camera != null)
            {
                _camera.targetTexture = null;
            }

            if (_cameraObject != null)
            {
                UnityEngine.Object.Destroy(_cameraObject);
                _cameraObject = null;
                _camera = null;
            }
        }

        private bool EnsureCameraCreated()
        {
            if (_camera != null)
            {
                return true;
            }

            _cameraObject = new GameObject(_cameraName);
            UnityEngine.Object.DontDestroyOnLoad(_cameraObject);
            _cameraObject.hideFlags = HideFlags.HideAndDontSave;
            _camera = _cameraObject.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.nearClipPlane = 1f;
            _camera.farClipPlane = CameraFarClipPlane;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.02f, 0.08f, 0.12f, 1f);
            _camera.cullingMask = GetWorldCullingMask();
            _camera.useOcclusionCulling = false;

            if (!_hasLoggedCaptureCreated && _logger != null)
            {
                _logger.LogInfo(_cameraName + " created.");
                _hasLoggedCaptureCreated = true;
            }

            return true;
        }

        private List<Renderer> DisableEntityRenderersForMapCapture()
        {
            List<Renderer> cachedRenderers = GetCachedExcludedRenderers();
            List<Renderer> disabledRenderers = new List<Renderer>();

            for (int rendererIndex = 0; rendererIndex < cachedRenderers.Count; rendererIndex++)
            {
                Renderer renderer = cachedRenderers[rendererIndex];
                if (renderer != null && renderer.enabled)
                {
                    renderer.enabled = false;
                    disabledRenderers.Add(renderer);
                }
            }

            return disabledRenderers;
        }

        private List<Renderer> GetCachedExcludedRenderers()
        {
            if (Time.unscaledTime < _nextExcludedRendererCacheRefreshTime)
            {
                return _cachedExcludedRenderers;
            }

            RefreshExcludedRendererCache();
            _nextExcludedRendererCacheRefreshTime = Time.unscaledTime + ExcludedRendererCacheSeconds;
            return _cachedExcludedRenderers;
        }

        private void RefreshExcludedRendererCache()
        {
            Type[] excludedEntityTypes = GetExcludedEntityTypes();

            _cachedExcludedRenderers.Clear();
            for (int typeIndex = 0; typeIndex < excludedEntityTypes.Length; typeIndex++)
            {
                AddRenderersForEntityType(excludedEntityTypes[typeIndex], _cachedExcludedRenderers);
            }
        }

        private void AddRenderersForEntityType(Type entityType, List<Renderer> renderersToExclude)
        {
            UnityEngine.Object[] entities;

            if (entityType == null)
            {
                return;
            }

            entities = UnityObjectFinder.FindObjectsOfTypeIncludingInactive(entityType);
            for (int entityIndex = 0; entityIndex < entities.Length; entityIndex++)
            {
                AddRenderersForEntity(entities[entityIndex] as Component, renderersToExclude);
            }
        }

        private static void AddRenderersForEntity(Component entityComponent, List<Renderer> renderersToExclude)
        {
            Renderer[] renderers;

            if (entityComponent == null)
            {
                return;
            }

            renderers = entityComponent.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                if (renderer != null)
                {
                    renderersToExclude.Add(renderer);
                }
            }
        }

        private static void RestoreEntityRenderers(List<Renderer> disabledRenderers)
        {
            for (int rendererIndex = 0; rendererIndex < disabledRenderers.Count; rendererIndex++)
            {
                Renderer renderer = disabledRenderers[rendererIndex];
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }
        }

        private Type[] GetExcludedEntityTypes()
        {
            if (_excludedEntityTypes != null)
            {
                return _excludedEntityTypes;
            }

            _excludedEntityTypes = new Type[ExcludedEntityTypeNames.Length];
            for (int typeIndex = 0; typeIndex < ExcludedEntityTypeNames.Length; typeIndex++)
            {
                _excludedEntityTypes[typeIndex] = FindType(ExcludedEntityTypeNames[typeIndex]);
            }

            return _excludedEntityTypes;
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            foreach (Assembly assembly in assemblies)
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null)
                {
                    return type;
                }
            }

            return null;
        }

        private static int GetWorldCullingMask()
        {
            int cullingMask = ~0;
            cullingMask = RemoveLayerFromMask(cullingMask, "UI");
            cullingMask = RemoveLayerFromMask(cullingMask, "Craft");
            cullingMask = RemoveLayerFromMask(cullingMask, "Vehicle");
            cullingMask = RemoveLayerFromMask(cullingMask, "Player");
            return cullingMask;
        }

        private static int RemoveLayerFromMask(int cullingMask, string layerName)
        {
            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0)
            {
                return cullingMask & ~(1 << layer);
            }

            return cullingMask;
        }
    }
}
