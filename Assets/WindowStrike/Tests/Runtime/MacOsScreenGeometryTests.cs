using NUnit.Framework;
using UnityEngine;
using WindowStrike.RuntimeDesktop;

namespace WindowStrike.Tests
{
    public sealed class MacOsScreenGeometryTests
    {
        [TestCase(0, 0)]
        [TestCase(2, 2)]
        [TestCase(2, 1418)]
        [TestCase(2180, 1)]
        public void CollapsedTitleRecoversBothDimensions(int width, int height)
        {
            var target = MacOsScreenGeometry.TitleSize(
                new Vector2Int(width, height), new Vector2Int(2940, 1688));
            Assert.That(target, Is.EqualTo(new Vector2Int(1920, 1080)));
        }

        [TestCase(2940, 1912, 2940, 1688)]
        [TestCase(2, 2, 1280, 680)]
        [TestCase(1920, 1080, 2940, 1688)]
        public void FittedTitleStaysOnScreenAndDoesNotShrinkAgain(int w, int h, int screenW, int screenH)
        {
            var visible = new Vector2Int(screenW, screenH);
            var target = MacOsScreenGeometry.TitleSize(new Vector2Int(w, h), visible);
            Assert.That(target.x, Is.InRange(480, (int)(screenW * 0.90)));
            Assert.That(target.y, Is.InRange(300, (int)(screenH * 0.84)));
            Assert.That(MacOsScreenGeometry.TitleSize(target, visible), Is.EqualTo(target));
        }
    }
}
