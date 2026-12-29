using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EchoesNorth.EditorTools
{
    /// <summary>
    /// Makes a wrapped skirt, and the shoulder cloth of a saree, to fit one body.
    /// The cloth follows the outline of the body in its starting pose and moves with its bones.
    /// </summary>
    public static class Dress
    {
        private const int Around = 96, Down = 28, Slices = 90;

        public static void Wear(GameObject person, SkinnedMeshRenderer skin, Material cloth, bool saree)
        {
            var body = skin.sharedMesh;
            var bones = skin.bones;
            var points = body.vertices.Select(skin.transform.TransformPoint).ToArray();
            var weights = body.boneWeights;
            var main = weights.Select(w => bones[w.boneIndex0].name).ToArray();
            int Bone(string end) => Array.FindIndex(bones, b => b.name.EndsWith(end));
            int pelvis = Bone("Pelvis"), thighL = Bone("L Thigh"), thighR = Bone("R Thigh"), calfL = Bone("L Calf"), calfR = Bone("R Calf");
            bool IsLeg(string b) => b.Contains("Thigh") || b.Contains("Calf") || b.Contains("Foot") || b.Contains("Toe");
            var lower = points.Where((_, i) => IsLeg(main[i]) || main[i].EndsWith("Pelvis") || main[i].EndsWith("Spine")).ToArray();
            var waist = bones[pelvis].position.y + (saree ? 0.13f : 0.155f);
            const float hem = 0.07f;

            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var skinning = new List<BoneWeight>();
            var triangles = new List<int>();

            // Skirt. It never gets narrower below the hips than cloth can hang.
            var hips = Outline(lower, bones[pelvis].position.y - 0.05f, 0.06f);
            var reach = new float[Down + 1, Around + 1];
            for (var j = 0; j <= Down; j++)
            {
                var y = Mathf.Lerp(waist, hem, (float)j / Down);
                var ring = Outline(lower, y, 0.05f);
                for (var i = 0; i <= Around; i++)
                {
                    var angle = 2 * Mathf.PI * i / Around;
                    var v = (float)j / Down;
                    var hang = y < bones[pelvis].position.y - 0.05f ? At(hips, angle) * Mathf.Lerp(1f, saree ? 0.86f : 0.95f, v) : 0;
                    // Below the hips only the cloth counts. The legs and any skirt of the model are left out later.
                    reach[j, i] = hang > 0 ? hang : At(ring, angle);
                }
            }
            // Cloth passes smoothly over belts and pockets.
            for (var pass = 0; pass < 6; pass++)
            {
                var before = (float[,])reach.Clone();
                for (var j = 0; j <= Down; j++)
                for (var i = 0; i <= Around; i++)
                    reach[j, i] = (before[Mathf.Max(j - 1, 0), i] + before[Mathf.Min(j + 1, Down), i] + 2 * before[j, i]
                                   + before[j, (i + Around - 1) % Around] + before[j, (i + 1) % Around]) / 6;
            }
            for (var j = 0; j <= Down; j++)
            {
                var v = (float)j / Down;
                var y = Mathf.Lerp(waist, hem, v);
                for (var i = 0; i <= Around; i++)
                {
                    var angle = 2 * Mathf.PI * i / Around;
                    // Angle zero is the front. The pleats gather there and open towards the feet.
                    var front = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, saree ? 0 : 25) / (saree ? 24f : 14f), 2));
                    var fold = front * Mathf.Sin(angle * (saree ? 58 : 40)) * 0.011f * Mathf.SmoothStep(0, 1, v * 2)
                               + Mathf.Sin(angle * 9 + v * 3) * 0.006f * v;
                    var r = reach[j, i] + 0.014f + 0.012f * v + fold;
                    vertices.Add(new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r) + Centre(bones[pelvis].position));
                    uvs.Add(new Vector2(3f * i / Around, saree ? 1 - v : (1 - v) * 1.6f));
                    skinning.Add(Hang(vertices[vertices.Count - 1], v));
                }
            }
            Stitch(triangles, 0, Around, Down);

            BoneWeight Hang(Vector3 p, float v)
            {
                var knee = bones[calfL].position.y;
                var follow = Mathf.SmoothStep(0, 0.9f, v * 1.8f);
                var right = Mathf.SmoothStep(0, 1, (p.x - bones[pelvis].position.x) / 0.30f + 0.5f);
                var below = Mathf.SmoothStep(0, 1, (knee + 0.06f - p.y) / 0.20f) * 0.75f;
                return Normalised(new[]
                {
                    (pelvis, 1 - follow), (thighL, follow * (1 - right) * (1 - below)), (thighR, follow * right * (1 - below)),
                    (calfL, follow * (1 - right) * below), (calfR, follow * right * below)
                });
            }

            if (saree) Shoulder();

            void Shoulder()
            {
                bool IsTorso(string b) => b.Contains("Spine") || b.EndsWith("Pelvis") || b.Contains("Clavicle") || b.EndsWith("Bip01");
                var index = Enumerable.Range(0, points.Length).Where(i => IsTorso(main[i]) || main[i].EndsWith("UpperArm") && Mathf.Abs(points[i].x) < 0.19f).ToArray();
                var torso = index.Select(i => points[i]).ToArray();
                var top = bones[Bone("L UpperArm")].position;
                var middle = bones[Bone("Neck")].position;
                const int wide = 14;
                var start = vertices.Count;
                var rows = 0;
                var path = new List<Func<float, Vector3>>();
                const float gap = 0.024f;

                // The left shoulder is on the negative side. One column of the cloth for each u.
                float ShoulderX(float u) => Mathf.Lerp(middle.x - 0.095f, top.x + 0.010f, u);
                float TopY(float x) => torso.Where(p => Mathf.Abs(p.x - x) < 0.02f && p.y > top.y - 0.12f).Select(p => p.y).DefaultIfEmpty(top.y).Max() + gap;
                var middleOfBody = Centre(bones[pelvis].position);
                var outlines = new Dictionary<int, float[]>();
                Vector3 OnBody(float angle, float y)
                {
                    var key = Mathf.RoundToInt(y * 100);
                    if (!outlines.TryGetValue(key, out var outline)) outlines[key] = outline = Outline(torso.Select(p => p - middleOfBody).ToArray(), y, 0.05f);
                    var r = At(outline, angle) + gap;
                    return middleOfBody + new Vector3(Mathf.Sin(angle) * r, y, Mathf.Cos(angle) * r);
                }
                // The body right beside this point, for the shoulder, where an outline would stand off too far.
                float Close(float x, float y, bool front)
                {
                    var near = torso.Where(p => Mathf.Abs(p.x - x) < 0.035f && Mathf.Abs(p.y - y) < 0.035f).Select(p => p.z).ToArray();
                    if (near.Length == 0) near = torso.OrderBy(p => Mathf.Abs(p.x - x) + Mathf.Abs(p.y - y)).Take(4).Select(p => p.z).ToArray();
                    return front ? near.Max() + gap : near.Min() - gap;
                }

                var chest = top.y - 0.10f;
                for (var j = 0; j <= 34; j++)
                {
                    var s = j / 34f;
                    path.Add(u =>
                    {
                        // From behind the right hip, across the front, to below the left shoulder.
                        var x = ShoulderX(u);
                        var end = Mathf.Atan2(x - middleOfBody.x, Close(x, chest, true) - middleOfBody.z);
                        var angle = Mathf.Lerp(150 * Mathf.Deg2Rad, end, s);
                        var low = Mathf.Lerp(waist + 0.10f, waist - 0.06f, u);
                        // The end is tucked into the waist of the skirt.
                        low = Mathf.Lerp(waist - 0.05f, low, Mathf.SmoothStep(0, 1, s * 5));
                        var p = OnBody(angle, Mathf.Lerp(low, chest, Mathf.Pow(s, 1.5f)));
                        p -= new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * (0.03f * Mathf.SmoothStep(1, 0, s * 6));
                        var arrive = Mathf.SmoothStep(0, 1, (s - 0.75f) * 4);
                        p = Vector3.Lerp(p, new Vector3(Mathf.Lerp(p.x, x, arrive), p.y, Close(p.x, p.y, true)), arrive);
                        return p + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * Fold(u, s);
                    });
                }
                for (var side = 0; side < 2; side++)
                    for (var j = 1; j <= 5; j++)
                    {
                        var s = side == 0 ? j / 6f : 1 - j / 6f;
                        var front = side == 0;
                        path.Add(u =>
                        {
                            var x = ShoulderX(u);
                            var y = Mathf.Lerp(chest, TopY(x), Mathf.Sin(s * Mathf.PI / 2));
                            return new Vector3(x, y, Mathf.Lerp(Close(x, y - gap, front), top.z, s * s * s * 0.8f));
                        });
                    }
                for (var j = 0; j <= 20; j++)
                {
                    var s = j / 20f;
                    path.Add(u =>
                    {
                        // Down the back. Cloth hangs from the furthest point above it.
                        var x = Mathf.Lerp(ShoulderX(u), Mathf.Lerp(middle.x - 0.03f, top.x + 0.01f, u), s);
                        var y = Mathf.Lerp(chest, waist - 0.28f, s);
                        var z = float.MaxValue;
                        for (var h = chest; h >= y - 0.001f; h -= 0.04f) z = Mathf.Min(z, Close(x, h, false));
                        return new Vector3(x, y, z - 0.012f - Fold(u, s));
                    });
                }

                var cloth3d = path.Select(row => Enumerable.Range(0, wide + 1).Select(i => row((float)i / wide)).ToArray()).ToArray();
                for (var pass = 0; pass < 5; pass++)
                {
                    var before = cloth3d.Select(row => (Vector3[])row.Clone()).ToArray();
                    for (var j = 1; j < cloth3d.Length - 1; j++)
                        for (var i = 0; i <= wide; i++)
                            cloth3d[j][i] = (before[j - 1][i] + before[j][i] * 2 + before[j + 1][i]) / 4;
                }

                foreach (var row in cloth3d)
                {
                    for (var i = 0; i <= wide; i++)
                    {
                        var u = (float)i / wide;
                        var p = row[i];
                        vertices.Add(p);
                        uvs.Add(new Vector2(rows * 0.045f, 0.45f * (u < 0.5f ? u : 1 - u) * 2 + 0.02f));
                        var nearest = index[0];
                        var best = float.MaxValue;
                        foreach (var k in index)
                        {
                            var d = (points[k] - p).sqrMagnitude;
                            if (d < best) { best = d; nearest = k; }
                        }
                        skinning.Add(weights[nearest]);
                    }
                    rows++;
                }
                // Soften the changes between neighbours, or the cloth would crease at each bone.
                for (var pass = 0; pass < 6; pass++)
                    for (var j = 1; j < rows - 1; j++)
                        for (var i = 0; i <= wide; i++)
                        {
                            var at = start + j * (wide + 1) + i;
                            skinning[at] = Mix(skinning[at - wide - 1], skinning[at], skinning[at + wide + 1]);
                        }
                Stitch(triangles, start, wide, rows - 1);
            }

            static float Fold(float u, float s) => Mathf.Sin(u * Mathf.PI * 7) * 0.005f * Mathf.Lerp(0.5f, 1f, s);

            var mesh = new Mesh();
            var toLocal = skin.transform.worldToLocalMatrix;
            mesh.SetVertices(vertices.Select(toLocal.MultiplyPoint3x4).ToList());
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.boneWeights = skinning.ToArray();
            mesh.bindposes = body.bindposes;
            mesh.RecalculateNormals();
            CloseSeam(mesh);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            var wear = new GameObject(saree ? "Saree" : "Sarong").AddComponent<SkinnedMeshRenderer>();
            wear.transform.SetParent(skin.transform.parent, false);
            wear.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            wear.transform.localScale = skin.transform.localScale;
            wear.sharedMesh = PeopleBuilder.KeepMesh(mesh, person.name + " cloth.asset");
            wear.bones = bones;
            wear.rootBone = skin.rootBone;
            wear.sharedMaterial = cloth;
            wear.updateWhenOffscreen = true;

            // Legs hidden by the cloth are left out, so they can never show through it.
            var trimmed = UnityEngine.Object.Instantiate(body);
            for (var part = 0; part < body.subMeshCount; part++)
            {
                var kept = new List<int>();
                var all = body.GetTriangles(part);
                for (var i = 0; i < all.Length; i += 3)
                    if (!(Hidden(all[i]) && Hidden(all[i + 1]) && Hidden(all[i + 2]))) kept.AddRange(new[] { all[i], all[i + 1], all[i + 2] });
                trimmed.SetTriangles(kept, part);
            }
            bool Hidden(int i) => points[i].y > 0.10f && points[i].y < waist - 0.015f && (IsLeg(main[i]) || main[i].EndsWith("Pelvis") || main[i].EndsWith("Spine"));
            skin.sharedMesh = PeopleBuilder.KeepMesh(trimmed, person.name + " body.asset");
        }

        private static Vector3 Centre(Vector3 p) => new Vector3(p.x, 0, p.z);

        /// <summary>How far the stretched outline of the body reaches in each direction at one height.</summary>
        private static float[] Outline(Vector3[] body, float y, float band)
        {
            var near = body.Where(p => Mathf.Abs(p.y - y) < band).ToArray();
            if (near.Length < 3) return new float[Slices];
            var hull = Hull(near);
            var reach = new float[Slices];
            for (var k = 0; k < Slices; k++)
            {
                var a = 2 * Mathf.PI * k / Slices;
                var d = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                for (var i = 0; i < hull.Count; i++)
                {
                    var p = hull[i];
                    var e = hull[(i + 1) % hull.Count] - p;
                    var cross = d.x * e.y - d.y * e.x;
                    if (Mathf.Abs(cross) < 1e-7f) continue;
                    var along = (p.x * e.y - p.y * e.x) / cross;
                    var on = (p.x * d.y - p.y * d.x) / cross;
                    if (along > 0 && on >= -0.001f && on <= 1.001f) reach[k] = Mathf.Max(reach[k], along);
                }
            }
            return reach;
        }

        private static float At(float[] outline, float angle)
        {
            var f = Mathf.Repeat(angle / (2 * Mathf.PI), 1) * Slices;
            var i = (int)f % Slices;
            return Mathf.Lerp(outline[i], outline[(i + 1) % Slices], f - Mathf.Floor(f));
        }

        private static List<Vector2> Hull(Vector3[] points)
        {
            var sorted = points.Select(p => new Vector2(p.x, p.z)).Distinct().OrderBy(p => p.x).ThenBy(p => p.y).ToList();
            var hull = new List<Vector2>();
            for (var side = 0; side < 2; side++)
            {
                var from = hull.Count;
                foreach (var p in sorted)
                {
                    while (hull.Count >= from + 2 && Turn(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0) hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
                sorted.Reverse();
            }
            return hull;
        }

        private static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private static void Stitch(List<int> triangles, int start, int across, int down)
        {
            for (var j = 0; j < down; j++)
            for (var i = 0; i < across; i++)
            {
                int a = start + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
        }

        private static void CloseSeam(Mesh mesh)
        {
            var n = mesh.normals;
            for (var j = 0; j <= Down; j++)
            {
                int a = j * (Around + 1), b = a + Around;
                n[a] = n[b] = (n[a] + n[b]).normalized;
            }
            mesh.normals = n;
        }

        private static BoneWeight Normalised(IEnumerable<(int bone, float weight)> parts)
        {
            var top = parts.GroupBy(p => p.bone).Select(g => (bone: g.Key, weight: g.Sum(p => p.weight))).OrderByDescending(p => p.weight).Take(4).ToList();
            while (top.Count < 4) top.Add((0, 0));
            var sum = top.Sum(p => p.weight);
            return new BoneWeight
            {
                boneIndex0 = top[0].bone, weight0 = top[0].weight / sum, boneIndex1 = top[1].bone, weight1 = top[1].weight / sum,
                boneIndex2 = top[2].bone, weight2 = top[2].weight / sum, boneIndex3 = top[3].bone, weight3 = top[3].weight / sum
            };
        }

        private static BoneWeight Mix(params BoneWeight[] all) => Normalised(all.SelectMany(w => new[]
            { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) }));
    }
}
