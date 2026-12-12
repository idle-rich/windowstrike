using Contra;
using Contra.Network;
using Contra.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;
using WindowStrike.Simulation;

namespace WindowStrike.EditorTools
{
    // Explicit batch command only. This test uses the actual local host and both
    // scenes, so it lives in Assembly-CSharp-Editor, outside the core test suite.
    public static class DesktopSessionSmoke
    {
        private const string Deadline = "WindowStrike.SessionSmoke.Deadline";
        private enum Step { Title, Spawn, Walk, Jump, Paused, Landing, SecondJump, Death, Retry, Win, Replay, NewPlayer }
        private static Step _step;
        private static Player _original;
        private static Vector3 _standingPosition;
        private static Sprite _firstJumpFrame;
        private static readonly GamePresentationVisibility Presentation = new GamePresentationVisibility();
        private static float _pauseUntil;
        private static float _gameTime;
        private static float _timeScale;

        public static void Run()
        {
            if (!Application.isBatchMode)
                throw new System.InvalidOperationException("Run this smoke test in batch mode.");

            EditorSceneManager.OpenScene("Assets/Scenes/Title.unity");
            SessionState.SetFloat(Deadline, (float)EditorApplication.timeSinceStartup + 45f);
            Attach();
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Attach()
        {
            // Entering Play Mode may reload the domain. Never start on a normal editor launch.
            if (Application.isBatchMode && SessionState.GetFloat(Deadline, 0f) > 0f)
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup > SessionState.GetFloat(Deadline, 0f))
            {
                Finish(false);
                return;
            }

            if (!EditorApplication.isPlaying || !Application.isPlaying)
                return;

            try
            {
                Advance();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                Finish(false);
            }
        }

        private static void Advance()
        {
            var player = Player.P1;
            switch (_step)
            {
                case Step.Title:
                    if (UIInput.Inst == null || !UIInput.Inst.Enable)
                        return;
                    Object.FindObjectOfType<TitleUI>()._OnSelectListSelected(0);
                    break;
                case Step.Spawn:
                    if (!DesktopGameplaySession.IsPlaying || player == null || !player.IsOnGround)
                        return;
                    if (GameObject.Find("Grid/AirWall") != null)
                        throw new System.InvalidOperationException("Legacy level wall blocks the desktop spawn.");
                    if (player.GetComponentInChildren<Mirror.NetworkAnimator>().enabled)
                        throw new System.InvalidOperationException("Solo player should not echo animation states.");
                    _original = player;
                    _standingPosition = player.transform.position;
                    player.MoveValue = Vector2.right;
                    break;
                case Step.Walk:
                    if (player.transform.position.x < _standingPosition.x + 2f)
                        return;
                    if (!PlayingClip(player, "Walk"))
                        throw new System.InvalidOperationException("Ground movement is missing its walk animation.");
                    player.FireTrigger = true;
                    player.JumpTrigger = true;
                    _firstJumpFrame = null;
                    break;
                case Step.Jump:
                    if (player.transform.position.y < _standingPosition.y + 1f || !player.IsJumping)
                        return;
                    if (!PlayingClip(player, "Jump"))
                        throw new System.InvalidOperationException("Airborne player is not using the jump animation.");
                    var frame = player.GetComponentInChildren<SpriteRenderer>().sprite;
                    if (_firstJumpFrame == null)
                        _firstJumpFrame = frame;
                    if (frame == _firstJumpFrame)
                        return;
                    _timeScale = Time.timeScale;
                    _gameTime = Time.time;
                    _pauseUntil = Time.unscaledTime + 0.2f;
                    Time.timeScale = 0f;
                    Presentation.Hide();
                    break;
                case Step.Paused:
                    if (Time.unscaledTime < _pauseUntil)
                        return;
                    if (Time.time != _gameTime || player.GetComponentInChildren<SpriteRenderer>().enabled)
                        throw new System.InvalidOperationException("Pause did not freeze and hide the jumping player.");
                    Presentation.Restore();
                    Time.timeScale = _timeScale;
                    player.MoveValue = Vector2.right;
                    break;
                case Step.Landing:
                    if (!player.IsOnGround)
                        return;
                    player.JumpTrigger = true;
                    _firstJumpFrame = null;
                    break;
                case Step.SecondJump:
                    if (!player.IsJumping || player.transform.position.y < _standingPosition.y + 1f)
                        return;
                    var renderer = player.GetComponentInChildren<SpriteRenderer>();
                    if (!renderer.enabled || !PlayingClip(player, "Jump"))
                        throw new System.InvalidOperationException("Jump pose missing after pause and landing.");
                    if (_firstJumpFrame == null)
                        _firstJumpFrame = renderer.sprite;
                    if (renderer.sprite == _firstJumpFrame)
                        return;
                    player.MoveValue = Vector2.zero;
                    break;
                case Step.Death:
                    // Cross the out-of-bounds threshold used by Player.FixedUpdate.
                    player.GetComponent<Rigidbody2D>().position = new Vector2(0f, -40f);
                    break;
                case Step.Retry:
                    if (DesktopGameplaySession.State != GameSessionState.Defeat || player.gameObject.activeSelf)
                        return;
                    if (!Object.FindObjectOfType<DesktopRoundFlowRuntime>().TryActivatePrimaryAction())
                        return;
                    break;
                case Step.Win:
                    if (!DesktopGameplaySession.IsPlaying)
                        return;
                    if (player != _original || !player.gameObject.activeSelf || player.LifeCount != 0)
                        throw new System.InvalidOperationException("Retry did not restore the original hard-mode player.");
                    NetPlayer.P1.GameEnd(true);
                    break;
                case Step.Replay:
                    if (DesktopGameplaySession.State != GameSessionState.Victory)
                        return;
                    if (!Object.FindObjectOfType<DesktopRoundFlowRuntime>().TryActivatePrimaryAction())
                        return;
                    break;
                case Step.NewPlayer:
                    if (!DesktopGameplaySession.IsPlaying || player == null || player == _original)
                        return;
                    Finish(_original == null && player.LifeCount == 0 && ReferenceEquals(player, DesktopGameplaySession.Player));
                    return;
            }

            Debug.Log($"Desktop smoke completed: {_step}");
            _step++;
        }

        private static bool PlayingClip(Player player, string clipName)
        {
            foreach (var clip in player.GetComponentInChildren<Animator>().GetCurrentAnimatorClipInfo(0))
                if (clip.weight > 0.5f && clip.clip.name == clipName)
                    return true;
            return false;
        }

        private static void Finish(bool passed)
        {
            if (_step == Step.Paused)
            {
                Presentation.Restore();
                Time.timeScale = _timeScale;
            }
            EditorApplication.update -= Tick;
            SessionState.EraseFloat(Deadline);
            Debug.Log($"Desktop smoke passed={passed}, step={_step}, state={DesktopGameplaySession.State}");
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
