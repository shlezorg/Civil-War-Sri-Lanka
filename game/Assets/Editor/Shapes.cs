using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace EchoesNorth.EditorTools
{
    /// <summary>Collects simple shapes into one mesh. Texture coordinates are in metres, so surfaces keep their scale.</summary>
    public sealed class Shapes
    {
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _triangles = new List<int>();

        /// <summary>Applied to everything added after it is set.</summary>
        public Matrix4x4 At = Matrix4x4.identity;

        public bool IsEmpty => _points.Count == 0;

        /// <summary>A curved sheet. The front is the side from which u runs right and v runs up.</summary>
        public void Sheet(int across, int up, Func<float, float, Vector3> point, Func<float, float, Vector2> uv, bool bothSides = false)
        {
            var first = _points.Count;
            const float e = 0.002f;
            for (var j = 0; j <= up; j++)
            for (var i = 0; i <= across; i++)
            {
                float u = (float)i / across, v = (float)j / up;
                var du = point(Mathf.Min(u + e, 1), v) - point(Mathf.Max(u - e, 0), v);
                var dv = point(u, Mathf.Min(v + e, 1)) - point(u, Mathf.Max(v - e, 0));
                _points.Add(At.MultiplyPoint3x4(point(u, v)));
                _normals.Add(Unit(At.MultiplyVector(Vector3.Cross(dv, du))));
                _uvs.Add(uv(u, v));
            }
            for (var j = 0; j < up; j++)
            for (var i = 0; i < across; i++)
            {
                int a = first + j * (across + 1) + i, b = a + 1, c = a + across + 1, d = c + 1;
                _triangles.AddRange(new[] { a, c, b, b, c, d });
            }
            if (bothSides) Sheet(across, up, (u, v) => point(1 - u, v), (u, v) => uv(1 - u, v));
        }

        /// <summary>Unity's own version returns zero for very short vectors, and a surface without a direction is drawn black.</summary>
        private static Vector3 Unit(Vector3 v)
        {
            var longest = Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));
            return longest > 0 ? (v / longest).normalized : Vector3.up;
        }

        public void Box(Vector3 centre, Vector3 size, float round = 0, int steps = 6)
        {
            // A rounded side needs a multiple of three: edge, middle, edge.
            if (round <= 0) steps = 1;
            var inner = size / 2 - Vector3.one * round;
            foreach (var (n, right, top) in new[]
            {
                (Vector3.back, Vector3.right, Vector3.up), (Vector3.forward, Vector3.left, Vector3.up),
                (Vector3.left, Vector3.back, Vector3.up), (Vector3.right, Vector3.forward, Vector3.up),
                (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.back)
            })
            {
                float w = Mathf.Abs(Vector3.Dot(size, right)), h = Mathf.Abs(Vector3.Dot(size, top));
                // More steps near the edges, where the curve is.
                float Bend(float t, float length) => round <= 0 ? t : t < 1 / 3f ? t * 3 * round / length
                    : t > 2 / 3f ? 1 - (1 - t) * 3 * round / length : Mathf.Lerp(round / length, 1 - round / length, (t - 1 / 3f) * 3);
                Vector3 P(float u, float v)
                {
                    var p = Vector3.Scale(n, size / 2) + right * ((Bend(u, w) - 0.5f) * w) + top * ((Bend(v, h) - 0.5f) * h);
                    if (round > 0)
                    {
                        var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        p = core + (p - core).normalized * round;
                    }
                    return centre + p;
                }
                Sheet(steps, steps, P, (u, v) => new Vector2(u * w, v * h));
            }
        }

        /// <summary>A round bar through the given points, for poles, trunks, wires and rims.</summary>
        public void Tube(IReadOnlyList<Vector3> path, Func<float, float> radius, int sides = 10, bool caps = true)
        {
            var last = path.Count - 1;
            Vector3 Along(float t)
            {
                var f = Mathf.Clamp(t * last, 0, last);
                var i = Mathf.Min((int)f, last - 1);
                return Vector3.Lerp(path[i], path[i + 1], f - i);
            }
            var axis = (path[last] - path[0]).normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var other = Vector3.Cross(side, axis);
            var length = Vector3.Distance(path[0], path[last]);
            Vector3 Ring(float u, float r) => (side * Mathf.Cos(u * 2 * Mathf.PI) + other * Mathf.Sin(u * 2 * Mathf.PI)) * r;
            Sheet(sides, last, (u, v) => Along(v) + Ring(u, radius(v)), (u, v) => new Vector2(u * 2 * Mathf.PI * radius(0), v * length));
            if (!caps) return;
            Sheet(sides, 1, (u, v) => path[last] + Ring(u, radius(1) * (1 - v)), (u, v) => new Vector2(u, v));
            Sheet(sides, 1, (u, v) => path[0] + Ring(u, radius(0) * v), (u, v) => new Vector2(u, v));
        }

        public void Bar(Vector3 from, Vector3 to, float radius, int sides = 10) => Tube(new[] { from, to }, _ => radius, sides);

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = _points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(_points);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
