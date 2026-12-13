using UnityEngine;

namespace PopSign
{
    /// Colours sampled by eye from the App Store screenshots (see Reference/UI_UX_NOTES.md).
    public static class Theme
    {
        public static readonly Color Bg = Hex("E3EDE9");
        public static readonly Color Teal = Hex("52BCA3");
        public static readonly Color DarkTeal = Hex("2B8C7E");
        public static readonly Color Navy = Hex("1E5A8C");
        public static readonly Color Body = Hex("3F4A48");
        public static readonly Color Purple = Hex("7470B8");
        public static readonly Color PurpleDark = Hex("5B579C");
        public static readonly Color ShootGreen = Hex("6CC24A");
        public static readonly Color Gold = Hex("F5C518");
        public static readonly Color Grey = Hex("9AA5A2");
        public static readonly Color VideoBg = Hex("5E5878");
        public static readonly Color Hill = Hex("6CC3AC");
        public static readonly Color HillDark = Hex("4FB59C");
        public static readonly Color Track = Hex("CFE3DC");

        public static readonly Color[] Bubble =
        {
            Hex("6AA6E8"), // blue
            Hex("EE6A85"), // pink
            Hex("F5C82E"), // yellow
            Hex("A9A3E0"), // lavender
            Hex("8ACB4F"), // green
        };

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }
    }
}
