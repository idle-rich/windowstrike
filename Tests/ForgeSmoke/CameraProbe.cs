using System;
using ChildhoodForge.EditorTools;
using UnityEngine;
using UnityEngine.SceneManagement;

// Copied only into the smoke project's Editor folder. All mutations below are
// in memory, after the builder has saved the clean scene for PlayMode.
public static class CameraProbe
{
    public static void RebuildAndCheck()
    {
        ForgeSceneBuilder.Rebuild();
        var scene = SceneManager.GetActiveScene();
        var main = Camera.main;
        ForgeBuild.ValidateDesktopCameras(scene);

        main.backgroundColor = Color.black;
        ExpectRejected(scene, "opaque main camera");
        main.backgroundColor = Color.clear;
        main.clearFlags = CameraClearFlags.Skybox;
        ExpectRejected(scene, "skybox");
        main.clearFlags = CameraClearFlags.SolidColor;
        main.enabled = false;
        ExpectRejected(scene, "inactive main camera");
        main.enabled = true;

        var extra = new GameObject("Extra").AddComponent<Camera>();
        extra.clearFlags = CameraClearFlags.Depth;
        ForgeBuild.ValidateDesktopCameras(scene);
        extra.clearFlags = CameraClearFlags.SolidColor;
        extra.backgroundColor = Color.black;
        ExpectRejected(scene, "opaque second camera");

        var texture = new RenderTexture(32, 32, 0);
        extra.targetTexture = texture;
        ForgeBuild.ValidateDesktopCameras(scene);
        UnityEngine.Object.DestroyImmediate(extra.gameObject);
        UnityEngine.Object.DestroyImmediate(texture);
    }

    private static void ExpectRejected(Scene scene, string configuration)
    {
        try
        {
            ForgeBuild.ValidateDesktopCameras(scene);
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException($"Unexpectedly accepted {configuration}.");
    }
}
