#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Attach to a door instance (root = door-local frame). Creates a HoleMarker for each quiz hole.</summary>
    public class DoorHoles : MonoBehaviour
    {
        [Tooltip("Zone 1: cover the drillable holes with 'uncut' plugs that disappear when the mill drills them.")]
        public bool createPlugs = false;
        [Tooltip("Zone 2: show a floating number next to the active hole.")]
        public bool createLabels = false;

        public HoleMarker[] markers;

        void Awake() { EnsureMarkers(); }

        public void EnsureMarkers()
        {
            if (markers != null && markers.Length == DoorHoleData.Holes.Length && markers[0] != null) return;
            markers = new HoleMarker[DoorHoleData.Holes.Length];
            for (int i = 0; i < markers.Length; i++)
            {
                var h = DoorHoleData.Holes[i];
                markers[i] = HoleMarker.Create(transform, h, createPlugs && h.manufacturable, createLabels);
            }
        }

        public HoleMarker Get(int index1Based) { EnsureMarkers(); return markers[index1Based - 1]; }

        /// <summary>World position of a hole mouth.</summary>
        public Vector3 WorldPos(HoleDef h) => transform.TransformPoint(h.position);
        public Vector3 WorldAxis(HoleDef h) => transform.TransformDirection(h.axis).normalized;

        public void ResetAll(bool plugsVisible)
        {
            EnsureMarkers();
            foreach (var m in markers)
            {
                m.SetState(HoleMarker.State.Off);
                m.SetPlugVisible(plugsVisible);
                m.SetLabelVisible(false);
            }
        }
    }
}

#endif
