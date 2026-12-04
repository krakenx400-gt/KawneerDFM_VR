#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Keeps the user's head inside the current zone's area (physical walking and thumbstick moving),
    /// by shifting the XR rig back. Lets the user lean, kneel and walk around in front of the door, but never behind it.</summary>
    [DefaultExecutionOrder(1000)]
    public class ZoneBoundary : MonoBehaviour
    {
        public Transform head;
        public ZoneArea currentArea;

        void Awake()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        public void SetZoneFromAnchor(Transform anchor)
        {
            var area = anchor != null ? anchor.GetComponent<ZoneArea>() : null;
            if (area != null) currentArea = area;
        }

        void LateUpdate()
        {
            if (currentArea == null) return;
            if (head == null) { if (Camera.main == null) return; head = Camera.main.transform; }
            Vector3 p = head.position;
            Vector3 clamped = currentArea.Clamp(p);
            Vector3 corr = clamped - p; corr.y = 0;
            if (corr.sqrMagnitude > 1e-8f) transform.position += corr;
        }
    }
}

#endif
