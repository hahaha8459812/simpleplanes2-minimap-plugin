using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal static class HarmonyInputPatch
    {
        public static void Install(Harmony harmony, ManualLogSource logger)
        {
            PatchInputMouseButtonMethod(harmony, logger, "GetMouseButton");
            PatchInputMouseButtonMethod(harmony, logger, "GetMouseButtonDown");
            PatchInputMouseButtonMethod(harmony, logger, "GetMouseButtonUp");
            PatchInputAxisMethod(harmony, logger, "GetAxis");
            PatchInputAxisMethod(harmony, logger, "GetAxisRaw");
            PatchInputKeyMethod(harmony, logger, "GetKey");
            PatchInputKeyMethod(harmony, logger, "GetKeyDown");
            PatchInputKeyMethod(harmony, logger, "GetKeyUp");
        }

        private static void PatchInputMouseButtonMethod(Harmony harmony, ManualLogSource logger, string methodName)
        {
            MethodInfo targetMethod;
            MethodInfo prefixMethod;

            targetMethod = AccessTools.Method(typeof(Input), methodName, new[] { typeof(int) });
            prefixMethod = AccessTools.Method(typeof(HarmonyInputPatch), "BlockMouseButtonWhenPointerOverMinimapPrefix");
            if (targetMethod == null || prefixMethod == null)
            {
                logger.LogWarning("UnityEngine.Input." + methodName + " patch target was not found.");
                return;
            }

            PatchTargetMethod(harmony, logger, targetMethod, prefixMethod, "UnityEngine.Input." + methodName);
        }

        private static void PatchInputAxisMethod(Harmony harmony, ManualLogSource logger, string methodName)
        {
            MethodInfo targetMethod;
            MethodInfo prefixMethod;

            targetMethod = AccessTools.Method(typeof(Input), methodName, new[] { typeof(string) });
            prefixMethod = AccessTools.Method(typeof(HarmonyInputPatch), "BlockMouseAxisWhenPointerOverMinimapPrefix");
            if (targetMethod == null || prefixMethod == null)
            {
                logger.LogWarning("UnityEngine.Input." + methodName + " patch target was not found.");
                return;
            }

            PatchTargetMethod(harmony, logger, targetMethod, prefixMethod, "UnityEngine.Input." + methodName);
        }

        private static void PatchInputKeyMethod(Harmony harmony, ManualLogSource logger, string methodName)
        {
            MethodInfo targetMethod;
            MethodInfo prefixMethod;

            targetMethod = AccessTools.Method(typeof(Input), methodName, new[] { typeof(KeyCode) });
            prefixMethod = AccessTools.Method(typeof(HarmonyInputPatch), "BlockLargeMapNavigationKeyPrefix");
            if (targetMethod == null || prefixMethod == null)
            {
                logger.LogWarning("UnityEngine.Input." + methodName + " patch target was not found.");
                return;
            }

            PatchTargetMethod(harmony, logger, targetMethod, prefixMethod, "UnityEngine.Input." + methodName);
        }

        private static void PatchTargetMethod(Harmony harmony, ManualLogSource logger, MethodInfo targetMethod, MethodInfo prefixMethod, string label)
        {
            try
            {
                harmony.Patch(targetMethod, prefix: new HarmonyMethod(prefixMethod));
                logger.LogInfo("Patched " + label + " for minimap input capture.");
            }
            catch (Exception exception)
            {
                logger.LogWarning("Failed to patch " + label + " for minimap input capture: " + exception.Message);
            }
        }

        private static bool BlockMouseButtonWhenPointerOverMinimapPrefix(ref bool __result)
        {
            if (!InputCapture.ShouldBlockMouseInput)
            {
                return true;
            }

            __result = false;
            return false;
        }

        private static bool BlockMouseAxisWhenPointerOverMinimapPrefix(string axisName, ref float __result)
        {
            if (InputCapture.IsInternalInputReadActive ||
                !InputCapture.ShouldBlockMouseInput ||
                !IsMouseAxis(axisName))
            {
                return true;
            }

            __result = 0f;
            return false;
        }

        private static bool BlockLargeMapNavigationKeyPrefix(KeyCode key, ref bool __result)
        {
            if (InputCapture.IsInternalInputReadActive ||
                !InputCapture.ShouldBlockLargeMapKeyboardInput ||
                !IsLargeMapNavigationKey(key))
            {
                return true;
            }

            __result = false;
            return false;
        }

        private static bool IsMouseAxis(string axisName)
        {
            return string.Equals(axisName, "Mouse X", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(axisName, "Mouse Y", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(axisName, "Mouse ScrollWheel", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLargeMapNavigationKey(KeyCode key)
        {
            return key == KeyCode.W ||
                   key == KeyCode.A ||
                   key == KeyCode.S ||
                   key == KeyCode.D;
        }
    }
}
