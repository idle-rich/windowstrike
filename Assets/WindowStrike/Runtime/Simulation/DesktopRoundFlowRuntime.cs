using System;
using System.Reflection;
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
        private MonoBehaviour _player;
        private PropertyInfo _isDeadProperty;
        private PropertyInfo _lifeCountProperty;
        private MethodInfo _restartAttemptMethod;
        private MonoBehaviour _gameManager;
        private PropertyInfo _gameEndProperty;
        private MethodInfo _requestReplayMethod;
        private bool _showDeathDialog;
        private bool _showSuccessDialog;
        private bool _interactionRequired;
        private DesktopOverlayWindowRuntimeBase _overlay;
        private readonly DesktopResumeControl _primary = new DesktopResumeControl();
        private readonly DesktopResumeControl _exit = new DesktopResumeControl();
        private GUIStyle _heading;
        private GUIStyle _description;

        private void Update()
        {
            if (DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput)
            {
                // The pause control is the only clickable region until resume.
                ReleaseInteraction();
                return;
            }

            if (_player == null)
            {
                FindPlayer();
            }

            if (_gameManager == null)
            {
                FindGameManager();
            }

            if (_player == null || _isDeadProperty == null)
            {
                return;
            }

            try
            {
                var isDead = (bool)_isDeadProperty.GetValue(_player, null);
                var reserveLives = (int)_lifeCountProperty.GetValue(_player, null);
                _showDeathDialog = isDead
                    && WindowStrikeRunSettings.CurrentRules.IsGameOver(reserveLives);
                _showSuccessDialog = !isDead
                    && _gameManager != null
                    && _gameEndProperty != null
                    && (bool)_gameEndProperty.GetValue(_gameManager, null);

                UpdateOverlayInteraction();

                if (_showDeathDialog && Input.GetKeyDown(KeyCode.R))
                {
                    Retry();
                }
            }
            catch (TargetException)
            {
                _player = null;
                _isDeadProperty = null;
                _lifeCountProperty = null;
                _restartAttemptMethod = null;
                _showDeathDialog = false;
                _showSuccessDialog = false;
                UpdateOverlayInteraction();
            }
        }

        private void FindGameManager()
        {
            var behaviours = FindObjectsOfType<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                var type = behaviours[index].GetType();
                if (!string.Equals(type.FullName, "Contra.GameManager", StringComparison.Ordinal))
                {
                    continue;
                }

                _gameEndProperty = type.GetProperty(
                    "GameEnd",
                    BindingFlags.Instance | BindingFlags.Public);
                _requestReplayMethod = type.GetMethod(
                    "RequestWindowStrikeReplay",
                    BindingFlags.Instance | BindingFlags.Public);
                if (_gameEndProperty != null && _requestReplayMethod != null)
                {
                    _gameManager = behaviours[index];
                    return;
                }
            }
        }

        private void FindPlayer()
        {
            var behaviours = FindObjectsOfType<MonoBehaviour>();
            for (var index = 0; index < behaviours.Length; index++)
            {
                var type = behaviours[index].GetType();
                if (!string.Equals(type.FullName, "Contra.Player", StringComparison.Ordinal))
                {
                    continue;
                }

                _isDeadProperty = type.GetProperty(
                    "IsDead",
                    BindingFlags.Instance | BindingFlags.Public);
                _lifeCountProperty = type.GetProperty(
                    "LifeCount",
                    BindingFlags.Instance | BindingFlags.Public);
                _restartAttemptMethod = type.GetMethod(
                    "RestartWindowStrikeAttempt",
                    BindingFlags.Instance | BindingFlags.Public);
                if (_isDeadProperty != null
                    && _lifeCountProperty != null
                    && _restartAttemptMethod != null)
                {
                    _player = behaviours[index];
                    return;
                }
            }
        }

        private void OnGUI()
        {
            if (DesktopKeyboardControlModeRuntimeBase.BlocksDialogInput
                || (!_showDeathDialog && !_showSuccessDialog))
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
            var heading = _showDeathDialog ? "MISSION FAILED" : "MISSION COMPLETE";
            var details = _showDeathDialog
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
                _showDeathDialog ? "RETRY   [R]" : "PLAY AGAIN"))
            {
                if (_showDeathDialog)
                {
                    Retry();
                }
                else
                {
                    PlayAgain();
                }
            }

            if (_exit.Draw(
                new Rect(panel.x + 220f * scale, panel.y + 88f * scale, 120f * scale, 48f * scale),
                "EXIT"))
            {
                Application.Quit();
            }
        }

        private void PlayAgain()
        {
            if (_gameManager == null || _requestReplayMethod == null)
            {
                return;
            }

            _showSuccessDialog = false;
            UpdateOverlayInteraction();
            _requestReplayMethod.Invoke(_gameManager, null);
        }

        private void Retry()
        {
            if (!NetworkServer.active || _player == null || _restartAttemptMethod == null)
            {
                return;
            }

            GetComponent<DesktopEnemySpawnerRuntime>()?.ResetRound();
            GetComponent<DesktopFixedEnemyDeploymentRuntime>()?.ResetRound();
            GetComponent<DesktopFlyingAmmoBoxRuntime>()?.ResetRound();
            GetComponent<DesktopBossFlowRuntime>()?.ResetRound();
            _restartAttemptMethod.Invoke(_player, null);
            _showDeathDialog = false;
            UpdateOverlayInteraction();
            Debug.Log("WindowStrike Retry completed.");
        }

        private void UpdateOverlayInteraction()
        {
            var shouldRequireInteraction = _showDeathDialog || _showSuccessDialog;
            if (shouldRequireInteraction == _interactionRequired)
            {
                return;
            }

            if (_overlay == null)
            {
                _overlay = FindObjectOfType<DesktopOverlayWindowRuntimeBase>();
            }

            if (_overlay == null)
            {
                return;
            }

            _interactionRequired = shouldRequireInteraction;
            _overlay.SetInteractionRequired(shouldRequireInteraction);
        }

        private void OnDisable()
        {
            ReleaseInteraction();
        }

        private void ReleaseInteraction()
        {
            if (_interactionRequired)
            {
                _interactionRequired = false;
                if (_overlay != null)
                {
                    _overlay.SetInteractionRequired(false);
                }
            }
        }
    }
}
