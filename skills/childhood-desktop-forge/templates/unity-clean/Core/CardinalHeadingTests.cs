using NUnit.Framework;
using WindowStrike.Gameplay;

namespace WindowStrike.Tests
{
    public sealed class CardinalHeadingTests
    {
        [TestCase(0, 0, true, Heading.Left)]
        [TestCase(1, 1, true, Heading.Right)]
        [TestCase(1, 1, false, Heading.Up)]
        [TestCase(-1, -1, true, Heading.Left)]
        [TestCase(0.2f, -0.6f, true, Heading.Down)]
        public void ResolvesOneAxis(float x, float y, bool horizontal, Heading expected)
        {
            Assert.That(CardinalHeading.Resolve(Heading.Left, x, y, horizontal), Is.EqualTo(expected));
        }
    }
}
