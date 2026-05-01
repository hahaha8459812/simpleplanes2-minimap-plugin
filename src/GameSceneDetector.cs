using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class GameSceneDetector
    {
        private const string SceneManagerTypeName = "Assets.Scripts.Scenes.SceneManager";
        private const string GameStateTypeName = "Assets.Scripts.GameState";
        private const string DesignerUiScriptTypeName = "Assets.Scripts.Design.UI.DesignerUIScript";
        private const string DesignerScreenInputScriptTypeName = "Assets.Scripts.Design.UI.Input.DesignerScreenInputScript";
        private Type _sceneManagerType;
        private PropertyInfo _sceneManagerInstanceProperty;
        private PropertyInfo _sceneManagerInDesignerSceneProperty;
        private PropertyInfo _sceneManagerInDesignerProperty;
        private PropertyInfo _sceneManagerInFlightSceneProperty;
        private Type _gameStateType;
        private PropertyInfo _gameStateInstanceProperty;
        private PropertyInfo _gameStateIsInDesignerProperty;
        private PropertyInfo _gameStateIsInLevelProperty;
        private Type _designerUiScriptType;
        private Type _designerScreenInputScriptType;
        private SceneMode _lastSceneMode = SceneMode.Unknown;
        private bool _hasActiveDesignerUiObject;
        private float _nextResolveTime;
        private float _nextDesignerUiObjectCheckTime;
        private readonly ManualLogSource _logger;
        private bool _hasLoggedObjectFindFailure;
        private bool _hasLoggedPropertyReadFailure;

        public GameSceneDetector(ManualLogSource logger)
        {
            _logger = logger;
        }

        public SceneMode CurrentSceneMode
        {
            get { return _lastSceneMode; }
        }

        public void Update()
        {
            TryResolveTypesIfDue();
            _lastSceneMode = ReadCurrentSceneMode();
        }

        private void TryResolveTypesIfDue()
        {
            if (Time.unscaledTime < _nextResolveTime)
            {
                return;
            }

            _nextResolveTime = Time.unscaledTime + 2f;
            ResolveSceneManagerMembers();
            ResolveGameStateMembers();
            ResolveDesignerUiTypes();
        }

        private SceneMode ReadCurrentSceneMode()
        {
            SceneMode sceneMode;

            if (TryReadSceneManagerMode(out sceneMode))
            {
                return sceneMode;
            }

            if (HasActiveDesignerUiObject())
            {
                return SceneMode.Designer;
            }

            if (TryReadGameStateMode(out sceneMode))
            {
                return sceneMode;
            }

            return SceneMode.Unknown;
        }

        private bool TryReadSceneManagerMode(out SceneMode sceneMode)
        {
            object sceneManager;
            bool isInDesigner;
            bool isInFlight;

            sceneMode = SceneMode.Unknown;
            if (_sceneManagerInstanceProperty == null)
            {
                return false;
            }

            sceneManager = GetPropertyValue(_sceneManagerInstanceProperty, null);
            if (sceneManager == null)
            {
                return false;
            }

            if (TryReadBoolProperty(_sceneManagerInFlightSceneProperty, sceneManager, out isInFlight) && isInFlight)
            {
                sceneMode = SceneMode.Flight;
                return true;
            }

            if ((TryReadBoolProperty(_sceneManagerInDesignerSceneProperty, sceneManager, out isInDesigner) && isInDesigner) ||
                (TryReadBoolProperty(_sceneManagerInDesignerProperty, sceneManager, out isInDesigner) && isInDesigner))
            {
                sceneMode = SceneMode.Designer;
                return true;
            }

            return false;
        }

        private bool TryReadGameStateMode(out SceneMode sceneMode)
        {
            object gameState;
            bool isInDesigner;
            bool isInLevel;

            sceneMode = SceneMode.Unknown;
            if (_gameStateInstanceProperty == null)
            {
                return false;
            }

            gameState = GetPropertyValue(_gameStateInstanceProperty, null);
            if (gameState == null)
            {
                return false;
            }

            if (TryReadBoolProperty(_gameStateIsInDesignerProperty, gameState, out isInDesigner) && isInDesigner)
            {
                sceneMode = SceneMode.Designer;
                return true;
            }

            if (TryReadBoolProperty(_gameStateIsInLevelProperty, gameState, out isInLevel) && isInLevel)
            {
                sceneMode = SceneMode.Flight;
                return true;
            }

            return false;
        }

        private void ResolveSceneManagerMembers()
        {
            BindingFlags staticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            if (_sceneManagerType == null)
            {
                _sceneManagerType = FindType(SceneManagerTypeName);
            }

            if (_sceneManagerType == null)
            {
                return;
            }

            _sceneManagerInstanceProperty = _sceneManagerType.GetProperty("Instance", staticFlags);
            _sceneManagerInDesignerSceneProperty = _sceneManagerType.GetProperty("InDesignerScene", instanceFlags);
            _sceneManagerInDesignerProperty = _sceneManagerType.GetProperty("InDesigner", instanceFlags);
            _sceneManagerInFlightSceneProperty = _sceneManagerType.GetProperty("InFlightScene", instanceFlags);
        }

        private void ResolveGameStateMembers()
        {
            BindingFlags staticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            if (_gameStateType == null)
            {
                _gameStateType = FindType(GameStateTypeName);
            }

            if (_gameStateType == null)
            {
                return;
            }

            _gameStateInstanceProperty = _gameStateType.GetProperty("Instance", staticFlags);
            _gameStateIsInDesignerProperty = _gameStateType.GetProperty("IsInDesigner", instanceFlags);
            _gameStateIsInLevelProperty = _gameStateType.GetProperty("IsInLevel", instanceFlags);
        }

        private void ResolveDesignerUiTypes()
        {
            if (_designerUiScriptType == null)
            {
                _designerUiScriptType = FindType(DesignerUiScriptTypeName);
            }

            if (_designerScreenInputScriptType == null)
            {
                _designerScreenInputScriptType = FindType(DesignerScreenInputScriptTypeName);
            }
        }

        private bool HasActiveDesignerUiObject()
        {
            if (Time.unscaledTime < _nextDesignerUiObjectCheckTime)
            {
                return _hasActiveDesignerUiObject;
            }

            _nextDesignerUiObjectCheckTime = Time.unscaledTime + 0.5f;
            _hasActiveDesignerUiObject = HasActiveObjectOfType(_designerUiScriptType) ||
                                         HasActiveObjectOfType(_designerScreenInputScriptType);
            return _hasActiveDesignerUiObject;
        }

        private bool HasActiveObjectOfType(Type type)
        {
            UnityEngine.Object[] unityObjects;

            if (type == null)
            {
                return false;
            }

            try
            {
                unityObjects = UnityObjectFinder.FindObjectsOfType(type);
            }
            catch (Exception exception)
            {
                LogWarningOnce(ref _hasLoggedObjectFindFailure, "Failed to query designer UI objects: " + exception.Message);
                return false;
            }

            for (int index = 0; index < unityObjects.Length; index++)
            {
                if (IsUnityObjectActive(unityObjects[index]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsUnityObjectActive(UnityEngine.Object unityObject)
        {
            Behaviour behaviour = unityObject as Behaviour;
            if (behaviour != null)
            {
                return behaviour.isActiveAndEnabled &&
                       behaviour.gameObject != null &&
                       behaviour.gameObject.activeInHierarchy;
            }

            GameObject gameObject = unityObject as GameObject;
            if (gameObject != null)
            {
                return gameObject.activeInHierarchy;
            }

            Component component = unityObject as Component;
            return component != null &&
                   component.gameObject != null &&
                   component.gameObject.activeInHierarchy;
        }

        private bool TryReadBoolProperty(PropertyInfo property, object instance, out bool value)
        {
            object rawValue;

            value = false;
            rawValue = GetPropertyValue(property, instance);
            if (!(rawValue is bool))
            {
                return false;
            }

            value = (bool)rawValue;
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
                LogWarningOnce(ref _hasLoggedPropertyReadFailure, "Failed to read scene state property " + property.Name + ": " + exception.Message);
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
