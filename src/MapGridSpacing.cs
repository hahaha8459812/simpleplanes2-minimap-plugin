using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal static class MapGridSpacing
    {
        private const float MinimumGridStepMeters = 1f;
        private const float DefaultTargetGridPixels = 70f;

        public static float GetStepMeters(float visibleWidthMeters, float contentWidthPixels)
        {
            float safeVisibleWidthMeters = Mathf.Max(MinimumGridStepMeters, visibleWidthMeters);
            float safeContentWidthPixels = Mathf.Max(1f, contentWidthPixels);
            float targetGridCount = Mathf.Max(1f, safeContentWidthPixels / DefaultTargetGridPixels);
            float targetStepMeters = safeVisibleWidthMeters / targetGridCount;

            return Mathf.Max(MinimumGridStepMeters, GetNearestNiceDistanceMeters(targetStepMeters));
        }

        private static float GetNearestNiceDistanceMeters(float targetMeters)
        {
            if (targetMeters <= MinimumGridStepMeters)
            {
                return MinimumGridStepMeters;
            }

            float magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(targetMeters)));
            float normalized = targetMeters / magnitude;

            if (normalized < 1.5f)
            {
                return magnitude;
            }

            if (normalized < 3.5f)
            {
                return 2f * magnitude;
            }

            if (normalized < 7.5f)
            {
                return 5f * magnitude;
            }

            return 10f * magnitude;
        }
    }
}
