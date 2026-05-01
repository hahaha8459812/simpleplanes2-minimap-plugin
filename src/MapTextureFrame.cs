using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal struct MapTextureFrame
    {
        public Texture Texture;
        public Vector3 CenterPosition;
        public float SpanMeters;
        public float WidthMeters;
        public float HeightMeters;
        public float RotationDegrees;

        public bool IsValid
        {
            get { return Texture != null && GetWidthMeters() > 0f && GetHeightMeters() > 0f; }
        }

        public float GetWidthMeters()
        {
            return WidthMeters > 0f ? WidthMeters : SpanMeters;
        }

        public float GetHeightMeters()
        {
            return HeightMeters > 0f ? HeightMeters : SpanMeters;
        }
    }
}
