using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExaltedSanctum.UI
{
    public static class UiLayout
    {
        private static readonly Dictionary<string, string[]> cache = new Dictionary<string, string[]>();
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static TMP_FontAsset fontAsset;
        private const string FontFolder = "Fonts & Materials/";

        public static TMP_FontAsset FontAsset { get { if (fontAsset == null) fontAsset = Resources.Load<TMP_FontAsset>(FontFolder + "ChronoType SDF"); return fontAsset; } }

        public static Material FontMaterial(string reference)
        {
            string name = reference != null ? reference.Substring(reference.IndexOf(':') + 1) : null;
            if (name == null || name == "ChronoType SDF Material") return null;
            Material m;
            if (!materials.TryGetValue(name, out m))
            {
                materials[name] = m = Resources.Load<Material>(FontFolder + name);
                if (m == null) Debug.LogWarning("No TMP material " + name);
            }
            return m;
        }

        public static UiView Build(string name, Transform parent)
        {
            string[] lines;
            if (!cache.TryGetValue(name, out lines))
            {
                var asset = Resources.Load<TextAsset>("Layouts/" + name.Replace(" ", ""));
                if (asset == null) { Debug.LogWarning("No UI layout " + name); return null; }
                lines = asset.text.Split('\n');
                cache[name] = lines;
            }
            return new Builder().Run(name, lines, parent);
        }

        private sealed class Builder
        {
            private readonly List<GameObject> nodes = new List<GameObject>();
            private readonly List<bool> active = new List<bool>();
            private readonly List<Action> links = new List<Action>();
            private UiView view;

            public UiView Run(string name, string[] lines, Transform parent)
            {
                foreach (var raw in lines)
                {
                    var p = raw.TrimEnd('\r').Split('\t');
                    if (p[0] != "N") continue;
                    var go = new GameObject(Unescape(p[3]), typeof(RectTransform));
                    int up = int.Parse(p[2]);
                    go.transform.SetParent(up < 0 ? parent : nodes[up].transform, false);
                    var rt = (RectTransform)go.transform;
                    var a = Floats(p[5]);
                    rt.anchorMin = new Vector2(a[0], a[1]); rt.anchorMax = new Vector2(a[2], a[3]);
                    rt.pivot = V2(p[6]); rt.sizeDelta = V2(p[7]); rt.anchoredPosition = V2(p[8]);
                    var s = V2(p[9]); rt.localScale = new Vector3(s.x, s.y, 1f);
                    if (p.Length > 10) rt.localEulerAngles = new Vector3(0f, 0f, float.Parse(p[10], CultureInfo.InvariantCulture));
                    go.layer = parent != null ? parent.gameObject.layer : 5;
                    nodes.Add(go);
                    active.Add(p[4] == "1");
                    if (up < 0) { view = go.AddComponent<UiView>(); view.LayoutName = name; }
                }
                if (view == null) return null;
                view.Nodes = nodes.ToArray();
                int node = -1;
                foreach (var raw in lines)
                {
                    var p = raw.TrimEnd('\r').Split('\t');
                    if (p[0] == "N") { node = int.Parse(p[1]); continue; }
                    if (node < 0 || (p[0] != "C" && p[0] != "B")) continue;
                    var f = new Dictionary<string, string>();
                    for (int i = 2; i < p.Length; i++) { int eq = p[i].IndexOf('='); if (eq > 0) f[p[i].Substring(0, eq)] = p[i].Substring(eq + 1); }
                    if (p[0] == "C") AddComponent(nodes[node], p[1], f);
                    else AddScript(node, p[1], f);
                }
                foreach (var link in links) link();
                for (int i = nodes.Count - 1; i >= 0; i--) if (!active[i]) nodes[i].SetActive(false);
                return view;
            }

            private void AddScript(int node, string cls, Dictionary<string, string> f)
            {
                view.AddBinds(node, cls, f);
                if (cls == "UI.Buttons.BaseButton") AddComponent(nodes[node], "Button", f);
            }

            private void AddComponent(GameObject go, string kind, Dictionary<string, string> f)
            {
                switch (kind)
                {
                    case "Image":
                    {
                        var img = go.AddComponent<Image>();
                        string sprite = Get(f, "Sprite");
                        if (sprite != null && sprite.StartsWith("sprite:")) img.sprite = UiAtlas.Get(sprite.Substring(7));
                        img.color = Col(Get(f, "Color"), Color.white);
                        img.type = (Image.Type)Int(f, "Type", 0);
                        img.preserveAspect = Int(f, "PreserveAspect", 0) == 1;
                        img.fillCenter = Int(f, "FillCenter", 1) == 1;
                        img.fillMethod = (Image.FillMethod)Int(f, "FillMethod", 4);
                        img.fillAmount = Flt(f, "FillAmount", 1f);
                        img.fillOrigin = Int(f, "FillOrigin", 0);
                        img.fillClockwise = Int(f, "FillClockwise", 1) == 1;
                        img.pixelsPerUnitMultiplier = Flt(f, "PixelsPerUnitMultiplier", 1f);
                        img.raycastTarget = Int(f, "RaycastTarget", 1) == 1;
                        if (sprite != null && img.sprite == null) links.Add(() => { if (img.GetComponent<Mask>() == null) img.enabled = false; });
                        break;
                    }
                    case "TextMeshProUGUI": AddText(go, f); break;
                    case "HorizontalLayoutGroup": Group(go.AddComponent<HorizontalLayoutGroup>(), f); break;
                    case "VerticalLayoutGroup": Group(go.AddComponent<VerticalLayoutGroup>(), f); break;
                    case "GridLayoutGroup":
                    {
                        var g = go.AddComponent<GridLayoutGroup>();
                        g.padding = Pad(Get(f, "Padding")); g.childAlignment = (TextAnchor)Int(f, "ChildAlignment", 0);
                        g.cellSize = V2(Get(f, "CellSize") ?? "100,100"); g.spacing = V2(Get(f, "Spacing") ?? "0,0");
                        g.startCorner = (GridLayoutGroup.Corner)Int(f, "StartCorner", 0); g.startAxis = (GridLayoutGroup.Axis)Int(f, "StartAxis", 0);
                        g.constraint = (GridLayoutGroup.Constraint)Int(f, "Constraint", 0); g.constraintCount = Math.Max(1, Int(f, "ConstraintCount", 1));
                        break;
                    }
                    case "ContentSizeFitter":
                    {
                        var c = go.AddComponent<ContentSizeFitter>();
                        c.horizontalFit = (ContentSizeFitter.FitMode)Int(f, "HorizontalFit", 0); c.verticalFit = (ContentSizeFitter.FitMode)Int(f, "VerticalFit", 0);
                        break;
                    }
                    case "LayoutElement":
                    {
                        var e = go.AddComponent<LayoutElement>();
                        e.ignoreLayout = Int(f, "IgnoreLayout", 0) == 1;
                        e.minWidth = Flt(f, "MinWidth", -1); e.minHeight = Flt(f, "MinHeight", -1);
                        e.preferredWidth = Flt(f, "PreferredWidth", -1); e.preferredHeight = Flt(f, "PreferredHeight", -1);
                        e.flexibleWidth = Flt(f, "FlexibleWidth", -1); e.flexibleHeight = Flt(f, "FlexibleHeight", -1);
                        e.layoutPriority = Int(f, "LayoutPriority", 1);
                        break;
                    }
                    case "AspectRatioFitter":
                    {
                        var a = go.AddComponent<AspectRatioFitter>();
                        a.aspectMode = (AspectRatioFitter.AspectMode)Int(f, "AspectMode", 0); a.aspectRatio = Flt(f, "AspectRatio", 1);
                        break;
                    }
                    case "Mask": go.AddComponent<Mask>().showMaskGraphic = Int(f, "ShowMaskGraphic", 1) == 1; break;
                    case "RectMask2D": go.AddComponent<RectMask2D>(); break;
                    case "CanvasGroup":
                    {
                        var g = go.AddComponent<CanvasGroup>();
                        g.alpha = Flt(f, "Alpha", 1); g.interactable = Int(f, "Interactable", 1) == 1; g.blocksRaycasts = Int(f, "BlocksRaycasts", 1) == 1;
                        g.ignoreParentGroups = Int(f, "IgnoreParentGroups", 0) == 1;
                        break;
                    }
                    case "Outline": case "Shadow":
                    {
                        var s = kind == "Outline" ? go.AddComponent<Outline>() : go.AddComponent<Shadow>();
                        s.effectColor = Col(Get(f, "EffectColor"), Color.black); s.effectDistance = V2(Get(f, "EffectDistance") ?? "1,-1");
                        s.useGraphicAlpha = Int(f, "UseGraphicAlpha", 1) == 1;
                        break;
                    }
                    case "Gradient":
                    {
                        var g = go.AddComponent<UiGradient>();
                        g.Horizontal = Int(f, "_gradientDir", 0) == 1;
                        g.First = Col(Get(f, "_vertex1"), Color.white); g.Second = Col(Get(f, "_vertex2"), Color.white);
                        break;
                    }
                    case "Button": Selectable(go.GetComponent<Button>() ?? go.AddComponent<Button>(), f); break;
                    case "Toggle":
                    {
                        var t = go.AddComponent<Toggle>();
                        Selectable(t, f);
                        t.toggleTransition = (Toggle.ToggleTransition)Int(f, "toggleTransition", 1);
                        t.isOn = Int(f, "IsOn", 1) == 1;
                        Link<Graphic>(Get(f, "graphic"), g => { t.graphic = g; t.isOn = t.isOn; });
                        Link<ToggleGroup>(Get(f, "Group"), g => t.group = g);
                        break;
                    }
                    case "ToggleGroup": go.AddComponent<ToggleGroup>().allowSwitchOff = Int(f, "AllowSwitchOff", 0) == 1; break;
                    case "Slider":
                    {
                        var s = go.AddComponent<Slider>();
                        Selectable(s, f);
                        s.direction = (Slider.Direction)Int(f, "Direction", 0);
                        s.minValue = Flt(f, "MinValue", 0); s.maxValue = Flt(f, "MaxValue", 1); s.wholeNumbers = Int(f, "WholeNumbers", 0) == 1;
                        float value = Flt(f, "Value", 0);
                        Link<RectTransform>(Get(f, "FillRect"), r => s.fillRect = r);
                        Link<RectTransform>(Get(f, "HandleRect"), r => { s.handleRect = r; s.SetValueWithoutNotify(value); });
                        break;
                    }
                    case "Scrollbar":
                    {
                        var s = go.AddComponent<Scrollbar>();
                        Selectable(s, f);
                        s.direction = (Scrollbar.Direction)Int(f, "Direction", 0);
                        s.size = Flt(f, "Size", 0.2f); s.numberOfSteps = Int(f, "NumberOfSteps", 0);
                        Link<RectTransform>(Get(f, "HandleRect"), r => s.handleRect = r);
                        break;
                    }
                    case "ScrollRect":
                    {
                        var s = go.AddComponent<ScrollRect>();
                        s.horizontal = Int(f, "Horizontal", 0) == 1; s.vertical = Int(f, "Vertical", 1) == 1;
                        s.movementType = (ScrollRect.MovementType)Int(f, "MovementType", 1);
                        s.elasticity = Flt(f, "Elasticity", 0.1f); s.inertia = Int(f, "Inertia", 1) == 1;
                        s.decelerationRate = Flt(f, "DecelerationRate", 0.135f);
                        s.scrollSensitivity = Flt(f, "ScrollSensitivity", 1) * 30f;
                        s.horizontalScrollbarVisibility = (ScrollRect.ScrollbarVisibility)Int(f, "HorizontalScrollbarVisibility", 0);
                        s.verticalScrollbarVisibility = (ScrollRect.ScrollbarVisibility)Int(f, "VerticalScrollbarVisibility", 0);
                        s.horizontalScrollbarSpacing = Flt(f, "HorizontalScrollbarSpacing", 0); s.verticalScrollbarSpacing = Flt(f, "VerticalScrollbarSpacing", 0);
                        Link<RectTransform>(Get(f, "Content"), r => s.content = r);
                        Link<RectTransform>(Get(f, "Viewport"), r => s.viewport = r);
                        Link<Scrollbar>(Get(f, "VerticalScrollbar"), b => s.verticalScrollbar = b);
                        Link<Scrollbar>(Get(f, "HorizontalScrollbar"), b => s.horizontalScrollbar = b);
                        break;
                    }
                }
            }

            private void AddText(GameObject go, Dictionary<string, string> f)
            {
                var t = go.AddComponent<TextMeshProUGUI>();
                t.font = FontAsset;
                var m = FontMaterial(Get(f, "sharedMaterial"));
                if (m != null) t.fontSharedMaterial = m;
                t.text = Unescape(Get(f, "text") ?? "");
                float size = Flt(f, "fontSize", 14);
                t.fontSize = size;
                t.color = Col(Get(f, "fontColor"), Color.white);
                t.fontStyle = (FontStyles)Int(f, "fontStyle", 0);
                t.raycastTarget = Int(f, "RaycastTarget", 1) == 1;
                t.richText = true;
                t.enableAutoSizing = Int(f, "enableAutoSizing", 0) == 1;
                t.fontSizeMin = Flt(f, "fontSizeMin", 10); t.fontSizeMax = Flt(f, "fontSizeMax", size);
                t.textWrappingMode = (TextWrappingModes)Int(f, "TextWrappingMode", Int(f, "enableWordWrapping", 1));
                t.overflowMode = (TextOverflowModes)Int(f, "overflowMode", 0);
                t.horizontalAlignment = (HorizontalAlignmentOptions)Int(f, "HorizontalAlignment", 1);
                t.verticalAlignment = (VerticalAlignmentOptions)Int(f, "VerticalAlignment", 256);
                t.characterSpacing = Flt(f, "characterSpacing", 0); t.lineSpacing = Flt(f, "lineSpacing", 0);
                var mg = Floats(Get(f, "margin") ?? "0,0,0,0");
                if (mg.Length == 4) t.margin = new Vector4(mg[0], mg[1], mg[2], mg[3]);
            }

            private static void Group(HorizontalOrVerticalLayoutGroup g, Dictionary<string, string> f)
            {
                g.padding = Pad(Get(f, "Padding"));
                g.spacing = Flt(f, "Spacing", 0);
                g.childAlignment = (TextAnchor)Int(f, "ChildAlignment", 0);
                g.childControlWidth = Int(f, "ChildControlWidth", 1) == 1; g.childControlHeight = Int(f, "ChildControlHeight", 1) == 1;
                g.childForceExpandWidth = Int(f, "ChildForceExpandWidth", 1) == 1; g.childForceExpandHeight = Int(f, "ChildForceExpandHeight", 1) == 1;
                g.childScaleWidth = Int(f, "ChildScaleWidth", 0) == 1; g.childScaleHeight = Int(f, "ChildScaleHeight", 0) == 1;
                g.reverseArrangement = Int(f, "ReverseArrangement", 0) == 1;
            }

            private void Selectable(Selectable s, Dictionary<string, string> f)
            {
                s.transition = (Selectable.Transition)Int(f, "Transition", 1);
                var c = ColorBlock.defaultColorBlock;
                c.normalColor = Col(Get(f, "Colors.NormalColor"), c.normalColor); c.highlightedColor = Col(Get(f, "Colors.HighlightedColor"), c.highlightedColor);
                c.pressedColor = Col(Get(f, "Colors.PressedColor"), c.pressedColor); c.selectedColor = Col(Get(f, "Colors.SelectedColor"), c.selectedColor);
                c.disabledColor = Col(Get(f, "Colors.DisabledColor"), c.disabledColor);
                c.colorMultiplier = Flt(f, "Colors.ColorMultiplier", 1); c.fadeDuration = Flt(f, "Colors.FadeDuration", 0.1f);
                s.colors = c;
                s.interactable = Int(f, "Interactable", 1) == 1;
                s.navigation = new Navigation { mode = Navigation.Mode.None };
                Link<Graphic>(Get(f, "TargetGraphic"), g => s.targetGraphic = g);
                var hover = s.transform.Find("Hover");
                if (hover != null) s.gameObject.AddComponent<UiHoverFrame>().Frame = hover.gameObject;
            }

            private void Link<T>(string r, Action<T> set) where T : Component
            {
                if (r == null || r[0] != '@') return;
                links.Add(() =>
                {
                    int colon = r.IndexOf(':');
                    int i = int.Parse(colon > 0 ? r.Substring(1, colon - 1) : r.Substring(1));
                    var c = i < nodes.Count ? nodes[i].GetComponent<T>() : null;
                    if (c != null) set(c);
                });
            }
        }

        internal static string Get(Dictionary<string, string> f, string k) { string v; return f.TryGetValue(k, out v) && v.Length > 0 ? v : null; }
        private static float Flt(Dictionary<string, string> f, string k, float d) { var v = Get(f, k); float x; return v != null && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out x) ? x : d; }
        private static int Int(Dictionary<string, string> f, string k, int d) { return Mathf.RoundToInt(Flt(f, k, d)); }
        private static float[] Floats(string s) { var p = s.Split(','); var r = new float[p.Length]; for (int i = 0; i < p.Length; i++) r[i] = float.Parse(p[i], CultureInfo.InvariantCulture); return r; }
        private static Vector2 V2(string s) { var r = Floats(s); return new Vector2(r[0], r.Length > 1 ? r[1] : 0f); }
        private static RectOffset Pad(string s) { if (s == null) return new RectOffset(); var r = Floats(s); return new RectOffset((int)r[0], (int)r[1], (int)r[2], (int)r[3]); }
        internal static Color Col(string s, Color d)
        {
            if (s == null || s[0] != '#' || s.Length < 9) return d;
            uint v = uint.Parse(s.Substring(1, 8), NumberStyles.HexNumber);
            return new Color32((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);
        }
        internal static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var b = new System.Text.StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] != '\\' || i + 1 == s.Length) { b.Append(s[i]); continue; }
                char c = s[++i];
                b.Append(c == 't' ? '\t' : c == 'n' ? '\n' : c);
            }
            return b.ToString();
        }
    }

    public sealed class UiView : MonoBehaviour
    {
        public string LayoutName;
        public GameObject[] Nodes;
        private readonly List<KeyValuePair<int, KeyValuePair<string, Dictionary<string, string>>>> binds =
            new List<KeyValuePair<int, KeyValuePair<string, Dictionary<string, string>>>>();

        internal void AddBinds(int node, string cls, Dictionary<string, string> fields)
        {
            binds.Add(new KeyValuePair<int, KeyValuePair<string, Dictionary<string, string>>>(node, new KeyValuePair<string, Dictionary<string, string>>(cls, fields)));
        }

        public string Field(string name, int node = 0, string cls = null)
        {
            foreach (var b in binds)
            {
                if (b.Key != node || (cls != null && !b.Value.Key.EndsWith(cls))) continue;
                var v = UiLayout.Get(b.Value.Value, name);
                if (v != null) return v;
            }
            return null;
        }

        public GameObject BindObject(string field, int node = 0, string cls = null)
        {
            var r = Field(field, node, cls);
            if (r == null || r[0] != '@') return null;
            int colon = r.IndexOf(':');
            int i = int.Parse(colon > 0 ? r.Substring(1, colon - 1) : r.Substring(1));
            return i < Nodes.Length ? Nodes[i] : null;
        }

        public T Bind<T>(string field, int node = 0, string cls = null) where T : Component
        {
            var go = BindObject(field, node, cls);
            return go != null ? go.GetComponent<T>() : null;
        }

        public GameObject Find(string name)
        {
            foreach (var n in Nodes) if (n.name == name) return n;
            return null;
        }

        public int IndexOf(GameObject go) { return Array.IndexOf(Nodes, go); }
    }

    public sealed class UiHoverFrame : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject Frame;
        public void OnPointerEnter(PointerEventData e) { if (Frame != null) Frame.SetActive(true); }
        public void OnPointerExit(PointerEventData e) { if (Frame != null) Frame.SetActive(false); }
        private void OnDisable() { if (Frame != null) Frame.SetActive(false); }
    }

    public sealed class UiGradient : BaseMeshEffect
    {
        public bool Horizontal;
        public Color First = Color.white, Second = Color.white;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float k = Horizontal ? v.position.x : v.position.y;
                min = Mathf.Min(min, k); max = Mathf.Max(max, k);
            }
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float k = Mathf.InverseLerp(min, max, Horizontal ? v.position.x : v.position.y);
                var c = Color.Lerp(Horizontal ? First : Second, Horizontal ? Second : First, k);
                v.color = (Color32)((Color)v.color * c);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
