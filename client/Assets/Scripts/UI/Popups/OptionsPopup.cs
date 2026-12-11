using System;
using System.Collections.Generic;
using ExaltedSanctum.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ExaltedSanctum.UI
{
    public sealed class OptionsPopup : Popup
    {
        public const string Layout = "OptionsScreen";

        public Button resetToDefaultsButton;
        public GameObject changeKeyBackground;
        public TMP_Text changeKeyLabel;
        public Toggle controlsToggleButton, gamePlayToggleButton, videoToggleButton, soundToggleButton;
        public GameObject controlsView, gamePlayView, videoView, soundView;
        public Transform controlsContainer, gamePlayContainer, videoContainer, soundContainer;

        private readonly List<BaseOptionSlot>[] slots = { new List<BaseOptionSlot>(), new List<BaseOptionSlot>(), new List<BaseOptionSlot>(), new List<BaseOptionSlot>() };
        private Toggle[] tabs;
        private GameObject[] views;
        private OptionSlot listening;
        private int shownTab;

        public static Func<bool> CanGiveItems;

        public static OptionsPopup Open()
        {
            return CanvasUi.Instance != null ? CanvasUi.Instance.Show<OptionsPopup>(Layout) : null;
        }

        protected override void Bind()
        {
            var v = View;
            resetToDefaultsButton = v.Bind<Button>("resetToDefaultsButton");
            changeKeyBackground = v.BindObject("changeKeyBackground");
            changeKeyLabel = v.Bind<TMP_Text>("changeKeyLabel");
            controlsToggleButton = v.Bind<Toggle>("controlsToggleButton"); gamePlayToggleButton = v.Bind<Toggle>("gamePlayToggleButton");
            videoToggleButton = v.Bind<Toggle>("videoToggleButton"); soundToggleButton = v.Bind<Toggle>("soundToggleButton");
            controlsView = v.BindObject("controlsView"); gamePlayView = v.BindObject("gamePlayView");
            videoView = v.BindObject("videoView"); soundView = v.BindObject("soundView");
            controlsContainer = v.BindObject("controlsContainer").transform; gamePlayContainer = v.BindObject("gamePlayContainer").transform;
            videoContainer = v.BindObject("videoContainer").transform; soundContainer = v.BindObject("soundContainer").transform;

            tabs = new[] { controlsToggleButton, gamePlayToggleButton, videoToggleButton, soundToggleButton };
            views = new[] { controlsView, gamePlayView, videoView, soundView };
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                if (tabs[i] != null) tabs[i].onValueChanged.AddListener(on => { if (on) ShowTab(tab); });
            }
            if (resetToDefaultsButton != null) resetToDefaultsButton.onClick.AddListener(ResetTab);

            rows = OptionRows.Build(() => CanGiveItems != null && CanGiveItems());
            Fill(0, controlsContainer); Fill(1, gamePlayContainer); Fill(2, videoContainer); BindSound();
        }

        protected override void OnShow()
        {
            listening = null;
            if (changeKeyBackground != null) changeKeyBackground.SetActive(false);
            foreach (var list in slots) foreach (var s in list) s.UpdateSlot();
            RefreshGreyed();
            ShowTab(shownTab);
        }

        protected override void OnClose() { listening = null; PlayerPrefs.Save(); }

        public void ShowTab(int tab)
        {
            shownTab = tab;
            RefreshGreyed();
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i] != null) views[i].SetActive(i == tab);
                if (tabs[i] != null) tabs[i].SetIsOnWithoutNotify(i == tab);
                var label = View.Bind<TMP_Text>("label", View.IndexOf(tabs[i].gameObject), "ChangeLabelColorInToggle");
                if (label != null)
                    label.color = UiLayout.Col(View.Field(i == tab ? "turnOnColor" : "turnOffColor", View.IndexOf(tabs[i].gameObject)), Color.white);
            }
        }

        private void ResetTab()
        {
            foreach (var s in slots[shownTab]) { s.ResetToDefault(); if (s.Setting != null) OptionRows.Apply(s.Setting); }
            PlayerPrefs.Save();
        }

        private List<OptionRow>[] rows;
        private readonly Dictionary<OptionRow, BaseOptionSlot> slotOf = new Dictionary<OptionRow, BaseOptionSlot>();

        private void Fill(int tab, Transform c)
        {
            var list = slots[tab];
            foreach (var r in rows[tab])
            {
                BaseOptionSlot s = null;
                switch (r.Kind)
                {
                    case RowKind.Header: s = CategoryNameSlot.Make(c, r.Label); break;
                    case RowKind.Key: { var k = Key(c, r.Label, r.Act); k.Greyed = r.Greyed; s = k; break; }
                    case RowKind.Toggle: s = ToggleOptionSlot.Make(c, r.Label, r.Name, r.Def > 0.5f, r.Invert); break;
                    case RowKind.Choice: { var d = DropdownOptionSlot.Make(c, r.Label, r.Name, r.Choices, (int)r.Def); d.Values = r.Values; d.Greyed = r.Greyed; d.Changed = () => RefreshGreyed(); d.UpdateSlot(); s = d; break; }
                    case RowKind.Slider: s = ValueSliderSlot.Make(c, r.Label, r.Name, r.Min, r.Max, r.Def, r.Step); break;
                    case RowKind.Cursors: s = CursorOptionSlot.Make(c); break;
                }
                if (s == null) continue;
                if (s.Greyed == null) { s.Greyed = r.Greyed; s.ApplyGreyed(); }
                list.Add(s);
                slotOf[r] = s;
                var name = r.Name;
                var toggle = s as ToggleOptionSlot; if (toggle != null) toggle.Changed = () => RefreshGreyed();
                var slider = s as ValueSliderSlot; if (slider != null) slider.Changed = () => OptionRows.Apply(name);
            }
        }

        private void RefreshGreyed()
        {
            foreach (var kv in slotOf)
            {
                kv.Value.UpdateSlot();
                if (kv.Key.Hidden != null) kv.Value.gameObject.SetActive(!kv.Key.Hidden());
            }
        }

        private void BindSound()
        {
            var list = slots[3];
            Slider(list, "masterVolumeSlot", "master", AudioManager.DefaultMaster).Changed = () => AfterChange("master");
            Slider(list, "musicVolumeSlot", "music", AudioManager.DefaultMusic);
            Slider(list, "soundsEffectsSlot", "sfx", AudioManager.DefaultSfx);
            var weapon = View.BindObject("weaponSoundsSlot");
            if (weapon != null)
            {
                var s = weapon.AddComponent<ToggleOptionSlot>();
                s.Bind(View, View.IndexOf(weapon), "Weapon Sounds", "weaponSounds", true);
                list.Add(s);
            }
        }

        private ValueSliderSlot Slider(List<BaseOptionSlot> list, string field, string setting, float def)
        {
            var go = View.BindObject(field);
            var s = go.AddComponent<ValueSliderSlot>();
            s.Bind(View, View.IndexOf(go), null, setting, 0, 100, def);
            list.Add(s);
            return s;
        }

        private OptionSlot Key(Transform c, string label, Act act) { return OptionSlot.Make(c, label, act, BeginRebind); }

        private static void AfterChange(string setting)
        {
            OptionRows.Apply(setting);
        }

        private void BeginRebind(OptionSlot slot)
        {
            listening = slot;
            if (changeKeyBackground != null) changeKeyBackground.SetActive(true);
            if (changeKeyLabel != null) changeKeyLabel.text = slot.optionName != null ? slot.optionName.text : "";
        }

        public override bool HandleEscape()
        {
            if (listening != null) { listening = null; changeKeyBackground.SetActive(false); return true; }
            return base.HandleEscape();
        }

        private static readonly KeyCode[] keys = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        private void Update()
        {
            if (listening == null) return;
            foreach (var k in keys)
            {
                if (k == KeyCode.None || k == KeyCode.Escape || k >= KeyCode.JoystickButton0) continue;
                if (!Input.GetKeyDown(k)) continue;
                Options.SetKey(listening.Act, k);
                foreach (var s in slots[0]) s.UpdateSlot();
                listening = null;
                changeKeyBackground.SetActive(false);
                break;
            }
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
