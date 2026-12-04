#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Describes where the user may stand/walk in a zone. Put it on the teleport anchor.</summary>
    public class ZoneArea : MonoBehaviour
    {
        public enum Shape { Circle, FrontHalfCircle }
        public Shape shape = Shape.Circle;
        [Tooltip("Center of the allowed area (for FrontHalfCircle: the point on the object the user inspects).")]
        public Transform center;
        public float radius = 1.0f;
        [Tooltip("FrontHalfCircle only: the user must stay at least this far in front of the center plane.")]
        public float minFrontDistance = 0.25f;
        [Tooltip("FrontHalfCircle only: direction pointing from the object towards the user side.")]
        public Vector3 frontDirection = Vector3.back;

        public Vector3 Center => center != null ? center.position : transform.position;

        /// <summary>Returns the closest allowed horizontal position to p.</summary>
        public Vector3 Clamp(Vector3 p)
        {
            Vector3 c = Center; c.y = p.y;
            Vector3 d = p - c;
            if (shape == Shape.FrontHalfCircle)
            {
                Vector3 f = Vector3.ProjectOnPlane(frontDirection, Vector3.up).normalized;
                float along = Vector3.Dot(d, f);
                if (along < minFrontDistance) d += f * (minFrontDistance - along);
            }
            if (d.magnitude > radius) d = d.normalized * radius;
            return c + d;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            Vector3 c = Center;
            const int n = 48;
            Vector3 prev = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float a = 2 * Mathf.PI * i / n;
                var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
                if (shape == Shape.FrontHalfCircle) p = Clamp(p);
                if (i > 0) Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}

#endif
