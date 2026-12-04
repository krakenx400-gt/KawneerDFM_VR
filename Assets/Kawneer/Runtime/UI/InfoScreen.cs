#if KAWNEER_READY
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kawneer.DFM
{
    /// <summary>World-space screen with a title, body text, a feedback line and up to two buttons.</summary>
    public class InfoScreen : MonoBehaviour
    {
        public Canvas canvas;
        public Text title;
        public Text body;
        public Text feedback;
        public Text footer;
        public Button buttonA;
        public Button buttonB;
        public Text buttonAText;
        public Text buttonBText;
        public Image headerBar;

        public static readonly Color Blue = new Color(0.13f, 0.52f, 0.96f);
        public static readonly Color Green = new Color(0.16f, 0.72f, 0.36f);
        public static readonly Color Red = new Color(0.90f, 0.22f, 0.21f);
        public static readonly Color Gray = new Color(0.32f, 0.38f, 0.47f);
        public static readonly Color Orange = new Color(0.96f, 0.55f, 0.13f);

        Action actionA, actionB;
        float lastPress;

        void Awake()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.worldCamera == null && Camera.main != null) canvas.worldCamera = Camera.main;
            if (buttonA != null) buttonA.onClick.AddListener(() => Press(true));
            if (buttonB != null) buttonB.onClick.AddListener(() => Press(false));
        }

        void Press(bool a)
        {
            if (Time.unscaledTime - lastPress < 0.35f) return;   // debounce (poke + ray can double fire)
            lastPress = Time.unscaledTime;
            SoundBank.Click();
            var act = a ? actionA : actionB;
            act?.Invoke();
        }

        /// <summary>Programmatic press (used by the keyboard debug helper).</summary>
        public void PressA() { if (buttonA != null && buttonA.gameObject.activeInHierarchy && buttonA.interactable) Press(true); }
        public void PressB() { if (buttonB != null && buttonB.gameObject.activeInHierarchy && buttonB.interactable) Press(false); }

        public void Show(string titleText, string bodyText, string aLabel = null, Action a = null, string bLabel = null, Action b = null, Color? header = null)
        {
            gameObject.SetActive(true);
            if (title != null) title.text = titleText ?? "";
            if (body != null) body.text = bodyText ?? "";
            SetFeedback("", Color.white);
            SetButton(buttonA, buttonAText, aLabel, a, true);
            SetButton(buttonB, buttonBText, bLabel, b, false);
            if (headerBar != null) headerBar.color = header ?? Blue;
            lastPress = Time.unscaledTime;   // ignore a press that was already in flight
        }

        public void SetBody(string bodyText) { if (body != null) body.text = bodyText; }
        public void SetTitle(string t) { if (title != null) title.text = t; }

        public void SetFeedback(string text, Color color)
        {
            if (feedback == null) return;
            feedback.text = text ?? "";
            feedback.color = color;
        }

        public void HideButtons()
        {
            SetButton(buttonA, buttonAText, null, null, true);
            SetButton(buttonB, buttonBText, null, null, false);
        }

        void SetButton(Button btn, Text label, string text, Action act, bool isA)
        {
            if (isA) actionA = act; else actionB = act;
            if (btn == null) return;
            bool on = !string.IsNullOrEmpty(text);
            btn.gameObject.SetActive(on);
            btn.interactable = on;
            if (label != null) label.text = text ?? "";
            // single button => center it
            var rtA = buttonA != null ? (RectTransform)buttonA.transform : null;
            if (rtA != null && buttonB != null)
            {
                bool bOn = isA ? buttonB.gameObject.activeSelf : on;
                bool aOn = isA ? on : buttonA.gameObject.activeSelf;
                if (aOn && !bOn) rtA.anchoredPosition = new Vector2(0, rtA.anchoredPosition.y);
                else if (aOn && bOn) rtA.anchoredPosition = new Vector2(-UIFactory.ButtonSpacing, rtA.anchoredPosition.y);
            }
        }

        public void SetButtonsInteractable(bool on)
        {
            if (buttonA != null) buttonA.interactable = on && buttonA.gameObject.activeSelf;
            if (buttonB != null) buttonB.interactable = on && buttonB.gameObject.activeSelf;
        }
    }
}

#endif
