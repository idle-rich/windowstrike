using UnityEngine;
using WindowStrike.Gameplay;

namespace WindowStrike.RuntimeDesktop
{
    public interface IDesktopPlayer
    {
        bool IsDead { get; }
        bool CanControl { get; }
        int LifeCount { get; }
        Vector3 Position { get; }
        Vector3 RespawnPosition { get; }
        Vector2 MoveValue { set; }
        bool JumpTrigger { set; }
        bool FireTrigger { set; }
        void RestartWindowStrikeAttempt();
    }

    public interface IDesktopSession
    {
        IDesktopPlayer Player { get; }
        bool GameEnd { get; }
        void RequestWindowStrikeReplay();
    }

    public interface IDesktopRoundReset
    {
        void ResetRound();
    }

    public interface IDesktopPickupCarrier
    {
        void InitializeRandomDrop();
    }

    // The scene owns its actors. Only the persistent session is registered here;
    // resolving its current player also covers delayed spawns and scene reloads.
    public static class DesktopGameplaySession
    {
        private static IDesktopSession _current;

        public static IDesktopSession Current => IsAlive(_current) ? _current : null;

        public static IDesktopPlayer Player
        {
            get
            {
                var player = Current?.Player;
                return IsAlive(player) ? player : null;
            }
        }

        public static GameSessionState State
        {
            get
            {
                var player = Player;
                return player == null
                    ? GameSessionState.WaitingForPlayer
                    : WindowStrikeRunSettings.CurrentRules.ResolveState(
                        player.IsDead, player.LifeCount, Current.GameEnd, player.CanControl);
            }
        }

        public static bool IsPlaying => !DesktopRuntimeProfile.IsPaused && State == GameSessionState.Playing;

        // Interfaces bypass Unity's overloaded null check. A disabled player is
        // still needed for retry; only a destroyed object should be discarded.
        public static bool IsAlive(object instance) =>
            instance != null && (!(instance is Object unityObject) || unityObject != null);

        public static void Bind(IDesktopSession session)
        {
            if (IsAlive(session))
            {
                _current = session;
            }
        }

        public static void Unbind(IDesktopSession session)
        {
            if (ReferenceEquals(_current, session))
            {
                _current = null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _current = null;
    }
}
