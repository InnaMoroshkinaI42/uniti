using System;
using UnityEngine;
using Unity.XR.CoreUtils;
using XRMultiplayer;
using System.Diagnostics;

namespace DiplomaVR
{
    public class ClassroomVRSpawnManager : MonoBehaviour
    {
        private bool spawnApplied;

        private void Update()
        {
            if (spawnApplied)
                return;

            XRINetworkPlayer player = XRINetworkPlayer.LocalPlayer;

            if (player == null || !player.IsSpawned)
                return;

            XROrigin origin = FindAnyObjectByType<XROrigin>();

            if (origin == null || origin.Camera == null)
                return;

            ClassroomSpawnPoint[] points =
                FindObjectsByType<ClassroomSpawnPoint>(
                    FindObjectsSortMode.None
                );

            if (points == null || points.Length == 0)
                return;

            Array.Sort(
                points,
                (a, b) => string.CompareOrdinal(a.name, b.name)
            );

            int index = (int)(
                XRINetworkGameManager.LocalId % (ulong)points.Length
            );

            Transform spawn = points[index].transform;

            float yawDifference = Mathf.DeltaAngle(
                origin.Camera.transform.eulerAngles.y,
                spawn.eulerAngles.y
            );

            origin.transform.Rotate(
                Vector3.up,
                yawDifference,
                Space.World
            );

            origin.transform.position +=
                spawn.position - origin.Camera.transform.position;

            spawnApplied = true;

            UnityEngine.Debug.Log(
                "Игрок появился в точке: " + spawn.name
            );
        }
    }
}