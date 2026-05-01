using System;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal static class UnityObjectFinder
    {
        private static readonly MethodInfo FindObjectsByTypeMethod = typeof(UnityEngine.Object).GetMethod(
            "FindObjectsByType",
            BindingFlags.Static | BindingFlags.Public,
            null,
            new[] { typeof(Type), typeof(FindObjectsSortMode) },
            null);

        private static readonly MethodInfo FindObjectsOfTypeMethod = typeof(UnityEngine.Object).GetMethod(
            "FindObjectsOfType",
            BindingFlags.Static | BindingFlags.Public,
            null,
            new[] { typeof(Type) },
            null);

        private static readonly MethodInfo FindObjectsOfTypeAllMethod = typeof(Resources).GetMethod(
            "FindObjectsOfTypeAll",
            BindingFlags.Static | BindingFlags.Public,
            null,
            new[] { typeof(Type) },
            null);
        private static ManualLogSource _logger;
        private static bool _hasLoggedActiveFindFailure;
        private static bool _hasLoggedInactiveFindFailure;

        public static void SetLogger(ManualLogSource logger)
        {
            _logger = logger;
        }

        public static UnityEngine.Object[] FindObjectsOfType(Type type)
        {
            object result;

            if (type == null)
            {
                return new UnityEngine.Object[0];
            }

            try
            {
                if (FindObjectsByTypeMethod != null)
                {
                    result = FindObjectsByTypeMethod.Invoke(null, new object[] { type, FindObjectsSortMode.None });
                    return result as UnityEngine.Object[] ?? new UnityEngine.Object[0];
                }

                if (FindObjectsOfTypeMethod != null)
                {
                    result = FindObjectsOfTypeMethod.Invoke(null, new object[] { type });
                    return result as UnityEngine.Object[] ?? new UnityEngine.Object[0];
                }
            }
            catch (Exception exception)
            {
                LogWarningOnce(ref _hasLoggedActiveFindFailure, "Failed to find active Unity objects of type " + type.FullName + ": " + exception.Message);
            }

            return new UnityEngine.Object[0];
        }

        public static UnityEngine.Object[] FindObjectsOfTypeIncludingInactive(Type type)
        {
            object result;

            if (type == null || FindObjectsOfTypeAllMethod == null)
            {
                return new UnityEngine.Object[0];
            }

            try
            {
                result = FindObjectsOfTypeAllMethod.Invoke(null, new object[] { type });
                return result as UnityEngine.Object[] ?? new UnityEngine.Object[0];
            }
            catch (Exception exception)
            {
                LogWarningOnce(ref _hasLoggedInactiveFindFailure, "Failed to find Unity objects including inactive objects of type " + type.FullName + ": " + exception.Message);
                return new UnityEngine.Object[0];
            }
        }

        private static void LogWarningOnce(ref bool hasLogged, string message)
        {
            if (hasLogged || _logger == null)
            {
                return;
            }

            hasLogged = true;
            _logger.LogWarning(message);
        }
    }
}
