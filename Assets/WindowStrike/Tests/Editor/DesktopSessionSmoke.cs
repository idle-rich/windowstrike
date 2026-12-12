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
        private enum Step { Title, Spawn, Death, Retry, Win, Replay, NewPlayer }
        private static Step _step;
        private static Player _original;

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
                    if (!DesktopGameplaySession.IsPlaying || player == null)
                        return;
                    _original = player;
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

        private static void Finish(bool passed)
        {
            EditorApplication.update -= Tick;
            SessionState.EraseFloat(Deadline);
            Debug.Log($"Desktop smoke passed={passed}, step={_step}, state={DesktopGameplaySession.State}");
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
