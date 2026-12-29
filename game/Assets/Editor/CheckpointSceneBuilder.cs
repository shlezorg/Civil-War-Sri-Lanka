using System.Collections.Generic;
using System.IO;
using EchoesNorth.Gameplay;
using EchoesNorth.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// Builds the grey-box checkpoint scene from code. Run it again after changing the layout.
    /// Edits made by hand in the scene are lost when it runs.
    /// </summary>
    public static class CheckpointSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Checkpoint.unity";
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

        [MenuItem("Echoes/Rebuild checkpoint scene")]
        public static void Build()
        {
            Materials.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.52f, 0.48f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.80f, 0.82f, 0.78f);
            RenderSettings.fogStartDistance = 35;
            RenderSettings.fogEndDistance = 130;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.82f);
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(58, -35, 0);

            // Ground: a causeway road between two sheets of shallow water.
            Box("Water", new Vector3(0, -0.6f, 0), new Vector3(300, 0.2f, 300), "Water", new Color(0.45f, 0.58f, 0.60f));
            Box("Bank", new Vector3(0, -0.5f, 0), new Vector3(26, 1, 120), "Earth", new Color(0.62f, 0.36f, 0.24f));
            Box("Road", new Vector3(0, 0.01f, 0), new Vector3(7, 0.04f, 120), "Road", new Color(0.50f, 0.46f, 0.42f));
            Wall(new Vector3(-12.5f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(12.5f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(0, 1, -26), new Vector3(26, 4, 1));
            Wall(new Vector3(0, 1, 9), new Vector3(26, 4, 1));

            // Guard hut and barrier.
            var tin = new Color(0.55f, 0.56f, 0.55f);
            var wood = new Color(0.42f, 0.29f, 0.18f);
            Box("Hut wall back", new Vector3(11.4f, 1.4f, 4), new Vector3(0.2f, 2.8f, 4), "Wood", wood);
            Box("Hut wall side", new Vector3(10.2f, 1.4f, 6), new Vector3(2.4f, 2.8f, 0.2f), "Wood", wood);
            Box("Hut roof", new Vector3(10.4f, 3f, 4), new Vector3(3f, 0.12f, 5), "Tin", tin).transform.rotation = Quaternion.Euler(0, 0, 6);
            for (var i = 0; i < 6; i++)
                Box("Sandbags", new Vector3(5.4f, 0.2f + 0.35f * (i / 3), 5 + 0.9f * (i % 3)), new Vector3(0.5f, 0.34f, 0.85f), "Sandbag", new Color(0.70f, 0.62f, 0.45f));
            Box("Barrier post", new Vector3(4.2f, 0.6f, 5), new Vector3(0.35f, 1.2f, 0.35f), "Wood", wood);
            var arm = new GameObject("Barrier arm").transform;
            arm.position = new Vector3(4.2f, 1.1f, 5);
            for (var i = 0; i < 8; i++)
            {
                var red = i % 2 == 0;
                var part = Box("Barrier part", Vector3.zero, new Vector3(1, 0.14f, 0.14f), red ? "Red" : "White", red ? new Color(0.68f, 0.14f, 0.12f) : new Color(0.92f, 0.90f, 0.85f));
                part.transform.SetParent(arm, false);
                part.transform.localPosition = new Vector3(-0.5f - i, 0, 0);
            }

            // Shelter: the only shade on the road.
            foreach (var x in new[] { -10f, -6.5f })
                foreach (var z in new[] { -4f, 0f })
                    Box("Shelter pole", new Vector3(x, 1.2f, z), new Vector3(0.14f, 2.4f, 0.14f), "Wood", wood);
            Box("Shelter roof", new Vector3(-8.25f, 2.45f, -2), new Vector3(4.6f, 0.15f, 5.2f), "Thatch", new Color(0.60f, 0.50f, 0.30f));
            Box("Bench", new Vector3(-9.4f, 0.25f, -2), new Vector3(0.6f, 0.5f, 3), "Wood", wood);

            var bus = Bus(new Vector3(-1.2f, 0, -2.5f));
            foreach (var p in new[] { new Vector3(-11, 0, 14), new Vector3(10.5f, 0, 12), new Vector3(-11, 0, -14), new Vector3(11, 0, -9), new Vector3(-10.5f, 0, 28), new Vector3(11, 0, 30) })
                Palm(p);

            // The queue.
            var teacher = Person("Yogarani", new Vector3(2.6f, 0, 2.6f), 200, new Color(0.60f, 0.20f, 0.36f), new Color(0.12f, 0.10f, 0.09f), true);
            var patient = Person("Sick man", new Vector3(2.8f, 0, -0.4f), 0, new Color(0.93f, 0.92f, 0.88f), new Color(0.35f, 0.33f, 0.31f), false);
            var shirts = new[] { new Color(0.30f, 0.42f, 0.55f), new Color(0.72f, 0.58f, 0.25f), new Color(0.35f, 0.50f, 0.36f), new Color(0.55f, 0.38f, 0.52f), new Color(0.70f, 0.45f, 0.32f) };
            for (var i = 0; i < shirts.Length; i++)
                Person("Traveller", new Vector3(2.7f + 0.3f * (i % 2), 0, -2.4f - 1.7f * i), 5 * i, shirts[i], new Color(0.12f, 0.10f, 0.09f), i % 2 == 1);

            // Nimal, in plain army green.
            var player = Person("Nimal", new Vector3(6, 0, 1), 250, new Color(0.31f, 0.36f, 0.22f), new Color(0.31f, 0.36f, 0.22f), false);
            Object.DestroyImmediate(player.GetComponent<Collider>());
            var body = player.gameObject.AddComponent<CharacterController>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.76f;
            body.radius = 0.32f;
            var movement = player.gameObject.AddComponent<PlayerMovement>();
            var target = new GameObject("Camera target").transform;
            target.SetParent(player, false);
            target.localPosition = new Vector3(0, 1.45f, 0);
            Set(movement, "cameraTarget", target);

            var camera = new GameObject("Camera") { tag = "MainCamera" };
            var lens = camera.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.74f, 0.82f, 0.86f);
            camera.AddComponent<AudioListener>();
            camera.AddComponent<CinemachineBrain>();
            var follow = new GameObject("Follow camera").AddComponent<CinemachineCamera>();
            follow.Follow = target;
            follow.Lens.FieldOfView = 55;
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
            world.shade = Marker("Shade", new Vector3(-8, 0, -2), 90);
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

        private static Material Paint(string name, Color color)
        {
            if (Materials.TryGetValue(name, out var material)) return material;
            Directory.CreateDirectory("Assets/Materials");
            var path = $"Assets/Materials/{name}.mat";
            material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", name == "Water" ? 0.7f : 0.08f);
            EditorUtility.SetDirty(material);
            return Materials[name] = material;
        }

        private static GameObject Shape(PrimitiveType type, string name, Vector3 position, Vector3 size, string paint, Color color)
        {
            var o = GameObject.CreatePrimitive(type);
            o.name = name;
            o.transform.position = position;
            o.transform.localScale = size;
            o.GetComponent<Renderer>().sharedMaterial = Paint(paint, color);
            return o;
        }

        private static GameObject Box(string name, Vector3 position, Vector3 size, string paint, Color color) =>
            Shape(PrimitiveType.Cube, name, position, size, paint, color);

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

        private static Transform Person(string name, Vector3 position, float yaw, Color clothes, Color hair, bool longDress)
        {
            var root = new GameObject(name).transform;
            void Part(PrimitiveType type, string part, Vector3 at, Vector3 size, string paint, Color color)
            {
                var o = Shape(type, part, at, size, paint, color);
                Object.DestroyImmediate(o.GetComponent<Collider>());
                o.transform.SetParent(root, false);
                o.transform.localPosition = at;
            }
            var skin = new Color(0.45f, 0.30f, 0.20f);
            var lower = longDress ? clothes : new Color(0.28f, 0.26f, 0.23f);
            Part(PrimitiveType.Cylinder, "Lower body", new Vector3(0, 0.45f, 0), new Vector3(longDress ? 0.46f : 0.34f, 0.45f, longDress ? 0.40f : 0.28f), longDress ? name + " clothes" + ColorUtility.ToHtmlStringRGB(clothes) : "Trousers", lower);
            Part(PrimitiveType.Capsule, "Upper body", new Vector3(0, 1.12f, 0), new Vector3(0.44f, 0.38f, 0.30f), name + " clothes" + ColorUtility.ToHtmlStringRGB(clothes), clothes);
            Part(PrimitiveType.Sphere, "Head", new Vector3(0, 1.58f, 0), new Vector3(0.23f, 0.27f, 0.25f), "Skin", skin);
            Part(PrimitiveType.Sphere, "Hair", new Vector3(0, 1.65f, -0.03f), new Vector3(0.26f, 0.20f, 0.27f), "Hair" + ColorUtility.ToHtmlStringRGB(hair), hair);
            var body = root.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.8f;
            body.radius = 0.28f;
            root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return root;
        }

        private static Transform Bus(Vector3 position)
        {
            var root = new GameObject("Bus").transform;
            void Part(string name, Vector3 at, Vector3 size, string paint, Color color) => Box(name, at, size, paint, color).transform.SetParent(root, false);
            Part("Body", new Vector3(0, 1.25f, 0), new Vector3(2.3f, 1.5f, 8), "Bus red", new Color(0.62f, 0.16f, 0.13f));
            Part("Windows", new Vector3(0, 2.25f, 0), new Vector3(2.2f, 0.6f, 7.7f), "Glass", new Color(0.20f, 0.25f, 0.27f));
            Part("Roof", new Vector3(0, 2.63f, 0), new Vector3(2.35f, 0.18f, 8), "Bus cream", new Color(0.88f, 0.82f, 0.66f));
            foreach (var x in new[] { -1.05f, 1.05f })
                foreach (var z in new[] { -2.6f, 2.6f })
                {
                    var wheel = Shape(PrimitiveType.Cylinder, "Wheel", new Vector3(x, 0.45f, z), new Vector3(0.9f, 0.14f, 0.9f), "Tyre", new Color(0.09f, 0.09f, 0.09f));
                    wheel.transform.rotation = Quaternion.Euler(0, 0, 90);
                    wheel.transform.SetParent(root, false);
                }
            root.position = position;
            return root;
        }

        private static void Palm(Vector3 position)
        {
            Shape(PrimitiveType.Cylinder, "Palmyra trunk", position + Vector3.up * 3.5f, new Vector3(0.4f, 3.5f, 0.4f), "Trunk", new Color(0.24f, 0.21f, 0.18f));
            for (var i = 0; i < 9; i++)
            {
                var leaf = Box("Palmyra leaf", position + Vector3.up * 7.2f, new Vector3(0.9f, 0.05f, 2.2f), "Leaf", new Color(0.27f, 0.38f, 0.20f));
                leaf.transform.rotation = Quaternion.Euler(-25 + 22 * (i % 3), i * 40, 0);
                leaf.transform.position += leaf.transform.forward * 1.1f;
            }
        }
    }
}
