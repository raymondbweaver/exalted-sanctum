using System;
using UnityEngine;
using UnityEngine.UI;

namespace ExaltedSanctum.UI
{
    public abstract class Popup : MonoBehaviour
    {
        public int Priority;
        public bool forceCloseAllPopups, blockInteraction = true, dynamicPosition, fullScreenPopup, activeFade = true, closesOnDeath, allowChat;
        public Button closeButton;
        public object data;

        public event Action<Popup> Closed;
        public UiView View { get; private set; }
        public bool IsOpen { get; private set; }

        internal void Attach(UiView view)
        {
            View = view;
            int i; bool b(string k, bool d) { var v = view.Field(k); return v == null ? d : v == "1"; }
            if (int.TryParse(view.Field("Priority"), out i)) Priority = i;
            forceCloseAllPopups = b("forceCloseAllPopups", false); blockInteraction = b("blockInteraction", true);
            dynamicPosition = b("dynamicPosition", false); fullScreenPopup = b("fullScreenPopup", false);
            activeFade = b("activeFade", true); closesOnDeath = b("closesOnDeath", false); allowChat = b("allowChat", false);
            closeButton = view.Bind<Button>("closeButton");
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            Bind();
        }

        protected abstract void Bind();

        protected virtual void OnShow() { }

        protected virtual void OnClose() { }

        public virtual bool HandleEscape() { Close(); return true; }

        internal void Show(object with)
        {
            data = with;
            IsOpen = true;
            gameObject.SetActive(true);
            OnShow();
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OnClose();
            gameObject.SetActive(false);
            if (Closed != null) Closed(this);
        }
    }

    public abstract class Panel : MonoBehaviour
    {
        public bool notifyAboutShow, allowScrollMiniMap, closeAfterClick, updateScrollProperties;
        public RectTransform content;
        public UiView View { get; private set; }
        public static bool IsActive { get; private set; }

        public void Attach(UiView view) { View = view; Init(); }
        public virtual void Init() { }
        public virtual void SetData(object model) { Refresh(model); }
        public virtual void Refresh(object model) { }
        public virtual void Show() { gameObject.SetActive(true); IsActive = true; }
        public virtual void Hide() { gameObject.SetActive(false); IsActive = false; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
