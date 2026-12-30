using System.Linq;
using EchoesNorth.Gameplay;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static EchoesNorth.EditorTools.SceneKit;

namespace EchoesNorth.EditorTools
{
    /// <summary>Builds the lane of Mission 2 from code. Edits made by hand in the scene are lost when it runs.</summary>
    public static class LaneSceneBuilder
    {
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = Light();

            var scenery = new Scenery();
            scenery.PaintLane();
            scenery.LaneGround();
            scenery.LaneHouses();
            scenery.School();
            scenery.LaneTrees();
            scenery.Shops();
            var city = scenery.City();
            foreach (var (at, size) in new[] { (new Vector3(-33.2f, 1, 10), new Vector3(1, 4, 90)), (new Vector3(-28, 1, 31), new Vector3(12, 4, 1)), (new Vector3(-28, 1, 11), new Vector3(12, 4, 1)),
                         (new Vector3(14, 1, 0), new Vector3(1, 4, 9.4f)), (new Vector3(43.5f, 1, 0), new Vector3(1, 4, 9.4f)) }) Wall(at, size);

            // Smoke over burnt houses, over the shops, and far away over the city.
            foreach (var (at, wide, fire) in new[] { (new Vector3(-16, 1, 9.6f), 2.4f, true), (new Vector3(47.5f, 1, 9.6f), 2.6f, true), (new Vector3(-4, 1, -9.6f), 2.2f, true), (new Vector3(61, 1, -9.6f), 2.6f, false),
                         (new Vector3(20.5f, 1, 27.5f), 2.4f, false), (new Vector3(80, 5, 9.4f), 3.4f, true), (new Vector3(80, 5, -18.8f), 3.2f, true) })
            {
                Scenery.Smoke(at, wide, 2.6f, 15, 0.5f);
                if (!fire) continue;
                Scenery.Smoke(at + new Vector3(0, -0.4f, 0), 0.9f, 1.3f, 1.1f, 1, true);
                Source(Marker("Fire", at), Made("fire_loop"), 0.6f, 1, true, 5, 34);
                var glow = Scenery.Lamp("Glow of the fire", at + Vector3.up, 9, 12);
                glow.color = new Color(1f, 0.42f, 0.14f);
                var flicker = glow.gameObject.AddComponent<Flicker>();
                flicker.lamps = new[] { glow };
                flicker.depth = 0.35f;
            }
            foreach (var at in new[] { new Vector3(170, 4, 90), new Vector3(140, 4, -70), new Vector3(230, 4, 10), new Vector3(120, 4, 170), new Vector3(260, 4, -160) }) Scenery.Smoke(at, 11, 6, 26, 0.55f);

            // People. The models are few, so faces and colours are changed.
            var player = Player(new Vector3(-27, 0, 24), 150, "ruwan", "Arul");
            CampSceneBuilder.Face(player.transform, "asela", 0.92f);
            var kamala = Person("woman2", "Kamala", new Vector3(11, 0, 15.2f), 0);
            Tint(kamala, "kamala", new Color(0.62f, 0.72f, 0.86f));
            var gunapala = Person("sickman", "Gunapala", new Vector3(23, 0, 15.5f), 0, "Men");
            var teacher = Person("yogarani", "Teacher", new Vector3(31, 0, -15.1f), 0);
            Tint(teacher, "teacher", new Color(0.78f, 0.92f, 0.70f));
            var soldier = Face("nimal", "Soldier at the corner", new Vector3(25.4f, 0, -3.9f), 20, "ruwan", 0.9f);
            foreach (var (model, head, x, z, yaw) in new[] { ("asela", "nimal", 1.5f, 3.3f, 190f), ("ruwan", "asela", 2.6f, 3.5f, 165f) }) Face(model, "Standing soldier", new Vector3(x, 0, z), yaw, head, 0.84f);

            Transform Woman(string model, string name, Color cloth)
            {
                var woman = Person(model, name, Vector3.zero, 0);
                Tint(woman, name.ToLowerInvariant(), cloth);
                return woman;
            }
            var families = new[]
            {
                new LaneWorld.Family { people = new[] { kamala, Woman("yogarani", "Old neighbour", new Color(0.92f, 0.88f, 0.82f)) }, speed = 2.3f },
                new LaneWorld.Family { people = new[] { Person("man1", "Husband", Vector3.zero, 0), Woman("woman2", "Wife", new Color(0.95f, 0.62f, 0.50f)) }, speed = 1.75f },
                new LaneWorld.Family { people = new[] { Person("man2", "Baker", Vector3.zero, 0), Person("man3", "Brother of the baker", Vector3.zero, 0) }, speed = 2.45f }
            };
            // They must not stand in the way in a narrow lane.
            foreach (var person in families.SelectMany(f => f.people)) Object.DestroyImmediate(person.GetComponent<Collider>());

