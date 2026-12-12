using DG.Tweening;
using Modules.MessageSystem;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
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

        private readonly Text[] _modeRows = new Text[Modes.Length];
        private SelectList _list;
        private Vector2 _pointer;
        private int _highlight = -1;
        private static readonly Color Muted = new Color32(177, 190, 212, 255);
        private static readonly Color Accent = new Color32(255, 218, 92, 255);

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

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            MacOsScreenGeometry.FitTitleWindow();
#endif
            var page = transform.Find("Page0") as RectTransform;
            var list = page?.Find("SelectList")?.GetComponent<SelectList>();
            if (list == null)
            {
                Debug.LogError("WindowStrike title is missing Page0/SelectList.");
                return;
            }

            _list = list;
            ConfigureModeOptions(page, list);
            page.gameObject.SetActive(true);
            page.anchoredPosition = Vector2.right * GetComponent<RectTransform>().rect.width;
            page.DOAnchorPosX(0f, 0.35f)
                .SetEase(Ease.OutCubic)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    _pointer = Mouse.current?.position.ReadValue() ?? Vector2.zero;
                    UIInput.Inst.Enable = true;
                    SoundManager.Inst.Play(SoundManager.SoundType.BGM, "Title", false);
                });
        }

        private void ConfigureModeOptions(RectTransform page, SelectList list)
        {
            // Title.unity uses a 256 x 240 expanding canvas and a fixed 8 x 8
            // bitmap font. Keep both columns inside that minimum canvas.
            var icon = page.Find("Icon").GetComponent<Image>();
            icon.rectTransform.anchoredPosition = new Vector2(0f, 75f);
            icon.rectTransform.sizeDelta = new Vector2(168f, 70f);
            icon.raycastTarget = false;
            var portrait = page.Find("Pic").GetComponent<Image>();
            portrait.rectTransform.anchoredPosition = new Vector2(78f, -4f);
            portrait.raycastTarget = false;
            portrait.gameObject.SetActive(true);

            var rows = list.GetComponent<RectTransform>();
            rows.sizeDelta = new Vector2(144f, 80f);
            rows.anchoredPosition = new Vector2(-48f, -4f);
            var heading = rows.Find("Description").GetComponent<Text>();
            heading.rectTransform.sizeDelta = new Vector2(144f, 20f);
            heading.rectTransform.anchoredPosition = new Vector2(72f, -10f);
            heading.text = "SELECT MODE";
            heading.color = Accent;
            heading.raycastTarget = false;

            var cursor = rows.Find("Cursor").GetComponent<Image>();
            WindowStrike.Simulation.DesktopRoundFlowRuntime.MenuCursor = cursor.sprite;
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
                // Include the life count in the hit target, not just the old short label.
                _modeRows[index] = text;
                text.rectTransform.sizeDelta = new Vector2(148f, 20f);
                text.rectTransform.anchoredPosition = new Vector2(74f, -30f - 20f * index);
                text.text = $"   {rules.DisplayName,-7}{lives,8}";
                text.color = Color.white;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                var button = MakeButton(text);
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() =>
                {
                    if (UIInput.Inst.Enable)
                    {
                        list.PointTo(index);
                        _OnSelectListSelected(index);
                    }
                });
            }

            CreateLabel(page, heading.font, "Navigation", "W/S SELECT  J OR ENTER PLAY", -49f).color = Accent;
            CreateLabel(page, heading.font, "Controls", "A/D MOVE   J FIRE   K JUMP", -62f).color = Muted;
            CreateLabel(page, heading.font, "Shortcuts", "ESC PAUSE       F10 QUIT", -75f).color = Muted;
            CreateLabel(page, heading.font, "Focus", "SWITCH APPS TO PAUSE", -96f).color = Muted;
        }

        private void LateUpdate()
        {
            if (_list == null || !UIInput.Inst.Enable)
                return;

            // A stationary mouse must not override subsequent keyboard navigation.
            var mouse = Mouse.current;
            if (mouse != null && _pointer != mouse.position.ReadValue())
            {
                _pointer = mouse.position.ReadValue();
                for (var i = 0; i < _modeRows.Length; i++)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(_modeRows[i].rectTransform, _pointer))
                    {
                        _list.PointTo(i);
                        break;
                    }
                }
            }

            if (_highlight == _list.Index)
                return;
            _highlight = _list.Index;
            for (var i = 0; i < _modeRows.Length; i++)
                _modeRows[i].color = i == _highlight ? Accent : Color.white;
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
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            label.text = caption;
            return label;
        }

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
            if (MessageManager.Inst != null)
                MessageManager.Inst.UnRegist("Title");
        }
    }
}
