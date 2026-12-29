using System.Collections.Generic;
using UnityEngine;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace Realities.Unity.Visuals
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class ProceduralMeshBuilder
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        public static Mesh GetBeveledBoxMesh(float sx, float sy, float sz, float bevel)
        {
            var b = Mathf.Min(bevel, Mathf.Min(sx, Mathf.Min(sy, sz)) * 0.25f);
            var key =
                "BBox_"
                + sx.ToString("F3")
                + "_"
                + sy.ToString("F3")
                + "_"
                + sz.ToString("F3")
                + "_"
                + b.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            // Clean chamfered prism extruded along Y for smooth bevel specular catch
            var mesh = BuildExtrudedRoundedRectMesh(key, sx, sz, sy, b, 3);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetChamferedTileMesh(
            float width,
            float depth,
            float height,
            float chamfer
        )
        {
            var key =
                "Tile_"
                + width.ToString("F3")
                + "_"
                + depth.ToString("F3")
                + "_"
                + height.ToString("F3")
                + "_"
                + chamfer.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mesh = BuildExtrudedRoundedRectMesh(key, width, depth, height, chamfer, 1);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetRoundedCardBodyMesh(
            float width,
            float height,
            float thickness,
            float cornerRadius,
            int cornerSegs = 5
        )
        {
            var key =
                "CardBody_"
                + width.ToString("F3")
                + "_"
                + height.ToString("F3")
                + "_"
                + thickness.ToString("F4")
                + "_"
                + cornerRadius.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            // Card lies in XY plane with thickness along Z
            var outline = BuildRoundedRectPoints(width, height, cornerRadius, cornerSegs);
            var n = outline.Count;
            var hz = thickness * 0.5f;

            var verts = new List<Vector3>(n * 4 + 2);
            var uvs = new List<Vector2>(n * 4 + 2);
            var tris = new List<int>(n * 12);

            // Front cap (-Z)
            var frontCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, -hz));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < n; i++)
            {
                var p = outline[i];
                verts.Add(new Vector3(p.x, p.y, -hz));
                uvs.Add(new Vector2(p.x / width + 0.5f, p.y / height + 0.5f));
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                tris.Add(frontCenter);
                tris.Add(frontCenter + 1 + next);
                tris.Add(frontCenter + 1 + i);
            }

            // Back cap (+Z)
            var backCenter = verts.Count;
            verts.Add(new Vector3(0f, 0f, hz));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < n; i++)
            {
                var p = outline[i];
                verts.Add(new Vector3(p.x, p.y, hz));
                uvs.Add(new Vector2(0.5f - p.x / width, p.y / height + 0.5f));
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                tris.Add(backCenter);
                tris.Add(backCenter + 1 + i);
                tris.Add(backCenter + 1 + next);
            }

            // Rim band around the perimeter
            var rimStart = verts.Count;
            for (var i = 0; i <= n; i++)
            {
                var p = outline[i % n];
                var u = i / (float)n;
                verts.Add(new Vector3(p.x, p.y, -hz));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(p.x, p.y, hz));
                uvs.Add(new Vector2(u, 1f));
            }

            for (var i = 0; i < n; i++)
            {
                var idx = rimStart + i * 2;
                tris.Add(idx);
                tris.Add(idx + 2);
                tris.Add(idx + 1);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
                tris.Add(idx + 3);
            }

            var mesh = new Mesh();
            mesh.name = key;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetRoundedCardFaceMesh(
            float width,
            float height,
            float cornerRadius,
            int cornerSegs = 5
        )
        {
            var key =
                "CardFace_"
                + width.ToString("F3")
                + "_"
                + height.ToString("F3")
                + "_"
                + cornerRadius.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            // Facing -Z (matching Unity's Quad front face) with exact [0..1] UVs
            var outline = BuildRoundedRectPoints(width, height, cornerRadius, cornerSegs);
            var n = outline.Count;
            var verts = new List<Vector3>(n + 1);
            var uvs = new List<Vector2>(n + 1);
            var tris = new List<int>(n * 3);

            verts.Add(Vector3.zero);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < n; i++)
            {
                var p = outline[i];
                verts.Add(new Vector3(p.x, p.y, 0f));
                uvs.Add(new Vector2(p.x / width + 0.5f, p.y / height + 0.5f));
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                tris.Add(0);
                tris.Add(1 + next);
                tris.Add(1 + i);
            }

            var mesh = new Mesh();
            mesh.name = key;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetLatheMesh(string cacheKey, Vector2[] profile, int radialSegments = 28)
        {
            if (Cache.TryGetValue(cacheKey, out var cached) && cached != null)
            {
                return cached;
            }

            var pLen = profile.Length;
            var verts = new List<Vector3>(pLen * (radialSegments + 1));
            var uvs = new List<Vector2>(pLen * (radialSegments + 1));
            var tris = new List<int>((pLen - 1) * radialSegments * 6);

            for (var i = 0; i < pLen; i++)
            {
                var r = Mathf.Max(0f, profile[i].x);
                var y = profile[i].y;
                var v = i / (float)Mathf.Max(1, pLen - 1);
                for (var s = 0; s <= radialSegments; s++)
                {
                    var u = s / (float)radialSegments;
                    var ang = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r));
                    uvs.Add(new Vector2(u, v));
                }
            }

            var stride = radialSegments + 1;
            for (var i = 0; i < pLen - 1; i++)
            {
                for (var s = 0; s < radialSegments; s++)
                {
                    var a = i * stride + s;
                    var b = a + 1;
                    var c = (i + 1) * stride + s;
                    var d = c + 1;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.name = cacheKey;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[cacheKey] = mesh;
            return mesh;
        }

        public static Mesh GetTableLegMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.068f, 0.00f),
                new Vector2(0.068f, 0.04f),
                new Vector2(0.042f, 0.09f),
                new Vector2(0.052f, 0.14f),
                new Vector2(0.036f, 0.22f),
                new Vector2(0.058f, 0.36f),
                new Vector2(0.064f, 0.44f),
                new Vector2(0.042f, 0.56f),
                new Vector2(0.062f, 0.64f),
                new Vector2(0.066f, 0.72f),
                new Vector2(0.00f, 0.72f),
            };
            return GetLatheMesh("Lathe_TableLeg", profile, 24);
        }

        public static Mesh GetBrassBellMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.072f, 0.00f),
                new Vector2(0.070f, 0.014f),
                new Vector2(0.062f, 0.022f),
                new Vector2(0.056f, 0.042f),
                new Vector2(0.044f, 0.060f),
                new Vector2(0.022f, 0.072f),
                new Vector2(0.012f, 0.076f),
                new Vector2(0.012f, 0.090f),
                new Vector2(0.018f, 0.096f),
                new Vector2(0.00f, 0.100f),
            };
            return GetLatheMesh("Lathe_BrassBell", profile, 32);
        }

        public static Mesh GetLampshadeMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.28f, 0.00f),
                new Vector2(0.26f, 0.025f),
                new Vector2(0.19f, 0.085f),
                new Vector2(0.11f, 0.15f),
                new Vector2(0.055f, 0.19f),
                new Vector2(0.045f, 0.24f),
                new Vector2(0.00f, 0.25f),
            };
            return GetLatheMesh("Lathe_Lampshade", profile, 32);
        }

        public static Mesh GetCloakBodyMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.36f, 0.00f),
                new Vector2(0.32f, 0.16f),
                new Vector2(0.29f, 0.34f),
                new Vector2(0.25f, 0.48f),
                new Vector2(0.16f, 0.56f),
                new Vector2(0.11f, 0.60f),
                new Vector2(0.00f, 0.60f),
            };
            return GetLatheMesh("Lathe_CloakBody", profile, 28);
        }

        public static Mesh GetCowlHeadMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.13f, -0.14f),
                new Vector2(0.16f, -0.06f),
                new Vector2(0.17f, 0.02f),
                new Vector2(0.155f, 0.11f),
                new Vector2(0.115f, 0.18f),
                new Vector2(0.045f, 0.24f),
                new Vector2(0.00f, 0.265f),
            };
            return GetLatheMesh("Lathe_CowlHead", profile, 24);
        }

        public static Mesh GetCandlestickMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.068f, 0.00f),
                new Vector2(0.060f, 0.015f),
                new Vector2(0.026f, 0.032f),
                new Vector2(0.018f, 0.095f),
                new Vector2(0.030f, 0.115f),
                new Vector2(0.016f, 0.132f),
                new Vector2(0.020f, 0.175f),
                new Vector2(0.038f, 0.195f),
                new Vector2(0.024f, 0.205f),
                new Vector2(0.00f, 0.205f),
            };
            return GetLatheMesh("Lathe_Candlestick", profile, 24);
        }

        public static Mesh GetBottleMesh()
        {
            var profile = new Vector2[]
            {
                new Vector2(0.00f, 0.00f),
                new Vector2(0.042f, 0.00f),
                new Vector2(0.045f, 0.045f),
                new Vector2(0.040f, 0.072f),
                new Vector2(0.018f, 0.092f),
                new Vector2(0.018f, 0.118f),
                new Vector2(0.023f, 0.125f),
                new Vector2(0.00f, 0.125f),
            };
            return GetLatheMesh("Lathe_Bottle", profile, 20);
        }

        public static Mesh GetCrystalMesh(float radius, float height)
        {
            var key = "Crystal_" + radius.ToString("F3") + "_" + height.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            const int sides = 6;
            var hMid = height * 0.18f;
            var top = new Vector3(0f, height * 0.52f, 0f);
            var bot = new Vector3(0f, -height * 0.48f, 0f);

            var verts = new List<Vector3>(sides * 12);
            var uvs = new List<Vector2>(sides * 12);
            var tris = new List<int>(sides * 12);

            for (var i = 0; i < sides; i++)
            {
                var a0 = i * (Mathf.PI * 2f / sides);
                var a1 = (i + 1) * (Mathf.PI * 2f / sides);
                var r0 = radius * (i % 2 == 0 ? 1.0f : 0.88f);
                var r1 = radius * ((i + 1) % 2 == 0 ? 1.0f : 0.88f);

                var u0 = new Vector3(Mathf.Cos(a0) * r0, hMid, Mathf.Sin(a0) * r0);
                var u1 = new Vector3(Mathf.Cos(a1) * r1, hMid, Mathf.Sin(a1) * r1);
                var l0 = new Vector3(Mathf.Cos(a0) * r0 * 0.92f, -hMid, Mathf.Sin(a0) * r0 * 0.92f);
                var l1 = new Vector3(Mathf.Cos(a1) * r1 * 0.92f, -hMid, Mathf.Sin(a1) * r1 * 0.92f);

                AddFlatTri(verts, uvs, tris, top, u1, u0);
                AddFlatTri(verts, uvs, tris, u0, u1, l1);
                AddFlatTri(verts, uvs, tris, u0, l1, l0);
                AddFlatTri(verts, uvs, tris, bot, l0, l1);
            }

            var mesh = new Mesh();
            mesh.name = key;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Cache[key] = mesh;
            return mesh;
        }

        private static Mesh BuildExtrudedRoundedRectMesh(
            string key,
            float sx,
            float sz,
            float sy,
            float radius,
            int cornerSegs
        )
        {
            var outline = BuildRoundedRectPoints(sx, sz, radius, cornerSegs);
            var n = outline.Count;
            var hy = sy * 0.5f;

            var verts = new List<Vector3>(n * 4 + 2);
            var uvs = new List<Vector2>(n * 4 + 2);
            var tris = new List<int>(n * 12);

            // Top cap (+Y)
            var topCenter = verts.Count;
            verts.Add(new Vector3(0f, hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < n; i++)
            {
                var p = outline[i];
                verts.Add(new Vector3(p.x, hy, p.y));
                uvs.Add(new Vector2(p.x / sx + 0.5f, p.y / sz + 0.5f));
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + next);
                tris.Add(topCenter + 1 + i);
            }

            // Bottom cap (-Y)
            var botCenter = verts.Count;
            verts.Add(new Vector3(0f, -hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < n; i++)
            {
                var p = outline[i];
                verts.Add(new Vector3(p.x, -hy, p.y));
                uvs.Add(new Vector2(p.x / sx + 0.5f, p.y / sz + 0.5f));
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + next);
            }

            // Vertical bevel sides
            var sideStart = verts.Count;
            for (var i = 0; i <= n; i++)
            {
                var p = outline[i % n];
                var u = i / (float)n;
                verts.Add(new Vector3(p.x, -hy, p.y));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(p.x, hy, p.y));
                uvs.Add(new Vector2(u, 1f));
            }

            for (var i = 0; i < n; i++)
            {
                var idx = sideStart + i * 2;
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
                tris.Add(idx + 1);
                tris.Add(idx + 3);
                tris.Add(idx + 2);
            }

            var mesh = new Mesh();
            mesh.name = key;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<Vector2> BuildRoundedRectPoints(
            float width,
            float height,
            float radius,
            int cornerSegs
        )
        {
            var r = Mathf.Clamp(radius, 0.001f, Mathf.Min(width, height) * 0.45f);
            var hx = width * 0.5f - r;
            var hz = height * 0.5f - r;
            var segs = Mathf.Max(1, cornerSegs);
            var pts = new List<Vector2>((segs + 1) * 4);

            Vector2[] centers =
            {
                new Vector2(hx, hz),
                new Vector2(-hx, hz),
                new Vector2(-hx, -hz),
                new Vector2(hx, -hz),
            };
            float[] startAngles = { 0f, 90f, 180f, 270f };

            for (var c = 0; c < 4; c++)
            {
                for (var s = 0; s <= segs; s++)
                {
                    var deg = startAngles[c] + (90f * s / segs);
                    var rad = deg * Mathf.Deg2Rad;
                    pts.Add(centers[c] + new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r));
                }
            }

            return pts;
        }

        private static void AddFlatTri(
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 a,
            Vector3 b,
            Vector3 c
        )
        {
            var start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            uvs.Add(new Vector2(0.5f, 1f));
            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);
        }
    }
}
