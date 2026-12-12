using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Reuses the scene's life images, GAME OVER sprite, material and bitmap font.
    /// Positions are in the existing 256 x 240 expanding canvas, not desktop pixels.
    /// </summary>
    internal sealed class DesktopStatusStrip
    {
        private static readonly Color Accent = new Color32(255, 218, 92, 255);
        private readonly Canvas _canvas;
        private readonly GameObject[] _icons;
        private readonly RectTransform _lives;
        private readonly RectTransform _result;
        private readonly Text _mode, _timer, _heading, _primary, _exit;
        private readonly Image _cursor;
        private int _lastSeconds = int.MinValue;
        private Vector2 _mouse;

        internal bool ExitSelected { get; private set; }

        internal DesktopStatusStrip(Canvas canvas, GameObject[] icons, Image result, Text heading,
            Sprite cursor, UnityAction retry, UnityAction exit)
        {
            _canvas = canvas;
            _icons = icons;
            _lives = (RectTransform)icons[0].transform.parent;
            _heading = heading;
            _result = result.rectTransform;
            // The stock Fail panel spans the entire display. Keep the same black
            // backdrop, but only behind the menu, never over desktop windows.
            _result.anchorMin = _result.anchorMax = new Vector2(0.5f, 0.5f);
            _result.sizeDelta = new Vector2(156, 94);
            result.raycastTarget = false;
            var gameOver = icons[3].GetComponent<Image>();
            gameOver.rectTransform.SetParent(_result, false);
            Place(gameOver.rectTransform, 0, 24, 60, 21.25f);
            gameOver.raycastTarget = false;
            Place(heading.rectTransform, 0, 24, 152, 24);
            heading.color = Color.white;
            heading.alignment = TextAnchor.MiddleCenter;
            heading.raycastTarget = false;
            heading.text = "STAGE CLEAR";

            _primary = Row("Retry", -6, retry);
            _exit = Row("Exit", -25, exit);
            _exit.text = "    EXIT";
            if (cursor != null)
            {
                _cursor = new GameObject("Cursor", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                _cursor.transform.SetParent(_result, false);
                _cursor.sprite = cursor;
                _cursor.raycastTarget = false;
                _cursor.rectTransform.sizeDelta = new Vector2(16, 10);
            }

            // Keep the existing horizontal layout and authored 4 x 8.5 sizes.
            // One icon per remaining life, including the active one.
            var group = _lives.GetComponent<HorizontalLayoutGroup>();
            if (group != null) group.spacing = 1;
            for (var i = 0; i < 3; ++i)
                icons[i].GetComponent<Image>().raycastTarget = false;
            _mode = HudText("Mode");
            _timer = HudText("Timer");
            Hide();
        }

        internal void Hide()
        {
            if (_result != null) _result.gameObject.SetActive(false);
            if (_lives != null) _lives.gameObject.SetActive(false);
        }

        internal void Present(GameSessionState state, IDesktopPlayer player, int seconds)
        {
            if (_canvas == null || !DesktopRenderSurface.IsReady) return;

            var status = state == GameSessionState.Playing || state == GameSessionState.Respawning;
            var dialog = state == GameSessionState.Defeat || state == GameSessionState.Victory;
            var opening = dialog && !_result.gameObject.activeSelf;
            _lives.gameObject.SetActive(status && player != null);
            _result.gameObject.SetActive(dialog);
            if (!dialog && (!status || player == null)) return;

            var scale = Mathf.Max(0.001f, _canvas.scaleFactor);
            var safe = DesktopResumeControl.SafeArea(Screen.width, Screen.height);
            if (dialog)
            {
                _result.anchoredPosition = new Vector2(safe.center.x - Screen.width * 0.5f,
                    Screen.height * 0.5f - safe.center.y) / scale;
                _result.localScale = Vector3.one * Mathf.Min(0.62f,
                    Mathf.Min(safe.width / 164f, safe.height / 102f) / scale);
                if (opening)
                {
                    var failed = state == GameSessionState.Defeat;
                    _heading.gameObject.SetActive(!failed);
                    _icons[3].SetActive(failed);
                    _primary.text = failed ? "    RETRY   R" : "    PLAY AGAIN";
                    _mouse = Mouse.current?.position.ReadValue() ?? Vector2.zero;
                    Select(false);
                }
                Navigate();
                return;
            }

            var rules = WindowStrikeRunSettings.CurrentRules;
            var count = rules.HasUnlimitedLives ? 1 : rules.RemainingLives(player.LifeCount);
            var offset = new Vector2(safe.x / scale + 4, -Mathf.Max(11, safe.y / scale));
            _lives.anchoredPosition = offset;
            for (var i = 0; i < 3; ++i)
                _icons[i].SetActive(i < count);
            _mode.rectTransform.anchoredPosition = new Vector2(Mathf.Min(3, count) * 5 + 2, -4);
            _mode.text = rules.HasUnlimitedLives ? "INFINITE" : rules.DisplayName;
            _timer.rectTransform.anchoredPosition = new Vector2(0, -13);
            if (state == GameSessionState.Respawning)
                seconds = -1;
            if (_lastSeconds != seconds)
            {
                _lastSeconds = seconds;
                _timer.text = seconds < 0 ? "RESPAWNING" : seconds > 0 ? $"BOSS IN {seconds}" : "";
            }
        }

        // Pausing disables every Canvas, including this HUD. Blit the same
        // fixed-width bitmap glyphs directly into the overlay's IMGUI hit box.
        internal void PaintResume(Rect bounds, string text, bool active, Color accent)
        {
            GUI.color = Color.black;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            var split = text.IndexOf('\n');
            var length = split < 0 ? text.Length : split;
            var row = ResumeRow(bounds, length, _cursor != null, false);
            if (_cursor != null)
            {
                GUI.color = Color.white;
                var size = row.height;
                GUI.DrawTexture(new Rect(row.x - (active ? 2.35f : 2.65f) * size,
                    row.y - size / 8f, 2f * size, 1.25f * size), _cursor.sprite.texture);
            }
            GUI.color = active ? accent : Color.white;
            DrawGlyphs(row, text, 0, length);
            if (split < 0) return;
            var hint = ResumeRow(bounds, text.Length - split - 1, false, true);
            GUI.color = new Color32(177, 190, 212, 255);
            DrawGlyphs(hint, text, split + 1, text.Length);
        }

        internal static Rect ResumeRow(Rect bounds, int length, bool cursor, bool hint)
        {
            var inset = cursor ? 2.65f : 0f;
            var cell = Mathf.Min(bounds.height * (hint ? 0.19f : 0.25f),
                bounds.width / (length + inset + 1.5f));
            cell = cell >= 1f ? Mathf.Floor(cell) : cell;
            var x = bounds.center.x - (length - inset) * cell * 0.5f;
            var y = bounds.center.y + bounds.height * (hint ? 0.19f : -0.17f) - cell * 0.5f;
            return new Rect(Mathf.Round(x), Mathf.Round(y), length * cell, cell);
        }

        private void DrawGlyphs(Rect row, string text, int begin, int end)
        {
            var font = _heading.font;
            var atlas = font.material.mainTexture;
            var cell = new Rect(row.x, row.y, row.height, row.height);
            for (var i = begin; i < end; ++i, cell.x += cell.width)
            {
                if (text[i] == ' ' || !font.GetCharacterInfo(text[i], out var glyph)) continue;
                GUI.DrawTextureWithTexCoords(cell, atlas,
                    new Rect(glyph.uvBottomLeft, glyph.uvTopRight - glyph.uvBottomLeft));
            }
        }

        private void Navigate()
        {
            var keyboard = Keyboard.current;
            if (Application.isFocused && keyboard != null
                && (keyboard.wKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame
                    || keyboard.upArrowKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame))
                Select(!ExitSelected);

            var mouse = Mouse.current;
            if (mouse == null || mouse.position.ReadValue() == _mouse) return;
            _mouse = mouse.position.ReadValue();
            if (RectTransformUtility.RectangleContainsScreenPoint(_primary.rectTransform, _mouse))
                Select(false);
            else if (RectTransformUtility.RectangleContainsScreenPoint(_exit.rectTransform, _mouse))
                Select(true);
        }

        private void Select(bool exit)
        {
            ExitSelected = exit;
            _primary.color = exit ? Color.white : Accent;
            _exit.color = exit ? Accent : Color.white;
            if (_cursor != null)
                _cursor.rectTransform.anchoredPosition = new Vector2(-52, exit ? -28 : -9);
        }

        private Text Row(string name, int y, UnityAction click)
        {
            var label = Object.Instantiate(_heading, _result, false);
            label.name = name;
            Place(label.rectTransform, 0, y, 140, 19);
            // Four leading cells reserve the cursor's space inside the hit target.
            label.raycastPadding = new Vector4(-6f, 0f, -6f, 0f);
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = true;
            var button = label.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(click);
            return label;
        }

        private Text HudText(string name)
        {
            var label = Object.Instantiate(_heading, _lives, false);
            label.name = name;
            label.text = "";
            label.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 0.5f);
            rect.sizeDelta = new Vector2(128, 14);
            rect.localScale = Vector3.one * 0.5f;
            label.alignment = TextAnchor.MiddleLeft;
            label.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -1);
            return label;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }
    }
}
