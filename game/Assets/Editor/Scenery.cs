using System;
using System.Collections.Generic;
using System.Linq;
using EchoesNorth.Gameplay;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace EchoesNorth.EditorTools
{
    /// <summary>Models the causeway, bus, hut, shelter, trees and small details from code.</summary>
    public sealed partial class Scenery
    {
        private readonly Dictionary<string, Shapes> _shapes = new Dictionary<string, Shapes>();
        private readonly Dictionary<string, Material> _paint = new Dictionary<string, Material>();
        private readonly Random _random = new Random(84);

        private float Any(float from, float to) => Mathf.Lerp(from, to, (float)_random.NextDouble());

        public Scenery()
        {
            Paint("earth", "earth", new Color(0.80f, 0.62f, 0.52f), 0.05f, 1.2f);
            Paint("road", "road", new Color(1.15f, 1.10f, 1.04f), 0.12f, 0.8f);
            Paint("thatch", "thatch", new Color(1.15f, 1.0f, 0.75f), 0.05f, 1.4f, true);
            Paint("planks", "planks", new Color(1.35f, 1.25f, 1.1f), 0.1f);
            Paint("wood", "wood", new Color(0.72f, 0.66f, 0.58f), 0.12f);
            Paint("trunk", "wood", new Color(0.36f, 0.33f, 0.30f), 0.05f, 2f);
            Paint("tin", "tin", new Color(0.95f, 0.86f, 0.78f), 0.42f, 1f, true);
            Paint("sack", "cloth", new Color(1.75f, 1.5f, 1.05f), 0.03f, 1f);
            Paint("luggage", "cloth", new Color(0.85f, 0.45f, 0.30f), 0.15f);
            Paint("bundle", "cloth", new Color(1.5f, 1.45f, 1.3f), 0.05f);
            Paint("bus red", null, new Color(0.50f, 0.055f, 0.04f), 0.48f);
            Paint("bus cream", null, new Color(0.80f, 0.72f, 0.52f), 0.5f);
            Paint("dark", null, new Color(0.055f, 0.05f, 0.05f), 0.25f);
            Paint("tyre", null, new Color(0.03f, 0.03f, 0.03f), 0.15f);
            Paint("metal", null, new Color(0.55f, 0.55f, 0.54f), 0.7f);
            Paint("lamp", null, new Color(0.95f, 0.93f, 0.85f), 0.9f);
            Paint("seat", null, new Color(0.16f, 0.09f, 0.06f), 0.3f);
            Paint("red", null, new Color(0.58f, 0.06f, 0.05f), 0.35f);
            Paint("white", null, new Color(0.86f, 0.84f, 0.78f), 0.3f);
            Paint("leaf", null, new Color(0.17f, 0.25f, 0.09f), 0.28f, 1, true);
            Paint("dry leaf", null, new Color(0.42f, 0.32f, 0.17f), 0.05f, 1, true);
            Paint("grass", null, new Color(0.42f, 0.40f, 0.17f), 0.1f, 1, true);
            Paint("shore", null, new Color(0.16f, 0.21f, 0.11f), 0f, 1, true);
            Paint("stone", "road", new Color(2.6f, 2.3f, 2.0f), 0.05f);
            var glass = Paint("glass", null, new Color(0.10f, 0.14f, 0.15f, 0.45f), 0.93f);
            glass.SetFloat("_Surface", 1);
            glass.SetFloat("_SrcBlend", 5);
            glass.SetFloat("_DstBlend", 10);
            glass.SetFloat("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = 3000;
        }

        private Material Paint(string name, string? surface, Color tint, float smooth, float bump = 1, bool bothSides = false)
        {
            Texture2D? Load(string file) => surface == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Art/Surfaces/{surface}{file}.jpg");
            var m = PeopleBuilder.Surface("scene " + name, Load(""), Load("_normal"), tint, smooth, bump);
            if (bothSides) PeopleBuilder.ShowBothSides(m);
            return _paint[name] = m;
        }

        private Shapes With(string paint)
        {
            if (!_shapes.TryGetValue(paint, out var s)) _shapes[paint] = s = new Shapes();
            return s;
        }

        private void Place(Vector3 at, Quaternion turn, Action build)
        {
            foreach (var name in _paint.Keys) With(name).At = Matrix4x4.TRS(at, turn, Vector3.one);
            build();
            foreach (var s in _shapes.Values) s.At = Matrix4x4.identity;
        }

        /// <summary>Puts everything collected so far into one object, with one mesh for each surface.</summary>
        private Transform Finish(string name, bool still = true)
        {
            var root = new GameObject(name).transform;
            foreach (var (paint, shapes) in _shapes.Where(s => !s.Value.IsEmpty).Select(s => (s.Key, s.Value)))
            {
                var part = new GameObject(paint);
                part.transform.SetParent(root, false);
                part.AddComponent<MeshFilter>().sharedMesh = PeopleBuilder.KeepMesh(shapes.ToMesh(paint), $"{name} {paint}.asset");
                var view = part.AddComponent<MeshRenderer>();
                view.sharedMaterial = _paint[paint];
                if (paint == "grass" || paint == "shore") view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                part.isStatic = still;
            }
            _shapes.Clear();
            return root;
        }

        private static BoxCollider Solid(string name, Vector3 centre, Vector3 size, Transform? parent = null)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.localPosition = centre;
            box.size = size;
            return box;
        }

        private static float Rough(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + 100, z * scale + 100) - 0.5f;

        private static float Curve(float u) => 0.22f * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(u * 2 - 1, 4)));

        public void Ground()
        {
            const float length = 160;
            Vector3 Land(float u, float v)
            {
                float x = (u - 0.5f) * 34, z = (v - 0.5f) * length, side = Mathf.Abs(x);
                var shore = 12.6f + Rough(x > 0 ? 40 : 0, z, 0.12f) * 3f;
                var y = Rough(x, z, 0.6f) * 0.10f * Mathf.Clamp01((side - 3.6f) / 2) - 0.02f;
                if (side > shore) y -= Mathf.Pow(side - shore, 1.2f) * 0.42f;
                return new Vector3(x, y, z);
            }
            float Height(float x, float z) => Land(x / 34 + 0.5f, z / length + 0.5f).y;

            With("earth").Sheet(110, 320, Land, (u, v) => new Vector2(u * 34 / 3.5f, v * length / 3.5f));
            With("road").Sheet(40, 400, (u, v) =>
            {
                var z = (v - 0.5f) * length;
                var left = -3.4f + Rough(3, z, 0.9f) * 0.8f + Rough(9, z, 3f) * 0.3f;
                var right = 3.4f + Rough(6, z, 0.9f) * 0.8f + Rough(12, z, 3f) * 0.3f;
                return new Vector3(Mathf.Lerp(left, right, u), 0.022f + 0.02f * (1 - Mathf.Pow(Mathf.Abs(u * 2 - 1), 6)), z);
            }, (u, v) => new Vector2(u * 6.8f / 4, v * length / 4));

            var grass = With("grass");
            for (var i = 0; i < 1500; i++)
            {
                float x = Any(4.2f, 13.2f) * (_random.Next(2) == 0 ? 1 : -1), z = Any(-60, 60);
                if (Rough(x, z, 0.35f) < 0.02f || InTheWay(x, z)) continue;
                var root = new Vector3(x, Height(x, z) - 0.02f, z);
                var tall = Any(0.12f, 0.42f);
                for (var b = 0; b < 9; b++)
                {
                    var a = Any(0, 6.28f);
                    var lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Any(0.05f, 0.5f) * tall;
                    var wide = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.008f;
                    var from = root + new Vector3(Any(-0.09f, 0.09f), 0, Any(-0.09f, 0.09f));
                    var height = tall * Any(0.6f, 1.1f);
                    grass.Sheet(1, 3, (u, v) => from + lean * (v * v) + Vector3.up * (height * v) + wide * ((u - 0.5f) * 2 * (1 - v * 0.95f)), (u, v) => new Vector2(u, v));
                }
            }
            for (var i = 0; i < 260; i++)
            {
                float x = Any(3.6f, 13.5f) * (_random.Next(2) == 0 ? 1 : -1), z = Any(-60, 60), size = Mathf.Pow(Any(0.25f, 1), 3) * 0.26f;
                if (InTheWay(x, z)) continue;
                Place(new Vector3(x, Height(x, z), z), Quaternion.Euler(Any(0, 360), Any(0, 360), Any(0, 360)),
                    () => With("stone").Box(Vector3.zero, new Vector3(size, size * Any(0.6f, 0.9f), size * Any(0.7f, 1.2f)), size * 0.26f, 3));
            }
            // A low, dark line of trees far away on both sides. The north is flat, so there are no hills.
            foreach (var side in new[] { -1, 1 })
                With("shore").Sheet(200, 1, (u, v) => new Vector3(side * 150,
                    -0.6f + v * (2.4f + Rough(side * 5, u * 400, 0.09f) * 0.9f + Rough(side * 9, u * 400, 0.9f) * 0.8f), (0.5f - u) * 420 * side), (u, v) => Vector2.zero);
            Finish("Ground");
            Solid("Ground to stand on", new Vector3(0, -0.5f, 0), new Vector3(40, 1, length));

            var water = GameObject.CreatePrimitive(PrimitiveType.Plane);
            water.name = "Water";
            UnityEngine.Object.DestroyImmediate(water.GetComponent<Collider>());
            water.transform.position = new Vector3(0, -0.42f, 0);
            water.transform.localScale = new Vector3(60, 1, 60);
            var m = PeopleBuilder.Surface("scene water", null, AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Surfaces/water_normal.png"), new Color(0.16f, 0.25f, 0.24f), 0.94f, 0.35f);
            m.SetTextureScale("_BaseMap", new Vector2(90, 90));
            water.GetComponent<Renderer>().sharedMaterial = m;
            water.AddComponent<WaterDrift>();
        }

        private static bool InTheWay(float x, float z) =>
            x > 5 && x < 12.6f && z > 0.5f && z < 8.8f || x < -5.6f && x > -11 && z > -5 && z < 1 || Mathf.Abs(x) < 4.1f;

        public void Shelter()
        {
            Place(new Vector3(-8.25f, 0, -2), Quaternion.identity, () =>
            {
                foreach (var x in new[] { -1.75f, 1.75f })
                {
                    foreach (var z in new[] { -2f, 0f, 2f })
                    {
                        var top = new Vector3(x + Any(-0.05f, 0.05f), 2.25f, z);
                        var middle = new Vector3(x + Any(-0.03f, 0.03f), 1.1f, z + Any(-0.03f, 0.03f));
                        With("wood").Tube(new[] { new Vector3(x, -0.1f, z), middle, top }, v => 0.065f - v * 0.012f, 9);
                    }
                    With("wood").Bar(new Vector3(x, 2.25f, -2.5f), new Vector3(x, 2.25f, 2.5f), 0.045f);
                }
                With("wood").Bar(new Vector3(0, 3.1f, -2.6f), new Vector3(0, 3.1f, 2.6f), 0.05f);
                foreach (var z in new[] { -2.4f, -1.2f, 0, 1.2f, 2.4f })
                    foreach (var side in new[] { -1, 1 }) With("wood").Bar(new Vector3(0, 3.1f, z), new Vector3(side * 2.3f, 2.02f, z), 0.028f, 7);
                // Woven palm leaf in overlapping rows, ragged along the lower edge.
                foreach (var side in new[] { -1, 1 })
                    for (var row = 0; row < 6; row++)
                    {
                        float inner = row / 6f - 0.03f, outer = (row + 1.45f) / 6f, seed = row * 7 + side * 31;
                        With("thatch").Sheet(90, 3, (u, v) =>
                        {
                            var ragged = (1 - v) * (1 - v) * Rough(seed, u * 90, 0.9f) * 0.10f;
                            var t = Mathf.Lerp(outer + ragged, inner, v);
                            return new Vector3(side * 2.35f * t, 3.17f - 1.10f * t + 0.035f * (1 - v) + Rough(u * 30, seed, 0.6f) * 0.03f, (u - 0.5f) * 5.4f * side);
                        }, (u, v) => new Vector2(u * 5.4f / 1.3f, v * 0.4f));
                    }
                // Bench of planks.
                foreach (var x in new[] { -1.30f, -1.12f, -0.94f }) With("wood").Box(new Vector3(x, 0.43f, 0), new Vector3(0.165f, 0.04f, 3), 0.008f);
                foreach (var z in new[] { -1.25f, 0f, 1.25f })
                    foreach (var x in new[] { -1.30f, -0.94f }) With("wood").Box(new Vector3(x, 0.2f, z), new Vector3(0.07f, 0.42f, 0.07f), 0.006f);
                // A clay water pot.
                With("luggage").Tube(Enumerable.Range(0, 9).Select(i => new Vector3(-1.2f, 0.05f * i, 2.0f)).ToArray(), v => 0.10f + 0.13f * Mathf.Sin(Mathf.Clamp01(v * 1.12f) * Mathf.PI), 18);
            });
            Finish("Shelter");
            foreach (var x in new[] { -10f, -6.5f })
                foreach (var z in new[] { -4f, -2f, 0f }) Solid("Shelter post", new Vector3(x, 1.2f, z), new Vector3(0.16f, 2.4f, 0.16f));
            foreach (var side in new[] { -1, 1 })
                Solid("Shelter roof", new Vector3(-8.25f + side * 1.17f, 2.60f, -2), new Vector3(2.62f, 0.12f, 5.4f)).transform.rotation = Quaternion.Euler(0, 0, side * -25);
            Solid("Bench", new Vector3(-9.37f, 0.23f, -2), new Vector3(0.55f, 0.46f, 3));
        }

        public void Hut()
        {
            Place(new Vector3(10.3f, 0, 5.4f), Quaternion.identity, () =>
            {
                var planks = With("planks");
                planks.Box(new Vector3(1.6f, 1.2f, 0), new Vector3(0.06f, 2.4f, 4));
                planks.Box(new Vector3(0.1f, 1.2f, 2), new Vector3(3, 2.4f, 0.06f));
                planks.Box(new Vector3(0.1f, 0.5f, -2), new Vector3(3, 1.0f, 0.06f));
                planks.Box(new Vector3(-1.4f, 0.5f, 0.9f), new Vector3(0.06f, 1.0f, 2.2f));
                planks.Box(new Vector3(0.1f, 0.03f, 0), new Vector3(3, 0.06f, 4));
                foreach (var x in new[] { -1.4f, 1.6f })
                    foreach (var z in new[] { -2f, 2f }) With("wood").Box(new Vector3(x, 1.25f, z), new Vector3(0.12f, 2.6f, 0.12f), 0.01f);
                With("wood").Box(new Vector3(-1.4f, 1.02f, 0.9f), new Vector3(0.22f, 0.04f, 2.3f), 0.01f);
                With("wood").Box(new Vector3(0.1f, 1.02f, -2), new Vector3(3.1f, 0.04f, 0.22f), 0.01f);
                foreach (var z in new[] { -2f, 2f }) With("wood").Bar(new Vector3(-1.9f, 2.42f, z), new Vector3(2.0f, 2.72f, z), 0.05f);
                // Corrugated roof.
                With("tin").Sheet(496, 1, (u, v) => new Vector3(Mathf.Lerp(-2.2f, 2.2f, v), 2.45f + v * 0.34f + 0.022f * Mathf.Sin(u * 62 * 2 * Mathf.PI), (0.5f - u) * 5.2f), (u, v) => new Vector2(u * 2.4f, v * 2));
                // Table, stool, ledger, lamp and water can.
                With("wood").Box(new Vector3(0.7f, 0.76f, 0.6f), new Vector3(0.7f, 0.04f, 1.2f), 0.01f);
                foreach (var x in new[] { 0.4f, 1.0f })
                    foreach (var z in new[] { 0.08f, 1.12f }) With("wood").Box(new Vector3(x, 0.38f, z), new Vector3(0.05f, 0.74f, 0.05f));
                With("wood").Box(new Vector3(0, 0.44f, 0.6f), new Vector3(0.34f, 0.04f, 0.34f), 0.01f);
                foreach (var x in new[] { -0.13f, 0.13f })
                    foreach (var z in new[] { 0.47f, 0.73f }) With("wood").Box(new Vector3(x, 0.21f, z), new Vector3(0.04f, 0.42f, 0.04f));
                With("bundle").Box(new Vector3(0.62f, 0.80f, 0.45f), new Vector3(0.24f, 0.035f, 0.34f), 0.006f);
                With("metal").Tube(new[] { new Vector3(0.85f, 0.78f, 0.95f), new Vector3(0.85f, 0.84f, 0.95f), new Vector3(0.85f, 1.04f, 0.95f) }, v => v < 0.3f ? 0.07f : 0.045f, 14);
                With("metal").Tube(new[] { new Vector3(-1.05f, 0.06f, -1.5f), new Vector3(-1.05f, 0.42f, -1.5f), new Vector3(-1.05f, 0.52f, -1.5f) }, v => v > 0.75f ? 0.06f : 0.16f, 18);
            });
            // Sandbags: soft, sagging and laid like bricks.
            for (var row = 0; row < 3; row++)
                for (var i = 0; i < 5; i++)
                    Place(new Vector3(7.1f + Any(-0.03f, 0.03f), 0.11f + row * 0.19f, 4.6f + i * 0.62f + row % 2 * 0.31f), Quaternion.Euler(Any(-3, 3), 90 + Any(-6, 6), Any(-3, 3)),
                        () => With("sack").Box(Vector3.zero, new Vector3(0.62f, 0.215f, 0.36f), 0.10f));
            Finish("Guard hut");
            Solid("Hut wall", new Vector3(11.9f, 1.2f, 5.4f), new Vector3(0.1f, 2.4f, 4));
            Solid("Hut wall", new Vector3(10.4f, 1.2f, 7.4f), new Vector3(3, 2.4f, 0.1f));
            Solid("Hut wall", new Vector3(10.4f, 0.5f, 3.4f), new Vector3(3, 1f, 0.1f));
            Solid("Hut wall", new Vector3(8.9f, 0.5f, 6.3f), new Vector3(0.1f, 1f, 2.2f));
            Solid("Table", new Vector3(11.0f, 0.4f, 6.0f), new Vector3(0.7f, 0.8f, 1.2f));
            Solid("Sandbags", new Vector3(7.1f, 0.3f, 6.0f), new Vector3(0.45f, 0.62f, 3.3f));
            // The camera stays under the roof with the player.
            Solid("Hut roof", new Vector3(10.3f, 2.63f, 5.4f), new Vector3(4.4f, 0.1f, 5.2f)).transform.rotation = Quaternion.Euler(0, 0, 4.4f);
        }

        public Transform Barrier(Vector3 post)
        {
            Place(post, Quaternion.identity, () =>
            {
                foreach (var z in new[] { -0.16f, 0.16f }) With("wood").Box(new Vector3(0, 0.5f, z), new Vector3(0.16f, 1.3f, 0.10f), 0.01f);
                With("metal").Bar(new Vector3(0, 1.05f, -0.24f), new Vector3(0, 1.05f, 0.24f), 0.02f);
                With("stone").Box(new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.2f, 0.7f), 0.03f);
                // The forked rest on the far side.
                With("wood").Box(new Vector3(-7.75f, 0.45f, 0), new Vector3(0.12f, 1.0f, 0.12f), 0.01f);
                foreach (var z in new[] { -0.09f, 0.09f }) With("wood").Box(new Vector3(-7.75f, 1.02f, z), new Vector3(0.10f, 0.22f, 0.04f), 0.005f);
            });
            Finish("Barrier post");
            Solid("Barrier post", post + new Vector3(0, 0.6f, 0), new Vector3(0.3f, 1.2f, 0.5f));

            for (var i = 0; i < 9; i++)
            {
                var step = i;
                With(i % 2 == 0 ? "red" : "white").Tube(new[] { new Vector3(-0.35f - i * 0.86f, 0, 0), new Vector3(-0.35f - (i + 1) * 0.86f, 0, 0) }, v => 0.058f - (step + v) * 0.0025f, 14);
            }
            With("white").Bar(new Vector3(-0.35f, 0, 0), new Vector3(0.75f, 0, 0), 0.06f, 14);
            With("stone").Box(new Vector3(0.85f, -0.12f, 0), new Vector3(0.34f, 0.40f, 0.24f), 0.03f);
            var arm = Finish("Barrier arm", false);
            arm.position = post + new Vector3(0, 1.05f, 0);
            var block = arm.gameObject.AddComponent<BoxCollider>();
            block.center = new Vector3(-3.9f, 0, 0);
            block.size = new Vector3(7.8f, 0.14f, 0.14f);
            var end = new GameObject("End").transform;
            end.SetParent(arm, false);
            end.localPosition = new Vector3(-8.09f, 0, 0);
            return arm;
        }

        /// <summary>An ordinary public bus of the period. It carries no real operator's name or badge.</summary>
        public Transform Bus(Vector3 at)
        {
            const float half = 1.15f, front = 4.1f;
            Shapes red = With("bus red"), cream = With("bus cream"), dark = With("dark"), metal = With("metal");
            foreach (var side in new[] { -1f, 1f })
            {
                // Lower panels leave room for the wheels.
                foreach (var (from, to) in new[] { (-4.1f, -3.05f), (-1.95f, 2.0f), (3.1f, 4.1f) })
                    red.Box(new Vector3(side * half, 0.86f, (from + to) / 2), new Vector3(0.08f, 0.80f, to - from), 0.03f);
                red.Box(new Vector3(side * half, 1.33f, 0), new Vector3(0.08f, 0.30f, 8.2f), 0.03f);
                cream.Box(new Vector3(side * (half + 0.02f), 1.50f, 0), new Vector3(0.07f, 0.09f, 8.2f), 0.02f);
                metal.Box(new Vector3(side * (half + 0.045f), 1.17f, 0), new Vector3(0.03f, 0.03f, 8.0f), 0.01f);
                for (var i = 0; i <= 7; i++) red.Box(new Vector3(side * half, 1.90f, -4.0f + i * 1.143f), new Vector3(0.07f, 0.76f, 0.10f), 0.015f);
                cream.Box(new Vector3(side * half, 2.34f, 0), new Vector3(0.09f, 0.22f, 8.2f), 0.03f);
                With("glass").Box(new Vector3(side * (half - 0.01f), 2.07f, 0), new Vector3(0.012f, 0.34f, 7.9f));
                // Safety bars across the open lower half of each window.
                foreach (var y in new[] { 1.66f, 1.78f }) metal.Bar(new Vector3(side * half, y, -4.0f), new Vector3(side * half, y, 4.0f), 0.011f, 7);
                foreach (var z in new[] { -2.5f, 2.55f })
                {
                    Vector3 Arch(float a) => new Vector3(side * (half + 0.03f), 0.50f + Mathf.Sin(a) * 0.57f, z + Mathf.Cos(a) * 0.57f);
                    for (var i = 0; i < 12; i++) red.Bar(Arch(Mathf.PI * i / 12), Arch(Mathf.PI * (i + 1) / 12), 0.035f, 8);
                    Wheel(new Vector3(side * 1.0f, 0.48f, z), side);
                }
                With("lamp").Tube(new[] { new Vector3(side * 0.82f, 0.95f, front + 0.02f), new Vector3(side * 0.82f, 0.95f, front + 0.10f) }, v => 0.115f - v * 0.02f, 20);
                metal.Tube(new[] { new Vector3(side * 0.82f, 0.95f, front), new Vector3(side * 0.82f, 0.95f, front + 0.08f) }, _ => 0.135f, 20);
                With("red").Box(new Vector3(side * 0.95f, 0.95f, -front - 0.07f), new Vector3(0.12f, 0.16f, 0.04f), 0.012f);
                metal.Bar(new Vector3(side * 1.12f, 2.1f, front), new Vector3(side * 1.42f, 2.0f, front + 0.18f), 0.012f, 7);
                dark.Box(new Vector3(side * 1.43f, 1.90f, front + 0.18f), new Vector3(0.15f, 0.26f, 0.03f), 0.012f);
            }
            foreach (var end in new[] { -1f, 1f })
            {
                red.Box(new Vector3(0, 1.0f, end * front), new Vector3(2.34f, 1.06f, 0.12f), 0.05f);
                cream.Box(new Vector3(0, 1.50f, end * (front + 0.01f)), new Vector3(2.36f, 0.09f, 0.12f), 0.02f);
                foreach (var x in new[] { -1.12f, 0f, 1.12f }) red.Box(new Vector3(x, 1.90f, end * front), new Vector3(x == 0 ? 0.06f : 0.12f, 0.80f, 0.10f), 0.02f);
                red.Box(new Vector3(0, 2.36f, end * front), new Vector3(2.34f, 0.24f, 0.14f), 0.05f);
                With("glass").Box(new Vector3(0, 1.90f, end * front), new Vector3(2.2f, 0.72f, 0.012f));
                dark.Box(new Vector3(0, 0.50f, end * (front + 0.12f)), new Vector3(2.3f, 0.17f, 0.10f), 0.03f);
                cream.Sheet(16, 1, (u, v) => new Vector3((0.5f - u) * 2.42f * end, 2.42f + Curve(u) * v, end * 4.2f), (u, v) => new Vector2(u, v));
            }
            // Radiator grille, blank destination board and blank number plate.
            dark.Box(new Vector3(0, 0.92f, front + 0.05f), new Vector3(1.05f, 0.46f, 0.05f), 0.02f);
            for (var i = 0; i < 7; i++) metal.Box(new Vector3(0, 0.74f + i * 0.06f, front + 0.08f), new Vector3(1.0f, 0.018f, 0.02f), 0.005f);
            With("white").Box(new Vector3(0, 2.37f, front + 0.07f), new Vector3(1.2f, 0.15f, 0.03f), 0.01f);
            With("white").Box(new Vector3(0, 0.62f, front + 0.17f), new Vector3(0.44f, 0.10f, 0.012f));
            foreach (var x in new[] { -0.6f, 0.3f }) dark.Bar(new Vector3(x, 1.56f, front + 0.07f), new Vector3(x + 0.35f, 1.86f, front + 0.06f), 0.008f, 6);
            dark.Box(new Vector3(0, 0.55f, 0), new Vector3(2.2f, 0.10f, 8.0f));
            // Roof and ceiling, seats, and luggage on the rack.
            cream.Sheet(16, 1, (u, v) => new Vector3((u - 0.5f) * 2.42f, 2.42f + Curve(u), (v - 0.5f) * 8.4f), (u, v) => new Vector2(u, v));
            dark.Sheet(1, 1, (u, v) => new Vector3((0.5f - u) * 2.36f, 2.43f, (v - 0.5f) * 8.3f), (u, v) => new Vector2(u, v));
            for (var row = 0; row < 8; row++)
                foreach (var x in new[] { -0.68f, 0.68f })
                {
                    With("seat").Box(new Vector3(x, 1.02f, -3.3f + row * 0.86f), new Vector3(0.80f, 0.10f, 0.42f), 0.03f);
                    With("seat").Box(new Vector3(x, 1.36f, -3.53f + row * 0.86f), new Vector3(0.80f, 0.62f, 0.07f), 0.03f);
                }
            foreach (var x in new[] { -0.85f, 0.85f })
            {
                metal.Bar(new Vector3(x, 2.80f, -3.2f), new Vector3(x, 2.80f, 1.2f), 0.018f, 8);
                for (var i = 0; i < 5; i++) metal.Bar(new Vector3(x, 2.5f, -3.2f + i * 1.1f), new Vector3(x, 2.80f, -3.2f + i * 1.1f), 0.014f, 8);
            }
            for (var i = 0; i < 11; i++)
            {
                var size = new Vector3(Any(0.45f, 0.75f), Any(0.22f, 0.42f), Any(0.35f, 0.55f));
                With(i % 3 == 0 ? "luggage" : i % 3 == 1 ? "sack" : "bundle").Box(new Vector3((i % 2 - 0.5f) * 0.8f, 2.62f + size.y / 2, -2.9f + i * 0.37f), size, i % 3 == 0 ? 0.03f : 0.10f);
            }
            var bus = Finish("Bus", false);
            Solid("Body", new Vector3(0, 1.4f, 0), new Vector3(2.45f, 2.8f, 8.4f), bus);
            bus.position = at;
            return bus;
        }

        private void Wheel(Vector3 at, float side)
        {
            var tread = Enumerable.Range(0, 7).Select(i => at + Vector3.right * ((i / 6f - 0.5f) * 0.27f)).ToArray();
            With("tyre").Tube(tread, v => 0.48f - 0.05f * Mathf.Pow(Mathf.Abs(v * 2 - 1), 4), 32);
            var outside = at + Vector3.right * (side * 0.136f);
            With("bus cream").Tube(new[] { outside, outside + Vector3.right * (side * 0.012f) }, _ => 0.27f, 28);
            With("metal").Tube(new[] { outside, outside + Vector3.right * (side * 0.07f) }, v => 0.10f - v * 0.03f, 16);
            for (var i = 0; i < 6; i++)
            {
                var a = i * Mathf.PI / 3;
                var bolt = outside + new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * 0.17f;
                With("dark").Bar(bolt, bolt + Vector3.right * (side * 0.03f), 0.018f, 6);
            }
        }

        public void Palms(IEnumerable<Vector3> places, string name = "Palmyra palms")
        {
            foreach (var place in places)
            {
                var tall = Any(7.0f, 10.5f);
                var lean = new Vector3(Any(-0.5f, 0.5f), 0, Any(-0.5f, 0.5f));
                Vector3 Stem(float v) => new Vector3(0, tall * v - 0.6f * (1 - v), 0) + lean * (v * v);
                Place(place, Quaternion.Euler(0, Any(0, 360), 0), () =>
                {
                    With("trunk").Tube(Enumerable.Range(0, 60).Select(i => Stem(i / 59f)).ToArray(),
                        v => Mathf.Lerp(0.24f, 0.15f, Mathf.Sqrt(v)) + 0.12f * Mathf.Exp(-v * 16) + Mathf.RoundToInt(v * 59) % 2 * 0.012f, 14);
                    var crown = Stem(1);
                    for (var i = 0; i < 40; i++)
                    {
                        var dead = i >= 32;
                        // Young leaves stand up in the middle. Old ones hang and dry.
                        var tilt = dead ? Any(-85, -60) : Mathf.Lerp(80, -38, Mathf.Sqrt(i / 31f)) + Any(-8, 8);
                        Fan(crown, Quaternion.Euler(-tilt, i * 137.5f + Any(-10, 10), 0), Any(0.85f, 1.2f), Any(0.75f, 1.0f) * (dead ? 0.7f : 1), dead ? "dry leaf" : "leaf");
                    }
                    for (var i = 0; i < 9; i++)
                    {
                        var a = i * 0.7f;
                        With("dark").Box(crown + new Vector3(Mathf.Cos(a) * 0.28f, -0.22f - 0.07f * (i % 3), Mathf.Sin(a) * 0.28f), Vector3.one * 0.17f, 0.075f, 3);
                    }
                });
                Solid("Palm trunk", place + Vector3.up * 2, new Vector3(0.5f, 4, 0.5f));
            }
            Finish(name);
        }

        /// <summary>One stiff, folded, fan-shaped palmyra leaf on its stalk.</summary>
        private void Fan(Vector3 at, Quaternion turn, float stalk, float size, string paint)
        {
            With(paint).Tube(new[] { at, at + turn * new Vector3(0, 0.03f, stalk) }, v => 0.028f - v * 0.012f, 5, false);
            const int fingers = 22;
            With(paint).Sheet(fingers * 2, 3, (u, v) =>
            {
                var a = Mathf.Lerp(-135, 135, u) * Mathf.Deg2Rad;
                var tip = Mathf.RoundToInt(u * fingers * 2) % 2 == 1;
                // Fingers are joined for the first two thirds, and then split into points.
                var r = size * v * (v > 0.7f && !tip ? 0.70f : 1f);
                var fold = (tip ? 1 : -1) * 0.022f * Mathf.Min(1, v * 2);
                var droop = v * v * 0.16f * size * (0.4f + Mathf.Abs(Mathf.Sin(a)));
                return at + turn * new Vector3(Mathf.Sin(a) * r, 0.03f + fold - droop + 0.10f * Mathf.Abs(Mathf.Sin(a)) * v, stalk + Mathf.Cos(a) * r);
            }, (u, v) => new Vector2(u, v));
        }

        public void SmallThings()
        {
            // Bags beside the people who are waiting.
            void Suitcase(Vector3 at, float yaw, string paint) => Place(at, Quaternion.Euler(0, yaw, 0), () =>
            {
                With(paint).Box(new Vector3(0, 0.24f, 0), new Vector3(0.62f, 0.44f, 0.19f), 0.035f);
                With("dark").Bar(new Vector3(-0.08f, 0.50f, 0), new Vector3(0.08f, 0.50f, 0), 0.012f, 7);
                foreach (var x in new[] { -0.08f, 0.08f }) With("dark").Bar(new Vector3(x, 0.45f, 0), new Vector3(x, 0.50f, 0), 0.010f, 7);
                foreach (var x in new[] { -0.2f, 0.2f }) With("metal").Box(new Vector3(x, 0.40f, 0.097f), new Vector3(0.05f, 0.04f, 0.01f));
            });
            Suitcase(new Vector3(3.25f, 0.02f, -2.6f), 80, "luggage");
            Suitcase(new Vector3(2.35f, 0.04f, -5.7f), 100, "seat");
            foreach (var (x, z, s) in new[] { (3.45f, -4.5f, 0.42f), (3.35f, -7.7f, 0.5f), (2.4f, -9.4f, 0.38f) })
                Place(new Vector3(x, s * 0.36f, z), Quaternion.Euler(0, x * 90, 4), () =>
                {
                    With("bundle").Box(Vector3.zero, new Vector3(s, s * 0.78f, s * 0.9f), s * 0.30f);
                    With("bundle").Box(new Vector3(0, s * 0.44f, 0), new Vector3(s * 0.34f, s * 0.2f, s * 0.14f), s * 0.06f);
                });
            // Oil drums painted as markers.
            foreach (var at in new[] { new Vector3(4.55f, 0, 7.6f), new Vector3(-4.3f, 0, 7.4f), new Vector3(4.6f, 0, -13), new Vector3(-4.5f, 0, -13.5f) })
            {
                With("white").Tube(new[] { at, at + Vector3.up * 0.3f }, _ => 0.29f, 24);
                With("red").Tube(new[] { at + Vector3.up * 0.3f, at + Vector3.up * 0.6f }, _ => 0.29f, 24);
                With("white").Tube(new[] { at + Vector3.up * 0.6f, at + Vector3.up * 0.88f }, _ => 0.29f, 24);
                foreach (var y in new[] { 0.01f, 0.3f, 0.6f, 0.87f }) With("tin").Tube(new[] { at + Vector3.up * y, at + Vector3.up * (y + 0.02f) }, _ => 0.302f, 24);
                Solid("Oil drum", at + Vector3.up * 0.45f, new Vector3(0.55f, 0.9f, 0.55f));
            }
            // Telephone line along the road.
            var tops = new List<Vector3>();
            for (var z = -72; z <= 72; z += 24)
            {
                var foot = new Vector3(9.3f, 0, z - 4);
                With("trunk").Tube(new[] { foot - Vector3.up * 0.3f, foot + Vector3.up * 6.6f }, v => 0.11f - v * 0.03f, 10);
                With("wood").Box(foot + Vector3.up * 6.1f, new Vector3(1.3f, 0.09f, 0.09f), 0.01f);
                foreach (var x in new[] { -0.55f, 0.55f }) With("white").Bar(foot + new Vector3(x, 6.14f, 0), foot + new Vector3(x, 6.27f, 0), 0.03f, 8);
                tops.Add(foot + Vector3.up * 6.24f);
                Solid("Telephone pole", foot + Vector3.up * 2, new Vector3(0.25f, 4, 0.25f));
            }
            for (var i = 0; i + 1 < tops.Count; i++)
                foreach (var x in new[] { -0.55f, 0.55f })
                {
                    Vector3 a = tops[i] + Vector3.right * x, b = tops[i + 1] + Vector3.right * x;
                    With("dark").Tube(Enumerable.Range(0, 17).Select(k => Vector3.Lerp(a, b, k / 16f) + Vector3.down * (0.75f * (1 - Mathf.Pow(k / 8f - 1, 2)))).ToArray(), _ => 0.008f, 5, false);
                }
            Finish("Small things");
        }
    }
}
