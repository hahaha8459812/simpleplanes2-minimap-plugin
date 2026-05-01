using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal static class MapLineClipper
    {
        public static bool TryClipLineToRect(Rect rect, Vector2 start, Vector2 end, out Vector2 clippedStart, out Vector2 clippedEnd)
        {
            float startFactor = 0f;
            float endFactor = 1f;
            float deltaX = end.x - start.x;
            float deltaY = end.y - start.y;

            clippedStart = start;
            clippedEnd = end;

            if (!TryClipEdge(-deltaX, start.x - rect.xMin, ref startFactor, ref endFactor) ||
                !TryClipEdge(deltaX, rect.xMax - start.x, ref startFactor, ref endFactor) ||
                !TryClipEdge(-deltaY, start.y - rect.yMin, ref startFactor, ref endFactor) ||
                !TryClipEdge(deltaY, rect.yMax - start.y, ref startFactor, ref endFactor))
            {
                return false;
            }

            clippedStart = new Vector2(start.x + startFactor * deltaX, start.y + startFactor * deltaY);
            clippedEnd = new Vector2(start.x + endFactor * deltaX, start.y + endFactor * deltaY);
            return true;
        }

        private static bool TryClipEdge(float edgeDirection, float edgeDistance, ref float startFactor, ref float endFactor)
        {
            float ratio;

            if (Mathf.Abs(edgeDirection) < 0.0001f)
            {
                return edgeDistance >= 0f;
            }

            ratio = edgeDistance / edgeDirection;
            if (edgeDirection < 0f)
            {
                if (ratio > endFactor)
                {
                    return false;
                }

                if (ratio > startFactor)
                {
                    startFactor = ratio;
                }

                return true;
            }

            if (ratio < startFactor)
            {
                return false;
            }

            if (ratio < endFactor)
            {
                endFactor = ratio;
            }

            return true;
        }
    }
}
