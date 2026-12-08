using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ExaltedSanctum.UI
{
    public sealed class CanvasUi : MonoBehaviour
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(800f, 600f);
        public const float MatchHeight = 1f;

        public const int PopupOrder = 100, TooltipOrder = 201;

        private static bool? canvasEnabled;
        public static bool Enabled
        {
            get
            {
                if (canvasEnabled == null) canvasEnabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-canvasui") >= 0;
                return canvasEnabled.Value;
            }
        }

        public static CanvasUi Instance { get; private set; }

        public static bool BlocksGame
        {
            get { return Instance != null && (Instance.Top != null && Instance.Top.blockInteraction || Time.frameCount == Instance.escapeFrame); }
        }
        private int escapeFrame = -1;

        public static bool HidesImmediateUi { get { return Instance != null && Instance.Top != null && Instance.Top.fullScreenPopup; } }

        public Canvas PopupCanvas { get; private set; }
        public Canvas TooltipCanvas { get; private set; }
        private RectTransform popupContainer;
        private GameObject popupFade;
        private readonly List<Popup> stack = new List<Popup>();
        private readonly Dictionary<Type, Popup> built = new Dictionary<Type, Popup>();

        public Popup Top { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (!Enabled || Instance != null) return;
            var go = new GameObject("CanvasUi");
            DontDestroyOnLoad(go);
            go.AddComponent<CanvasUi>();
        }

        private void Awake()
        {
            Instance = this;
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                es.transform.SetParent(transform, false);
            }
            PopupCanvas = MakeCanvas("Popup Manager Canvas", PopupOrder);
            popupContainer = Stretch(new GameObject("PopupContainer", typeof(RectTransform)), PopupCanvas.transform);
            popupFade = new GameObject("PopupFade", typeof(RectTransform), typeof(Image));
            Stretch(popupFade, popupContainer);
            var fade = popupFade.GetComponent<Image>();
            fade.sprite = UiAtlas.Get("pixel");
            fade.color = new Color32(0, 0, 0, 0x7d);
            popupFade.SetActive(false);
            TooltipCanvas = MakeCanvas("Tooltip Canvas", TooltipOrder);
        }

        public Canvas MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = MatchHeight;
            scaler.referencePixelsPerUnit = 100f;
            return canvas;
        }

        private static RectTransform Stretch(GameObject go, Transform parent)
        {
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero; rt.anchoredPosition = Vector2.zero;
            go.layer = 5;
            return rt;
        }

        public T Show<T>(string layout, object with = null) where T : Popup
        {
            Popup p;
            if (!built.TryGetValue(typeof(T), out p) || p == null)
            {
                var view = UiLayout.Build(layout, popupContainer);
                if (view == null) return null;
                p = view.gameObject.AddComponent<T>();
                p.Attach(view);
                p.Closed += OnClosed;
                built[typeof(T)] = p;
            }
            if (p.forceCloseAllPopups) CloseAll();
            stack.Remove(p);
            stack.Add(p);
            p.transform.SetAsLastSibling();
            p.Show(with);
            Restack();
            return (T)p;
        }

        public void CloseAll()
        {
            for (int i = stack.Count - 1; i >= 0; i--) stack[i].Close();
        }

        private void OnClosed(Popup p)
        {
            stack.Remove(p);
            Restack();
        }

        private void Restack()
        {
            var top = Top;
            popupFade.SetActive(top != null && top.activeFade);
            if (top != null && top.activeFade) popupFade.transform.SetSiblingIndex(Mathf.Max(0, top.transform.GetSiblingIndex()));
            if (top != null) top.transform.SetAsLastSibling();
        }

        private void Update()
        {
            if (Top != null && Input.GetKeyDown(KeyCode.Escape)) { escapeFrame = Time.frameCount; Top.HandleEscape(); }
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
