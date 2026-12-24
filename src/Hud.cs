using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CompanyPet
{
    /// <summary>
    /// Short texts, thin bars and the hold ring, in the game's own font and without boxes behind them.
    /// Same file in every Sokenzane mod. Call Begin, draw what is useful this frame, then End.
    /// Positions are 1080p pixels from the crosshair, y up.
    /// </summary>
    internal sealed class Hud
    {
        internal enum Side { Left, Center, Right }

        internal const float First = -73, Second = -101, Main = 28, Small = 24, Note = 23, PopTime = .22f;
        internal static readonly Color Ink = new Color32(241, 238, 228, 255), Yellow = new Color32(255, 251, 0, 255),
            Low = new Color32(255, 140, 56, 255), Good = new Color32(95, 227, 138, 255), Dim = new Color32(178, 175, 166, 255),
            Track = new Color(0, 0, 0, .6f);
        static readonly Regex Tags = new Regex("<[^>]*>");

        /// <summary>A line of text and its dark copy, so that it reads on any background.</summary>
        sealed class Line
        {
            readonly TextMeshProUGUI text, shadow;
            string shown;

            internal Line(Transform parent)
            {
                shadow = Make(parent);
                text = Make(parent);
            }

            static TextMeshProUGUI Make(Transform parent)
            {
                var t = Add<TextMeshProUGUI>(parent, "Text");
                t.rectTransform.sizeDelta = new Vector2(900, 50);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.raycastTarget = false;
                return t;
            }

            internal void Hide() { if (text.enabled) text.enabled = shadow.enabled = false; }

            internal void Set(TMP_FontAsset font, string value, float x, float y, float size, Color color, Side side, float scale)
            {
                if (shown != value)
                {
                    shown = value;
                    text.text = value;
                    shadow.text = Tags.Replace(value, "");
                }
                Place(shadow, font, x + 1.5f, y - 2, size, new Color(0, 0, 0, .85f * color.a), side, scale);
                Place(text, font, x, y, size, color, side, scale);
            }

            static void Place(TextMeshProUGUI t, TMP_FontAsset font, float x, float y, float size, Color color, Side side, float scale)
            {
                if (!t.enabled) t.enabled = true;
                if (font && t.font != font) t.font = font;
                t.fontSize = size;
                t.color = color;
                t.alignment = side == Side.Left ? TextAlignmentOptions.Left : side == Side.Right ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
                t.rectTransform.pivot = new Vector2(side == Side.Left ? 0 : side == Side.Right ? 1 : .5f, .5f);
                t.rectTransform.anchoredPosition = new Vector2(x, y);
                t.rectTransform.localScale = Vector3.one * scale;
            }
        }

        GameObject root;
        RectTransform back, front;
        TMP_FontAsset font;
        bool gameFont;
        float fontCheckedAt = -10;
        readonly List<Line> lines = new List<Line>();
        readonly List<Image> boxes = new List<Image>();
        int usedLines, usedBoxes;
        TextMeshProUGUI ruler;
        RawImage veil;
        Image ringBack, ring;
        bool veiled, holding;

        /// <summary>A pause or settings page covers the screen.</summary>
        internal static bool MenuOpen => MenuManager.instance && MenuManager.instance.currentMenuPage;

        /// <summary>Half the width of the screen, in the same pixels as the positions.</summary>
        internal static float HalfWidth => 540f * Screen.width / Mathf.Max(1, Screen.height);

        internal static string Key(string name) => "<color=#FFFB00>[" + name + "]</color>";

        /// <summary>The player's own Interact binding, ready to be put in a sentence.</summary>
        internal static string Interact => Key(InteractName());

        static string keyName = "E";
        static float keyCheckedAt = -10;

        static string InteractName()
        {
            if (Time.unscaledTime - keyCheckedAt < 5) return keyName;
            keyCheckedAt = Time.unscaledTime;
            string name = "E";
            try
            {
                string path = InputManager.instance ? InputManager.instance.GetKeyString(InputKey.Interact) : null;
                if (!string.IsNullOrEmpty(path))
                {
                    string n = path.Substring(path.LastIndexOf('/') + 1);
                    if (n.Length > 0) name = n.Length <= 2 ? n.ToUpperInvariant() : char.ToUpperInvariant(n[0]) + n.Substring(1);
                }
            }
            catch (Exception) { }
            return keyName = name;
        }

        /// <summary>Player names can hold anything: keep them from being read as formatting.</summary>
        internal static string Plain(string name) => (name ?? "").Replace('<', '(').Replace('>', ')');

        /// <summary>1 right after an event, back to 0 in a blink. Add it to a scale or a height.</summary>
        internal static float Pop(float since) => Mathf.Clamp01(1 - (Time.unscaledTime - since) / PopTime);

        internal void Hide() { if (root && root.activeSelf) root.SetActive(false); }

        internal void Begin(Transform parent)
        {
            Build(parent);
            if (!root.activeSelf) root.SetActive(true);
            usedLines = usedBoxes = 0;
            veiled = holding = false;
        }

        internal void End()
        {
            for (int i = usedLines; i < lines.Count; i++) lines[i].Hide();
            for (int i = usedBoxes; i < boxes.Count; i++) boxes[i].enabled = false;
            veil.enabled = veiled;
            ring.enabled = ringBack.enabled = holding;
        }

        internal void Text(string value, float x, float y, float size, Color color, Side side = Side.Center, float scale = 1)
        {
            if (string.IsNullOrEmpty(value) || color.a <= 0) return;
            if (usedLines == lines.Count) lines.Add(new Line(front));
            lines[usedLines++].Set(font, value, x, y, size, color, side, scale);
        }

        /// <summary>The two lines under the crosshair: the action, then what it is about.</summary>
        internal void Prompt(string action, string about = null, bool warn = false)
        {
            Text(action, 0, First, Main, Ink);
            Text(about, 0, action == null ? First : Second, Small, warn ? Low : Ink);
        }

        internal float Width(string value, float size)
        {
            if (font && ruler.font != font) ruler.font = font;
            ruler.fontSize = size;
            return ruler.GetPreferredValues(value).x;
        }

        /// <summary>A plain rectangle, placed by its left edge and its middle.</summary>
        internal void Box(float left, float y, float width, float height, Color color)
        {
            if (usedBoxes == boxes.Count) boxes.Add(Shape(back));
            var image = boxes[usedBoxes++];
            image.enabled = true;
            image.rectTransform.anchoredPosition = new Vector2(left, y);
            image.rectTransform.sizeDelta = new Vector2(width, height);
            image.color = color;
        }

        internal void Bar(float y, float amount, Color color, float width = 120)
        {
            Box(-width / 2 - 1, y, width + 2, 6, new Color(0, 0, 0, Track.a * color.a));
            Box(-width / 2, y, width * Mathf.Clamp01(amount), 4, color);
        }

        /// <summary>The ring that fills around the crosshair while a key is held.</summary>
        internal void Ring(float amount)
        {
            if (amount <= 0) return;
            holding = true;
            ring.fillAmount = Mathf.Clamp01(amount);
        }

        /// <summary>Darkens the whole screen behind the texts, evenly or with a picture.</summary>
        internal void Veil(Color color, Texture picture = null)
        {
            veiled = true;
            veil.texture = picture;
            veil.color = color;
        }

        static T Add<T>(Transform parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        static RectTransform Layer(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static Image Shape(Transform parent)
        {
            var image = Add<Image>(parent, "Shape");
            image.rectTransform.pivot = new Vector2(0, .5f);
            image.raycastTarget = false;
            return image;
        }

        void Build(Transform parent)
        {
            if (!root)
            {
                lines.Clear();
                boxes.Clear();
                gameFont = false;
                root = new GameObject("CompanyPet.Hud") { hideFlags = HideFlags.HideAndDontSave };
                root.transform.SetParent(parent, false);
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 2100;
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1;
                veil = Add<RawImage>(root.transform, "Veil");
                veil.raycastTarget = false;
                veil.rectTransform.anchorMin = Vector2.zero;
                veil.rectTransform.anchorMax = Vector2.one;
                veil.rectTransform.sizeDelta = Vector2.zero;
                back = Layer(root.transform, "Shapes");
                front = Layer(root.transform, "Texts");
                ringBack = Circle(26.5f, 5, Track);
                ring = Circle(25.5f, 3, Yellow);
                ruler = Add<TextMeshProUGUI>(front, "Ruler");
                ruler.textWrappingMode = TextWrappingModes.NoWrap;
                ruler.raycastTarget = false;
                ruler.enabled = false;
            }
            if (gameFont || Time.unscaledTime - fontCheckedAt < 1) return;
            fontCheckedAt = Time.unscaledTime;
            foreach (var ui in new SemiUI[] { ItemInfoUI.instance, HealthUI.instance })
            {
                var text = ui ? ui.GetComponent<TextMeshProUGUI>() : null;
                if (!text || !text.font || !text.font.HasCharacters("Aé[]%!$", out uint[] _, true, true)) continue;
                font = text.font;
                gameFont = true;
                return;
            }
            if (!font) font = TMP_Settings.defaultFontAsset;
        }

        Image Circle(float radius, float width, Color color)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            float unit = size / (2 * radius + 2), middle = (size - 1) * .5f, outer = radius * unit, inner = (radius - width) * unit;
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = i % size - middle, y = i / size - middle, d = Mathf.Sqrt(x * x + y * y);
                float a = Mathf.Clamp01(outer - d + .5f) * Mathf.Clamp01(d - inner + .5f);
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * a));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            var image = Shape(root.transform);
            image.name = "Ring";
            image.rectTransform.pivot = Vector2.one * .5f;
            image.rectTransform.sizeDelta = Vector2.one * (2 * radius + 2);
            image.sprite = sprite;
            image.color = color;
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillOrigin = (int)Image.Origin360.Top;
            image.fillClockwise = true;
            image.fillAmount = 1;
            return image;
        }
    }
}
