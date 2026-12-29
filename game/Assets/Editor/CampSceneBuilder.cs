using System.Linq;
using EchoesNorth.Gameplay;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static EchoesNorth.EditorTools.SceneKit;
using static EchoesNorth.EditorTools.Scenery;

namespace EchoesNorth.EditorTools
{
    /// <summary>Builds the camp scene of Mission 1 from code. Edits made by hand in the scene are lost when it runs.</summary>
    public static class CampSceneBuilder
    {
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var moon = Light();

            var scenery = new Scenery();
            scenery.PaintCamp();
            var trees = scenery.CampGround();
            scenery.Barracks();
            scenery.RadioHut();
            scenery.Office();
            scenery.CampYard();
            var village = scenery.Village();
            scenery.Palms(new[]
            {
                new Vector3(-17, 0, 14), new Vector3(1.5f, 0, 14.5f), new Vector3(17.5f, 0, 3), new Vector3(15, 0, -10.5f), new Vector3(-24, 0, 6), new Vector3(-26, 0, -6), new Vector3(25, 0, -3),
                new Vector3(24, 0, 12), new Vector3(-7, 0, 24), new Vector3(6, 0, 25), new Vector3(-10, 0, -21), new Vector3(9.5f, 0, -20.5f), new Vector3(-23, 0, -22), new Vector3(22, 0, -21),
                new Vector3(-8.5f, 0, -31), new Vector3(4.6f, 0, -39), new Vector3(-16.5f, 0, -44), new Vector3(20, 0, -44), new Vector3(-27, 0, -34), new Vector3(30, 0, -40), new Vector3(12, 0, -31)
            }, "Camp palms");

            // People.
            var asela = Person("asela", "Asela", new Vector3(8.5f, 0, -2), 270, "Sad");
            var ruwan = Person("ruwan", "Ruwan", new Vector3(9.85f, 0, 9), 90, "Sad");
            Face(Person("ruwan", "Sentry", new Vector3(-2.9f, 0, -13.7f), 200), "nimal", 0.85f);
            var crowd = new[] { ("nimal", "ruwan", -1.3f, -12.6f, 0.95f), ("asela", "nimal", 1.5f, -12.2f, 0.82f), ("ruwan", "asela", 2.7f, -11.4f, 0.85f), ("asela", "ruwan", -2.4f, -11.3f, 1.05f), ("nimal", "asela", -1.6f, -10.2f, 0.78f), ("ruwan", "nimal", 1.4f, -10.0f, 0.72f) }
                .Select((c, i) => Face(Person(c.Item1, "Soldier", new Vector3(c.Item3, 0, c.Item4), 180 + (i % 3 - 1) * 9, "Angry"), c.Item2, c.Item5)).ToArray();
            var player = Player(new Vector3(8.7f, 0, 9.95f), 100);

            var world = new GameObject("Camp").AddComponent<CampWorld>();
            world.start = Marker("Start", new Vector3(9.75f, 0.05f, 10.2f), 255);
            world.round = new[] { Marker("Generator", new Vector3(15.6f, 0, 12.4f)), Marker("Tank", new Vector3(-15.6f, 0, -9)), Marker("Gate", new Vector3(0, 0, -14.6f)) };
            world.asela = asela;
            world.ruwan = ruwan;
            world.crowd = crowd;
            var office = Marker("Asela: office", asela.position, 270);
            world.aselaPlaces = new[] { office, office, Marker("Asela: ledger", new Vector3(-5.75f, 0, 9.5f), 250), Marker("Asela: flagpole", new Vector3(1.2f, 0, 2), 200) };
            var radio = Marker("Ruwan: radio", ruwan.position, 90);
            world.ruwanPlaces = new[] { radio, radio, Marker("Ruwan: bed", new Vector3(-6.3f, 0, 5.9f), 180), Marker("Ruwan: gate", new Vector3(1.2f, 0, -13.5f), 175) };
            world.gateAsela = Marker("Asela at the gate", new Vector3(-0.45f, 0, -15.2f), 0);
            world.gateNimal = Marker("Nimal at the gate", new Vector3(-1.5f, 0.05f, -14.95f), 25);
            world.writing = Marker("Writing", new Vector3(-6.95f, 0.05f, 9.25f), 0);

