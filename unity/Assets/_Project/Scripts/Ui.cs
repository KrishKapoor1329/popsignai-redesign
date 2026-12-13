using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace PopSign
{
    public enum PillStyle { Solid, Outline, Ghost }

    /// The app's component kit, built from code (the same set as the Expo app's src/ui/kit.tsx).
    /// Units are canvas units: the canvas is 1080 wide, so 1 Expo point is about 2.6 units.
    public static class Ui
    {
        // ------------------------------------------------------------------ fonts (Nunito, as in the Expo app)

        static TMP_FontAsset regular, semi, bold, extra;
        public static TMP_FontAsset Regular => regular ??= LoadFont("Nunito_400Regular");
        public static TMP_FontAsset Semi => semi ??= LoadFont("Nunito_600SemiBold");
        public static TMP_FontAsset Bold => bold ??= LoadFont("Nunito_700Bold");
        public static TMP_FontAsset Extra => extra ??= LoadFont("Nunito_800ExtraBold");

        /// TMP font assets are made at runtime from the bundled TTFs (Resources/Fonts), with a dynamic atlas.
        static TMP_FontAsset LoadFont(string name)
        {
            var font = Resources.Load<Font>("Fonts/" + name);
            if (font == null)
            {
                Debug.LogWarning("[PopSign] Missing font " + name + ", using the TMP default.");
                return TMP_Settings.defaultFontAsset;
            }
            var asset = TMP_FontAsset.CreateFontAsset(font);
            asset.name = name;
            return asset;
        }

        // ------------------------------------------------------------------ layout primitives

        public static RectTransform Column(Transform parent, float spacing = 28, RectOffset padding = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            var rt = UIKit.Rect("Column", parent);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = padding ?? new RectOffset();
            v.childAlignment = align;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform Row(Transform parent, float spacing = 20, TextAnchor align = TextAnchor.MiddleLeft, bool expandWidth = false)
        {
            var rt = UIKit.Rect("Row", parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = expandWidth;
            h.childForceExpandHeight = false;
            return rt;
        }

        /// Wrapping row (word chips).
        public static RectTransform Flow(Transform parent, float spacing = 16)
        {
            var rt = UIKit.Rect("Flow", parent);
            var f = rt.gameObject.AddComponent<FlowLayout>();
            f.SpacingX = f.SpacingY = spacing;
            return rt;
        }

        public static LayoutElement Size(this Component c, float width = -1, float height = -1, float flexW = -1, float flexH = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0) { le.preferredWidth = width; le.minWidth = width; }
            if (height >= 0) { le.preferredHeight = height; le.minHeight = height; }
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static RectTransform Spacer(Transform parent, float height = -1, float flex = -1)
        {
            var rt = UIKit.Rect("Spacer", parent);
            rt.Size(height: height >= 0 ? height : 0, flexW: flex >= 0 ? flex : -1, flexH: flex >= 0 ? flex : -1);
            return rt;
        }

        // ------------------------------------------------------------------ text

        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, TMP_FontAsset font = null,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool wrap = true)
        {
            var t = UIKit.Label("Text", parent, text, size, color, FontStyles.Normal, align);
            t.font = font ?? Semi;
            t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.richText = true;
            return t;
        }

        // Type scale (Expo points x 2.6).
        public static TextMeshProUGUI Display(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft) => Text(p, s, 88, Theme.Teal, Extra, a);
        public static TextMeshProUGUI Title(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft) => Text(p, s, 68, Theme.Teal, Extra, a);
        /// Light, large card title used on the prototype cards ("Practice", "Level 4", "Review").
        public static TextMeshProUGUI CardTitle(Transform p, string s) => Text(p, s, 100, Theme.Teal, Regular);
        public static TextMeshProUGUI Heading(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft) => Text(p, s, 47, Theme.Body, Bold, a);
        public static TextMeshProUGUI Body(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft) => Text(p, s, 39, Theme.Body, Semi, a);
        public static TextMeshProUGUI Caption(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft) => Text(p, s, 32, Theme.Grey, Semi, a);
        public static TextMeshProUGUI Eyebrow(Transform p, string s, TextAlignmentOptions a = TextAlignmentOptions.TopLeft)
        {
            var t = Text(p, s, 31, Theme.DarkTeal, Bold, a);
            t.characterSpacing = 4;
            return t;
        }

        // ------------------------------------------------------------------ surfaces

        /// White card with a teal border (24pt radius, 3pt border) and a vertical layout inside.
        public static RectTransform Card(Transform parent, float spacing = 30, int pad = 44, Color? border = null)
        {
            var img = UIKit.Img("Card", parent, SpriteFactory.Rounded, border ?? Theme.Teal);
            img.pixelsPerUnitMultiplier = 0.55f;
            var fill = UIKit.Img("Fill", img.transform, SpriteFactory.Rounded, Color.white);
            fill.pixelsPerUnitMultiplier = 0.6f;
            fill.rectTransform.Stretch(7, 7, 7, 7);
            fill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var v = img.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return img.rectTransform;
        }

        public static Image Divider(Transform parent)
        {
            var d = UIKit.Img("Divider", parent, null, Theme.Track);
            d.Size(height: 3);
            return d;
        }

        // ------------------------------------------------------------------ buttons

        /// The rounded "pill" button with a darker bottom edge, as on the slides.
        public static Button Pill(Transform parent, string label, Action onClick, PillStyle style = PillStyle.Solid, float height = 132, float fontSize = 46)
        {
            var edgeColor = style == PillStyle.Solid ? Theme.DarkTeal : style == PillStyle.Outline ? Theme.Teal : new Color(0, 0, 0, 0);
            var edge = UIKit.Img("Pill_" + label, parent, SpriteFactory.Rounded, edgeColor, raycast: true);
            edge.pixelsPerUnitMultiplier = 0.45f;
            edge.Size(height: height);
            Image face = edge;
            if (style != PillStyle.Ghost)
            {
                face = UIKit.Img("Face", edge.transform, SpriteFactory.Rounded, style == PillStyle.Solid ? Theme.Teal : Color.white);
                face.pixelsPerUnitMultiplier = 0.5f;
                if (style == PillStyle.Solid) face.rectTransform.Stretch(0, 10, 0, 0);
                else face.rectTransform.Stretch(6, 6, 6, 6);
            }
            var t = Text(face.transform, label, fontSize, style == PillStyle.Solid ? Color.white : Theme.DarkTeal, Bold, TextAlignmentOptions.Center, wrap: false);
            t.rectTransform.Stretch(20, 0, 20, 0);
            var btn = edge.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        public static void SetEnabled(this Button b, bool on)
        {
            b.interactable = on;
            var g = b.GetComponent<CanvasGroup>() ?? b.gameObject.AddComponent<CanvasGroup>();
            g.alpha = on ? 1f : 0.4f;
        }

        /// Underlined text link.
        public static Button Link(Transform parent, string label, Action onClick, float size = 37, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Text(parent, label, size, Theme.DarkTeal, Bold, align, wrap: false);
            t.fontStyle = FontStyles.Underline;
            t.raycastTarget = true;
            var b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        /// Teal circle with a chevron, or a bare chevron (plain) as on the Practice and Review cards.
        public static Button Arrow(Transform parent, int dir, Action onClick, bool plain = false)
        {
            float s = plain ? 90 : 116;
            var bg = UIKit.Img(dir < 0 ? "Prev" : "Next", parent, SpriteFactory.Disc, plain ? new Color(0, 0, 0, 0) : Theme.Teal, raycast: true);
            bg.Size(s, s);
            var chev = UIKit.Img("Chevron", bg.transform, SpriteFactory.Chevron, plain ? Theme.DarkTeal : Color.white);
            chev.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(dir < 0 ? -3 : 3, 0), plain ? new Vector2(46, 64) : new Vector2(40, 56));
            if (dir < 0) chev.rectTransform.localScale = new Vector3(-1, 1, 1);
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = plain ? chev : bg;
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        /// The round "?" help button.
        public static Button Help(Transform parent, Action onClick)
        {
            var ring = UIKit.Img("Help", parent, SpriteFactory.Disc, Theme.Teal, raycast: true);
            ring.Size(104, 104);
            var fill = UIKit.Img("Fill", ring.transform, SpriteFactory.Disc, Color.white);
            fill.rectTransform.Stretch(7, 7, 7, 7);
            var q = Text(ring.transform, "?", 54, Theme.Teal, Extra, TextAlignmentOptions.Center, false);
            q.rectTransform.Stretch(0, 4, 0, 0);
            var b = ring.gameObject.AddComponent<Button>();
            b.targetGraphic = fill;
            b.onClick.AddListener(() => onClick?.Invoke());
            return b;
        }

        /// Top bar: back link or menu icon on the left, "?" on the right.
        public static RectTransform TopBar(Transform parent, string back, Action onBack, Action onHelp = null, Action onMenu = null)
        {
            var row = Row(parent, 10);
            row.Size(height: 110);
            if (onMenu != null)
            {
                var m = UIKit.Img("Menu", row, null, new Color(0, 0, 0, 0), raycast: true);
                m.Size(90, 90);
                for (int i = 0; i < 3; i++)
                {
                    var bar = UIKit.Img("Bar", m.transform, SpriteFactory.Rounded, Theme.Teal);
                    bar.pixelsPerUnitMultiplier = 4f;
                    bar.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 24 - i * 24), new Vector2(78, 9), new Vector2(0, 0.5f));
                }
                m.gameObject.AddComponent<Button>().onClick.AddListener(() => onMenu());
            }
            else if (onBack != null)
            {
                var tri = UIKit.Img("Back", row, SpriteFactory.Triangle, Theme.Teal, raycast: true);
                tri.Size(44, 44);
                tri.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                tri.gameObject.AddComponent<Button>().onClick.AddListener(() => onBack());
                var lbl = Text(row, back, 42, Theme.Body, Bold, TextAlignmentOptions.Left, false);
                lbl.raycastTarget = true;
                lbl.gameObject.AddComponent<Button>().onClick.AddListener(() => onBack());
            }
            Spacer(row, 0, 1);
            if (onHelp != null) Help(row, onHelp);
            return row;
        }

        // ------------------------------------------------------------------ small pieces

        public static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, a);

        /// Word chip. With a colour it is tinted (Colors theme); without, it is neutral grey.
        public static RectTransform Chip(Transform parent, string label, Color? color = null, bool strong = false, bool check = false)
        {
            var bg = UIKit.Img("Chip_" + label, parent, SpriteFactory.Rounded,
                color.HasValue ? Alpha(color.Value, strong ? 0.9f : 0.25f) : Hex("EEF3F1"));
            bg.pixelsPerUnitMultiplier = 0.9f;
            var h = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(28, 28, 10, 12);
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            h.spacing = 8;
            h.childAlignment = TextAnchor.MiddleCenter;
            // Nunito has no tick glyph, so the "learned" mark is a sprite.
            if (check) UIKit.Img("Check", bg.transform, SpriteFactory.Check, strong ? Color.white : Theme.Body).Size(30, 30);
            Text(bg.transform, label, 34, strong ? Color.white : Theme.Body, Bold, TextAlignmentOptions.Center, false);
            return bg.rectTransform;
        }

        public static RectTransform Stars(Transform parent, int count, float size = 44, float gap = 6)
        {
            var row = Row(parent, gap, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
                UIKit.Img("Star", row, SpriteFactory.Star, i < count ? Theme.Gold : Hex("C9D3D0")).Size(size, size);
            return row;
        }

        public static RectTransform Dots(Transform parent, int count, int index, float size = 34)
        {
            var row = Row(parent, 22, TextAnchor.MiddleCenter);
            for (int i = 0; i < count; i++)
            {
                var ring = UIKit.Img("Dot", row, SpriteFactory.Disc, Theme.Teal);
                ring.Size(size, size);
                if (i != index)
                {
                    var hole = UIKit.Img("Hole", ring.transform, SpriteFactory.Disc, Color.white);
                    hole.rectTransform.Stretch(5, 5, 5, 5);
                }
            }
            return row;
        }

        /// Glossy bubble.
        public static Image Ball(Transform parent, float size, Color color)
        {
            var b = UIKit.Img("Ball", parent, SpriteFactory.Disc, color);
            b.Size(size, size);
            var g = UIKit.Img("Gloss", b.transform, SpriteFactory.Disc, new Color(1, 1, 1, 0.4f));
            g.rectTransform.Place(new Vector2(0.32f, 0.72f), Vector2.zero, Vector2.one * size * 0.24f);
            return b;
        }

        /// Theme icon: a teal disc with a simple glyph drawn from shapes.
        public static Image ThemeIcon(Transform parent, string icon, float size = 130)
        {
            var disc = UIKit.Img("Icon_" + icon, parent, SpriteFactory.Disc, Theme.Teal);
            disc.Size(size, size);
            var t = disc.transform;
            float u = size / 100f;
            void Dot(Color c, float x, float y, float d) =>
                UIKit.Img("G", t, SpriteFactory.Disc, c).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x * u, y * u), Vector2.one * d * u);
            void Box(Color c, float x, float y, float w, float h, float rot)
            {
                var b = UIKit.Img("G", t, SpriteFactory.Rounded, c);
                b.pixelsPerUnitMultiplier = 8f / u;
                b.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x * u, y * u), new Vector2(w * u, h * u));
                b.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
            }
            switch (icon)
            {
                case "colors":
                    Dot(Hex("EE6A85"), -9, 6, 38); Dot(Hex("F5C82E"), 9, 6, 38); Dot(Hex("6AA6E8"), 0, -9, 38);
                    break;
                case "family":
                    Dot(Color.white, -12, 12, 22); Dot(Color.white, 12, 12, 22); Dot(Color.white, -12, -12, 22); Dot(Color.white, 12, -12, 22);
                    break;
                case "animals":
                    Dot(Color.white, 0, -10, 34); Dot(Color.white, -20, 8, 14); Dot(Color.white, -8, 20, 14); Dot(Color.white, 8, 20, 14); Dot(Color.white, 20, 8, 14);
                    break;
                case "moving": // three footsteps climbing to the right
                    Dot(Color.white, -22, -20, 20); Dot(Color.white, 0, -2, 20); Dot(Color.white, 22, 16, 20);
                    Dot(Color.white, -14, -26, 10); Dot(Color.white, 8, -8, 10); Dot(Color.white, 30, 10, 10);
                    break;
                case "everyday": // sun
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        Dot(Hex("F5C82E"), Mathf.Cos(a) * 30, Mathf.Sin(a) * 30, 12);
                    }
                    Dot(Hex("F5C82E"), 0, 0, 38);
                    break;
                case "play": // ball with a stripe
                    Dot(Color.white, 0, 0, 52);
                    Box(Hex("EE6A85"), 0, 0, 52, 12, 35);
                    break;
                case "senses": // eye
                    UIKit.Img("G", t, SpriteFactory.Disc, Color.white).rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64 * u, 36 * u));
                    Dot(Hex("2B8C7E"), 0, 0, 24);
                    Dot(Hex("3F4A48"), 0, 0, 12);
                    break;
                case "clothes": // t-shirt
                    Box(Color.white, 0, -6, 30, 40, 0);
                    Box(Color.white, -18, 10, 22, 14, -30);
                    Box(Color.white, 18, 10, 22, 14, 30);
                    Dot(Theme.Teal, 0, 15, 12);
                    break;
                case "fruit": // apple
                    Dot(Hex("EE6A85"), 0, -4, 46);
                    var stem = UIKit.Img("Leaf", t, SpriteFactory.Disc, Hex("8ACB4F"));
                    stem.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(8 * u, 24 * u), new Vector2(18 * u, 10 * u));
                    stem.rectTransform.localRotation = Quaternion.Euler(0, 0, 30);
                    break;
                case "vehicles": // car
                    Box(Color.white, 0, 2, 60, 20, 0);
                    Box(Color.white, 0, 14, 34, 18, 0);
                    Dot(Hex("3F4A48"), -16, -10, 14); Dot(Hex("3F4A48"), 16, -10, 14);
                    break;
                default:
                    Dot(Color.white, 0, -4, 46);
                    var leaf = UIKit.Img("Leaf", t, SpriteFactory.Disc, Hex("8ACB4F"));
                    leaf.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(8 * u, 24 * u), new Vector2(18 * u, 10 * u));
                    leaf.rectTransform.localRotation = Quaternion.Euler(0, 0, 30);
                    break;
            }
            return disc;
        }

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }

        // ------------------------------------------------------------------ inputs

        /// Slow <-> Normal speed slider (0.4 .. 1).
        public static Slider SpeedSlider(Transform parent, float value, Action<float> onChange)
        {
            var row = Row(parent, 24);
            Text(row, "Slow", 34, Theme.Body, Semi, TextAlignmentOptions.Left, false);
            var s = MakeSlider(row, 0.4f, 1f, value, onChange);
            s.Size(height: 80, flexW: 1);
            Text(row, "Normal", 34, Theme.Body, Semi, TextAlignmentOptions.Left, false);
            return s;
        }

        public static Slider MakeSlider(Transform parent, float min, float max, float value, Action<float> onChange)
        {
            var root = UIKit.Rect("Slider", parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var track = UIKit.Img("Track", root, SpriteFactory.Rounded, Theme.Track);
            track.pixelsPerUnitMultiplier = 3f;
            track.rectTransform.anchorMin = new Vector2(0, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 16);
            var fillArea = UIKit.Rect("FillArea", root);
            fillArea.anchorMin = new Vector2(0, 0.5f);
            fillArea.anchorMax = new Vector2(1, 0.5f);
            fillArea.sizeDelta = new Vector2(-40, 16);
            var fill = UIKit.Img("Fill", fillArea, SpriteFactory.Rounded, Theme.Teal);
            fill.pixelsPerUnitMultiplier = 3f;
            fill.rectTransform.sizeDelta = new Vector2(0, 0);
            // Slider stretches the handle to the handle area's height, so the area is a 68-high strip and the
            // handle only sets its width: the knob stays a 68x68 circle whatever height the slider row gets.
            var handleArea = UIKit.Rect("HandleArea", root);
            handleArea.anchorMin = new Vector2(0, 0.5f);
            handleArea.anchorMax = new Vector2(1, 0.5f);
            handleArea.sizeDelta = new Vector2(-68, 68);
            var handle = UIKit.Img("Handle", handleArea, SpriteFactory.Disc, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(68, 0);
            var dot = UIKit.Img("Dot", handle.transform, SpriteFactory.Disc, Theme.Teal);
            dot.rectTransform.Stretch(8, 8, 8, 8);
            var s = root.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = dot;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        // ------------------------------------------------------------------ scrolling screen and dialogs

        /// A screen whose content scrolls vertically. Returns the content column (max 1000 units wide, centred).
        public static RectTransform ScrollScreen(RectTransform host, float spacing = 32, int top = 30, int bottom = 300)
        {
            var scrollGo = UIKit.Rect("Scroll", host).Stretch();
            var viewport = UIKit.Rect("Viewport", scrollGo).Stretch();
            viewport.gameObject.AddComponent<RectMask2D>();
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0);
            var content = UIKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0.5f, 1);
            content.anchorMax = new Vector2(0.5f, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = new Vector2(1000, 0);
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(0, 0, top, bottom);
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scrollGo.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = viewport;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Elastic;
            sr.scrollSensitivity = 240f;
            return content;
        }

        /// Dimmed overlay with a centred card. Returns the card.
        public static RectTransform Dialog(RectTransform host, out GameObject overlay, float width = 860)
        {
            var dim = UIKit.Img("Dialog", host, null, new Color(0.1f, 0.15f, 0.14f, 0.5f), raycast: true);
            dim.rectTransform.Stretch();
            overlay = dim.gameObject;
            var holder = UIKit.Rect("Holder", dim.transform).Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 0));
            var v = holder.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            holder.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return Card(holder);
        }

        /// Yes/No confirmation.
        public static void Confirm(RectTransform host, string title, string body, string yes, Action onYes)
        {
            var card = Dialog(host, out var overlay);
            Title(card, title);
            Body(card, body);
            Pill(card, yes, () => { UnityEngine.Object.Destroy(overlay); onYes(); });
            Pill(card, "Cancel", () => UnityEngine.Object.Destroy(overlay), PillStyle.Outline);
        }

        /// Short message at the bottom of the screen.
        public static void Toast(RectTransform host, string msg, float seconds = 2.2f)
        {
            var bg = UIKit.Img("Toast", host, SpriteFactory.Rounded, new Color(0.25f, 0.29f, 0.28f, 0.94f));
            bg.pixelsPerUnitMultiplier = 1.5f;
            var t = Text(bg.transform, msg, 36, Color.white, Bold, TextAlignmentOptions.Center);
            t.rectTransform.Stretch(36, 18, 36, 18);
            float w = Mathf.Min(980, t.GetPreferredValues(msg).x + 90);
            float h = t.GetPreferredValues(msg, w - 72, 0).y + 50;
            bg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 220), new Vector2(w, h));
            UnityEngine.Object.Destroy(bg.gameObject, seconds);
        }
    }

    /// Wrapping horizontal layout for chips.
    public class FlowLayout : LayoutGroup
    {
        public float SpacingX = 16, SpacingY = 16;

        public override void CalculateLayoutInputHorizontal()
        {
            base.CalculateLayoutInputHorizontal();
            SetLayoutInputForAxis(padding.horizontal, LayoutUtility.DefaultMaxSize, padding.horizontal, 1, 0);
        }

        public override void CalculateLayoutInputVertical()
        {
            float h = Run(false);
            SetLayoutInputForAxis(h, LayoutUtility.DefaultMaxSize, h, -1, 1);
        }

        public override void SetLayoutHorizontal() => Run(true);
        public override void SetLayoutVertical() => Run(true);

        float Run(bool apply)
        {
            float width = rectTransform.rect.width - padding.horizontal;
            float x = 0, y = 0, rowH = 0;
            foreach (var child in rectChildren)
            {
                float cw = Mathf.Min(LayoutUtility.GetPreferredWidth(child), Mathf.Max(1, width));
                float ch = LayoutUtility.GetPreferredHeight(child);
                if (x > 0 && x + cw > width)
                {
                    x = 0;
                    y += rowH + SpacingY;
                    rowH = 0;
                }
                if (apply)
                {
                    SetChildAlongAxis(child, 0, padding.left + x, cw);
                    SetChildAlongAxis(child, 1, padding.top + y, ch);
                }
                x += cw + SpacingX;
                rowH = Mathf.Max(rowH, ch);
            }
            return padding.vertical + y + rowH;
        }
    }
}
