using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using Modules.MessageSystem;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace Contra.UI
{
    /// <summary>
    /// WindowStrike's title screen. The upstream multiplayer pages stay in the
    /// scene as reference assets, but the product exposes three local solo
    /// modes only.
    /// </summary>
    public class TitleUI : MonoBehaviour
    {
        private readonly List<GameObject> _pages = new List<GameObject>();

        private int _activePageIndex;
        private GameObject _accessibilityNotice;
        private bool _replayAfterInputSetup;

        public int ActivePageIndex
        {
            get => _activePageIndex;
            set
            {
                if (_activePageIndex == value || value < 0 || value >= _pages.Count)
                {
                    return;
                }

                _pages[_activePageIndex].SetActive(false);
                _pages[value].SetActive(true);
                _activePageIndex = value;
            }
        }

        private void Start()
        {
            MessageManager.Inst.Regist("Title");

            for (var index = 0; index < transform.childCount; index++)
            {
                var page = transform.GetChild(index).gameObject;
                _pages.Add(page);
                page.SetActive(false);
            }

            UIInput.Inst.Enable = false;

            // "Play Again" keeps the mode selected for the completed run and
            // returns through Title only so the upstream network/FSM lifecycle
            // can cleanly create a fresh local host.
            var replayRequested =
                Contra.GameManager.Inst.ConsumeWindowStrikeReplayRequest();
            var textInputDetectionReady =
                EnsureMacOsTextInputAuthorization();
            if (replayRequested && textInputDetectionReady)
            {
                DOVirtual.DelayedCall(
                    0.15f,
                    () => Contra.GameManager.Inst.StartWindowStrikeSinglePlayer());
                return;
            }

            _replayAfterInputSetup = replayRequested;
            ShowModeSelection();
        }

        private void Update()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_accessibilityNotice == null
                || !MacOsTextInputFocusDetector.IsAuthorized())
            {
                return;
            }

            CompleteInputSetup();
#endif
        }

        private void ShowModeSelection()
        {
            if (_pages.Count == 0)
            {
                Debug.LogError("WindowStrike title has no mode-selection page.");
                return;
            }

            _activePageIndex = 0;
            var page = _pages[0];
            ConfigureModeOptions(page);
            page.SetActive(true);

            var pageRect = page.GetComponent<RectTransform>();
            pageRect.anchoredPosition = Vector2.right * GetComponent<RectTransform>().rect.width;
            pageRect.DOAnchorPosX(0, 0.6f).SetEase(Ease.OutCubic).onComplete = () =>
            {
                var picture = transform.Find("Page0/Pic");
                if (picture != null)
                {
                    picture.gameObject.SetActive(true);
                }

                var cursor = transform.Find("Page0/SelectList/Cursor");
                if (cursor != null)
                {
                    cursor.gameObject.SetActive(true);
                }

                UIInput.Inst.Enable = _accessibilityNotice == null;
                SoundManager.Inst.Play(SoundManager.SoundType.BGM, "Title", false);
            };
        }

        private bool EnsureMacOsTextInputAuthorization()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (MacOsTextInputFocusDetector.IsAuthorized())
            {
                return true;
            }

            MacOsTextInputFocusDetector.RequestAuthorizationIfNeeded();
            ShowAccessibilityNotice();
            return false;
#else
            return true;
#endif
        }

        private void ShowAccessibilityNotice()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            if (_accessibilityNotice != null)
            {
                _accessibilityNotice.transform.SetAsLastSibling();
                return;
            }

            var titleFont = GetComponentInChildren<Text>(true)?.font;
            var backdrop = new GameObject(
                "AccessibilityPermissionNotice",
                typeof(RectTransform),
                typeof(Image));
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.SetAsLastSibling();
            var backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);

            var panel = new GameObject(
                "Panel",
                typeof(RectTransform),
                typeof(Image));
            panel.transform.SetParent(backdrop.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(260f, 132f);
            panel.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.05f, 0.98f);

            var messageLines = new[]
            {
                "INPUT PAUSE OPTIONS",
                "AUTO-PAUSE NEEDS ACCESSIBILITY",
                "ESC ALWAYS PAUSES OR RESUMES",
                "ONLY FOCUS TYPE IS CHECKED",
                "NO TEXT IS READ"
            };
            var messagePositions = new[] { 47f, 24f, 9f, -6f, -20f };
            for (var lineIndex = 0; lineIndex < messageLines.Length; lineIndex++)
            {
                var lineObject = new GameObject(
                    $"MessageLine{lineIndex}",
                    typeof(RectTransform),
                    typeof(Text));
                lineObject.transform.SetParent(panel.transform, false);
                var lineRect = lineObject.GetComponent<RectTransform>();
                lineRect.anchorMin = new Vector2(0.5f, 0.5f);
                lineRect.anchorMax = new Vector2(0.5f, 0.5f);
                lineRect.anchoredPosition = new Vector2(
                    0f,
                    messagePositions[lineIndex]);
                lineRect.sizeDelta = new Vector2(228f, 12f);
                var line = lineObject.GetComponent<Text>();
                line.font = titleFont;
                line.fontSize = 6;
                line.resizeTextForBestFit = true;
                line.resizeTextMinSize = 4;
                line.resizeTextMaxSize = 6;
                line.alignment = TextAnchor.MiddleCenter;
                line.color = Color.white;
                line.text = messageLines[lineIndex];
            }

            CreateNoticeButton(
                panel.transform,
                titleFont,
                "OpenSettings",
                "OPEN SETTINGS",
                -59f,
                OpenMacOsAccessibilitySettings);
            CreateNoticeButton(
                panel.transform,
                titleFont,
                "PlayWithEscape",
                "PLAY WITH ESC",
                59f,
                CompleteInputSetup);

            _accessibilityNotice = backdrop;