            // Thirteen boxes, one at the foot of each bed except Nimal's, which is the first on the left.
            var models = scenery.BoxModels();
            var beds = Enumerable.Range(1, 13).Select(i => (West: i < 7, Row: i % 7)).ToList();
            // Ruwan sits on the sixth bed on the right, so its box comes last.
            var his = beds.Single(b => !b.West && b.Row == 5);
            beds.Remove(his);
            beds.Add(his);
            world.boxes = beds.Select((b, i) =>
            {
                var box = Object.Instantiate(models[i % 3 == 1 ? 1 : 0]);
                box.name = $"Box {i + 1}";
                box.SetPositionAndRotation(new Vector3(b.West ? -10.62f : -7.38f, 0.03f, -3.6f + b.Row * 2 + (i == 12 ? 0.62f : 0)), Quaternion.Euler(0, b.West ? 270 : 90, 0));
                return box;
            }).ToArray();
            foreach (var model in models) Object.DestroyImmediate(model.gameObject);
            world.tablePlaces = Enumerable.Range(0, 13).Select(i => Marker("Place on the table", new Vector3(-12.2f + i % 7 * 0.6f + (i >= 7 ? 0.3f : 0), i < 7 ? 0.74f : 1.03f, 10.72f), i * 37 % 7 - 3)).ToArray();

            world.radioView = Shot("Radio view", new Vector3(8.35f, 1.62f, 7.65f), new Vector3(10.4f, 1.0f, 9.1f), 42);
            world.ledgerView = Shot("Ledger view", new Vector3(-7.75f, 1.95f, 11.1f), new Vector3(-6.75f, 1.08f, 9.6f), 60);
            world.talkView = Shot("Talk view", Vector3.up, Vector3.forward, 40);
            world.gateView = Shot("Gate view", new Vector3(3.3f, 1.75f, -15.4f), new Vector3(-1.4f, 1.35f, -13.4f), 52);
            world.villageView = Shot("Village view", new Vector3(1.8f, 2.55f, -13.9f), new Vector3(-0.4f, 1.0f, -34), 46);
            world.nightSky = Asset<Cubemap>("Assets/Art/Surfaces/night.hdr");
            world.dawnSky = Asset<Cubemap>("Assets/Art/Surfaces/dawn.hdr");
            world.moon = moon;
            world.villageLights = village;

            world.film = Film(scenery, trees);

            var game = Game(player, world, "m01");

            // Lamps. They all hang on the same weak generator, except the lanterns.
            var bulbs = new[]
            {
                Lamp("Bulb", new Vector3(-9, 2.2f, -2), 5, 9), Lamp("Bulb", new Vector3(-9, 2.2f, 3.2f), 5, 9, null, true), Lamp("Bulb", new Vector3(-9, 2.2f, 8.4f), 5, 9),
                Lamp("Bulb", new Vector3(2.3f, 3.85f, -14.2f), 11, 15, null, true), Lamp("Bulb", new Vector3(4.2f, 3.7f, 6), 9, 13),
                Lamp("Bulb", new Vector3(15.7f, 2.1f, 13.7f), 5, 9), Lamp("Bulb", new Vector3(8.5f, 2.2f, -3.1f), 4, 8)
            };
            var flicker = new GameObject("Generator power").AddComponent<Flicker>();
            flicker.lamps = bulbs;
            var lanterns = new[]
            {
                Lamp("Lantern", new Vector3(10.4f, 1.08f, 8.35f), 2.4f, 6, null, true), Lamp("Lantern", new Vector3(10.2f, 1.1f, -2.5f), 2.6f, 7, null, true),
                Lamp("Lantern", new Vector3(-6.55f, 1.12f, 9.98f), 1.5f, 4)
            };
            var flame = new GameObject("Lantern flames").AddComponent<Flicker>();
            flame.lamps = lanterns;
            flame.depth = 0.12f;

            // Sound.
            GiveSteps("earth", (new Vector3(-9, 0, 3.25f), new Vector3(8.2f, 2, 16.6f), "road"), (new Vector3(9, 0, 9), new Vector3(4.2f, 2, 3.8f), "road"), (new Vector3(9.4f, 0, -2), new Vector3(4, 2, 4.4f), "road"));
            world.background = Background(game, new Vector2(3, 9), new AudioClip[0], (Made("night_loop"), 0.20f, 0), (Made("wind_loop"), 0.10f, 0));
            world.dawnCalls = new[] { Made("bird_0"), Made("bird_0"), Made("bird_2"), Made("crow_1"), Made("bird_1") };
            Source(Marker("Generator sound", new Vector3(15.7f, 0.6f, 14.5f)), Made("generator_loop"), 0.55f, 1, true, 2.5f, 34);
            Source(Marker("Radio sound", new Vector3(10.4f, 1, 9.2f)), Made("radio_loop"), 0.32f, 1, true, 1, 9);
            world.hands = Source(world.transform, null, 0.8f, 1, false, 2.5f, 60);
            world.pencil = Source(Marker("Pencil", new Vector3(-6.95f, 0.9f, 9.8f)), Made("pencil"), 0.7f, 1, false, 2, 12);
            world.pickUp = Kenney("cloth1");
            world.putDown = Kenney("box_down");
            world.bookOpen = Kenney("bookOpen");
            world.bookClose = Kenney("bookClose");
            world.doorShut = Kenney("boards_2");
            Save(scene, "Camp");
        }

