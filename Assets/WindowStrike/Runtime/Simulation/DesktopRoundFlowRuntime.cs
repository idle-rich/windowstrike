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

        private void Update()
        {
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
            if (GamePresentationVisibility.IsHidden
                || (!_showDeathDialog && !_showSuccessDialog))
            {
                return;
            }

            var panel = new Rect(
                (Screen.width - 360f) * 0.5f,
                (Screen.height - 150f) * 0.5f,
                360f,
                150f);
            GUI.Box(
                panel,
                _showDeathDialog
                    ? $"MISSION FAILED — {WindowStrikeRunSettings.CurrentRules.DisplayName} MODE"
                    : "MISSION COMPLETE");
            GUI.Label(
                new Rect(panel.x + 30f, panel.y + 38f, 300f, 26f),
                _showDeathDialog
                    ? GetDeathMessage()
                    : "The desktop battlefield has been cleared.");

            if (GUI.Button(
                new Rect(panel.x + 35f, panel.y + 88f, 130f, 38f),
                _showDeathDialog ? "RETRY" : "PLAY AGAIN"))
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

            if (GUI.Button(
                new Rect(panel.x + 195f, panel.y + 88f, 130f, 38f),
                "EXIT"))
            {
                Application.Quit();
            }
        }

        private static string GetDeathMessage()
        {
            var rules = WindowStrikeRunSettings.CurrentRules;
            return rules.TotalLives == 1
                ? "Your only life is lost. Retry resets the boss clock. R"
                : $"All {rules.TotalLives} lives lost. Retry resets the boss clock. R";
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
            if (_interactionRequired)
            {
                _interactionRequired = false;
                _overlay?.SetInteractionRequired(false);
            }
        }
    }
}
