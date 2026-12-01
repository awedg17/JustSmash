using UnityEngine;

namespace JustSmash
{
    // All rectangles are top-left dp inside the safe area, never 1280x720 court units.
    internal readonly struct MatchHudLayout
    {
        public readonly Rect score, stamina, notice, pause, stick;
        readonly float left, top, cellWidth;

        public MatchHudLayout(Vector2 size, float textScale, float widestLabel)
        {
            cellWidth = Mathf.Max(64, Mathf.Ceil(widestLabel + 12));
            left = size.x - 16 - (2 * cellWidth + 8);
            top = size.y - 16 - 184;
            stick = new Rect(16, size.y - 128, 112, 112);
            pause = new Rect(size.x - 64, 12, 48, 48);
            float w = Mathf.Min(pause.x - 20, Mathf.Max(188, Mathf.Ceil(156 * textScale + 32)));
            score = new Rect(12, 12, w, Mathf.Ceil(72 * textScale) + 12);
            stamina = new Rect(12, score.yMax + 4, w, Mathf.Ceil(22 * textScale));
            notice = new Rect(12, stamina.yMax + 4, w, Mathf.Ceil(22 * textScale));
        }

        public static Rect ToInputRect(Rect px, Rect safePixels, float uiScale)
        {
            if (px.width <= 0 || px.height <= 0) return Rect.zero;
            float s = Mathf.Max(.01f,uiScale);
            return new Rect((px.xMin-safePixels.xMin)/s,(safePixels.yMax-px.yMax)/s,px.width/s,px.height/s);
        }

        public Rect Cell(int i) => new Rect(left + i % 2 * (cellWidth + 8), top + i / 2 * 64, cellWidth, 56);
    }
}
