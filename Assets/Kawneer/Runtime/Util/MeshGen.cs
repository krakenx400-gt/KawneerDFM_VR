#if KAWNEER_READY
using System.Collections.Generic;
using UnityEngine;

namespace Kawneer.DFM
{
    /// <summary>Small procedural mesh helpers (all meshes are built in the XY plane facing -Z unless noted).</summary>
    public static class MeshGen
    {
        /// <summary>Outline of a stadium (slot). length is along Y, width along X. Round hole when length == width.</summary>
        public static List<Vector2> StadiumOutline(float width, float length, int segPerHalf = 16)
        {
            var pts = new List<Vector2>();
            float r = width * 0.5f;
            float half = Mathf.Max(0f, (length - width) * 0.5f);
            for (int i = 0; i <= segPerHalf; i++)
            {
                float a = Mathf.PI * i / segPerHalf;            // top half-circle, from +X to -X
                pts.Add(new Vector2(Mathf.Cos(a) * r, half + Mathf.Sin(a) * r));
            }
            for (int i = 0; i <= segPerHalf; i++)
            {
                float a = Mathf.PI + Mathf.PI * i / segPerHalf;  // bottom half-circle
                pts.Add(new Vector2(Mathf.Cos(a) * r, -half + Mathf.Sin(a) * r));
            }
            return pts;
        }

        /// <summary>Filled stadium (fan from center). Normal = -Z (front).</summary>
        public static Mesh Stadium(float width, float length, int seg = 16)
        {
            var o = StadiumOutline(width, length, seg);
            var v = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            float ext = Mathf.Max(width, length);
            foreach (var p in o) { v.Add(new Vector3(p.x, p.y, 0f)); uv.Add(new Vector2(0.5f + p.x / ext, 0.5f + p.y / ext)); }
            var t = new List<int>();
            for (int i = 0; i < o.Count; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % o.Count;
                t.Add(0); t.Add(b); t.Add(a);   // clockwise seen from -Z => faces -Z
            }
            var m = new Mesh { name = "Stadium" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Stadium-shaped ring (outline band) of given thickness. Normal = -Z.</summary>
        public static Mesh StadiumRing(float width, float length, float band, int seg = 16)
        {
            var inner = StadiumOutline(width, length, seg);
            var outer = StadiumOutline(width + 2 * band, length + 2 * band, seg);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            int n = inner.Count;
            for (int i = 0; i < n; i++)
            {
                v.Add(new Vector3(inner[i].x, inner[i].y, 0)); uv.Add(new Vector2(0, (float)i / n));
                v.Add(new Vector3(outer[i].x, outer[i].y, 0)); uv.Add(new Vector2(1, (float)i / n));
            }
            for (int i = 0; i < n; i++)
            {
                int a = 2 * i, b = 2 * i + 1, c = 2 * ((i + 1) % n), d = 2 * ((i + 1) % n) + 1;
                t.Add(a); t.Add(c); t.Add(b);
                t.Add(b); t.Add(c); t.Add(d);
            }
            var m = new Mesh { name = "StadiumRing" };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0);
            FixFacing(m, Vector3.back);
            return m;
        }

        /// <summary>Simple quad of size w x h, centered, facing -Z, uv 0..1.</summary>
        public static Mesh Quad(float w, float h)
        {
            var m = new Mesh { name = "Quad" };
            m.vertices = new[] { new Vector3(-w / 2, -h / 2), new Vector3(w / 2, -h / 2), new Vector3(w / 2, h / 2), new Vector3(-w / 2, h / 2) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Cone along +Y, base at y=0 radius r, tip at y=h.</summary>
        public static Mesh Cone(float r, float h, int seg = 24)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            v.Add(new Vector3(0, h, 0)); v.Add(Vector3.zero);
            for (int i = 0; i <= seg; i++)
            {
                float a = 2 * Mathf.PI * i / seg;
                v.Add(new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = 2 + i, b = 3 + i;
                t.Add(0); t.Add(b); t.Add(a);   // side
                t.Add(1); t.Add(a); t.Add(b);   // base
            }
            var m = new Mesh { name = "Cone" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Flips triangle winding where needed so geometric normals agree with 'want'.</summary>
        public static void FixFacing(Mesh m, Vector3 want)
        {
            var v = m.vertices; var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (Vector3.Dot(n, want) < 0) { int tmp = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = tmp; }
            }
            m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
        }

        /// <summary>Radial soft gradient texture (white, alpha falls off) used for halos.</summary>
        public static Texture2D RadialTexture(int size = 128, float power = 2.2f)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "RadialGlow" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2 - 1, dy = (y + 0.5f) / size * 2 - 1;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1 - d, power);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, false);
            return tex;
        }
    }
}

#endif
