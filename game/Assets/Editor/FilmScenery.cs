using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Gameplay;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// The land around the camp as it is seen from the air in the opening film, and the two vehicles of the patrol.
    /// The land is invented. It follows the flat north: lagoon, red earth, palmyra palms, small fenced houses.
    /// </summary>
    public sealed partial class Scenery
    {
        private const float WideSize = 1100, Shore = 235;

        /// <summary>The paints of land that is seen from far away.</summary>
        private void PaintWide()
        {
            Paint("far earth", "earth", new Color(0.66f, 0.50f, 0.43f), 0.02f, 0.6f);
            Paint("field green", "earth", new Color(0.34f, 0.44f, 0.22f), 0.02f, 0.5f);
            Paint("field dry", "earth", new Color(0.86f, 0.70f, 0.46f), 0.02f, 0.5f);
            Paint("scrub", "earth", new Color(0.50f, 0.50f, 0.28f), 0.02f, 0.5f);
            Paint("tree leaf", null, new Color(0.12f, 0.20f, 0.07f), 0.05f, 1, true);
            Paint("lagoon", null, new Color(0.07f, 0.13f, 0.16f), 0.93f);
            Paint("bush", null, new Color(0.13f, 0.18f, 0.08f), 0.02f, 1, true);
        }

        public GameObject WideLand()
        {
            PaintWide();

            float Coast(float x) => Shore + 26 * Mathf.Sin(x / 83) + 60 * Rough(x, 3, 0.017f);
            With("far earth").Sheet(220, 220, (u, v) =>
            {
                float x = (u - 0.5f) * WideSize, z = (v - 0.5f) * WideSize;
                var beach = Mathf.Clamp01((z - Coast(x) + 14) / 22);
                // The detailed ground of the camp lies on top of the middle.
                var near = Mathf.Abs(x) < 72 && Mathf.Abs(z + 14) < 72;
                return new Vector3(x, near ? -0.6f : -0.13f + 0.12f * Rough(x, z, 0.05f) - 2.4f * beach, z);
            }, (u, v) => new Vector2(u * WideSize / 9, v * WideSize / 9));
            // Flat land out to the horizon.
            With("far earth").Sheet(40, 40, (u, v) => new Vector3((u - 0.5f) * 5000, -1.7f, (v - 0.5f) * 5000), (u, v) => new Vector2(u * 550, v * 550));
            With("lagoon").Sheet(1, 1, (u, v) => new Vector3((u - 0.5f) * 5000, -1.0f, 180 + v * 2320), (u, v) => new Vector2(u, v));
            With("lane").Sheet(500, 4, (u, v) => new Vector3((u - 0.5f) * WideSize, Mathf.Abs(u - 0.5f) * WideSize < 74 ? -0.5f : 0.02f,
                -25.5f + (v - 0.5f) * (4.4f + Rough(u * 400, v > 0.5f ? 3 : 8, 1f))), (u, v) => new Vector2(u * WideSize / 4, v));

            bool Kept(float x, float z, float around) => Mathf.Abs(x) < 40 + around && z > -62 - around && z < 34 + around || Mathf.Abs(z + 25.5f) < 4 + around;
            // Dry grass and scrub in uneven patches, thin at the edge.
            for (var i = 0; i < 150; i++)
            {
                float x = Any(-440, 440), z = Any(-330, 200), r = Any(9, 30);
                if (Kept(x, z, r) || z + r > Coast(x) - 12) continue;
                Place(new Vector3(x, 0.06f + i * 0.0005f, z), Quaternion.Euler(0, Any(0, 360), 0), () =>
                    With("scrub").Sheet(40, 1, (u, v) =>
                    {
                        var a = u * 2 * Mathf.PI;
                        var edge = r * (1 + 0.5f * Rough(Mathf.Cos(a) * 3 + x, Mathf.Sin(a) * 3 + z, 1) + 0.16f * Rough(Mathf.Cos(a) * 14 + x, Mathf.Sin(a) * 14, 1));
                        return new Vector3(Mathf.Cos(a) * edge * v, 0, -Mathf.Sin(a) * edge * v);
                    }, (u, v) => new Vector2(Mathf.Cos(u * 6.2832f) * v * r / 4, Mathf.Sin(u * 6.2832f) * v * r / 4), true));
            }
            // The camera follows the patrol from here.
            bool InView(float x, float z) => x > 8 && x < 150 && z > -66 && z < -20;
            // Small plots, as seen from above, with low hedges between them.
            for (var i = 0; i < 300; i++)
            {
                float x = Any(-420, 420), z = Any(-300, 205), w = Any(16, 38), d = Any(14, 30), turn = Any(-8, 8);
                if (Kept(x, z, 24) || z + 24 > Coast(x) - 20) continue;
                Place(new Vector3(x, 0.02f + i * 0.0006f, z), Quaternion.Euler(0, turn, 0), () =>
                {
                    With(i % 3 == 0 ? "field dry" : "field green").Sheet(8, 8, (u, v) =>
                        new Vector3((u - 0.5f) * w, 0.05f + 0.04f * Mathf.Sin(v * 60), (v - 0.5f) * d), (u, v) => new Vector2(u * w / 5, v * d / 5));
                    foreach (var side in new[] { -1, 1 })
                    {
                        With("bush").Sheet(30, 1, (u, v) => new Vector3((u - 0.5f) * w, v * (0.8f + Rough(u * 40, x + side, 0.8f)), side * d / 2), (u, v) => Vector2.zero);
                        With("bush").Sheet(30, 1, (u, v) => new Vector3(side * w / 2, v * (0.8f + Rough(u * 40, z + side, 0.8f)), (u - 0.5f) * d), (u, v) => Vector2.zero);
                    }
                });
            }
            var land = Finish("Wide land").gameObject;

            // Hamlets: a few houses together, each in its own fenced yard.
            var houses = new List<Vector4>();
            for (var hamlet = 0; hamlet < 34; hamlet++)
            {
                float cx = Any(-390, 390), cz = Any(-280, 180);
                for (var i = 0; i < 6; i++)
                {
                    float x = cx + Any(-34, 34), z = cz + Any(-28, 28);
                    if (Kept(x, z, 9) || InView(x, z) || z > Coast(x) - 24 || houses.Any(h => Mathf.Abs(h.x - x) + Mathf.Abs(h.y - z) < 17)) continue;
                    houses.Add(new Vector4(x, z, Any(-30, 30) + (i % 2) * 180, Any(0.9f, 1.1f)));
                }
            }
            Copies(land, "Houses", FarHouse(), houses);

            var palms = new List<Vector4>();
            for (var i = 0; i < 2600 && palms.Count < 900; i++)
            {
                float x = Any(-430, 430), z = Any(-320, 235);
                // Palms stand in groves, with open ground between.
                if (Kept(x, z, 3) || InView(x, z) || z > Coast(x) - 9 || Rough(x, z, 0.016f) < Any(-0.22f, 0.12f)) continue;
                if (houses.Any(h => Mathf.Abs(h.x - x) + Mathf.Abs(h.y - z) < 6)) continue;
                palms.Add(new Vector4(x, z, Any(0, 360), Any(0.8f, 1.2f)));
            }
            Copies(land, "Palms", FarPalm(), palms);

            // Mango and neem trees give shade beside the houses.
            var trees = new List<Vector4>();
            foreach (var h in houses)
            {
                float x = h.x + Any(5, 8) * (trees.Count % 2 == 0 ? 1 : -1), z = h.y + Any(-6, 6);
                if (!Kept(x, z, 4) && !InView(x, z) && !houses.Any(o => Mathf.Abs(o.x - x) + Mathf.Abs(o.y - z) < 5.5f)) trees.Add(new Vector4(x, z, Any(0, 360), Any(0.7f, 1.25f)));
            }
            Copies(land, "Shade trees", FarTree(), trees);
            return land;
        }

        private static void Copies(GameObject land, string name, GameObject model, List<Vector4> places)
        {
            var copies = new GameObject(name).AddComponent<ManyCopies>();
            copies.transform.SetParent(land.transform, false);
            model.transform.SetParent(land.transform, true);
            model.SetActive(false);
            copies.model = model;
            copies.places = places.ToArray();
        }

        private GameObject FarTree(string name = "Tree seen from afar")
        {
            With("trunk").Tube(new[] { new Vector3(0, -0.3f, 0), new Vector3(0.1f, 1.6f, 0), new Vector3(0.3f, 3.2f, 0.1f) }, v => 0.24f - v * 0.1f, 7, false);
            foreach (var (at, r) in new[] { (new Vector3(0.2f, 4.2f, 0), 2.1f), (new Vector3(-1.4f, 3.7f, 0.6f), 1.5f), (new Vector3(1.5f, 3.6f, -0.7f), 1.6f), (new Vector3(0.3f, 3.5f, 1.6f), 1.4f), (new Vector3(-0.3f, 3.6f, -1.6f), 1.4f) })
                With("tree leaf").Sheet(18, 10, (u, v) =>
                {
                    float a = u * 2 * Mathf.PI, b = (v - 0.5f) * Mathf.PI;
                    var way = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b) * 0.72f, Mathf.Sin(a) * Mathf.Cos(b));
                    return at + way * (r * (1 + 0.35f * Rough(way.x * 3 + at.x * 5, way.z * 3 + way.y * 4, 1)));
                }, (u, v) => new Vector2(u, v), true);
            return Finish(name, false).gameObject;
        }

        private GameObject FarPalm(string name = "Palm seen from afar")
        {
            With("trunk").Tube(new[] { new Vector3(0, -0.4f, 0), new Vector3(0.1f, 4.5f, 0), new Vector3(0.35f, 9, 0.1f) }, v => 0.24f - v * 0.09f, 7, false);
            var crown = new Vector3(0.35f, 9, 0.1f);
            for (var i = 0; i < 18; i++)
            {
                var dead = i >= 15;
                var tilt = dead ? -70 : Mathf.Lerp(75, -35, Mathf.Sqrt(i / 14f));
                var turn = Quaternion.Euler(-tilt, i * 137.5f, 0);
                With(dead ? "dry leaf" : "leaf").Sheet(14, 1, (u, v) =>
                {
                    var a = Mathf.Lerp(-130, 130, u) * Mathf.Deg2Rad;
                    var r = v * (Mathf.RoundToInt(u * 14) % 2 == 1 ? 1.15f : 0.8f);
                    return crown + turn * new Vector3(Mathf.Sin(a) * r, 0.05f - v * 0.15f, 1.05f + Mathf.Cos(a) * r);
                }, (u, v) => new Vector2(u, v));
            }
            return Finish(name, false).gameObject;
        }

        /// <summary>Low clay walls, a steep palm-leaf roof, a kitchen beside it, and a leaf fence around the yard.</summary>
        private GameObject FarHouse(string name = "House seen from afar")
        {
            void Hut(Vector3 at, float w, float d, float wall, float ridge) => Place(at, Quaternion.identity, () =>
            {
                With("wall").Box(new Vector3(0, wall / 2, 0), new Vector3(w, wall, d));
                foreach (var side in new[] { -1, 1 })
                {
                    With("thatch").Sheet(16, 3, (u, v) => new Vector3((0.5f - u) * (w + 1.2f) * -side, Mathf.Lerp(wall - 0.35f, ridge, v) + 0.1f * Rough(u * 30, v * 9, 1), side * (d / 2 + 0.9f) * (1 - v)),
                        (u, v) => new Vector2(u * (w + 1.2f) / 1.3f, v * 2));
                    With("wall").Sheet(1, 1, (u, v) => new Vector3(side * w / 2, wall + v * (ridge - wall - 0.15f), (u - 0.5f) * d * (1 - v) * side), (u, v) => new Vector2(u * d, v), true);
                }
            });
            Hut(Vector3.zero, 5.2f, 3.8f, 2.1f, 3.9f);
            Hut(new Vector3(-4.8f, 0, -3.2f), 2.8f, 2.6f, 1.3f, 3.0f);
            With("doorway").Box(new Vector3(0, 1.0f, 1.92f), new Vector3(0.8f, 1.7f, 0.04f));
            foreach (var (ax, az, bx, bz) in new[] { (-8f, 7f, -1f, 7f), (1f, 7f, 7f, 7f), (7f, 7f, 7f, -6.5f), (7f, -6.5f, -8f, -6.5f), (-8f, -6.5f, -8f, 7f) })
            {
                Vector3 a = new Vector3(ax, 0, az), b = new Vector3(bx, 0, bz);
                var length = Vector3.Distance(a, b);
                With("thatch").Sheet(Mathf.RoundToInt(length * 1.5f), 1, (u, v) => Vector3.Lerp(a, b, u) + Vector3.up * (v * (1.7f + Rough(u * length, ax, 1.7f) * 0.4f) - 0.2f), (u, v) => new Vector2(v * 1.3f, u * length / 1.3f), true);
            }
            return Finish(name, false).gameObject;
        }

        /// <summary>One jeep and one light truck, as in the records of July 1983. No unit sign or number is shown.</summary>
        public Transform Patrol()
        {
            var root = new GameObject("Patrol").transform;
            Paint("canvas", "cloth", new Color(0.50f, 0.52f, 0.34f), 0.05f);
            void Roll(float x, float z, float r) => With("tyre").Tube(new[] { new Vector3(x - 0.11f, r, z), new Vector3(x + 0.11f, r, z) }, _ => r, 22);
            // Both face along z.
            With("army green").Box(new Vector3(0, 0.72f, -0.35f), new Vector3(1.5f, 0.46f, 2.5f), 0.05f);
            With("army green").Box(new Vector3(0, 0.84f, 1.25f), new Vector3(1.12f, 0.42f, 1.05f), 0.06f);
            foreach (var x in new[] { -0.67f, 0.67f }) With("army green").Box(new Vector3(x, 0.86f, 1.25f), new Vector3(0.36f, 0.07f, 1.05f), 0.02f);
            With("glass").Box(new Vector3(0, 1.28f, 0.68f), new Vector3(1.3f, 0.44f, 0.02f));
            foreach (var y in new[] { 1.06f, 1.50f }) With("army green").Box(new Vector3(0, y, 0.68f), new Vector3(1.4f, 0.04f, 0.05f), 0.01f);
            With("canvas").Sheet(12, 6, (u, v) => new Vector3((u - 0.5f) * 1.5f, 1.55f + 0.14f * Mathf.Sin(u * Mathf.PI), -1.55f + v * 2.25f), (u, v) => new Vector2(u, v * 2), true);
            foreach (var x in new[] { -0.74f, 0.74f })
                foreach (var z in new[] { -1.5f, -0.5f }) With("dark").Bar(new Vector3(x, 0.9f, z), new Vector3(x, 1.56f, z), 0.02f, 6);
            foreach (var x in new[] { -0.68f, 0.68f })
                foreach (var z in new[] { -1.05f, 1.25f }) Roll(x, z, 0.38f);
            foreach (var x in new[] { -0.4f, 0.4f }) With("bulb").Box(new Vector3(x, 0.88f, 1.785f), new Vector3(0.17f, 0.17f, 0.02f), 0.005f);
            foreach (var x in new[] { -0.6f, 0.6f }) With("tail light").Box(new Vector3(x, 0.78f, -1.61f), new Vector3(0.10f, 0.08f, 0.02f));
            Finish("Jeep", false).SetParent(root, false);

            With("army green").Box(new Vector3(0, 1.32f, 1.25f), new Vector3(1.95f, 1.35f, 1.25f), 0.10f);
            With("army green").Box(new Vector3(0, 1.05f, 2.25f), new Vector3(1.5f, 0.78f, 1.0f), 0.10f);
            With("glass").Box(new Vector3(0, 1.62f, 1.885f), new Vector3(1.6f, 0.5f, 0.02f));
            With("dark").Box(new Vector3(0, 0.72f, -0.6f), new Vector3(0.9f, 0.16f, 5.2f));
            With("planks").Box(new Vector3(0, 1.02f, -1.45f), new Vector3(2.1f, 0.10f, 3.9f));
            foreach (var x in new[] { -1.04f, 1.04f }) With("army green").Box(new Vector3(x, 1.32f, -1.45f), new Vector3(0.05f, 0.55f, 3.9f), 0.01f);
            With("canvas").Sheet(20, 24, (u, v) =>
            {
                var a = Mathf.Lerp(Mathf.PI, 0, u);
                return new Vector3(Mathf.Cos(a) * 1.07f, 1.55f + Mathf.Pow(Mathf.Max(0, Mathf.Sin(a)), 0.55f) * (1.05f - 0.04f * Mathf.Abs(Mathf.Sin(v * 4 * Mathf.PI))), -3.35f + v * 3.85f);
            }, (u, v) => new Vector2(u * 3, v * 4), true);
            foreach (var x in new[] { -0.9f, 0.9f })
                foreach (var z in new[] { -2.3f, 2.15f }) Roll(x, z, 0.46f);
            foreach (var x in new[] { -0.55f, 0.55f }) With("bulb").Box(new Vector3(x, 1.08f, 2.76f), new Vector3(0.20f, 0.20f, 0.02f), 0.005f);
            foreach (var x in new[] { -0.9f, 0.9f }) With("tail light").Box(new Vector3(x, 0.95f, -3.41f), new Vector3(0.13f, 0.09f, 0.02f));
            var truck = Finish("Light truck", false);
            truck.SetParent(root, false);
            truck.localPosition = new Vector3(0, 0, -15);

            foreach (var (z, y) in new[] { (1.9f, 0.9f), (-12.1f, 1.1f) })
            {
                var beam = new GameObject("Headlights").AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.color = new Color(1f, 0.86f, 0.62f);
                beam.intensity = 90;
                beam.range = 45;
                beam.spotAngle = 62;
                beam.innerSpotAngle = 20;
                beam.transform.SetParent(root, false);
                beam.transform.SetLocalPositionAndRotation(new Vector3(0, y, z), Quaternion.Euler(7, 0, 0));
            }
            return root;
        }
    }
}
