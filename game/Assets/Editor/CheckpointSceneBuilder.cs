using System.IO;
using EchoesNorth.Gameplay;
using EchoesNorth.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// Builds the checkpoint scene from code. Run it again after changing the layout.
    /// Edits made by hand in the scene are lost when it runs.
    /// </summary>
    public static class CheckpointSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Checkpoint.unity";
        // The sky picture was turned to match. See assets-source/soften_sky.py.
        private const float SunYaw = -35;

        [MenuItem("Echoes/Rebuild checkpoint scene")]
        public static void Build()
        {
            PeopleBuilder.Build();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();

            var scenery = new Scenery();
            scenery.Ground();
            scenery.Hut();
            scenery.Shelter();
            scenery.SmallThings();
            scenery.Palms(new[]
            {
                new Vector3(-11.4f, 0, 13), new Vector3(10.8f, 0, 12), new Vector3(-11.3f, 0, -14), new Vector3(11.4f, 0, -8.5f), new Vector3(-10.5f, 0, 28),
                new Vector3(11.5f, 0, 30), new Vector3(-12, 0, 19), new Vector3(-9.8f, 0, 41), new Vector3(11.2f, 0, 44), new Vector3(-11.6f, 0, -31),
                new Vector3(11.7f, 0, -24), new Vector3(10.9f, 0, -40), new Vector3(-10.2f, 0, -46), new Vector3(-11.8f, 0, 6.2f)
            });
            var arm = scenery.Barrier(new Vector3(4.2f, 0, 5));
            var bus = scenery.Bus(new Vector3(-1.2f, 0, -2.5f));
            Wall(new Vector3(-12f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(12.2f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(0, 1, -26), new Vector3(26, 4, 1));
            Wall(new Vector3(0, 1, 9), new Vector3(26, 4, 1));

            // The queue.
            var teacher = Person("yogarani", "Yogarani", new Vector3(2.6f, 0, 2.6f), 100);
            var patient = Person("sickman", "Sick man", new Vector3(2.8f, 0, -0.4f), 60);
            var queue = new[] { "man1", "woman2", "man3", "man2" };
            for (var i = 0; i < queue.Length; i++)
                Person(queue[i], "Traveller", new Vector3(2.7f + 0.25f * (i % 2), 0, -2.3f - 1.75f * i), new[] { 12, -15, 40, -5 }[i]);

            // Nimal, in plain army green.
            var player = Person("nimal", "Nimal", new Vector3(6, 0, 1), 250);
            Object.DestroyImmediate(player.GetComponent<Collider>());
            var body = player.gameObject.AddComponent<CharacterController>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.74f;
            body.skinWidth = 0.02f;
            body.radius = 0.32f;
            var movement = player.gameObject.AddComponent<PlayerMovement>();
            var target = new GameObject("Camera target").transform;
            target.SetParent(player, false);
            target.localPosition = new Vector3(0, 1.45f, 0);
            Set(movement, "cameraTarget", target);

            var camera = new GameObject("Camera") { tag = "MainCamera" };
            var lens = camera.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.Skybox;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 400;
            var quality = camera.AddComponent<UniversalAdditionalCameraData>();
            quality.renderPostProcessing = true;
            quality.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camera.AddComponent<AudioListener>();
            camera.AddComponent<CinemachineBrain>();
            var follow = new GameObject("Follow camera").AddComponent<CinemachineCamera>();
            follow.Follow = target;
            follow.Lens.FieldOfView = 50;
            follow.Lens.NearClipPlane = 0.1f;
            follow.Lens.FarClipPlane = 400;
            var rig = follow.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            rig.ShoulderOffset = new Vector3(0.45f, 0.1f, 0);
            rig.VerticalArmLength = 0.25f;
            rig.CameraDistance = 3.6f;
            rig.AvoidObstacles.Enabled = true;
            rig.AvoidObstacles.IgnoreTag = "Player";
            rig.AvoidObstacles.CameraRadius = 0.2f;
            foreach (var t in player.GetComponentsInChildren<Transform>()) t.gameObject.tag = "Player";

            var world = new GameObject("Checkpoint").AddComponent<CheckpointWorld>();
            world.start = Marker("Start", new Vector3(6, 0.05f, 1), 280);
            world.teacher = teacher;
            world.patient = patient;
            world.shade = Marker("Shade", new Vector3(-8.95f, 0, -2), 90);
            world.crank = Marker("Crank", new Vector3(4.2f, 0, 4), 0);
            world.barrierArm = arm;
            world.bus = bus;

            var game = new GameObject("Game").AddComponent<GameController>();
            Set(game, "player", movement);
            Set(game, "world", world);

            var ui = new GameObject("Interface");
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = Panel();
            var gameUi = ui.AddComponent<GameUI>();
            Set(gameUi, "game", game);
            Set(gameUi, "style", Asset<StyleSheet>("Assets/UI/Game.uss"));
            Set(gameUi, "latin", Asset<Font>("Assets/Fonts/NotoSans.ttf"));
            Set(gameUi, "sinhala", Asset<Font>("Assets/Fonts/NotoSansSinhala.ttf"));
            Set(gameUi, "tamil", Asset<Font>("Assets/Fonts/NotoSansTamil.ttf"));

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Checkpoint scene rebuilt.");
        }

        private static T Asset<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        private static void Set(Object owner, string field, Object value)
        {
            var so = new SerializedObject(owner);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PanelSettings Panel()
        {
            const string path = "Assets/UI/Panel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panel, path);
            }
            panel.themeStyleSheet = Asset<ThemeStyleSheet>("Assets/UI/Theme.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.match = 0.5f;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static void Wall(Vector3 position, Vector3 size)
        {
            var wall = new GameObject("Edge of the scene").AddComponent<BoxCollider>();
            wall.transform.position = position;
            wall.size = size;
            // The camera may pass through the invisible edges.
            wall.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        }

        private static Transform Marker(string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return t;
        }

        private static Transform Person(string model, string name, Vector3 position, float yaw)
        {
            var root = ((GameObject)PrefabUtility.InstantiatePrefab(PeopleBuilder.Prefab(model))).transform;
            root.name = name;
            var body = root.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.8f;
            body.radius = 0.28f;
            root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return root;
        }

        private static void Light()
        {
            var sky = PeopleBuilder.Keep("scene sky.mat", () => new Material(Shader.Find("Skybox/Cubemap")));
            var picture = Asset<Cubemap>("Assets/Art/Surfaces/sky.hdr");
            sky.SetTexture("_Tex", picture);
            sky.SetFloat("_Exposure", 1.0f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            // The late morning sun, lined up with the one in the sky picture.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.82f);
            sun.intensity = 2.1f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48, SunYaw, 0);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.60f, 0.68f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.56f, 0.52f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.27f, 0.21f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = picture;
            RenderSettings.reflectionIntensity = 0.8f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.70f, 0.77f, 0.82f);
            RenderSettings.fogDensity = 0.0055f;

            var profile = PeopleBuilder.Keep("scene look.asset", ScriptableObject.CreateInstance<VolumeProfile>);
            T Effect<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var found)) return found;
                found = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(found, profile);
                return found;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = Effect<Bloom>();
            bloom.intensity.Override(0.25f);
            bloom.threshold.Override(1.1f);
            var colour = Effect<ColorAdjustments>();
            colour.postExposure.Override(0.15f);
            colour.contrast.Override(8);
            colour.saturation.Override(-4);
            Effect<Vignette>().intensity.Override(0.18f);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
