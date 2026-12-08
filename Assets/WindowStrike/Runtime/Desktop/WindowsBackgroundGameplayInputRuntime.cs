using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace WindowStrike.RuntimeDesktop
{
    /// <summary>
    /// Polls only WindowStrike's six action keys on Windows. It does not read
    /// characters, arbitrary virtual keys, text buffers or key history.
    /// </summary>
    [DefaultExecutionOrder(-900)]
    public sealed class WindowsBackgroundGameplayInputRuntime : MonoBehaviour
    {
        private const int VkA = 0x41;
        private const int VkD = 0x44;
        private const int VkJ = 0x4A;
        private const int VkK = 0x4B;
        private const int VkS = 0x53;
        private const int VkW = 0x57;
        private const float PlayerSearchIntervalSeconds = 0.5f;

        private DesktopRuntime _desktop;
        private WindowsKeyboardControlModeRuntime _controlMode;
        private MonoBehaviour _player;
        private PropertyInfo _isDeadProperty;
        private PropertyInfo _moveValueProperty;
        private PropertyInfo _jumpTriggerProperty;
        private PropertyInfo _fireTriggerProperty;
        private bool _jumpWasDown;
        private bool _fireWasDown;
        private bool _isDrivingNativeInput;
        private bool _hasLoggedAction;
        private bool _hasLoggedFireAction;
        private bool _hasLoggedMissingPlayerApi;
        private bool _hasLoggedReflectionFailure;
        private float _nextPlayerSearchAt;

        private void Awake()
        {
            _desktop = GetComponent<DesktopRuntime>();
            _controlMode = GetComponent<WindowsKeyboardControlModeRuntime>();
        }

        private void Update()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (_controlMode == null)
            {
                _controlMode = GetComponent<WindowsKeyboardControlModeRuntime>();
            }

            if (_desktop == null
                || _desktop.SourceMode != DesktopWindowSourceMode.NativeWindows
                || (_controlMode != null && _controlMode.IsPausedForDesktopInput))
            {
                ReleaseNativeMovement();
                return;
            }

            if (_player == null)
            {
                if (Time.realtimeSinceStartup < _nextPlayerSearchAt
                    || !TryFindPlayer())
                {
                    return;
                }
            }

            try
            {
                if ((bool)_isDeadProperty.GetValue(_player, null))
                {
                    ReleaseNativeMovement();
                    return;
                }

                var horizontal = (IsActionKeyDown(VkD, KeyCode.D) ? 1f : 0f)
                    - (IsActionKeyDown(VkA, KeyCode.A) ? 1f : 0f);
                var vertical = (IsActionKeyDown(VkW, KeyCode.W) ? 1f : 0f)
                    - (IsActionKeyDown(VkS, KeyCode.S) ? 1f : 0f);
                _moveValueProperty.SetValue(
                    _player,
                    new Vector2(horizontal, vertical),
                    null);

                var jumpIsDown = IsActionKeyDown(VkK, KeyCode.K);
                if (Input.GetKeyDown(KeyCode.K)
                    || (jumpIsDown && !_jumpWasDown))
                {
                    _jumpTriggerProperty.SetValue(_player, true, null);
                }

                var fireIsDown = IsActionKeyDown(VkJ, KeyCode.J);
                if (Input.GetKeyDown(KeyCode.J)
                    || (fireIsDown && !_fireWasDown))
                {
                    _fireTriggerProperty.SetValue(_player, true, null);
                    if (!_hasLoggedFireAction)
                    {
                        _hasLoggedFireAction = true;
                        Debug.Log("WindowStrike Windows fire action detected.");
                    }
                }

                _jumpWasDown = jumpIsDown;
                _fireWasDown = fireIsDown;
                _isDrivingNativeInput = true;
                if (!_hasLoggedAction
                    && (horizontal != 0f
                        || vertical != 0f
                        || jumpIsDown
                        || fireIsDown))
                {
                    _hasLoggedAction = true;
                    Debug.Log("WindowStrike Windows native gameplay action detected.");
                }
            }
            catch (Exception exception)
                when (exception is TargetException
                    || exception is MissingReferenceException
                    || exception is TargetInvocationException)
            {
                LogReflectionFailure(exception);
                ClearPlayer();
            }
#endif
        }

        private bool TryFindPlayer()
        {
            _nextPlayerSearchAt = Time.realtimeSinceStartup
                + PlayerSearchIntervalSeconds;
            var behaviours = FindObjectsOfType<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                var candidate = behaviours[index];
                var type = candidate.GetType();
                if (!string.Equals(type.FullName, "Contra.Player", StringComparison.Ordinal))
                {
                    continue;
                }

                var pidProperty = type.GetProperty("PID");
                var isDeadProperty = type.GetProperty("IsDead");
                var moveValueProperty = type.GetProperty("MoveValue");
                var jumpTriggerProperty = type.GetProperty("JumpTrigger");
                var fireTriggerProperty = type.GetProperty("FireTrigger");
                if (pidProperty == null
                    || isDeadProperty == null
                    || moveValueProperty == null
                    || jumpTriggerProperty == null
                    || fireTriggerProperty == null)
                {
                    if (!_hasLoggedMissingPlayerApi)
                    {
                        _hasLoggedMissingPlayerApi = true;
                        Debug.LogError(
                            "WindowStrike Windows background input: " +
                            "Contra.Player is missing PID/IsDead/MoveValue/" +
                            "JumpTrigger/FireTrigger; desktop action input is disabled.");
                    }

                    continue;
                }

                if ((int)pidProperty.GetValue(candidate, null) != 1)
                {
                    continue;
                }

                _player = candidate;
                _isDeadProperty = isDeadProperty;
                _moveValueProperty = moveValueProperty;
                _jumpTriggerProperty = jumpTriggerProperty;
                _fireTriggerProperty = fireTriggerProperty;
                return true;
            }

            return false;
        }

        private void ReleaseNativeMovement()
        {
            if (_isDrivingNativeInput && _player != null && _moveValueProperty != null)
            {
                try
                {
                    _moveValueProperty.SetValue(_player, Vector2.zero, null);
                }
                catch (Exception exception)
                    when (exception is TargetException
                        || exception is MissingReferenceException
                        || exception is TargetInvocationException)
                {
                    LogReflectionFailure(exception);
                    ClearPlayer();
                }
            }

            _isDrivingNativeInput = false;
        }

        private void LogReflectionFailure(Exception exception)
        {
            if (_hasLoggedReflectionFailure)
            {
                return;
            }

            _hasLoggedReflectionFailure = true;
            Debug.LogWarning(
                "WindowStrike Windows background input lost its player binding: "
                + exception.Message);
        }

        private void ClearPlayer()
        {
            _player = null;
            _isDeadProperty = null;
            _moveValueProperty = null;
            _jumpTriggerProperty = null;
            _fireTriggerProperty = null;
            _isDrivingNativeInput = false;
        }

        private void OnDisable()
        {
            ReleaseNativeMovement();
        }

        private static bool IsActionKeyDown(
            int virtualKey,
            KeyCode unityKeyCode)
        {
            return IsKeyDown(virtualKey) || Input.GetKey(unityKeyCode);
        }

        private static bool IsKeyDown(int virtualKey)
        {
            return (GetAsyncKeyState(virtualKey) & 0x8000) != 0;
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