            var men = new GameObject("Men on the road").transform;
            var looks = new[] { ("man1", "man3", 0.8f), ("man2", "man1", 0.95f), ("man3", "man2", 0.72f), ("man1", "man2", 0.66f), ("man3", "man3", 0.9f), ("man2", "man3", 0.78f), ("man1", "man1", 0.7f) };
            for (var i = 0; i < looks.Length; i++)
            {
                var man = Face(looks[i].Item1, "Man on the road", new Vector3(i * 1.1f - 3 + i % 2 * 0.5f, 0, (i * 5 % 7 - 3) * 0.62f), -90 + (i % 3 - 1) * 6, looks[i].Item2, looks[i].Item3);
                Object.DestroyImmediate(man.GetComponent<Collider>());
                man.SetParent(men, true);
            }

            var world = new GameObject("Lane").AddComponent<LaneWorld>();
            world.start = Marker("Start", new Vector3(-27, 0.05f, 24), 160);
            world.traces = new[] { Marker("Album", new Vector3(-12.5f, 0, 17.7f)), Marker("Board of the tailor", new Vector3(-3.4f, 0, 17.2f)), Marker("View of the corner", new Vector3(2, 0, 17)) };
            world.kamalaDoor = Marker("Door of Kamala", new Vector3(11, 0, 16.9f));
            world.gunapalaDoor = Marker("Gate of Gunapala", new Vector3(23, 0, 16.9f));
            world.kamala = kamala;
            world.gunapala = gunapala;
            world.cornerSoldier = soldier;
            world.teacher = teacher;
            world.families = families;
            world.kamalaAtHome = Marker("Kamala at home", new Vector3(11, 0, 14.4f), 0);
            world.kamalaWaits = Marker("Kamala in the lane", new Vector3(9.7f, 0, 17.5f), 90);
            world.gunapalaInside = Marker("Gunapala behind the gate", new Vector3(23, 0, 15.72f), 0);
            world.calledBack = Marker("Called back by the soldier", new Vector3(26.75f, 0.05f, -3.95f), 270);
            world.knocking = Marker("Arul at the gate", new Vector3(22.75f, 0.05f, 17.3f), 170);
            world.gunapalaOutside = Marker("Gunapala in the yard", new Vector3(25.2f, 0, 15.1f), 320);
            world.behindWall = Marker("Behind the wall", new Vector3(28, 0.05f, 6.4f), 180);
            world.school = Marker("School gate", new Vector3(29, 0, -10));
            world.register = Marker("Register", new Vector3(31, 0.05f, -13.2f), 180);
            world.waiting = new[] { (22f, 14.9f, 40f), (20.9f, 14.4f, 60f), (19.6f, 15f, 70f), (18.6f, 14.5f, 80f), (17.3f, 15f, 80f), (16.2f, 14.5f, 75f) }
                .Select(p => Marker("Waiting", new Vector3(p.Item1, 0, p.Item2), p.Item3)).ToArray();
            world.arrived = new[] { (29.2f, -15.6f, 60f), (27.8f, -15.2f, 80f), (22.6f, -13.4f, 40f), (21.5f, -14.2f, 60f), (38.6f, -15.5f, 300f), (39.6f, -14.6f, 280f) }
                .Select(p => Marker("Arrived", new Vector3(p.Item1, 0, p.Item2), p.Item3)).ToArray();
            scenery.YardDoor("Door of Kamala's yard", new Vector3(10.42f, 0, 16.2f), 0, 1.06f, 1.95f, true);
            world.yardShut = scenery.YardDoor("Gate of the yard, shut", new Vector3(22.33f, 0, 16.2f), 0, 1.35f, 1.1f, true);
            world.yardOpen = scenery.YardDoor("Gate of the yard, open", new Vector3(22.33f, 0, 16.1f), 100, 1.35f, 1.1f, false);
            world.passageShut = scenery.YardDoor("Door of the passage, shut", new Vector3(26.8f, 0, 16.2f), 0, 2.45f, 1.95f, true);
            world.passageOpen = scenery.YardDoor("Door of the passage, open", new Vector3(26.95f, 0, 16.1f), 88, 2.45f, 1.95f, false);
            world.schoolShut = scenery.YardDoor("Gate of the school, shut", new Vector3(26.6f, 0, -4.7f), 0, 2.8f, 1.9f, true);
            world.schoolOpen = scenery.YardDoor("Gate of the school, open", new Vector3(26.6f, 0, -4.9f), 86, 2.8f, 1.9f, false);
            world.men = men;
            world.menFromTo = new Vector2(66, -16);

