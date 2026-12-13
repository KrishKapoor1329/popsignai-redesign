using System.Collections.Generic;
using UnityEngine;

namespace PopSign
{
    /// Themed vocabulary and level plan. Categories follow Keaton's "PopSignAI Vocabulary Categories" doc,
    /// limited to words that have a clip in the PopSign game's own video set (StreamingAssets/signs).
    /// Each theme is split into levels of 4-5 new words, then ends with a mixed review level.
    /// Four of the eleven themes are action words (verbs), to offset the usual noun bias in vocabulary apps.
    public enum Difficulty { Starter, Easy, Medium }

    public class ThemeDef
    {
        public string Id, Name, Icon;
        public Difficulty Difficulty;
        /// True for the action-word (verb) themes; shown as a tag on the theme card.
        public bool Verbs;
        public string[] Words;
        /// Fixed bubble colour per word (Colors theme only, so "red" is a red bubble).
        public Dictionary<string, Color> WordColors;
    }

    public class LevelDef
    {
        public string Id;
        public ThemeDef Theme;
        public int Number;
        /// The last level of a theme: no new words, five from across the theme.
        public bool IsReview;
        public string[] NewWords, ReviewWords, Words;
        public Color[] Colors;
        public int Rows, Moves, Seed;
    }

    public static class Vocab
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static ThemeDef T(string id, string name, Difficulty d, bool verbs, params string[] words) =>
            new ThemeDef { Id = id, Name = name, Icon = id, Difficulty = d, Verbs = verbs, Words = words };

        public static readonly ThemeDef[] Themes =
        {
            new ThemeDef
            {
                Id = "colors", Name = "Colors", Icon = "colors", Difficulty = Difficulty.Starter,
                Words = new[] { "red", "orange", "yellow", "green", "blue", "brown", "black", "white" },
                WordColors = new Dictionary<string, Color>
                {
                    { "red", Hex("EE5A6F") }, { "yellow", Hex("F5C82E") }, { "blue", Hex("5B9BE6") }, { "green", Hex("7BC74D") },
                    { "orange", Hex("F59A3C") }, { "brown", Hex("A47551") }, { "black", Hex("3A3F47") }, { "white", Hex("FFFFFF") },
                },
            },
            T("moving", "Moving", Difficulty.Starter, true, "walk", "run", "jump", "swim", "climb", "sit", "stand", "dance", "fall", "ride"),
            T("family", "Family", Difficulty.Starter, false, "mother", "father", "brother", "sister", "baby", "grandma", "grandpa", "aunt", "uncle"),
            T("everyday", "Every day", Difficulty.Easy, true, "eat", "drink", "sleep", "write", "play", "read", "cook", "wash", "help", "wait"),
            T("animals", "Animals", Difficulty.Easy, false,
                "dog", "cat", "bird", "pig", "horse", "cow", "lion", "tiger", "monkey", "wolf", "rabbit", "elephant", "giraffe"),
            T("play", "Play time", Difficulty.Easy, true, "throw", "catch", "kick", "push", "pull", "open", "close", "give", "hug", "draw"),
            T("clothes", "Clothes", Difficulty.Easy, false, "hat", "shoe", "sock", "pants", "coat", "belt", "skirt", "scarf"),
            T("senses", "Senses & feelings", Difficulty.Medium, true, "see", "hear", "look", "listen", "taste", "touch", "think", "like", "smile", "cry"),
            T("food", "Food & drinks", Difficulty.Medium, false, "pizza", "hamburger", "fries", "spaghetti", "bread", "egg", "milk", "juice", "soda"),
            T("fruit", "Fruits & veggies", Difficulty.Medium, false,
                "apple", "banana", "orange", "grape", "strawberry", "melon", "carrot", "potato", "corn", "peas"),
            T("vehicles", "Vehicles", Difficulty.Medium, false, "car", "bicycle", "motorcycle", "boat", "train", "airplane", "helicopter", "firetruck"),
        };

        /// Extra rows per difficulty. Move budgets come from the tuner below, not from this.
        static readonly Dictionary<Difficulty, int> StepRows = new()
        {
            { Difficulty.Starter, 0 }, { Difficulty.Easy, 1 }, { Difficulty.Medium, 2 },
        };

