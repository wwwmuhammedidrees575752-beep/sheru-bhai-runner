using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Sheru
{
    /// <summary>Small helper library to build the whole UI from code (no prefabs to wire up).</summary>
    public static class UIKit
    {
        public static readonly Color Gold = Gfx.Hex("#FFC629");
        public static readonly Color Saffron = Gfx.Hex("#FF8A00");
        public static readonly Color Panel = new Color(0.11f, 0.06f, 0.17f, 0.92f);
        public static readonly Color PanelLight = new Color(0.22f, 0.13f, 0.32f, 0.95f);
        public static readonly Color Green = Gfx.Hex("#2ECC71");
        public static readonly Color Red = Gfx.Hex("#E74C3C");
        public static readonly Color Blue = Gfx.Hex("#3498DB");
        public static readonly Color Purple = Gfx.Hex("#8E44AD");
        public static readonly Color TextDark = Gfx.Hex("#2A1600");

        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("fonts/GameFont");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return _font;
            }
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Anchor at (ax, ay) of the parent (0..1), positioned by pixel offset, fixed size.</summary>
        public static RectTransform Place(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        public static Image Box(Transform parent, Color c, bool rounded = true, string name = "Box")
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            if (rounded)
            {
                img.sprite = Gfx.RoundedSprite;
                img.type = Image.Type.Sliced;
            }
            return img;
        }

        public static Image Circle(Transform parent, Color c)
        {
            var rt = Rect(parent, "Circle");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Gfx.CircleSprite;
            img.color = c;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter,
            bool outline = true, FontStyle style = FontStyle.Bold)
        {
            var rt = Rect(parent, "Label");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            if (outline)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                o.effectColor = new Color(0, 0, 0, 0.75f);
                o.effectDistance = new Vector2(3, -3);
            }
            return t;
        }

        public static Button Button(Transform parent, string text, Color c, UnityAction onClick, int fontSize = 46, Color? textColor = null)
        {
            var img = Box(parent, c, true, "Button_" + text);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;
            btn.onClick.AddListener(() => AudioManager.I?.Click());
            if (onClick != null) btn.onClick.AddListener(onClick);
            img.gameObject.AddComponent<PressScale>();
            // bottom "3D" lip
            var shadow = img.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.45f);
            shadow.effectDistance = new Vector2(0, -8);
            var label = Label(img.transform, text, fontSize, textColor ?? Color.white);
            label.rectTransform.Stretch(10, 6, 10, 6);
            label.name = "Text";
            return btn;
        }

        public static void SetText(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t) t.text = text;
        }

        public static Image Badge(Transform parent)
        {
            var dot = Circle(parent, Red);
            dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(1, 1);
            dot.rectTransform.anchoredPosition = new Vector2(-12, -12);
            dot.rectTransform.sizeDelta = new Vector2(38, 38);
            var l = Label(dot.transform, "!", 28, Color.white, TextAnchor.MiddleCenter, false);
            l.rectTransform.Stretch();
            return dot;
        }

        /// <summary>Progress bar: returns the fill image; use SetFill(0..1).</summary>
        public static Image Bar(Transform parent, Color bg, Color fill)
        {
            var back = Box(parent, bg, true, "Bar");
            var f = Box(back.transform, fill, true, "Fill");
            f.rectTransform.anchorMin = Vector2.zero;
            f.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            f.rectTransform.offsetMin = new Vector2(4, 4);
            f.rectTransform.offsetMax = new Vector2(-4, -4);
            return f;
        }

        public static void SetFill(this Image fill, float v)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1f);
            fill.enabled = v > 0.01f;
        }

        // ------------------------------------------------------------ tweens
        public static IEnumerator Pop(Transform t, float duration = 0.28f, float from = 0.6f)
        {
            float time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / duration);
                // back-out easing
                float s = 1.70158f * 1.4f;
                float e = 1 + (s + 1) * Mathf.Pow(k - 1, 3) + s * Mathf.Pow(k - 1, 2);
                t.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, e);
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        public static IEnumerator Fade(CanvasGroup g, float to, float duration)
        {
            float from = g.alpha, time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, to, time / duration);
                yield return null;
            }
            g.alpha = to;
        }

        public static IEnumerator CountUp(Text t, int from, int to, float duration, string prefix = "", string suffix = "")
        {
            float time = 0;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                t.text = prefix + Mathf.RoundToInt(Mathf.Lerp(from, to, time / duration)).ToString("N0") + suffix;
                yield return null;
            }
            t.text = prefix + to.ToString("N0") + suffix;
        }
    }

    /// <summary>Juicy press feedback for buttons.</summary>
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        float _target = 1f;
        float _scale = 1f;
        public float Pulse;   // e.g. 0.035 for a gentle "tap me" breathing effect
        public void OnPointerDown(PointerEventData e) => _target = 0.92f;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;
        void Update()
        {
            _scale = Mathf.Lerp(_scale, _target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 25f));
            float s = _scale * (1f + Mathf.Sin(Time.unscaledTime * 4f) * Pulse);
            transform.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Keeps UI inside the phone's safe area (notches, punch-holes, gesture bars).</summary>
    public class SafeArea : MonoBehaviour
    {
        Rect _last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == _last || Screen.width == 0) return;
            _last = sa;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            rt.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
