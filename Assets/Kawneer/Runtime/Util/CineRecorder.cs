#if KAWNEER_READY && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Kawneer.DFM
{
    /// <summary>Editor-only "film crew": plays through the app and films each moment with several moving cinematic
    /// cameras at once (depth of field, bloom, grade, motion blur). Each camera of each take is written straight to an
    /// H.264 MP4 in ../_cine/. Started from Kawneer > Record Cinematic Takes (Play mode).</summary>
    public class CineRecorder : MonoBehaviour
    {
        const int RW = 2560, RH = 1440, OW = 1920, OH = 1080;
        public string outRoot;

        GameFlow flow; QuizController quiz; GantryCNC cnc;
        Camera xrCam; Transform rightC, leftC;
        readonly List<Behaviour> disabled = new List<Behaviour>();
        Vector3 headLocal0;
        UniversalRenderPipelineAsset urp; bool hdr0;
        RenderTexture rtBig, rtSmall; Texture2D tex;
        Vector3 M, front, right;            // mill centre, operator direction, machine long axis
        int cullNoCtrl = ~0;

        class Shot
        {
            public string name; public Camera cam; public MediaEncoder enc; public DepthOfField dof;
            public Func<float, (Vector3 pos, Vector3 look, float fov)> path;
            public Vector3 sPos, sLook; public bool init; public float smooth = 0.18f; public bool showCtrl;
        }

        IEnumerator Start()
        {
            flow = FindFirstObjectByType<GameFlow>();
            quiz = flow != null ? flow.quiz : FindFirstObjectByType<QuizController>();
            cnc = FindFirstObjectByType<GantryCNC>();
            xrCam = Camera.main;
            if (flow == null || quiz == null || cnc == null || xrCam == null) { Debug.LogError("[Kawneer] Cine: scene objects missing"); yield break; }
            while (flow.CurrentPhase != GameFlow.Phase.Welcome) yield return null;
            yield return new WaitForSeconds(2.6f);

            Setup();
            var scr = flow.zone1Screen;
            Vector3 scrC = Center(scr.transform), scrN = -scr.transform.forward;
            Vector3 hallC = new Vector3(0, 0, 5);

            // ---------- take 0: establishing (welcome screen up)
            yield return Take("t0_establish", 6.5f, new[] {
                MakeShot("crane", t => { float k = Ease(t / 6.5f);
                    var p0 = M + front * 7.5f - right * 5.5f + Vector3.up * 7.0f; var p1 = M + front * 3.4f - right * 1.6f + Vector3.up * 2.3f;
                    return (Vector3.Lerp(p0, p1, k), Vector3.Lerp(M + Vector3.up * 0.2f, M + Vector3.up * 0.9f, k), 46f); }),
                MakeShot("racks", t => { float k = t / 6.5f; var rc = RackCenter();
                    var p = rc - Vector3.forward * 3.2f + Vector3.right * Mathf.Lerp(-4.5f, -1.0f, k) + Vector3.up * (1.3f - rc.y);
                    return (new Vector3(p.x, 1.35f, p.z), new Vector3(p.x + 1.6f, 1.6f, rc.z), 40f); }),
                MakeShot("screen", t => { float k = Ease(t / 6.5f); var r = Vector3.Cross(Vector3.up, scrN).normalized;
                    return (Vector3.Lerp(scrC + scrN * 2.4f + r * 1.1f - Vector3.up * 0.2f, scrC + scrN * 1.25f + r * 0.35f, k), scrC, 36f); }),
            }, null);

            // start + watch demo
            yield return PressUntil(() => flow.CurrentPhase == GameFlow.Phase.Instructions);
            yield return PressUntil(() => flow.CurrentPhase == GameFlow.Phase.Demo);

            // ---------- take 1: the whole demo, four angles
            Vector3 tipS = cnc.toolTip.position;
            yield return Take("t1_demo", 90f, new[] {
                MakeShot("close", t => { var tip = cnc.toolTip.position;
                    return (tip + front * 0.55f + right * 0.30f + Vector3.up * 0.10f, tip + Vector3.down * 0.03f, 32f); }, 0.10f),
                MakeShot("orbit", t => { float a = -60f + t * 5.5f; var dir = Quaternion.AngleAxis(a, Vector3.up) * front;
                    return (M + dir * 3.8f + Vector3.up * 2.3f, M + Vector3.up * 0.85f, 40f); }),
                MakeShot("top", t => { var tip = cnc.toolTip.position; var c = new Vector3(tip.x, M.y + 0.85f, tip.z);
                    c = Vector3.Lerp(new Vector3(M.x, c.y, M.z), c, 0.55f);
                    return (c + Vector3.up * 3.6f + front * 0.01f, c, 46f); }, 0.08f),
                MakeShot("low", t => { var tip = cnc.toolTip.position; float along = Vector3.Dot(tip - M, right);
                    var p = M + front * 1.75f + right * (along * 0.8f - 0.6f) + Vector3.up * 0.98f;
                    return (p, tip + Vector3.down * 0.05f, 30f); }, 0.08f),
            }, null, () => flow.CurrentPhase == GameFlow.Phase.Choice);

            // go to the test
            yield return PressUntil(() => flow.CurrentPhase == GameFlow.Phase.Quiz);
            yield return WaitGame(0.6f);

            var D = quiz.door.transform; Vector3 doorC = D.position + Vector3.up * 1.2f;
            Vector3 n = Vector3.ProjectOnPlane(flow.zone2Anchor.position - D.position, Vector3.up).normalized;
            Vector3 dr = Vector3.Cross(Vector3.up, n).normalized;

            // ---------- take 2: hole 1 -> YES (correct)
            yield return Take("t2_hole1", 4.6f, QuizShots(n, dr, doorC, 4.6f, 1), t => {
                AimAt(t > 0.9f ? Btn(quiz.lectern.buttonA) : (Vector3?)null);
                if (Once(t, 2.0f)) flow.DebugAnswer(true);
            });
            yield return Until(() => HoleState(2) == HoleMarker.State.PulseBlue, 4f);
            // ---------- take 3: hole 2 -> NO (wrong) -> red
            yield return Take("t3_wrong", 4.2f, QuizShots(n, dr, doorC, 4.2f, 2), t => {
                AimAt(t > 0.6f ? Btn(quiz.lectern.buttonB) : (Vector3?)null);
                if (Once(t, 1.5f)) flow.DebugAnswer(false);
            });
            // replay quickly
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Instructions, 8f);
            yield return PressUntil(() => flow.CurrentPhase == GameFlow.Phase.Demo);
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Choice, 12f);
            yield return PressUntil(() => flow.CurrentPhase == GameFlow.Phase.Quiz);
            yield return WaitGame(0.4f);

            // ---------- take 4: montage, holes 1-6 turn green one after another
            float pause0 = quiz.correctPause; quiz.correctPause = 0.9f;
            float lastAnswer = -10f;
            yield return Take("t4_montage", 14f, new[] {
                MakeShot("macro", t => HoleMacro(CurrentHole(), n, dr), 0.14f),
                MakeShot("wide", t => (doorC + n * 3.3f + dr * 1.3f + Vector3.up * 0.1f, doorC + Vector3.down * 0.1f, 40f)),
                MakeShot("arc", t => { var dir = Quaternion.AngleAxis(Mathf.Lerp(40f, -40f, t / 14f), Vector3.up) * n;
                    return (doorC + dir * 2.4f + Vector3.up * 0.25f, doorC, 44f); }),
            }, t => {
                int ch = CurrentHole();
                if (ch >= 1 && ch <= 6 && HoleState(ch) == HoleMarker.State.PulseBlue && t - lastAnswer > 1.0f) { flow.DebugAnswer(true); lastAnswer = t; }
            }, () => HoleState(7) == HoleMarker.State.PulseBlue);
            quiz.correctPause = pause0;

            // ---------- take 5: hole 7 (inside edge) -> NO
            yield return Take("t5_hole7", 4.4f, QuizShots(n, dr, doorC, 4.4f, 7), t => {
                AimAt(t > 1.0f ? Btn(quiz.lectern.buttonB) : (Vector3?)null);
                if (Once(t, 2.0f)) flow.DebugAnswer(false);
            });
            yield return Until(() => HoleState(8) == HoleMarker.State.PulseBlue, 4f);
            flow.DebugAnswer(false);
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Passed, 2f);
            // ---------- take 6: passed
            Vector3 qs = Center(quiz.screen.transform), ql = Center(quiz.lectern.transform);
            yield return Take("t6_passed", 5f, new[] {
                MakeShot("crane", t => { float k = Ease(t / 5f);
                    return (Vector3.Lerp(doorC + n * 2.6f + dr * 0.9f + Vector3.down * 0.7f, doorC + n * 3.4f + dr * 0.5f + Vector3.up * 0.9f, k),
                            Vector3.Lerp(D.position + Vector3.up * 0.4f, qs, k), 42f); }),
                MakeShot("lectern", t => { var ln = -quiz.lectern.transform.forward; float k = Ease(t / 5f);
                    return (Vector3.Lerp(ql + ln * 0.9f + dr * 0.35f, ql + ln * 0.6f + dr * 0.15f, k), ql, 34f); }),
            }, null);

            Restore();
            Debug.Log("[Kawneer] Cinematic takes saved to " + outRoot);
        }

        // ------------------------------------------------------------------ shots
        Shot[] QuizShots(Vector3 n, Vector3 dr, Vector3 doorC, float dur, int hole)
        {
            return new[] {
                MakeShot("macro", t => HoleMacro(hole, n, dr), 0.12f),
                MakeShot("arc", t => { var dir = Quaternion.AngleAxis(Mathf.Lerp(-32f, 18f, t / dur), Vector3.up) * n;
                    return (doorC + dir * 2.9f + Vector3.up * 0.35f, doorC + Vector3.down * 0.15f, 42f); }),
                MakeShot("ots", t => { var head = xrCam.transform.position; var fwd = Vector3.ProjectOnPlane(xrCam.transform.forward, Vector3.up).normalized;
                    var rr = Vector3.Cross(Vector3.up, fwd);
                    var look = Vector3.Lerp(Center(quiz.lectern.transform), quiz.door.WorldPos(DoorHoleData.Holes[hole - 1]), 0.35f);
                    return (head - fwd * 0.55f + rr * 0.32f + Vector3.up * 0.12f, look, 50f); }, 0.15f, true),
            };
        }

        (Vector3, Vector3, float) HoleMacro(int hole, Vector3 n, Vector3 dr)
        {
            hole = Mathf.Clamp(hole, 1, 8);
            var h = DoorHoleData.Holes[hole - 1];
            var hp = quiz.door.WorldPos(h); var ax = quiz.door.WorldAxis(h);
            if (Mathf.Abs(Vector3.Dot(ax, Vector3.up)) > 0.9f)        // inside edge: look down at the rail from the opening
                return (hp + Vector3.up * 0.26f + n * 0.30f + dr * (h.position.x < 0 ? 0.12f : -0.12f), hp, 32f);
            float side = h.position.x < 0 ? -1f : 1f;
            return (hp + ax * 0.34f + dr * (0.10f * side) + Vector3.up * 0.05f, hp, 30f);
        }

        Shot MakeShot(string name, Func<float, (Vector3, Vector3, float)> path, float smooth = 0.18f, bool showCtrl = false)
        {
            var s = new Shot { name = name, path = path, smooth = smooth, showCtrl = showCtrl };
            return s;
        }

        // ------------------------------------------------------------------ takes
        float lastT = -1;
        bool Once(float t, float at) => lastT < at && t >= at;

        IEnumerator Take(string take, float maxSeconds, Shot[] shots, Action<float> step, Func<bool> stopWhen = null)
        {
            int layer = 24;
            foreach (var s in shots) { BuildCamera(s, layer++); }
            var attr = new VideoTrackAttributes { frameRate = new MediaRational(30), width = OW, height = OH, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High };
            foreach (var s in shots) s.enc = new MediaEncoder(Path.Combine(outRoot, take + "_" + s.name + ".mp4"), attr);
            Time.captureFramerate = 30;
            int f = 0; lastT = -1; float stopAt = -1;
            while (true)
            {
                float t = f / 30f;
                step?.Invoke(t);
                lastT = t;
                PoseRig();
                foreach (var s in shots) PoseShot(s, t);
                var fxq = xrCam.transform.Find("ScreenFX_Quad");        // head-locked vignette: XR view only
                if (fxq != null) fxq.gameObject.layer = 30;
                yield return new WaitForEndOfFrame();
                foreach (var s in shots) { RenderShot(s); s.enc.AddFrame(tex); }
                f++;
                if (t >= maxSeconds) break;
                if (stopWhen != null && stopAt < 0 && stopWhen()) stopAt = t;
                if (stopAt >= 0 && t > stopAt + 1.0f) break;
            }
            foreach (var s in shots) { s.enc.Dispose(); Destroy(s.cam.transform.parent.gameObject); }
            Time.captureFramerate = 0;
            Debug.Log($"[Kawneer] Cine take {take}: {f} frames x {shots.Length} cameras");
        }

        IEnumerator PressUntil(Func<bool> cond)
        {
            float guard = 0;
            while (!cond() && guard < 60f) { flow.DebugPressPrimary(); PoseRig(); yield return new WaitForSeconds(0.35f); guard += 0.35f; }
        }

        IEnumerator Until(Func<bool> cond, float timeScale)
        {
            Time.timeScale = timeScale; float guard = 0;
            while (!cond() && guard < 120f) { PoseRig(); guard += Time.unscaledDeltaTime; yield return null; }
            Time.timeScale = 1f;
        }

        IEnumerator WaitGame(float s) { float t = 0; while (t < s) { PoseRig(); t += Time.deltaTime; yield return null; } }

        // ------------------------------------------------------------------ camera + post
        void BuildCamera(Shot s, int layer)
        {
            var root = new GameObject("Cine_" + s.name);
            var go = new GameObject("Cam"); go.transform.SetParent(root.transform, false);
            var cam = go.AddComponent<Camera>();
            cam.enabled = false; cam.nearClipPlane = 0.02f; cam.farClipPlane = 200f;
            cam.cullingMask = s.showCtrl ? ~0 : cullNoCtrl;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            cam.allowHDR = true; cam.allowMSAA = true;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.volumeLayerMask = (1 << 31) | (1 << layer);
            s.cam = cam;
            // per-camera depth of field
            var vgo = new GameObject("DOF"); vgo.transform.SetParent(root.transform, false); vgo.layer = layer;
            var vol = vgo.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 60;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            s.dof = prof.Add<DepthOfField>(true);
            s.dof.mode.Override(DepthOfFieldMode.Bokeh); s.dof.focalLength.Override(40f); s.dof.aperture.Override(8.0f); s.dof.focusDistance.Override(3f);
            vol.sharedProfile = prof;
        }

        void PoseShot(Shot s, float t)
        {
            var (p, l, fov) = s.path(t);
            if (!s.init) { s.sPos = p; s.sLook = l; s.init = true; }
            float a = s.smooth >= 0.99f ? 1f : Mathf.Clamp01(s.smooth * 2.2f);
            s.sPos = Vector3.Lerp(s.sPos, p, a); s.sLook = Vector3.Lerp(s.sLook, l, a);
            var ct = s.cam.transform;
            ct.position = s.sPos;
            var dir = s.sLook - s.sPos;
            var up = Mathf.Abs(Vector3.Dot(dir.normalized, Vector3.up)) > 0.97f ? front : Vector3.up;
            ct.rotation = Quaternion.LookRotation(dir, up);
            s.cam.fieldOfView = fov;
            s.dof.focusDistance.Override(Mathf.Max(0.1f, dir.magnitude));
            s.dof.focalLength.Override(Mathf.Lerp(28f, 45f, Mathf.InverseLerp(50f, 28f, fov)));
        }

        void RenderShot(Shot s)
        {
            s.cam.targetTexture = rtBig;
            var req = new RenderPipeline.StandardRequest { destination = rtBig };
            if (RenderPipeline.SupportsRenderRequest(s.cam, req)) RenderPipeline.SubmitRenderRequest(s.cam, req); else s.cam.Render();
            s.cam.targetTexture = null;
            Graphics.Blit(rtBig, rtSmall);
            var a = RenderTexture.active; RenderTexture.active = rtSmall;
            tex.ReadPixels(new Rect(0, 0, OW, OH), 0, 0); tex.Apply(false);
            RenderTexture.active = a;
        }

        void Setup()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null) { hdr0 = urp.supportsHDR; urp.supportsHDR = true; }
            rtBig = new RenderTexture(RW, RH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            rtSmall = new RenderTexture(OW, OH, 0, RenderTextureFormat.ARGB32);
            tex = new Texture2D(OW, OH, TextureFormat.RGBA32, false);

            var c = cnc.transform; M = c.position; M.y = 0;
            front = Vector3.ProjectOnPlane(flow.zone1Anchor.position - M, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(c.right, Vector3.up).normalized;

            // global cinematic grade on layer 31
            var g = new GameObject("CineGrade"); g.layer = 31; g.transform.SetParent(transform, false);
            var vol = g.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var tm = p.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bl = p.Add<Bloom>(true); bl.intensity.Override(0.9f); bl.threshold.Override(0.95f); bl.scatter.Override(0.72f);
            var vg = p.Add<Vignette>(true); vg.intensity.Override(0.27f); vg.smoothness.Override(0.5f);
            var ca = p.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.contrast.Override(14f); ca.saturation.Override(6f);
            var st = p.Add<SplitToning>(true); st.shadows.Override(new Color(0.36f, 0.52f, 0.58f)); st.highlights.Override(new Color(0.62f, 0.55f, 0.47f)); st.balance.Override(-10f);
            var mb = p.Add<MotionBlur>(true); mb.intensity.Override(0.35f); mb.quality.Override(MotionBlurQuality.High);
            var fg = p.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.18f);
            var ab = p.Add<ChromaticAberration>(true); ab.intensity.Override(0.06f);
            vol.sharedProfile = p;

            // drive the XR rig ourselves (like a trainee) and keep the controllers out of the third-person shots
            headLocal0 = xrCam.transform.localPosition;
            foreach (var b in xrCam.GetComponents<Behaviour>()) if (b.GetType().Name.Contains("TrackedPoseDriver") && b.enabled) { b.enabled = false; disabled.Add(b); }
            foreach (var tr in xrCam.transform.root.GetComponentsInChildren<Transform>(true))
            {
                var nm = tr.name;
                if (!nm.Contains("Controller") || nm.Contains("Teleport") || nm.Contains("Stabilized")) continue;
                bool tpd = false;
                foreach (var b in tr.GetComponents<Behaviour>()) if (b.GetType().Name.Contains("TrackedPoseDriver")) { tpd = true; if (b.enabled) { b.enabled = false; disabled.Add(b); } }
                if (!tpd) continue;
                if (nm.Contains("Right") && rightC == null) rightC = tr; else if (nm.Contains("Left") && leftC == null) leftC = tr;
                foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = 30;
                foreach (var r in tr.GetComponentsInChildren<LineRenderer>(true)) r.gameObject.layer = 30;
            }
            cullNoCtrl = ~(1 << 30);
        }

        void Restore()
        {
            Time.captureFramerate = 0; Time.timeScale = 1;
            if (urp != null) urp.supportsHDR = hdr0;
            foreach (var b in disabled) if (b != null) b.enabled = true;
            if (rtBig != null) rtBig.Release(); if (rtSmall != null) rtSmall.Release();
        }

        // trainee rig: look at the current thing of interest, aim the right controller
        Vector3? aim;
        void AimAt(Vector3? p) { aim = p; }
        void PoseRig()
        {
            var ct = xrCam.transform;
            ct.localPosition = headLocal0;
            Vector3 look;
            if (flow.CurrentPhase == GameFlow.Phase.Quiz || flow.CurrentPhase == GameFlow.Phase.Passed)
            {
                int h = Mathf.Clamp(CurrentHole(), 1, 8);
                look = Vector3.Lerp(quiz.door.WorldPos(DoorHoleData.Holes[h - 1]), Center(quiz.lectern.transform), 0.4f);
            }
            else look = Vector3.Lerp(Center(flow.zone1Screen.transform), cnc.toolTip.position, 0.5f);
            ct.rotation = Quaternion.Slerp(ct.rotation, Quaternion.LookRotation(look - ct.position, Vector3.up), 0.15f);
            if (rightC != null)
            {
                var p = ct.position + ct.right * 0.17f - ct.up * 0.27f + ct.forward * 0.33f; rightC.position = p;
                rightC.rotation = aim.HasValue ? Quaternion.LookRotation(aim.Value - p, ct.up) : ct.rotation * Quaternion.Euler(28, -6, 0);
            }
            if (leftC != null) { leftC.position = ct.position - ct.right * 0.19f - ct.up * 0.30f + ct.forward * 0.29f; leftC.rotation = ct.rotation * Quaternion.Euler(34, 8, 0); }
        }

        // ------------------------------------------------------------------ helpers
        int CurrentHole()
        {
            for (int i = 1; i <= 8; i++) if (HoleState(i) == HoleMarker.State.PulseBlue) return i;
            for (int i = 8; i >= 1; i--) if (HoleState(i) == HoleMarker.State.Green || HoleState(i) == HoleMarker.State.RedFlash) return i;
            return 1;
        }
        HoleMarker.State HoleState(int i) => quiz.door != null ? quiz.door.Get(i).state : HoleMarker.State.Off;
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }
        static Vector3 Btn(UnityEngine.UI.Button b) => b != null ? Center(b.transform) : Vector3.zero;
        static Vector3 Center(Transform t)
        {
            var rt = t as RectTransform; if (rt == null) rt = t.GetComponentInChildren<RectTransform>();
            if (rt == null) return t.position;
            var c = new Vector3[4]; rt.GetWorldCorners(c); return (c[0] + c[2]) * 0.5f;
        }
        Vector3 rackC; bool rackInit;
        Vector3 RackCenter()
        {
            if (rackInit) return rackC;
            var b = new Bounds(); bool has = false;
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.name.Contains("Rack")) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
            rackC = has ? b.center : new Vector3(0, 2, 13); rackInit = true; return rackC;
        }
    }
}
#endif
