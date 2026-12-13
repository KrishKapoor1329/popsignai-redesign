using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PopSign.EditorTools
{
    /// One-click project setup. These are also callable from the command line with -executeMethod.
    public static class PopSignSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/PopSignAI.unity";

        [MenuItem("PopSign/1. Import TMP Essentials")]
        public static void ImportTmpEssentials()
        {
            if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            {
                Debug.Log("[PopSign] TMP Essentials already imported.");
                return;
            }
            var ugui = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            var pkg = Path.Combine(ugui.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            UnityEditor.AssetPackage.Package.Import(pkg, false);
            Debug.Log("[PopSign] Imported " + pkg);
        }

        [MenuItem("PopSign/2. Create App Scene")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0, 0, -10);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Bg;

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            new GameObject("PopSignAI", typeof(App));

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[PopSign] Created " + ScenePath);
        }

        /// Checks that the Unity grid builds the same starting boards as the Expo app, so the bot-tuned move
        /// budgets carry over. Reference values come from running the Expo code (src/game/logic.ts).
        [MenuItem("PopSign/3. Self-check")]
        public static void SelfCheck()
        {
            bool ok = true;
            var rng = new Mulberry32(531564);
            string first = $"{rng.Next():F12} {rng.Next():F12} {rng.Next():F12}";
            ok &= Expect("mulberry32(531564)", first, "0.308463572292 0.721523192711 0.278444855707");

            var go = new GameObject("SelfCheckField", typeof(RectTransform));
            var field = (RectTransform)go.transform;
            field.sizeDelta = new Vector2(1080, 1200);
            // Boards from the Expo game logic for fixed (words, rows, seed), so the Unity generator stays bit-identical
            // to the one the tuner ran on (these were Expo's colors-1 and food-6 before the vocab change).
            foreach (var (n, rows, seed, expected) in new[]
                     {
                         (3, 3, 531564, "00000002220000000221011000000"),
                         (5, 8, 494542, "1134422222111442222100000000000000101011300333301334333331113313333122221100"),
                     })
            {
                var words = new string[n];
                var colors = new Color[n];
                for (int i = 0; i < n; i++) { words[i] = "w" + i; colors[i] = Color.white; }
                var grid = new BubbleGrid(field, GridFit.ScreenFit, words, colors);
                grid.Populate(rows, seed);
                var got = string.Concat(System.Linq.Enumerable.Select(grid.All, b => b.Word.ToString()));
                ok &= Expect($"board {n} words {rows} rows seed {seed}", got, expected);
            }
            Object.DestroyImmediate(go);

            ok &= Expect("levels", Vocab.Levels.Count.ToString(), "34");
            ok &= Expect("chunks 13", string.Join(",", Vocab.Chunks(13)), "5,4,4");
            foreach (var l in Vocab.Levels)
            {
                if (l.Words.Length > 5 || l.Words.Length < 4) ok &= Expect(l.Id + " word count", l.Words.Length.ToString(), "4-5");
                if (new HashSet<string>(l.Words).Count != l.Words.Length) ok &= Expect(l.Id + " distinct words", "duplicate", "distinct");
            }
            foreach (var l in Vocab.Levels)
            foreach (var w in l.Words)
                if (!File.Exists(Path.Combine("Assets/StreamingAssets/signs", w + ".mp4"))) ok &= Expect("clip " + w, "missing", "present");
            ok &= Expect("stars 35% left", GameScreen.StarsFor(7, 20).ToString(), "3");
            ok &= Expect("stars 15% left", GameScreen.StarsFor(3, 20).ToString(), "2");
            ok &= Expect("stars 0 left", GameScreen.StarsFor(0, 20).ToString(), "1");

            Debug.Log(ok ? "[PopSign] SELFCHECK OK" : "[PopSign] SELFCHECK FAILED");
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Expect(string what, string got, string want)
        {
            if (got == want) { Debug.Log($"[PopSign] ok   {what}"); return true; }
            Debug.LogError($"[PopSign] FAIL {what}: got {got}, want {want}");
            return false;
        }

        /// Builds the browser version into Builds/Web. Upload that folder to any static web host.
        public static void BuildWeb()
        {
            PlayerSettings.WebGL.template = "PROJECT:PopSign";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.nameFilesAsHashes = true; // new names per version, so a browser never mixes cached old files with new ones
            PlayerSettings.WebGL.decompressionFallback = true; // works on hosts that don't send gzip headers
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = "Builds/Web", target = BuildTarget.WebGL, options = BuildOptions.None
            });
            Debug.Log("[PopSign] Build result: " + report.summary.result);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// Builds a macOS player used to capture screenshots of each screen from the command line.
        public static void BuildMacCapturePlayer()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Mac/PopSignAI.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            Debug.Log("[PopSign] Build result: " + report.summary.result);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
