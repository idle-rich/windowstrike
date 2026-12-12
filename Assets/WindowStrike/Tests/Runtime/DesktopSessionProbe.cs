using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Tests
{
    // Use distinct instances for sessions and players to exercise Unity's destroyed-object semantics.
    public sealed class DesktopSessionProbe : ScriptableObject, IDesktopSession, IDesktopPlayer
    {
        public IDesktopPlayer Player { get; set; }
        public bool GameEnd { get; set; }
        public void RequestWindowStrikeReplay() { }

        public bool IsDead { get; set; }
        public bool CanControl { get; set; } = true;
        public int LifeCount { get; set; }
        public Vector3 Position => Vector3.zero;
        public Vector3 RespawnPosition => Vector3.zero;
        public Vector2 MoveValue { set { } }
        public bool JumpTrigger { set { } }
        public bool FireTrigger { set { } }

        public void RestartWindowStrikeAttempt()
        {
            IsDead = false;
            CanControl = true;
        }
    }
}
