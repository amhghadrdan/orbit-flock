using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OrbitFlock
{
    internal static class FlightUi
    {
        internal const int Width = 1280;
        internal const int Height = 720;

        internal static readonly Color DeepSpace = new Color32(8, 13, 26, 255);
        internal static readonly Color PanelGlass = new Color32(13, 21, 39, 238);
        internal static readonly Color PodGlass = new Color32(10, 17, 32, 228);
        internal static readonly Color CardSurface = new Color32(21, 33, 59, 235);
        internal static readonly Color TrackBg = new Color32(22, 35, 60, 238);
        internal static readonly Color Line = new Color32(55, 79, 118, 200);
        internal static readonly Color BorderGlow = new Color32(76, 128, 184, 180);
        internal static readonly Color Paper = new Color32(242, 247, 255, 255);
        internal static readonly Color Muted = new Color32(150, 173, 204, 255);
        internal static readonly Color Cyan = new Color32(66, 224, 255, 255);
        internal static readonly Color CyanDeep = new Color32(20, 132, 166, 255);
        internal static readonly Color Mint = new Color32(74, 230, 176, 255);
        internal static readonly Color Amber = new Color32(255, 192, 82, 255);
        internal static readonly Color Rose = new Color32(255, 102, 130, 255);

        private static UiThemeSO cachedTheme;
        private static Font fallbackFont;

        internal static UiThemeSO Theme
        {
            get
            {
                if (cachedTheme == null)
                    cachedTheme = Resources.Load<UiThemeSO>("UiTheme");
                return cachedTheme;
            }
        }

        internal static Font DisplayFont => Theme != null && Theme.DisplayFont != null ? Theme.DisplayFont : FallbackFont();
        internal static Font BodyFont => Theme != null && Theme.BodyFont != null ? Theme.BodyFont : FallbackFont();
        internal static Font MonoFont => Theme != null && Theme.MonoFont != null ? Theme.MonoFont : FallbackFont();

        private static Font FallbackFont()
        {
            if (fallbackFont == null)
                fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return fallbackFont;
        }

        internal static RectTransform Page(Canvas canvas)
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform page = Rect(canvas.transform, "UiRoot", 0, 0, Width, Height);
            page.anchorMin = page.anchorMax = page.pivot = new Vector2(0.5f, 0.5f);
            page.anchoredPosition = Vector2.zero;
            return page;
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = parent.gameObject.layer;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        internal static Image Block(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        internal static Image SpriteBox(Transform parent, string name, float x, float y, float width, float height,
            Sprite sprite, Color color, bool sliced = true)
        {
            Image image = Block(parent, name, x, y, width, height, color);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            }
            return image;
        }

        internal static Image GlassPanel(Transform parent, string name, float x, float y, float width, float height,
            Color fill, Color border)
        {
            Image body = SpriteBox(parent, name, x, y, width, height, Theme?.RoundedFill, fill, true);
            Sprite outlineSprite = Theme?.RoundedOutline;
            if (outlineSprite != null)
            {
                Image rim = SpriteBox(body.transform, "Outline", 0, 0, width, height, outlineSprite, border, true);
                rim.rectTransform.anchorMin = Vector2.zero;
                rim.rectTransform.anchorMax = Vector2.one;
                rim.rectTransform.offsetMin = Vector2.zero;
                rim.rectTransform.offsetMax = Vector2.zero;
            }
            return body;
        }

        internal static Image Pill(Transform parent, string name, float x, float y, float width, float height, Color color)
            => SpriteBox(parent, name, x, y, width, height, Theme?.Pill, color, true);

        internal static Text Label(Transform parent, string text, float x, float y, float width, float height, int size,
            Color color, Font font = null, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleLeft,
            bool shadow = true)
        {
            var label = Rect(parent, text.Length == 0 ? "Value" : text, x, y, width, height).gameObject.AddComponent<Text>();
            label.font = font ?? BodyFont;
            label.fontSize = size;
            label.fontStyle = style;
            label.alignment = align;
            label.color = color;
            label.text = text;
            label.raycastTarget = false;
            if (shadow)
            {
                Shadow drop = label.gameObject.AddComponent<Shadow>();
                drop.effectColor = new Color(0.02f, 0.04f, 0.09f, 0.72f);
                drop.effectDistance = new Vector2(1.2f, -1.4f);
            }
            return label;
        }

        internal static Image Icon(Transform parent, string name, Sprite sprite, float x, float y, float width, float height, Color tint)
        {
            Image image = Block(parent, name, x, y, width, height, tint);
            image.sprite = sprite;
            image.preserveAspect = true;
            return image;
        }

        internal static Button Button(Transform parent, string title, float x, float y, float width, float height,
            Color background, Color foreground, Color borderColor, Action onClick, int fontSize = 18)
        {
            Image plate = SpriteBox(parent, title, x, y, width, height, Theme?.ButtonPlate, Color.white, true);
            plate.raycastTarget = true;

            Image rim = null;
            if (Theme?.RoundedOutline != null)
            {
                rim = SpriteBox(plate.transform, "Border", 0, 0, width, height, Theme.RoundedOutline, borderColor, true);
                rim.rectTransform.anchorMin = Vector2.zero;
                rim.rectTransform.anchorMax = Vector2.one;
                rim.rectTransform.offsetMin = Vector2.zero;
                rim.rectTransform.offsetMax = Vector2.zero;
            }

            Button button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.colors = new ColorBlock
            {
                normalColor = background,
                highlightedColor = Color.Lerp(background, Color.white, 0.14f),
                pressedColor = Color.Lerp(background, DeepSpace, 0.25f),
                selectedColor = Color.Lerp(background, Color.white, 0.14f),
                disabledColor = new Color(background.r * 0.55f, background.g * 0.55f, background.b * 0.55f, 0.55f),
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };

            Text label = Label(plate.transform, title, 0, 0, width, height, fontSize, foreground, DisplayFont,
                FontStyle.Normal, TextAnchor.MiddleCenter);
            label.gameObject.name = "Label";
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;

            var motion = plate.gameObject.AddComponent<ButtonMotion>();
            motion.Initialize(button, rim, borderColor);

            button.onClick.AddListener(() => onClick());
            return button;
        }

        internal static void Keycap(Transform parent, string keys, string action, float x, float y, float keyWidth, float totalWidth)
        {
            Image badge = Pill(parent, keys + " Badge", x, y + 7, keyWidth, 28, CardSurface);
            if (Theme?.RoundedOutline != null)
            {
                Image rim = SpriteBox(badge.transform, "KeyRim", 0, 0, keyWidth, 28, Theme.RoundedOutline, BorderGlow, true);
                rim.rectTransform.anchorMin = Vector2.zero;
                rim.rectTransform.anchorMax = Vector2.one;
                rim.rectTransform.offsetMin = Vector2.zero;
                rim.rectTransform.offsetMax = Vector2.zero;
            }
            Label(badge.transform, keys, 0, 0, keyWidth, 28, 12, Cyan, MonoFont, FontStyle.Normal, TextAnchor.MiddleCenter, false);
            Label(parent, action, x + keyWidth + 10, y + 6, totalWidth - keyWidth - 10, 30, 14, Muted, BodyFont);
        }

        internal static void Slider(Transform parent, string title, float x, float y, float width, float value,
            Color accent, Action<float> change)
        {
            float trackWidth = width - 190f;
            float trackLeft = x + 132f;

            if (Theme?.AudioIcon != null)
                Icon(parent, title + " icon", Theme.AudioIcon, x, y + 6, 18, 18, Muted);

            Label(parent, title, x + 26, y, 102, 30, 15, Paper, BodyFont);
            Text reading = Label(parent, Percent(value), x + width - 50, y, 50, 30, 14, Muted, MonoFont,
                FontStyle.Normal, TextAnchor.MiddleRight);

            RectTransform root = Rect(parent, title + " volume", trackLeft, y, trackWidth, 30);
            Image hitArea = root.gameObject.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);

            Sprite pill = Theme?.Pill;
            Sprite bar = Theme?.BarFill;
            SpriteBox(root, "Volume track", 6, 11, trackWidth - 12, 8, pill, TrackBg, true);
            Image fill = SpriteBox(root, "Volume fill", 6, 11, trackWidth - 12, 8, bar, accent, true);
            SetFill(fill.rectTransform, value, trackWidth - 12);

            RectTransform guide = Rect(root, "Thumb area", 6, 0, trackWidth - 12, 30);
            Image thumb = Icon(guide, "Thumb", Theme?.SliderKnob, 0, 0, 18, 18, Color.white);
            thumb.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            thumb.rectTransform.sizeDelta = new Vector2(18, -12);
            thumb.rectTransform.anchoredPosition = Vector2.zero;

            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.targetGraphic = thumb;
            slider.handleRect = thumb.rectTransform;
            slider.colors = new ColorBlock
            {
                normalColor = Paper,
                highlightedColor = accent,
                pressedColor = Color.white,
                selectedColor = accent,
                disabledColor = Line,
                colorMultiplier = 1f,
                fadeDuration = 0.10f
            };
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(next =>
            {
                reading.text = Percent(next);
                SetFill(fill.rectTransform, next, trackWidth - 12);
                change(next);
            });
        }

        internal static void SetFill(RectTransform fill, float fraction, float width)
        {
            fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width * Mathf.Clamp01(fraction));
        }

        private static string Percent(float value) => $"{Mathf.RoundToInt(value * 100)}%";
    }

    internal sealed class ButtonMotion : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private Button button;
        private Image border;
        private Color baseBorder;
        private bool hovered, selected, pressed;

        internal void Initialize(Button owner, Image rim, Color rimColor)
        {
            button = owner;
            border = rim;
            baseBorder = rimColor;
        }

        private void Update()
        {
            if (button == null || !button.interactable)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one, Time.unscaledDeltaTime * 14f);
                return;
            }

            float targetScale = pressed ? 0.965f : (hovered || selected ? 1.032f : 1f);
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * targetScale, Time.unscaledDeltaTime * 16f);
            if (border != null)
            {
                Color targetColor = hovered || selected ? Color.Lerp(baseBorder, Color.white, 0.45f) : baseBorder;
                border.color = Color.Lerp(border.color, targetColor, Time.unscaledDeltaTime * 16f);
            }
        }

        public void OnPointerEnter(PointerEventData _) => hovered = true;
        public void OnPointerExit(PointerEventData _) { hovered = false; pressed = false; }
        public void OnPointerDown(PointerEventData _) => pressed = true;
        public void OnPointerUp(PointerEventData _) => pressed = false;
        public void OnSelect(BaseEventData _) => selected = true;
        public void OnDeselect(BaseEventData _) { selected = false; pressed = false; }
    }

    internal sealed class ModalReveal : MonoBehaviour
    {
        private CanvasGroup group;
        private Transform card;
        private float elapsed;

        internal void Bind(CanvasGroup canvasGroup, Transform targetCard)
        {
            group = canvasGroup;
            card = targetCard;
        }

        private void OnEnable()
        {
            elapsed = 0f;
            if (group != null)
                group.alpha = 0f;
            if (card != null)
                card.localScale = Vector3.one * 0.92f;
        }

        private void Update()
        {
            if (elapsed >= 0.16f)
                return;

            elapsed = Mathf.Min(0.16f, elapsed + Time.unscaledDeltaTime);
            float t = elapsed / 0.16f;
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            if (group != null)
                group.alpha = eased;
            if (card != null)
                card.localScale = Vector3.Lerp(Vector3.one * 0.92f, Vector3.one, eased);
        }
    }
}
