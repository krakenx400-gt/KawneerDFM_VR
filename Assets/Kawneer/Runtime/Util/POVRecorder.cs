#if KAWNEER_READY && UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Kawneer.DFM
{
    /// <summary>Editor-only: plays through the app like a trainee and records first-person clips (JPG frames at 30 fps
    /// game time) into Screenshots/POV/&lt;clip&gt;/. Started from Kawneer > Record POV Clips (Play mode).</summary>
    public class POVRecorder : MonoBehaviour
    {
        const int RW = 2560, RH = 1440;      // rendered size (supersampled)
        const int OW = 1920, OH = 1080;      // saved size
        public string outRoot;

        GameFlow flow; QuizController quiz; GantryCNC cnc;
        Camera cam; Transform rightC, leftC;
        readonly List<Behaviour> disabled = new List<Behaviour>();
        Vector3 camLocal0;
        Vector3 look, lookSmooth; bool lookInit;
        Vector3? aim;
        float crouch;                        // meters the head goes down
        RenderTexture rtBig, rtSmall; Texture2D tex;
        public bool Done { get; private set; }

        IEnumerator Start()
        {
            flow = FindFirstObjectByType<GameFlow>();
            quiz = flow != null ? flow.quiz : FindFirstObjectByType<QuizController>();
            cnc = FindFirstObjectByType<GantryCNC>();
            cam = Camera.main;
            if (flow == null || quiz == null || cam == null) { Debug.LogError("[Kawneer] POV: scene objects missing"); yield break; }

            // wait until the welcome screen is up and the start-up re-snaps are over
            while (flow.CurrentPhase != GameFlow.Phase.Welcome) yield return null;
            yield return new WaitForSeconds(2.6f);

            TakeOverRig();
            rtBig = new RenderTexture(RW, RH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            rtSmall = new RenderTexture(OW, OH, 0, RenderTextureFormat.ARGB32);
            tex = new Texture2D(OW, OH, TextureFormat.RGB24, false);

            var scr = flow.zone1Screen;
            // 1) welcome -> Start
            yield return Rec("01_welcome", 3.0f, t => {
                look = Center(scr.transform);
                aim = t > 0.9f ? Btn(scr.buttonA) : (Vector3?)null;
                if (Once(t, 2.0f)) flow.DebugPressPrimary();
            });
            // 2) instructions -> Watch Demo
            yield return Rec("02_instructions", 2.6f, t => {
                look = Center(scr.transform);
                aim = Btn(scr.buttonA);
                if (Once(t, 1.7f)) flow.DebugPressPrimary();
            });
            // 3) the whole mill demo, looking at the tool
            yield return Rec("03_demo", 80f, t => {
                aim = null;
                var tip = cnc != null && cnc.toolTip != null ? cnc.toolTip.position : Center(scr.transform);
                var mc = cnc != null ? cnc.transform.position + Vector3.up * 0.9f : tip;
                look = Vector3.Lerp(mc, tip, 0.75f);
            }, () => flow.CurrentPhase == GameFlow.Phase.Choice, 15);
            // 4) choice -> Go to Test, teleport
            yield return Rec("04_gototest", 5.0f, t => {
                if (flow.CurrentPhase == GameFlow.Phase.Quiz || t > 3.2f) { look = DoorLook(1, 0.35f); aim = null; }
                else { look = Center(scr.transform); aim = t > 0.6f && t < 2.2f ? Btn(scr.buttonA) : (Vector3?)null; }
                if (Once(t, 1.6f)) flow.DebugPressPrimary();
            });
            yield return Until(() => HoleState(1) == HoleMarker.State.PulseBlue, 1f);
            // 5) hole 1: YES (correct, green)
            yield return Rec("05_hole1_yes", 4.2f, t => {
                look = DoorLook(1, t < 1.0f ? 0.2f : 0.5f);
                aim = t > 1.0f ? Btn(quiz.lectern.buttonA) : (Vector3?)null;
                if (Once(t, 2.0f)) flow.DebugAnswer(true);
            });
            yield return Until(() => HoleState(2) == HoleMarker.State.PulseBlue, 4f);
            // 6) hole 2: NO (wrong) -> red flash, vignette, back to the mill
            yield return Rec("06_hole2_wrong", 7.5f, t => {
                look = flow.CurrentPhase == GameFlow.Phase.Quiz || flow.CurrentPhase == GameFlow.Phase.Passed || t < 6f ? DoorLook(2, 0.45f) : Center(scr.transform);
                aim = t > 0.9f && t < 4.5f ? Btn(quiz.lectern.buttonB) : (Vector3?)null;
                if (Once(t, 1.8f)) flow.DebugAnswer(false);
            });
            // fast-forward: replay demo, go to test, answer 1..6
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Instructions, 8f);
            flow.DebugPressPrimary();
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Choice, 10f);
            flow.DebugPressPrimary();
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Quiz, 4f);
            yield return Until(() => { if (HoleState(7) == HoleMarker.State.PulseBlue) return true; flow.DebugAnswer(true); return false; }, 8f);
            // 7) hole 7 (inside edge): crouch, look, answer NO (correct)
            yield return Rec("07_hole7_no", 5.5f, t => {
                crouch = Mathf.SmoothStep(0, 0.55f, Mathf.Clamp01((t - 0.2f) / 1.4f)) * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 4.4f) / 1.0f)));
                look = DoorLook(7, t < 2.6f ? 0.1f : 0.55f);
                aim = t > 2.2f ? Btn(quiz.lectern.buttonB) : (Vector3?)null;
                if (Once(t, 3.1f)) flow.DebugAnswer(false);
            });
            crouch = 0;
            yield return Until(() => HoleState(8) == HoleMarker.State.PulseBlue, 4f);
            flow.DebugAnswer(false);
            yield return Until(() => flow.CurrentPhase == GameFlow.Phase.Passed, 2f);
            // 8) passed
            yield return Rec("08_passed", 3.5f, t => {
                look = Vector3.Lerp(Center(quiz.lectern.transform), Center(quiz.screen.transform), 0.35f);
                aim = null;
            });

            Restore();
            Done = true;
            Debug.Log("[Kawneer] POV clips saved to " + outRoot);
        }

        // ---------------------------------------------------------------- helpers
        float lastT = -1;
        bool Once(float t, float at) { return lastT < at && t >= at; }

        IEnumerator Rec(string clip, float seconds, Action<float> step, Func<bool> stopWhen = null, int fps = 30)
        {
            var dir = Path.Combine(outRoot, clip);
            Directory.CreateDirectory(dir);
            Time.captureFramerate = fps;
            int n = 0; lastT = -1; float extra = -1;
            while (true)
            {
                float t = n / (float)fps;
                step(t);
                lastT = t;
                Pose();
                yield return new WaitForEndOfFrame();
                Capture(Path.Combine(dir, $"f_{n:0000}.jpg"));
                n++;
                if (t >= seconds) break;
                if (stopWhen != null && extra < 0 && stopWhen()) extra = t;
                if (extra >= 0 && t > extra + 0.6f) break;
            }
            Debug.Log($"[Kawneer] POV clip {clip}: {n} frames");
        }

        IEnumerator Until(Func<bool> cond, float timeScale)
        {
            Time.captureFramerate = 0;
            Time.timeScale = timeScale;
            float guard = 0;
            while (!cond() && guard < 120f) { Pose(); guard += Time.unscaledDeltaTime; yield return null; }
            Time.timeScale = 1f;
        }

        void TakeOverRig()
        {
            camLocal0 = cam.transform.localPosition;
            foreach (var b in cam.GetComponents<Behaviour>())
                if (b.GetType().Name.Contains("TrackedPoseDriver") && b.enabled) { b.enabled = false; disabled.Add(b); }
            var rig = cam.transform.root;
            foreach (var tr in rig.GetComponentsInChildren<Transform>(true))
            {
                var n = tr.name;
                if (!n.Contains("Controller") || n.Contains("Teleport") || n.Contains("Stabilized")) continue;
                bool hasTpd = false;
                foreach (var b in tr.GetComponents<Behaviour>())
                    if (b.GetType().Name.Contains("TrackedPoseDriver")) { hasTpd = true; if (b.enabled) { b.enabled = false; disabled.Add(b); } }
                if (!hasTpd) continue;
                if (n.Contains("Right") && rightC == null) rightC = tr;
                else if (n.Contains("Left") && leftC == null) leftC = tr;
            }
        }

        void Restore()
        {
            Time.captureFramerate = 0; Time.timeScale = 1;
            foreach (var b in disabled) if (b != null) b.enabled = true;
            if (rtBig != null) rtBig.Release();
            if (rtSmall != null) rtSmall.Release();
        }

        void Pose()
        {
            var ct = cam.transform;
            ct.localPosition = camLocal0 + Vector3.down * crouch;
            if (!lookInit) { lookSmooth = look; lookInit = true; }
            lookSmooth = Vector3.Lerp(lookSmooth, look, 0.12f);
            float tt = Time.time;
            var dir = (lookSmooth - ct.position).normalized;
            var rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(Mathf.Sin(tt * 0.9f) * 0.5f, Mathf.Sin(tt * 0.6f) * 0.7f, 0);
            ct.rotation = rot;

            if (rightC != null)
            {
                var p = ct.position + ct.right * 0.17f - ct.up * 0.27f + ct.forward * 0.33f;
                rightC.position = p;
                rightC.rotation = aim.HasValue ? Quaternion.LookRotation(aim.Value - p, ct.up) : ct.rotation * Quaternion.Euler(28, -6, 0);
            }
            if (leftC != null)
            {
                var p = ct.position - ct.right * 0.19f - ct.up * 0.30f + ct.forward * 0.29f;
                leftC.position = p;
                leftC.rotation = ct.rotation * Quaternion.Euler(34, 8, 0);
            }
        }

        void Capture(string path)
        {
            var prev = cam.targetTexture;
            cam.targetTexture = rtBig;
            var req = new RenderPipeline.StandardRequest { destination = rtBig };
            if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else cam.Render();
            cam.targetTexture = prev;
            Graphics.Blit(rtBig, rtSmall);                 // bilinear downscale = supersampling
            var a = RenderTexture.active; RenderTexture.active = rtSmall;
            tex.ReadPixels(new Rect(0, 0, OW, OH), 0, 0); tex.Apply();
            RenderTexture.active = a;
            File.WriteAllBytes(path, tex.EncodeToJPG(90));
        }

        HoleMarker.State HoleState(int i) => quiz.door != null ? quiz.door.Get(i).state : HoleMarker.State.Off;

        Vector3 DoorLook(int hole, float towardLectern)
        {
            var h = DoorHoleData.Holes[hole - 1];
            var hp = quiz.door.WorldPos(h);
            var lp = quiz.lectern != null ? Center(quiz.lectern.transform) : hp;
            return Vector3.Lerp(hp, lp, towardLectern);
        }

        static Vector3 Btn(UnityEngine.UI.Button b) => b != null ? Center(b.transform) : Vector3.zero;

        static Vector3 Center(Transform t)
        {
            var rt = t as RectTransform;
            if (rt == null) rt = t.GetComponentInChildren<RectTransform>();
            if (rt == null) return t.position;
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }
    }
}
#endif
