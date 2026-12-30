using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Gameplay;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using static EchoesNorth.EditorTools.SceneKit;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// Builds the checkpoint of Mission 3 from code. Edits made by hand in the scene are lost when it runs.
    /// The queue stands on the road to the south of the barrier, and Arul arrives from the north.
    /// </summary>
    public static class CausewaySceneBuilder
    {
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CheckpointSceneBuilder.Light();
            var scenery = new Scenery();
            var (arm, bus) = CheckpointSceneBuilder.Place(scenery);
            scenery.PaintCauseway();
            var things = scenery.QueueThings();
            scenery.InspectionTable(new Vector3(6.3f, 0, -3));
            Wall(new Vector3(-12f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(12.2f, 1, 0), new Vector3(1, 4, 60));
            Wall(new Vector3(0, 1, -22), new Vector3(26, 4, 1));
            Wall(new Vector3(0, 1, 9), new Vector3(26, 4, 1));

            Transform Woman(string model, string name, float x, float z, float yaw, Color cloth, string? face = null, float shade = 1)
            {
                var woman = Person(model, name, new Vector3(x, 0, z), yaw);
                if (face != null) CampSceneBuilder.Face(woman, face, shade);
                LaneSceneBuilder.Tint(woman, name.ToLowerInvariant(), cloth);
                return woman;
            }
            Transform Man(string model, string name, float x, float z, float yaw, string face, float shade)
            {
                var man = Person(model, name, new Vector3(x, 0, z), yaw);
                CampSceneBuilder.Face(man, face, shade);
                return man;
            }

            var player = Player(new Vector3(5.4f, 0, 4.95f), 180, "ruwan", "Arul");
            CampSceneBuilder.Face(player.transform, "asela", 0.92f);
            var nimal = Person("nimal", "Nimal", new Vector3(5.2f, 0, 3.4f), 0);
            var soldier = Man("ruwan", "Soldier at the table", 7.15f, -3.1f, 270, "ruwan", 0.95f);
            var fish = Man("man3", "Fish seller", 2.6f, 2.9f, 20, "man3", 0.86f);
            var bride = Woman("woman2", "Bride", 2.6f, 0.7f, 5, new Color(1f, 0.93f, 0.62f));
            var wife = Woman("yogarani", "Wife of the sick man", 2.7f, -1.3f, 60, new Color(0.60f, 0.78f, 0.72f), "woman2", 0.9f);
            var patient = Person("sickman", "Sick man", new Vector3(2.45f, 0, -2.4f), 20);
            var yogarani = Person("yogarani", "Yogarani", new Vector3(4.95f, 0, -2.45f), 95);
            var kugan = Person("kugan", "Kugan", new Vector3(5.3f, 0, -3.6f), 75);
            foreach (var person in new[] { nimal, yogarani, patient, wife }) Object.DestroyImmediate(person.GetComponent<Collider>());

            var queue = new List<Transform>
            {
                Man("kugan", "Pupil", 4.35f, -4.25f, 60, "kugan", 0.88f), Man("kugan", "Pupil", 4.6f, -1.55f, 140, "kugan", 1.12f),
                Person("man1", "Traveller", new Vector3(2.75f, 0, -4.1f), 12), Woman("woman2", "Traveller in blue", 2.95f, -5.8f, -15, new Color(0.62f, 0.76f, 0.98f)),
                Man("man2", "Traveller", 2.7f, -7.5f, 40, "man3", 0.8f), Person("man2", "Traveller", new Vector3(2.95f, 0, -9.1f), -5),
                Woman("yogarani", "Traveller in green", 2.6f, -10.7f, 10, new Color(0.55f, 0.86f, 0.55f), "woman2", 0.8f), Man("man1", "Traveller", 2.9f, -12.3f, -12, "man2", 0.9f),
                Man("man3", "Traveller", 2.65f, -13.9f, 25, "man1", 0.9f), Woman("woman2", "Traveller in white", 2.95f, -15.6f, 0, new Color(0.95f, 0.95f, 0.98f), "yogarani", 0.95f),
                Person("man3", "Traveller", new Vector3(2.7f, 0, -17.2f), 15)
            };

            var world = new GameObject("Causeway").AddComponent<CausewayWorld>();
            world.start = Marker("Start", new Vector3(5.4f, 0.05f, 4.95f), 180);
            world.nimal = nimal;
            world.tableSoldier = soldier;
            world.yogarani = yogarani;
            world.kugan = kugan;
            world.patient = patient;
            world.travellers = new[] { fish, bride, wife };
            world.queue = queue.Select(p => p.gameObject).Append(things).ToArray();
            world.post = Marker("Post of Nimal", new Vector3(5.2f, 0, 3.4f), 185);
            world.shade = Marker("Shade", new Vector3(-8.95f, 0, -2), 90);
            world.besideShade = Marker("Beside the bench", new Vector3(-8.2f, 0, -0.9f), 215);
            world.table = Marker("Table", new Vector3(5.6f, 0, -3));
            world.tableSpot = Marker("Arul at the table", new Vector3(6.25f, 0.05f, -4.75f), 0);
            world.afterTable = Marker("Beside the table", new Vector3(5.9f, 0.05f, -0.9f), 340);
            world.wordsArul = Marker("Arul at the lesson", new Vector3(6.3f, 0.05f, 2.2f), 315);
            world.wordsYogarani = Marker("Yogarani at the lesson", new Vector3(4.85f, 0, 1.75f), 15);
            world.endSpot = Marker("Arul at the end", new Vector3(6.1f, 0.05f, 4.1f), 300);
            world.talkSpot = Marker("Arul in the queue", new Vector3(4, 0.05f, 0));
            world.barrierArm = arm;
            world.bus = bus;
            world.passengers = Passengers(bus);
            world.barrierSound = Source(Marker("Crank", new Vector3(4.2f, 1, 5)), Kenney("creak2"), 0.8f, 1, false, 3, 30);
            world.paper = Source(world.table, Kenney("bookOpen"), 0.9f, 1, false, 2, 20);

            world.menuView = Shot("Menu view of the causeway", new Vector3(8.4f, 2.5f, 10.5f), new Vector3(1.6f, 1.1f, -4), 48);
            world.talkView = Shot("Talk at the barrier", Vector3.up, Vector3.forward, 40);
            world.queueView = Shot("Talk in the queue", Vector3.up, Vector3.forward, 44);
            world.tableView = Shot("View of the table", new Vector3(6.1f, 1.8f, 0.1f), new Vector3(6.05f, 1.02f, -3.4f), 50);
            world.wordsView = Shot("View of the lesson", new Vector3(7.75f, 1.62f, 4.3f), new Vector3(5.35f, 1.14f, 2.3f), 46);
            world.endView = Shot("View of the bus", new Vector3(8.2f, 2.1f, 11.5f), new Vector3(1.2f, 1.5f, 2.2f), 54);
            world.filmWalk = Marker("Walk in the film of the causeway", new Vector3(1.6f, 0.05f, 25), 180);
            world.film = Film(world, scenery.WideLagoon());

            var game = Game(player, world, "m03");
            CheckpointSceneBuilder.Sound(game, bus);
            Save(scene, "Causeway");
        }

        /// <summary>People who sit in the bus when it drives on. The game shows them only then.</summary>
        private static GameObject Passengers(Transform bus)
        {
            var all = new GameObject("Passengers");
            all.transform.SetParent(bus, false);
            var models = new[] { "man1", "woman2", "sickman", "yogarani", "man3", "kugan", "man2", "woman2" };
            for (var i = 0; i < models.Length; i++)
            {
                var person = Person(models[i], "Passenger", Vector3.zero, 0);
                Object.DestroyImmediate(person.GetComponent<Collider>());
                person.SetParent(all.transform, false);
                // The seats are 1.07 metres high and 0.86 metres apart.
                person.localPosition = new Vector3(i % 2 == 0 ? -0.72f : 0.72f, 0.60f, 2.62f - (i / 2) * 1.72f - i % 2 * 0.86f);
            }
            all.SetActive(false);
            return all;
        }

        /// <summary>One shot for each line of the narrator: lagoon, road, barrier, soldiers and queue, faces, Arul, title.</summary>
        private static OpeningFilm Film(CausewayWorld world, GameObject far)
        {
            var film = new GameObject("Opening film of the causeway").AddComponent<OpeningFilm>();
            film.wideLand = far;
            film.view = Shot("Film view of the causeway", Vector3.up * 50, Vector3.zero, 45).GetComponent<CinemachineCamera>();
            film.view.Priority = 20;
            film.view.Lens.FarClipPlane = 2600;
            film.patrol = Marker("Nobody", Vector3.zero);
            film.thinFog = 0.0017f;
            OpeningFilm.Shot At(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float angle) =>
                new OpeningFilm.Shot { from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, angle = angle, light = 1 };
            film.shots = new[]
            {
                At(new Vector3(-120, 44, -190), new Vector3(-84, 34, -140), new Vector3(10, 0, 10), new Vector3(0, 0, 0), 48),
                At(new Vector3(1.5f, 11, -120), new Vector3(1.5f, 6.5f, -62), new Vector3(0, 1, -40), new Vector3(1, 1, 0), 50),
                At(new Vector3(-3.6f, 1.5f, 11), new Vector3(-1.4f, 1.6f, 9.4f), new Vector3(1.5f, 1.2f, 2), new Vector3(1.6f, 1.2f, 1), 48),
                At(new Vector3(7.7f, 2.0f, 6.6f), new Vector3(7.0f, 1.8f, 5.6f), new Vector3(3.6f, 1.2f, 0), new Vector3(3.4f, 1.2f, -1.5f), 46),
                At(new Vector3(5.5f, 1.6f, 1.9f), new Vector3(5.9f, 1.6f, 0.9f), new Vector3(2.5f, 1.25f, -1.6f), new Vector3(5.1f, 1.05f, -3.4f), 42),
                At(new Vector3(3.6f, 1.7f, 12.5f), new Vector3(3.3f, 1.6f, 11.5f), new Vector3(1.6f, 1.4f, 24), new Vector3(1.6f, 1.3f, 17), 42),
                At(new Vector3(0.6f, 2.6f, 14), new Vector3(0.6f, 17, 27), new Vector3(0.6f, 1.6f, 0), new Vector3(0.6f, 0, -14), 50)
            };
            return film;
        }
    }
}
