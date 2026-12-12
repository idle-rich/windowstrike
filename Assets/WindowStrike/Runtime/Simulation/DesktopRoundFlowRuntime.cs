using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("WindowStrike.Tests.Runtime")]
#endif

namespace WindowStrike.Simulation
{
    /// <summary>
    /// Applies the selected life policy and presents Retry/Exit only after the
    /// active mode's complete life pool has been exhausted.
    /// </summary>
    public sealed class DesktopRoundFlowRuntime : MonoBehaviour
    {
        private GameSessionState _state;
        private DesktopShortcut _enter, _keypadEnter, _retry;
        private bool IsDefeat => _state == GameSessionState.Defeat;
        private bool HasDialog => IsDefeat || _state == GameSessionState.Victory;

        public static Sprite MenuCursor { get; set; }

        private DesktopStatusStrip _status;
        private DesktopBossFlowRuntime _boss;
        private DesktopRuntime _desktop;
        private SimulatedDesktopRuntime _simulator;
        private DesktopOverlayWindowRuntimeBase _overlay;

        public void BindHud(Canvas canvas, GameObject[] icons, Image result, Text heading)
        {
            _status = new DesktopStatusStrip(canvas, icons, result, heading, MenuCursor,
                () => TryActivatePrimaryAction(), Exit);
            if (heading.font != null && !heading.font.dynamic && heading.font.material != null
                && heading.font.material.mainTexture != null)
                DesktopResumeControl.Paint = _status.PaintResume;
        }

        private void OnDestroy()
        {
            if (DesktopResumeControl.Paint?.Target == _status)
                DesktopResumeControl.Paint = null;
        }

        private void Start()
        {
            _boss = GetComponent<DesktopBossFlowRuntime>();
            _desktop = FindObjectOfType<DesktopRuntime>();
        }

        internal void RefreshHud()
        {
            _state = DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                ? GameSessionState.WaitingForPlayer
                : DesktopGameplaySession.State;
            UpdateOverlayInteraction();

            _status?.Present(_state, DesktopGameplaySession.Player,
                _boss != null ? _boss.RemainingSeconds : 0);
        }

        private void Update()
        {
            var wasDialog = HasDialog;
            RefreshHud();
            if (!HasDialog) return;

            var enter = _enter.Pressed(Key.Enter) | _keypadEnter.Pressed(Key.NumpadEnter);
            var keyboard = Keyboard.current;
            var retry = IsDefeat && _retry.Pressed(Key.R)
                && !DesktopKeyboardControlModeRuntimeBase.BlocksRetryShortcut
                && keyboard?.ctrlKey.isPressed != true && keyboard?.altKey.isPressed != true;
            if (retry)
                TryActivatePrimaryAction();
            else if (enter || (wasDialog && Application.isFocused && keyboard?.jKey.wasPressedThisFrame == true))
            {
                if (_status?.ExitSelected == true)
                    Exit();
                else
                    TryActivatePrimaryAction();
            }
        }

        private void Exit()
        {
            if (HasDialog && !DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                && _state == DesktopGameplaySession.State)
                Application.Quit();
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
            if (_desktop == null)
                return;
            if (HasDialog)
            {
                if (_overlay == null)
                    _desktop.TryGetComponent(out _overlay);
                if (_simulator == null && _desktop.SourceMode == DesktopWindowSourceMode.Simulated)
                    _desktop.TryGetComponent(out _simulator);
            }

            if (_simulator != null)
                _simulator.InteractionBlocked = HasDialog;
            if (_overlay != null)
                _overlay.SetInteractionRequired(HasDialog);
        }

        private void OnDisable()
        {
            HideDialogs();
        }

        private void HideDialogs()
        {
            _state = GameSessionState.WaitingForPlayer;
            _status?.Hide();
            UpdateOverlayInteraction();
        }
    }
}
