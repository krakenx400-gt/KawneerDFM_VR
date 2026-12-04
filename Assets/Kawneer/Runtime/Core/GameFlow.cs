#if KAWNEER_READY
using System.Collections;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Overall game: Welcome (once) -> Instructions -> Mill demo -> Replay / Test -> Quiz -> (wrong: back to mill) / (pass: end).</summary>
    public class GameFlow : MonoBehaviour
    {
        [Header("Zone 1 - CNC")]
        public Transform zone1Anchor;
        public InfoScreen zone1Screen;
        public MillDemo millDemo;

        [Header("Zone 2 - Quiz")]
        public Transform zone2Anchor;
        public QuizController quiz;

        [Header("Rig")]
        public RigTeleporter teleporter;

        [Tooltip("Seconds before the demo starts by itself after the instructions are shown (0 = wait for the button).")]
        public float autoStartDemoAfter = 20f;

        public enum Phase { Welcome, Instructions, Demo, Choice, Teleporting, Quiz, Passed }
        public Phase CurrentPhase { get; private set; }
        public int Attempts { get; private set; }

        public InfoScreen ActiveScreen => CurrentPhase == Phase.Quiz || CurrentPhase == Phase.Passed ? (quiz != null ? quiz.screen : null) : zone1Screen;

        Coroutine countdown;

        IEnumerator Start()
        {
            if (quiz != null)
            {
                quiz.OnFailed += () => StartCoroutine(BackToMill());
                quiz.OnPassed += () => CurrentPhase = Phase.Passed;
                quiz.ResetQuiz();
                if (quiz.screen != null) quiz.screen.Show("DFM Quiz", "Finish the CNC demo first.", null, null);
                if (quiz.lectern != null) quiz.lectern.Show("DFM Quiz", "Finish the CNC demo first.", null, null);
            }
            if (millDemo != null) millDemo.ResetVisuals();
            yield return null;   // let the XR rig initialise its tracking first
            if (teleporter != null) teleporter.SnapTo(zone1Anchor);
            ShowWelcome();
            // re-snap while the headset / simulator pose settles (first frames can report the head at the origin)
            foreach (float t in new[] { 0.3f, 0.6f, 1.0f, 2.0f })
            {
                yield return new WaitForSeconds(t);
                if (teleporter != null && CurrentPhase == Phase.Welcome) teleporter.SnapTo(zone1Anchor);
            }
        }

        void ShowWelcome()
        {
            CurrentPhase = Phase.Welcome;
            SoundBank.Intro();
            zone1Screen.Show("Welcome",
                "Hello, welcome to our project\n<size=78><b>Kawneer DFM Training</b></size>\n\nDesigned by\n<b>Alex Lin, Caleb Messer, and Shiho Nakamura</b>",
                "Start", () => ShowInstructions(false), null, null, InfoScreen.Blue);
        }

        void ShowInstructions(bool again)
        {
            CurrentPhase = Phase.Instructions;
            zone1Screen.Show(again ? "Let's watch again" : "CNC Mill Demo",
                "<b>1.</b>  Watch how the mill moves.\n" +
                "<b>2.</b>  The spindle only plunges <b>straight DOWN</b>.\n" +
                "<b>3.</b>  See which holes it <color=#3ddc84><b>CAN</b></color> reach,\n      and which it <color=#ff5a4f><b>CANNOT</b></color>.",
                "Watch Demo", StartDemo, null, null, again ? InfoScreen.Orange : InfoScreen.Blue);
            if (countdown != null) StopCoroutine(countdown);
            if (autoStartDemoAfter > 0) countdown = StartCoroutine(AutoStart());
        }

        IEnumerator AutoStart()
        {
            float t = autoStartDemoAfter;
            while (t > 0 && CurrentPhase == Phase.Instructions)
            {
                if (t <= 10f) zone1Screen.SetFeedback("Demo starts in " + Mathf.CeilToInt(t) + "...", new Color(0.75f, 0.82f, 0.95f));
                t -= Time.deltaTime;
                yield return null;
            }
            countdown = null;
            if (CurrentPhase == Phase.Instructions) StartDemo();
        }

        void StartDemo()
        {
            if (CurrentPhase == Phase.Demo) return;
            if (countdown != null) { StopCoroutine(countdown); countdown = null; }
            CurrentPhase = Phase.Demo;
            zone1Screen.Show("Watch the Mill", "Starting the spindle...", null, null, null, null, InfoScreen.Blue);
            StartCoroutine(millDemo.Run(OnDemoFinished));
        }

        void OnDemoFinished()
        {
            CurrentPhase = Phase.Choice;
            zone1Screen.Show("Ready for the test?",
                "Want to see the mill again, or move on to the test?",
                "Go to Test", () => StartCoroutine(GoToTest()),
                "Replay Demo", StartDemo, InfoScreen.Blue);
        }

        IEnumerator GoToTest()
        {
            if (CurrentPhase == Phase.Teleporting) yield break;
            CurrentPhase = Phase.Teleporting;
            zone1Screen.HideButtons();
            zone1Screen.SetFeedback("Teleporting to the test...", InfoScreen.Blue);
            Attempts++;
            if (teleporter != null) yield return teleporter.TeleportRoutine(zone2Anchor);
            CurrentPhase = Phase.Quiz;
            quiz.Begin();
        }

        IEnumerator BackToMill()
        {
            CurrentPhase = Phase.Teleporting;
            if (teleporter != null) yield return teleporter.TeleportRoutine(zone1Anchor);
            quiz.ResetQuiz();                 // clears every glow on the quiz door
            if (quiz.screen != null) quiz.screen.Show("DFM Quiz", "Watch the CNC demo again, then come back.", null, null);
            if (quiz.lectern != null) quiz.lectern.Show("DFM Quiz", "Watch the CNC demo again, then come back.", null, null);
            millDemo.ResetVisuals();          // un-drill the holes, mill back home
            ShowInstructions(true);
        }

        // ---- debug helpers (keyboard / editor) ------------------------------------------
        public void DebugPressPrimary() { var s = ActiveScreen; if (s != null) s.PressA(); }
        public void DebugPressSecondary() { var s = ActiveScreen; if (s != null) s.PressB(); }
        public void DebugAnswer(bool yes) { if (quiz != null) quiz.Answer(yes); }
    }
}

#endif
