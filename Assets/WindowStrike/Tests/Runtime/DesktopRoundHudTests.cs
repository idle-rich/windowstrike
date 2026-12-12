using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using WindowStrike.Gameplay;
using WindowStrike.RuntimeDesktop;
using WindowStrike.Simulation;

namespace WindowStrike.Tests
{
    public sealed class DesktopRoundHudTests
    {
        private DesktopSessionProbe _session;
        private IDesktopSession _previous;
        private WindowStrikeGameMode _previousMode;
        private GameObject _root;
        private GameObject[] _icons;
        private Image _result;
        private Text _heading;
        private DesktopRoundFlowRuntime _round;

        [SetUp]
        public void SetUp()
        {
            _previousMode = WindowStrikeRunSettings.CurrentMode;
            _previous = DesktopGameplaySession.Current;
            _session = ScriptableObject.CreateInstance<DesktopSessionProbe>();
            _session.Player = _session;
            DesktopGameplaySession.Bind(_session);

            _root = new GameObject("HUD", typeof(RectTransform), typeof(Canvas));
            _round = _root.AddComponent<DesktopRoundFlowRuntime>();
            var panel = Child<HorizontalLayoutGroup>(_root.transform);
            _icons = new GameObject[4];
            for (var i = 0; i < _icons.Length; ++i)
                _icons[i] = Child<Image>(panel.transform).gameObject;
            _result = Child<Image>(_root.transform);
            _heading = Child<Text>(_result.transform);
            _result.gameObject.SetActive(false);
            _round.BindHud(_root.GetComponent<Canvas>(), _icons, _result, _heading);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            DesktopGameplaySession.Unbind(_session);
            Object.DestroyImmediate(_session);
            DesktopGameplaySession.Bind(_previous);
            WindowStrikeRunSettings.SelectMode(_previousMode);
        }

        [TestCase(WindowStrikeGameMode.Hard, 1)]
        [TestCase(WindowStrikeGameMode.Classic, 3)]
        [TestCase(WindowStrikeGameMode.Cheat, 1)]
        public void UsesTheSceneIconsIncludingTheActiveLife(WindowStrikeGameMode mode, int expected)
        {
            WindowStrikeRunSettings.SelectMode(mode);
            _session.LifeCount = WindowStrikeRunSettings.CurrentRules.InitialReserveLives;
            _round.RefreshHud();
            for (var i = 0; i < 3; ++i)
                Assert.AreEqual(i < expected, _icons[i].activeInHierarchy);
            Assert.IsFalse(_result.gameObject.activeInHierarchy);
            if (mode == WindowStrikeGameMode.Cheat)
                Assert.AreEqual("INFINITE", _icons[0].transform.parent.Find("Mode").GetComponent<Text>().text);
        }

        [Test]
        public void OnlyFinalDeathShowsTheExistingGameOverArtAndRetry()
        {
            WindowStrikeRunSettings.SelectMode(WindowStrikeGameMode.Classic);
            _session.IsDead = true;
            _session.LifeCount = 0;
            _round.RefreshHud();
            Assert.IsTrue(_icons[0].activeInHierarchy);
            Assert.IsFalse(_icons[3].activeInHierarchy);

            _session.LifeCount = -1;
            _round.RefreshHud();
            Assert.IsFalse(_icons[0].activeInHierarchy);
            Assert.IsTrue(_icons[3].activeInHierarchy);
            Assert.IsFalse(_heading.gameObject.activeInHierarchy);
            Assert.IsTrue(_result.transform.Find("Retry").GetComponent<Button>().isActiveAndEnabled);

            _session.RestartWindowStrikeAttempt();
            _session.LifeCount = 2;
            _round.RefreshHud();
            Assert.IsFalse(_result.gameObject.activeInHierarchy);
            Assert.IsTrue(_icons[2].activeInHierarchy);
        }

        [TestCase(160, 100, true)]
        [TestCase(1280, 720, false)]
        [TestCase(2940, 1912, true)]
        public void ResumeLabelsStayInsideTheNativeHitArea(int width, int height, bool cursor)
        {
            var bounds = DesktopResumeControl.Bounds(new Rect(3, 22, width, height));
            var title = DesktopStatusStrip.ResumeRow(bounds, "CONTINUE GAME".Length, cursor, false);
            var hint = DesktopStatusStrip.ResumeRow(bounds, "CTRL OPT R".Length, false, true);
            Assert.GreaterOrEqual(title.xMin - (cursor ? 2.65f * title.height : 0), bounds.xMin);
            Assert.LessOrEqual(title.xMax, bounds.xMax);
            Assert.GreaterOrEqual(title.yMin - title.height / 8, bounds.yMin);
            Assert.Less(title.yMax + title.height / 8, hint.yMin);
            Assert.LessOrEqual(hint.yMax, bounds.yMax);
            Assert.GreaterOrEqual(hint.xMin, bounds.xMin);
            Assert.LessOrEqual(hint.xMax, bounds.xMax);
        }

        [Test]
        public void ExistingMenuAtlasCoversResumeLabelsAndShortcuts()
        {
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Data/Font/ContraPixel.fontsettings");
            Assert.IsNotNull(font.material.mainTexture);
            foreach (var c in "CONTINUE GAME ESC")
            {
                if (c == ' ') continue;
                Assert.IsTrue(font.GetCharacterInfo(c, out var glyph), c.ToString());
                Assert.Greater(glyph.uvTopRight.x, glyph.uvBottomLeft.x);
                Assert.Greater(glyph.uvTopRight.y, glyph.uvBottomLeft.y);
            }
        }

        private static T Child<T>(Transform parent) where T : Component
        {
            var go = new GameObject(typeof(T).Name, typeof(RectTransform), typeof(T));
            go.transform.SetParent(parent, false);
            return go.GetComponent<T>();
        }
    }
}
