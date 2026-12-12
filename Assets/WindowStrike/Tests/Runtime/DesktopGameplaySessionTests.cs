using NUnit.Framework;
using UnityEngine;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Tests
{
    public sealed class DesktopGameplaySessionTests
    {
        private IDesktopSession _previous;
        private DesktopSessionProbe _session;
        private DesktopSessionProbe _other;
        private DesktopSessionProbe _player;

        [SetUp]
        public void SetUp()
        {
            _previous = DesktopGameplaySession.Current;
            DesktopGameplaySession.Unbind(_previous);

            _session = ScriptableObject.CreateInstance<DesktopSessionProbe>();
            _other = ScriptableObject.CreateInstance<DesktopSessionProbe>();
            _player = ScriptableObject.CreateInstance<DesktopSessionProbe>();
        }

        [TearDown]
        public void TearDown()
        {
            DesktopGameplaySession.Unbind(_session);
            DesktopGameplaySession.Unbind(_other);
            DesktopGameplaySession.Bind(_previous);
            Object.DestroyImmediate(_player);
            Object.DestroyImmediate(_other);
            Object.DestroyImmediate(_session);
        }

        [Test]
        public void UnboundSession_HasNoPlayer()
        {
            Assert.That(DesktopGameplaySession.Current, Is.Null);
            Assert.That(DesktopGameplaySession.Player, Is.Null);
        }

        [Test]
        public void LateUnbind_DoesNotClearReplacement()
        {
            DesktopGameplaySession.Bind(_session);
            _other.Player = _player;
            DesktopGameplaySession.Bind(_other);
            DesktopGameplaySession.Unbind(_session);

            Assert.That(DesktopGameplaySession.Current, Is.SameAs(_other));
            Assert.That(DesktopGameplaySession.Player, Is.SameAs(_player));
        }

        [Test]
        public void SessionResolvesDelayedAndReplacedPlayerWithoutRebinding()
        {
            DesktopGameplaySession.Bind(_session);
            Assert.That(DesktopGameplaySession.Player, Is.Null);
            _session.Player = _player;
            Assert.That(DesktopGameplaySession.Player, Is.SameAs(_player));
            _session.Player = _other;
            Assert.That(DesktopGameplaySession.Player, Is.SameAs(_other));
        }

        [Test]
        public void DeadPlayerWithoutControl_RemainsAvailableForRetry()
        {
            _session.Player = _player;
            DesktopGameplaySession.Bind(_session);
            _player.IsDead = true;
            _player.CanControl = false;

            Assert.That(DesktopGameplaySession.Player, Is.SameAs(_player));
            DesktopGameplaySession.Player.RestartWindowStrikeAttempt();
            Assert.That(_player.IsDead, Is.False);
            Assert.That(_player.CanControl, Is.True);
        }

        [Test]
        public void Playability_FollowsCurrentControlAndOutcome()
        {
            DesktopGameplaySession.Bind(_session);
            Assert.AreEqual(GameSessionState.WaitingForPlayer, DesktopGameplaySession.State);
            _session.Player = _player;
            Assert.IsTrue(DesktopGameplaySession.IsPlaying);

            _player.CanControl = false;
            Assert.IsFalse(DesktopGameplaySession.IsPlaying);
            _session.GameEnd = true;
            Assert.AreEqual(GameSessionState.Victory, DesktopGameplaySession.State);
            Assert.IsFalse(DesktopGameplaySession.IsPlaying);

            _session.Player = null;
            Assert.AreEqual(GameSessionState.WaitingForPlayer, DesktopGameplaySession.State);
        }

        [Test]
        public void DestroyedPlayer_ResolvesToNullEvenThroughInterface()
        {
            _session.Player = _player;
            DesktopGameplaySession.Bind(_session);
            Object.DestroyImmediate(_player);

            Assert.That(DesktopGameplaySession.IsAlive(_session.Player), Is.False);
            Assert.That(DesktopGameplaySession.Player, Is.Null);
            Assert.That(DesktopGameplaySession.Current, Is.SameAs(_session));
        }

        [Test]
        public void DestroyedSession_CannotExposeSurvivingPlayer()
        {
            _session.Player = _player;
            DesktopGameplaySession.Bind(_session);
            Object.DestroyImmediate(_session);

            Assert.That(DesktopGameplaySession.Current, Is.Null);
            Assert.That(DesktopGameplaySession.Player, Is.Null);
        }
    }
}
