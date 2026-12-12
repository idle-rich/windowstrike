using Mirror;
using UnityEngine;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Applies the selected life policy and presents Retry/Exit only after the
    /// active mode's complete life pool has been exhausted.
    /// </summary>
    public sealed class DesktopRoundFlowRuntime : MonoBehaviour
    {
        private GameSessionState _state;
        private bool IsDefeat => _state == GameSessionState.Defeat;
        private bool HasDialog => IsDefeat || _state == GameSessionState.Victory;
        private bool _interactionRequired;
        private DesktopOverlayWindowRuntimeBase _overlay;
        private readonly DesktopResumeControl _primary = new DesktopResumeControl();
        private readonly DesktopResumeControl _exit = new DesktopResumeControl();
        private GUIStyle _heading;
        private GUIStyle _description;

        private void Update()
        {
            _state = DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                ? GameSessionState.WaitingForPlayer
                : DesktopGameplaySession.State;
            UpdateOverlayInteraction();

            if (IsDefeat && Input.GetKeyDown(KeyCode.R))
            {
                TryActivatePrimaryAction();
            }
        }

        private void OnGUI()
        {
            if (DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                || !HasDialog)
            {
                return;
            }

            var safe = DesktopResumeControl.SafeArea(Screen.width, Screen.height);
            var scale = Mathf.Min(
                Mathf.Clamp(safe.height / 1080f, 1f, 2f),
                Mathf.Min(safe.width / 392f, safe.height / 188f));
            if (scale <= 0f)
            {
                return;
            }

            var panel = new Rect(safe.center.x - 180f * scale, safe.center.y - 78f * scale,
                360f * scale, 156f * scale);
            var previous = GUI.color;
            GUI.color = new Color32(7, 9, 15, 250);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var heading = IsDefeat ? "MISSION FAILED" : "MISSION COMPLETE";
            var details = IsDefeat
                ? WindowStrikeRunSettings.CurrentRules.DisplayName + " MODE   /   No lives left"
                : "Desktop cleared. Ready for another round?";
            _heading ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color32(255, 218, 92, 255) }
            };
            _description ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color32(177, 190, 212, 255) }
            };
            _heading.fontSize = Mathf.Max(1, Mathf.RoundToInt(22f * scale));
            _description.fontSize = Mathf.Max(1, Mathf.RoundToInt(14f * scale));
            GUI.Label(new Rect(panel.x, panel.y + 14f * scale, panel.width, 32f * scale),
                heading, _heading);
            GUI.Label(new Rect(panel.x, panel.y + 46f * scale, panel.width, 28f * scale),
                details, _description);
            GUI.color = previous;

            if (_primary.Draw(
                new Rect(panel.x + 20f * scale, panel.y + 88f * scale, 188f * scale, 48f * scale),
                IsDefeat ? "RETRY   [R]" : "PLAY AGAIN"))
            {
                TryActivatePrimaryAction();
            }

            if (_exit.Draw(
                new Rect(panel.x + 220f * scale, panel.y + 88f * scale, 120f * scale, 48f * scale),
                "EXIT"))
            {
                Application.Quit();
            }
        }

        public bool TryActivatePrimaryAction()
        {
            if (!HasDialog || DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                || _state != DesktopGameplaySession.State)
            {
                return false;
            }

            if (_state == GameSessionState.Victory)
            {
                HideDialogs();
                DesktopGameplaySession.Current.RequestWindowStrikeReplay();
                return true;
            }

            if (!NetworkServer.active)
            {
                return false;
            }

            var player = DesktopGameplaySession.Player;

            foreach (var participant in GetComponents<IDesktopRoundReset>())
            {
                participant.ResetRound();
            }

            player.RestartWindowStrikeAttempt();
            HideDialogs();
            Debug.Log("WindowStrike Retry completed.");
            return true;
        }

        private void UpdateOverlayInteraction()
        {
            var shouldRequireInteraction = HasDialog;
            if (shouldRequireInteraction == _interactionRequired)
            {
                return;
            }

            if (shouldRequireInteraction && _overlay == null)
            {
                _overlay = FindObjectOfType<DesktopOverlayWindowRuntimeBase>();
            }

            _interactionRequired = shouldRequireInteraction && _overlay != null;
            if (_overlay != null)
            {
                _overlay.SetInteractionRequired(_interactionRequired);
            }
        }

        private void OnDisable()
        {
            HideDialogs();
        }

        private void HideDialogs()
        {
            _state = GameSessionState.WaitingForPlayer;
            UpdateOverlayInteraction();
        }
    }
}
