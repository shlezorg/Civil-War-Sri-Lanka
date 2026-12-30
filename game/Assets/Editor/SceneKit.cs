using System;
using System.IO;
using System.Linq;
using EchoesNorth.Gameplay;
using EchoesNorth.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace EchoesNorth.EditorTools
{
    /// <summary>The parts that every scene needs: player, camera, interface, people and sound.</summary>
    public static class SceneKit
    {
        [MenuItem("Echoes/Rebuild all scenes")]
        public static void BuildAll()
        {
            PeopleBuilder.Build();
            CampSceneBuilder.Build();
            LaneSceneBuilder.Build();
            CausewaySceneBuilder.Build();
            CheckpointSceneBuilder.Build();
            // The first scene is the one the game starts with.
            EditorBuildSettings.scenes = Campaign.Missions.Select(m => new EditorBuildSettingsScene(ScenePath(m.Scene), true)).ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("All scenes rebuilt.");
        }

        public static string ScenePath(string scene) => $"Assets/Scenes/{scene}.unity";

        public static void Save(UnityEngine.SceneManagement.Scene scene, string name)
        {
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath(name));
        }

        public static T Asset<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);

        private static void Set(Object owner, string field, Object value)
        {
            var so = new SerializedObject(owner);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The character that the player leads, with the camera that follows.</summary>
        public static PlayerMovement Player(Vector3 position, float yaw, string model = "nimal", string name = "Nimal")
        {
            var player = Person(model, name, position, yaw);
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
            camera.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f);
            var follow = View("Follow camera", 50);
            follow.Follow = target;
            var rig = follow.gameObject.AddComponent<CinemachineThirdPersonFollow>();
            rig.ShoulderOffset = new Vector3(0.45f, 0.1f, 0);
            rig.VerticalArmLength = 0.25f;
            rig.CameraDistance = 3.6f;
            rig.AvoidObstacles.Enabled = true;
            rig.AvoidObstacles.IgnoreTag = "Player";
            rig.AvoidObstacles.CameraRadius = 0.2f;
            foreach (var t in player.GetComponentsInChildren<Transform>()) t.gameObject.tag = "Player";
            return movement;
        }

        private static CinemachineCamera View(string name, float angle)
        {
            var view = new GameObject(name).AddComponent<CinemachineCamera>();
            view.Lens.FieldOfView = angle;
            view.Lens.NearClipPlane = 0.1f;
            view.Lens.FarClipPlane = 400;
            return view;
        }

        /// <summary>A fixed camera for a story moment. The world switches it on and off.</summary>
        public static GameObject Shot(string name, Vector3 from, Vector3 at, float angle)
        {
            var view = View(name, angle);
            view.Priority = 10;
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            view.gameObject.SetActive(false);
            return view.gameObject;
        }

        public static GameController Game(PlayerMovement player, MissionWorld world, string missionId)
        {
            world.missionId = missionId;
            var game = new GameObject("Game").AddComponent<GameController>();
            Set(game, "player", player);
            Set(game, "world", world);
            var voice = Source(game.transform, null, 1, 0).gameObject.AddComponent<Voice>();
            voice.name = "Voices";
            voice.lines = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio/Voices" }).Select(id => Asset<AudioClip>(AssetDatabase.GUIDToAssetPath(id)))
                .Where(c => c.name.StartsWith(missionId + ".")).OrderBy(c => c.name, StringComparer.Ordinal).ToArray();
            Set(game, "voice", voice);
            foreach (var person in Object.FindObjectsByType<Person>()) person.gameObject.AddComponent<Face>().voice = voice;

            var ui = new GameObject("Interface");
            var document = ui.AddComponent<UIDocument>();
            document.panelSettings = Panel();
            var gameUi = ui.AddComponent<GameUI>();
            Set(gameUi, "game", game);
            Set(gameUi, "style", Asset<StyleSheet>("Assets/UI/Game.uss"));
            Set(gameUi, "latin", Asset<Font>("Assets/Fonts/NotoSans.ttf"));
            Set(gameUi, "sinhala", Asset<Font>("Assets/Fonts/NotoSansSinhala.ttf"));
            Set(gameUi, "tamil", Asset<Font>("Assets/Fonts/NotoSansTamil.ttf"));
            var source = Source(ui.transform, null, 0.7f, 0);
            source.ignoreListenerPause = true;
            Set(gameUi, "sound", source);
            Set(gameUi, "press", Kenney("press"));
            Set(gameUi, "turnPage", Kenney("bookFlip1"));
            return game;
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

        /// <summary>An invisible edge. The camera may pass through it, but people may not.</summary>
        public static void Wall(Vector3 position, Vector3 size)
        {
            var wall = new GameObject("Edge of the scene").AddComponent<BoxCollider>();
            wall.transform.position = position;
            wall.size = size;
            wall.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        }

        public static Transform Marker(string name, Vector3 position, float yaw = 0)
        {
            var t = new GameObject(name).transform;
            t.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return t;
        }

        public static Transform Person(string model, string name, Vector3 position, float yaw, string? mood = null)
        {
            var root = ((GameObject)PrefabUtility.InstantiatePrefab(PeopleBuilder.Prefab(model))).transform;
            root.name = name;
            if (mood != null) root.GetComponent<Animator>().runtimeAnimatorController = PeopleBuilder.Mood(mood);
            var body = root.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0, 0.9f, 0);
            body.height = 1.8f;
            body.radius = 0.28f;
            root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            return root;
        }

        public static AudioClip Kenney(string name) => Asset<AudioClip>($"Assets/Audio/Kenney/{name}.ogg");
        public static AudioClip Made(string name) => Asset<AudioClip>($"Assets/Audio/Made/{name}.wav");
        public static AudioClip[] Steps(string floor) => Enumerable.Range(0, 5).Select(i => Kenney($"{floor}_{i}")).ToArray();

        /// <summary>A place that sound comes from. With `round` at 0 it is heard equally from everywhere.</summary>
        public static AudioSource Source(Transform parent, AudioClip? clip, float volume, float round = 1, bool loop = false, float near = 2, float far = 40)
        {
            var source = new GameObject(clip == null ? "Sound" : "Sound: " + clip.name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.clip = clip;
            source.volume = volume;
            source.spatialBlend = round;
            source.loop = loop;
            source.playOnAwake = loop;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = near;
            source.maxDistance = far;
            source.dopplerLevel = 0;
            return source;
        }

        /// <summary>Gives everyone who can walk the sound of their own steps.</summary>
        public static void GiveSteps(string ground, params (Vector3 Middle, Vector3 Size, string Steps)[] floors)
        {
            foreach (var person in Object.FindObjectsByType<Person>())
            {
                var feet = person.gameObject.AddComponent<Footsteps>();
                feet.steps = Steps(ground);
                feet.floors = floors.Select(f => new Footsteps.Floor { area = new Bounds(f.Middle, f.Size), steps = Steps(f.Steps) }).ToArray();
                feet.source = Source(person.transform, null, person.GetComponent<PlayerMovement>() != null ? 0.5f : 0.45f, 1, false, 3, 22);
            }
        }

        public static SceneSound Background(GameController game, Vector2 secondsBetweenCalls, AudioClip[] calls, params (AudioClip Clip, float Volume, float Pan)[] steady)
        {
            var sound = new GameObject("Background sound").AddComponent<SceneSound>();
            sound.game = game;
            sound.steady = steady.Select(s =>
            {
                var source = Source(sound.transform, s.Clip, s.Volume, 0, true);
                source.panStereo = s.Pan;
                return source;
            }).ToArray();
            sound.calls = calls;
            sound.secondsBetween = secondsBetweenCalls;
            sound.caller = Source(sound.transform, null, 0.35f, 1, false, 5, 60);
            return sound;
        }

        /// <summary>The finishing of the picture. Each scene keeps its own version in Generated.</summary>
        public static void Look(string name, float exposure, float contrast, float saturation, float bloomFrom, float bloomAmount, float vignette)
        {
            var profile = PeopleBuilder.Keep(name + ".asset", ScriptableObject.CreateInstance<VolumeProfile>);
            T Effect<T>() where T : VolumeComponent
            {
                if (profile.TryGet<T>(out var found)) return found;
                found = profile.Add<T>(true);
                AssetDatabase.AddObjectToAsset(found, profile);
                return found;
            }
            Effect<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = Effect<Bloom>();
            bloom.intensity.Override(bloomAmount);
            bloom.threshold.Override(bloomFrom);
            var colour = Effect<ColorAdjustments>();
            colour.postExposure.Override(exposure);
            colour.contrast.Override(contrast);
            colour.saturation.Override(saturation);
            Effect<Vignette>().intensity.Override(vignette);
            EditorUtility.SetDirty(profile);
            var volume = new GameObject("Look").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }
    }
}
