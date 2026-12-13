using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PopSign
{
    /// ASL sign video. Plays a real recorded sign from the PopSign game's own video set (MIT, StreamingAssets/signs/SOURCES.txt),
    /// looped and muted, inside the teal-framed dark panel from the prototypes. Speed sets the playback rate.
    public class SignVideo : MonoBehaviour
    {
        VideoPlayer player;
        RenderTexture texture;
        RawImage raw;
        TextMeshProUGUI missing, wordTag;
        string word;
        float speed = 1f;

        /// Builds the frame. 'height' is the preferred layout height; inside a non-layout parent, size it yourself.
        public static SignVideo Build(Transform parent, float height, bool showWord = false)
        {
            var frame = UIKit.Img("SignVideo", parent, SpriteFactory.Rounded, Theme.Teal);
            frame.pixelsPerUnitMultiplier = 2.2f;
            frame.Size(height: height);
            var panel = UIKit.Img("Panel", frame.transform, SpriteFactory.Rounded, Theme.VideoBg);
            panel.pixelsPerUnitMultiplier = 3f;
            panel.rectTransform.Stretch(13, 13, 13, 13);
            panel.gameObject.AddComponent<RectMask2D>();

            var v = frame.gameObject.AddComponent<SignVideo>();
            // The clips are the PopSign game's own 16:9 studio recordings; fit them inside the panel (letterboxed if the panel is taller).
            v.raw = UIKit.Rect("Video", panel.transform).gameObject.AddComponent<RawImage>();
            v.raw.raycastTarget = false;
            var fit = v.raw.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = 16f / 9f;

            v.missing = Ui.Text(panel.transform, "", 32, new Color(1, 1, 1, 0.75f), Ui.Semi, TextAlignmentOptions.Center);
            v.missing.rectTransform.Stretch(20, 20, 20, 20);

            if (showWord)
            {
                var tagBg = UIKit.Img("WordTag", panel.transform, SpriteFactory.Rounded, new Color(0, 0, 0, 0.38f));
                tagBg.pixelsPerUnitMultiplier = 1.2f;
                tagBg.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(300, 64), new Vector2(0.5f, 0));
                v.wordTag = Ui.Text(tagBg.transform, "", 36, Color.white, Ui.Bold, TextAlignmentOptions.Center, false);
                v.wordTag.rectTransform.Stretch();
            }

            v.texture = new RenderTexture(640, 360, 0) { name = "SignVideoRT" };
            v.raw.texture = v.texture;
            v.raw.color = new Color(1, 1, 1, 0); // hidden until the first frame arrives

            v.player = frame.gameObject.AddComponent<VideoPlayer>();
            v.player.playOnAwake = false;
            v.player.isLooping = true;
            v.player.skipOnDrop = true;
            v.player.audioOutputMode = VideoAudioOutputMode.None;
            v.player.renderMode = VideoRenderMode.RenderTexture;
            v.player.targetTexture = v.texture;
            v.player.source = VideoSource.Url;
            v.player.prepareCompleted += p => { v.raw.color = Color.white; p.Play(); };
            return v;
        }

        public static string ClipPath(string word) => Path.Combine(Application.streamingAssetsPath, "signs", word + ".mp4");

        public void Play(string newWord, float newSpeed = 1f)
        {
            speed = newSpeed;
            if (wordTag != null) wordTag.text = newWord;
            player.playbackSpeed = speed;
            if (newWord == word) return;
            word = newWord;
            player.Stop();
            raw.color = new Color(1, 1, 1, 0);
            var path = ClipPath(word);
            // In a browser the clips are URLs on the web server, so there is no file to check.
            if (Application.platform != RuntimePlatform.WebGLPlayer && !File.Exists(path))
            {
                missing.text = $"No video for \"{word}\"";
                return;
            }
            missing.text = "";
            player.url = path;
            player.Prepare();
        }

        public void SetSpeed(float s)
        {
            speed = s;
            if (player != null) player.playbackSpeed = s;
        }

        void OnDestroy()
        {
            if (texture != null) texture.Release();
        }
    }
}
