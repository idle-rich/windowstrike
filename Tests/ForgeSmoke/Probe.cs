using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using ChildhoodForge;
using WindowStrike.RuntimeDesktop;

public sealed class Probe
{
    [UnityTest]
    public IEnumerator GameLoadsAndPauseRestoresState()
    {
        yield return SceneManager.LoadSceneAsync("DesktopPrototype");
        yield return null;
        var camera = Camera.main;
        Assert.NotNull(camera);
        Assert.IsTrue(camera.isActiveAndEnabled);
        Assert.AreEqual(0, camera.targetDisplay);
        Assert.IsNull(camera.targetTexture);
        Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
        Assert.AreEqual(0f, camera.backgroundColor.a);
        var host = Object.FindObjectOfType<DesktopRuntime>();
        var game = GameObject.Find("Game");
        Assert.NotNull(game);
        Assert.NotNull(game.GetComponent("ForgeGame"));
        Assert.NotNull(GameObject.Find("Entry started"));
        Assert.NotNull(host);
        Assert.That(host.SourceMode, Is.EqualTo(DesktopWindowSourceMode.Simulated));
        var focus = OverlayKeyboardFocus.Instance;
        Assert.NotNull(focus);
        Assert.AreEqual(1, Object.FindObjectsOfType<OverlayKeyboardFocus>().Length);
        focus.PauseOnFocusLoss = false;
        focus.SetManualPause(false);
        Time.timeScale = 0.75f;
        AudioListener.pause = false;
        var sim = host.GetComponent<WindowStrike.Simulation.SimulatedDesktopRuntime>();
        sim.SendMessage("AddDefaultWindow", SendMessageOptions.RequireReceiver);
        yield return new WaitForSecondsRealtime(0.25f);
        Assert.AreEqual(1, host.Registry.Count);
        focus.SetManualPause(true);
        yield return null;
        Assert.IsTrue(DesktopRuntimeProfile.IsPaused);
        Assert.IsTrue(AudioListener.pause);
        Assert.AreEqual(0f, Time.timeScale);
        focus.SetManualPause(false);
        yield return null;
        Assert.IsFalse(DesktopRuntimeProfile.IsPaused);
        Assert.IsFalse(AudioListener.pause);
        Assert.AreEqual(0.75f, Time.timeScale);
        Time.timeScale = 1f;
    }
}