        /// Seed and move budget per level, from the bot tuner (same method as the Expo app's src/game/tune.ts,
        /// run on this plan), from boards picked to have few lone bubbles. The grid uses the same generator (Mulberry32) and fill rules as the tuner's game logic.
        static readonly Dictionary<string, (int seed, int moves)> Tuning = new()
        {
            { "colors-1", (4799561, 24) },
            { "colors-2", (21174970, 41) },
            { "colors-3", (1929344, 39) },
            { "moving-1", (1004321, 24) },
            { "moving-2", (885728, 34) },
            { "moving-3", (1352253, 42) },
            { "family-1", (3953752, 31) },
            { "family-2", (16225428, 37) },
            { "family-3", (5384943, 24) },
            { "everyday-1", (15988326, 23) },
            { "everyday-2", (19673000, 27) },
            { "everyday-3", (917608, 41) },
            { "animals-1", (5219112, 33) },
            { "animals-2", (16099156, 24) },
            { "animals-3", (23998261, 24) },
            { "animals-4", (656809, 48) },
            { "play-1", (5701559, 22) },
            { "play-2", (5179709, 30) },
            { "play-3", (10066247, 35) },
            { "clothes-1", (1344922, 18) },
            { "clothes-2", (1431911, 31) },
            { "clothes-3", (18629648, 38) },
            { "senses-1", (1882718, 25) },
            { "senses-2", (9252054, 23) },
            { "senses-3", (8334854, 52) },
            { "food-1", (23998717, 24) },
            { "food-2", (16937778, 34) },
            { "food-3", (2373096, 30) },
            { "fruit-1", (22630926, 32) },
            { "fruit-2", (9687179, 30) },
            { "fruit-3", (1606237, 47) },
            { "vehicles-1", (19025454, 20) },
            { "vehicles-2", (19009652, 28) },
            { "vehicles-3", (1487752, 53) },
        };

        public static readonly List<LevelDef> Levels = BuildAll();

        /// Splits n words into as few groups of at most 5 as possible, as even as possible (8 -> 4,4; 9 -> 5,4; 13 -> 5,4,4).
        public static int[] Chunks(int n)
        {
            int k = (n + 4) / 5;
            var sizes = new int[k];
            for (int i = 0; i < k; i++) sizes[i] = n / k + (i < n % k ? 1 : 0);
            return sizes;
        }

        static List<LevelDef> BuildAll()
        {
            var list = new List<LevelDef>();
            for (int ti = 0; ti < Themes.Length; ti++)
            {
                var t = Themes[ti];
                var sizes = Chunks(t.Words.Length);
                int start = 0;
                for (int i = 0; i < sizes.Length; i++)
                {
                    var fresh = t.Words[start..(start + sizes[i])];
                    // A 4-word level after the first also brings back one earlier word (still at most 5 colours).
                    var review = sizes[i] == 4 && start > 0 ? new[] { t.Words[(i * 3) % start] } : new string[0];
                    list.Add(Make(t, ti, i, fresh, review, Mathf.Min(4 + i, 6), false));
                    start += sizes[i];
                }
                // Review level: five words spread across the whole theme.
                var mix = new string[5];
                for (int j = 0; j < 5; j++) mix[j] = t.Words[Mathf.RoundToInt(j * (t.Words.Length - 1) / 4f)];
                list.Add(Make(t, ti, sizes.Length, new string[0], mix, 6, true));
            }
            return list;
        }

        static LevelDef Make(ThemeDef t, int themeIndex, int index, string[] fresh, string[] review, int rows, bool isReview)
        {
            var words = new string[fresh.Length + review.Length];
            fresh.CopyTo(words, 0);
            review.CopyTo(words, fresh.Length);
            var colors = new Color[words.Length];
            for (int i = 0; i < words.Length; i++)
                colors[i] = t.WordColors != null && t.WordColors.TryGetValue(words[i], out var c) ? c : Theme.Bubble[i % Theme.Bubble.Length];
            string id = $"{t.Id}-{index + 1}";
            bool tuned = Tuning.TryGetValue(id, out var tune);
            return new LevelDef
            {
                Id = id, Theme = t, Number = index + 1, IsReview = isReview, NewWords = fresh, ReviewWords = review, Words = words, Colors = colors,
                Rows = rows + StepRows[t.Difficulty],
                Moves = tuned ? tune.moves : 30,
                Seed = tuned ? tune.seed : 7919 * (themeIndex * 10 + index + 1),
            };
        }

        public static ThemeDef GetTheme(string id) => System.Array.Find(Themes, t => t.Id == id);
        public static LevelDef GetLevel(string id) => Levels.Find(l => l.Id == id);
        public static List<LevelDef> LevelsOf(string themeId) => Levels.FindAll(l => l.Theme.Id == themeId);
        public static LevelDef NextLevel(LevelDef l) => Levels.Find(x => x.Theme == l.Theme && x.Number == l.Number + 1);

        /// Syllable breaks for words too long to read on one bubble line.
        static readonly Dictionary<string, string> Breaks = new()
        {
            { "helicopter", "heli-\ncopter" }, { "spaghetti", "spa-\nghetti" }, { "hamburger", "ham-\nburger" },
            { "firetruck", "fire-\ntruck" }, { "motorcycle", "motor-\ncycle" }, { "strawberry", "straw-\nberry" },
            { "elephant", "ele-\nphant" }, { "airplane", "air-\nplane" },
        };

        /// The label drawn on a bubble: the word itself, or split over two lines when it has more than 7 letters.
        public static string BubbleText(string word)
        {
            if (word.Length <= 7) return word;
            if (Breaks.TryGetValue(word, out var b)) return b;
            int mid = word.Length / 2;
            return word[..mid] + "-\n" + word[mid..];
        }

        /// Dark text on light bubbles (white, yellow), white text elsewhere.
        public static bool IsLight(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b > 0.78f;
    }
}
