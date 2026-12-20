using System.Collections.Generic;
using UnityEngine;

namespace HitchcocksBirds.General
{
    // Trees use a shared foliage/bark material atlas. A top-facing leaf card alone is not a branch.
    // Find top surfaces with a separated underside on the same connected mesh component. The mesh
    // is only read; nothing is added to the scene or to the collision/block world.
    internal static class BranchMesh
    {
        static readonly Dictionary<Mesh, List<Vector3>> cache = new Dictionary<Mesh, List<Vector3>>();
        const float BinSize = 1f;

        struct Face
        {
            internal Vector3 A, B, C, Normal;
            internal int Component;

            internal bool Height(Vector3 p, out float y)
            {
                y = 0;
                var ab = B - A;
                var ac = C - A;
                var ap = p - A;
                float det = ab.x * ac.z - ab.z * ac.x;
                if (Mathf.Abs(det) < .00001f) return false;
                float u = (ap.x * ac.z - ap.z * ac.x) / det;
                float v = (ab.x * ap.z - ab.z * ap.x) / det;
                if (u < -.001f || v < -.001f || u + v > 1.001f) return false;
                y = A.y + u * ab.y + v * ac.y;
                return true;
            }
        }

        internal static void Clear() { cache.Clear(); }

        internal static List<Vector3> Supports(Mesh mesh)
        {
            List<Vector3> result;
            if (cache.TryGetValue(mesh, out result)) return result;
            result = new List<Vector3>();
            cache[mesh] = result;
            if (!mesh.isReadable) return result;
            var vertices = mesh.vertices;
            var indices = mesh.triangles;
            var parent = new int[vertices.Length];
            var welded = new Dictionary<Vector3, int>();
            for (int i = 0; i < vertices.Length; i++)
            {
                int existing;
                if (welded.TryGetValue(vertices[i], out existing)) parent[i] = existing;
                else { parent[i] = i; welded.Add(vertices[i], i); }
            }
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                int a = Root(parent, indices[i]);
                parent[Root(parent, indices[i + 1])] = a;
                parent[Root(parent, indices[i + 2])] = a;
            }
            var faces = new List<Face>();
            var bins = new Dictionary<Vector2Int, List<Face>>();
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                var a = vertices[indices[i]];
                var b = vertices[indices[i + 1]];
                var c = vertices[indices[i + 2]];
                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < .000001f) continue;
                var face = new Face { A = a, B = b, C = c, Normal = normal.normalized, Component = Root(parent, indices[i]) };
                faces.Add(face);
                for (int x = Bin(Mathf.Min(a.x, b.x, c.x)); x <= Bin(Mathf.Max(a.x, b.x, c.x)); x++)
                    for (int z = Bin(Mathf.Min(a.z, b.z, c.z)); z <= Bin(Mathf.Max(a.z, b.z, c.z)); z++)
                    {
                        var key = new Vector2Int(x, z);
                        List<Face> group;
                        if (!bins.TryGetValue(key, out group)) bins.Add(key, group = new List<Face>());
                        group.Add(face);
                    }
            }
            foreach (var face in faces)
            {
                if (face.Normal.y < .55f) continue;
                var foot = (face.A + face.B + face.C) / 3f;
                List<Face> nearby;
                if (!bins.TryGetValue(new Vector2Int(Bin(foot.x), Bin(foot.z)), out nearby)) continue;
                bool solid = false, obstructed = false;
                foreach (var other in nearby)
                {
                    float y;
                    if (!other.Height(foot, out y)) continue;
                    float depth = foot.y - y;
                    // A leaf card has coincident front/back faces. A branch has actual thickness.
                    if (other.Component == face.Component && other.Normal.y < -.35f && depth >= .12f && depth <= 1.2f)
                        solid = true;
                    if (depth < -.06f && depth > -.75f) { obstructed = true; break; }
                }
                if (solid && !obstructed) result.Add(foot);
            }
            Log.Out("[HB.E6.5] mesh supports " + mesh.name + " count=" + result.Count + " faces=" + faces.Count);
            return result;
        }

        static int Bin(float value) { return Mathf.FloorToInt(value / BinSize); }

        static int Root(int[] parent, int i)
        {
            while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; }
            return i;
        }
    }
}
