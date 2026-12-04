#if KAWNEER_READY
using System.Collections;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Moves the whole XR rig so the user's head ends up on a teleport anchor, facing the anchor's forward.
    /// Teleporting is only done by the game (between the two zones) - there is no free teleport.</summary>
    public class RigTeleporter : MonoBehaviour
    {
        public Transform rigRoot;        // the XR Origin root
        public Transform head;           // the XR camera
        public AudioSource whoosh;

        public static RigTeleporter Instance { get; private set; }
        void Awake()
        {
            Instance = this;
            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        /// <summary>Instantly snap the rig: head above anchor position, looking along anchor forward. Floor = anchor.y.</summary>
        public void SnapTo(Transform anchor)
        {
            if (rigRoot == null || anchor == null) return;
            if (head == null) head = Camera.main != null ? Camera.main.transform : rigRoot;

            // 1) yaw: rotate the rig around the head so the head looks along the anchor forward
            Vector3 headFwd = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (headFwd.sqrMagnitude < 1e-4f) headFwd = Vector3.ProjectOnPlane(rigRoot.forward, Vector3.up);
            Vector3 wantFwd = Vector3.ProjectOnPlane(anchor.forward, Vector3.up);
            float dYaw = Vector3.SignedAngle(headFwd, wantFwd, Vector3.up);
            rigRoot.RotateAround(head.position, Vector3.up, dYaw);

            // 2) translate horizontally so the head is above the anchor
            Vector3 delta = anchor.position - head.position;
            delta.y = 0;
            rigRoot.position += delta;

            // 3) floor height
            var p = rigRoot.position; p.y = anchor.position.y; rigRoot.position = p;

            var boundary = rigRoot.GetComponent<ZoneBoundary>();
            if (boundary != null) boundary.SetZoneFromAnchor(anchor);
        }

        /// <summary>Fade out, whoosh, move, fade in.</summary>
        public IEnumerator TeleportRoutine(Transform anchor, float fadeTime = 0.35f)
        {
            if (whoosh != null) whoosh.Play();
            var fx = ScreenFX.Instance;
            if (fx != null) yield return fx.FadeTo(1f, fadeTime);
            SnapTo(anchor);
            yield return new WaitForSeconds(0.15f);
            if (fx != null) yield return fx.FadeTo(0f, fadeTime);
        }
    }
}

#endif