            // The next morning: a line at the tap, and people all over the yard.
            var belongings = scenery.Belongings();
            var spots = Enumerable.Range(0, 9).Select(i => new Vector3(36.6f - i * 0.12f, 180, -12.2f - i * 0.85f))
                .Concat(new[] { (18f, -8f), (19.2f, -8.6f), (22f, -10f), (23.1f, -9.4f), (24.6f, -12.6f), (18.6f, -13.6f), (25.8f, -17f), (26.9f, -17.8f), (33f, -8f), (34.1f, -7.6f), (39.6f, -9f), (40.6f, -10f), (40.8f, -16.4f), (30f, -18.6f), (22f, -18.8f), (20.6f, -18f) }
                    .Select((p, i) => new Vector3(p.Item1, i * 97 % 360, p.Item2))).ToArray();
            var models = new[] { "woman2", "man1", "yogarani", "man3", "woman2", "man2", "yogarani", "sickman" };
            var cloths = new[] { new Color(0.9f, 0.8f, 0.6f), new Color(0.6f, 0.85f, 0.75f), new Color(0.95f, 0.7f, 0.7f), new Color(0.7f, 0.7f, 0.95f) };
            world.schoolCrowd = spots.Select((s, i) =>
            {
                var model = models[i % models.Length];
                // In the line everybody looks at the tap.
                var person = model.StartsWith("man") ? Face(model, "Person at the school", new Vector3(s.x, 0, s.z), i < 9 ? 5 : s.y, "man" + (i % 3 + 1), 0.7f + i * 7 % 5 * 0.07f)
                    : Person(model, "Person at the school", new Vector3(s.x, 0, s.z), i < 9 ? 5 : s.y, model == "sickman" ? "Sad" : null);
                if (!model.StartsWith("man") && model != "sickman") Tint(person, "cloth " + i % 4 + " " + model, cloths[i % 4]);
                return person.gameObject;
            }).Append(belongings).ToArray();

            world.menuView = Shot("Menu view", new Vector3(-36.5f, 3.2f, 33), new Vector3(-14, 3.4f, 12), 50);
            world.talkView = Shot("Talk in the lane", Vector3.up, Vector3.forward, 40);
            world.cornerView = Shot("View of the soldier at the corner", new Vector3(25.7f, 1.62f, -0.95f), new Vector3(26.1f, 1.02f, -3.9f), 46);
            world.gateView = Shot("View of the gate", new Vector3(25.15f, 1.72f, 18.35f), new Vector3(22.75f, 1.30f, 16.35f), 46);
            world.tableView = Shot("Table view", new Vector3(33.4f, 1.95f, -12.7f), new Vector3(30.8f, 1.08f, -14.2f), 48);
            world.morningView = Shot("Morning view", new Vector3(41.6f, 3.6f, -6.2f), new Vector3(31, 0.9f, -15.5f), 52);
            world.sun = sun;
            world.daySky = Asset<Cubemap>("Assets/Art/Surfaces/sky.hdr");
            world.morningSky = Asset<Cubemap>("Assets/Art/Surfaces/dawn.hdr");
            world.filmWalk = Marker("Walk in the film", new Vector3(-27.4f, 0.03f, 44), 180);
            world.film = Film(world, city.Far);

            var game = Game(player, world, "m02");

            // Sound.
            GiveSteps("earth", (new Vector3(20, 0, 0), new Vector3(90, 2, 8.4f), "road"), (new Vector3(-30, 0, 0), new Vector3(3.4f, 3, 300), "road"));
            Background(game, new Vector2(5, 13), new[] { Made("crow_0"), Made("crow_1"), Made("crow_0") }, (Made("wind_loop"), 0.07f, 0));
            Source(Marker("Sea sound", new Vector3(-44, 0, 18)), Made("sea_loop"), 0.75f, 1, true, 12, 75);
            world.roadCrowd = Source(men, Made("crowd_loop"), 0.12f, 1, true, 9, 75);
            // The far crowd of the city is always heard.
            Source(Marker("Far crowd", new Vector3(80, 3, 0)), Made("crowd_loop"), 0.4f, 1, true, 25, 130);
            world.hands = Source(world.transform, null, 0.9f, 1, false, 3, 60);
            world.pencil = Source(Marker("Pencil of Arul", new Vector3(31, 0.9f, -13.8f)), Made("pencil"), 0.7f, 1, false, 2, 12);
            world.knock = Made("knock");
            world.doorOpen = Kenney("creak1");
            world.doorShut = Kenney("boards_2");
            world.bookOpen = Kenney("bookOpen");
            world.bookClose = Kenney("bookClose");
            Save(scene, "Lane");
        }

