using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class ActionPressStateTests
    {
        [Test]
        public void NativeHoldAndDelayedUnityEvent_TriggerOnlyOnce()
        {
            var key = new ActionPressState();

            Assert.That(key.Sample(true, false), Is.True);
            Assert.That(key.Sample(true, true), Is.False);
            Assert.That(key.Sample(true, false), Is.False);
            Assert.That(key.Sample(false, false), Is.False);
            Assert.That(key.Sample(true, true), Is.True);
        }

        [Test]
        public void ShortTapsBetweenNativeSamples_AreNotLost()
        {
            var key = new ActionPressState();

            Assert.That(key.Sample(false, true), Is.True);
            Assert.That(key.Sample(false, true), Is.True);
            Assert.That(key.Sample(false, false), Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResumingWithHeldKey_RequiresReleaseBeforeNextPress(bool heldBeforePause)
        {
            var key = new ActionPressState();
            key.Sample(heldBeforePause, heldBeforePause);
            key.RequireRelease();

            Assert.That(key.Sample(true, true), Is.False);
            Assert.That(key.Sample(true, false), Is.False);
            Assert.That(key.Sample(false, false), Is.False);
            Assert.That(key.Sample(true, false), Is.True);
        }
    }
}
