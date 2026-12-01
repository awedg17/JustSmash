using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JustSmash
{
    // Passive overlay: the court owns every down/move/up. This component never polls input.
    public sealed class MatchHudPresenter : MonoBehaviour
    {
        [SerializeField] Canvas overlay;
        [SerializeField] RectTransform safe, score, server, stamina, track, fill, notice, stick, thumb, guides;
        [SerializeField] TextMeshProUGUI header, energyLabel, message;
        [SerializeField] TextMeshProUGUI[] names, points, labels;
        [SerializeField] Image[] cells;
        [SerializeField] Button pause;
        static readonly Color32 Ink = new Color32(20,37,54,255), Surface = new Color32(32,59,80,255),
            Paper = new Color32(243,244,238,255), Accent = new Color32(232,200,91,255);
        readonly Vector3[] corners = new Vector3[4];
        MatchHudLayout layout;
        Rect observedSafe;
        Vector2Int observedPixels;
        Vector2 dp;
        float scale, energy = -1;
        int game = -1, games0 = -1, games1 = -1, side = -1;
        readonly int[] shownPoints = { -1, -1 };
        int phase = -1, flashIndex = -1;
        float flashUntil;
        internal void Flash(int index) { flashIndex = index; flashUntil = Time.unscaledTime + .09f; }
        void OnDisable() { phase = flashIndex = -1; }

        internal void Bind(Action onPause) => pause.onClick.AddListener(() => onPause());
        internal void ReleasePause() => pause.onClick.Invoke();
        internal void HighlightPause(bool pressed) => pause.image.color = pressed ? Accent : Surface;
        internal void RefreshViewport(bool force = false)
        {
            var area = Screen.safeArea; var pixels = new Vector2Int(Screen.width, Screen.height);
            if (area.width <= 0 || area.height <= 0 || pixels.x <= 0 || pixels.y <= 0) return;
            if (!force && area == observedSafe && pixels == observedPixels) return;
            observedSafe = area; observedPixels = pixels;
            MobileLayout.ReadDensity(out float density, out float fontScale);
            ApplyViewport(area, pixels, density, fontScale);
        }

        internal void ApplyViewport(Rect area, Vector2Int pixels, float density, float textScale)
        {
            overlay.scaleFactor = density; scale = textScale; dp = area.size / density;
            safe.anchorMin = new Vector2(area.xMin / pixels.x, area.yMin / pixels.y);
            safe.anchorMax = new Vector2(area.xMax / pixels.x, area.yMax / pixels.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            float widest = 0;
            for (int i = 0; i < labels.Length; i++)
            {
                labels[i].fontSize = 14 * scale;
                widest = Mathf.Max(widest, labels[i].GetPreferredValues(i == 5 ? "Lompat" : labels[i].text).x);
            }
            widest = Mathf.Max(widest, labels[5].GetPreferredValues("Servis").x);
            layout = new MatchHudLayout(dp, scale, widest);
            Place(score,layout.score); Place(stamina,layout.stamina); Place(notice,layout.notice);
            Place((RectTransform)pause.transform,layout.pause);
            Place((RectTransform)pause.transform.GetChild(0),new Rect(17,15,5,18));
            Place((RectTransform)pause.transform.GetChild(1),new Rect(26,15,5,18));
            Place(stick,layout.stick); Place((RectTransform)stick.GetChild(0),new Rect(2,2,108,108));
            Place(thumb,new Rect(40,40,32,32));
            for (int i = 0; i < cells.Length; i++) Place(cells[i].rectTransform,layout.Cell(i));
            for (int i = 0; i < guides.childCount; i++)
            {
                var line = (RectTransform)guides.GetChild(i); Vector2 from = layout.Cell(5).center, delta = layout.Cell(i).center - from;
                Place(line,new Rect(from.x,from.y+1,delta.magnitude,2)); line.pivot = new Vector2(0,.5f);
                line.anchoredPosition = new Vector2(from.x,-from.y); line.localRotation = Quaternion.Euler(0,0,-Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            }
            header.fontSize = energyLabel.fontSize = message.fontSize = 14 * scale;
            float w = layout.score.width, head = 18 * scale, row = 27 * scale, digits = Mathf.Ceil(32 * scale);
            Place(header.rectTransform,new Rect(8,5,w-16,head));
            for (int i = 0; i < 2; i++)
            {
                names[i].fontSize = 16 * scale; points[i].fontSize = 20 * scale;
                names[i].overflowMode = TextOverflowModes.Ellipsis;
                Place(names[i].rectTransform,new Rect(19,6+head+i*row,w-digits-29,row));
                Place(points[i].rectTransform,new Rect(w-digits-8,6+head+i*row,digits,row));
            }
            float labelWidth = Mathf.Ceil(energyLabel.GetPreferredValues(energyLabel.text).x);
            Place(energyLabel.rectTransform,new Rect(8,0,labelWidth+1,layout.stamina.height));
            Place(track,new Rect(16+labelWidth,layout.stamina.height/2-2,w-24-labelWidth,4));
            side = -1; energy = -1;
            Canvas.ForceUpdateCanvases();
        }

        static void Place(RectTransform r, Rect b)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
            r.anchoredPosition = new Vector2(b.x,-b.y); r.sizeDelta = b.size;
        }
        static void Show(GameObject go, bool visible) { if (go.activeSelf != visible) go.SetActive(visible); }

        internal void SetPhase(bool rally, bool humanServe)
        {
            int next = humanServe ? 1 : rally ? 2 : 0;
            if (phase == next) return;
            phase = next; flashIndex = -1;
            Show(stick.gameObject, rally || humanServe);
            for (int i = 0; i < cells.Length; i++) Show(cells[i].gameObject, rally || i == 5 && humanServe);
            labels[5].text = humanServe ? "Servis" : "Lompat";
        }
        internal void Score(int number, int g0, int g1, int serverSide, string n0, string n1, int p0, int p1, float fraction, string status)
        {
            if (number != game || games0 != g0 || games1 != g1)
            {
                game = number; games0 = g0; games1 = g1; header.text = $"Game {number}   ·   {g0} : {g1}";
            }
            names[0].text = n0; names[1].text = n1;
            for (int i = 0; i < 2; i++)
            {
                int p = i == 0 ? p0 : p1;
                if (shownPoints[i] != p) { shownPoints[i] = p; points[i].text = p.ToString(); }
            }
            if (side != serverSide)
            {
                side = serverSide; Place(server,new Rect(7,6+18*scale+(side+.5f)*27*scale-3,6,6));
            }
            if (energy != fraction)
            {
                energy = fraction; Place(fill,new Rect(track.anchoredPosition.x,-track.anchoredPosition.y,
                    track.sizeDelta.x * Mathf.Clamp01(energy),track.sizeDelta.y));
            }
            Show(notice.gameObject,!string.IsNullOrEmpty(status)); message.text = status;
        }
        internal void Paint(int selected, bool jumping, bool chargingServe, float servePower, bool pauseHeld, Vector2 analog)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                bool held = i == 5 ? jumping || chargingServe : selected == i || flashIndex == i && Time.unscaledTime < flashUntil;
                cells[i].color = held ? Accent : i == 5 ? Ink : Surface; labels[i].color = held ? Ink : Paper;
            }
            if (chargingServe) labels[5].SetText("{0}%", Mathf.RoundToInt(100*servePower));
            else if (phase == 1) labels[5].text = "Servis";
            Show(guides.gameObject, jumping && phase == 2);
            thumb.anchoredPosition = new Vector2(40,-40) + Vector2.ClampMagnitude(analog,1)*38;
            HighlightPause(pauseHeld);
        }
        internal void PositionStick(bool floating, Vector2 screenCenter)
        {
            var r = layout.stick;
            if (floating && RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screenCenter, null, out var local))
                r.center = new Vector2(Mathf.Clamp(local.x-safe.rect.xMin,56,dp.x-56),Mathf.Clamp(safe.rect.yMax-local.y,56,dp.y-56));
            stick.anchoredPosition = new Vector2(r.x,-r.y);
        }
        // Bottom-left screen pixels: shared with the raw pointer converter and the gameplay camera.
        Rect Bounds(RectTransform r)
        {
            if (!r.gameObject.activeInHierarchy) return Rect.zero;
            r.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
        }
        internal bool OverInfo(Vector2 pixel) => Bounds(score).Contains(pixel) || Bounds(stamina).Contains(pixel) || Bounds(notice).Contains(pixel);
        internal Rect StickBounds => Bounds(stick);
        internal Rect RestStickBounds
        {
            get
            {
                safe.GetWorldCorners(corners); float d = overlay.scaleFactor; var r = layout.stick;
                return new Rect(corners[0].x+r.x*d,corners[2].y-r.yMax*d,r.width*d,r.height*d);
            }
        }
        internal Rect PauseBounds => Bounds((RectTransform)pause.transform);
        internal Rect CellBounds(int i) => Bounds(cells[i].rectTransform);
        internal int CopyBounds(Rect[] output)
        {
            int n = 0;
            void Add(Rect r) { if (r.width > 0) output[n++] = r; }
            Add(Bounds(score)); Add(Bounds(stamina)); Add(Bounds(notice)); Add(PauseBounds); Add(StickBounds);
            for (int i = 0; i < cells.Length; i++) Add(CellBounds(i));
            return n;
        }
    }
}
