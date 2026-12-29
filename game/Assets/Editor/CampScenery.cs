using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>The army camp of Mission 1 and the village across the road. The camp is invented.</summary>
    public sealed partial class Scenery
    {
        public const float Fence = 21, FenceSouth = -16, FenceNorth = 19;

        public void PaintCamp()
        {
            Paint("army green", null, new Color(0.13f, 0.17f, 0.09f), 0.35f);
            Paint("mattress", "cloth", new Color(0.95f, 0.92f, 0.82f), 0.04f);
            Paint("blanket", "cloth", new Color(0.62f, 0.66f, 0.42f), 0.04f);
            Paint("wall", "concrete", new Color(1.15f, 1.06f, 0.90f), 0.05f, 0.8f);
            // Barracks of the time, in a photograph from 1982: whitewash, with a dark band along the foot of the wall.
            Paint("whitewash", "concrete", new Color(1.42f, 1.38f, 1.28f), 0.05f, 0.6f);
            Paint("wall band", "concrete", new Color(0.42f, 0.13f, 0.10f), 0.12f, 0.6f);
            Paint("floor", "concrete", new Color(0.62f, 0.58f, 0.52f), 0.2f);
            // The soil of the peninsula is red.
            Paint("camp earth", "earth", new Color(0.74f, 0.56f, 0.48f), 0.05f, 1.2f);
            Paint("lane", "earth", new Color(1.05f, 1.05f, 1.02f), 0.04f, 0.7f);
            Paint("book", null, new Color(0.20f, 0.05f, 0.04f), 0.35f);
            Paint("page", null, new Color(0.80f, 0.75f, 0.62f), 0.1f);
            Glow("bulb", new Color(1f, 0.72f, 0.38f), 9);
            Glow("doorway", new Color(1f, 0.42f, 0.12f), 1.15f);
            Glow("dial", new Color(1f, 0.42f, 0.10f), 1.2f);
            Glow("tail light", new Color(1f, 0.05f, 0.02f), 3);
        }

        /// <summary>
        /// A surface that shines by itself. It uses the unlit shader, because Unity can turn the glow of the
        /// normal shader off again when it saves the material.
        /// </summary>
        private void Glow(string name, Color colour, float strength)
        {
            var m = PeopleBuilder.Keep($"scene glow {name}.mat", () => new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            m.SetColor("_BaseColor", colour * strength);
            UnityEditor.EditorUtility.SetDirty(m);
            _paint[name] = m;
        }

        /// <summary>Returns the line of trees around the camp, which must be away when the camp is seen from the air.</summary>
        public GameObject CampGround()
        {
            const float size = 150;
            float Height(float x, float z)
            {
                var outside = Mathf.Clamp01((Mathf.Max(Mathf.Abs(x) - Fence, Mathf.Max(FenceSouth - z, z - FenceNorth)) - 1) / 8);
                return Rough(x, z, 0.5f) * Mathf.Lerp(0.05f, 0.32f, outside) - 0.02f;
            }
            Vector3 Land(float u, float v)
            {
                float x = (u - 0.5f) * size, z = (v - 0.5f) * size - 14;
                return new Vector3(x, Height(x, z), z);
            }
            With("camp earth").Sheet(300, 300, Land, (u, v) => new Vector2(u * size / 3.5f, v * size / 3.5f));
            // A lane of packed gravel past the gate, and a short one through it.
            With("lane").Sheet(200, 12, (u, v) => new Vector3((u - 0.5f) * size, 0.05f + 0.05f * Mathf.Sin(v * Mathf.PI),
                -25.5f + (v - 0.5f) * (4.2f + Rough(u * 90, v > 0.5f ? 3 : 8, 1f) * 1.1f)), (u, v) => new Vector2(u * size / 4, v));
            With("lane").Sheet(12, 40, (u, v) => new Vector3((u - 0.5f) * (3.6f + Rough(v * 20, u > 0.5f ? 5 : 1, 1f) * 1.2f),
                0.03f + 0.03f * Mathf.Sin(u * Mathf.PI), -24 + v * 13), (u, v) => new Vector2(u, v * 13 / 4));

            var grass = With("grass");
            for (var i = 0; i < 2600; i++)
            {
                float x = Any(-48, 48), z = Any(-62, 34);
                var inside = Mathf.Abs(x) < Fence - 1.2f && z > FenceSouth + 1.2f && z < FenceNorth - 1.2f;
                if (inside || Mathf.Abs(z + 25.5f) < 2.8f || Mathf.Abs(x) < 2.4f && z < FenceSouth + 2 && z > -26 || Rough(x, z, 0.2f) < 0) continue;
                var root = new Vector3(x, Height(x, z) - 0.02f, z);
                var tall = Any(0.15f, 0.55f);
                for (var b = 0; b < 8; b++)
                {
                    var a = Any(0, 6.28f);
                    var lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Any(0.05f, 0.5f) * tall;
                    var wide = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.010f;
                    var from = root + new Vector3(Any(-0.1f, 0.1f), 0, Any(-0.1f, 0.1f));
                    var height = tall * Any(0.6f, 1.1f);
                    grass.Sheet(1, 3, (u, v) => from + lean * (v * v) + Vector3.up * (height * v) + wide * ((u - 0.5f) * 2 * (1 - v * 0.95f)), (u, v) => new Vector2(u, v));
                }
            }
            for (var i = 0; i < 160; i++)
            {
                float x = Any(-30, 30), z = Any(-40, 26), s = Mathf.Pow(Any(0.25f, 1), 3) * 0.24f;
                if (CampBuilding(x, z)) continue;
                Place(new Vector3(x, Height(x, z), z), Quaternion.Euler(Any(0, 360), Any(0, 360), Any(0, 360)),
                    () => With("stone").Box(Vector3.zero, new Vector3(s, s * 0.8f, s), s * 0.26f, 3));
            }
            Finish("Camp ground");
            Solid("Ground to stand on", new Vector3(0, -0.5f, 0), new Vector3(90, 1, 90));
            // A dark line of trees all around. The land is flat.
            With("shore").Sheet(1600, 1, (u, v) =>
            {
                var a = -u * 2 * Mathf.PI;
                return new Vector3(Mathf.Cos(a) * 70, -0.5f + v * (4.4f + Rough(u * 300, 2, 0.3f) * 1.2f + Rough(u * 1600, 7, 0.45f) * 0.9f), Mathf.Sin(a) * 70 - 14);
            }, (u, v) => Vector2.zero);
            return Finish("Trees around the camp").gameObject;
        }

        private static bool CampBuilding(float x, float z) =>
            x > -14 && x < -4 && z > -6 && z < 12.5f || x > 6 && x < 12 && z > -5 && z < 12 || Mathf.Abs(x) < 3 && z < -8;

        /// <summary>A corrugated roof with two slopes along z.</summary>
        private void TinRoof(Vector3 centre, float half, float length, float eave, float ridge)
        {
            foreach (var side in new[] { -1, 1 })
                With("tin").Sheet(Mathf.RoundToInt(length * 60), 1, (u, v) => centre + new Vector3(side * half * (1 - v), Mathf.Lerp(eave, ridge, v) + 0.02f * Mathf.Sin(u * length * 11 * 2 * Mathf.PI),
                    (u - 0.5f) * length * side), (u, v) => new Vector2(u * length / 2, v * half / 2));
            foreach (var side in new[] { -1, 1 })
            {
                var slope = Mathf.Atan2(ridge - eave, half) * Mathf.Rad2Deg;
                Solid("Roof", centre + new Vector3(side * half / 2, (eave + ridge) / 2, 0), new Vector3(new Vector2(half, ridge - eave).magnitude, 0.1f, length)).transform.rotation = Quaternion.Euler(0, 0, -side * slope);
            }
        }

        private void Desk(Vector3 at, Vector3 top)
        {
            With("wood").Box(at + Vector3.up * (top.y - 0.02f), new Vector3(top.x, 0.04f, top.z), 0.008f);
            foreach (var x in new[] { -1, 1 })
                foreach (var z in new[] { -1, 1 })
                    With("wood").Box(at + new Vector3(x * (top.x / 2 - 0.06f), top.y / 2 - 0.02f, z * (top.z / 2 - 0.06f)), new Vector3(0.06f, top.y - 0.04f, 0.06f), 0.005f);
            Solid("Table", at + Vector3.up * top.y / 2, top);
        }

        /// <summary>An open book with ruled lines. The writing cannot be read, and no name is shown.</summary>
        private void Book(Vector3 at, float yaw, bool written) => Place(at, Quaternion.Euler(0, yaw, 0), () =>
        {
            With("book").Box(new Vector3(0, 0.008f, 0), new Vector3(0.50f, 0.012f, 0.35f), 0.004f);
            foreach (var side in new[] { -1, 1 })
            {
                With("page").Sheet(10, 1, (u, v) => new Vector3(side > 0 ? u * 0.235f : (u - 1) * 0.235f, 0.018f + 0.016f * Mathf.Sin((side > 0 ? u : 1 - u) * Mathf.PI * 0.9f + 0.3f), (v - 0.5f) * 0.32f), (u, v) => new Vector2(u, v));
                if (!written) continue;
                for (var row = 0; row < 7; row++)
                    With("dark").Bar(new Vector3(side * 0.05f, 0.036f, 0.12f - row * 0.036f), new Vector3(side * Any(0.12f, 0.19f), 0.034f, 0.12f - row * 0.036f), 0.0012f, 4);
            }
        });

        private void Lantern(Vector3 at)
        {
            With("army green").Tube(new[] { at, at + Vector3.up * 0.07f }, v => 0.085f - v * 0.02f, 24);
            With("bulb").Tube(Rise(at, 0.09f, 0.17f), v => 0.002f + 0.013f * Mathf.Sin(Mathf.Pow(v, 0.6f) * Mathf.PI), 12);
            With("glass").Tube(Rise(at, 0.07f, 0.24f), v => 0.045f + 0.03f * Mathf.Sin(v * Mathf.PI), 16, false);
            With("army green").Tube(new[] { at + Vector3.up * 0.24f, at + Vector3.up * 0.32f }, v => 0.05f - v * 0.02f, 20);
            foreach (var x in new[] { -0.085f, 0.085f }) With("army green").Bar(at + new Vector3(x, 0.05f, 0), at + new Vector3(x * 0.7f, 0.29f, 0), 0.005f, 6);
        }

        private static Vector3[] Rise(Vector3 at, float from, float to) => Enumerable.Range(0, 11).Select(i => at + Vector3.up * Mathf.Lerp(from, to, i / 10f)).ToArray();

        private void HangingBulb(Vector3 at, float cord)
        {
            With("dark").Bar(at, at + Vector3.up * cord, 0.006f, 5);
            With("dark").Bar(at, at + Vector3.up * 0.06f, 0.018f, 10);
            With("bulb").Tube(Rise(at, -0.10f, 0), v => 0.004f + 0.030f * Mathf.Sin(Mathf.Sqrt(v) * Mathf.PI * 0.88f), 16);
            With("tin").Tube(new[] { at + Vector3.up * 0.01f, at + Vector3.up * 0.07f }, v => 0.16f - v * 0.12f, 20, false);
        }

        /// <summary>The long hall. Fourteen beds: thirteen with a box, and Nimal's own by the door.</summary>
        public void Barracks()
        {
            const float west = -13, east = -5, south = -5, north = 11.5f, middle = -9;
            var floor = With("floor");
            floor.Box(new Vector3(middle, -0.02f, (south + north) / 2), new Vector3(8.4f, 0.10f, north - south + 0.4f), 0.02f);
            foreach (var x in new[] { west, east })
            {
                With("whitewash").Box(new Vector3(x, 0.55f, (south + north) / 2), new Vector3(0.16f, 1.1f, north - south));
                With("wall band").Box(new Vector3(x, 0.22f, (south + north) / 2), new Vector3(0.175f, 0.44f, north - south + 0.01f));
                With("wood").Box(new Vector3(x, 1.12f, (south + north) / 2), new Vector3(0.22f, 0.05f, north - south + 0.1f), 0.01f);
                for (var z = south; z <= north + 0.01f; z += 2.75f) With("wood").Box(new Vector3(x, 1.35f, z), new Vector3(0.14f, 2.7f, 0.14f), 0.01f);
                Solid("Barracks wall", new Vector3(x, 0.6f, (south + north) / 2), new Vector3(0.2f, 1.2f, north - south));
                With("wood").Box(new Vector3(x, 2.68f, (south + north) / 2), new Vector3(0.12f, 0.12f, north - south + 0.4f), 0.01f);
            }
            With("whitewash").Box(new Vector3(middle, 1.35f, north), new Vector3(8, 2.7f, 0.16f));
            With("wall band").Box(new Vector3(middle, 0.22f, north), new Vector3(8.01f, 0.44f, 0.175f));
            Solid("Barracks wall", new Vector3(middle, 1.35f, north), new Vector3(8, 2.7f, 0.2f));
            foreach (var x in new[] { -11.6f, -6.4f })
            {
                With("whitewash").Box(new Vector3(x, 1.35f, south), new Vector3(2.8f, 2.7f, 0.16f));
                With("wall band").Box(new Vector3(x, 0.22f, south), new Vector3(2.81f, 0.44f, 0.175f));
                Solid("Barracks wall", new Vector3(x, 1.35f, south), new Vector3(2.8f, 2.7f, 0.2f));
            }
            for (var z = south; z <= north + 0.01f; z += 2.75f)
            {
                With("wood").Box(new Vector3(middle, 2.72f, z), new Vector3(8, 0.10f, 0.10f), 0.01f);
                foreach (var side in new[] { -1, 1 }) With("wood").Bar(new Vector3(middle, 4.0f, z), new Vector3(middle + side * 4.4f, 2.62f, z), 0.05f, 8);
                With("wood").Box(new Vector3(middle, 3.36f, z), new Vector3(0.09f, 1.3f, 0.09f), 0.01f);
            }
            TinRoof(new Vector3(middle, 0, (south + north) / 2), 4.8f, north - south + 1.2f, 2.56f, 4.1f);
            foreach (var x in new[] { -11.9f, -6.1f })
                for (var i = 0; i < 7; i++) Bed(new Vector3(x, 0, -3.6f + i * 2), x < middle ? 1 : -1);
            Desk(new Vector3(-10.4f, 0, 10.7f), new Vector3(4.4f, 0.74f, 0.74f));
            Desk(new Vector3(-6.9f, 0, 9.95f), new Vector3(1.1f, 0.80f, 0.62f));
            Book(new Vector3(-6.95f, 0.80f, 9.88f), 0, true);
            Lantern(new Vector3(-6.52f, 0.80f, 10.05f));
            foreach (var z in new[] { -2f, 3.2f, 8.4f }) HangingBulb(new Vector3(middle, 2.35f, z), 1.6f);
            Finish("Barracks");
        }

        private void Bed(Vector3 at, int foot)
        {
            Place(at, Quaternion.identity, () =>
            {
                foreach (var x in new[] { -0.95f, 0.95f })
                {
                    var high = x * foot < 0 ? 0.92f : 0.62f;
                    foreach (var z in new[] { -0.4f, 0.4f }) With("metal").Bar(new Vector3(x, 0, z), new Vector3(x, high, z), 0.018f, 8);
                    foreach (var y in new[] { 0.42f, high }) With("metal").Bar(new Vector3(x, y, -0.4f), new Vector3(x, y, 0.4f), 0.015f, 8);
                }
                foreach (var z in new[] { -0.4f, 0.4f }) With("metal").Bar(new Vector3(-0.95f, 0.40f, z), new Vector3(0.95f, 0.40f, z), 0.016f, 8);
                With("mattress").Box(new Vector3(0, 0.46f, 0), new Vector3(1.86f, 0.10f, 0.76f), 0.04f);
                With("mattress").Box(new Vector3(-foot * 0.72f, 0.555f, 0), new Vector3(0.30f, 0.10f, 0.50f), 0.045f);
                With("blanket").Box(new Vector3(foot * 0.62f, 0.555f, Any(-0.04f, 0.04f)), new Vector3(0.36f, 0.11f, 0.52f), 0.03f);
            });
            Solid("Bed", at + Vector3.up * 0.3f, new Vector3(1.94f, 0.6f, 0.84f));
        }

        /// <summary>A soldier's box, made once and copied. Some are tin trunks and some are wood.</summary>
        public Transform[] BoxModels()
        {
            var made = new List<Transform>();
            foreach (var (name, paint) in new[] { ("Tin trunk", "army green"), ("Wooden box", "planks") })
            {
                With(paint).Box(new Vector3(0, 0.12f, 0), new Vector3(0.52f, 0.24f, 0.34f), 0.012f);
                With(paint).Box(new Vector3(0, 0.265f, 0), new Vector3(0.54f, 0.05f, 0.36f), 0.012f);
                foreach (var x in new[] { -0.15f, 0.15f }) With("metal").Box(new Vector3(x, 0.23f, -0.18f), new Vector3(0.035f, 0.07f, 0.012f), 0.003f);
                foreach (var side in new[] { -1, 1 })
                {
                    With("metal").Bar(new Vector3(side * 0.275f, 0.16f, -0.06f), new Vector3(side * 0.275f, 0.16f, 0.06f), 0.007f, 6);
                    foreach (var z in new[] { -0.15f, 0.15f }) With("metal").Box(new Vector3(side * 0.245f, 0.12f, z), new Vector3(0.04f, 0.23f, 0.04f), 0.004f);
                }
                made.Add(Finish(name, false));
            }
            return made.ToArray();
        }

        public void RadioHut()
        {
            const float west = 7, east = 11, south = 7.2f, north = 10.8f;
            With("floor").Box(new Vector3(9, -0.01f, 9), new Vector3(4.2f, 0.10f, 3.8f), 0.02f);
            void Wall(Vector3 centre, Vector3 size)
            {
                With("planks").Box(centre, size);
                Solid("Radio hut wall", centre, size + new Vector3(0.04f, 0, 0.04f));
            }
            Wall(new Vector3(east, 1.25f, 9), new Vector3(0.07f, 2.5f, 3.6f));
            Wall(new Vector3(9, 1.25f, north), new Vector3(4, 2.5f, 0.07f));
            Wall(new Vector3(9, 0.55f, south), new Vector3(4, 1.1f, 0.07f));
            Wall(new Vector3(9, 2.3f, south), new Vector3(4, 0.4f, 0.07f));
            Wall(new Vector3(west, 1.25f, 7.6f), new Vector3(0.07f, 2.5f, 0.8f));
            Wall(new Vector3(west, 1.25f, 10.25f), new Vector3(0.07f, 2.5f, 1.1f));
            foreach (var x in new[] { west, east })
                foreach (var z in new[] { south, north }) With("wood").Box(new Vector3(x, 1.3f, z), new Vector3(0.12f, 2.6f, 0.12f), 0.01f);
            TinRoof(new Vector3(9, 0, 9), 2.5f, 4.6f, 2.45f, 3.05f);
            Desk(new Vector3(10.45f, 0, 9), new Vector3(0.75f, 0.76f, 2.0f));
            Place(new Vector3(10.55f, 0.76f, 9.1f), Quaternion.identity, () =>
            {
                // A plain field radio of the time, without a maker's name.
                With("army green").Box(new Vector3(0, 0.17f, 0), new Vector3(0.34f, 0.34f, 0.52f), 0.012f);
                foreach (var z in new[] { -0.17f, 0.0f }) With("dark").Tube(new[] { new Vector3(-0.17f, 0.11f, z), new Vector3(-0.20f, 0.11f, z) }, _ => 0.032f, 16);
                With("dial").Box(new Vector3(-0.172f, 0.25f, -0.09f), new Vector3(0.008f, 0.055f, 0.20f), 0.002f);
                With("dark").Tube(new[] { new Vector3(-0.172f, 0.19f, 0.16f), new Vector3(-0.178f, 0.19f, 0.16f) }, _ => 0.075f, 24);
                for (var i = 0; i < 5; i++) With("metal").Bar(new Vector3(-0.181f, 0.15f + i * 0.02f, 0.10f), new Vector3(-0.181f, 0.15f + i * 0.02f, 0.22f), 0.003f, 5);
                With("dark").Bar(new Vector3(0.10f, 0.34f, 0.2f), new Vector3(0.10f, 2.6f, 0.2f), 0.004f, 5);
                // The handset lies on the table beside its cord.
                With("dark").Bar(new Vector3(-0.27f, 0.025f, 0.30f), new Vector3(-0.22f, 0.025f, 0.50f), 0.017f, 8);
                foreach (var z in new[] { 0.29f, 0.51f }) With("dark").Box(new Vector3(-0.25f, 0.028f, z), new Vector3(0.05f, 0.05f, 0.05f), 0.015f);
            });
            Book(new Vector3(10.32f, 0.76f, 8.62f), 90, true);
            Lantern(new Vector3(10.60f, 0.76f, 8.28f));
            Stool(new Vector3(9.55f, 0, 9));
            Finish("Radio hut");
        }

        private void Stool(Vector3 at)
        {
            With("wood").Box(at + Vector3.up * 0.44f, new Vector3(0.36f, 0.04f, 0.36f), 0.01f);
            foreach (var x in new[] { -0.14f, 0.14f })
                foreach (var z in new[] { -0.14f, 0.14f }) With("wood").Box(at + new Vector3(x, 0.21f, z), new Vector3(0.04f, 0.42f, 0.04f));
        }

        public void Office()
        {
            With("floor").Box(new Vector3(9.4f, -0.01f, -2), new Vector3(4, 0.10f, 4.4f), 0.02f);
            With("planks").Box(new Vector3(11.3f, 1.2f, -2), new Vector3(0.07f, 2.4f, 4.2f));
            Solid("Office wall", new Vector3(11.3f, 1.2f, -2), new Vector3(0.12f, 2.4f, 4.2f));
            foreach (var x in new[] { 7.5f, 11.3f })
                foreach (var z in new[] { -4.1f, 0.1f })
                {
                    With("wood").Box(new Vector3(x, 1.3f, z), new Vector3(0.13f, 2.6f, 0.13f), 0.01f);
                    Solid("Office post", new Vector3(x, 1.3f, z), new Vector3(0.18f, 2.6f, 0.18f));
                }
            TinRoof(new Vector3(9.4f, 0, -2), 2.5f, 5, 2.55f, 3.1f);
            Desk(new Vector3(10.2f, 0, -2), new Vector3(0.8f, 0.76f, 1.5f));
            Lantern(new Vector3(10.35f, 0.76f, -2.5f));
            With("page").Box(new Vector3(10.1f, 0.775f, -1.9f), new Vector3(0.21f, 0.02f, 0.30f), 0.002f);
            With("page").Box(new Vector3(10.15f, 0.77f, -1.45f), new Vector3(0.21f, 0.01f, 0.30f), 0.002f);
            // A telephone.
            With("dark").Box(new Vector3(10.35f, 0.81f, -1.55f), new Vector3(0.18f, 0.10f, 0.20f), 0.025f);
            With("dark").Bar(new Vector3(10.35f, 0.89f, -1.67f), new Vector3(10.35f, 0.89f, -1.43f), 0.020f, 10);
            Stool(new Vector3(10.85f, 0, -2));
            HangingBulb(new Vector3(8.5f, 2.35f, -3.1f), 0.5f);
            Finish("Office");
        }

        /// <summary>Fence, gate, generator, water tank, flagpole and lamp poles.</summary>
        public void CampYard()
        {
            void FenceLine(Vector3 from, Vector3 to)
            {
                var length = Vector3.Distance(from, to);
                var count = Mathf.RoundToInt(length / 2.6f);
                var tops = new List<Vector3>();
                for (var i = 0; i <= count; i++)
                {
                    var foot = Vector3.Lerp(from, to, (float)i / count);
                    With("wood").Tube(new[] { foot - Vector3.up * 0.2f, foot + new Vector3(Any(-0.04f, 0.04f), 1.95f, Any(-0.04f, 0.04f)) }, v => 0.055f - v * 0.01f, 8);
                    tops.Add(foot);
                }
                for (var i = 0; i < count; i++)
                    foreach (var y in new[] { 0.35f, 0.75f, 1.15f, 1.55f, 1.85f })
                    {
                        Vector3 a = tops[i] + Vector3.up * y, b = tops[i + 1] + Vector3.up * y;
                        With("dark").Tube(new[] { a, (a + b) / 2 - Vector3.up * 0.03f, b }, _ => 0.006f, 4, false);
                        for (var k = 1; k < 9; k++)
                        {
                            var p = Vector3.Lerp(a, b, k / 9f) - Vector3.up * 0.02f;
                            With("dark").Bar(p - new Vector3(0.02f, 0.03f, 0.02f), p + new Vector3(0.02f, 0.03f, 0.02f), 0.004f, 3);
                        }
                    }
                Solid("Fence", (from + to) / 2 + Vector3.up, new Vector3(Mathf.Abs(to.x - from.x) + 0.2f, 2.4f, Mathf.Abs(to.z - from.z) + 0.2f)).gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            }
            Vector3 P(float x, float z) => new Vector3(x, 0, z);
            FenceLine(P(-Fence, FenceSouth), P(-2.6f, FenceSouth));
            FenceLine(P(2.6f, FenceSouth), P(Fence, FenceSouth));
            FenceLine(P(-Fence, FenceNorth), P(Fence, FenceNorth));
            FenceLine(P(-Fence, FenceSouth), P(-Fence, FenceNorth));
            FenceLine(P(Fence, FenceSouth), P(Fence, FenceNorth));

            // Two gate leaves of timber and wire, shut and chained.
            foreach (var side in new[] { -1, 1 })
            {
                With("wood").Box(new Vector3(side * 2.6f, 1.2f, FenceSouth), new Vector3(0.20f, 2.5f, 0.20f), 0.02f);
                foreach (var x in new[] { 2.42f, 0.08f }) With("wood").Box(new Vector3(side * x, 1.05f, FenceSouth), new Vector3(0.09f, 1.9f, 0.09f), 0.01f);
                foreach (var y in new[] { 0.16f, 1.05f, 1.94f }) With("wood").Box(new Vector3(side * 1.25f, y, FenceSouth), new Vector3(2.4f, 0.09f, 0.07f), 0.01f);
                Place(new Vector3(side * 1.25f, 1.05f, FenceSouth + 0.05f), Quaternion.Euler(0, 0, -side * 36.5f), () => With("wood").Box(Vector3.zero, new Vector3(2.8f, 0.08f, 0.04f), 0.01f));
                for (var i = 1; i < 8; i++) With("dark").Bar(new Vector3(side * 0.1f, 0.16f + i * 0.22f, FenceSouth - 0.03f), new Vector3(side * 2.4f, 0.16f + i * 0.22f, FenceSouth - 0.03f), 0.006f, 4);
            }
            for (var i = 0; i < 7; i++) With("metal").Box(new Vector3(-0.12f + i * 0.04f, 1.12f - 0.03f * Mathf.Sin(i / 6f * Mathf.PI), FenceSouth + 0.07f), new Vector3(0.045f, i % 2 == 0 ? 0.012f : 0.03f, 0.03f), 0.004f);
            Solid("Gate", new Vector3(0, 1.1f, FenceSouth), new Vector3(5.4f, 2.4f, 0.2f)).gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            foreach (var side in new[] { -1, 1 })
                for (var row = 0; row < 4; row++)
                    for (var i = 0; i < 4; i++)
                        Place(new Vector3(side * (3.7f + i * 0.60f + row % 2 * 0.3f), 0.10f + row * 0.19f, -14.7f), Quaternion.Euler(Any(-3, 3), Any(-6, 6), Any(-3, 3)),
                            () => With("sack").Box(Vector3.zero, new Vector3(0.62f, 0.215f, 0.36f), 0.10f));
            foreach (var side in new[] { -1, 1 }) Solid("Sandbags", new Vector3(side * 4.7f, 0.4f, -14.7f), new Vector3(2.8f, 0.8f, 0.42f));

            // Generator under a small roof.
            Place(new Vector3(16, 0, 14.5f), Quaternion.identity, () =>
            {
                foreach (var z in new[] { -0.35f, 0.35f }) With("wood").Box(new Vector3(0, 0.06f, z), new Vector3(1.9f, 0.12f, 0.12f), 0.01f);
                With("army green").Box(new Vector3(-0.35f, 0.52f, 0), new Vector3(0.95f, 0.78f, 0.62f), 0.04f);
                With("metal").Tube(new[] { new Vector3(0.15f, 0.48f, 0), new Vector3(0.75f, 0.48f, 0) }, _ => 0.25f, 24);
                for (var i = 0; i < 7; i++) With("dark").Box(new Vector3(-0.68f + i * 0.09f, 0.55f, -0.32f), new Vector3(0.03f, 0.42f, 0.02f));
                With("tin").Tube(new[] { new Vector3(-0.6f, 0.9f, 0.1f), new Vector3(-0.6f, 1.5f, 0.1f), new Vector3(-0.6f, 1.62f, 0.32f) }, _ => 0.035f, 10);
                With("red").Tube(new[] { new Vector3(1.4f, 0, 0.3f), new Vector3(1.4f, 0.88f, 0.3f) }, _ => 0.29f, 24);
                foreach (var x in new[] { -1.4f, 1.9f })
                    foreach (var z in new[] { -1.2f, 1.2f }) With("wood").Bar(new Vector3(x, 0, z), new Vector3(x, 2.72f + z * 0.12f, z), 0.05f, 8);
                With("tin").Sheet(270, 1, (u, v) => new Vector3(-1.9f + u * 4.3f, 2.55f + v * 0.36f + 0.02f * Mathf.Sin(u * 47 * 2 * Mathf.PI), -1.6f + v * 3.2f), (u, v) => new Vector2(u * 2, v * 1.6f));
            });
            Solid("Generator", new Vector3(16.1f, 0.5f, 14.5f), new Vector3(2.4f, 1, 0.8f));
            Solid("Generator roof", new Vector3(16.2f, 2.74f, 14.5f), new Vector3(4.3f, 0.2f, 3.2f));
            HangingBulb(new Vector3(15.7f, 2.25f, 13.7f), 0.4f);

            // Water tank on brick legs.
            Place(new Vector3(-17.5f, 0, -9), Quaternion.identity, () =>
            {
                foreach (var x in new[] { -0.8f, 0.8f })
                    foreach (var z in new[] { -0.8f, 0.8f }) With("wall").Box(new Vector3(x, 1.0f, z), new Vector3(0.34f, 2.0f, 0.34f), 0.01f);
                With("wall").Box(new Vector3(0, 2.08f, 0), new Vector3(2.2f, 0.16f, 2.2f), 0.01f);
                With("tin").Tube(new[] { new Vector3(0, 2.16f, 0), new Vector3(0, 3.6f, 0) }, _ => 0.95f, 48);
                foreach (var y in new[] { 2.2f, 2.65f, 3.1f, 3.56f }) With("tin").Tube(new[] { new Vector3(0, y, 0), new Vector3(0, y + 0.04f, 0) }, _ => 0.98f, 48);
                With("metal").Tube(new[] { new Vector3(1.0f, 2.3f, 0), new Vector3(1.12f, 2.3f, 0), new Vector3(1.12f, 0.8f, 0), new Vector3(1.25f, 0.78f, 0) }, _ => 0.025f, 8);
                With("metal").Tube(new[] { new Vector3(1.28f, 0, 0), new Vector3(1.28f, 0.32f, 0) }, v => 0.12f + v * 0.04f, 18, false);
            });
            Solid("Water tank", new Vector3(-17.5f, 1.8f, -9), new Vector3(2.1f, 3.6f, 2.1f));

            // The flag is taken down at night.
            With("white").Tube(new[] { new Vector3(0, 0, 3), new Vector3(0, 7.5f, 3) }, v => 0.055f - v * 0.02f, 12);
            With("wall").Box(new Vector3(0, 0.12f, 3), new Vector3(1.1f, 0.24f, 1.1f), 0.03f);
            Solid("Flagpole", new Vector3(0, 0.6f, 3), new Vector3(1.1f, 1.2f, 1.1f));

            // Lamp poles and the wire that joins them to the generator.
            var poles = new[] { P(14, 12.6f), P(4.6f, 6), P(3.6f, -13.6f) };
            foreach (var foot in poles)
            {
                With("wood").Tube(new[] { foot - Vector3.up * 0.2f, foot + Vector3.up * 4.6f }, v => 0.08f - v * 0.02f, 10);
                Solid("Lamp pole", foot + Vector3.up * 2, new Vector3(0.2f, 4, 0.2f));
            }
            var way = new[] { new Vector3(15.6f, 1.9f, 14.2f), poles[0] + Vector3.up * 4.4f, new Vector3(9, 3.0f, 9), poles[1] + Vector3.up * 4.4f, new Vector3(-5, 2.7f, 5) };
            foreach (var (a, b) in way.Zip(way.Skip(1), (a, b) => (a, b)).Append((way[3], new Vector3(9.4f, 3.1f, -2))).Append((new Vector3(9.4f, 3.1f, -2), poles[2] + Vector3.up * 4.4f)))
                With("dark").Tube(Enumerable.Range(0, 15).Select(k => Vector3.Lerp(a, b, k / 14f) + Vector3.down * (0.45f * (1 - Mathf.Pow(k / 7f - 1, 2)))).ToArray(), _ => 0.009f, 5, false);
            With("wood").Bar(poles[2] + Vector3.up * 4.2f, poles[2] + new Vector3(-1.3f, 4.35f, -0.6f), 0.025f, 7);
            HangingBulb(poles[2] + new Vector3(-1.3f, 4.05f, -0.6f), 0.3f);
            HangingBulb(poles[1] + new Vector3(-0.35f, 3.9f, 0), 0.3f);
            With("wood").Bar(poles[1] + Vector3.up * 4.2f, poles[1] + new Vector3(-0.4f, 4.2f, 0), 0.025f, 7);
            Finish("Camp yard");
        }

        /// <summary>Small houses across the lane. Returns the light in each doorway, so it can go out.</summary>
        public GameObject[] Village()
        {
            var lights = new List<GameObject>();
            var places = new[] { (-3.5f, -35f, 8f), (6f, -33.5f, -14f), (-13f, -33f, 20f), (15f, -37f, -26f), (0.5f, -43f, 4f), (-20f, -40f, 30f), (10f, -47f, -10f), (-9f, -46f, 12f), (24f, -34f, -34f) };
            foreach (var (x, z, yaw) in places)
            {
                var turn = Quaternion.Euler(0, yaw, 0);
                float w = Any(4.4f, 5.6f), d = Any(3.4f, 4.2f), h = 2.1f;
                Place(new Vector3(x, 0, z), turn, () =>
                {
                    With("wall").Box(new Vector3(0, 0.12f, 0), new Vector3(w + 1.0f, 0.3f, d + 1.4f), 0.03f);
                    foreach (var side in new[] { -1, 1 })
                    {
                        // The wall that faces the camp has a door in the middle.
                        With("wall").Box(new Vector3(side * (w / 4 + 0.22f), h / 2 + 0.2f, d / 2), new Vector3(w / 2 - 0.44f, h, 0.14f));
                        With("wall").Box(new Vector3(side * w / 2, h / 2 + 0.2f, 0), new Vector3(0.14f, h, d));
                        With("wood").Bar(new Vector3(side * (w / 2 + 0.2f), 0.2f, d / 2 + 0.75f), new Vector3(side * (w / 2 + 0.2f), 2.0f, d / 2 + 0.75f), 0.05f, 8);
                    }
                    With("wall").Box(new Vector3(0, h / 2 + 0.2f, -d / 2), new Vector3(w, h, 0.14f));
                    With("wall").Box(new Vector3(0, h + 0.10f, d / 2), new Vector3(0.9f, 0.22f, 0.14f));
                    With("dark").Box(new Vector3(0, 1.1f, d / 2 - 0.10f), new Vector3(0.9f, 1.9f, 0.04f));
                    // Palm-leaf roof, low at the front.
                    foreach (var side in new[] { -1, 1 })
                        for (var row = 0; row < 4; row++)
                        {
                            float inner = row / 4f - 0.03f, outer = (row + 1.4f) / 4f, seed = row * 7 + side * 31 + x;
                            With("thatch").Sheet(40, 2, (u, v) =>
                            {
                                var t = Mathf.Lerp(outer + (1 - v) * Rough(seed, u * 60, 0.9f) * 0.12f, inner, v);
                                return new Vector3((0.5f - u) * (w + 1.2f) * -side, 3.75f - 1.62f * t + 0.03f * (1 - v), side * (d / 2 + 0.95f) * t);
                            }, (u, v) => new Vector2(u * (w + 1.2f) / 1.3f, v * 0.6f));
                        }
                    foreach (var side in new[] { -1, 1 })
                        With("wall").Sheet(1, 1, (u, v) => new Vector3(side * w / 2, h + 0.2f + v * 1.35f, (u - 0.5f) * d * (1 - v) * side), (u, v) => new Vector2(u * d, v * 1.4f), true);
                });
                var light = GameObject.CreatePrimitive(PrimitiveType.Cube);
                light.name = "Lamp in a doorway";
                Object.DestroyImmediate(light.GetComponent<Collider>());
                light.transform.SetPositionAndRotation(new Vector3(x, 0, z) + turn * new Vector3(0, 1.1f, d / 2 - 0.05f), turn);
                light.transform.localScale = new Vector3(0.86f, 1.85f, 0.05f);
                light.GetComponent<Renderer>().sharedMaterial = _paint["doorway"];
                light.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var glow = Lamp("Glow", light.transform.position + turn * new Vector3(0, 0.1f, 1.0f), 1.6f, 6, light.transform);
                glow.color = new Color(1f, 0.6f, 0.28f);
                lights.Add(light);
            }
            // Fences of dried palm leaf between the yards.
            foreach (var (ax, az, bx, bz) in new[] { (-17f, -29.5f, -6f, -30f), (-1f, -30f, 3f, -30f), (9f, -29.5f, 20f, -30.5f), (-6f, -30f, -7f, -38f), (9f, -29.5f, 10f, -40f) })
            {
                Vector3 a = new Vector3(ax, 0, az), b = new Vector3(bx, 0, bz);
                var length = Vector3.Distance(a, b);
                With("thatch").Sheet(Mathf.RoundToInt(length * 5), 1, (u, v) => Vector3.Lerp(a, b, u) + Vector3.up * (v * (1.7f + Rough(u * length, ax, 1.7f) * 0.3f) - 0.1f), (u, v) => new Vector2(v * 1.3f, u * length / 1.3f), true);
            }
            Finish("Village");
            return lights.ToArray();
        }

        public static Light Lamp(string name, Vector3 at, float strength, float range, Transform? parent = null, bool shadows = false)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.intensity = strength;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.transform.position = at;
            if (parent != null) light.transform.SetParent(parent, true);
            return light;
        }
    }
}
