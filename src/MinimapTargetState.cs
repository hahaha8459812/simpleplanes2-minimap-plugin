using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal struct MinimapTargetState
    {
        public bool HasFocusPosition;
        public bool HasAircraftPosition;
        public bool HasHeading;
        public bool HasLinearSpeed;
        public bool HasGroundSpeed;
        public bool HasAltitude;
        public bool HasVerticalSpeed;
        public bool HasDisplayPosition;
        public Vector3 FocusPosition;
        public Vector3 AircraftPosition;
        public Vector3 DisplayPosition;
        public float HeadingDegrees;
        public float LinearSpeedMetersPerSecond;
        public float GroundSpeedMetersPerSecond;
        public float AltitudeMeters;
        public float VerticalSpeedMetersPerSecond;
        public string SourceName;
    }
}
