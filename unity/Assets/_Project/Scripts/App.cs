using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PopSign
{
    /// The whole app. The scene only needs this component: it builds the camera, canvas and background, and shows
    /// one screen at a time from a small navigation stack (the same routes as the Expo app's Expo Router screens).
    ///
    /// Routes: home, themes, theme:ID, level:ID, practice:ID[:START], play:ID, howto.
    /// "howto" opens on top of the current screen without closing it, so a level in progress keeps its state.
    public class App : MonoBehaviour
    {
        public static App I { get; private set; }

        class Entry
        {
            public string Route;
            public GameObject Go;
        }

        readonly List<Entry> stack = new();
        Camera cam;
        Canvas canvas;
        RectTransform host;

        /// The safe-area rect every screen is built into.
        public RectTransform Host => host;

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            ParseArgs();
            Store.Load(storePath);
            if (seedStars) SeedForScreenshots();
        }

        void Start()
        {
            EnsureCameraAndEventSystem();
            BuildCanvas();
            Push(startRoute ?? "home");
            if (capturePath != null) StartCoroutine(Capture());
        }

        void Update()
        {
            // Android back button / Escape goes back one screen.
            if (Input.GetKeyDown(KeyCode.Escape) && stack.Count > 1) Back();
        }

        // ------------------------------------------------------------------ navigation

        public string CurrentRoute => stack.Count > 0 ? stack[^1].Route : null;

        static bool IsOverlay(string route) => route == "howto";

        public void Push(string route)
        {
            if (!IsOverlay(route))
                foreach (var e in stack)
                    if (e.Go != null) { Destroy(e.Go); e.Go = null; }
            stack.Add(new Entry { Route = route });
            Show();
        }

        public void Replace(string route)
        {
            if (stack.Count > 0)
            {
                var top = stack[^1];
                if (top.Go != null) Destroy(top.Go);
                stack.RemoveAt(stack.Count - 1);
            }
            Push(route);
        }

        public void Back()
        {
            if (stack.Count <= 1) return;
            var top = stack[^1];
            if (top.Go != null) Destroy(top.Go);
            stack.RemoveAt(stack.Count - 1);
            Show();
        }

        /// Pops back to the nearest screen whose route starts with 'prefix' (or pushes it if it isn't in the stack).
        public void DismissTo(string route)
        {
            int i = stack.FindLastIndex(e => e.Route == route);
            if (i < 0)
            {
                foreach (var e in stack) if (e.Go != null) Destroy(e.Go);
                stack.Clear();
                if (route != "home") stack.Add(new Entry { Route = "home" });
                Push(route);
                return;
            }
            for (int k = stack.Count - 1; k > i; k--)
            {
                if (stack[k].Go != null) Destroy(stack[k].Go);
                stack.RemoveAt(k);
            }
            Show();
        }

        /// Builds the top screen (and the one under it, if the top is an overlay).
        void Show()
        {
            Time.timeScale = 1f;
            int top = stack.Count - 1;
            int firstVisible = IsOverlay(stack[top].Route) && top > 0 ? top - 1 : top;
            for (int i = firstVisible; i <= top; i++)
                if (stack[i].Go == null) stack[i].Go = Build(stack[i].Route);
        }

        GameObject Build(string route)
        {
            var rt = UIKit.Rect("Screen_" + route.Replace(':', '_'), host).Stretch();
            var parts = route.Split(':');
            switch (parts[0])
            {
                case "themes": Screens.Themes(rt); break;
                case "theme": Screens.ThemeMap(rt, Vocab.GetTheme(parts[1])); break;
                case "level": Screens.LevelIntro(rt, Vocab.GetLevel(parts[1])); break;
                case "practice":
                    rt.gameObject.AddComponent<PracticeScreen>().Init(Vocab.GetLevel(parts[1]), parts.Length > 2 ? int.Parse(parts[2]) : 0);
                    break;
                case "play":
                {
                    var level = Vocab.GetLevel(parts[1]);
                    bool tutorial = !Store.TutorialDone;
                    rt.gameObject.AddComponent<GameScreen>().Init(level, true, tutorial);
                    break;
                }
                case "howto": rt.gameObject.AddComponent<HowToScreen>(); break;
                default:
                    if (Store.Onboarded) Screens.Home(rt);
                    else rt.gameObject.AddComponent<OnboardingScreen>();
                    break;
            }
            return rt.gameObject;
        }

        /// Rebuilds the current screen in place (after a setting changes).
        public void Refresh()
        {
            var top = stack[^1];
            if (top.Go != null) Destroy(top.Go);
            top.Go = null;
            Show();
        }

        // ------------------------------------------------------------------ scene setup

        void EnsureCameraAndEventSystem()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
                go.transform.position = new Vector3(0, 0, -10);
                cam = go.GetComponent<Camera>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Bg;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            // Otherwise Space (shoot) also presses whichever button was clicked last, such as Skip or Pause.
            FindAnyObjectByType<EventSystem>().sendNavigationEvents = false;
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            // Expand: the canvas is at least 1080x1920, so tall phones get extra height and iPads extra width.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = (RectTransform)go.transform;

            BuildBackground(root);
            host = UIKit.Rect("SafeArea", root).Stretch();
            host.gameObject.AddComponent<SafeArea>();
        }

        /// Clouds and rolling hills, as on the slides and in the original app.
        static void BuildBackground(RectTransform root)
        {
            Cloud(root, new Vector2(0, 1), new Vector2(40, -260), 1.0f);
            Cloud(root, new Vector2(1, 1), new Vector2(-150, -90), 1.2f);
            var back = UIKit.Img("HillBack", root, SpriteFactory.Disc, Theme.HillDark);
            back.rectTransform.Place(new Vector2(1, 0), new Vector2(-300, -90), new Vector2(1300, 420));
            var front = UIKit.Img("Hill", root, SpriteFactory.Disc, Theme.Hill);
            front.rectTransform.Place(new Vector2(0, 0), new Vector2(260, -150), new Vector2(1500, 480));
        }

        static void Cloud(RectTransform root, Vector2 anchor, Vector2 pos, float s)
        {
            var c = UIKit.Rect("Cloud", root).Place(anchor, pos, new Vector2(260, 120) * s);
            (Vector2 p, float d)[] puffs = { (new Vector2(-70, -14), 110), (new Vector2(0, 10), 150), (new Vector2(72, -12), 110) };
            foreach (var (p, d) in puffs)
                UIKit.Img("Puff", c, SpriteFactory.Disc, Color.white).rectTransform.Place(new Vector2(0.5f, 0.5f), p * s, Vector2.one * d * s);
            var baseRect = UIKit.Img("Base", c, SpriteFactory.Rounded, Color.white);
            baseRect.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -30) * s, new Vector2(250, 70) * s);
        }

        // ------------------------------------------------------------------ scripted screenshots
        // For checking screens from a standalone build without touching the phone, for example:
        //   PopSignAI.app/Contents/MacOS/PopSignAI -popsign-store /tmp/s.json -popsign-seed -popsign-route themes -popsign-capture out.png
        // In a play route, -popsign-shots N fires N scripted shots first and -popsign-review opens the review card.

        string startRoute, capturePath, storePath;
        bool seedStars, captureReview;
        int captureShots;
        float captureAim;

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                string next = i + 1 < args.Length ? args[i + 1] : null;
                switch (args[i])
                {
                    case "-popsign-route": startRoute = next; break;
                    case "-popsign-capture": capturePath = next; break;
                    case "-popsign-store": storePath = next; break;
                    case "-popsign-seed": seedStars = true; break;
                    case "-popsign-review": captureReview = true; break;
                    case "-popsign-shots": int.TryParse(next, out captureShots); break;
                    case "-popsign-aim": float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out captureAim); break;
                }
            }
            if (capturePath != null) Application.runInBackground = true; // an unfocused player would otherwise pause
        }

        void SeedForScreenshots()
        {
            Store.Onboarded = true;
            Store.TutorialDone = true;
            Store.SetStars("colors-1", 3);
            Store.SetStars("colors-2", 2);
            Store.SetStars("colors-3", 2);
        }

        IEnumerator Capture()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            var game = FindAnyObjectByType<GameScreen>();
            if (game != null) yield return game.Scripted(captureShots, captureAim, captureReview);
            yield return new WaitForSecondsRealtime(1.6f); // realtime: the review card sets timeScale 0. Lets the sign video show its first frames
            ScreenCapture.CaptureScreenshot(capturePath);
            yield return new WaitForSecondsRealtime(0.6f);
            Application.Quit();
        }
    }
}
