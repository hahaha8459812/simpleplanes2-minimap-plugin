using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class FlightTargetLocator
    {
        private const string FlightSceneScriptTypeName = "Assets.Scripts.Flight.FlightSceneScript";
        private const string AircraftScriptTypeName = "Assets.Scripts.Craft.AircraftScript";
        private Type _flightSceneScriptType;
        private PropertyInfo _flightSceneInstanceProperty;
        private PropertyInfo _flightSceneLocalPlayerProperty;
        private Type _flightScenePlayerType;
        private PropertyInfo _playerAircraftProperty;
        private PropertyInfo _playerFramePositionProperty;
        private PropertyInfo _playerGlobalPositionProperty;
        private PropertyInfo _playerRotationProperty;
        private Type _aircraftScriptType;
        private PropertyInfo _aircraftPositionProperty;
        private PropertyInfo _aircraftGlobalPositionProperty;
        private PropertyInfo _aircraftRotationProperty;
        private PropertyInfo _aircraftVelocityProperty;
        private PropertyInfo _aircraftAirSpeedProperty;
        private PropertyInfo _aircraftAltitudeProperty;
        private PropertyInfo _aircraftIsPrimaryLocalPlayerProperty;
        private object _lastAircraftTarget;
        private readonly ManualLogSource _logger;
        private bool _hasLoggedPropertyReadFailure;

        public FlightTargetLocator(ManualLogSource logger)
        {
            _logger = logger;
        }

        public bool TryReadTargetState(out MinimapTargetState targetState)
        {
            object aircraft;

            targetState = new MinimapTargetState();
            aircraft = GetLocalPlayerAircraft();
            if (aircraft == null)
            {
                aircraft = GetFallbackAircraftTarget();
            }

            if (aircraft != null && TryReadAircraftTargetState(aircraft, out targetState))
            {
                _lastAircraftTarget = aircraft;
                return true;
            }

            _lastAircraftTarget = null;
            return TryReadLocalPlayerTargetState(out targetState);
        }

        private object GetFallbackAircraftTarget()
        {
            object cachedAircraft = _lastAircraftTarget;

            if (cachedAircraft != null && IsUnityObjectAlive(cachedAircraft))
            {
                return cachedAircraft;
            }

            return FindPrimaryLocalAircraft();
        }

        private object GetLocalPlayerAircraft()
        {
            object flightScene;
            object localPlayer;

            if (!EnsureFlightSceneMembersResolved())
            {
                return null;
            }

            flightScene = GetPropertyValue(_flightSceneInstanceProperty, null);
            if (flightScene == null)
            {
                return null;
            }

            localPlayer = GetPropertyValue(_flightSceneLocalPlayerProperty, flightScene);
            if (localPlayer == null)
            {
                return null;
            }

            EnsureFlightScenePlayerMembersResolved(localPlayer.GetType());
            return GetPropertyValue(_playerAircraftProperty, localPlayer);
        }

        private bool TryReadLocalPlayerTargetState(out MinimapTargetState targetState)
        {
            object flightScene;
            object localPlayer;
            Vector3 playerScenePosition;
            Vector3 playerDisplayPosition;
            Vector3 playerRotation;

            targetState = new MinimapTargetState();
            if (!EnsureFlightSceneMembersResolved())
            {
                return false;
            }

            flightScene = GetPropertyValue(_flightSceneInstanceProperty, null);
            if (flightScene == null)
            {
                return false;
            }

            localPlayer = GetPropertyValue(_flightSceneLocalPlayerProperty, flightScene);
            if (localPlayer == null || !EnsureFlightScenePlayerMembersResolved(localPlayer.GetType()))
            {
                return false;
            }

            if (!TryReadVector3Property(_playerFramePositionProperty, localPlayer, out playerScenePosition) &&
                !TryReadVector3Property(_playerGlobalPositionProperty, localPlayer, out playerScenePosition))
            {
                return false;
            }

            targetState.FocusPosition = playerScenePosition;
            targetState.AircraftPosition = playerScenePosition;
            targetState.HasFocusPosition = true;
            targetState.HasAircraftPosition = true;
            targetState.SourceName = "Flight Player";
            targetState.DisplayPosition = TryReadVector3Property(_playerGlobalPositionProperty, localPlayer, out playerDisplayPosition)
                ? playerDisplayPosition
                : playerScenePosition;
            targetState.HasDisplayPosition = true;

            if (TryReadVector3Property(_playerRotationProperty, localPlayer, out playerRotation))
            {
                targetState.HeadingDegrees = playerRotation.y;
                targetState.HasHeading = true;
            }

            return true;
        }

        private bool TryReadAircraftTargetState(object aircraft, out MinimapTargetState targetState)
        {
            Vector3 aircraftScenePosition;
            Vector3 aircraftDisplayPosition;
            Vector3 aircraftRotation;
            Vector3 aircraftVelocity;
            float airSpeed;
            float altitude;

            targetState = new MinimapTargetState();
            if (aircraft == null || !EnsureAircraftMembersResolved(aircraft.GetType()))
            {
                return false;
            }

            if (!TryReadVector3Property(_aircraftPositionProperty, aircraft, out aircraftScenePosition) &&
                !TryReadVector3Property(_aircraftGlobalPositionProperty, aircraft, out aircraftScenePosition))
            {
                return false;
            }

            targetState.FocusPosition = aircraftScenePosition;
            targetState.AircraftPosition = aircraftScenePosition;
            targetState.HasFocusPosition = true;
            targetState.HasAircraftPosition = true;
            targetState.SourceName = "Flight Aircraft";
            targetState.DisplayPosition = TryReadVector3Property(_aircraftGlobalPositionProperty, aircraft, out aircraftDisplayPosition)
                ? aircraftDisplayPosition
                : aircraftScenePosition;
            targetState.HasDisplayPosition = true;

            if (TryReadVector3Property(_aircraftRotationProperty, aircraft, out aircraftRotation))
            {
                targetState.HeadingDegrees = aircraftRotation.y;
                targetState.HasHeading = true;
            }

            if (TryReadVector3Property(_aircraftVelocityProperty, aircraft, out aircraftVelocity))
            {
                targetState.LinearSpeedMetersPerSecond = aircraftVelocity.magnitude;
                targetState.GroundSpeedMetersPerSecond = new Vector2(aircraftVelocity.x, aircraftVelocity.z).magnitude;
                targetState.VerticalSpeedMetersPerSecond = aircraftVelocity.y;
                targetState.HasLinearSpeed = true;
                targetState.HasGroundSpeed = true;
                targetState.HasVerticalSpeed = true;
            }
            else if (TryReadFloatProperty(_aircraftAirSpeedProperty, aircraft, out airSpeed))
            {
                targetState.LinearSpeedMetersPerSecond = airSpeed;
                targetState.GroundSpeedMetersPerSecond = airSpeed;
                targetState.HasLinearSpeed = true;
                targetState.HasGroundSpeed = true;
            }

            if (TryReadFloatProperty(_aircraftAltitudeProperty, aircraft, out altitude))
            {
                targetState.AltitudeMeters = altitude;
                targetState.HasAltitude = true;
            }

            return true;
        }

        private object FindPrimaryLocalAircraft()
        {
            UnityEngine.Object[] aircraftObjects;

            if (!EnsureAircraftTypeResolved())
            {
                return null;
            }

            aircraftObjects = UnityObjectFinder.FindObjectsOfType(_aircraftScriptType);

            for (int index = 0; index < aircraftObjects.Length; index++)
            {
                if (IsPrimaryLocalAircraft(aircraftObjects[index]))
                {
                    return aircraftObjects[index];
                }
            }

            return aircraftObjects.Length > 0 ? aircraftObjects[0] : null;
        }

        private static bool IsUnityObjectAlive(object unityObject)
        {
            UnityEngine.Object typedObject = unityObject as UnityEngine.Object;
            return typedObject != null;
        }

        private bool IsPrimaryLocalAircraft(object aircraft)
        {
            object rawValue = GetPropertyValue(_aircraftIsPrimaryLocalPlayerProperty, aircraft);
            return rawValue is bool && (bool)rawValue;
        }

        private bool EnsureFlightSceneMembersResolved()
        {
            BindingFlags staticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            if (_flightSceneScriptType != null && _flightSceneInstanceProperty != null)
            {
                return true;
            }

            _flightSceneScriptType = FindType(FlightSceneScriptTypeName);
            if (_flightSceneScriptType == null)
            {
                return false;
            }

            _flightSceneInstanceProperty = _flightSceneScriptType.GetProperty("Instance", staticFlags);
            _flightSceneLocalPlayerProperty = _flightSceneScriptType.GetProperty("LocalPlayer", instanceFlags);
            return _flightSceneInstanceProperty != null && _flightSceneLocalPlayerProperty != null;
        }

        private bool EnsureFlightScenePlayerMembersResolved(Type playerType)
        {
            BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            if (_flightScenePlayerType == playerType && _playerAircraftProperty != null)
            {
                return true;
            }

            _flightScenePlayerType = playerType;
            _playerAircraftProperty = playerType.GetProperty("Aircraft", instanceFlags);
            _playerFramePositionProperty = playerType.GetProperty("FramePosition", instanceFlags);
            _playerGlobalPositionProperty = playerType.GetProperty("GlobalPosition", instanceFlags);
            _playerRotationProperty = playerType.GetProperty("Rotation", instanceFlags);
            return _playerAircraftProperty != null ||
                   _playerFramePositionProperty != null ||
                   _playerGlobalPositionProperty != null;
        }

        private bool EnsureAircraftMembersResolved(Type aircraftType)
        {
            BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            if (_aircraftScriptType == aircraftType && _aircraftPositionProperty != null)
            {
                return true;
            }

            _aircraftScriptType = aircraftType;
            _aircraftPositionProperty = aircraftType.GetProperty("Position", instanceFlags);
            _aircraftGlobalPositionProperty = aircraftType.GetProperty("GlobalPosition", instanceFlags);
            _aircraftRotationProperty = aircraftType.GetProperty("Rotation", instanceFlags);
            _aircraftVelocityProperty = aircraftType.GetProperty("Velocity", instanceFlags);
            _aircraftAirSpeedProperty = aircraftType.GetProperty("AirSpeed", instanceFlags);
            _aircraftAltitudeProperty = aircraftType.GetProperty("Altitude", instanceFlags);
            _aircraftIsPrimaryLocalPlayerProperty = aircraftType.GetProperty("IsPrimaryLocalPlayer", instanceFlags);
            return _aircraftPositionProperty != null || _aircraftGlobalPositionProperty != null;
        }

        private bool EnsureAircraftTypeResolved()
        {
            if (_aircraftScriptType == null)
            {
                _aircraftScriptType = FindType(AircraftScriptTypeName);
            }

            if (_aircraftScriptType == null)
            {
                return false;
            }

            EnsureAircraftMembersResolved(_aircraftScriptType);
            return true;
        }

        private bool TryReadVector3Property(PropertyInfo property, object instance, out Vector3 value)
        {
            object rawValue;

            value = Vector3.zero;
            rawValue = GetPropertyValue(property, instance);
            if (!(rawValue is Vector3))
            {
                return false;
            }

            value = (Vector3)rawValue;
            return true;
        }

        private bool TryReadFloatProperty(PropertyInfo property, object instance, out float value)
        {
            object rawValue;

            value = 0f;
            rawValue = GetPropertyValue(property, instance);
            if (!(rawValue is float))
            {
                return false;
            }

            value = (float)rawValue;
            return true;
        }

        private object GetPropertyValue(PropertyInfo property, object instance)
        {
            if (property == null)
            {
                return null;
            }

            try
            {
                return property.GetValue(instance, null);
            }
            catch (Exception exception)
            {
                LogWarningOnce(ref _hasLoggedPropertyReadFailure, "Failed to read flight target property " + property.Name + ": " + exception.Message);
                return null;
            }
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