#endif
        }

        private static void CreateNoticeButton(
            Transform parent,
            Font font,
            string objectName,
            string label,
            float positionX,
            UnityEngine.Events.UnityAction action)
        {
            var buttonObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var buttonRect = buttonObject.GetComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(positionX, -49f);
            buttonRect.sizeDelta = new Vector2(112f, 20f);
            var buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.color = new Color(0.22f, 0.22f, 0.22f, 1f);
            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = buttonImage;
            button.onClick.AddListener(action);

            var labelObject = new GameObject(
                "Label",
                typeof(RectTransform),
                typeof(Text));
            labelObject.transform.SetParent(buttonObject.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            var labelText = labelObject.GetComponent<Text>();
            labelText.font = font;
            labelText.fontSize = 6;
            labelText.resizeTextForBestFit = true;
            labelText.resizeTextMinSize = 4;
            labelText.resizeTextMaxSize = 6;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.color = Color.white;
            labelText.text = label;
        }

        private void CompleteInputSetup()
        {
            if (_accessibilityNotice != null)
            {
                Destroy(_accessibilityNotice);
                _accessibilityNotice = null;
            }

            if (_replayAfterInputSetup)
            {
                _replayAfterInputSetup = false;
                UIInput.Inst.Enable = false;
                Contra.GameManager.Inst.StartWindowStrikeSinglePlayer();
                return;
            }

            UIInput.Inst.Enable = true;
        }

        private void OpenMacOsAccessibilitySettings()
        {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Application.OpenURL(
                "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility");
#endif
        }

        private void ConfigureModeOptions(GameObject page)
        {
            var list = page.transform.Find("SelectList");
            if (list == null)
            {
                Debug.LogError("WindowStrike title is missing Page0/SelectList.");
                return;
            }

            var selectList = list.GetComponent<SelectList>();
            var listRect = list.GetComponent<RectTransform>();
            listRect.sizeDelta = new Vector2(160f, listRect.sizeDelta.y);

            var description = list.Find("Description")?.GetComponent<Text>();
            if (description != null)
            {
                description.text = "W/S SELECT  J CONFIRM";
                description.rectTransform.anchoredPosition = new Vector2(
                    80f,
                    description.rectTransform.anchoredPosition.y);
                description.rectTransform.sizeDelta = new Vector2(
                    160f,
                    description.rectTransform.sizeDelta.y);
            }

            var labels = new[]
            {
                "   HARD - 1 LIFE",
                "   CLASSIC - 3 LIVES",
                "   CHEAT - INFINITE"
            };

            var optionIndex = 0;
            for (var childIndex = 0; childIndex < list.childCount && optionIndex < labels.Length; childIndex++)
            {
                var child = list.GetChild(childIndex);
                if (child.name != "Text")
                {
                    continue;
                }

                var index = optionIndex;
                var text = child.GetComponent<Text>();
                text.text = labels[index];
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.rectTransform.anchoredPosition = new Vector2(
                    80f,
                    text.rectTransform.anchoredPosition.y);
                text.rectTransform.sizeDelta = new Vector2(
                    160f,
                    text.rectTransform.sizeDelta.y);

                // The original list was keyboard-only. Making each text row a
                // Button preserves the pixel UI while also allowing a direct
                // mouse click on any mode.
                var button = child.gameObject.GetComponent<Button>();
                if (button == null)
                {
                    button = child.gameObject.AddComponent<Button>();
                }

                button.targetGraphic = text;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() =>
                {
                    selectList.PointTo(index);
                    SelectMode(index);
                });

                optionIndex++;
            }
        }

        private void SelectMode(int index)
        {
            if (index < 0 || index > 2 || !UIInput.Inst.Enable)
            {
                return;
            }

            UIInput.Inst.Enable = false;
            var mode = (WindowStrikeGameMode)index;
            Contra.GameManager.Inst.StartWindowStrikeSinglePlayer(mode);
            Debug.Log($"WindowStrike mode selected: {mode}.");
        }

        private void OnDestroy()
        {
            if (MessageManager.Inst != null)
            {
                MessageManager.Inst.UnRegist("Title");
            }
        }

        public void _OnSelectListSelected(int index)
        {
            if (_activePageIndex == 0)
            {
                SelectMode(index);
            }
        }
    }
}
