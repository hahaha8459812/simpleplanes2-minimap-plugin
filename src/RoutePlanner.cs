using System.Collections.Generic;
using UnityEngine;

namespace SimplePlanes2Minimap
{
    internal sealed class RoutePlanner
    {
        public static readonly string[] LineColorPresets =
        {
            "#ff5a5f",
            "#ffd166",
            "#06d6a0",
            "#4dabf7",
            "#b197fc",
            "#f783ac",
            "#f59f00",
            "#69db7c",
            "#ffffff",
            "#74c0fc",
            "#a9e34b",
            "#ff922b",
            "#da77f2",
            "#63e6be",
            "#ffa8a8",
            "#ced4da"
        };

        private readonly List<Vector3> _waypoints = new List<Vector3>();

        public IList<Vector3> Waypoints
        {
            get { return _waypoints; }
        }

        public int Count
        {
            get { return _waypoints.Count; }
        }

        public void AddWaypoint(Vector3 waypointPosition)
        {
            _waypoints.Add(waypointPosition);
        }

        public void RemoveLastWaypoint()
        {
            if (_waypoints.Count == 0)
            {
                return;
            }

            _waypoints.RemoveAt(_waypoints.Count - 1);
        }

        public void Clear()
        {
            _waypoints.Clear();
        }

        public float GetTotalDistanceMeters()
        {
            float totalDistanceMeters = 0f;
            for (int waypointIndex = 1; waypointIndex < _waypoints.Count; waypointIndex++)
            {
                totalDistanceMeters += GetHorizontalDistanceMeters(_waypoints[waypointIndex - 1], _waypoints[waypointIndex]);
            }

            return totalDistanceMeters;
        }

        public static float GetHorizontalDistanceMeters(Vector3 firstPosition, Vector3 secondPosition)
        {
            float deltaX = secondPosition.x - firstPosition.x;
            float deltaZ = secondPosition.z - firstPosition.z;
            return Mathf.Sqrt(deltaX * deltaX + deltaZ * deltaZ);
        }
    }
}
