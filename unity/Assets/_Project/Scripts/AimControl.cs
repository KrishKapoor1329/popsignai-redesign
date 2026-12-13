using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopSign
{
    /// Holds the cannon's aim angle. Builds one of two input styles:
    ///  - Slider (After):  drag anywhere on a full-width strip. The angle follows the thumb continuously,
    ///                     and the thumb's arrow tilts with the aim.
    ///  - Arrows (Before): the original's left and right rotate buttons, which turn the cannon while held.
    public class AimControl : MonoBehaviour
    {
        public const float MaxAngle = 75f;      // degrees either side of straight up
        const float ArrowSpeed = 40f;           // deg/s while a "Before" arrow is held
        const float ArrowTapStep = 2f;          // nudge on the first press, so a quick tap still moves it

        /// Degrees from vertical. Positive values aim right.
        public float Angle { get; private set; }
        public event Action<float> Changed;

        /// Unit direction for the current angle, in the field's coordinate space (+y up).
        public Vector2 Direction => new(Mathf.Sin(Angle * Mathf.Deg2Rad), Mathf.Cos(Angle * Mathf.Deg2Rad));

        Slider slider;
        RectTransform thumbArrow, centerFill;
        TextMeshProUGUI hint;
        int holdDir;

        public void SetAngle(float a)
        {
            a = Mathf.Clamp(a, -MaxAngle, MaxAngle);
            if (Mathf.Approximately(a, Angle)) return;
            Angle = a;
            if (slider != null) slider.SetValueWithoutNotify(a);
            RefreshSliderVisuals();
            Changed?.Invoke(a);
        }

        void Update()
        {
            if (holdDir != 0) SetAngle(Angle + holdDir * ArrowSpeed * Time.unscaledDeltaTime);
        }

        // ---------------- After: slider ----------------

        public static AimControl BuildSlider(RectTransform strip)
        {
            var aim = strip.gameObject.AddComponent<AimControl>();

            // An invisible hit area that covers the whole strip, so the touch target is large.
            var hit = strip.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);

            var track = UIKit.Img("Track", strip, SpriteFactory.Rounded, Theme.Track);
            track.pixelsPerUnitMultiplier = 2.2f;
            track.rectTransform.anchorMin = new Vector2(0, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0, 30);

            // The handle travels inside this area. Inset by the thumb radius so the thumb stays on screen.
            const float thumb = 116f;
            var slideArea = UIKit.Rect("Handle Slide Area", strip).Stretch(thumb / 2, 0, thumb / 2, 0);

            // Teal fill from the centre (straight up) to the thumb shows which way you are leaning.
            aim.centerFill = UIKit.Img("CenterFill", slideArea, SpriteFactory.Rounded, Theme.Teal).rectTransform;
            aim.centerFill.GetComponent<Image>().pixelsPerUnitMultiplier = 2.2f;

            var tick = UIKit.Img("CenterTick", slideArea, SpriteFactory.Rounded, Theme.DarkTeal);
            tick.pixelsPerUnitMultiplier = 8f;
            tick.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8, 56));

            // Slider stretches handleRect to the full height of the slide area, so it is an invisible column
            // and the round thumb sits centred inside it at a fixed size. Otherwise the thumb draws as a tall oval.
            var handleRoot = UIKit.Rect("Handle", slideArea);
            handleRoot.sizeDelta = new Vector2(thumb, 0);
            var handle = UIKit.Img("Thumb", handleRoot, SpriteFactory.Disc, Theme.Teal);
            handle.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(thumb, thumb));
            var ring = UIKit.Img("Ring", handle.transform, SpriteFactory.Ring, Color.white);
            ring.rectTransform.Stretch(6, 6, 6, 6);
            aim.thumbArrow = UIKit.Img("Arrow", handle.transform, SpriteFactory.Arrow, Color.white).rectTransform;
            aim.thumbArrow.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));

            aim.hint = UIKit.Label("Hint", strip, "Slide to aim", 34, Theme.DarkTeal);
            aim.hint.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, 4), new Vector2(600, 44), new Vector2(0.5f, 0f));

            var s = strip.gameObject.AddComponent<Slider>();
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = -MaxAngle;
            s.maxValue = MaxAngle;
            s.handleRect = handleRoot;
            s.targetGraphic = handle;
            s.transition = Selectable.Transition.ColorTint;
            var colors = s.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            s.colors = colors;
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.SetValueWithoutNotify(0);
            s.onValueChanged.AddListener(v =>
            {
                if (aim.hint != null) aim.hint.gameObject.SetActive(false); // the hint is only needed until first use
                aim.SetAngle(v);
            });
            aim.slider = s;
            aim.RefreshSliderVisuals();
            return aim;
        }

        void RefreshSliderVisuals()
        {
            if (slider == null) return;
            float t = Mathf.InverseLerp(-MaxAngle, MaxAngle, Angle);
            centerFill.anchorMin = new Vector2(Mathf.Min(0.5f, t), 0.5f);
            centerFill.anchorMax = new Vector2(Mathf.Max(0.5f, t), 0.5f);
            centerFill.sizeDelta = new Vector2(0, 30);
            centerFill.anchoredPosition = Vector2.zero;
            thumbArrow.localRotation = Quaternion.Euler(0, 0, -Angle);
        }

        // ---------------- Before: rotate arrows ----------------

        public static AimControl BuildArrows(RectTransform host, RectTransform leftBtn, RectTransform rightBtn)
        {
            var aim = host.gameObject.AddComponent<AimControl>();
            Wire(aim, leftBtn, -1, 90f);
            Wire(aim, rightBtn, +1, -90f);
            return aim;
        }

        static void Wire(AimControl aim, RectTransform btn, int dir, float arrowRot)
        {
            var bg = UIKit.Img("Bg", btn, SpriteFactory.Disc, Color.white, raycast: true);
            bg.rectTransform.Stretch();
            var border = UIKit.Img("Border", btn, SpriteFactory.Ring, Theme.Hill);
            border.rectTransform.Stretch();
            var arrow = UIKit.Img("Arrow", btn, SpriteFactory.Triangle, Theme.Hill);
            arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, arrowRot);

            var hold = bg.gameObject.AddComponent<HoldButton>();
            hold.OnHold = down =>
            {
                if (down)
                {
                    aim.holdDir = dir;
                    aim.SetAngle(aim.Angle + dir * ArrowTapStep);
                }
                else if (aim.holdDir == dir) aim.holdDir = 0;
            };
        }
    }
}
