using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class JumpAssistStateTests
    {
        private const float DeltaTime = 1f / 60f;

        [Test]
        public void GroundedJump_IsConsumedImmediately()
        {
            var state = new JumpAssistState();

            Assert.That(state.Tick(DeltaTime, true, true), Is.True);
            Assert.That(state.Tick(DeltaTime, true, false), Is.False);
        }

        [Test]
        public void AirPress_IsBufferedUntilLanding()
        {
            var state = new JumpAssistState();

            Assert.That(state.Tick(DeltaTime, false, true), Is.False);
            Assert.That(state.Tick(DeltaTime, true, false), Is.True);
        }

        [Test]
        public void CoyoteTime_AllowsJumpJustAfterLeavingGround()
        {
            var state = new JumpAssistState();

            state.Tick(DeltaTime, true, false);
            Assert.That(state.Tick(DeltaTime, false, true), Is.True);
        }

        [Test]
        public void BufferExpires_BeforeLanding_DoesNotJump()
        {
            var state = new JumpAssistState();

            state.Tick(DeltaTime, false, true);
            for (var frame = 0; frame < 6; frame++)
            {
                state.Tick(DeltaTime, false, false);
            }

            Assert.That(state.Tick(DeltaTime, true, false), Is.False);
        }

        [Test]
        public void CoyoteExpires_BeforePress_DoesNotJump()
        {
            var state = new JumpAssistState();

            state.Tick(DeltaTime, true, false);
            for (var frame = 0; frame < 5; frame++)
            {
                state.Tick(DeltaTime, false, false);
            }

            Assert.That(state.Tick(DeltaTime, false, true), Is.False);
        }

        [Test]
        public void Pause_DiscardsBufferedPressButPreservesLedgeGrace()
        {
            var state = new JumpAssistState();
            state.Tick(DeltaTime, false, true);
            state.CancelBufferedJump();
            Assert.That(state.Tick(DeltaTime, true, false), Is.False);

            state.CancelBufferedJump();
            Assert.That(state.Tick(DeltaTime, false, true), Is.True);
        }

        [Test]
        public void Reset_ClearsBufferedJump()
        {
            var state = new JumpAssistState();

            state.Tick(DeltaTime, false, true);
            state.Reset();

            Assert.That(state.Tick(DeltaTime, true, false), Is.False);
        }
    }
}
