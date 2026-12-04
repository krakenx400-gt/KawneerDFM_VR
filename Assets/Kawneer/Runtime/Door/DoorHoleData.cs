#if KAWNEER_READY
using UnityEngine;

namespace Kawneer.DFM
{
    public enum HoleShape { Round, Slot }

    /// <summary>One quiz hole, in door-local coordinates (meters).
    /// Door local frame: X = width (left/right as seen from the front), Y = up (0 = bottom of door),
    /// Z = depth (front face at Z = 0, facing -Z). Generated from the Kawneer STEP file (inches x 0.0254).</summary>
    [System.Serializable]
    public struct HoleDef
    {
        public int index;              // 1..8, quiz order
        public string name;            // short human-readable name
        public Vector3 position;       // center of the hole mouth, door-local
        public Vector3 axis;           // unit vector pointing OUT of the material through the mouth
        public HoleShape shape;
        public float width;            // diameter (round) or slot width
        public float length;           // slot overall length (== width for round)
        public bool through;
        public bool manufacturable;    // can the vertical-spindle CNC make it with the door lying face-up?
        public float drillDepth;       // how deep the demo tool plunges (visual)
    }

    public static class DoorHoleData
    {
        public const float DoorWidth = 1.1826875f;   // 46.5625 in
        public const float DoorHeight = 2.4018875f;  // 94.5625 in
        public const float DoorDepth = 0.05715f;     // 2.25 in

        static readonly Vector3 Front = new Vector3(0f, 0f, -1f);
        static readonly Vector3 Up = new Vector3(0f, 1f, 0f);

        public static readonly HoleDef[] Holes =
        {
            new HoleDef { index = 1, name = "Slot - left stile, top",      position = new Vector3(-0.56556f, 2.24692f, 0f), axis = Front, shape = HoleShape.Slot,  width = 0.00635f, length = 0.05004f, through = true,  manufacturable = true,  drillDepth = 0.006f },
            new HoleDef { index = 2, name = "Slot - left stile, middle",   position = new Vector3(-0.56556f, 1.23092f, 0f), axis = Front, shape = HoleShape.Slot,  width = 0.00635f, length = 0.05004f, through = true,  manufacturable = true,  drillDepth = 0.006f },
            new HoleDef { index = 3, name = "Slot - left stile, bottom",   position = new Vector3(-0.56556f, 0.21492f, 0f), axis = Front, shape = HoleShape.Slot,  width = 0.00635f, length = 0.05004f, through = true,  manufacturable = true,  drillDepth = 0.006f },
            new HoleDef { index = 4, name = "1/2\" hole - right stile (blind)", position = new Vector3(0.53019f, 1.10747f, 0f), axis = Front, shape = HoleShape.Round, width = 0.01275f, length = 0.01275f, through = false, manufacturable = true,  drillDepth = 0.012f },
            new HoleDef { index = 5, name = "3/4\" thru hole - right stile", position = new Vector3(0.52969f, 1.03744f, 0f), axis = Front, shape = HoleShape.Round, width = 0.01905f, length = 0.01905f, through = true,  manufacturable = true,  drillDepth = 0.062f },
            new HoleDef { index = 6, name = "Oval thru slot - right stile", position = new Vector3(0.52918f, 0.93742f, 0f), axis = Front, shape = HoleShape.Slot,  width = 0.02222f, length = 0.03818f, through = true,  manufacturable = true,  drillDepth = 0.062f },
            new HoleDef { index = 7, name = "3/8\" inside hole - bottom rail, left",  position = new Vector3(-0.45152f, 0.08995f, 0.02697f), axis = Up, shape = HoleShape.Round, width = 0.00952f, length = 0.00952f, through = true, manufacturable = false, drillDepth = 0.004f },
            new HoleDef { index = 8, name = "3/8\" inside hole - bottom rail, right", position = new Vector3(0.45171f, 0.08995f, 0.02690f),  axis = Up, shape = HoleShape.Round, width = 0.00952f, length = 0.00952f, through = true, manufacturable = false, drillDepth = 0.004f },
        };

        // Explanations shown after each answer --------------------------------------------
        public static string WhyCorrect(HoleDef h)
        {
            return h.manufacturable
                ? "When the door lies flat in the mill, this hole points straight UP. The spindle plunges straight down, so it CAN make it."
                : "This hole is on the INSIDE edge. With the door lying flat it points SIDEWAYS (horizontal). The spindle only plunges straight down, so it CANNOT make it.";
        }

        public static string WhyWrong(HoleDef h)
        {
            return h.manufacturable
                ? "This hole is on the face that points UP in the mill. A vertical spindle plunges straight down into it, so it CAN be made."
                : "This hole is horizontal when the door lies flat. The spindle can only plunge straight down, so it CANNOT reach it.";
        }
    }
}

#endif
