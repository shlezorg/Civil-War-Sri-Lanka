using System;
using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Gameplay;
using UnityEditor;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// The lane of Mission 2, between the coast railway and the main road of Wellawatte. The lane, its houses and the
    /// school are invented. The setting follows descriptions of the place: a railway along the beach, lanes that run
    /// down to it from Galle Road, walled gardens, tiled roofs, coconut palms.
    /// x points east, away from the sea. The road of the lane lies along z = 0 and the back lane along z = 17.5.
    /// </summary>
    public sealed partial class Scenery
    {
        private static readonly string[] HousePaints = { "wall cream", "wall green", "whitewash", "wall rose", "wall blue" };

        public void PaintLane()
        {
            PaintCamp();
            Paint("wall cream", "concrete", new Color(1.45f, 1.28f, 0.92f), 0.05f, 0.6f);
            Paint("wall green", "concrete", new Color(0.86f, 1.10f, 0.92f), 0.05f, 0.6f);
            Paint("wall rose", "concrete", new Color(1.38f, 0.98f, 0.84f), 0.05f, 0.6f);
            Paint("wall blue", "concrete", new Color(0.82f, 1.02f, 1.20f), 0.05f, 0.6f);
            Paint("garden wall", "concrete", new Color(1.02f, 0.96f, 0.84f), 0.04f, 1f);
            Paint("soot", "concrete", new Color(0.20f, 0.185f, 0.175f), 0.02f, 1f);
            Paint("charred", "wood", new Color(0.09f, 0.08f, 0.075f), 0.05f);
            Paint("tiles", "tin", new Color(0.92f, 0.40f, 0.24f), 0.08f, 0.5f, true);
            Paint("asphalt", "road", new Color(0.42f, 0.42f, 0.43f), 0.15f, 0.8f);
            Paint("lane earth", "earth", new Color(0.86f, 0.78f, 0.66f), 0.04f, 1f);
            Paint("sand", "road", new Color(2.05f, 1.82f, 1.42f), 0.03f, 0.9f);
            Paint("ballast", "road", new Color(1.25f, 1.16f, 1.06f), 0.05f, 1.4f);
            Paint("rail", null, new Color(0.34f, 0.27f, 0.23f), 0.6f);
            Paint("shutter", null, new Color(0.14f, 0.27f, 0.22f), 0.25f);
            Paint("door", "wood", new Color(0.55f, 0.36f, 0.24f), 0.2f);
            Paint("awning", "cloth", new Color(0.62f, 0.30f, 0.20f), 0.04f, 1f, true);
            Paint("mat", "cloth", new Color(1.25f, 1.05f, 0.62f), 0.03f, 1f);
            Paint("palm trunk", "wood", new Color(0.72f, 0.68f, 0.62f), 0.05f, 2f);
            Paint("photo", null, new Color(0.30f, 0.27f, 0.24f), 0.5f);
            Paint("tree leaf", null, new Color(0.12f, 0.20f, 0.07f), 0.05f, 1, true);
            Glow("ember", new Color(1f, 0.30f, 0.05f), 2.2f);
        }

        /// <summary>Ground, road, back lane, beach, railway and sea.</summary>
        public void LaneGround()
        {
            With("lane earth").Sheet(120, 120, (u, v) => new Vector3(-25 + u * 105, -0.03f + 0.05f * Rough(u * 105, v * 100, 0.6f), -50 + v * 100), (u, v) => new Vector2(u * 30, v * 28));
            // The road rises a little to the middle and has worn edges.
            With("asphalt").Sheet(260, 16, (u, v) => new Vector3(-23 + u * 103, 0.02f + 0.06f * Mathf.Sin(v * Mathf.PI),
                (v - 0.5f) * (6.2f + 0.5f * Rough(u * 100, v > 0.5f ? 3 : 8, 1f))), (u, v) => new Vector2(u * 26, v * 1.6f));
            With("asphalt").Sheet(12, 160, (u, v) => new Vector3(66 + u * 10, 0.03f, -80 + v * 160), (u, v) => new Vector2(u * 2.5f, v * 40));
            foreach (var side in new[] { -1, 1 })
            {
                With("floor").Box(new Vector3(20, 0.05f, side * 3.75f), new Vector3(86, 0.14f, 0.9f), 0.02f);
                With("dark").Box(new Vector3(20, 0.012f, side * 3.2f), new Vector3(86, 0.03f, 0.2f));
            }
            // An open drain runs down the back lane.
            With("floor").Box(new Vector3(4, 0.0f, 18.5f), new Vector3(56, 0.06f, 0.36f), 0.01f);
            With("dark").Box(new Vector3(4, 0.031f, 18.5f), new Vector3(56, 0.012f, 0.20f));

            With("sand").Sheet(24, 300, (u, v) =>
            {
                var z = -300 + v * 600;
                var west = 1 - u;
                return new Vector3(-25 - west * 40, 0.02f - 3.4f * Mathf.Pow(Mathf.Clamp01((west - 0.24f) / 0.76f), 1.1f) + 0.12f * Rough(u * 40, z, 0.4f), z);
            }, (u, v) => new Vector2(u * 12, v * 170));
            With("ballast").Sheet(10, 240, (u, v) => new Vector3(-31.6f + u * 3.2f, 0.02f + 0.26f * Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 1.7f), -300 + v * 600), (u, v) => new Vector2(u * 1.6f, v * 300));
            for (var z = -90f; z < 110; z += 0.72f) With("trunk").Box(new Vector3(-30, 0.30f, z), new Vector3(2.7f, 0.12f, 0.24f), 0.015f);
            foreach (var x in new[] { -0.84f, 0.84f })
            {
                With("rail").Box(new Vector3(-30 + x, 0.44f, 0), new Vector3(0.07f, 0.13f, 600));
                With("rail").Box(new Vector3(-30 + x, 0.375f, 0), new Vector3(0.14f, 0.02f, 600));
            }
            for (var i = 0; i < 420; i++)
            {
                var s = Any(0.5f, 1.5f);
                Place(new Vector3(-36.5f - Any(0, 4.5f), -0.55f + Any(-0.4f, 0.35f), Any(-120, 130)), Quaternion.Euler(Any(0, 360), Any(0, 360), Any(0, 360)),
                    () => With("stone").Box(Vector3.zero, new Vector3(s, s * 0.75f, s * 0.9f), s * 0.22f, 2));
            }
            Finish("Lane ground");
            Solid("Ground of the lane", new Vector3(10, -0.5f, 0), new Vector3(120, 1, 120));

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            UnityEngine.Object.DestroyImmediate(sea.GetComponent<Collider>());
            sea.transform.position = new Vector3(-1545, -1.5f, 0);
            sea.transform.localScale = new Vector3(300, 1, 500);
            var m = PeopleBuilder.Surface("scene sea", null, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Surfaces/water_normal.png"), new Color(0.13f, 0.27f, 0.31f), 0.9f, 0.6f);
            m.SetTextureScale("_BaseMap", new Vector2(500, 840));
            sea.GetComponent<Renderer>().sharedMaterial = m;
            sea.AddComponent<WaterDrift>();
        }

        /// <summary>A roof of clay tiles in rows, with its ridge along x, over a house in the middle.</summary>
        private void TileRoof(float half, float length, float eave, float ridge, string paint = "tiles")
        {
            foreach (var side in new[] { -1, 1 })
                With(paint).Sheet(Mathf.RoundToInt(length * 12), 22, (u, v) =>
                {
                    var row = v * 11;
                    return new Vector3((u - 0.5f) * length * -side, Mathf.Lerp(eave, ridge, v) + 0.035f * Mathf.Sin(u * length * 3 * 2 * Mathf.PI) - 0.05f * (row - Mathf.Floor(row)), side * half * (1 - v));
                }, (u, v) => new Vector2(u * length / 2, v * half / 2));
            With(paint).Tube(new[] { new Vector3(-length / 2, ridge + 0.02f, 0), new Vector3(length / 2, ridge + 0.02f, 0) }, _ => 0.11f, 8);
        }

        /// <summary>One house of the 1950s or 60s. Its front looks along -z. A burnt one has lost its roof.</summary>
        private void House(Vector3 at, float yaw, string wall, bool burnt, int look)
        {
            const float w = 9, d = 7.6f, h = 3.3f;
            Place(at, Quaternion.Euler(0, yaw, 0), () =>
            {
                With("floor").Box(new Vector3(0, 0.14f, -0.5f), new Vector3(w + 0.5f, 0.32f, d + 1.6f), 0.02f);
                if (burnt)
                {
                    foreach (var z in new[] { -d / 2, d / 2 })
                    {
                        With(wall).Box(new Vector3(0, 0.75f, z), new Vector3(w, 1.5f, 0.2f));
                        foreach (var x in new[] { -3.9f, -1.35f, 1.35f, 3.9f }) With("soot").Box(new Vector3(x, 2.1f, z), new Vector3(1.2f, 2.4f, 0.21f));
                        With("soot").Box(new Vector3(0, 3.05f, z), new Vector3(w, 0.5f, 0.21f));
                    }
                    foreach (var x in new[] { -w / 2, w / 2 }) With("soot").Box(new Vector3(x, 1.8f, 0), new Vector3(0.2f, 3.0f + Any(0, 1), d));
                    for (var i = 0; i < 9; i++)
                        With("charred").Bar(new Vector3(-4 + i, 3.3f, d / 2), new Vector3(-4 + i + Any(-0.8f, 0.8f), i % 3 == 0 ? 0.4f : 4.4f, Any(-0.6f, 0.8f)), 0.06f, 6);
                    for (var i = 0; i < 60; i++)
                        Place(at + Quaternion.Euler(0, yaw, 0) * new Vector3(Any(-4, 4), 0.35f + Any(0, 0.35f), Any(-3.4f, 3.4f)), Quaternion.Euler(Any(-30, 30), Any(0, 360), Any(-30, 30)),
                            () => With(i % 4 == 0 ? "tiles" : "charred").Box(Vector3.zero, new Vector3(Any(0.2f, 1.1f), 0.07f, Any(0.1f, 0.3f))));
                    Place(at, Quaternion.Euler(0, yaw, 0), () =>
                    {
                        for (var i = 0; i < 26; i++) With("ember").Box(new Vector3(Any(-3.8f, 3.8f), 0.42f + Any(0, 0.2f), Any(-3.2f, 3.2f)), new Vector3(Any(0.05f, 0.3f), 0.05f, 0.06f));
                    });
                    return;
                }
                With(wall).Box(new Vector3(0, h / 2, 0), new Vector3(w, h, d));
                With("wall band").Box(new Vector3(0, 0.5f, 0), new Vector3(w + 0.02f, 0.4f, d + 0.02f));
                // Gables under the ridge.
                foreach (var side in new[] { -1, 1 })
                    With(wall).Sheet(1, 1, (u, v) => new Vector3(side * w / 2, h + v * 1.55f, (u - 0.5f) * d * (1 - v) * side), (u, v) => new Vector2(u * 4, v));
                TileRoof(d / 2 + 0.75f, w + 0.9f, h - 0.22f, h + 1.75f);
                // Veranda with its own lean-to roof.
                With("tiles").Sheet(110, 6, (u, v) => new Vector3((u - 0.5f) * 5.6f, Mathf.Lerp(2.45f, 3.0f, v) + 0.035f * Mathf.Sin(u * 5.6f * 3 * 2 * Mathf.PI), -d / 2 - 1.5f * (1 - v)), (u, v) => new Vector2(u * 3, v));
                foreach (var x in new[] { -2.6f, -0.9f, 0.9f, 2.6f }) With("whitewash").Box(new Vector3(x, 1.38f, -d / 2 - 1.3f), new Vector3(0.18f, 2.2f, 0.18f), 0.02f);
                With("door").Box(new Vector3(0, 1.3f, -d / 2 - 0.02f), new Vector3(1.05f, 2.05f, 0.08f), 0.01f);
                foreach (var y in new[] { 0.85f, 1.75f })
                    foreach (var x in new[] { -0.24f, 0.24f }) With("wood").Box(new Vector3(x, y, -d / 2 - 0.07f), new Vector3(0.36f, 0.72f, 0.03f), 0.01f);
                With("metal").Box(new Vector3(0.42f, 1.25f, -d / 2 - 0.09f), new Vector3(0.05f, 0.14f, 0.05f), 0.01f);
                foreach (var x in new[] { -3.1f, 3.1f })
                    foreach (var z in new[] { -1, 1 })
                    {
                        var shut = (look + (x > 0 ? 1 : 0) + z) % 3 != 0;
                        With("wood").Box(new Vector3(x, 1.75f, z * d / 2), new Vector3(1.5f, 1.35f, 0.10f), 0.01f);
                        With(shut ? "shutter" : "dark").Box(new Vector3(x, 1.75f, z * (d / 2 + 0.03f)), new Vector3(1.34f, 1.19f, 0.10f));
                        for (var i = 0; i < 9; i++)
                            if (shut) With("shutter").Box(new Vector3(x, 1.24f + i * 0.128f, z * (d / 2 + 0.09f)), new Vector3(1.28f, 0.05f, 0.04f));
                            else With("metal").Bar(new Vector3(x - 0.6f + i * 0.15f, 1.16f, z * (d / 2 + 0.09f)), new Vector3(x - 0.6f + i * 0.15f, 2.34f, z * (d / 2 + 0.09f)), 0.012f, 5);
                        With("whitewash").Box(new Vector3(x, 1.05f, z * (d / 2 + 0.07f)), new Vector3(1.7f, 0.08f, 0.24f), 0.01f);
                    }
                With("door").Box(new Vector3(1.2f, 1.25f, d / 2 + 0.02f), new Vector3(0.95f, 1.95f, 0.08f), 0.01f);
                With("whitewash").Box(new Vector3(-1.4f, 4.2f, 2.3f), new Vector3(0.6f, 1.9f, 0.6f), 0.02f);
            });
            Solid("House", at + Vector3.up * 1.7f, new Vector3(w + 0.2f, 3.4f, d + 0.4f));
        }

        private void GardenWall(Vector3 from, Vector3 to, float high, string paint = "garden wall")
        {
            var middle = (from + to) / 2;
            var length = Vector3.Distance(from, to);
            Place(middle, Quaternion.LookRotation(Vector3.Cross(to - from, Vector3.up)), () =>
            {
                With(paint).Box(new Vector3(0, high / 2, 0), new Vector3(length, high, 0.18f));
                With("floor").Box(new Vector3(0, high + 0.03f, 0), new Vector3(length + 0.06f, 0.09f, 0.28f), 0.02f);
            });
            var box = Solid("Garden wall", middle + Vector3.up * Mathf.Max(high, 1.2f) / 2, new Vector3(length, Mathf.Max(high, 1.2f), 0.26f));
            box.transform.rotation = Quaternion.LookRotation(Vector3.Cross(to - from, Vector3.up));
        }

        /// <summary>A boarded door in a garden wall, seen from both sides. Its origin is at the hinge.</summary>
        public GameObject YardDoor(string name, Vector3 hinge, float yaw, float width, float high, bool solid)
        {
            for (var i = 0; i < 6; i++) With("door").Box(new Vector3(width * (i + 0.5f) / 6, high / 2 + 0.05f, 0), new Vector3(width / 6 - 0.012f, high, 0.04f), 0.006f);
            foreach (var y in new[] { 0.25f, high - 0.2f }) With("wood").Box(new Vector3(width / 2, y, 0.035f), new Vector3(width, 0.10f, 0.03f), 0.005f);
            With("metal").Box(new Vector3(width - 0.12f, high * 0.55f, -0.04f), new Vector3(0.05f, 0.12f, 0.05f), 0.01f);
            var door = Finish(name, false);
            if (solid) Solid("Door", new Vector3(width / 2, Mathf.Max(high, 1.2f) / 2, 0), new Vector3(width, Mathf.Max(high, 1.2f), 0.2f), door);
            door.SetPositionAndRotation(hinge, Quaternion.Euler(0, yaw, 0));
            return door.gameObject;
        }

        /// <summary>Both rows of houses, their garden walls, and the back lane.</summary>
        public void LaneHouses()
        {
            var north = new[] { -16f, -4f, 8f, 20f, 35.5f, 47.5f, 59f };
            for (var i = 0; i < north.Length; i++) House(new Vector3(north[i], 0, 9.6f), 0, HousePaints[i % 5], i is 0 or 5, i);
            var south = new[] { -16f, -4f, 8f, 50f, 61f };
            for (var i = 0; i < south.Length; i++) House(new Vector3(south[i], 0, -9.6f), 180, HousePaints[(i + 3) % 5], i is 1 or 4, i + 1);
            // Behind the back lane stand the backs of the next street.
            for (var i = 0; i < 7; i++) House(new Vector3(-17 + i * 12.5f, 0, 27.5f), 180, HousePaints[(i * 2 + 1) % 5], i == 3, i);

            Vector3 P(float x, float z) => new Vector3(x, 0, z);
            const float back = 16.2f, far = 18.85f;
            GardenWall(P(-23, back), P(0.8f, back), 1.9f);
            GardenWall(P(0.8f, back), P(3.2f, back), 1.0f);
            GardenWall(P(3.2f, back), P(10.4f, back), 1.9f, "wall green");
            GardenWall(P(11.5f, back), P(14, back), 1.9f, "wall green");
            GardenWall(P(14, back), P(22.3f, back), 1.9f, "wall cream");
            GardenWall(P(23.7f, back), P(26.7f, back), 1.9f, "wall cream");
            GardenWall(P(29.3f, back), P(31, back), 1.9f);
            GardenWall(P(31, back), P(31, far), 1.9f);
            GardenWall(P(-23, far), P(31, far), 2.1f);
            GardenWall(P(-23, 12), P(-23, back), 1.9f);
            GardenWall(P(-23, far), P(-23, 34), 2.1f);
            // The passage to the road.
            GardenWall(P(26.7f, 4.6f), P(26.7f, back), 1.9f);
            GardenWall(P(29.3f, 4.6f), P(29.3f, back), 1.9f);
            // Between the gardens.
            foreach (var x in new[] { -10f, 14f }) GardenWall(P(x, 13.6f), P(x, back), 1.6f);
            // Low walls in front, with an opening for a gate.
            foreach (var (x, side) in north.Select(x => (x, 1)).Concat(south.Select(x => (x, -1))))
            {
                GardenWall(P(x - 5.7f, side * 4.4f), P(x - 0.8f, side * 4.4f), 1.0f, "whitewash");
                GardenWall(P(x + 0.8f, side * 4.4f), P(x + 5.7f, side * 4.4f), 1.0f, "whitewash");
                for (var i = 0; i < 9; i++) With("rail").Bar(new Vector3(x - 0.72f + i * 0.18f, 0.1f, side * 4.4f), new Vector3(x - 0.72f + i * 0.18f, 1.05f, side * 4.4f), 0.012f, 5);
                foreach (var y in new[] { 0.2f, 0.98f }) With("rail").Box(new Vector3(x, y, side * 4.4f), new Vector3(1.6f, 0.04f, 0.03f));
            }
            Finish("Lane houses");
            LaneThings();
        }

        /// <summary>What lies in the back lane, poles and wires, and washing left on a line.</summary>
        private void LaneThings()
        {
            // The album in the drain.
            Place(new Vector3(-12.6f, 0.07f, 18.35f), Quaternion.Euler(4, 32, 3), () =>
            {
                With("book").Box(Vector3.zero, new Vector3(0.44f, 0.02f, 0.30f), 0.004f);
                With("page").Box(new Vector3(0, 0.016f, 0), new Vector3(0.42f, 0.014f, 0.28f), 0.003f);
                foreach (var (x, z) in new[] { (-0.13f, 0.06f), (0.05f, -0.05f), (0.14f, 0.07f) }) With("photo").Box(new Vector3(x, 0.025f, z), new Vector3(0.10f, 0.004f, 0.075f));
            });
            Place(new Vector3(-12.1f, 0.02f, 17.9f), Quaternion.Euler(0, 70, 0), () => With("photo").Box(Vector3.zero, new Vector3(0.10f, 0.004f, 0.075f)));
            // The board of the tailor, burnt at one end, leans on the wall. Nothing is written on it that can be read.
            Place(new Vector3(-3.6f, 0.62f, 16.46f), Quaternion.Euler(-12, 0, 3), () =>
            {
                With("wall blue").Box(new Vector3(-0.3f, 0, 0), new Vector3(1.7f, 0.95f, 0.05f), 0.01f);
                With("charred").Box(new Vector3(0.95f, -0.04f, 0), new Vector3(0.85f, 0.87f, 0.055f), 0.02f);
                With("whitewash").Box(new Vector3(-0.55f, 0.1f, 0.03f), new Vector3(0.75f, 0.09f, 0.01f));
                With("whitewash").Box(new Vector3(-0.45f, -0.14f, 0.03f), new Vector3(0.95f, 0.05f, 0.01f));
                foreach (var z in new[] { 0.035f }) With("ember").Box(new Vector3(0.6f, -0.2f, z), new Vector3(0.05f, 0.24f, 0.01f));
            });
            // Rolls of cloth thrown out with it.
            for (var i = 0; i < 6; i++)
                Place(new Vector3(-1.9f + Any(-0.4f, 0.7f), 0.10f, 16.9f + Any(-0.2f, 0.3f)), Quaternion.Euler(0, Any(0, 180), 0),
                    () => With(new[] { "awning", "blanket", "bundle" }[i % 3]).Tube(new[] { new Vector3(-0.45f, 0, 0), new Vector3(0.45f, 0, 0) }, _ => 0.075f, 10));
            // Water barrel, bicycle wheel, broken pots, washing.
            With("tin").Tube(new[] { new Vector3(6.6f, 0, 16.75f), new Vector3(6.6f, 0.9f, 16.75f) }, _ => 0.29f, 22);
            Solid("Barrel", new Vector3(6.6f, 0.5f, 16.75f), new Vector3(0.6f, 1, 0.6f));
            for (var i = 0; i < 14; i++)
                Place(new Vector3(16 + Any(-0.6f, 0.6f), 0.04f, 18 + Any(-0.4f, 0.3f)), Quaternion.Euler(Any(-40, 40), Any(0, 360), 0), () => With("tiles").Box(Vector3.zero, new Vector3(0.16f, 0.02f, 0.13f), 0.005f));
            With("dark").Tube(new[] { new Vector3(3.6f, 2.2f, 14.8f), new Vector3(8, 2.0f, 14.7f), new Vector3(12.6f, 2.2f, 14.8f) }, _ => 0.008f, 4, false);
            foreach (var (x, wide) in new[] { (5f, 1.3f), (6.8f, 0.8f), (8.4f, 1.5f) })
                With("awning").Sheet(16, 8, (u, v) => new Vector3(x + (u - 0.5f) * wide, 2.05f - v * 1.0f, 14.72f + 0.05f * Mathf.Sin(u * 14) * v), (u, v) => new Vector2(u, v), true);
            // Poles and wires along the road.
            var poles = Enumerable.Range(0, 7).Select(i => new Vector3(-20 + i * 14.5f, 0, 4.05f)).ToArray();
            foreach (var foot in poles)
            {
                With("floor").Tube(new[] { foot - Vector3.up * 0.2f, foot + Vector3.up * 7.6f }, v => 0.15f - v * 0.05f, 10);
                With("rail").Box(foot + Vector3.up * 7.1f, new Vector3(0.08f, 0.08f, 1.5f));
                Solid("Pole", foot + Vector3.up * 2, new Vector3(0.3f, 4, 0.3f));
            }
            for (var i = 0; i + 1 < poles.Length; i++)
                foreach (var z in new[] { -0.65f, 0, 0.65f })
                {
                    Vector3 a = poles[i] + new Vector3(0, 7.18f, z), b = poles[i + 1] + new Vector3(0, 7.18f, z);
                    With("dark").Tube(Enumerable.Range(0, 9).Select(k => Vector3.Lerp(a, b, k / 8f) - Vector3.up * (0.45f * Mathf.Sin(k / 8f * Mathf.PI))).ToArray(), _ => 0.009f, 4, false);
                }
            Finish("Things in the lane");
        }

        /// <summary>The school: a wall with a gate, a yard, one long open classroom, a table and one tap.</summary>
        public void School()
        {
            Vector3 P(float x, float z) => new Vector3(x, 0, z);
            GardenWall(P(14.2f, -4.7f), P(26.4f, -4.7f), 1.7f, "whitewash");
            GardenWall(P(29.6f, -4.7f), P(43.8f, -4.7f), 1.7f, "whitewash");
            GardenWall(P(14.2f, -29), P(14.2f, -4.7f), 1.9f);
            GardenWall(P(43.8f, -4.7f), P(43.8f, -29), 1.9f);
            foreach (var x in new[] { 26.4f, 29.6f }) With("whitewash").Box(new Vector3(x, 1.15f, -4.7f), new Vector3(0.42f, 2.3f, 0.42f), 0.03f);

            const float west = 16, east = 42, front = -21, back = -27.5f, h = 3.5f;
            var middle = new Vector3((west + east) / 2, 0, (front + back) / 2);
            With("floor").Box(middle + Vector3.up * 0.15f, new Vector3(east - west + 1, 0.34f, 7.6f), 0.02f);
            With("wall cream").Box(new Vector3(middle.x, h / 2, back), new Vector3(east - west, h, 0.2f));
            foreach (var x in new[] { west, east }) With("wall cream").Box(new Vector3(x, h / 2, middle.z), new Vector3(0.2f, h, front - back));
            for (var i = 0; i <= 8; i++) With("whitewash").Box(new Vector3(Mathf.Lerp(west, east, i / 8f), h / 2, front), new Vector3(0.32f, h, 0.32f), 0.02f);
            for (var i = 0; i < 8; i++)
            {
                var x = Mathf.Lerp(west, east, (i + 0.5f) / 8);
                if (i % 2 == 0) With("wall cream").Box(new Vector3(x, 0.75f, front), new Vector3(3, 0.95f, 0.14f));
                // Benches pushed together.
                for (var row = 0; row < 3; row++) Place(new Vector3(x, 0.32f, -23 - row * 1.3f), Quaternion.Euler(0, Any(-6, 6), 0), () =>
                {
                    With("wood").Box(new Vector3(0, 0.42f, 0), new Vector3(2.3f, 0.05f, 0.30f), 0.01f);
                    foreach (var e in new[] { -1f, 1f }) With("wood").Box(new Vector3(e, 0.2f, 0), new Vector3(0.06f, 0.42f, 0.28f));
                });
            }
            With("dark").Box(new Vector3(24, 2.0f, back + 0.13f), new Vector3(3.4f, 1.3f, 0.04f));
            With("dark").Box(new Vector3(35, 2.0f, back + 0.13f), new Vector3(3.4f, 1.3f, 0.04f));
            Place(middle, Quaternion.identity, () => TileRoof(4.5f, east - west + 1.4f, h - 0.1f, h + 2.1f));
            Solid("School", middle + Vector3.up * 2, new Vector3(east - west + 0.6f, 4, 7.6f));

            Desk(new Vector3(31, 0, -14), new Vector3(1.7f, 0.76f, 0.75f));
            Book(new Vector3(31, 0.76f, -13.88f), 180, true);
            With("page").Box(new Vector3(31.6f, 0.765f, -14.05f), new Vector3(0.21f, 0.012f, 0.30f), 0.002f);
            With("metal").Tube(new[] { new Vector3(30.4f, 0.76f, -14.2f), new Vector3(30.4f, 0.86f, -14.2f) }, _ => 0.035f, 14);

            // One tap on a concrete post, over a small basin.
            With("floor").Box(new Vector3(37, 0.10f, -11), new Vector3(1.5f, 0.2f, 1.3f), 0.02f);
            With("whitewash").Box(new Vector3(37, 0.6f, -10.6f), new Vector3(0.26f, 1.2f, 0.26f), 0.02f);
            With("metal").Tube(new[] { new Vector3(37, 0.95f, -10.72f), new Vector3(37, 0.95f, -10.92f), new Vector3(37, 0.86f, -10.96f) }, _ => 0.022f, 8);
            With("metal").Bar(new Vector3(36.94f, 1.0f, -10.84f), new Vector3(37.06f, 1.0f, -10.84f), 0.012f, 6);
            foreach (var (x, z) in new[] { (36.2f, -11.9f), (37.6f, -11.7f), (36.5f, -12.5f) }) With("tin").Tube(new[] { new Vector3(x, 0, z), new Vector3(x, 0.32f, z) }, v => 0.12f + v * 0.05f, 16, false);
            Solid("Tap", new Vector3(37, 0.6f, -10.8f), new Vector3(1.2f, 1.2f, 1));
            Finish("School");
        }

        /// <summary>What people carried with them, spread on the ground of the yard the next morning.</summary>
        public GameObject Belongings()
        {
            for (var i = 0; i < 26; i++)
            {
                float x = Any(16, 42), z = Any(-19.5f, -7);
                if (Mathf.Abs(x - 31) < 2.4f && z > -16.5f && z < -11 || Mathf.Abs(x - 37) < 2 && z > -14) continue;
                Place(new Vector3(x, 0.02f, z), Quaternion.Euler(0, Any(0, 180), 0), () =>
                {
                    With("mat").Box(new Vector3(0, 0.01f, 0), new Vector3(1.8f, 0.02f, 0.9f), 0.005f);
                    With(i % 2 == 0 ? "bundle" : "luggage").Box(new Vector3(-0.6f, 0.17f, 0.1f), new Vector3(0.5f, 0.32f, 0.4f), i % 2 == 0 ? 0.14f : 0.03f);
                    if (i % 3 == 0) With("tin").Tube(new[] { new Vector3(0.5f, 0.02f, 0.2f), new Vector3(0.5f, 0.24f, 0.2f) }, v => 0.13f + 0.03f * Mathf.Sin(v * Mathf.PI), 14);
                });
            }
            return Finish("Belongings").gameObject;
        }

        /// <summary>A tall coconut palm with feather leaves, as along this coast. Palmyra palms belong to the north.</summary>
        private void Coconut(Vector3 place, float tall, int leaves = 22, int leaflets = 26)
        {
            var lean = new Vector3(Any(-2f, 1f), 0, Any(-1.2f, 1.2f));
            Vector3 Stem(float v) => new Vector3(0, tall * v - 0.4f * (1 - v), 0) + lean * Mathf.Pow(v, 1.7f);
            Place(place, Quaternion.identity, () =>
            {
                With("palm trunk").Tube(Enumerable.Range(0, 20).Select(i => Stem(i / 19f)).ToArray(), v => Mathf.Lerp(0.17f, 0.10f, v) + 0.14f * Mathf.Exp(-v * 22), 10);
                var crown = Stem(1);
                for (var i = 0; i < leaves; i++)
                {
                    float turn = i * 137.5f * Mathf.Deg2Rad, up = Mathf.Lerp(1.15f, -0.45f, i / (leaves - 1f)), length = Any(3.3f, 4.2f);
                    var way = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    var across = new Vector3(-way.z, 0, way.x);
                    Vector3 Rib(float t) => crown + way * (length * t * Mathf.Cos(up * (1 - t * 0.4f))) + Vector3.up * (length * (t * Mathf.Sin(up) - 0.62f * t * t));
                    var paint = i >= leaves - 3 ? "dry leaf" : "leaf";
                    With(paint).Tube(Enumerable.Range(0, 7).Select(k => Rib(k / 6f)).ToArray(), t => 0.032f - 0.024f * t, 5, false);
                    foreach (var side in new[] { -1, 1 })
                        With(paint).Sheet(leaflets * 2, 1, (u, v) =>
                        {
                            var tip = Mathf.RoundToInt(u * leaflets * 2) % 2 == 1;
                            var wide = 0.72f * Mathf.Pow(Mathf.Sin(Mathf.Clamp(u * 0.93f + 0.07f, 0, 1) * Mathf.PI), 0.45f) * (tip ? 1 : 0.16f) * v;
                            return Rib(Mathf.Clamp01(u + (tip ? v * 0.05f : 0))) + across * (side * wide * 0.82f) - Vector3.up * (wide * 0.62f);
                        }, (u, v) => new Vector2(u, v));
                }
                for (var i = 0; i < 8; i++)
                    With(i % 3 == 0 ? "dry leaf" : "leaf").Box(crown + new Vector3(Mathf.Cos(i * 0.8f) * 0.24f, -0.25f - 0.08f * (i % 2), Mathf.Sin(i * 0.8f) * 0.24f), Vector3.one * 0.22f, 0.10f, 3);
            });
        }

        private void ShadeTree(Vector3 at, float size)
        {
            Place(at, Quaternion.Euler(0, Any(0, 360), 0), () =>
            {
                With("trunk").Tube(new[] { new Vector3(0, -0.3f, 0), new Vector3(0.1f, 1.4f, 0) * size, new Vector3(0.3f, 3.2f, 0.1f) * size }, v => 0.22f - v * 0.1f, 9, false);
                for (var i = 0; i < 1500; i++)
                {
                    // Many small sprays of leaves on the outside of a round crown.
                    var way = new Vector3(Any(-1, 1), Any(-0.5f, 1), Any(-1, 1)).normalized;
                    var middle = new Vector3(0.3f, 4.1f, 0.1f) * size + Vector3.Scale(way, new Vector3(2.5f, 1.6f, 2.5f)) * (size * Any(0.55f, 1));
                    Vector3 a = Vector3.Cross(way, new Vector3(Any(-1, 1), 1, Any(-1, 1))).normalized * Any(0.12f, 0.24f), b = Vector3.Cross(way, a).normalized * Any(0.12f, 0.22f);
                    With(i % 3 == 0 ? "leaf" : "tree leaf").Sheet(2, 2, (u, v) => middle + a * ((u - 0.5f) * 2 * Mathf.Sin((v * 0.8f + 0.1f) * Mathf.PI)) + b * ((v - 0.5f) * 2) + way * (0.05f * Mathf.Sin(u * 9 + v * 7)), (u, v) => new Vector2(u, v));
                }
            });
        }

        /// <summary>A climbing plant that hangs over a garden wall on both sides, with or without flowers.</summary>
        private void Climber(Vector3 top, float wide, string? flowers)
        {
            for (var i = 0; i < 1300 * wide; i++)
            {
                float x = Any(-1, 1), side = Any(-1, 1), hang = Any(0, 1);
                var at = top + new Vector3(x * wide * (1 - 0.3f * hang), (0.32f * (1 - x * x) - hang * hang * 1.25f) * Any(0.5f, 1.1f) + 0.08f, side * (0.24f + 0.16f * Mathf.Sin(hang * 3)));
                Vector3 a = new Vector3(Any(-1, 1), Any(-0.6f, 0.6f), Any(-0.5f, 0.5f)).normalized * Any(0.035f, 0.06f), b = Vector3.Cross(a, new Vector3(Any(-0.8f, 0.8f), Any(-0.8f, 0.8f), 1)).normalized * Any(0.022f, 0.036f);
                With(flowers != null && i % 3 == 0 ? flowers : i % 2 == 0 ? "leaf" : "tree leaf").Sheet(2, 4, (u, v) => at + a * ((v - 0.5f) * 2) + b * ((u - 0.5f) * 2 * Mathf.Sin((v * 0.92f + 0.04f) * Mathf.PI)), (u, v) => new Vector2(u, v));
            }
        }

        public void LaneTrees()
        {
            Paint("flowers", null, new Color(0.62f, 0.06f, 0.26f), 0.1f, 1, true);
            Paint("pale flowers", null, new Color(0.80f, 0.55f, 0.20f), 0.1f, 1, true);
            foreach (var (x, z, wide, flowers) in new[] { (-19.5f, 18.85f, 1.5f, "flowers"), (-8f, 18.85f, 1.1f, null), (-6.6f, 16.2f, 1.2f, "pale flowers"), (5.2f, 18.85f, 1.8f, "flowers"), (13.2f, 16.2f, 0.9f, "flowers"),
                         (18.6f, 16.2f, 1.3f, null), (16.5f, 18.85f, 1.4f, "pale flowers"), (26.8f, 18.85f, 1.7f, "flowers"), (18, -4.7f, 1.6f, "flowers"), (36, -4.7f, 1.8f, null) }) Climber(new Vector3(x, z < 0 ? 1.75f : z > 17 ? 2.15f : 1.95f, z), wide, flowers);
            Finish("Climbing plants");
            // Weeds along the foot of the walls.
            for (var i = 0; i < 520; i++)
            {
                var row = i % 4;
                var root = row < 2 ? new Vector3(Any(-22, 30.6f), 0, row == 0 ? 16.36f + Any(0, 0.12f) : 18.7f) : new Vector3(row == 2 ? Any(26.9f, 27f) : Any(29, 29.1f), 0, Any(5, 16));
                if (row == 0 && (Mathf.Abs(root.x - 11) < 0.7f || Mathf.Abs(root.x - 23) < 0.9f || Mathf.Abs(root.x - 28) < 1.4f)) continue;
                var tall = Any(0.08f, 0.34f);
                for (var b = 0; b < 6; b++)
                {
                    var turn = Any(0, 6.28f);
                    var lean = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    With("grass").Sheet(1, 3, (u, v) => root + lean * (0.6f * tall * v * v) + Vector3.up * (tall * v) + new Vector3(-lean.z, 0, lean.x) * (0.016f * (u - 0.5f) * (1 - v * 0.9f)), (u, v) => new Vector2(u, v));
                }
            }
            Finish("Weeds in the lane");
            foreach (var (x, z, t) in new[] { (-24.6f, 9f, 10f), (-24.4f, 27f, 11.5f), (-24.8f, 41f, 9.5f), (-24.6f, -8f, 11f), (-24.4f, -24f, 10f), (-9.8f, 21.5f, 12f), (1.9f, 12f, 10.5f), (14.6f, 21.6f, 11.5f),
                         (30.4f, 11.6f, 11f), (40.8f, -19f, 12f), (17.4f, -18.4f, 10.5f), (2, -13, 11), (-10, -12, 10), (41.6f, 13, 12), (54, 13.5f, 10), (56, -13, 11) }) Coconut(new Vector3(x, 0, z), t);
            Finish("Coconut palms");
            foreach (var (x, z, s) in new[] { (33.6f, -17.6f, 1.05f), (-21, 21.5f, 0.8f), (24.5f, 22, 0.95f), (13.6f, 5.6f, 0.62f), (42, 8, 0.8f), (13, -13.5f, 0.9f) }) ShadeTree(new Vector3(x, 0, z), s);
            Solid("Tree", new Vector3(33.7f, 1, -17.6f), new Vector3(0.6f, 2, 0.6f));
            Finish("Shade trees");
        }

        /// <summary>Houses and palms beyond the lane, seen over the walls. The far part is only needed from the air.</summary>
        public (GameObject Near, GameObject Far) City()
        {
            GameObject Model(int look)
            {
                var wall = HousePaints[look % 5];
                var high = look == 2 ? 6.4f : 3.3f;
                With(wall).Box(new Vector3(0, high / 2, 0), new Vector3(9, high, 7.5f));
                for (var floor = 0; floor < (look == 2 ? 2 : 1); floor++)
                    foreach (var side in new[] { -1, 1 })
                        foreach (var x in new[] { -3f, 0f, 3f }) With("shutter").Box(new Vector3(x, 1.7f + floor * 3.1f, side * 3.77f), new Vector3(1.2f, 1.3f, 0.04f));
                if (look == 3)
                {
                    With("floor").Box(new Vector3(0, high + 0.1f, 0), new Vector3(9.6f, 0.2f, 8.1f));
                    With("tin").Tube(new[] { new Vector3(2, high, 1), new Vector3(2, high + 1.4f, 1) }, _ => 0.6f, 14);
                }
                else
                {
                    foreach (var side in new[] { -1, 1 })
                    {
                        With("tiles").Sheet(1, 1, (u, v) => new Vector3((u - 0.5f) * 10 * -side, Mathf.Lerp(high - 0.2f, high + 1.8f, v), side * 4.6f * (1 - v)), (u, v) => new Vector2(u * 5, v * 2));
                        With(wall).Sheet(1, 1, (u, v) => new Vector3(side * 4.5f, high + v * 1.6f, (u - 0.5f) * 7.5f * (1 - v) * side), (u, v) => new Vector2(u * 4, v));
                    }
                }
                foreach (var side in new[] { -1, 1 }) With("garden wall").Box(new Vector3(side * 6, 0.8f, 0), new Vector3(0.18f, 1.6f, 14));
                With("garden wall").Box(new Vector3(0, 0.8f, -7), new Vector3(12, 1.6f, 0.18f));
                var model = Finish("City house " + look, false).gameObject;
                return model;
            }
            var near = new GameObject("City");
            var far = new GameObject("Far city");
            Paint("city green", "earth", new Color(0.44f, 0.50f, 0.27f), 0.02f, 0.5f);
            With("city green").Sheet(30, 60, (u, v) => new Vector3(-25 + u * 1600, -0.12f, -1500 + v * 3000), (u, v) => new Vector2(u * 420, v * 800));
            Finish("City ground").SetParent(near.transform, true);
            var houses = Enumerable.Range(0, 4).Select(_ => (Near: new List<Vector4>(), Far: new List<Vector4>())).ToArray();
            var palms = (Near: new List<Vector4>(), Far: new List<Vector4>());
            for (var row = -21; row <= 21; row++)
                for (var i = 0; i < 26; i++)
                {
                    // Streets run down to the sea, with two rows of houses between them.
                    float x = -15 + i * 13.2f + Any(-1, 1), z = row * 17.5f + (row % 2 == 0 ? 2.5f : -2.5f);
                    if (z > -33 && z < 36 && x < 68 || x > 60 && x < 82 || Any(0, 1) < 0.07f) continue;
                    var close = z > -75 && z < 80 && x < 130;
                    var look = Mathf.Min(3, (int)Any(0, 4));
                    if (!close && Any(0, 1) < 0.25f) continue;
                    (close ? houses[look].Near : houses[look].Far).Add(new Vector4(x, z, row % 2 == 0 ? 180 : 0, Any(0.92f, 1.08f)));
                    if (Any(0, 1) < 0.5f) (close ? palms.Near : palms.Far).Add(new Vector4(x + 6.3f, z + Any(-6, 6), Any(0, 360), Any(0.75f, 1.15f)));
                }
            // Mango and jak trees between the houses.
            var trees = (Near: new List<Vector4>(), Far: new List<Vector4>());
            foreach (var (from, to) in new[] { (palms.Near, trees.Near), (palms.Far, trees.Far) })
                foreach (var p in from) to.Add(new Vector4(p.x + Any(-1, 1), p.y + Any(4, 9), Any(0, 360), Any(0.6f, 1.05f)));
            void Both(string name, GameObject model, List<Vector4> closeOnes, List<Vector4> farOnes)
            {
                Copies(far, name, UnityEngine.Object.Instantiate(model), farOnes);
                Copies(near, name, model, closeOnes);
            }
            for (var i = 0; i < 4; i++) Both("Houses " + i, Model(i), houses[i].Near, houses[i].Far);
            Coconut(Vector3.zero, 11, 16, 7);
            Both("Palms of the city", Finish("City palm", false).gameObject, palms.Near, palms.Far);
            Both("Trees of the city", FarTree(), trees.Near, trees.Far);
            return (near, far);
        }

        /// <summary>Two-storey shops on the main road at the top of the lane. Signs carry no real names.</summary>
        public void Shops()
        {
            for (var i = -3; i <= 3; i++)
            {
                var burnt = i is -2 or 1 or 2;
                Place(new Vector3(80, 0, i * 9.4f), Quaternion.Euler(0, 90, 0), () =>
                {
                    With(burnt ? "soot" : HousePaints[(i + 5) % 5]).Box(new Vector3(0, 3.6f, 0), new Vector3(9, 7.2f, 7));
                    With("floor").Box(new Vector3(0, 7.25f, 0), new Vector3(9.3f, 0.25f, 7.3f), 0.03f);
                    foreach (var x in new[] { -2.2f, 2.2f })
                    {
                        With("dark").Box(new Vector3(x, 1.5f, -3.5f), new Vector3(3.6f, 2.7f, 0.1f));
                        if (!burnt) for (var k = 0; k < 14; k++) With("metal").Box(new Vector3(x, 0.25f + k * 0.19f, -3.58f), new Vector3(3.5f, 0.13f, 0.06f), 0.02f);
                        With("dark").Box(new Vector3(x, 5.2f, -3.5f), new Vector3(1.6f, 1.5f, 0.1f));
                    }
                    With(burnt ? "charred" : "wall blue").Box(new Vector3(0, 3.5f, -3.62f), new Vector3(8.4f, 0.8f, 0.1f), 0.01f);
                    With(burnt ? "charred" : "awning").Sheet(20, 1, (u, v) => new Vector3((u - 0.5f) * 8.6f, 3.0f - v * 0.5f, -3.6f - v * 1.6f), (u, v) => new Vector2(u * 6, v));
                    if (burnt) for (var k = 0; k < 12; k++) With("ember").Box(new Vector3(Any(-3.8f, 3.8f), Any(0.2f, 1.2f), -3.57f), new Vector3(Any(0.1f, 0.4f), 0.05f, 0.03f));
                });
            }
            Finish("Shops");
        }

        /// <summary>A soft round picture for smoke, made from a formula.</summary>
        private static Material Puff(string name, Color colour)
        {
            var picture = PeopleBuilder.Keep("puff.asset", () =>
            {
                var t = new Texture2D(128, 128, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                t.SetPixels(Enumerable.Range(0, 128 * 128).Select(i =>
                {
                    float x = (i % 128 - 63.5f) / 63.5f, y = (i / 128 - 63.5f) / 63.5f, r = Mathf.Sqrt(x * x + y * y);
                    var lumps = Mathf.PerlinNoise(x * 2.4f + 7, y * 2.4f + 7) * 0.65f + Mathf.PerlinNoise(x * 6 + 3, y * 6 + 3) * 0.35f;
                    var a = Mathf.Pow(Mathf.Clamp01(1 - r), 1.2f) * Mathf.Clamp01(lumps * 1.7f - 0.15f);
                    var shade = 0.75f + 0.25f * lumps + 0.12f * y;
                    return new Color(shade, shade, shade, a);
                }).ToArray());
                t.Apply(true);
                return t;
            });
            var m = PeopleBuilder.Keep(name + ".mat", () => new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")));
            m.SetTexture("_BaseMap", picture);
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Surface", 1);
            m.SetFloat("_SrcBlend", 5);
            m.SetFloat("_DstBlend", 10);
            m.SetFloat("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = 3100;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>A column of smoke that leans with the wind from the sea.</summary>
        public static Transform Smoke(Vector3 at, float wide, float speed, float lasts, float thick, bool flames = false)
        {
            var root = new GameObject(flames ? "Flames" : "Smoke").transform;
            root.SetPositionAndRotation(at, Quaternion.Euler(-90, 0, 0));
            var system = root.gameObject.AddComponent<ParticleSystem>();
            system.Stop();
            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lasts * 0.7f, lasts);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.7f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(wide * 0.8f, wide * 1.5f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
            main.startColor = flames ? new Color(1f, 0.55f, 0.16f, 0.9f) : new Color(1, 1, 1, thick);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            var emission = system.emission;
            emission.rateOverTime = flames ? 14 : Mathf.Min(9, 90 / lasts);
            var form = system.shape;
            form.shapeType = ParticleSystemShapeType.Cone;
            form.angle = 7;
            form.radius = wide * 0.45f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, flames ? AnimationCurve.Linear(0, 1, 1, 0.2f) : AnimationCurve.Linear(0, 0.5f, 1, 3.2f));
            var drift = system.forceOverLifetime;
            drift.enabled = !flames;
            drift.space = ParticleSystemSimulationSpace.World;
            drift.x = 0.16f * speed;
            drift.z = 0.03f * speed;
            drift.y = 0;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(flames ? new Color(1, 0.4f, 0.2f) : new Color(1.0f, 0.98f, 0.95f), 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.12f), new GradientAlphaKey(0.55f, 0.6f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var turn = system.rotationOverLifetime;
            turn.enabled = true;
            turn.z = new ParticleSystem.MinMaxCurve(-0.12f, 0.12f);
            var view = root.GetComponent<ParticleSystemRenderer>();
            view.sharedMaterial = flames ? Puff("scene flame", new Color(2.6f, 1.5f, 0.7f, 0.9f)) : Puff("scene smoke", new Color(0.17f, 0.155f, 0.145f, 0.85f));
            view.maxParticleSize = 4;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }
    }
}
