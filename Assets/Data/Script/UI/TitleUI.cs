using DG.Tweening;
using Modules.MessageSystem;
using UnityEngine;
using UnityEngine.UI;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace Contra.UI
{
    /// <summary>
    /// Only the solo page participates in navigation. Keep the other scene
    /// pages inactive so their SelectLists cannot consume the same inputs.
    /// </summary>
    public class TitleUI : MonoBehaviour
    {
        private static readonly WindowStrikeGameMode[] Modes =
        {
            WindowStrikeGameMode.Hard,
            WindowStrikeGameMode.Classic,
            WindowStrikeGameMode.Cheat
        };

        private static readonly Color Accent = new Color32(255, 218, 92, 255);

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private Button _settings;
        private Text _pauseStatus;
#endif

        private void Start()
        {
            MessageManager.Inst.Regist("Title");
            UIInput.Inst.Enable = false;
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }

            // A replay passes through Title only to reset the local host.
            if (GameManager.Inst.ConsumeWindowStrikeReplayRequest())
            {
                DOVirtual.DelayedCall(0.15f, () => GameManager.Inst.StartWindowStrikeSinglePlayer())
                    .SetLink(gameObject);
                return;
            }

            var page = transform.Find("Page0") as RectTransform;
            var list = page?.Find("SelectList")?.GetComponent<SelectList>();
            if (list == null)
            {
                Debug.LogError("WindowStrike title is missing Page0/SelectList.");
                return;
            }

            ConfigureModeOptions(page, list);
            page.gameObject.SetActive(true);
            page.anchoredPosition = Vector2.right * GetComponent<RectTransform>().rect.width;
            page.DOAnchorPosX(0f, 0.35f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    UIInput.Inst.Enable = true;
                    SoundManager.Inst.Play(SoundManager.SoundType.BGM, "Title", false);
                });
        }

        private void ConfigureModeOptions(RectTransform page, SelectList list)
        {
            // Title.unity uses a 256 x 240 expanding canvas and a fixed 8 x 8
            // bitmap font. Keep both columns inside that minimum canvas.
            var icon = page.Find("Icon").GetComponent<Image>();
            icon.rectTransform.anchoredPosition = new Vector2(0f, 70f);
            icon.raycastTarget = false;
            var portrait = page.Find("Pic").GetComponent<Image>();
            portrait.rectTransform.anchoredPosition = new Vector2(75f, -14f);
            portrait.raycastTarget = false;
            portrait.gameObject.SetActive(true);

            var rows = list.GetComponent<RectTransform>();
            rows.sizeDelta = new Vector2(144f, 80f);
            rows.anchoredPosition = new Vector2(-47f, -14f);
            var heading = rows.Find("Description").GetComponent<Text>();
            heading.text = "SINGLE PLAYER";
            heading.color = Accent;
            heading.raycastTarget = false;

            var cursor = rows.Find("Cursor").GetComponent<Image>();
            cursor.raycastTarget = false;
            cursor.gameObject.SetActive(true);

            var row = 0;
            foreach (Transform child in rows)
            {
                if (child.name != "Text" || row >= Modes.Length)
                    continue;

                var index = row++;
                var rules = WindowStrikeModeRules.For(Modes[index]);
                var lives = rules.HasUnlimitedLives
                    ? "INFINITE"
                    : rules.TotalLives == 1 ? "1 LIFE" : $"{rules.TotalLives} LIVES";

                // The first three cells leave space for the selection cursor.
                var text = child.GetComponent<Text>();
                text.text = $"   {rules.DisplayName,-7}{lives,8}";
                text.color = Color.white;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                var button = MakeButton(text);
                button.onClick.AddListener(() =>
                {
                    if (UIInput.Inst.Enable)
                    {
                        list.PointTo(index);
                        _OnSelectListSelected(index);
                    }
                });
            }

            CreateLabel(page, heading.font, "Controls", "W/S J PLAY  ESC PAUSE F10 QUIT", -64f);
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            ConfigurePauseSettings(page, heading.font);
#endif
        }

        private static Button MakeButton(Graphic target)
        {
            target.raycastTarget = true;
            var button = target.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            // SelectList and UIInput own navigation and submit. UGUI handles
            // pointer clicks only, avoiding a second submit from a stale row.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = Accent;
            colors.pressedColor = new Color32(255, 164, 80, 255);
            button.colors = colors;
            return button;
        }

        private static Text CreateLabel(
            Transform parent, Font font, string name, string caption, float y)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text))
                .GetComponent<Text>();
            label.transform.SetParent(parent, false);
            label.rectTransform.sizeDelta = new Vector2(240f, 18f);
            label.rectTransform.anchoredPosition = new Vector2(0f, y);
            label.font = font;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            label.text = caption;
            return label;
        }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        private void ConfigurePauseSettings(Transform page, Font font)
        {
            var settings = new GameObject("AutoPause", typeof(RectTransform), typeof(Image))
                .GetComponent<Image>();
            settings.transform.SetParent(page, false);
            settings.rectTransform.anchoredPosition = new Vector2(0f, -85f);
            settings.rectTransform.sizeDelta = new Vector2(200f, 20f);
            settings.color = new Color32(46, 53, 75, 255);
            _settings = MakeButton(settings);
            CreateLabel(settings.transform, font, "Label", "O  AUTO PAUSE SETTINGS", 0f);
            _settings.onClick.AddListener(OpenPauseSettings);
            UIInput.Inst.OnSettings.AddListener(OpenPauseSettings);

            _pauseStatus = CreateLabel(page, font, "PauseStatus", "", -104f);
            RefreshPauseStatus();
        }

        private void OpenPauseSettings()
        {
            if (!UIInput.Inst.Enable || !_settings.isActiveAndEnabled)
                return;

            // Only an explicit request should prompt for Accessibility.
            if (!MacOsTextInputFocusDetector.RequestAuthorizationIfNeeded())
            {
                Application.OpenURL(
                    "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility");
            }
            RefreshPauseStatus();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused && _settings != null)
                RefreshPauseStatus();
        }

        private void RefreshPauseStatus()
        {
            var authorized = MacOsTextInputFocusDetector.IsAuthorized();
            _settings.gameObject.SetActive(!authorized);
            _pauseStatus.text = authorized ? "AUTO PAUSE ON" : "ESC ONLY  NO TEXT IS READ";
            _pauseStatus.color = authorized ? Accent : new Color32(177, 190, 212, 255);
        }
#endif

        // Bound to SelectList.OnSelected in Title.unity.
        public void _OnSelectListSelected(int index)
        {
            if (!UIInput.Inst.Enable || index < 0 || index >= Modes.Length)
                return;

            UIInput.Inst.Enable = false;
            var mode = Modes[index];
            GameManager.Inst.StartWindowStrikeSinglePlayer(mode);
            Debug.Log($"WindowStrike mode selected: {mode}.");
        }

        private void OnDestroy()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (UIInput.Inst != null)
                UIInput.Inst.OnSettings.RemoveListener(OpenPauseSettings);
#endif
            if (MessageManager.Inst != null)
                MessageManager.Inst.UnRegist("Title");
        }
    }
}
