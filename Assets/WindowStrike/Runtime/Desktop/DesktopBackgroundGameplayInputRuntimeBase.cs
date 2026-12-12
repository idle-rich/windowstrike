using UnityEngine;
using WindowStrike.Gameplay;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>Drives only the current playable character, after the desktop pause check.</summary>
    public abstract class DesktopBackgroundGameplayInputRuntimeBase : MonoBehaviour
    {
        private DesktopRuntime _desktop;
        private IDesktopPlayer _drivenPlayer;
        private ActionPressState _jump;
        private ActionPressState _fire;
        private bool _hasLoggedAction;
        private bool _hasLoggedFireAction;

        protected abstract DesktopWindowSourceMode NativeMode { get; }
        protected abstract string PlatformName { get; }
        protected abstract bool IsNativeKeyDown(KeyCode key);

        protected void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
        }

        protected void Update()
        {
            if (_desktop == null || _desktop.SourceMode != NativeMode || !DesktopGameplaySession.IsPlaying)
            {
                ReleasePlayer();
                return;
            }

            var player = DesktopGameplaySession.Player;
            if (!ReferenceEquals(player, _drivenPlayer))
            {
                ReleasePlayer();
                _drivenPlayer = player;
            }

            var movement = new Vector2(
                Axis(KeyCode.D, KeyCode.A),
                Axis(KeyCode.W, KeyCode.S));
            player.MoveValue = movement;

            // These triggers are consumed by the player, not reset on the next input frame.
            var jump = _jump.Sample(IsHeld(KeyCode.K), Input.GetKeyDown(KeyCode.K));
            var fire = _fire.Sample(IsHeld(KeyCode.J), Input.GetKeyDown(KeyCode.J));
            if (jump)
            {
                player.JumpTrigger = true;
            }

            if (fire)
            {
                player.FireTrigger = true;
                if (!_hasLoggedFireAction)
                {
                    _hasLoggedFireAction = true;
                    Debug.Log($"WindowStrike {PlatformName} fire action detected.");
                }
            }

            if (!_hasLoggedAction && (movement != Vector2.zero || jump || fire))
            {
                _hasLoggedAction = true;
                Debug.Log($"WindowStrike {PlatformName} native gameplay action detected.");
            }
        }

        private float Axis(KeyCode positive, KeyCode negative)
        {
            return (IsHeld(positive) ? 1f : 0f) - (IsHeld(negative) ? 1f : 0f);
        }

        private bool IsHeld(KeyCode key)
        {
            return IsNativeKeyDown(key) || Input.GetKey(key);
        }

        private void ReleasePlayer()
        {
            if (_drivenPlayer == null)
            {
                return;
            }

            if (DesktopGameplaySession.IsAlive(_drivenPlayer))
            {
                _drivenPlayer.MoveValue = Vector2.zero;
            }

            _drivenPlayer = null;
            _jump.RequireRelease();
            _fire.RequireRelease();
        }

        protected void OnDisable()
        {
            ReleasePlayer();
        }
    }
}
