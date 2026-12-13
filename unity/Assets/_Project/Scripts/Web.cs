#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace PopSign
{
    /// Browser build only: saved data lives in localStorage (Plugins/WebGL/PopSignWeb.jslib).
    public static class Web
    {
        [DllImport("__Internal")] static extern int PopSignSave(string json);
        [DllImport("__Internal")] static extern string PopSignLoad();

        public static bool Save(string json) => PopSignSave(json) == 1;
        public static string Load() => PopSignLoad();
    }
}
#endif
