using UnityEngine;

namespace PopSign
{
    /// Shrinks its RectTransform to Screen.safeArea, keeping content clear of the notch and home indicator.
    [RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect applied;
        Vector2Int screen;

        void Awake() => Apply();
        void Update() => Apply();

        void Apply()
        {
            var sa = Screen.safeArea;
            var sz = new Vector2Int(Screen.width, Screen.height);
            if (sa == applied && sz == screen) return;
            applied = sa;
            screen = sz;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(sa.xMin / sz.x, sa.yMin / sz.y);
            rt.anchorMax = new Vector2(sa.xMax / sz.x, sa.yMax / sz.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
