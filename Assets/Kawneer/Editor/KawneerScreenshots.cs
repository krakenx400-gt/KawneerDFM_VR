#if KAWNEER_READY
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kawneer.DFM.EditorTools
{
    /// <summary>Kawneer > Capture Screenshots (Play mode): three 4K renders saved to the project's Screenshots folder:
    /// 1) the whole gantry CNC mill, 2) the Zone 1 screen with its buttons, 3) the quiz area with some holes glowing.</summary>
    public static class KawneerScreenshots
    {
        const int W = 3840, H = 2160;
        static int step, frames;
        static bool onlyMillScreen;

        [MenuItem("Kawneer/Capture Mill + Screen Only (Play mode)", priority = 4)]
        static void CaptureMillScreen()
        {
            if (!Application.isPlaying) { EditorUtility.DisplayDialog("Kawneer", "Press Play first.", "OK"); return; }
            onlyMillScreen = true; step = 0; frames = 0;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        [MenuItem("Kawneer/Capture Screenshots (Play mode)", priority = 3)]
        static void Capture()
        {
            if (!Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Kawneer", "Press Play first, then use Kawneer > Capture Screenshots.", "OK");
                return;
            }
            onlyMillScreen = false; step = 0; frames = 0;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!Application.isPlaying) { EditorApplication.update -= Tick; return; }
            if (frames-- > 0) return;
            try
            {
                if (onlyMillScreen)
                {
                    switch (step++)
                    {
                        case 0: PrepareScreen(); frames = 20; break;
                        case 1: ShotMillScreen(); Done(); break;
                    }
                    return;
                }
                switch (step++)
                {
                    case 0: ShotMill(); frames = 2; break;
                    case 1: PrepareScreen(); frames = 20; break;
                    case 2: ShotScreen(); frames = 2; break;
                    case 3: ShotMillScreen(); frames = 2; break;
                    case 4: PrepareQuiz(); frames = 45; break;
                    case 5: ShotQuiz(); Done(); break;
                }
            }
            catch (System.Exception e) { Debug.LogException(e); EditorApplication.update -= Tick; }
        }

        static string Dir()
        {
            var d = Path.Combine(Directory.GetCurrentDirectory(), "Screenshots");
            Directory.CreateDirectory(d);
            return d;
        }

        static void Done()
        {
            EditorApplication.update -= Tick;
            Debug.Log("[Kawneer] Screenshots saved to " + Dir() + "  (stop Play to reset the scene)");
        }

        // ---------- shots ----------

        static void ShotMill()
        {
            var cnc = Object.FindFirstObjectByType<GantryCNC>();
            if (cnc == null) { Debug.LogWarning("[Kawneer] No GantryCNC found"); return; }
            var root = cnc.transform;
            var b = GetBounds(root, 30f);
            // three-quarter view from the operator side, a bit above head height
            Vector3 front = -root.forward; if (Vector3.Dot(front, (RigPos() - b.center)) < 0) front = -front;
            Vector3 dir = (Quaternion.AngleAxis(-62f, Vector3.up) * front).normalized;
            dir = (dir + Vector3.up * 0.75f).normalized;
            Render(b.center + Vector3.up * 0.1f, dir, b.extents.magnitude, 42f, 1.08f, "Kawneer_1_Mill.png");
        }

        /// <summary>Closer view from the trainee's side: the gantry mill and the Zone 1 screen together.</summary>
        static void ShotMillScreen()
        {
            var cnc = Object.FindFirstObjectByType<GantryCNC>();
            var flow = Object.FindFirstObjectByType<GameFlow>();
            if (cnc == null || flow == null || flow.zone1Screen == null) return;
            var b = GetBounds(cnc.transform, 30f);
            var sb = GetBounds(flow.zone1Screen.transform, 10f, true);
            Vector3 target = Vector3.Lerp(b.center, sb.center, 0.42f);
            var all = b; all.Encapsulate(sb);
            Vector3 viewer = flow.zone1Anchor != null ? flow.zone1Anchor.position : sb.center - flow.zone1Screen.transform.forward * 3f;
            Vector3 dir = Vector3.ProjectOnPlane(viewer - target, Vector3.up).normalized;
            dir = (Quaternion.AngleAxis(-12f, Vector3.up) * dir + Vector3.up * 0.42f).normalized;
            Render(target, dir, all.extents.magnitude, 46f, 0.72f, "Kawneer_4_MillAndScreen.png");
        }

        static void PrepareScreen()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            if (flow == null || flow.zone1Screen == null) return;
            flow.zone1Screen.Show("Ready for the test?",
                "Want to see the mill again, or move on to the test?",
                "Go to Test", () => { }, "Replay Demo", () => { }, InfoScreen.Blue);
        }

        static void ShotScreen()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            if (flow == null || flow.zone1Screen == null) return;
            var scr = flow.zone1Screen.transform;
            var b = GetBounds(scr, 10f, true);
            Vector3 dir = (Quaternion.AngleAxis(-18f, Vector3.up) * -scr.forward).normalized;
            dir = (dir + Vector3.up * 0.12f).normalized;
            Render(b.center, dir, b.extents.magnitude, 40f, 1.9f, "Kawneer_2_Screen.png");
        }

        static void PrepareQuiz()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var quiz = flow != null ? flow.quiz : Object.FindFirstObjectByType<QuizController>();
            if (quiz == null || quiz.door == null) return;
            quiz.Begin();                                    // shows the question on both screens
            quiz.door.Get(1).SetState(HoleMarker.State.Green);
            quiz.door.Get(2).SetState(HoleMarker.State.Green);
            quiz.door.Get(1).SetLabelVisible(true);
            quiz.door.Get(2).SetLabelVisible(true);
            var cur = quiz.door.Get(3);
            cur.SetState(HoleMarker.State.PulseBlue);
            cur.SetLabelVisible(true);
            if (quiz.screen != null) quiz.screen.SetTitle("Hole 3 of " + DoorHoleData.Holes.Length);
            if (quiz.lectern != null) quiz.lectern.SetTitle("Hole 3 of " + DoorHoleData.Holes.Length);
        }

        static void ShotQuiz()
        {
            var flow = Object.FindFirstObjectByType<GameFlow>();
            var quiz = flow != null ? flow.quiz : Object.FindFirstObjectByType<QuizController>();
            if (quiz == null || quiz.door == null) return;
            var door = quiz.door.transform;
            var b = GetBounds(door, 6f);
            if (quiz.screen != null) b.Encapsulate(GetBounds(quiz.screen.transform, 10f, true));
            if (quiz.lectern != null) b.Encapsulate(GetBounds(quiz.lectern.transform.parent != null ? quiz.lectern.transform.parent : quiz.lectern.transform, 4f));
            Vector3 front = -door.forward;                   // marked face of the upright door faces the user
            if (flow != null && flow.zone2Anchor != null && Vector3.Dot(front, flow.zone2Anchor.position - door.position) < 0) front = -front;
            Vector3 dir = (Quaternion.AngleAxis(10f, Vector3.up) * front).normalized;
            dir = (dir + Vector3.up * 0.18f).normalized;
            Render(b.center + Vector3.up * 0.1f, dir, b.extents.magnitude, 45f, 0.82f, "Kawneer_3_Quiz.png");
        }

        // ---------- helpers ----------

        static Vector3 RigPos() => Camera.main != null ? Camera.main.transform.position : Vector3.zero;

        static Bounds GetBounds(Transform root, float maxSize, bool includeUI = false)
        {
            bool has = false; var b = new Bounds(root.position, Vector3.one * 0.1f);
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer) continue;
                if (r.bounds.size.magnitude > maxSize) continue;          // skip huge helpers (floors, halos)
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
            if (includeUI)
                foreach (var rt in root.GetComponentsInChildren<RectTransform>())
                {
                    var c = new Vector3[4]; rt.GetWorldCorners(c);
                    foreach (var p in c) { if (!has) { b = new Bounds(p, Vector3.zero); has = true; } else b.Encapsulate(p); }
                }
            return b;
        }

        static void Render(Vector3 target, Vector3 dirFromTarget, float radius, float fov, float margin, string file)
        {
            var go = new GameObject("KawneerScreenshotCam");
            var hidden = new List<Renderer>();
            var rig = Camera.main != null ? Camera.main.transform.root : null;
            if (rig != null) foreach (var r in rig.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; hidden.Add(r); }
            try
            {
                var cam = go.AddComponent<Camera>();
                var main = Camera.main;
                if (main != null) { cam.backgroundColor = main.backgroundColor; cam.clearFlags = main.clearFlags; cam.cullingMask = main.cullingMask; }
                cam.fieldOfView = fov;
                cam.nearClipPlane = 0.03f; cam.farClipPlane = 200f;
                cam.stereoTargetEye = StereoTargetEyeMask.None;
                cam.allowMSAA = true;
                float vHalf = fov * 0.5f * Mathf.Deg2Rad;
                float hHalf = Mathf.Atan(Mathf.Tan(vHalf) * W / H);
                float dist = radius * margin / Mathf.Sin(Mathf.Min(vHalf, hHalf) * 1.25f);
                go.transform.position = target + dirFromTarget.normalized * dist;
                go.transform.LookAt(target);

                var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                rt.Create();
                cam.targetTexture = rt;

                var req = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req);
                else cam.Render();

                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                cam.targetTexture = null;

                var path = Path.Combine(Dir(), file);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                rt.Release(); Object.DestroyImmediate(rt);
                Debug.Log("[Kawneer] Saved " + path);
            }
            finally
            {
                Object.DestroyImmediate(go);
                foreach (var r in hidden) if (r != null) r.enabled = true;
            }
        }
    }
}
#endif
