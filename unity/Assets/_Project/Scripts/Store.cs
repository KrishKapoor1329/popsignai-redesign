using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace PopSign
{
    [Serializable]
    public class StarEntry
    {
        public string id;
        public int stars;
    }

    /// App state saved on the device as one JSON file (localStorage in the browser): stars and the intro/tutorial flags.
    public static class Store
    {
        [Serializable]
        class Saved
        {
            public List<StarEntry> stars = new();
            public bool onboarded, tutorialDone;
        }

        static Saved d = new();
        static string path;

        /// Loads saved data. 'overridePath' is used by scripted screenshot runs so they never touch real data.
        public static void Load(string overridePath = null)
        {
            path = overridePath ?? Path.Combine(Application.persistentDataPath, "popsignai.json");
            try
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                var json = Web.Load();
                if (!string.IsNullOrEmpty(json)) d = JsonUtility.FromJson<Saved>(json) ?? new Saved();
#else
                if (File.Exists(path)) d = JsonUtility.FromJson<Saved>(File.ReadAllText(path)) ?? new Saved();
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PopSign] Could not read saved data: " + e.Message);
                d = new Saved();
            }
        }

        static void Save()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!Web.Save(JsonUtility.ToJson(d))) Debug.LogWarning("[PopSign] Could not save: browser storage is blocked");
#else
            try { File.WriteAllText(path, JsonUtility.ToJson(d)); }
            catch (Exception e) { Debug.LogWarning("[PopSign] Could not save: " + e.Message); }
#endif
        }

        public static bool Onboarded
        {
            get => d.onboarded;
            set { d.onboarded = value; Save(); }
        }
        public static bool TutorialDone
        {
            get => d.tutorialDone;
            set { d.tutorialDone = value; Save(); }
        }
        public static int PlayedCount => d.stars.Count(s => s.stars > 0);

        public static int Stars(string levelId) => d.stars.Find(s => s.id == levelId)?.stars ?? 0;

        public static void SetStars(string levelId, int stars)
        {
            var e = d.stars.Find(s => s.id == levelId);
            if (e == null) d.stars.Add(new StarEntry { id = levelId, stars = stars });
            else e.stars = stars;
            Save();
        }

        /// Every word level of a theme is open; the mixed review level needs the level before it.
        public static bool IsUnlocked(LevelDef level)
        {
            if (!level.IsReview) return true;
            var prev = Vocab.Levels.Find(l => l.Theme == level.Theme && l.Number == level.Number - 1);
            return prev != null && Stars(prev.Id) > 0;
        }

        public static void ResetProgress() { d.stars.Clear(); d.onboarded = false; d.tutorialDone = false; Save(); }
    }
}
