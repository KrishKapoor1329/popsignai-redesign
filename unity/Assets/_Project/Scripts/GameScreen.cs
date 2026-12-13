using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PopSign
{
    /// One level of the bubble shooter, built into the screen rect it sits on. Same rules as the Expo app
    /// (src/game/logic.ts + GameView.tsx):
    ///   redesign = true  -> aim slider, screen-fit grid, Skip button, interactive tutorial on the first level played
    ///   redesign = false -> the original rotate-arrow buttons and a fixed-size grid that overflows the edges
    public class GameScreen : MonoBehaviour
    {
        public const int SkipsPerLevel = 3;

        // Layout in canvas units (the canvas is 1080 wide), measured from the safe-area edges.
        const float TopInset = 24f, TopHud = 300f, BarGap = 36f, BarHeight = 14f;
        const float BarrelLength = 200f;

        LevelDef level;
        bool redesign;

        RectTransform root, field, barrel, coachHolder;
        BubbleGrid grid;
        AimControl aim;
        Image loadedBall, progressFill, board;
        TextMeshProUGUI movesLabel;
        RectTransform movesStars;
        Button skipButton;
        TextMeshProUGUI skipLabel;
        SignVideo video;
        readonly List<Image> dots = new();
        Vector2 lastFieldSize;

        int moves, nextWord, initialCount, popped, skipsLeft;
        int shots, misses, skips;
        float playTime;
        bool busy, over;
        GameObject modal;

        // Tutorial (redesign, first time): 0 Watch, 1 Find, 2 Aim, 3 Shoot, 4 Pop!, -1 off.
        int coach = -1;
        float coachAngleStart;

        public static float StarsFor(int movesLeft, int budget)
        {
            float left = budget > 0 ? movesLeft / (float)budget : 0;
            return left >= 0.35f ? 3 : left >= 0.15f ? 2 : 1;
        }

        public void Init(LevelDef l, bool useRedesign, bool tutorial)
        {
            level = l;
            redesign = useRedesign;
            root = (RectTransform)transform;
            coach = tutorial && redesign ? 0 : -1;
            Build();
            NewLevel();
        }

        // ------------------------------------------------------------------ lifecycle

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) Shoot();
            if (modal == null && !over && grid != null) playTime += Time.deltaTime;
            if (coach == 2 && Mathf.Abs(aim.Angle - coachAngleStart) > 6f) SetCoach(3);
        }

        void LateUpdate()
        {
            // Re-fit when the screen changes (rotation, safe area). This is the "screen-fit" hook.
            var size = field.rect.size;
            if (size != lastFieldSize && size.x > 0 && size.y > 0)
            {
                lastFieldSize = size;
                grid.Layout();
                loadedBall.rectTransform.sizeDelta = Vector2.one * grid.Radius * 2f * 0.98f;
                board.gameObject.SetActive(redesign && grid.GridWidth < size.x - 2f);
                board.rectTransform.sizeDelta = new Vector2(grid.GridWidth + 16f, size.y);
                RefreshPreview();
            }
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }

        // ------------------------------------------------------------------ build UI

        void Build()
        {
            float fieldTop = TopInset + TopHud + BarGap + BarHeight + 16f;
            float fieldBottom = redesign ? 560f : 440f;
            field = UIKit.Rect("Field", root);
            field.pivot = new Vector2(0.5f, 1f); // (0,0) is the top-centre; BubbleGrid relies on this
            field.Stretch(0, fieldBottom, 0, fieldTop);

            // A faint board behind the grid, shown when the grid is narrower than the screen (an iPad),
            // so the player can see the walls the ball bounces off.
            board = UIKit.Img("Board", field, SpriteFactory.Rounded, new Color(1, 1, 1, 0.5f));
            board.rectTransform.anchorMin = board.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            board.rectTransform.pivot = new Vector2(0.5f, 1f);
            board.gameObject.SetActive(false);

            BuildHud();
            BuildProgress();
            BuildControls();
            coachHolder = UIKit.Rect("Coach", root).Stretch();

            grid = new BubbleGrid(field, redesign ? GridFit.ScreenFit : GridFit.Legacy, level.Words, level.Colors);
            lastFieldSize = Vector2.zero;
        }

        void BuildHud()
        {
            var hud = UIKit.Rect("HUD", root)
                .Place(new Vector2(0.5f, 1f), new Vector2(0, -TopInset), new Vector2(1080, TopHud), new Vector2(0.5f, 1f));

            video = SignVideo.Build(hud, 0);
            ((RectTransform)video.transform).Place(new Vector2(0, 1), new Vector2(30, 0), new Vector2(640, TopHud), new Vector2(0, 1));

            (string label, Action act)[] buttons =
            {
                ("Pause", Pause),
                ("Review Signs", OpenReview),
                ("How To Play", () => { CloseModal(); App.I.Push("howto"); }),
            };
            for (int i = 0; i < buttons.Length; i++)
            {
                var b = UIKit.Pill(buttons[i].label, hud, buttons[i].label, Theme.Teal, Color.white, 42, buttons[i].act);
                b.GetComponentInChildren<TextMeshProUGUI>().font = Ui.Bold;
                ((RectTransform)b.transform).Place(new Vector2(1, 1), new Vector2(-30, -i * 108f), new Vector2(340, 84), new Vector2(1, 1));
            }
        }

        void BuildProgress()
        {
            var bar = UIKit.Img("ProgressTrack", root, SpriteFactory.Rounded, Color.white);
            bar.pixelsPerUnitMultiplier = 4f;
            var rt = bar.rectTransform;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-60, BarHeight);
            rt.anchoredPosition = new Vector2(0, -(TopInset + TopHud + BarGap));
            progressFill = UIKit.Img("Fill", bar.transform, SpriteFactory.Rounded, Theme.DarkTeal);
            progressFill.pixelsPerUnitMultiplier = 4f;
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0, 1);
            progressFill.rectTransform.offsetMin = progressFill.rectTransform.offsetMax = Vector2.zero;
        }

        void BuildControls()
        {
            var bottom = UIKit.Rect("Controls", root);
            bottom.anchorMin = new Vector2(0, 0);
            bottom.anchorMax = new Vector2(1, 0);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.sizeDelta = new Vector2(0, 560);
            bottom.anchoredPosition = Vector2.zero;

            float baseY = redesign ? 350f : 250f; // redesign: raised to leave room for the slider and its hint

            // The barrel rotates about the cannon's centre, and the loaded ball rides at its tip.
            var barrelImg = UIKit.Img("Barrel", bottom, SpriteFactory.Rounded, Theme.Purple);
            barrelImg.pixelsPerUnitMultiplier = 0.6f;
            barrel = barrelImg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, baseY), new Vector2(130, BarrelLength + 20), new Vector2(0.5f, 0f));

            loadedBall = UIKit.Img("LoadedBall", barrel, SpriteFactory.Disc, Theme.Grey);
            loadedBall.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, BarrelLength), new Vector2(100, 100));
            var ring = UIKit.Img("Ring", loadedBall.transform, SpriteFactory.Ring, Color.white);
            ring.rectTransform.Stretch(-8, -8, -8, -8);
            Ui.Text(loadedBall.transform, "?", 56, Color.white, Ui.Extra, TextAlignmentOptions.Center, false).rectTransform.Stretch();

            var body = UIKit.Img("CannonBase", bottom, SpriteFactory.Disc, Theme.Purple);
            body.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, baseY), new Vector2(290, 290));
            var shine = UIKit.Img("Shine", body.transform, SpriteFactory.Disc, new Color(1, 1, 1, 0.14f));
            shine.rectTransform.Place(new Vector2(0.7f, 0.7f), Vector2.zero, new Vector2(70, 70));

            var shoot = UIKit.Round("Shoot", bottom, Theme.ShootGreen, Shoot);
            ((RectTransform)shoot.transform).Place(new Vector2(0.5f, 0), new Vector2(0, baseY - 40), new Vector2(180, 180));
            var shootRing = UIKit.Img("Ring", shoot.transform, SpriteFactory.Ring, Color.white);
            shootRing.rectTransform.Stretch(-6, -6, -6, -6);
            var shootLabel = Ui.Text(shoot.transform, "Shoot", 46, Color.white, Ui.Extra, TextAlignmentOptions.Center, false);
            shootLabel.rectTransform.Stretch();

            movesLabel = Ui.Text(bottom, "", 48, Theme.DarkTeal, Ui.Extra, TextAlignmentOptions.Left, false);
            movesLabel.rectTransform.Place(new Vector2(0, 0), new Vector2(36, baseY + 60), new Vector2(380, 66), new Vector2(0, 0.5f));
            movesStars = UIKit.Rect("MovesStars", bottom).Place(new Vector2(0, 0), new Vector2(36, baseY + 2), new Vector2(200, 50), new Vector2(0, 0.5f));

            if (redesign)
            {
                var skip = Ui.Pill(bottom, "Skip (3)", Skip, PillStyle.Outline, 100, 40);
                ((RectTransform)skip.transform).Place(new Vector2(1, 0), new Vector2(-36, baseY + 30), new Vector2(240, 100), new Vector2(1, 0.5f));
                skipButton = skip;
                skipLabel = skip.GetComponentInChildren<TextMeshProUGUI>();

                var strip = UIKit.Rect("AimSlider", bottom)
                    .Place(new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(980, 130), new Vector2(0.5f, 0f));
                aim = AimControl.BuildSlider(strip);
            }
            else
            {
                var left = UIKit.Rect("RotateLeft", bottom).Place(new Vector2(0.5f, 0), new Vector2(-340, 120), new Vector2(170, 170));
                var right = UIKit.Rect("RotateRight", bottom).Place(new Vector2(0.5f, 0), new Vector2(340, 120), new Vector2(170, 170));
                aim = AimControl.BuildArrows(bottom, left, right);
            }
            aim.Changed += _ =>
            {
                barrel.localRotation = Quaternion.Euler(0, 0, -aim.Angle);
                RefreshPreview();
            };
        }

        // ------------------------------------------------------------------ game flow

        void NewLevel()
        {
            // Stop a shot or animation still running from the last try, and clear what it was moving.
            StopAllCoroutines();
            foreach (Transform t in field)
                if (t != board.transform && !dots.Exists(d => d.transform == t)) Destroy(t.gameObject);
            if (coach == -2) coach = 4;
            CloseModal();
            over = busy = false;
            popped = shots = misses = skips = 0;
            playTime = 0;
            skipsLeft = SkipsPerLevel;
            moves = level.Moves;
            aim.SetAngle(0);
            grid.Populate(level.Rows, level.Seed);
            initialCount = grid.Count;
            if (lastFieldSize != Vector2.zero) grid.Layout();
            loadedBall.gameObject.SetActive(true);
            PickNext();
            UpdateHud();
            RefreshPreview();
            if (coach >= 0) SetCoach(coach);
        }

        void PickNext()
        {
            var present = grid.WordsPresent().ToList();
            if (present.Count == 0) return;
            SetNext(present[UnityEngine.Random.Range(0, present.Count)]);
        }

        /// Only the video says which word is loaded. The ball stays grey until it lands, so the player has to read the sign.
        void SetNext(int word)
        {
            nextWord = word;
            video.Play(level.Words[word]);
        }

        bool CanSkip => redesign && skipsLeft > 0 && !busy && !over && modal == null && grid.WordsPresent().Count > 1;

        /// Skip is for a sign the player doesn't know, or one with no matching bubble: it swaps the loaded word.
        void Skip()
        {
            if (!CanSkip) return;
            var others = grid.WordsPresent().Where(w => w != nextWord).ToList();
            SetNext(others[UnityEngine.Random.Range(0, others.Count)]);
            skipsLeft--;
            skips++;
            UpdateHud();
        }

        void UpdateHud()
        {
            movesLabel.text = $"{moves} moves left";
            float p = initialCount > 0 ? Mathf.Clamp01(popped / (float)initialCount) : 0f;
            progressFill.rectTransform.anchorMax = new Vector2(p, 1);
            foreach (Transform child in movesStars) Destroy(child.gameObject);
            int s = (int)StarsFor(moves, level.Moves);
            for (int i = 0; i < 3; i++)
                UIKit.Img("Star", movesStars, SpriteFactory.Star, i < s ? Theme.Gold : Ui.Hex("C9D3D0"))
                    .rectTransform.Place(new Vector2(0, 0.5f), new Vector2(i * 50, 0), new Vector2(44, 44), new Vector2(0, 0.5f));
            if (skipButton != null)
            {
                skipLabel.text = $"Skip ({skipsLeft})";
                skipButton.SetEnabled(CanSkip);
            }
        }

        Vector2 Muzzle() => field.InverseTransformPoint(loadedBall.rectTransform.position);

        void Shoot()
        {
            if (busy || over || modal != null || grid == null || grid.Radius <= 0) return;
            if (App.I.CurrentRoute == "howto") return; // How To Play is open on top of the game
            StartCoroutine(Fire());
        }

        IEnumerator Fire()
        {
            busy = true;
            shots++;
            // Shooting always works, even mid-tutorial: it skips ahead to "Pop!", or closes the tutorial if that card is already up.
            if (coach == 4) FinishTutorial();
            else if (coach >= 0) SetCoach(-2);
            UpdateHud();
            RefreshPreview(); // hides the dots during flight

            var path = grid.TracePath(Muzzle(), aim.Direction);
            // Decided now, not on landing, so a resize during the flight can't change where the ball ends up.
            var (row, col) = grid.NearestFreeCell(path[path.Count - 1]);
            int word = nextWord;
            var ball = grid.CreateView(word);
            ball.Img.color = Theme.Grey;
            ball.Label.text = "?";
            ball.Label.color = Color.white;
            grid.SizeView(ball);
            ball.Rt.anchoredPosition = path[0];
            loadedBall.gameObject.SetActive(false);

            float speed = 2800f * grid.Radius / 54f;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 a = path[i - 1], b = path[i];
                float dur = Vector2.Distance(a, b) / speed, t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    ball.Rt.anchoredPosition = Vector2.Lerp(a, b, Mathf.Clamp01(t / dur));
                    yield return null;
                }
            }
            Destroy(ball.Rt.gameObject);

            var placed = grid.Place(row, col, word);
            moves--;

            var cluster = grid.Cluster(placed);
            bool placedSurvives = cluster.Count < 3;
            float endWait = 0.3f; // lets the pop and drop animations finish before a win or lose card
            if (!placedSurvives)
            {
                var centre = placed.Rt.anchoredPosition;
                foreach (var b in cluster) grid.Remove(b);
                var floating = grid.Floating();
                foreach (var b in floating) grid.Remove(b);
                int total = cluster.Count + floating.Count;
                popped += total;
                // However big the group, the whole pop takes about the same short time.
                float stagger = Mathf.Min(0.04f, 0.16f / cluster.Count);
                for (int i = 0; i < cluster.Count; i++) StartCoroutine(PopAnim(cluster[i], i * stagger));
                foreach (var b in floating) StartCoroutine(DropAnim(b));
                StartCoroutine(ScoreText(centre, total >= 8 ? $"Amazing! +{total}" : total >= 5 ? $"Great! +{total}" : $"+{total}"));
                endWait = floating.Count > 0 ? 0.65f : 0.42f;
            }
            else
            {
                misses++;
                // A pair looks like it should pop, so say what is missing.
                if (cluster.Count == 2) StartCoroutine(ScoreText(placed.Rt.anchoredPosition, "1 more to pop!"));
            }
            UpdateHud();
            // The board is already up to date, so the next shot is ready almost at once while the animations play.
            bool ended = grid.Count == 0 || moves <= 0 || (placedSurvives && placed.Row >= BubbleGrid.MaxRows);
            yield return new WaitForSeconds(ended ? endWait : 0.06f);

            if (grid.Count == 0) Win();
            else if (placedSurvives && placed.Row >= BubbleGrid.MaxRows) Lose("Too close!", "The bubbles reached the cannon.");
            else if (moves <= 0) Lose("Out of moves", "Practice the words and try again.");
            else
            {
                PickNext();
                loadedBall.gameObject.SetActive(true);
            }
            busy = false;
            if (coach == -2)
            {
                if (over) FinishTutorial();
                else SetCoach(4);
            }
            UpdateHud();
            RefreshPreview();
        }

        IEnumerator PopAnim(Bubble b, float delay)
        {
            yield return new WaitForSeconds(delay);
            var burst = UIKit.Img("Burst", field, SpriteFactory.Ring, Color.white);
            burst.rectTransform.anchorMin = burst.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            burst.rectTransform.anchoredPosition = b.Rt.anchoredPosition;
            float d = grid.Radius * 2f;
            const float dur = 0.22f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = t / dur;
                b.Rt.localScale = Vector3.one * (1f + 0.25f * k) * (1f - k * k);
                burst.rectTransform.sizeDelta = Vector2.one * d * (1f + 1.1f * k);
                burst.color = new Color(1, 1, 1, 1f - k);
                yield return null;
            }
            Destroy(b.Rt.gameObject);
            Destroy(burst.gameObject);
        }

        IEnumerator DropAnim(Bubble b)
        {
            float vy = 200f, vx = UnityEngine.Random.Range(-120f, 120f);
            const float dur = 0.6f;
            var c = b.Img.color;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                vy -= 4200f * Time.deltaTime;
                b.Rt.anchoredPosition += new Vector2(vx, vy) * Time.deltaTime;
                float a = 1f - t / dur;
                b.Img.color = new Color(c.r, c.g, c.b, a);
                b.Label.alpha = a;
                yield return null;
            }
            Destroy(b.Rt.gameObject);
        }

        /// "+3" / "Great! +6" / "Amazing! +9", rising and fading over the popped group.
        IEnumerator ScoreText(Vector2 at, string text)
        {
            var t = Ui.Text(field, text, Mathf.Max(48, grid.Radius * 0.9f), Theme.DarkTeal, Ui.Extra, TextAlignmentOptions.Center, false);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            t.rectTransform.sizeDelta = new Vector2(600, 120);
            t.outlineWidth = 0.22f;
            t.outlineColor = Color.white;
            const float dur = 0.9f;
            for (float k = 0; k < dur; k += Time.deltaTime)
            {
                t.rectTransform.anchoredPosition = at + new Vector2(0, k * 160);
                t.alpha = 1f - k / dur;
                yield return null;
            }
            Destroy(t.gameObject);
        }

        // ------------------------------------------------------------------ results

        void Win()
        {
            over = true;
            int stars = (int)StarsFor(moves, level.Moves);
            Store.SetStars(level.Id, Mathf.Max(Store.Stars(level.Id), stars));
            var next = Vocab.NextLevel(level);
            var card = Modal("LEVEL CLEARED!");
            var s = Ui.Stars(card, stars, 120, 20);
            s.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            Ui.Body(card, $"{shots} shots · {misses} missed · {skips} skipped · {Mathf.RoundToInt(playTime)}s", TextAlignmentOptions.Center);
            if (next != null) Ui.Pill(card, "Next Level", () => App.I.Replace("level:" + next.Id));
            Ui.Pill(card, "Level select", () => App.I.DismissTo("theme:" + level.Theme.Id), next != null ? PillStyle.Outline : PillStyle.Solid);
        }

        void Lose(string title, string body)
        {
            over = true;
            var card = Modal(title);
            Ui.Body(card, body, TextAlignmentOptions.Center);
            Ui.Pill(card, "Try again", () => { CloseModal(); NewLevel(); });
            Ui.Pill(card, "Practice the words", () => App.I.Replace("practice:" + level.Id), PillStyle.Outline);
            Ui.Link(card, "Level select", () => App.I.DismissTo("theme:" + level.Theme.Id));
        }

        void Pause()
        {
            if (modal != null || over) return;
            Time.timeScale = 0f;
            var card = Modal("Paused");
            Ui.Pill(card, "Resume", CloseModal);
            Ui.Pill(card, "Restart", () => { CloseModal(); NewLevel(); }, PillStyle.Outline);
            Ui.Pill(card, "How to play", () => { CloseModal(); App.I.Push("howto"); }, PillStyle.Outline);
            Ui.Link(card, "Quit level", () => { App.I.Back(); });
        }

        // ------------------------------------------------------------------ review card (Prototype 2)

        int reviewIndex;

        void OpenReview()
        {
            if (modal != null || over) return;
            Time.timeScale = 0f;
            reviewIndex = 0;
            BuildReview();
        }

        void BuildReview()
        {
            CloseModal(keepTimeScale: true);
            int n = level.Words.Length;
            string word = level.Words[reviewIndex];
            var card = Ui.Dialog(root, out modal, 900);
            var head = Ui.Row(card, 10, TextAnchor.UpperLeft);
            var titles = Ui.Column(head, 0);
            titles.Size(flexW: 1);
            Ui.Text(titles, $"Example {reviewIndex + 1} of {n}", 34, Theme.Body, Ui.Semi, TextAlignmentOptions.Left, false);
            Ui.CardTitle(titles, "Review");
            Ui.Link(head, "Skip review", CloseModal, 34);
            Ui.Text(card, word, 84, Theme.Body, Ui.Semi, TextAlignmentOptions.Center, false);
            SignVideo.Build(card, 470).Play(word);
            var nav = Ui.Row(card, 10);
            Ui.Arrow(nav, -1, () => { reviewIndex--; BuildReview(); }, plain: true).SetEnabled(reviewIndex > 0);
            Ui.Spacer(nav, 0, 1);
            Ui.Dots(nav, n, reviewIndex, 44);
            Ui.Spacer(nav, 0, 1);
            Ui.Arrow(nav, 1, () => { reviewIndex++; BuildReview(); }, plain: true).SetEnabled(reviewIndex < n - 1);
            Ui.Pill(card, "Continue", CloseModal);
        }

        // ------------------------------------------------------------------ tutorial

        static readonly (string title, string body, bool low, bool next)[] Tutorial =
        {
            ("Watch the sign", "The video signs one of the words on the board. Copy it with your hands.", false, true),
            ("Find the match", "Which word was it? Aim for the bubbles with that word. Not sure? Tap Review Signs.", false, true),
            ("Aim", "Drag the slider. The white dots show exactly where your bubble will go, bounces included.", true, false),
            ("Shoot", "Tap Shoot.", true, false),
            ("Pop!", "3 or more matching bubbles pop, and anything left hanging falls. Don't know a sign? Tap Skip.", false, true),
        };

        void SetCoach(int step)
        {
            coach = step;
            foreach (Transform child in coachHolder) Destroy(child.gameObject);
            if (step < 0) return;
            if (step == 2) coachAngleStart = aim.Angle;
            var (title, body, low, next) = Tutorial[step];

            var holder = UIKit.Rect("CoachHolder", coachHolder);
            // Watch / Find / Pop! sit just under the HUD; Aim and Shoot sit just above the controls they point at.
            if (low) holder.Place(new Vector2(0.5f, 0f), new Vector2(0, 600), new Vector2(980, 0), new Vector2(0.5f, 0f));
            else holder.Place(new Vector2(0.5f, 1f), new Vector2(0, -(TopInset + TopHud + 90)), new Vector2(980, 0), new Vector2(0.5f, 1f));
            var v = holder.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
            holder.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var card = Ui.Card(holder, 18, 40, Theme.Gold);
            var head = Ui.Row(card, 10);
            var eyebrow = Ui.Text(head, $"TUTORIAL · STEP {step + 1} OF {Tutorial.Length}", 29, Theme.DarkTeal, Ui.Bold, TextAlignmentOptions.Left, false);
            eyebrow.characterSpacing = 3;
            Ui.Spacer(head, 0, 1);
            Ui.Link(head, "Skip tutorial", FinishTutorial, 31);
            Ui.Text(card, title, 54, Theme.Navy, Ui.Extra, TextAlignmentOptions.Left, false);
            Ui.Text(card, body, 37, Theme.Body, Ui.Semi);
            if (next)
            {
                var row = Ui.Row(card, 0, TextAnchor.MiddleRight);
                Ui.Spacer(row, 0, 1);
                var b = Ui.Pill(row, step == Tutorial.Length - 1 ? "Got it" : "Next", () =>
                {
                    if (step == Tutorial.Length - 1) FinishTutorial();
                    else SetCoach(step + 1);
                }, PillStyle.Solid, 100, 38);
                b.Size(260);
            }
            else Ui.Text(card, step == 2 ? "Try the slider below." : "Tap the green button below.", 33, Theme.Teal, Ui.Bold);
        }

        void FinishTutorial()
        {
            SetCoach(-1);
            Store.TutorialDone = true;
        }

        // ------------------------------------------------------------------ aim preview

        /// Dotted trajectory from the muzzle to where the ball will stop, bouncing off the walls.
        /// It uses the same TracePath as the real shot, so the dots never lie.
        void RefreshPreview()
        {
            if (grid == null || grid.Radius <= 0f) return;
            int used = 0;
            if (!busy && !over)
            {
                var path = grid.TracePath(Muzzle(), aim.Direction);
                float spacing = grid.Radius * 1.1f;
                float dotSize = Mathf.Max(14f, grid.Radius * 0.32f);
                float total = Length(path) - grid.Radius * 0.6f;
                for (float d = spacing * 0.9f; d < total; d += spacing)
                {
                    var dot = GetDot(used++);
                    dot.rectTransform.sizeDelta = Vector2.one * dotSize;
                    dot.rectTransform.anchoredPosition = PointAt(path, d);
                }
            }
            for (int i = used; i < dots.Count; i++) dots[i].gameObject.SetActive(false);
        }

        Image GetDot(int i)
        {
            while (dots.Count <= i)
            {
                var d = UIKit.Img("AimDot", field, SpriteFactory.Disc, new Color(1, 1, 1, 0.95f));
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                dots.Add(d);
            }
            dots[i].gameObject.SetActive(true);
            return dots[i];
        }

        static float Length(List<Vector2> p)
        {
            float l = 0;
            for (int i = 1; i < p.Count; i++) l += Vector2.Distance(p[i - 1], p[i]);
            return l;
        }

        static Vector2 PointAt(List<Vector2> p, float d)
        {
            for (int i = 1; i < p.Count; i++)
            {
                float seg = Vector2.Distance(p[i - 1], p[i]);
                if (d <= seg) return Vector2.Lerp(p[i - 1], p[i], seg > 0 ? d / seg : 0);
                d -= seg;
            }
            return p[p.Count - 1];
        }

        // ------------------------------------------------------------------ modals

        RectTransform Modal(string title)
        {
            CloseModal(keepTimeScale: true);
            var card = Ui.Dialog(root, out modal);
            Ui.Text(card, title, 76, Theme.Teal, Ui.Extra, TextAlignmentOptions.Center, false);
            return card;
        }

        void CloseModal() => CloseModal(false);

        void CloseModal(bool keepTimeScale)
        {
            if (modal != null) Destroy(modal);
            modal = null;
            if (!keepTimeScale) Time.timeScale = 1f;
            if (skipButton != null) UpdateHud();
        }

        // ------------------------------------------------------------------ scripted capture (see App)

        public IEnumerator Scripted(int shotCount, float finalAim, bool openReview)
        {
            float[] angles = { -32f, 24f, -12f, 40f, 6f, -48f };
            if (shotCount > 0 && coach >= 0) FinishTutorial();
            for (int i = 0; i < shotCount; i++)
            {
                aim.SetAngle(angles[i % angles.Length]);
                yield return null;
                Shoot();
                while (busy) yield return null;
                if (over) break;
            }
            aim.SetAngle(finalAim);
            if (openReview) OpenReview();
            yield return null;
        }
    }
}
