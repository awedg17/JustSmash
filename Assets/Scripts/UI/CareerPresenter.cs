using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JustSmash
{
    // Passive Canvas: only Court's validated pointer release dispatches a Button.
    public sealed class CareerPresenter : MonoBehaviour
    {
        [SerializeField] Canvas overlay;
        [SerializeField] TMP_FontAsset titleFont, bodyFont;
        RectTransform safe;
        readonly List<Button> pool = new List<Button>();
        readonly List<TextMeshProUGUI> labels = new List<TextMeshProUGUI>(), copy = new List<TextMeshProUGUI>();
        readonly Dictionary<string, Button> bindings = new Dictionary<string, Button>();
        readonly Dictionary<Button, string> keys = new Dictionary<Button, string>();
        readonly Vector3[] corners = new Vector3[4];
        static readonly Color32 Paper = new Color32(243,244,238,255), Ink = new Color32(20,37,54,255),
            Surface = new Color32(32,59,80,255), Accent = new Color32(232,200,91,255);
        int used, usedCopy; float density = 1, scale = 1; Rect area; Vector2Int pixels;
        System.Action<string> dispatch;
        internal Vector2 Dp => area.size / density;
        internal float FontScale => scale;
        static RectTransform Node(string name, Transform parent)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false); return rt;
        }
        static void Place(RectTransform rt, Rect box)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(box.x, -box.y); rt.sizeDelta = box.size;
        }
        internal void Bind(System.Action<string> onAction)
        {
            dispatch = onAction; safe = Node("Safe", transform);
            var face = safe.gameObject.AddComponent<Image>(); face.color = Ink; face.raycastTarget = false;
        }
        internal bool ViewChanged(bool force = false)
        {
            var next = Screen.safeArea; var size = new Vector2Int(Screen.width, Screen.height);
            if (!force && next == area && size == pixels) return false;
            if (next.width < 1 || next.height < 1 || size.x < 1 || size.y < 1) return false;
            area = next; pixels = size; MobileLayout.ReadDensity(out density, out scale); overlay.scaleFactor = density;
            safe.anchorMin = new Vector2(area.xMin / pixels.x, area.yMin / pixels.y);
            safe.anchorMax = new Vector2(area.xMax / pixels.x, area.yMax / pixels.y);
            safe.offsetMin = safe.offsetMax = Vector2.zero; return true;
        }
        TextMeshProUGUI Label(RectTransform rt)
        {
            var label = rt.gameObject.AddComponent<TextMeshProUGUI>(); label.font = bodyFont; label.raycastTarget = false;
            label.richText = false; label.color = Paper; label.alignment = TextAlignmentOptions.MidlineLeft; return label;
        }
        internal void Begin() { bindings.Clear(); keys.Clear(); used = usedCopy = 0; }
        internal void Text(string value, Rect box, float sp = 16, bool title = false)
        {
            if (usedCopy == copy.Count) copy.Add(Label(Node("Text", safe)));
            var label = copy[usedCopy++]; label.gameObject.SetActive(true); label.font = title ? titleFont : bodyFont;
            label.fontSize = sp * scale; label.text = value; Place(label.rectTransform, box);
        }
        internal void Action(string key, string value, Rect box, bool primary = false, bool compact = false)
        {
            if (used == pool.Count)
            {
                var rt = Node("Action", safe); var face = rt.gameObject.AddComponent<Image>(); face.raycastTarget = false;
                var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = face; b.transition = Selectable.Transition.None;
                var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
                var l = Label(Node("Label", rt)); l.alignment = TextAlignmentOptions.Center;
                l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = Vector2.one;
                l.rectTransform.offsetMin = new Vector2(4, 2); l.rectTransform.offsetMax = new Vector2(-4, -2);
                b.onClick.AddListener(() => { if (isActiveAndEnabled && keys.TryGetValue(b, out var k)) dispatch(k); });
                pool.Add(b); labels.Add(l);
            }
            var button = pool[used]; var label = labels[used++]; button.gameObject.SetActive(true);
            bindings.Add(key, button); keys.Add(button, key); button.image.color = primary ? Accent : Surface;
            label.color = primary ? Ink : Paper; label.text = value; label.fontSize = (compact ? 14 : 16) * scale;
            Place((RectTransform)button.transform, box);
        }
        internal void Finish()
        {
            for (int i = used; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
            for (int i = usedCopy; i < copy.Count; i++) copy[i].gameObject.SetActive(false);
            Canvas.ForceUpdateCanvases();
        }
        internal Rect Bounds(string key)
        {
            if (!isActiveAndEnabled || key == null || !bindings.TryGetValue(key, out var b)) return Rect.zero;
            ((RectTransform)b.transform).GetWorldCorners(corners); return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
        internal void Release(string key) { if (isActiveAndEnabled && bindings.TryGetValue(key, out var b)) b.onClick.Invoke(); }
    }
}
