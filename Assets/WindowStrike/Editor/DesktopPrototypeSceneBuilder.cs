using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using WindowStrike.Simulation;

namespace WindowStrike.EditorTools
{
    /// <summary>
    /// Derives the desktop battlefield from the complete upstream first-level
    /// scene. It preserves the real HUD, effects, player spawn/network flow and
    /// camera, while replacing the scrolling Tilemap with an invisible
    /// screen-bottom floor and simulated window platforms.
    /// </summary>
    public static class DesktopPrototypeSceneBuilder
    {
        private const string SourceScenePath = "Assets/Scenes/Main.unity";
        private const string SceneDirectory = "Assets/WindowStrike/Scenes";
        private const string DestinationScenePath = SceneDirectory + "/DesktopPrototype.unity";

        [MenuItem("WindowStrike/Rebuild Desktop Prototype Scene")]
        public static void Rebuild()
        {
            Directory.CreateDirectory(SceneDirectory);

            var scene = EditorSceneManager.OpenScene(SourceScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, DestinationScenePath, false))
            {
                throw new InvalidOperationException(
                    $"Could not create {DestinationScenePath} from {SourceScenePath}");
            }

            ClearUpstreamTilemaps();
            ConfigureFixedCamera();
            ConfigureSpawnPoints();
            BuildScreenFloor();
            AddDesktopGameplayRuntime();

            if (!EditorSceneManager.SaveScene(SceneManager.GetActiveScene()))
            {
                throw new InvalidOperationException(
                    $"Could not save rebuilt desktop scene at {DestinationScenePath}");
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/Title.unity", true),
                new EditorBuildSettingsScene(DestinationScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Rebuilt WindowStrike desktop scene at {DestinationScenePath}");
        }

        private static void ClearUpstreamTilemaps()
        {
            var tilemapNames = new[]
            {
                "Ground",
                "Bank",
                "WaterGround",
                "Background",
                "Enemy",
                "MapObject"
            };

            for (var index = 0; index < tilemapNames.Length; index++)
            {
                var tilemapObject = GameObject.Find(tilemapNames[index]);
                if (tilemapObject == null)
                {
                    throw new InvalidOperationException(
                        $"Upstream scene is missing Tilemap '{tilemapNames[index]}'");
                }

                tilemapObject.GetComponent<Tilemap>().ClearAllTiles();
            }

            SetActiveIfFound("CamFollower", false);
            SetActiveIfFound("VirtualCamera", false);
            SetActiveIfFound("VCamArea", false);
            // The scrolling level's wall at x=-18 overlaps the desktop spawn.
            // Only the camera's LeftWall / RightWall should constrain the player.
            SetActiveIfFound("Grid/AirWall", false);
        }

        private static void ConfigureFixedCamera()
        {
            var camera = Camera.main;
            if (camera == null)
            {
                throw new InvalidOperationException("Upstream Main scene has no tagged Main Camera");
            }

            camera.orthographic = true;
            // At the prototype's fixed 16:9 resolution this exposes exactly
            // 48 world units across the desktop battlefield.
            camera.orthographicSize = 13.5f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.backgroundColor = new Color(0.015f, 0.02f, 0.035f, 0f);
        }

        private static void ConfigureSpawnPoints()
        {
            // Start below the camera midpoint so the player must actually climb
            // the desktop windows before the 30-second boss clock begins.
            SetPosition("P1SpawnPos", new Vector3(-18f, -4f, 0f));
            SetPosition("P2SpawnPos", new Vector3(-15f, -4f, 0f));
            SetPosition("ExitPos", new Vector3(20f, -4f, 0f));
        }

        private static void BuildScreenFloor()
        {
            var collisionTilemaps = new[] { "Ground", "Bank", "WaterGround" };
            for (var tilemapIndex = 0;
                 tilemapIndex < collisionTilemaps.Length;
                 tilemapIndex++)
            {
                var tilemapObject = GameObject.Find(collisionTilemaps[tilemapIndex]);
                if (tilemapObject == null)
                {
                    throw new InvalidOperationException(
                        $"Upstream scene is missing Tilemap '{collisionTilemaps[tilemapIndex]}'");
                }

                var colliders = tilemapObject.GetComponents<Collider2D>();
                for (var colliderIndex = 0;
                     colliderIndex < colliders.Length;
                     colliderIndex++)
                {
                    colliders[colliderIndex].enabled = false;
                }
            }

            var groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0)
            {
                throw new InvalidOperationException("The upstream Ground layer is missing");
            }

            // The camera shows y=-13.5 at its bottom edge. A collider whose top
            // is exactly there turns the full screen bottom into an invisible,
            // continuous floor without drawing grass, rock, bank or water art.
            var floor = new GameObject("WindowStrike Screen Bottom Floor");
            floor.layer = groundLayer;
            floor.transform.position = new Vector3(0f, -14.5f, 0f);
            var floorCollider = floor.AddComponent<BoxCollider2D>();
            floorCollider.size = new Vector2(52f, 2f);
        }

