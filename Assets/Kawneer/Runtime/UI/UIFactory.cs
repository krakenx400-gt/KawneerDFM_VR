#if KAWNEER_READY
using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kawneer.DFM
{
    /// <summary>Builds world-space XR canvases from code (used by the editor scene builder, also works at runtime).</summary>
    public static class UIFactory
    {
        public const float ButtonSpacing = 290f;
        static Font font;

        public static Font DefaultFont
        {
            get
            {
                if (font == null)
                {
                    try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (font == null) { try { font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                }
                return font;
            }
        }

        /// <summary>Adds XRI's TrackedDeviceGraphicRaycaster (looked up by name so this file has no package dependency).</summary>
        public static void AddXRRaycaster(GameObject go)
        {
            var t = Type.GetType("UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster, Unity.XR.Interaction.Toolkit");
            if (t != null) { if (go.GetComponent(t) == null) go.AddComponent(t); }
            else if (go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
        }

        public static Canvas CreateCanvas(string name, Transform parent, Vector2 sizePx, float metersPerPixel = 0.001f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI") >= 0 ? LayerMask.NameToLayer("UI") : 0;
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = sizePx;
            rt.localScale = Vector3.one * metersPerPixel;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            scaler.referencePixelsPerUnit = 100f;
            AddXRRaycaster(go);
            return canvas;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(string name, Transform parent, Color color, Sprite sprite, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(name, parent, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align, FontStyle style,
                                 Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(name, parent, aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.lineSpacing = 1.1f;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        public static Button MakeButton(string name, Transform parent, string label, Color color, Sprite sprite, Vector2 size, Vector2 anchoredPos, out Text labelText)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.white;
            if (sprite != null) { img.sprite = sprite; img.type = Image.Type.Sliced; }
            img.raycastTarget = true;
            var btn = rt.gameObject.AddComponent<Button>();
            var cb = btn.colors;
            cb.normalColor = color;
            cb.highlightedColor = Color.Lerp(color, Color.white, 0.25f);
            cb.pressedColor = Color.Lerp(color, Color.black, 0.25f);
            cb.selectedColor = color;
            cb.disabledColor = new Color(color.r, color.g, color.b, 0.35f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            btn.targetGraphic = img;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            labelText = Label("Label", rt, label, 52, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }

        /// <summary>Creates a complete InfoScreen (title bar, body, feedback line, two buttons) of the given pixel size.</summary>
        public static InfoScreen CreateInfoScreen(string name, Transform parent, Vector2 sizePx, Sprite rounded, float metersPerPixel = 0.001f)
        {
            var canvas = CreateCanvas(name, parent, sizePx, metersPerPixel);
            var root = canvas.transform;
            var screen = canvas.gameObject.AddComponent<InfoScreen>();
            screen.canvas = canvas;

            // bezel + background
            Panel("Bezel", root, new Color(0.02f, 0.02f, 0.03f, 1f), rounded, Vector2.zero, Vector2.one, new Vector2(-24, -24), new Vector2(24, 24));
            Panel("Background", root, new Color(0.07f, 0.10f, 0.16f, 0.98f), rounded, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            screen.headerBar = Panel("Header", root, InfoScreen.Blue, rounded, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -150), Vector2.zero);
            screen.title = Label("Title", screen.headerBar.transform, "Title", 66, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold,
                                 Vector2.zero, Vector2.one, new Vector2(40, 0), new Vector2(-40, 0));
            screen.body = Label("Body", root, "Body", 50, new Color(0.92f, 0.95f, 1f), TextAnchor.UpperCenter, FontStyle.Normal,
                                new Vector2(0, 0), new Vector2(1, 1), new Vector2(80, 300), new Vector2(-80, -190));
            screen.feedback = Label("Feedback", root, "", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold,
                                    new Vector2(0, 0), new Vector2(1, 0), new Vector2(60, 200), new Vector2(-60, 290));
            screen.footer = Label("Footer", root, "Kawneer DFM Training", 26, new Color(0.6f, 0.68f, 0.8f), TextAnchor.LowerRight, FontStyle.Italic,
                                  new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 8), new Vector2(-30, 50));
            screen.buttonA = MakeButton("ButtonA", root, "OK", InfoScreen.Blue, rounded, new Vector2(500, 140), new Vector2(-ButtonSpacing, 120), out screen.buttonAText);
            screen.buttonB = MakeButton("ButtonB", root, "Cancel", InfoScreen.Gray, rounded, new Vector2(500, 140), new Vector2(ButtonSpacing, 120), out screen.buttonBText);
            return screen;
        }

        /// <summary>Small floating world label (e.g. the hole number next to a glowing hole).</summary>
        public static Text CreateWorldLabel(string name, Transform parent, string text, int fontSize, Color color, Vector2 sizePx, float metersPerPixel = 0.001f, Sprite bg = null, Color? bgColor = null)
        {
            var canvas = CreateCanvas(name, parent, sizePx, metersPerPixel);
            var gr = canvas.GetComponent<GraphicRaycaster>(); if (gr != null) UnityEngine.Object.DestroyImmediate(gr);
            if (bg != null || bgColor.HasValue)
                Panel("BG", canvas.transform, bgColor ?? new Color(0, 0, 0, 0.6f), bg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return Label("Text", canvas.transform, text, fontSize, color, TextAnchor.MiddleCenter, FontStyle.Bold, Vector2.zero, Vector2.one, new Vector2(10, 5), new Vector2(-10, -5));
        }
    }
}

#endif
