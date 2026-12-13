using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopSign
{
    /// The menu screens. Each one matches a screen of the Expo app (src/app/*.tsx), which follows Prototypes 1-3.
    public static class Screens
    {
        static App Nav => App.I;

        // ------------------------------------------------------------------ home

        public static void Logo(Transform parent)
        {
            var col = Ui.Column(parent, 6, null, TextAnchor.UpperCenter);
            var balls = Ui.Row(col, 22, TextAnchor.MiddleCenter);
            Ui.Ball(balls, 58, Theme.Bubble[1]);
            Ui.Ball(balls, 78, Theme.Bubble[4]);
            Ui.Ball(balls, 50, Theme.Bubble[2]);
            Ui.Ball(balls, 64, Theme.Bubble[3]);
            var name = Ui.Text(col, "PopSignAI", 150, Theme.Teal, Ui.Extra, TextAlignmentOptions.Center, false);
            name.characterSpacing = -2;
        }

        public static void Home(RectTransform host)
        {
            var c = Ui.ScrollScreen(host, 36, 220);
            Logo(c);
            Ui.Body(c, "Learn American Sign Language one bubble at a time.", TextAlignmentOptions.Center);
            Ui.Pill(c, Store.PlayedCount > 0 ? "Continue" : "Play", () => Nav.Push("themes"), PillStyle.Solid, 160, 56);
            Ui.Pill(c, "How to play", () => Nav.Push("howto"), PillStyle.Outline);
            Ui.Link(c, "Reset progress", () => Ui.Confirm(host, "Reset progress?", "Clears your stars and shows the intro and tutorial again.", "Reset", () =>
            {
                Store.ResetProgress();
                Nav.Refresh();
            }));
            // Credit for the sign videos (the PopSign repo is MIT, which asks to keep its notice).
            Ui.Caption(c, "Sign videos: PopSign, Georgia Tech (MIT licence)", TextAlignmentOptions.Center);
        }

        // ------------------------------------------------------------------ select theme (Prototype 3, screen 1)

        public static void Themes(RectTransform host)
        {
            var c = Ui.ScrollScreen(host, 34, 10);
            Ui.TopBar(c, null, null, () => Nav.Push("howto"), () => Nav.DismissTo("home"));
            var title = Ui.Text(c, "SELECT THEME", 84, Theme.Teal, Ui.Regular, TextAlignmentOptions.Center, false);
            title.characterSpacing = 6;
            Ui.Caption(c, "Every level teaches words from one theme", TextAlignmentOptions.Center).fontSize = 34;
            foreach (var t in Vocab.Themes)
            {
                var levels = Vocab.LevelsOf(t.Id);
                int done = levels.Count(l => Store.Stars(l.Id) > 0);
                int total = levels.Sum(l => Store.Stars(l.Id));
                int avg = done > 0 ? Mathf.RoundToInt(total / (float)done) : 0;

                var card = Ui.Card(c, 26, 38);
                var id = t.Id;
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => Nav.Push("theme:" + id));
                card.GetComponent<Image>().raycastTarget = true;

                var head = Ui.Row(card, 30);
                Ui.ThemeIcon(head, t.Icon, 130);
                var names = Ui.Column(head, 0);
                names.Size(flexW: 1);
                Ui.Text(names, t.Name, 54, Theme.Body, Ui.Semi, TextAlignmentOptions.Left, false);
                Ui.Text(names, $"{t.Difficulty}{(t.Verbs ? " · action words" : "")} · {done} of {levels.Count} levels", 34, Theme.Grey, Ui.Semi, TextAlignmentOptions.Left, false);
                Ui.Stars(head, avg, 44);

                var chips = Ui.Flow(card, 16);
                // Only Colors tints its chips (the chip shows the colour); the other themes use neutral chips.
                foreach (var w in t.Words.Take(5))
                    Ui.Chip(chips, w, t.WordColors != null && t.WordColors.TryGetValue(w, out var col) ? col : (Color?)null);
            }
        }

        // ------------------------------------------------------------------ theme level map

        public static void ThemeMap(RectTransform host, ThemeDef t)
        {
            var c = Ui.ScrollScreen(host, 30, 10);
            Ui.TopBar(c, "All themes", () => Nav.Back(), () => Nav.Push("howto"));
            var top = Ui.Column(c, 10, null, TextAnchor.UpperCenter);
            var levels = Vocab.LevelsOf(t.Id);
            var iconHolder = Ui.Row(top, 0, TextAnchor.MiddleCenter);
            Ui.ThemeIcon(iconHolder, t.Icon, 150);
            Ui.Text(top, t.Name.ToUpperInvariant(), 88, Theme.Teal, Ui.Extra, TextAlignmentOptions.Center, false);
            Ui.Caption(top, $"{t.Difficulty} · levels 1-{levels.Count - 1} open, finish level {levels.Count - 1} for the review level",
                TextAlignmentOptions.Center).fontSize = 34;

            var next = levels.FirstOrDefault(l => Store.IsUnlocked(l) && Store.Stars(l.Id) == 0);
            for (int rowStart = 0; rowStart < levels.Count; rowStart += 3)
            {
                var row = Ui.Row(c, 60, TextAnchor.UpperCenter);
                for (int k = rowStart; k < Mathf.Min(rowStart + 3, levels.Count); k++)
                    LevelNode(row, levels[k], levels[k] == next);
            }

            var learned = new HashSet<string>(levels.Where(l => Store.Stars(l.Id) > 0).SelectMany(l => l.Words));
            var card = Ui.Card(c, 24, 40);
            Ui.Heading(card, "Words in " + t.Name);
            var chips = Ui.Flow(card, 16);
            foreach (var w in t.Words)
            {
                Color? col = t.WordColors != null && t.WordColors.TryGetValue(w, out var cc) ? cc : (Color?)null;
                Ui.Chip(chips, w, learned.Contains(w) ? col ?? Theme.Teal : col, check: learned.Contains(w));
            }
            Ui.Caption(card, "Ticked words are ones you have cleared a level with.");
        }

        static void LevelNode(Transform row, LevelDef l, bool isNext)
        {
            int stars = Store.Stars(l.Id);
            bool open = Store.IsUnlocked(l);
            var col = Ui.Column(row, 12, null, TextAnchor.UpperCenter);
            col.Size(250);
            Ui.Stars(col, stars, 40, 4).GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var holder = Ui.Row(col, 0, TextAnchor.MiddleCenter);
            var ring = UIKit.Img("Ring", holder, SpriteFactory.Disc, isNext ? Theme.Gold : new Color(0, 0, 0, 0), raycast: open);
            ring.Size(212, 212);
            var disc = UIKit.Img("Disc", ring.transform, SpriteFactory.Disc,
                !open ? Ui.Hex("C9D3D0") : stars > 0 ? Ui.Hex("247A6E") : Theme.Teal);
            disc.rectTransform.Stretch(12, 12, 12, 12);
            if (open)
            {
                var n = Ui.Text(disc.transform, l.Number.ToString(), 100, Color.white, Ui.Extra, TextAlignmentOptions.Center, false);
                n.rectTransform.Stretch(0, 6, 0, 0);
                var id = l.Id;
                ring.gameObject.AddComponent<Button>().onClick.AddListener(() => Nav.Push("level:" + id));
            }
            else LockGlyph(disc.transform);
            Ui.Caption(col, l.NewWords.Length > 0 ? $"{l.NewWords.Length} new" : "review", TextAlignmentOptions.Center);
        }

        static void LockGlyph(Transform parent)
        {
            var shackle = UIKit.Img("Shackle", parent, SpriteFactory.Ring, Color.white);
            shackle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(64, 64));
            var body = UIKit.Img("Body", parent, SpriteFactory.Rounded, Color.white);
            body.pixelsPerUnitMultiplier = 3f;
            body.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -16), new Vector2(84, 64));
        }

        // ------------------------------------------------------------------ level intro (Prototype 3, screen 3)

        public static void LevelIntro(RectTransform host, LevelDef level)
        {
            var c = Ui.ScrollScreen(host, 30, 90);
            var card = Ui.Card(c, 30, 46);
            var head = Ui.Row(card, 10);
            Ui.Text(head, $"{level.Theme.Name} · {level.Theme.Difficulty}", 34, Theme.Body, Ui.Semi, TextAlignmentOptions.Left, false);
            Ui.Spacer(head, 0, 1);
            Ui.Link(head, "All themes", () => Nav.DismissTo("themes"), 34);
            Ui.CardTitle(card, "Level " + level.Number);

            int n = level.NewWords.Length, r = level.ReviewWords.Length;
            string summary = n > 0 && r > 0
                ? $"You will learn {n} new {(n == 1 ? "word" : "words")} and see {r} {(r == 1 ? "word" : "words")} from earlier levels again."
                : n > 0 ? $"You will learn {n} new words." : $"A review level: all {r} words are ones you've seen before.";
            Ui.Body(card, summary);

            if (n > 0)
            {
                Ui.Heading(card, "New in this level");
                var tiles = Ui.Flow(card, 26);
                for (int i = 0; i < n; i++) WordTile(tiles, level, i);
            }
            if (r > 0)
            {
                Ui.Heading(card, n > 0 ? "Back from earlier" : "Words in this level");
                var chips = Ui.Flow(card, 16);
                for (int i = 0; i < r; i++) Ui.Chip(chips, level.ReviewWords[i], level.Colors[n + i]);
            }
            Ui.Divider(card);
            var foot = Ui.Row(card, 10, TextAnchor.LowerLeft);
            var moves = Ui.Column(foot, 0);
            Ui.Caption(moves, "Moves");
            Ui.Text(moves, level.Moves.ToString(), 70, Theme.Body, Ui.Extra, TextAlignmentOptions.Left, false);
            Ui.Spacer(foot, 0, 1);
            var starsCol = Ui.Column(foot, 8, null, TextAnchor.UpperRight);
            Ui.Caption(starsCol, "Your stars", TextAlignmentOptions.Right);
            Ui.Stars(starsCol, Store.Stars(level.Id), 60);
            Ui.Pill(card, "Practice the words", () => Nav.Push("practice:" + level.Id));
            Ui.Link(card, "Skip practice and play", () => Nav.Push("play:" + level.Id));
        }

        static void WordTile(Transform parent, LevelDef level, int i)
        {
            var color = level.Colors[i];
            var tile = UIKit.Img("Tile_" + level.NewWords[i], parent, SpriteFactory.Rounded, Ui.Alpha(color, 0.6f), raycast: true);
            tile.pixelsPerUnitMultiplier = 0.9f;
            tile.Size(250, 216);
            var fill = UIKit.Img("Fill", tile.transform, SpriteFactory.Rounded, Color.Lerp(Color.white, color, 0.25f));
            fill.pixelsPerUnitMultiplier = 0.95f;
            fill.rectTransform.Stretch(4, 4, 4, 4);
            var play = UIKit.Img("Play", tile.transform, SpriteFactory.Disc, Theme.Navy);
            play.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(68, 68));
            var tri = UIKit.Img("Tri", play.transform, SpriteFactory.Triangle, Color.white);
            tri.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(3, 0), new Vector2(36, 36));
            tri.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            var w = Ui.Text(tile.transform, level.NewWords[i], 40, Theme.Body, Ui.Bold, TextAlignmentOptions.Center, false);
            w.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -48), new Vector2(240, 60));
            int start = i;
            tile.gameObject.AddComponent<Button>().onClick.AddListener(() => Nav.Push($"practice:{level.Id}:{start}"));
        }
    }

    // ------------------------------------------------------------------ onboarding

    /// First launch: three short cards, then the home screen.
    public class OnboardingScreen : MonoBehaviour
    {
        static readonly (string title, string body)[] Cards =
        {
            ("Learn ASL by popping bubbles", "Each bubble is a word. Watch the sign, then shoot your bubble at the matching ones. 3 in a row pop!"),
            ("Practice first", "Before every level you see the new words signed, at the speed you choose. Review them any time in a level."),
            ("Pick a theme", "Words come in themes like Colors and Animals. Start with a Starter theme if you're new to ASL."),
        };

        int step;

        void Start() => Build();

        void Build()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            var c = Ui.ScrollScreen((RectTransform)transform, 50, 300);
            Screens.Logo(c);
            var card = Ui.Card(c, 30);
            var (title, body) = Cards[step];
            bool last = step == Cards.Length - 1;
            Ui.Eyebrow(card, $"WELCOME · {step + 1} OF {Cards.Length}");
            Ui.Title(card, title);
            Ui.Body(card, body);
            Ui.Dots(card, Cards.Length, step);
            Ui.Pill(card, last ? "Let's play" : "Next", () =>
            {
                if (last) Finish();
                else { step++; Build(); }
            });
            if (!last) Ui.Link(card, "Skip intro", Finish);
        }

        void Finish()
        {
            Store.Onboarded = true;
            App.I.Refresh();
        }
    }

    // ------------------------------------------------------------------ practice (Prototype 3, screen 2)

    /// One word at a time with the sign video, a speed slider and progress dots. Replaces the original's
    /// "Put down your phone and practice the words!" screen.
    public class PracticeScreen : MonoBehaviour
    {
        LevelDef level;
        int index;
        float speed = 1f;

        public void Init(LevelDef l, int start)
        {
            level = l;
            index = Mathf.Clamp(start, 0, l.Words.Length - 1);
            Build();
        }

        void Build()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            int n = level.Words.Length;
            bool last = index == n - 1;
            string word = level.Words[index];
            var c = Ui.ScrollScreen((RectTransform)transform, 30, 90);
            var card = Ui.Card(c, 34, 46);
            var head = Ui.Row(card, 10);
            Ui.Text(head, $"Word {index + 1} of {n} · {level.Theme.Name}", 34, Theme.Body, Ui.Semi, TextAlignmentOptions.Left, false);
            Ui.Spacer(head, 0, 1);
            Ui.Link(head, "Back to themes", () => App.I.DismissTo("themes"), 34);
            Ui.CardTitle(card, "Practice");
            Ui.Text(card, word, 100, Theme.Body, Ui.Semi, TextAlignmentOptions.Center, false);
            var video = SignVideo.Build(card, 520);
            video.Play(word, speed);
            Ui.SpeedSlider(card, speed, v => { speed = v; video.SetSpeed(v); });
            var nav = Ui.Row(card, 10);
            Ui.Arrow(nav, -1, () => { index--; Build(); }, plain: true).SetEnabled(index > 0);
            Ui.Spacer(nav, 0, 1);
            Ui.Dots(nav, n, index, 44);
            Ui.Spacer(nav, 0, 1);
            Ui.Arrow(nav, 1, () => { index++; Build(); }, plain: true).SetEnabled(!last);
            Ui.Pill(card, last ? "Start level" : "Next word", () =>
            {
                if (last) App.I.Replace("play:" + level.Id);
                else { index++; Build(); }
            });
        }
    }

    // ------------------------------------------------------------------ how to play (Prototype 1)

    /// "How to Play": a full screen of six steps with a close button, opened from the "?" button anywhere.
    public class HowToScreen : MonoBehaviour
    {
        static readonly (string title, string body)[] Steps =
        {
            ("Pick a theme", "Choose a word theme. Starter themes are best if you're new to ASL."),
            ("Practice the words", "Watch each sign before the level. Slow the video down if you need to."),
            ("Watch the sign", "In a level, the video signs the word on your bubble. Work out which word it is."),
            ("Find the match", "Find bubbles with the word you saw signed. 3 or more touching bubbles pop."),
            ("Aim", "Drag the slider. The dots show where your bubble will go, even off the walls."),
            ("Shoot", "Press the \"Shoot\" button to release the ball. Stuck on a sign? Tap Skip."),
        };

        int i;

        void Start() => Build();

        void Build()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            var host = (RectTransform)transform;
            var bg = UIKit.Img("Bg", host, null, Ui.Hex("EEF4F2"), raycast: true);
            bg.rectTransform.Stretch(-200, -400, -200, -400); // also covers the safe-area margins
            var col = Ui.Column(host, 46, new RectOffset(0, 0, 40, 60));
            col.anchorMin = new Vector2(0.5f, 0);
            col.anchorMax = new Vector2(0.5f, 1);
            col.sizeDelta = new Vector2(1000, 0);
            col.anchoredPosition = Vector2.zero;
            col.GetComponent<VerticalLayoutGroup>().childForceExpandHeight = false;

            var header = UIKit.Rect("Header", col);
            header.Size(height: 130);
            var title = Ui.Text(header, "How to Play", 84, Theme.Navy, Ui.Extra, TextAlignmentOptions.Center, false);
            title.rectTransform.Stretch();
            var close = UIKit.Img("Close", header, SpriteFactory.Disc, Theme.Navy, raycast: true);
            close.rectTransform.Place(new Vector2(1, 0.5f), Vector2.zero, new Vector2(108, 108), new Vector2(1, 0.5f));
            var closeFill = UIKit.Img("Fill", close.transform, SpriteFactory.Disc, Color.white);
            closeFill.rectTransform.Stretch(7, 7, 7, 7);
            var x = Ui.Text(close.transform, "×", 80, Theme.Navy, Ui.Bold, TextAlignmentOptions.Center, false);
            x.rectTransform.Stretch(0, 8, 0, 0);
            close.gameObject.AddComponent<Button>().onClick.AddListener(() => App.I.Back());

            var (stepTitle, body) = Steps[i];
            var stepCard = UIKit.Img("Step", col, SpriteFactory.Rounded, Theme.Teal);
            stepCard.pixelsPerUnitMultiplier = 0.9f;
            var stepFill = UIKit.Img("Fill", stepCard.transform, SpriteFactory.Rounded, Color.white);
            stepFill.pixelsPerUnitMultiplier = 0.9f;
            stepFill.rectTransform.Stretch(14, 0, 0, 0);
            stepFill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var sv = stepCard.gameObject.AddComponent<VerticalLayoutGroup>();
            sv.padding = new RectOffset(60, 40, 44, 50);
            sv.spacing = 10;
            sv.childControlWidth = sv.childControlHeight = true;
            sv.childForceExpandHeight = false;
            var eyebrow = Ui.Text(stepCard.transform, $"STEP {i + 1}", 30, Theme.Navy, Ui.Bold, TextAlignmentOptions.Center, false);
            eyebrow.characterSpacing = 8;
            Ui.Text(stepCard.transform, stepTitle, 70, Theme.Navy, Ui.Extra, TextAlignmentOptions.Center, false);
            Ui.Text(stepCard.transform, body, 40, Theme.Body, Ui.Bold, TextAlignmentOptions.Center);

            var box = UIKit.Img("Demo", col, SpriteFactory.Rounded, Theme.Hill);
            box.pixelsPerUnitMultiplier = 1f;
            box.Size(height: 600);
            var boxFill = UIKit.Img("Fill", box.transform, SpriteFactory.Rounded, Ui.Hex("F3F7F6"));
            boxFill.pixelsPerUnitMultiplier = 1.1f;
            boxFill.rectTransform.Stretch(13, 13, 13, 13);
            if (i == 1 || i == 2)
            {
                var video = SignVideo.Build(box.transform, 0, showWord: i == 1);
                ((RectTransform)video.transform).Stretch(13, 13, 13, 13);
                video.Play(i == 1 ? "yellow" : "blue");
            }
            else Illustration(boxFill.rectTransform, i);

            Ui.Spacer(col, 0, 1);
            bool last = i == Steps.Length - 1;
            if (last) Ui.Pill(col, "Got it", () => App.I.Back());
            var nav = Ui.Row(col, 10);
            Ui.Arrow(nav, -1, () => { i--; Build(); }).SetEnabled(i > 0);
            Ui.Spacer(nav, 0, 1);
            Ui.Dots(nav, Steps.Length, i);
            Ui.Spacer(nav, 0, 1);
            Ui.Arrow(nav, 1, () => { i++; Build(); }).SetEnabled(!last);
        }

        /// Simple drawn demos for the steps without a sign video.
        static void Illustration(RectTransform box, int step)
        {
            var b = Theme.Bubble;
            void Bub(float x, float y, float d, Color c, string word = null, bool ring = false)
            {
                if (ring) UIKit.Img("Ring", box, SpriteFactory.Disc, Theme.Gold).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, y), Vector2.one * (d + 14));
                var ball = UIKit.Img("Bub", box, SpriteFactory.Disc, c);
                ball.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, y), Vector2.one * d);
                if (word != null)
                {
                    var t = Ui.Text(ball.transform, word, d * 0.3f, Color.white, Ui.Bold, TextAlignmentOptions.Center, false);
                    t.rectTransform.Stretch();
                }
            }
            switch (step)
            {
                case 0:
                {
                    // The first three themes, as they appear on the theme screen.
                    for (int k = 0; k < 3; k++)
                    {
                        var row = UIKit.Img("Theme", box, SpriteFactory.Rounded, Theme.Teal);
                        row.pixelsPerUnitMultiplier = 1.2f;
                        row.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 150 - k * 150), new Vector2(620, 118));
                        var f = UIKit.Img("Fill", row.transform, SpriteFactory.Rounded, Color.white);
                        f.pixelsPerUnitMultiplier = 1.3f;
                        f.rectTransform.Stretch(k == 0 ? 8 : 4, k == 0 ? 8 : 4, k == 0 ? 8 : 4, k == 0 ? 8 : 4);
                        UIKit.Img("Dot", row.transform, SpriteFactory.Disc, Theme.Teal).rectTransform.Place(new Vector2(0, 0.5f), new Vector2(70, 0), new Vector2(66, 66));
                        var n = Ui.Text(row.transform, Vocab.Themes[k].Name, 42, Theme.Body, Ui.Bold, TextAlignmentOptions.Left, false);
                        n.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(130, 0), new Vector2(300, 60), new Vector2(0, 0.5f));
                        var d = Ui.Text(row.transform, Vocab.Themes[k].Difficulty.ToString(), 30, Theme.Grey, Ui.Semi, TextAlignmentOptions.Right, false);
                        d.rectTransform.Place(new Vector2(1, 0.5f), new Vector2(-36, 0), new Vector2(200, 50), new Vector2(1, 0.5f));
                    }
                    break;
                }
                case 3:
                {
                    string[] top = { "blue", "blue", "red", "milk", "milk", "owl" };
                    Color[] topC = { b[0], b[0], b[1], b[2], b[2], b[3] };
                    for (int k = 0; k < 6; k++) Bub(-250 + k * 100, 190, 94, topC[k], top[k], k < 2);
                    string[] mid = { "blue", "cat", "red", "red", "milk" };
                    Color[] midC = { b[0], b[4], b[1], b[1], b[2] };
                    for (int k = 0; k < 5; k++) Bub(-200 + k * 100, 104, 94, midC[k], mid[k], k == 0);
                    Bub(0, -170, 94, Theme.Grey, "?", true);
                    var lbl = Ui.Text(box, "your bubble", 38, Theme.DarkTeal, Ui.Bold, TextAlignmentOptions.Left, false);
                    lbl.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(80, -170), new Vector2(300, 60), new Vector2(0, 0.5f));
                    break;
                }
                case 4:
                {
                    for (int k = 0; k < 6; k++)
                        UIKit.Img("AimDot", box, SpriteFactory.Disc, Color.white).rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-40 * (k + 1), -10 + 46 * (k + 1)), new Vector2(24, 24));
                    Bub(-280, 250, 80, b[0]);
                    Bub(0, -60, 90, Theme.Purple);
                    var track = UIKit.Img("Track", box, SpriteFactory.Rounded, Theme.Track);
                    track.pixelsPerUnitMultiplier = 3f;
                    track.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -200), new Vector2(640, 24));
                    var thumb = UIKit.Img("Thumb", box, SpriteFactory.Disc, Theme.Teal);
                    thumb.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-110, -200), new Vector2(90, 90));
                    var arrow = UIKit.Img("Arrow", thumb.transform, SpriteFactory.Arrow, Color.white);
                    arrow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56, 56));
                    arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, 40);
                    var drag = Ui.Text(box, "drag", 34, Theme.DarkTeal, Ui.Semi, TextAlignmentOptions.Center, false);
                    drag.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(-110, -130), new Vector2(200, 50));
                    break;
                }
                default:
                {
                    Bub(-60, 180, 108, b[0], "blue");
                    Bub(60, 180, 108, b[0], "blue");
                    Bub(0, 84, 108, b[0], "blue", true);
                    var plus = Ui.Text(box, "+3", 64, Theme.DarkTeal, Ui.Extra, TextAlignmentOptions.Left, false);
                    plus.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(150, 140), new Vector2(200, 90), new Vector2(0, 0.5f));
                    var shoot = UIKit.Img("Shoot", box, SpriteFactory.Disc, Color.white);
                    shoot.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(180, 180));
                    var face = UIKit.Img("Face", shoot.transform, SpriteFactory.Disc, Theme.ShootGreen);
                    face.rectTransform.Stretch(10, 10, 10, 10);
                    var t = Ui.Text(face.transform, "Shoot", 44, Color.white, Ui.Extra, TextAlignmentOptions.Center, false);
                    t.rectTransform.Stretch();
                    break;
                }
            }
        }
    }
}