        private static void AddDesktopGameplayRuntime()
        {
            var oldRoot = GameObject.Find("WindowStrike Desktop Runtime");
            if (oldRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRoot);
            }

            var runtimeRoot = new GameObject("WindowStrike Desktop Runtime");
            var spawner = runtimeRoot.AddComponent<DesktopEnemySpawnerRuntime>();
            var enemyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/Enemy/Enemy0/Enemy0.prefab");
            if (enemyPrefab == null)
            {
                throw new InvalidOperationException("Could not load upstream Enemy0 prefab");
            }

            spawner.Configure(enemyPrefab);
            EditorUtility.SetDirty(spawner);

            var fixedEnemyDeployment =
                runtimeRoot.AddComponent<DesktopFixedEnemyDeploymentRuntime>();
            var battery0Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/MapObject/Battery0/Battery0.prefab");
            var battery1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/MapObject/Battery1/Battery1.prefab");
            var enemy1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/Enemy/Enemy1/Enemy1.prefab");
            var enemy2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/Enemy/Enemy2/Enemy2.prefab");
            if (battery0Prefab == null
                || battery1Prefab == null
                || enemy1Prefab == null
                || enemy2Prefab == null)
            {
                throw new InvalidOperationException(
                    "Could not load upstream fixed-enemy prefabs");
            }

            fixedEnemyDeployment.Configure(
                battery0Prefab,
                battery1Prefab,
                enemy1Prefab,
                enemy2Prefab);
            EditorUtility.SetDirty(fixedEnemyDeployment);

            var flyingAmmoBoxRuntime =
                runtimeRoot.AddComponent<DesktopFlyingAmmoBoxRuntime>();
            var flyingAmmoBoxPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/MapObject/FlyAmmoBox/FlyAmmoBox.prefab");
            if (flyingAmmoBoxPrefab == null)
            {
                throw new InvalidOperationException(
                    "Could not load upstream FlyAmmoBox prefab");
            }

            flyingAmmoBoxRuntime.Configure(flyingAmmoBoxPrefab);
            EditorUtility.SetDirty(flyingAmmoBoxRuntime);

            var bossFlow = runtimeRoot.AddComponent<DesktopBossFlowRuntime>();
            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Prefabs/MapObject/Boss/Boss.prefab");
            if (bossPrefab == null)
            {
                throw new InvalidOperationException("Could not load upstream Boss prefab");
            }

            bossFlow.Configure(bossPrefab);
            EditorUtility.SetDirty(bossFlow);

            runtimeRoot.AddComponent<DesktopRoundFlowRuntime>();
        }

        private static void SetPosition(string objectName, Vector3 position)
        {
            var target = GameObject.Find(objectName);
            if (target == null)
            {
                throw new InvalidOperationException(
                    $"Upstream scene is missing required object '{objectName}'");
            }

            target.transform.position = position;
        }

        private static void SetActiveIfFound(string objectName, bool active)
        {
            var target = GameObject.Find(objectName);
            if (target != null)
            {
                target.SetActive(active);
            }
        }
    }
}
