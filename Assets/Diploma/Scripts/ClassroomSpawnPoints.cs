using System;
using UnityEngine;

namespace DiplomaVR
{
    public static class ClassroomSpawnPoints
    {
        public static Transform Get(int index)
        {
            ClassroomSpawnPoint[] points =
               UnityEngine.Object.FindObjectsByType<ClassroomSpawnPoint>(
                    FindObjectsSortMode.None
                );

            if (points == null || points.Length == 0)
                return null;

            System.Array.Sort(
                points,
                (a, b) => string.CompareOrdinal(a.name, b.name)
            );

            index = Mathf.Clamp(index, 0, points.Length - 1);

            return points[index].transform;
        }
    }
}