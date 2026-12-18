using System;
using UnityEngine;

namespace FirstShift
{
    [Serializable] public struct FloorBounds
    {
        public float minX, maxX, minZ, maxZ;
        public bool Contains(Vector3 point) =>
            point.x >= minX && point.x <= maxX && point.z >= minZ && point.z <= maxZ;
    }

    [Serializable] public sealed class WaitingFloor
    {
        public const int SurfaceLayer = 10;
        public const float PaintHeight = .029f;
        public string id;
        public FloorBounds waiting, vehicle, besideLoad, floor;
        public Vector3 approachEye, sideEye, lookAt;

        public static WaitingFloor Load() =>
            JsonUtility.FromJson<WaitingFloor>(Resources.Load<TextAsset>("Bay/waiting-area").text);

        public string Classify(Vector3 point)
        {
            if (waiting.Contains(point)) return "stop_and_report";
            if (vehicle.Contains(point)) return "use_vehicle_shortcut";
            if (besideLoad.Contains(point)) return "beside_load";
            return "outside_waiting_area";
        }

        // Only the nearest physical surface can receive the marker. The floor's paint
        // has several thin mesh layers, so store a common floor datum for replay.
        public bool TryPoint(RaycastHit hit, Transform bay, out Vector3 point,FloorBounds? bounds=null)
        {
            point = bay.InverseTransformPoint(hit.point);
            if (hit.collider.gameObject.layer != SurfaceLayer || Vector3.Dot(hit.normal, bay.up) < .9f ||
                point.y < -.005f || point.y > PaintHeight || !(bounds??floor).Contains(point)) return false;
            point.y = 0;
            return true;
        }
    }
}
