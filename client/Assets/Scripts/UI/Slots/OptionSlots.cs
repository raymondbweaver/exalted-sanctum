using System;
using ExaltedSanctum.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExaltedSanctum.UI
{
    public abstract class BaseOptionSlot : MonoBehaviour
    {
        public TMP_Text optionName;
        protected UiView view;
        protected int node;

        public string Setting { get; protected set; }
        public float Default { get; protected set; }

        protected void Attach(UiView v, int n, string label)
        {
            view = v; node = n;
            optionName = v.Bind<TMP_Text>("optionName", n) ?? v.Bind<TMP_Text>("categoryNameLabel", n);
            if (optionName != null) optionName.text = label;
        }

        public abstract void UpdateSlot();

        public virtual void ResetToDefault() { if (Setting != null) Options.Clear(Setting); UpdateSlot(); }

        public Func<bool> Greyed;
        public bool IsGreyed { get { return Greyed != null && Greyed(); } }

        public void ApplyGreyed() { ShowGreyed(); }

        protected void ShowGreyed()
        {
            bool grey = IsGreyed;
            var group = GetComponent<CanvasGroup>();
            if (group == null) { if (!grey) return; group = gameObject.AddComponent<CanvasGroup>(); }
            group.alpha = grey ? 0.3f : 1f;
            group.interactable = !grey;
            group.blocksRaycasts = !grey;
        }
    }

    public sealed class CategoryNameSlot : BaseOptionSlot
    {
        public static CategoryNameSlot Make(Transform parent, string label)
        {
            var v = UiLayout.Build("Category Slot", parent);
            var s = v.gameObject.AddComponent<CategoryNameSlot>();
            s.Attach(v, 0, label);
            return s;
        }
        public override void UpdateSlot() { }
    }

    public sealed class OptionSlot : BaseOptionSlot
    {
        public TMP_Text optionKey;
        public Button optionButton;
        public Act Act;

        public static OptionSlot Make(Transform parent, string label, Act act, Action<OptionSlot> rebind)
        {
            var v = UiLayout.Build("OptionSlot", parent);
            var s = v.gameObject.AddComponent<OptionSlot>();
            s.Attach(v, 0, label);
            s.Act = act;
            s.optionKey = v.Bind<TMP_Text>("optionKey");
            s.optionButton = v.Bind<Button>("optionButton");
            if (s.optionButton != null) s.optionButton.onClick.AddListener(() => { if (!s.IsGreyed) rebind(s); });
            s.UpdateSlot();
            return s;
        }

        public override void UpdateSlot()
        {
            if (optionKey != null) optionKey.text = Options.KeyName(Options.Key(Act));
            bool grey = IsGreyed;
            if (optionName != null) optionName.color = grey ? new Color32(0x50, 0x50, 0x50, 255) : new Color32(0xa0, 0xa0, 0xa0, 255);
            ShowGreyed();
        }

        public override void ResetToDefault() { Options.Clear("key" + Act); UpdateSlot(); }
    }

    public sealed class ToggleOptionSlot : BaseOptionSlot
    {
        public Button optionButton;
        public Toggle toggleButton;
        public TMP_Text toggleLabel;
        public GameObject offToggle;
        public Action Changed;
        public bool Invert;

        public static ToggleOptionSlot Make(Transform parent, string label, string setting, bool def, bool invert = false)
        {
            var v = UiLayout.Build("ToggleOptionSlot", parent);
            var s = v.gameObject.AddComponent<ToggleOptionSlot>();
            s.Invert = invert;
            s.Bind(v, 0, label, setting, def);
            return s;
        }

        public void Bind(UiView v, int n, string label, string setting, bool def)
        {
            Attach(v, n, label);
            Setting = setting; Default = def ? 1f : 0f;
            optionButton = v.Bind<Button>("optionButton", n);
            toggleButton = v.Bind<Toggle>("toggleButton", n);
            toggleLabel = v.Bind<TMP_Text>("toggleLabel", n);
            offToggle = v.BindObject("offToggle", n);
            if (optionButton != null) optionButton.onClick.AddListener(Flip);
            UpdateSlot();
        }

        private void Flip()
        {
            Options.SetBool(Setting, !Options.Bool(Setting, Default > 0.5f));
            OptionRows.Apply(Setting);
            UpdateSlot();
            if (Changed != null) Changed();
        }

        public override void UpdateSlot()
        {
            bool on = Options.Bool(Setting, Default > 0.5f) != Invert;
            if (toggleButton != null)
            {
                toggleButton.SetIsOnWithoutNotify(on);
                if (toggleButton.graphic != null) toggleButton.graphic.gameObject.SetActive(on);
            }
            if (offToggle != null) offToggle.SetActive(!on);
        }
    }

    public sealed class DropdownOptionSlot : BaseOptionSlot
    {
        public string[] Choices;
        private TMP_Text label;
        private RectTransform template, content, itemPrefab;
        private GameObject blocker;
        private readonly System.Collections.Generic.List<GameObject> items = new System.Collections.Generic.List<GameObject>();
        public Action Changed;

        private const float ItemHeight = 36f, ContentPadding = 8f;

        public bool IsOpen { get { return template != null && template.gameObject.activeSelf; } }

        public static DropdownOptionSlot Make(Transform parent, string text, string setting, string[] choices, int def)
        {
            var v = UiLayout.Build("DropdownOptionSlot", parent);
            var s = v.gameObject.AddComponent<DropdownOptionSlot>();
            s.Attach(v, 0, text);
            s.Setting = setting; s.Default = def; s.Choices = choices;
            var box = v.BindObject("dropdownList");
            if (box != null)
            {
                var t = box.transform.Find("Label");
                if (t != null) s.label = t.GetComponent<TMP_Text>();
                var tpl = box.transform.Find("Template");
                if (tpl != null)
                {
                    s.template = (RectTransform)tpl;
                    s.content = (RectTransform)tpl.Find("Viewport/Content");
                    s.itemPrefab = s.content != null ? (RectTransform)s.content.Find("DropdownSlotItem") : null;
                    if (s.itemPrefab != null) s.itemPrefab.gameObject.SetActive(false);
                }
                var button = box.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(s.Toggle);
            }
            s.UpdateSlot();
            return s;
        }

        public int[] Values;

        private int Current
        {
            get
            {
                int stored = Options.Int(Setting, (int)Default);
                if (Values == null) return Mathf.Clamp(stored, 0, Choices.Length - 1);
                int i = System.Array.IndexOf(Values, stored);
                return i >= 0 ? i : Mathf.Max(0, System.Array.IndexOf(Values, (int)Default));
            }
        }

        private void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            if (template == null || itemPrefab == null || content == null) return;
            foreach (var g in items) Destroy(g);
            items.Clear();
            int current = Current;
            for (int i = 0; i < Choices.Length; i++)
            {
                int pick = i;
                var go = Instantiate(itemPrefab.gameObject, content, false);
                go.name = "DropdownSlotItem " + Choices[i];
                go.SetActive(true);
                var text = go.transform.Find("Item Label");
                if (text != null) text.GetComponent<TMP_Text>().text = Choices[i];
                var toggle = go.GetComponent<Toggle>();
                toggle.group = null;
                toggle.SetIsOnWithoutNotify(i == current);
                toggle.onValueChanged.AddListener(on => Pick(pick));
                items.Add(go);
            }
            float wanted = Mathf.Min(280f, Choices.Length * ItemHeight + ContentPadding);
            template.sizeDelta = new Vector2(template.sizeDelta.x, wanted);
            template.gameObject.SetActive(true);
            var canvas = template.GetComponent<Canvas>() ?? template.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true; canvas.sortingOrder = canvas.rootCanvas.sortingOrder + 10;
            if (template.GetComponent<GraphicRaycaster>() == null) template.gameObject.AddComponent<GraphicRaycaster>();
            var root = canvas.rootCanvas;
            var rootRect = (RectTransform)root.transform;
            var corners = new Vector3[4];
            template.anchorMin = new Vector2(0f, 0f); template.anchorMax = new Vector2(1f, 0f); template.pivot = new Vector2(0.5f, 1f); template.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            template.GetWorldCorners(corners);
            float bottom = rootRect.InverseTransformPoint(corners[0]).y;
            if (bottom < rootRect.rect.yMin)
            {
                template.anchorMin = new Vector2(0f, 1f); template.anchorMax = new Vector2(1f, 1f); template.pivot = new Vector2(0.5f, 0f);
                template.anchoredPosition = Vector2.zero;
            }
            blocker = new GameObject("Blocker", typeof(RectTransform));
            var br = (RectTransform)blocker.transform;
            br.SetParent(root.transform, false);
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            var bc = blocker.AddComponent<Canvas>(); bc.overrideSorting = true; bc.sortingOrder = root.sortingOrder + 9;
            blocker.AddComponent<GraphicRaycaster>();
            var img = blocker.AddComponent<Image>(); img.color = Color.clear;
            blocker.AddComponent<Button>().onClick.AddListener(Close);
        }

        public void Close()
        {
            if (template != null) template.gameObject.SetActive(false);
            if (blocker != null) { Destroy(blocker); blocker = null; }
        }

        private void OnDisable() { Close(); }

        public void Pick(int i)
        {
            i = Mathf.Clamp(i, 0, Choices.Length - 1);
            Options.SetInt(Setting, Values == null ? i : Values[i]);
            OptionRows.Apply(Setting);
            UpdateSlot();
            Close();
            if (Changed != null) Changed();
        }

        public override void UpdateSlot()
        {
            if (label != null) label.text = Choices[Current];
            ShowGreyed();
            if (IsGreyed && IsOpen) Close();
        }
    }

    public sealed class CursorOptionSlot : BaseOptionSlot
    {
        private readonly Image[] marks = new Image[OptionRows.CursorCount];

        public static CursorOptionSlot Make(Transform parent)
        {
            var go = new GameObject("Cursor Slot", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<CursorOptionSlot>();
            s.Setting = "cursor"; s.Default = 0;
            go.AddComponent<LayoutElement>().preferredHeight = 88f;
            var bg = go.AddComponent<Image>();
            bg.sprite = UiAtlas.Get("options_field_01"); bg.type = Image.Type.Sliced; bg.raycastTarget = false;
            var row = new GameObject("Cursors", typeof(RectTransform));
            row.transform.SetParent(go.transform, false);
            var rr = (RectTransform)row.transform;
            rr.anchorMin = Vector2.zero; rr.anchorMax = Vector2.one; rr.offsetMin = new Vector2(12f, 8f); rr.offsetMax = new Vector2(-12f, -8f);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f; layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = false; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            for (int i = 0; i < OptionRows.CursorCount; i++)
            {
                int pick = i;
                var cell = new GameObject("Cursor " + i, typeof(RectTransform));
                cell.transform.SetParent(row.transform, false);
                ((RectTransform)cell.transform).sizeDelta = new Vector2(64f, 64f);
                var mark = cell.AddComponent<Image>(); mark.color = new Color(1f, 1f, 1f, 0f);
                s.marks[i] = mark;
                var pic = new GameObject("Icon", typeof(RectTransform));
                pic.transform.SetParent(cell.transform, false);
                var pr = (RectTransform)pic.transform;
                pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.sizeDelta = new Vector2(48f, 48f);
                var raw = pic.AddComponent<RawImage>(); raw.texture = GameMenu.CursorTexture(i); raw.raycastTarget = false;
                cell.AddComponent<Button>().onClick.AddListener(() => { Options.SetInt("cursor", pick); s.UpdateSlot(); });
            }
            s.UpdateSlot();
            return s;
        }

        public override void UpdateSlot()
        {
            int selected = Options.Int("cursor", 0);
            for (int i = 0; i < marks.Length; i++) if (marks[i] != null) marks[i].color = new Color(1f, 1f, 1f, i == selected ? 0.25f : 0f);
        }
    }

    public sealed class ValueSliderSlot : BaseOptionSlot
    {
        public Slider slider;
        public TMP_Text currentValueLabel;
        public float Step = 1f;
        public Action Changed;

        public static ValueSliderSlot Make(Transform parent, string label, string setting, float min, float max, float def, float step = 1f)
        {
            var v = UiLayout.Build("SliderSlot", parent);
            var s = v.gameObject.AddComponent<ValueSliderSlot>();
            s.Bind(v, 0, label, setting, min, max, def, step);
            return s;
        }

        public void Bind(UiView v, int n, string label, string setting, float min, float max, float def, float step = 1f)
        {
            Attach(v, n, label);
            Setting = setting; Default = def; Step = step;
            slider = v.Bind<Slider>("slider", n);
            currentValueLabel = v.Bind<TMP_Text>("currentValueLabel", n);
            if (slider != null)
            {
                slider.wholeNumbers = step >= 1f;
                slider.minValue = min; slider.maxValue = max;
                slider.onValueChanged.AddListener(x =>
                {
                    Options.SetFloat(Setting, Mathf.Round(x / Step) * Step);
                    ShowValue();
                    if (Changed != null) Changed();
                });
            }
            UpdateSlot();
        }

        private void ShowValue()
        {
            float x = Options.Float(Setting, Default);
            if (currentValueLabel != null) currentValueLabel.text = Step < 1f ? x.ToString("0.0") : Mathf.RoundToInt(x).ToString();
        }

        public override void UpdateSlot()
        {
            if (slider != null) slider.SetValueWithoutNotify(Options.Float(Setting, Default));
            ShowValue();
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
