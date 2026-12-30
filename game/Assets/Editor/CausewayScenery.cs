using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// What Mission 3 adds to the checkpoint on the causeway: the table where bags are opened, the things people carry,
    /// and the wide land that is seen in the film. The place is invented. It follows the roads that cross the lagoons of the north.
    /// </summary>
    public sealed partial class Scenery
    {
        /// <summary>A plank table with schoolbooks on it, and an open school bag.</summary>
        public Transform InspectionTable(Vector3 at)
        {
            Place(at, Quaternion.identity, () =>
            {
                foreach (var x in new[] { -0.26f, 0, 0.26f }) With("planks").Box(new Vector3(x, 0.78f, 0), new Vector3(0.25f, 0.04f, 1.8f), 0.006f);
                foreach (var x in new[] { -0.3f, 0.3f })
                    foreach (var z in new[] { -0.78f, 0.78f }) With("wood").Box(new Vector3(x, 0.38f, z), new Vector3(0.07f, 0.76f, 0.07f), 0.006f);
                foreach (var z in new[] { -0.78f, 0.78f }) With("wood").Box(new Vector3(0, 0.62f, z), new Vector3(0.6f, 0.07f, 0.04f));
            });
            // Books in small piles, each a little turned. One lies open.
            var papers = new[] { "luggage", "bus cream", "seat", "bundle", "shutter" };
            for (var pile = 0; pile < 3; pile++)
                for (var i = 0; i < 4 - pile; i++)
                    Place(at + new Vector3(-0.14f + pile * 0.12f, 0.815f + i * 0.026f, -0.62f + pile * 0.36f), Quaternion.Euler(0, Any(-14, 14), 0), () =>
                    {
                        With(papers[(pile * 2 + i) % papers.Length]).Box(Vector3.zero, new Vector3(0.18f, 0.022f, 0.25f), 0.002f);
                        With("white").Box(new Vector3(0.004f, 0, 0), new Vector3(0.178f, 0.016f, 0.252f));
                    });
            Place(at + new Vector3(0.05f, 0.808f, 0.42f), Quaternion.Euler(0, 80, 0), () =>
            {
                foreach (var side in new[] { -1, 1 })
                    With("white").Sheet(8, 1, (u, v) => new Vector3(side * 0.19f * (side > 0 ? u : 1 - u), 0.02f * Mathf.Sin((side > 0 ? u : 1 - u) * Mathf.PI), (v - 0.5f) * 0.26f), (u, v) => new Vector2(u, v), true);
                // The outline of a map.
                With("shore").Sheet(24, 1, (u, v) =>
                {
                    var a = u * 2 * Mathf.PI;
                    return new Vector3(0.095f + Mathf.Cos(a) * v * (0.045f + 0.02f * Rough(Mathf.Cos(a) * 3, Mathf.Sin(a) * 3, 1)), 0.026f, -Mathf.Sin(a) * v * (0.08f + 0.03f * Rough(Mathf.Cos(a) * 4, 7 + Mathf.Sin(a) * 4, 1)));
                }, (u, v) => Vector2.zero, true);
            });
            Place(at + new Vector3(0.1f, 0.80f, 0.74f), Quaternion.Euler(0, 100, 0), () => With("sack").Box(new Vector3(0, 0.07f, 0), new Vector3(0.34f, 0.15f, 0.22f), 0.05f));
            var made = Finish("Table for bags");
            Solid("Table for bags", at + Vector3.up * 0.4f, new Vector3(0.8f, 0.8f, 1.8f));
            return made;
        }

        /// <summary>Two boxes of fish, the box of the bride, and a few bags.</summary>
        public GameObject QueueThings()
        {
            foreach (var (at, yaw) in new[] { (new Vector3(1.75f, 0.03f, 3.35f), 8f), (new Vector3(1.7f, 0.03f, 2.55f), -6f) })
                Place(at, Quaternion.Euler(0, yaw, 0), () =>
                {
                    With("wood").Box(new Vector3(0, 0.02f, 0), new Vector3(0.46f, 0.03f, 0.66f));
                    foreach (var side in new[] { -1, 1 })
                    {
                        foreach (var y in new[] { 0.08f, 0.19f })
                        {
                            With("planks").Box(new Vector3(side * 0.23f, y, 0), new Vector3(0.02f, 0.095f, 0.66f));
                            With("planks").Box(new Vector3(0, y, side * 0.33f), new Vector3(0.46f, 0.095f, 0.02f));
                        }
                    }
                    for (var i = 0; i < 22; i++)
                    {
                        Vector3 head = new Vector3(Any(-0.17f, 0.17f), 0.15f + 0.08f * (i / 22f), Any(-0.26f, 0.05f)), tail = head + new Vector3(Any(-0.05f, 0.05f), Any(-0.01f, 0.02f), Any(0.19f, 0.25f));
                        With("fish").Tube(new[] { head, Vector3.Lerp(head, tail, 0.3f), Vector3.Lerp(head, tail, 0.65f), Vector3.Lerp(head, tail, 0.9f), tail }, v => 0.004f + 0.024f * Mathf.Sin(Mathf.Pow(v, 0.7f) * Mathf.PI), 8);
                    }
                });
            Place(new Vector3(3.15f, 0.02f, 0.15f), Quaternion.Euler(0, 78, 0), () =>
            {
                With("shutter").Box(new Vector3(0, 0.17f, 0), new Vector3(0.66f, 0.30f, 0.42f), 0.02f);
                foreach (var x in new[] { -0.22f, 0.22f }) With("metal").Box(new Vector3(x, 0.17f, 0), new Vector3(0.03f, 0.31f, 0.43f));
                With("metal").Box(new Vector3(0, 0.24f, -0.215f), new Vector3(0.06f, 0.07f, 0.015f), 0.004f);
            });
            foreach (var (x, z, s) in new[] { (2.3f, -11.8f, 0.45f), (3.4f, -13.4f, 0.4f), (3.3f, -15.2f, 0.5f) })
                Place(new Vector3(x, s * 0.36f, z), Quaternion.Euler(0, x * 70, 3), () => With("bundle").Box(Vector3.zero, new Vector3(s, s * 0.78f, s * 0.9f), s * 0.3f));
            return Finish("Things in the queue").gameObject;
        }

        public void PaintCauseway()
        {
            PaintCamp();
            Paint("fish", null, new Color(0.62f, 0.66f, 0.70f), 0.75f);
            Paint("shutter", null, new Color(0.14f, 0.27f, 0.22f), 0.25f);
        }

        /// <summary>The causeway goes on to both sides and meets flat, wooded land. Only the film shows it.</summary>
        public GameObject WideLagoon()
        {
            PaintWide();
            _paint["open water"] = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Generated/scene water.mat");
            // The water near the road is 600 metres wide. This is the rest, in the same pattern.
            foreach (var (x0, x1, z0, z1) in new[] { (-2400f, 2400f, 300f, 2400f), (-2400f, 2400f, -2400f, -300f), (-2400f, -300f, -300f, 300f), (300f, 2400f, -300f, 300f) })
                With("open water").Sheet(1, 1, (u, v) => new Vector3(Mathf.Lerp(x0, x1, u), -0.42f, Mathf.Lerp(z0, z1, v)), (u, v) => new Vector2(Mathf.Lerp(x0, x1, u) / 600, Mathf.Lerp(z0, z1, v) / 600));
            float Shoreline(float z, int side) => side * (170 + 26 * Mathf.Sin(z / 71 + side) + 70 * Rough(z, side * 9, 0.013f));
            foreach (var way in new[] { -1, 1 })
            {
                // The road on its bank.
                With("earth").Sheet(12, 160, (u, v) =>
                {
                    float z = Mathf.Lerp(79.5f, 700, way > 0 ? v : 1 - v) * way, x = (u - 0.5f) * 32, edge = Mathf.Abs(x);
                    return new Vector3(x, edge > 12.6f + Rough(x, z, 0.12f) * 3 ? -1.2f : -0.02f, z);
                }, (u, v) => new Vector2(u * 32 / 3.5f, v * 620 / 3.5f));
                With("road").Sheet(4, 160, (u, v) => new Vector3((u - 0.5f) * 6.8f, 0.03f, Mathf.Lerp(79.5f, 700, way > 0 ? v : 1 - v) * way), (u, v) => new Vector2(u * 1.7f, v * 155));
                // Land on both sides, with a crooked shore.
                With("far earth").Sheet(60, 220, (u, v) =>
                {
                    float z = (v - 0.5f) * 1800, near = Shoreline(z, way), x = way > 0 ? Mathf.Lerp(near, 1500, u * u) : Mathf.Lerp(-1500, near, 1 - (1 - u) * (1 - u));
                    var inland = Mathf.Abs(x - near);
                    return new Vector3(x, inland < 0.5f ? -0.9f : 0.15f + 0.25f * Rough(x, z, 0.03f) + Mathf.Min(inland, 60) * 0.008f, z);
                }, (u, v) => new Vector2(u * 140, v * 200));
            }
            for (var i = 0; i < 130; i++)
            {
                var side = i % 2 == 0 ? 1 : -1;
                float z = Any(-420, 420), x = Shoreline(z, side) + side * Any(24, 330), r = Any(12, 34);
                Place(new Vector3(x, 0.75f + i * 0.0012f, z), Quaternion.identity, () => With(i % 3 == 0 ? "field green" : "scrub").Sheet(30, 1, (u, v) =>
                {
                    var a = u * 2 * Mathf.PI;
                    var edge = Mathf.Min(r, Mathf.Abs(x - Shoreline(z, side)) - 6) * (1 + 0.4f * Rough(Mathf.Cos(a) * 3 + x, Mathf.Sin(a) * 3 + z, 1));
                    return new Vector3(Mathf.Cos(a) * edge * v, 0, -Mathf.Sin(a) * edge * v);
                }, (u, v) => new Vector2(Mathf.Cos(u * 6.2832f) * v * r / 4, Mathf.Sin(u * 6.2832f) * v * r / 4), true));
            }
            var land = Finish("Wide lagoon").gameObject;

            List<Vector4> Spread(int count, float from, float to, float dense, float small, float big)
            {
                var found = new List<Vector4>();
                for (var i = 0; i < count * 8 && found.Count < count; i++)
                {
                    var side = _random.Next(2) == 0 ? 1 : -1;
                    float z = Any(-430, 430), x = Shoreline(z, side) + side * (from + (to - from) * Mathf.Pow(Any(0, 1), 1.7f));
                    if (Rough(x, z, 0.018f) > Any(-0.25f, dense)) found.Add(new Vector4(x, z, Any(0, 360), Any(small, big)));
                }
                return found;
            }
            Copies(land, "Palms", FarPalm("Palm by the lagoon"), Spread(700, 3, 330, 0.10f, 0.8f, 1.2f));
            Copies(land, "Trees", FarTree("Tree by the lagoon"), Spread(420, 5, 300, 0.05f, 0.7f, 1.3f));
            Copies(land, "Houses", FarHouse("House by the lagoon"), Spread(60, 18, 200, 0.10f, 0.9f, 1.1f));
            // A few palms along the bank.
            var bank = new List<Vector4>();
            foreach (var way in new[] { -1, 1 })
                for (var z = 88f; z < 420; z += Any(9, 22)) bank.Add(new Vector4((_random.Next(2) == 0 ? 1 : -1) * Any(8.5f, 11.5f), z * way, Any(0, 360), Any(0.8f, 1.15f)));
            Copies(land, "Palms on the bank", FarPalm("Palm on the bank"), bank);
            return land;
        }
    }
}
