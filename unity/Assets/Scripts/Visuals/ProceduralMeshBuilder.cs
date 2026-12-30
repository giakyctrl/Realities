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
            mesh.UploadMeshData(true);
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
            mesh.UploadMeshData(true);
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
            mesh.UploadMeshData(true);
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
            mesh.UploadMeshData(true);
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

        public static Mesh GetCylinderDiscMesh(float radius, float height, int segments = 48)
        {
            var segs = Mathf.Max(12, segments);
            var key = "CylDisc_" + radius.ToString("F3") + "_" + height.ToString("F3") + "_" + segs;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var hy = height * 0.5f;
            var verts = new List<Vector3>((segs + 1) * 4 + 2);
            var uvs = new List<Vector2>((segs + 1) * 4 + 2);
            var tris = new List<int>(segs * 12);

            // Top cap (+Y) with exact planar UVs matching vorton_toypad_surface.png:
            // u = 0.5 + x/(2*r), v = 0.5 + z/(2*r)
            var topCenter = verts.Count;
            verts.Add(new Vector3(0f, hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < segs; i++)
            {
                var ang = (i / (float)segs) * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, hy, pz));
                uvs.Add(new Vector2(0.5f + px / (2f * radius), 0.5f + pz / (2f * radius)));
            }

            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + next);
                tris.Add(topCenter + 1 + i);
            }

            // Bottom cap (-Y)
            var botCenter = verts.Count;
            verts.Add(new Vector3(0f, -hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < segs; i++)
            {
                var ang = (i / (float)segs) * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, -hy, pz));
                uvs.Add(new Vector2(0.5f + px / (2f * radius), 0.5f - pz / (2f * radius)));
            }

            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + next);
            }

            // Cylindrical side wall
            var sideStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, -hy, pz));
                uvs.Add(new Vector2(u * 4f, 0f));
                verts.Add(new Vector3(px, hy, pz));
                uvs.Add(new Vector2(u * 4f, 1f));
            }

            for (var i = 0; i < segs; i++)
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
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetAnnularRingMesh(
            float innerRadius,
            float outerRadius,
            float height,
            int segments = 48
        )
        {
            var segs = Mathf.Max(12, segments);
            var rIn = Mathf.Max(0.001f, Mathf.Min(innerRadius, outerRadius - 0.002f));
            var rOut = Mathf.Max(rIn + 0.002f, outerRadius);
            var key =
                "Ring_"
                + rIn.ToString("F3")
                + "_"
                + rOut.ToString("F3")
                + "_"
                + height.ToString("F3")
                + "_"
                + segs;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var hy = height * 0.5f;
            var verts = new List<Vector3>((segs + 1) * 8);
            var uvs = new List<Vector2>((segs + 1) * 8);
            var tris = new List<int>(segs * 24);

            // Top annular strip (+Y)
            var topStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var c = Mathf.Cos(ang);
                var s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * rIn, hy, s * rIn));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(c * rOut, hy, s * rOut));
                uvs.Add(new Vector2(u, 1f));
            }

            for (var i = 0; i < segs; i++)
            {
                var idx = topStart + i * 2;
                tris.Add(idx);
                tris.Add(idx + 3);
                tris.Add(idx + 1);
                tris.Add(idx);
                tris.Add(idx + 2);
                tris.Add(idx + 3);
            }

            // Bottom annular strip (-Y)
            var botStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var c = Mathf.Cos(ang);
                var s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * rIn, -hy, s * rIn));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(c * rOut, -hy, s * rOut));
                uvs.Add(new Vector2(u, 1f));
            }

            for (var i = 0; i < segs; i++)
            {
                var idx = botStart + i * 2;
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 3);
                tris.Add(idx);
                tris.Add(idx + 3);
                tris.Add(idx + 2);
            }

            // Outer wall
            var outStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var c = Mathf.Cos(ang);
                var s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * rOut, -hy, s * rOut));
                uvs.Add(new Vector2(u * 2f, 0f));
                verts.Add(new Vector3(c * rOut, hy, s * rOut));
                uvs.Add(new Vector2(u * 2f, 1f));
            }

            for (var i = 0; i < segs; i++)
            {
                var idx = outStart + i * 2;
                tris.Add(idx);
                tris.Add(idx + 1);
                tris.Add(idx + 2);
                tris.Add(idx + 1);
                tris.Add(idx + 3);
                tris.Add(idx + 2);
            }

            // Inner wall (facing inward)
            var inStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var c = Mathf.Cos(ang);
                var s = Mathf.Sin(ang);
                verts.Add(new Vector3(c * rIn, -hy, s * rIn));
                uvs.Add(new Vector2(u * 2f, 0f));
                verts.Add(new Vector3(c * rIn, hy, s * rIn));
                uvs.Add(new Vector2(u * 2f, 1f));
            }

            for (var i = 0; i < segs; i++)
            {
                var idx = inStart + i * 2;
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

        public static Mesh GetLegoStudMesh(
            float radius = 0.015f,
            float height = 0.010f,
            int segments = 12
        )
        {
            var segs = Mathf.Max(8, segments);
            var key =
                "LegoStud_" + radius.ToString("F3") + "_" + height.ToString("F3") + "_" + segs;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mesh = GetCylinderDiscMesh(radius, height, segs);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetLegoBrickMesh(
            int studsX,
            int studsZ,
            float heightUnits = 3f,
            float pitch = 0.044f
        )
        {
            var sxCount = Mathf.Max(1, studsX);
            var szCount = Mathf.Max(1, studsZ);
            var key =
                "LegoBrick_"
                + sxCount
                + "x"
                + szCount
                + "_"
                + heightUnits.ToString("F1")
                + "_"
                + pitch.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var bodyW = sxCount * pitch - 0.002f;
            var bodyD = szCount * pitch - 0.002f;
            var bodyH = heightUnits * (pitch * 0.40f);
            var studR = pitch * 0.30f;
            var studH = pitch * 0.22f;

            var bodyMesh = BuildExtrudedRoundedRectMesh(
                key + "_Body",
                bodyW,
                bodyD,
                bodyH,
                pitch * 0.08f,
                1
            );
            var studMesh = GetCylinderDiscMesh(studR, studH, 10);

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AppendMeshTranslated(bodyMesh, Vector3.zero, verts, uvs, tris);

            var startX = -(sxCount - 1) * 0.5f * pitch;
            var startZ = -(szCount - 1) * 0.5f * pitch;
            var studY = bodyH * 0.5f + studH * 0.5f;
            for (var ix = 0; ix < sxCount; ix++)
            {
                for (var iz = 0; iz < szCount; iz++)
                {
                    var offset = new Vector3(startX + ix * pitch, studY, startZ + iz * pitch);
                    AppendMeshTranslated(studMesh, offset, verts, uvs, tris);
                }
            }

            Object.Destroy(bodyMesh);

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

        public static Mesh GetKeystoneTriangleMesh(float radius, float height)
        {
            var key = "KeystoneTri_" + radius.ToString("F3") + "_" + height.ToString("F3");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var hy = height * 0.5f;
            var topPts = new Vector3[3];
            var botPts = new Vector3[3];
            for (var i = 0; i < 3; i++)
            {
                var ang = Mathf.Deg2Rad * (90f + i * 120f);
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                topPts[i] = new Vector3(px * 0.88f, hy, pz * 0.88f);
                botPts[i] = new Vector3(px, -hy, pz);
            }

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AddFlatTri(verts, uvs, tris, topPts[0], topPts[2], topPts[1]);
            AddFlatTri(verts, uvs, tris, botPts[0], botPts[1], botPts[2]);

            for (var i = 0; i < 3; i++)
            {
                var next = (i + 1) % 3;
                AddFlatTri(verts, uvs, tris, botPts[i], topPts[i], botPts[next]);
                AddFlatTri(verts, uvs, tris, botPts[next], topPts[i], topPts[next]);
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

        public static Mesh GetToothMesh(float scale = 1f)
        {
            var key = "HorrorTooth_" + scale.ToString("F2");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var s = scale;
            const int rings = 5;
            const int segs = 8;
            var verts = new List<Vector3>(rings * (segs + 1) + 2);
            var uvs = new List<Vector2>(rings * (segs + 1) + 2);
            var tris = new List<int>(rings * segs * 6);

            Vector3[] centers =
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0.002f * s, 0.011f * s, 0f),
                new Vector3(0.006f * s, 0.022f * s, 0f),
                new Vector3(0.012f * s, 0.032f * s, 0f),
                new Vector3(0.019f * s, 0.040f * s, 0f),
            };
            float[] radii = { 0.010f * s, 0.0095f * s, 0.0072f * s, 0.0040f * s, 0.0010f * s };

            for (var r = 0; r < rings; r++)
            {
                var v = r / (float)(rings - 1);
                for (var i = 0; i <= segs; i++)
                {
                    var u = i / (float)segs;
                    var ang = u * Mathf.PI * 2f;
                    var x = centers[r].x + Mathf.Cos(ang) * radii[r];
                    var z = centers[r].z + Mathf.Sin(ang) * radii[r] * 0.85f;
                    verts.Add(new Vector3(x, centers[r].y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            var stride = segs + 1;
            for (var r = 0; r < rings - 1; r++)
            {
                for (var i = 0; i < segs; i++)
                {
                    var a = r * stride + i;
                    var b = a + 1;
                    var c = (r + 1) * stride + i;
                    var d = c + 1;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(d);
                }
            }

            // Cap base
            var baseCenter = verts.Count;
            verts.Add(centers[0]);
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < segs; i++)
            {
                tris.Add(baseCenter);
                tris.Add(i);
                tris.Add(i + 1);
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

        public static Mesh GetBoneCounterMesh(float scale = 1f)
        {
            var key = "BoneCounter_" + scale.ToString("F2");
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var s = scale;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            var shaft = BuildExtrudedRoundedRectMesh(
                key + "_Shaft",
                0.056f * s,
                0.014f * s,
                0.011f * s,
                0.004f * s,
                1
            );
            var knob = GetCylinderDiscMesh(0.011f * s, 0.012f * s, 8);

            AppendMeshTranslated(shaft, Vector3.zero, verts, uvs, tris);
            AppendMeshTranslated(knob, new Vector3(-0.028f * s, 0f, -0.006f * s), verts, uvs, tris);
            AppendMeshTranslated(knob, new Vector3(-0.028f * s, 0f, 0.006f * s), verts, uvs, tris);
            AppendMeshTranslated(knob, new Vector3(0.028f * s, 0f, -0.006f * s), verts, uvs, tris);
            AppendMeshTranslated(knob, new Vector3(0.028f * s, 0f, 0.006f * s), verts, uvs, tris);

            Object.Destroy(shaft);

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

        public static Mesh GetJaggedRockMesh(float radius, float height, int seed)
        {
            var key =
                "JaggedRock_" + radius.ToString("F2") + "_" + height.ToString("F2") + "_" + seed;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            const int segs = 10;
            var prevState = Random.state;
            Random.InitState(seed);

            var topRing = new Vector3[segs];
            var midRing = new Vector3[segs];
            var botTip = new Vector3(
                Random.Range(-0.18f, 0.18f) * radius,
                -height,
                Random.Range(-0.18f, 0.18f) * radius
            );

            for (var i = 0; i < segs; i++)
            {
                var ang = (i / (float)segs) * Mathf.PI * 2f + Random.Range(-0.12f, 0.12f);
                var rt = radius * Random.Range(0.76f, 1.08f);
                var rm = radius * Random.Range(0.58f, 0.92f);
                topRing[i] = new Vector3(Mathf.Cos(ang) * rt, 0f, Mathf.Sin(ang) * rt);
                midRing[i] = new Vector3(
                    Mathf.Cos(ang) * rm,
                    -height * Random.Range(0.32f, 0.54f),
                    Mathf.Sin(ang) * rm
                );
            }

            Random.state = prevState;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            var topCenter = Vector3.zero;

            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                AddFlatTri(verts, uvs, tris, topCenter, topRing[next], topRing[i]);
                AddFlatTri(verts, uvs, tris, topRing[i], topRing[next], midRing[next]);
                AddFlatTri(verts, uvs, tris, topRing[i], midRing[next], midRing[i]);
                AddFlatTri(verts, uvs, tris, midRing[i], midRing[next], botTip);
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

        public static Mesh GetCornerStudsQuadMesh(
            float halfX,
            float halfZ,
            float studRadius,
            float studHeight,
            int segments = 10
        )
        {
            var segs = Mathf.Max(8, segments);
            var key =
                "CornerStuds_"
                + halfX.ToString("F3")
                + "_"
                + halfZ.ToString("F3")
                + "_"
                + studRadius.ToString("F3")
                + "_"
                + studHeight.ToString("F3")
                + "_"
                + segs;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var studMesh = GetCylinderDiscMesh(studRadius, studHeight, segs);
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            AppendMeshTranslated(studMesh, new Vector3(-halfX, 0f, -halfZ), verts, uvs, tris);
            AppendMeshTranslated(studMesh, new Vector3(-halfX, 0f, halfZ), verts, uvs, tris);
            AppendMeshTranslated(studMesh, new Vector3(halfX, 0f, -halfZ), verts, uvs, tris);
            AppendMeshTranslated(studMesh, new Vector3(halfX, 0f, halfZ), verts, uvs, tris);

            var mesh = new Mesh();
            mesh.name = key;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            Cache[key] = mesh;
            return mesh;
        }

        public static Mesh GetVfxCylinderRingMesh(int segments = 20)
        {
            var segs = Mathf.Max(12, segments);
            var key = "VfxCylinder_" + segs;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            const float radius = 0.5f;
            const float hy = 1.0f;
            var verts = new List<Vector3>((segs + 1) * 4 + 2);
            var uvs = new List<Vector2>((segs + 1) * 4 + 2);
            var tris = new List<int>(segs * 12);

            var topCenter = verts.Count;
            verts.Add(new Vector3(0f, hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < segs; i++)
            {
                var ang = (i / (float)segs) * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, hy, pz));
                uvs.Add(new Vector2(0.5f + px, 0.5f + pz));
            }

            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                tris.Add(topCenter);
                tris.Add(topCenter + 1 + next);
                tris.Add(topCenter + 1 + i);
            }

            var botCenter = verts.Count;
            verts.Add(new Vector3(0f, -hy, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (var i = 0; i < segs; i++)
            {
                var ang = (i / (float)segs) * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, -hy, pz));
                uvs.Add(new Vector2(0.5f + px, 0.5f - pz));
            }

            for (var i = 0; i < segs; i++)
            {
                var next = (i + 1) % segs;
                tris.Add(botCenter);
                tris.Add(botCenter + 1 + i);
                tris.Add(botCenter + 1 + next);
            }

            var sideStart = verts.Count;
            for (var i = 0; i <= segs; i++)
            {
                var u = i / (float)segs;
                var ang = u * Mathf.PI * 2f;
                var px = Mathf.Cos(ang) * radius;
                var pz = Mathf.Sin(ang) * radius;
                verts.Add(new Vector3(px, -hy, pz));
                uvs.Add(new Vector2(u, 0f));
                verts.Add(new Vector3(px, hy, pz));
                uvs.Add(new Vector2(u, 1f));
            }

            for (var i = 0; i < segs; i++)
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
            mesh.UploadMeshData(true);
            Cache[key] = mesh;
            return mesh;
        }

        private static void AppendMeshTranslated(
            Mesh src,
            Vector3 offset,
            List<Vector3> verts,
            List<Vector2> uvs,
            List<int> tris
        )
        {
            var baseIdx = verts.Count;
            var sv = src.vertices;
            var su = src.uv;
            var st = src.triangles;
            for (var i = 0; i < sv.Length; i++)
            {
                verts.Add(sv[i] + offset);
                uvs.Add(i < su.Length ? su[i] : Vector2.zero);
            }

            for (var i = 0; i < st.Length; i++)
            {
                tris.Add(baseIdx + st[i]);
            }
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
