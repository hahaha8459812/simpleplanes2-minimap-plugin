using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class WorldEntityLocator
    {
        private const float MinimumRefreshIntervalSeconds = 0.05f;
        private const float MaximumRefreshIntervalSeconds = 60f;
        private const string AircraftCarrierTypeName = "Assets.Scripts.Flight.WorldObjects.Vehicles.Sea.AircraftCarrierScript";
        private const string RoadVehicleTypeName = "Assets.Scripts.Flight.WorldObjects.Vehicles.Land.SimpleGroundVehicleScript";
        private const string ParkedCarTypeName = "Assets.Scripts.Flight.WorldObjects.Vehicles.Land.ParkedCarScript";
        private const int MaximumMarkersPerKind = 64;
        private readonly List<MapEntityMarker> _markers = new List<MapEntityMarker>();
        private readonly HashSet<int> _seenInstanceIds = new HashSet<int>();
        private readonly List<Transform> _carrierTransforms = new List<Transform>();
        private Type _aircraftCarrierType;
        private Type _roadVehicleType;
        private Type _parkedCarType;
        private PropertyInfo _roadVehicleIsDestroyedProperty;
        private PropertyInfo _roadVehicleIsHostileProperty;
        private PropertyInfo _roadVehicleIsOnRoadProperty;
        private readonly ManualLogSource _logger;
        private float _nextScanTime;
        private bool _hasLoggedPropertyReadFailure;

        public MapEntityMarker[] CurrentMarkers { get; private set; }

        public WorldEntityLocator(ManualLogSource logger)
        {
            _logger = logger;
            CurrentMarkers = new MapEntityMarker[0];
        }

        public void Update(float refreshIntervalSeconds)
        {
            if (Time.unscaledTime < _nextScanTime)
            {
                return;
            }

            _nextScanTime = Time.unscaledTime + Mathf.Clamp(refreshIntervalSeconds, MinimumRefreshIntervalSeconds, MaximumRefreshIntervalSeconds);
            ScanWorldEntities();
        }

        private void ScanWorldEntities()
        {
            _markers.Clear();
            _seenInstanceIds.Clear();
            _carrierTransforms.Clear();

            ResolveTypes();
            AddAircraftCarrierMarkers();
            AddCarrierAircraftStaticMarkers();
            AddParkedCarStaticMarkers();
            AddRoadVehicleMarkers();
            AddHarborSubmarineMarkers();

            CurrentMarkers = _markers.ToArray();
        }

        private void ResolveTypes()
        {
            if (_aircraftCarrierType == null)
            {
                _aircraftCarrierType = FindType(AircraftCarrierTypeName);
            }

            if (_roadVehicleType == null)
            {
                _roadVehicleType = FindType(RoadVehicleTypeName);
            }

            if (_parkedCarType == null)
            {
                _parkedCarType = FindType(ParkedCarTypeName);
            }

            if (_roadVehicleType != null && _roadVehicleIsDestroyedProperty == null)
            {
                BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _roadVehicleIsDestroyedProperty = _roadVehicleType.GetProperty("IsDestroyed", instanceFlags);
                _roadVehicleIsHostileProperty = _roadVehicleType.GetProperty("IsHostile", instanceFlags);
                _roadVehicleIsOnRoadProperty = _roadVehicleType.GetProperty("IsOnRoad", instanceFlags);
            }
        }

        private void AddAircraftCarrierMarkers()
        {
            UnityEngine.Object[] carrierObjects = FindUnityObjects(_aircraftCarrierType);
            int markerCount = 0;

            for (int index = 0; index < carrierObjects.Length && markerCount < MaximumMarkersPerKind; index++)
            {
                Component carrierComponent = carrierObjects[index] as Component;
                if (!IsActiveComponent(carrierComponent))
                {
                    continue;
                }

                _carrierTransforms.Add(carrierComponent.transform);
                AddMarker(MapEntityKind.AircraftCarrier, carrierComponent.transform.position, carrierComponent.gameObject.name);
                markerCount++;
            }
        }

        private void AddCarrierAircraftStaticMarkers()
        {
            int markerCount = 0;

            for (int carrierIndex = 0; carrierIndex < _carrierTransforms.Count && markerCount < MaximumMarkersPerKind; carrierIndex++)
            {
                Transform carrierTransform = _carrierTransforms[carrierIndex];
                Transform[] childTransforms = carrierTransform.GetComponentsInChildren<Transform>(true);
                for (int childIndex = 0; childIndex < childTransforms.Length && markerCount < MaximumMarkersPerKind; childIndex++)
                {
                    Transform childTransform = childTransforms[childIndex];
                    if (!IsCarrierAircraftTransform(carrierTransform, childTransform))
                    {
                        continue;
                    }

                    AddMarker(MapEntityKind.StaticEntity, childTransform.position, childTransform.gameObject.name);
                    markerCount++;
                }
            }
        }

        private void AddParkedCarStaticMarkers()
        {
            UnityEngine.Object[] parkedCarObjects = FindUnityObjects(_parkedCarType);
            int markerCount = 0;

            for (int index = 0; index < parkedCarObjects.Length && markerCount < MaximumMarkersPerKind; index++)
            {
                Component parkedCarComponent = parkedCarObjects[index] as Component;
                if (!IsActiveComponent(parkedCarComponent))
                {
                    continue;
                }

                AddMarker(MapEntityKind.StaticEntity, parkedCarComponent.transform.position, parkedCarComponent.gameObject.name);
                markerCount++;
            }
        }

        private void AddRoadVehicleMarkers()
        {
            UnityEngine.Object[] vehicleObjects = FindUnityObjects(_roadVehicleType);
            int markerCount = 0;

            for (int index = 0; index < vehicleObjects.Length && markerCount < MaximumMarkersPerKind; index++)
            {
                Component vehicleComponent = vehicleObjects[index] as Component;
                if (!IsActiveComponent(vehicleComponent) || !IsRegularRoadVehicle(vehicleComponent))
                {
                    continue;
                }

                AddMarker(MapEntityKind.RoadVehicle, vehicleComponent.transform.position, vehicleComponent.gameObject.name);
                markerCount++;
            }
        }

        private void AddHarborSubmarineMarkers()
        {
            UnityEngine.Object[] gameObjects = FindUnityObjects(typeof(GameObject));
            int markerCount = 0;

            for (int index = 0; index < gameObjects.Length && markerCount < MaximumMarkersPerKind; index++)
            {
                GameObject gameObject = gameObjects[index] as GameObject;
                if (!IsHarborSubmarineObject(gameObject))
                {
                    continue;
                }

                AddMarker(MapEntityKind.HarborSubmarine, gameObject.transform.position, gameObject.name);
                markerCount++;
            }
        }

        private bool IsRegularRoadVehicle(Component vehicleComponent)
        {
            bool isDestroyed;
            bool isHostile;
            bool isOnRoad;

            if (TryReadBoolProperty(_roadVehicleIsDestroyedProperty, vehicleComponent, out isDestroyed) && isDestroyed)
            {
                return false;
            }

            if (TryReadBoolProperty(_roadVehicleIsHostileProperty, vehicleComponent, out isHostile) && isHostile)
            {
                return false;
            }

            if (TryReadBoolProperty(_roadVehicleIsOnRoadProperty, vehicleComponent, out isOnRoad) && !isOnRoad)
            {
                return false;
            }

            return true;
        }

        private bool IsCarrierAircraftTransform(Transform carrierTransform, Transform candidateTransform)
        {
            string objectName;

            if (candidateTransform == null ||
                candidateTransform == carrierTransform ||
                !candidateTransform.gameObject.activeInHierarchy)
            {
                return false;
            }

            objectName = candidateTransform.gameObject.name;
            if (!ContainsAny(objectName, "aircraft", "airplane", "plane", "jet", "fighter"))
            {
                return false;
            }

            return candidateTransform.GetComponentInParent(_aircraftCarrierType) != null &&
                   !HasMatchingCarrierAircraftAncestor(carrierTransform, candidateTransform);
        }

        private bool IsHarborSubmarineObject(GameObject gameObject)
        {
            if (gameObject == null || !gameObject.activeInHierarchy)
            {
                return false;
            }

            return ContainsAny(gameObject.name, "submarine");
        }

        private static bool HasMatchingCarrierAircraftAncestor(Transform carrierTransform, Transform candidateTransform)
        {
            Transform parent = candidateTransform.parent;
            while (parent != null && parent != carrierTransform)
            {
                if (ContainsAny(parent.gameObject.name, "aircraft", "airplane", "plane", "jet", "fighter"))
                {
                    return true;
                }

                parent = parent.parent;
            }

            return false;
        }

        private void AddMarker(MapEntityKind kind, Vector3 position, string name)
        {
            int markerKey = ((int)kind * 397) ^ Mathf.RoundToInt(position.x) ^ (Mathf.RoundToInt(position.z) << 8);
            if (_seenInstanceIds.Contains(markerKey))
            {
                return;
            }

            _seenInstanceIds.Add(markerKey);
            _markers.Add(new MapEntityMarker
            {
                Kind = kind,
                Position = position,
                Name = name
            });
        }

        private static UnityEngine.Object[] FindUnityObjects(Type type)
        {
            if (type == null)
            {
                return new UnityEngine.Object[0];
            }

            return UnityObjectFinder.FindObjectsOfType(type);
        }

        private static bool IsActiveComponent(Component component)
        {
            Behaviour behaviour = component as Behaviour;
            if (behaviour != null)
            {
                return behaviour.isActiveAndEnabled &&
                       behaviour.gameObject != null &&
                       behaviour.gameObject.activeInHierarchy;
            }

            return component != null &&
                   component.gameObject != null &&
                   component.gameObject.activeInHierarchy;
        }

        private bool TryReadBoolProperty(PropertyInfo property, object instance, out bool value)
        {
            object rawValue;

            value = false;
            if (property == null || instance == null)
            {
                return false;
            }

            try
            {
                rawValue = property.GetValue(instance, null);
            }
            catch (Exception exception)
            {
                LogWarningOnce(ref _hasLoggedPropertyReadFailure, "Failed to read entity property " + property.Name + ": " + exception.Message);
                return false;
            }

            if (!(rawValue is bool))
            {
                return false;
            }

            value = (bool)rawValue;
            return true;
        }

        private void LogWarningOnce(ref bool hasLogged, string message)
        {
            if (hasLogged || _logger == null)
            {
                return;
            }

            hasLogged = true;
            _logger.LogWarning(message);
        }

        private static bool ContainsAny(string text, params string[] patterns)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            for (int index = 0; index < patterns.Length; index++)
            {
                if (text.IndexOf(patterns[index], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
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
    }
}
