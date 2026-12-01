using UnityEngine;

namespace JustSmash
{
    // Rects in dp, top-left origin inside safe content. Font size is sp, not canvas reference pixels.
    internal readonly struct MobileLayout
    {
        public readonly Rect panel, title, settings;
        readonly float left, top, rowWidth, rowHeight;
        readonly bool columns;
        const float Gap = 8;

        public MobileLayout(Vector2 dp, bool resume, float textScale, float labelWidth, float settingsWidth)
        {
            int rows = resume ? 4 : 3;
            float pad = dp.y < 340 ? 12 : 16;
            float header = Mathf.Max(48, 36 * textScale);
            float width = Mathf.Min(dp.x, Mathf.Max(labelWidth + 2 * pad + 32, Mathf.Clamp(dp.x * .44f, 224, 336)));
            columns = dp.y < 2 * pad + header + rows * (48 + Gap);
            // At short heights give up the athlete preview before reducing touch size.
            if (columns || dp.x - width < 140) width = dp.x;
            panel = new Rect(0, 0, width, dp.y);
            float sw = Mathf.Min(dp.x - 2 * pad, Mathf.Max(96, settingsWidth + 24));
            settings = new Rect(dp.x - pad - sw, pad, sw, 48);
            int lines = columns ? (rows + 1) / 2 : rows;
            rowHeight = Mathf.Clamp((dp.y - 2 * pad - header) / lines - Gap, 48, 56);
            rowWidth = columns ? (width - 2 * pad - Gap) / 2 : width - 2 * pad;
            left = pad;
            top = dp.y - pad - lines * rowHeight - (lines - 1) * Gap;
            float right = Mathf.Min(width - pad, settings.xMin - Gap);
            title = new Rect(pad, Mathf.Max(pad, top - header - Gap), right - pad, header);
        }

        public Rect Row(int i) => new Rect(left + (columns ? i % 2 : 0) * (rowWidth + Gap),
            top + (columns ? i / 2 : i) * (rowHeight + Gap), rowWidth, rowHeight);

        public static void ReadDensity(out float density, out float textScale)
        {
            // Desktop has no Android dp. Explicit 1 px/dp, not Screen.dpi or a 1280x720 global shrink.
            density = textScale = 1;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var resources = activity.Call<AndroidJavaObject>("getResources");
            using var metrics = resources.Call<AndroidJavaObject>("getDisplayMetrics");
            using var config = resources.Call<AndroidJavaObject>("getConfiguration");
            density = Mathf.Max(.1f, metrics.Get<float>("density"));
            textScale = Mathf.Max(.5f, config.Get<float>("fontScale"));
#endif
        }
    }
}