        /// <summary>One shot for each line of the narrator: lagoon, land, village, doors, patrol, camp, title.</summary>
        private static OpeningFilm Film(Scenery scenery, GameObject trees)
        {
            var film = new GameObject("Opening film").AddComponent<OpeningFilm>();
            film.wideLand = scenery.WideLand();
            film.hidden = new[] { trees };
            film.view = Shot("Film view", Vector3.up * 50, Vector3.zero, 45).GetComponent<CinemachineCamera>();
            film.view.Priority = 20;
            film.view.Lens.FarClipPlane = 2600;
            film.patrol = scenery.Patrol();
            film.patrol.rotation = Quaternion.Euler(0, 90, 0);
            film.patrolFrom = new Vector3(54, 0.08f, -26.3f);
            film.patrolWay = Vector3.right;
            Source(film.patrol, Made("bus_drive_loop"), 0.5f, 1, true, 12, 130);
            OpeningFilm.Shot At(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float angle, float light, bool patrol = false) =>
                new OpeningFilm.Shot { from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, angle = angle, light = light, patrol = patrol };
            film.shots = new[]
            {
                At(new Vector3(-150, 62, 400), new Vector3(-105, 50, 325), new Vector3(-40, 0, 170), new Vector3(-10, 0, 120), 50, 0.95f),
                At(new Vector3(-240, 40, 150), new Vector3(-150, 31, 60), new Vector3(-120, 0, 30), new Vector3(-40, 0, -50), 52, 0.9f),
                At(new Vector3(190, 27, -170), new Vector3(120, 21, -118), new Vector3(105, 0, -100), new Vector3(20, 0, -50), 48, 0.75f),
                At(new Vector3(-19, 3.4f, -21.5f), new Vector3(-4, 2.6f, -22.5f), new Vector3(-8, 1.2f, -37), new Vector3(5, 1.2f, -38), 46, 0.52f),
                At(new Vector3(24, 19, -56), new Vector3(66, 9, -44), new Vector3(46, 0, -26), new Vector3(100, 0, -26), 46, 0.2f, true),
                At(new Vector3(34, 26, -52), new Vector3(15, 8.5f, -13), new Vector3(2, 0, -2), new Vector3(8, 1, 7), 46, 0.0f),
                At(new Vector3(0, 9, -47), new Vector3(0, 13, -52), new Vector3(0, 3.5f, 0), new Vector3(0, 4.5f, 0), 50, 0.0f)
            };
            return film;
        }

        /// <summary>
        /// Gives a man in the background the face of another model, darker or lighter, so that the few models
        /// we have do not look like one man standing in many places.
        /// </summary>
        private static GameObject Face(Transform person, string from, float amount)
        {
            var skin = person.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = skin.sharedMaterials.Select(m =>
            {
                var copy = PeopleBuilder.Keep($"{m.name} as {from} {Mathf.RoundToInt(amount * 100)}.mat", () => new Material(m));
                copy.CopyPropertiesFromMaterial(m);
                copy.SetColor("_BaseColor", new Color(amount, amount * 0.97f, amount * 0.93f));
                if (m.name.EndsWith("head"))
                {
                    copy.SetTexture("_BaseMap", Asset<Texture2D>($"Assets/Art/People/{from}_head.jpg"));
                    copy.SetTexture("_BumpMap", Asset<Texture2D>($"Assets/Art/People/{from}_head_normal.png"));
                }
                EditorUtility.SetDirty(copy);
                return copy;
            }).ToArray();
            return person.gameObject;
        }

        private static Light Light()
        {
            var sky = PeopleBuilder.Keep("scene night.mat", () => new Material(Shader.Find("Skybox/Cubemap")));
            var picture = Asset<Cubemap>("Assets/Art/Surfaces/night.hdr");
            sky.SetTexture("_Tex", picture);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            var moon = new GameObject("Night light").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.75f;
            moon.transform.rotation = Quaternion.Euler(32, 250, 0);
            RenderSettings.sun = moon;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = picture;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.009f;
            Look("night look", 0.35f, 6, -6, 1.0f, 0.55f, 0.26f);
            return moon;
        }
    }
}
