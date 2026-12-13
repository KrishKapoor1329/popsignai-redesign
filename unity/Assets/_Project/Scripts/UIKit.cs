using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PopSign
{
    /// Small helpers for building uGUI from code. Everything is in canvas units (reference width 1080).
    public static class UIKit
    {
        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// Places a fixed-size rect relative to an anchor point of its parent.
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Img(string name, Transform parent, Sprite sprite, Color color, bool raycast = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static TextMeshProUGUI Label(string name, Transform parent, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.fontStyle = style;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// Rounded rectangle button (the teal "Pause / Review Signs / How To Play" style).
        public static Button Pill(string name, Transform parent, string text, Color bg, Color fg, float fontSize, Action onClick,
            bool outline = false)
        {
            var img = Img(name, parent, SpriteFactory.Rounded, outline ? Theme.Teal : bg, raycast: true);
            img.pixelsPerUnitMultiplier = 2f; // 16-unit corners
            if (outline)
            {
                var inner = Img("Inner", img.transform, SpriteFactory.Rounded, Color.white);
                inner.pixelsPerUnitMultiplier = 2.4f;
                inner.rectTransform.Stretch(6, 6, 6, 6);
            }
            var label = Label("Label", img.transform, text, fontSize, fg);
            label.rectTransform.Stretch();
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        /// Round button with a disc background.
        public static Button Round(string name, Transform parent, Color bg, Action onClick)
        {
            var img = Img(name, parent, SpriteFactory.Disc, bg, raycast: true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }
    }
}
