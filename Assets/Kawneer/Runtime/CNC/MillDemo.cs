#if KAWNEER_READY
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Kawneer.DFM
{
    /// <summary>The Zone 1 demo program: traces the reach envelope, drills the 6 vertical holes,
    /// then shows why the 2 inside (horizontal) holes cannot be made by a vertical spindle.</summary>
    public class MillDemo : MonoBehaviour
    {
        public GantryCNC cnc;
        public DoorHoles door;          // the door lying flat on the machine
        public InfoScreen screen;       // instruction screen beside the machine (captions)
        public Text machineCaption;     // big caption floating above the machine

        [Header("Speeds (m/s)")]
        public float rapid = 0.55f;
        public float plungeFeed = 0.05f;
        public float slotFeed = 0.04f;
        public float safeClearance = 0.09f;

        public bool Running { get; private set; }

        // Drill order on the machine (by hole index) - keeps travel short
        static readonly int[] DrillOrder = { 3, 2, 1, 4, 5, 6 };
        static readonly int[] ImpossibleOrder = { 7, 8 };

        GameObject arrowRoot;

        void Caption(string big, string small = null)
        {
            if (machineCaption != null)
            {
                machineCaption.text = big;
                var root = machineCaption.transform.parent != null ? machineCaption.transform.parent.gameObject : machineCaption.gameObject;
                root.SetActive(!string.IsNullOrEmpty(big));
            }
            if (screen != null && small != null) screen.SetBody(small);
        }

        public void ResetVisuals()
        {
            Running = false;
            if (door != null) door.ResetAll(true);
            if (cnc != null)
            {
                cnc.SetCutting(false); cnc.SetSpindle(false); cnc.Alarm(false);
                cnc.SetTipLocal(cnc.HomeLocal);
            }
            ClearArrows();
            Caption("");
        }

        public IEnumerator Run(Action onDone = null)
        {
            Running = true;
            ResetVisuals();
            Running = true;
            yield return new WaitForSeconds(0.6f);

            float faceY = door.transform.position.y;   // front face of the flat door (it faces up)
            float safeY = faceY + safeClearance;

            // 1) spindle on, show the reach envelope -----------------------------------------
            Caption("Spindle ON", "The spindle points straight <b>DOWN</b>.\nIt can move left/right and forward/back above the door, and up/down.");
            cnc.SetSpindle(true);
            yield return new WaitForSeconds(1.2f);

            Caption("Reach: anywhere ABOVE the door", "Watch: the spindle can reach any point <b>from above</b>.\nThe green laser shows the spindle direction: always vertical.");
            var corners = DoorCornersWorld(safeY);
            foreach (var c in corners) yield return cnc.MoveTipWorld(c, rapid);
            yield return cnc.MoveTipWorld(corners[0], rapid);

            // 2) drill the six vertical holes --------------------------------------------------
            foreach (int idx in DrillOrder)
            {
                var h = DoorHoleData.Holes[idx - 1];
                yield return DrillHole(h, safeY);
            }

            // 3) the two inside holes: not reachable ------------------------------------------------
            foreach (int idx in ImpossibleOrder)
            {
                var h = DoorHoleData.Holes[idx - 1];
                yield return ShowImpossible(h, safeY);
            }

            // 4) home -----------------------------------------------------------------------------
            Caption("Program finished", "Done! <color=#3ddc84><b>6 holes</b></color> point up and were drilled.\n<color=#ff5a4f><b>2 holes</b></color> point sideways: the spindle could not reach them.");
            ClearArrows();
            yield return cnc.GoHome(rapid);
            cnc.SetSpindle(false);
            yield return new WaitForSeconds(1.5f);
            Caption("");
            Running = false;
            onDone?.Invoke();
        }

        IEnumerator DrillHole(HoleDef h, float safeY)
        {
            var marker = door.Get(h.index);
            Vector3 mouth = door.WorldPos(h);
            Vector3 axis = door.WorldAxis(h);              // points up for these holes
            Vector3 along = door.transform.TransformDirection(Vector3.up); // slot length direction (door local Y)
            float halfTravel = h.shape == HoleShape.Slot ? Mathf.Max(0f, (h.length - h.width) * 0.5f) : 0f;

            Caption("Hole " + h.index + ": points UP  -  CAN drill", "Hole " + h.index + " points <b>straight up</b> when the door lies flat.\nThe vertical spindle plunges right into it.");
            marker.SetState(HoleMarker.State.Orange);

            Vector3 start = mouth - along * halfTravel;
            Vector3 end = mouth + along * halfTravel;
            yield return cnc.MoveTipWorld(new Vector3(start.x, safeY, start.z), rapid);
            yield return cnc.MoveTipWorld(start + axis * 0.008f, rapid * 0.6f);

            cnc.SetCutting(true);
            Vector3 bottomStart = start - axis * h.drillDepth;
            yield return cnc.MoveTipWorld(bottomStart, plungeFeed);
            if (halfTravel > 0)
            {
                Vector3 bottomEnd = end - axis * h.drillDepth;
                yield return cnc.MoveTipWorld(bottomEnd, slotFeed);
                yield return cnc.MoveTipWorld(bottomStart, slotFeed * 1.5f);
            }
            marker.SetPlugVisible(false);
            yield return new WaitForSeconds(0.15f);
            yield return cnc.MoveTipWorld(start + axis * 0.01f, plungeFeed * 2.5f);
            cnc.SetCutting(false);
            marker.SetState(HoleMarker.State.Green);
            yield return cnc.MoveTipWorld(new Vector3(start.x, safeY, start.z), rapid);
        }

        IEnumerator ShowImpossible(HoleDef h, float safeY)
        {
            var marker = door.Get(h.index);
            Vector3 mouth = door.WorldPos(h);
            Vector3 axis = door.WorldAxis(h);   // horizontal for these holes

            Caption("Hole " + h.index + ": points SIDEWAYS", "Hole " + h.index + " is on the <b>inside edge</b> of the bottom rail.\nWith the door lying flat it points <b>sideways</b> (horizontal).");
            marker.SetState(HoleMarker.State.RedFlash);

            // bring the tool right next to the hole, just in front of the edge, as low as it can go
            Vector3 beside = mouth + axis * 0.03f;
            yield return cnc.MoveTipWorld(new Vector3(beside.x, safeY, beside.z), rapid);
            yield return cnc.MoveTipWorld(new Vector3(beside.x, mouth.y + 0.012f, beside.z), rapid * 0.5f);

            // arrows: spindle direction (down, green) vs hole direction (sideways, red) + ghost tool
            ClearArrows();
            arrowRoot = new GameObject("DemoArrows");
            MakeArrow(arrowRoot.transform, cnc.toolTip.position + Vector3.up * 0.22f, Vector3.down, 0.18f, HoleMarker.GreenGlow);
            MakeArrow(arrowRoot.transform, mouth + axis * 0.20f, -axis, 0.17f, HoleMarker.RedGlow);
            MakeGhostTool(arrowRoot.transform, mouth, axis, h.width);
            yield return new WaitForSeconds(1.2f);

            cnc.Alarm(true);
            Caption("Hole " + h.index + ": CANNOT drill", "<color=#ff5a4f><b>The spindle cannot tilt sideways.</b></color>\nThis hole can NOT be made on this machine.");
            yield return new WaitForSeconds(3.2f);
            cnc.Alarm(false);
            marker.SetState(HoleMarker.State.Red);
            ClearArrows();
            yield return cnc.MoveTipWorld(new Vector3(beside.x, safeY, beside.z), rapid * 0.7f);
        }

        Vector3[] DoorCornersWorld(float y)
        {
            float hw = DoorHoleData.DoorWidth * 0.5f, hh = DoorHoleData.DoorHeight;
            var t = door.transform;
            Vector3[] local = { new Vector3(-hw, 0, 0), new Vector3(-hw, hh, 0), new Vector3(hw, hh, 0), new Vector3(hw, 0, 0) };
            var w = new Vector3[4];
            for (int i = 0; i < 4; i++) { w[i] = t.TransformPoint(local[i]); w[i].y = y; }
            return w;
        }

        void ClearArrows()
        {
            if (arrowRoot != null) Destroy(arrowRoot);
            arrowRoot = null;
        }

        static Material GlowMat(Color c, float intensity)
        {
            var a = KawneerAssets.Instance;
            var m = new Material(a != null && a.glowAlpha != null ? a.glowAlpha : new Material(Shader.Find("Kawneer/Glow")));
            m.SetColor("_Color", new Color(c.r, c.g, c.b, 0.9f));
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        /// <summary>Arrow starting at 'start' (tail) and pointing along 'dir' for 'length' meters.</summary>
        public static GameObject MakeArrow(Transform parent, Vector3 start, Vector3 dir, float length, Color c)
        {
            dir.Normalize();
            var root = new GameObject("Arrow");
            root.transform.SetParent(parent, false);
            root.transform.position = start;
            root.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            var mat = GlowMat(c, 1.3f);
            float headLen = length * 0.3f, shaft = length - headLen;

            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col = cyl.GetComponent<Collider>(); if (col != null) Destroy(col);
            cyl.transform.SetParent(root.transform, false);
            cyl.transform.localScale = new Vector3(0.012f, shaft * 0.5f, 0.012f);
            cyl.transform.localPosition = new Vector3(0, shaft * 0.5f, 0);
            cyl.GetComponent<Renderer>().sharedMaterial = mat;

            var head = new GameObject("Head");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0, shaft, 0);
            head.AddComponent<MeshFilter>().sharedMesh = MeshGen.Cone(0.022f, headLen);
            head.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return root;
        }

        static void MakeGhostTool(Transform parent, Vector3 mouth, Vector3 axis, float dia)
        {
            // a translucent red cutter lying sideways, pointing into the hole: "this is what you would need"
            var ghost = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            var col = ghost.GetComponent<Collider>(); if (col != null) Destroy(col);
            ghost.name = "GhostTool";
            ghost.transform.SetParent(parent, false);
            float len = 0.16f;
            ghost.transform.position = mouth + axis * (len * 0.5f + 0.004f);
            ghost.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            ghost.transform.localScale = new Vector3(Mathf.Max(dia, 0.008f), len * 0.5f, Mathf.Max(dia, 0.008f));
            ghost.GetComponent<Renderer>().sharedMaterial = GlowMat(new Color(1f, 0.15f, 0.1f), 0.8f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            col = body.GetComponent<Collider>(); if (col != null) Destroy(col);
            body.name = "GhostSpindle";
            body.transform.SetParent(parent, false);
            body.transform.position = mouth + axis * (len + 0.004f + 0.09f);
            body.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
            body.transform.localScale = new Vector3(0.09f, 0.09f, 0.09f);
            var m = GlowMat(new Color(1f, 0.15f, 0.1f), 0.5f);
            m.SetColor("_Color", new Color(1f, 0.15f, 0.1f, 0.35f));
            body.GetComponent<Renderer>().sharedMaterial = m;
        }
    }
}

#endif