        private static Transform Face(string model, string name, Vector3 at, float yaw, string head, float shade) =>
            CampSceneBuilder.Face(Person(model, name, at, yaw), head, shade).transform;

        /// <summary>Gives the cloth of a saree another colour.</summary>
        private static void Tint(Transform person, string name, Color colour)
        {
            foreach (var view in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                view.sharedMaterials = view.sharedMaterials.Select(m =>
                {
                    if (!m.name.StartsWith("saree")) return m;
                    var copy = PeopleBuilder.Keep($"{m.name} of {name}.mat", () => new Material(m));
                    copy.CopyPropertiesFromMaterial(m);
                    copy.SetColor("_BaseColor", colour);
                    EditorUtility.SetDirty(copy);
                    return copy;
                }).ToArray();
        }

        /// <summary>One shot for each line of the narrator: coast, lanes, smoke, men on the road, a gate, Arul, title.</summary>
        private static OpeningFilm Film(LaneWorld world, GameObject far)
        {
            var film = new GameObject("Opening film of the lane").AddComponent<OpeningFilm>();
            film.wideLand = far;
            film.view = Shot("Film view of the lane", Vector3.up * 50, Vector3.zero, 45).GetComponent<CinemachineCamera>();
            film.view.Priority = 20;
            film.view.Lens.FarClipPlane = 2600;
            film.patrol = world.men;
            film.patrolFrom = new Vector3(64, 0, 0);
            film.patrolWay = Vector3.left;
            film.patrolSpeed = 3;
            film.thinFog = 0.0021f;
            OpeningFilm.Shot At(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float angle, bool men = false) =>
                new OpeningFilm.Shot { from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, angle = angle, light = 1, patrol = men };
            film.shots = new[]
            {
                At(new Vector3(-190, 34, -190), new Vector3(-130, 26, -110), new Vector3(-10, 4, -20), new Vector3(0, 4, 20), 46),
                At(new Vector3(-46, 25, -52), new Vector3(-12, 17, -34), new Vector3(14, 0, 4), new Vector3(24, 0, 12), 50),
                At(new Vector3(-20, 30, -62), new Vector3(6, 41, -58), new Vector3(110, 12, 40), new Vector3(130, 16, 40), 52),
                At(new Vector3(24.5f, 6.6f, -7.5f), new Vector3(22.5f, 5.6f, -6.4f), new Vector3(58, 0.5f, 0), new Vector3(42, 0.8f, 0), 40, true),
                At(new Vector3(25.5f, 1.95f, 18.5f), new Vector3(24.2f, 1.7f, 18.3f), new Vector3(23, 1.3f, 15.7f), new Vector3(23, 1.4f, 15.7f), 42),
                At(new Vector3(-26.0f, 1.8f, 25), new Vector3(-26.2f, 1.6f, 24), new Vector3(-28, 1.4f, 40), new Vector3(-27.8f, 1.3f, 32), 44),
                At(new Vector3(-0.5f, 2.6f, -3.2f), new Vector3(3.6f, 2.0f, 0.6f), new Vector3(8, 2.0f, 6), new Vector3(8, 1.6f, 6), 50)
            };
            return film;
        }

        private static Light Light()
        {
            var sky = PeopleBuilder.Keep("scene lane sky.mat", () => new Material(Shader.Find("Skybox/Cubemap")));
            var picture = Asset<Cubemap>("Assets/Art/Surfaces/sky.hdr");
            sky.SetTexture("_Tex", picture);
            sky.SetColor("_Tint", new Color(0.52f, 0.49f, 0.45f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            var sun = new GameObject("Sun through smoke").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            // Lined up with the sun in the sky picture.
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = picture;
            RenderSettings.reflectionIntensity = 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0085f;
            Look("lane look", 0.12f, 8, -16, 1.1f, 0.3f, 0.24f);
            return sun;
        }
    }
}
