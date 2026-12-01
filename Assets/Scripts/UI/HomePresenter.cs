using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JustSmash
{
    // Passive overlay. Court samples mouse/touch once; only the validated release invokes a uGUI Button.
    // No EventSystem, GraphicRaycaster or independent Input polling is installed by this screen.
    public sealed class HomePresenter : MonoBehaviour
    {
        [SerializeField] Canvas overlay;
        [SerializeField] RectTransform safe, panel;
        [SerializeField] TextMeshProUGUI title;
        [SerializeField] Button career, exhibition, training, settings, resume;
        const string Resume = "Lanjut tersimpan";
        static readonly Color32 Surface = new Color32(32, 59, 80, 255), Ink = new Color32(20, 37, 54, 255),
            Paper = new Color32(243, 244, 238, 255), Accent = new Color32(232, 200, 91, 255);
        Button[] buttons;
        TextMeshProUGUI[] labels;
        readonly Vector3[] corners = new Vector3[4];
        Rect lastSafe;
        Vector2Int lastPixels;
        float density, fontScale;
        bool hasResume;
        Button highlighted;

        internal void Bind(Action<string> dispatch)
        {
            buttons = new[] { career, exhibition, training, settings, resume };
            labels = new TextMeshProUGUI[buttons.Length];
            string[] keys = { "Karier", "Main", "Latihan", "Pengaturan", Resume };
            for (int i = 0; i < buttons.Length; i++)
            {
                labels[i] = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);
                string key = keys[i];
                buttons[i].onClick.AddListener(() => dispatch(key));
            }
        }

        internal void Present(bool hasCareer, string resumeLabel)
        {
            hasResume = !string.IsNullOrEmpty(resumeLabel);
            labels[0].text = hasCareer ? "Lanjutkan karier" : "Mulai karier";
            if (hasResume) labels[4].text = resumeLabel;
            resume.gameObject.SetActive(hasResume);
            highlighted = null;
            for (int i = 0; i < buttons.Length; i++) Paint(buttons[i]);
            gameObject.SetActive(true);
            RefreshViewport(true);
        }

        // Re-read platform metrics on display change, re-entry and focus, not per pointer/sample.
        internal bool RefreshViewport(bool force = false)
        {
            Rect area = Screen.safeArea;
            var pixels = new Vector2Int(Screen.width, Screen.height);
            if (area.width <= 0 || area.height <= 0 || pixels.x <= 0 || pixels.y <= 0) return false;
            if (!force && area == lastSafe && pixels == lastPixels) return false;
            MobileLayout.ReadDensity(out float d, out float scale);
            ApplyViewport(area, pixels, d, scale);
            return true;
        }

        internal void ApplyViewport(Rect area, Vector2Int pixels, float pixelsPerDp, float textScale)
        {
            lastSafe = area; lastPixels = pixels; density = pixelsPerDp; fontScale = textScale;
            overlay.scaleFactor = density;
            safe.anchorMin = new Vector2(area.xMin / pixels.x, area.yMin / pixels.y);
            safe.anchorMax = new Vector2(area.xMax / pixels.x, area.yMax / pixels.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            float widest = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].fontSize = (buttons[i] == settings ? 14 : 16) * fontScale;
                if (buttons[i] != settings && (buttons[i] != resume || hasResume))
                    widest = Mathf.Max(widest, labels[i].GetPreferredValues(labels[i].text).x);
            }
            Vector2 dp = area.size / density;
            title.fontSize = (dp.y < 340 ? 26 : 32) * fontScale;
            var layout = new MobileLayout(dp, hasResume, fontScale, widest, labels[3].GetPreferredValues(labels[3].text).x);
            Place(panel, layout.panel); Place(title.rectTransform, layout.title); Place((RectTransform)settings.transform, layout.settings);
            int row = 0;
            if (hasResume) Place((RectTransform)resume.transform, layout.Row(row++));
            Place((RectTransform)career.transform, layout.Row(row++));
            Place((RectTransform)exhibition.transform, layout.Row(row++));
            Place((RectTransform)training.transform, layout.Row(row));
            Canvas.ForceUpdateCanvases();
        }

        static void Place(RectTransform t, Rect rect)
        {
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(rect.x, -rect.y); t.sizeDelta = rect.size;
        }
        Button ButtonFor(string key) => key switch
        {
            "Karier" => career, "Main" => exhibition, "Latihan" => training,
            "Pengaturan" => settings, Resume => hasResume ? resume : null, _ => null
        };
        internal string[] Actions => hasResume ? WithResume : Standard;
        static readonly string[] Standard = { "Karier", "Main", "Latihan", "Pengaturan" };
        static readonly string[] WithResume = { Resume, "Karier", "Main", "Latihan", "Pengaturan" };

        // Screen pixels, bottom-left origin. Read the rendered RectTransform, not a second hit-map.
        internal Rect ScreenBounds(string key)
        {
            var b = ButtonFor(key);
            if (!isActiveAndEnabled || b == null || !b.IsActive() || !b.IsInteractable()) return Rect.zero;
            ((RectTransform)b.transform).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
        internal void Release(string key)
        {
            var b = ButtonFor(key);
            if (isActiveAndEnabled && b != null && b.IsActive() && b.IsInteractable()) b.onClick.Invoke();
        }
        internal void Highlight(string key)
        {
            var next = ButtonFor(key);
            if (highlighted == next) return;
            var previous = highlighted; highlighted = next;
            if (previous != null) Paint(previous);
            if (next != null) Paint(next);
        }
        void Paint(Button b)
        {
            bool primary = b == (hasResume ? resume : career);
            Color face = primary ? Accent : Surface;
            b.image.color = b == highlighted ? Color.Lerp(face, primary ? (Color)Paper : Accent, .24f) : face;
            labels[Array.IndexOf(buttons, b)].color = primary ? Ink : Paper;
        }
    }
}
