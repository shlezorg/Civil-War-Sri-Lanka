using EchoesNorth.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static EchoesNorth.EditorTools.SceneKit;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// Builds the checkpoint scene from code. Run it again after changing the layout.
    /// Edits made by hand in the scene are lost when it runs.
    /// </summary>
    public static class CheckpointSceneBuilder
    {
        // The sky picture was turned to match. See assets-source/soften_sky.py.
        private const float SunYaw = -35;

        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Light();

            var scenery = new Scenery();
            var (arm, bus) = Place(scenery);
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
            var player = Player(new Vector3(6, 0, 1), 250);

            var world = new GameObject("Checkpoint").AddComponent<CheckpointWorld>();
            world.start = Marker("Start", new Vector3(6, 0.05f, 1), 280);
            world.teacher = teacher;
            world.patient = patient;
            world.shade = Marker("Shade", new Vector3(-8.95f, 0, -2), 90);
            world.crank = Marker("Crank", new Vector3(4.2f, 0, 4));
            world.barrierArm = arm;
            world.bus = bus;
            world.barrierSound = Source(world.crank, Kenney("creak2"), 0.8f, 1, false, 3, 30);
            var game = Game(player, world, "p01");

            Sound(game, bus);
            Save(scene, "Checkpoint");
        }

        /// <summary>The causeway with its buildings. Mission 3 uses the same place, so its shapes must be made in the same order.</summary>
        public static (Transform Arm, Transform Bus) Place(Scenery scenery)
        {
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
            return (arm, bus);
        }

        public static void Sound(GameController game, Transform bus)
        {
            // Sound: water on both sides, wind in the palms, birds and crows, and the waiting bus.
            GiveSteps("earth", (Vector3.zero, new Vector3(6.6f, 2, 160), "road"));
            Background(game, new Vector2(4, 11), new[] { Made("bird_0"), Made("bird_1"), Made("bird_2"), Made("crow_0"), Made("crow_1"), Made("crow_0") },
                (Made("lagoon_loop"), 0.16f, 0), (Made("wind_loop"), 0.13f, 0));
            var engine = bus.gameObject.AddComponent<EngineSound>();
            engine.volume = 0.42f;
            engine.idle = Source(bus, Made("bus_idle_loop"), 0, 1, true, 4, 45);
            engine.drive = Source(bus, Made("bus_drive_loop"), 0, 1, true, 5, 70);
            engine.idle.transform.localPosition = engine.drive.transform.localPosition = new Vector3(0, 1, 3.6f);
        }

        public static void Light()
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
            Look("scene look", 0.15f, 8, -4, 1.1f, 0.25f, 0.18f);
        }
    }
}
