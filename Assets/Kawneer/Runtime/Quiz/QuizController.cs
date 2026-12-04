#if KAWNEER_READY
using System;
using System.Collections;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Zone 2: each hole glows blue one at a time, the user answers YES/NO, gets the "why", and
    /// either moves on (green) or is sent back to the mill (red + hit vignette).</summary>
    public class QuizController : MonoBehaviour
    {
        public DoorHoles door;          // upright door in Zone 2
        public InfoScreen screen;       // big screen behind the door
        public InfoScreen lectern;      // small answer panel near the user (easy to poke with hands)
        public float correctPause = 3.2f;
        public float wrongPause = 4.5f;

        public event Action OnFailed;   // GameFlow sends the user back to Zone 1
        public event Action OnPassed;

        int current;
        bool waiting;

        public bool Active { get; private set; }

        public void ResetQuiz()
        {
            StopAllCoroutines();
            Active = false; waiting = false; current = 0;
            if (door != null) door.ResetAll(false);
        }

        public void Begin()
        {
            ResetQuiz();
            Active = true;
            AskCurrent();
        }

        void ShowBoth(string title, string body, string a, Action actA, string b, Action actB, Color? header = null)
        {
            if (screen != null) screen.Show(title, body, a, actA, b, actB, header);
            if (lectern != null) lectern.Show(title, body, a, actA, b, actB, header);
        }

        void FeedbackBoth(string text, Color c)
        {
            if (screen != null) screen.SetFeedback(text, c);
            if (lectern != null) lectern.SetFeedback(text, c);
        }

        void BodyBoth(string text)
        {
            if (screen != null) screen.SetBody(text);
            if (lectern != null) lectern.SetBody(text);
        }

        void AskCurrent()
        {
            var h = DoorHoleData.Holes[current];
            var m = door.Get(h.index);
            m.SetState(HoleMarker.State.PulseBlue);
            m.SetLabelVisible(true);
            ShowBoth("Hole " + h.index + " of " + DoorHoleData.Holes.Length,
                     "Look at the <color=#4da3ff><b>glowing blue hole</b></color>.\n\nIs this hole manufacturable by the machine you just saw?",
                     "YES", () => Answer(true), "NO", () => Answer(false));
            waiting = true;
        }

        /// <summary>Public so the keyboard debug helper can answer too.</summary>
        public void Answer(bool yes)
        {
            if (!Active || !waiting) return;
            waiting = false;
            var h = DoorHoleData.Holes[current];
            bool correct = yes == h.manufacturable;
            StartCoroutine(correct ? CorrectRoutine(h) : WrongRoutine(h, yes));
        }

        IEnumerator CorrectRoutine(HoleDef h)
        {
            var m = door.Get(h.index);
            m.SetState(HoleMarker.State.Green);
            SoundBank.Correct();
            if (screen != null) screen.HideButtons();
            if (lectern != null) lectern.HideButtons();
            FeedbackBoth("Correct!", InfoScreen.Green);
            BodyBoth(DoorHoleData.WhyCorrect(h));
            yield return new WaitForSeconds(correctPause);
            m.SetLabelVisible(false);

            current++;
            if (current >= DoorHoleData.Holes.Length)
            {
                Active = false;
                SoundBank.Success();
                ShowBoth("Passed! Good job!",
                    "You found the <color=#ff5a4f><b>2 holes</b></color> a vertical spindle cannot make.\n\n<b>DFM tip:</b> keep holes in one direction, or the part needs another setup or a different machine.",
                    "Start Over", Restart, null, null, InfoScreen.Green);
                OnPassed?.Invoke();
            }
            else AskCurrent();
        }

        IEnumerator WrongRoutine(HoleDef h, bool answeredYes)
        {
            var m = door.Get(h.index);
            m.SetState(HoleMarker.State.RedFlash);
            SoundBank.Wrong();
            if (screen != null) screen.HideButtons();
            if (lectern != null) lectern.HideButtons();
            FeedbackBoth("Incorrect - back to the CNC mill to watch again", InfoScreen.Red);
            if (screen != null) screen.headerBar.color = InfoScreen.Red;
            if (lectern != null) lectern.headerBar.color = InfoScreen.Red;
            BodyBoth(DoorHoleData.WhyWrong(h));
            if (ScreenFX.Instance != null) ScreenFX.Instance.StartCoroutine(ScreenFX.Instance.HitFlash(1.6f, 2));
            yield return new WaitForSeconds(wrongPause);
            Active = false;
            OnFailed?.Invoke();
        }

        /// <summary>Reloads the scene: back to the welcome screen at the CNC mill, ready for the next trainee.</summary>
        public static void Restart()
        {
            var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(s.buildIndex >= 0 ? s.buildIndex : 0);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

#endif
