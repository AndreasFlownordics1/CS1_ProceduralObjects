using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// Surfaces are props with one of the game's road shaders, and that shader moves their points. Draws some the way the old mod does, one
    /// by one, and then joined to one mesh with a curve of our own that moves nothing. Both pictures have to be the same.
    /// </summary>
    public static class SurfaceTest
    {
        public static void Run()
        {
            string report;
            int code = 0;
            try { report = Test(out code); } catch (Exception e) { report = "EXCEPTION " + e; code = 4; }
            File.WriteAllText("test.txt", report);
            EditorApplication.Exit(code);
        }

        private class Piece { public Vector3[] Points; public Vector3 Place; public Quaternion Turn; }

        private static string Test(out int code)
        {
            code = 0;
            Stage stage = new Stage();
            string r = "";
            // As in real packages: a square and a triangle far away that only makes the bounds larger.
            Mesh asset = new Mesh();
            asset.vertices = new Vector3[] { new Vector3(-8f, 0.1f, -3.608f), new Vector3(8f, 0.1f, -3.608f), new Vector3(8f, 0.1f, 3.608f), new Vector3(-8f, 0.1f, 3.608f), new Vector3(0f, 0f, 12f), new Vector3(0f, 0f, 12f), new Vector3(0f, 0f, 12f) };
            asset.uv = new Vector2[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero, Vector2.zero };
            asset.normals = new Vector3[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            Vector4 along = new Vector4(1f, 0f, 0f, -1f);
            asset.tangents = new Vector4[] { along, along, along, along, along, along, along };
            foreach (float green in new float[] { 0f, 1f })
            {
                Color[] colors = new Color[7];
                for (int i = 0; i < 7; i++) colors[i] = new Color(1f, green, 1f, 1f);
                asset.colors = colors;
                foreach (bool turned in new bool[] { false, true })
                {
                    asset.triangles = turned ? new int[] { 0, 2, 1, 0, 3, 2, 4, 5, 6 } : new int[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
                    r += One(stage, asset, "Custom/Net/RoadBridge", "green " + green + (turned ? " turned" : ""), ref code);
                }
            }
            asset.colors = null;
            asset.triangles = new int[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
            r += One(stage, asset, "Custom/Net/RoadBridge", "no colors", ref code);
            return r;
        }

        private static string One(Stage stage, Mesh asset, string shader, string name, ref int code)
        {
            System.Random random = new System.Random(3);
            List<Piece> pieces = new List<Piece>();
            Vector3[] own = asset.vertices;
            for (int i = 0; i < 60; i++)
            {
                Piece p = new Piece { Points = (Vector3[])own.Clone(), Place = new Vector3(Between(random, -60f, 60f), Between(random, 60f, 64f), Between(random, -60f, 60f)) };
                p.Turn = Quaternion.Euler(i % 4 == 0 ? Between(random, -50f, 50f) : 0f, Between(random, 0f, 360f), i % 7 == 0 ? Between(random, -50f, 50f) : 0f);
                if (i % 2 == 0) for (int k = 0; k < 4; k++) p.Points[k] += new Vector3(Between(random, -5f, 5f), Between(random, -1f, 1f), Between(random, -3f, 3f));
                pieces.Add(p);
            }
            Texture2D picture = Stage.Noise(new Color(0.1f, 0.2f, 0.6f), new Color(0.9f, 0.7f, 0.2f)), parts = Stage.Noise(new Color(0f, 0f, 0f), new Color(0.6f, 1f, 1f)), bump = Stage.Noise(new Color(0.4f, 0.4f, 0f), new Color(0.6f, 0.6f, 1f));
            Material material = new Material(stage.Named(shader)) { color = new Color(0.5f, 0.45f, 0.3f, 1f), mainTexture = picture };
            material.SetTexture("_APRMap", parts);
            material.SetTexture("_XYSMap", bump);

            stage.Camera.transform.position = new Vector3(0f, 140f, -110f);
            stage.Camera.transform.LookAt(new Vector3(0f, 60f, 0f));
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.position = new Vector3(0f, 55f, 0f);
            floor.transform.localScale = new Vector3(40f, 1f, 40f);
            floor.GetComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Legacy Shaders/Diffuse"));

            // What Graphics.DrawMesh draws stays there until the next frame, and in the editor there is none. Objects can be taken away again.
            GameObject old = new GameObject("One by one");
            foreach (Piece p in pieces)
            {
                Mesh m = UnityEngine.Object.Instantiate(asset);
                m.vertices = p.Points;
                Bounds seen = new Bounds(Seen(p.Points[0]), Vector3.zero);
                foreach (Vector3 v in p.Points) seen.Encapsulate(Seen(v));
                m.bounds = seen;
                GameObject one = new GameObject("One");
                one.transform.parent = old.transform;
                one.transform.position = p.Place;
                one.transform.rotation = p.Turn;
                one.AddComponent<MeshFilter>().sharedMesh = m;
                one.AddComponent<MeshRenderer>().sharedMaterial = new Material(material);
            }
            string file = "surface " + name;
            Color[] before = stage.Shoot(1280, 720, file + " old");
            UnityEngine.Object.DestroyImmediate(old);

            Vector3 middle = new Vector3(0f, 60f, 0f);
            Mesh joined = Join(asset, pieces, middle);
            Material shared = new Material(material);
            const float half = 512f;
            shared.SetMatrix("_LeftMatrix", Straight(-half, half));
            shared.SetMatrix("_RightMatrix", Straight(half, half));
            shared.SetVector("_MeshScale", new Vector4(0.5f / half, 0.5f / half, 1f, 1f));
            GameObject o = new GameObject("Joined");
            o.transform.position = middle;
            o.AddComponent<MeshFilter>().sharedMesh = joined;
            MeshRenderer renderer = o.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            Color[] after = stage.Shoot(1280, 720, file + " new");
            UnityEngine.Object.DestroyImmediate(o);
            Color[] empty = stage.Shoot(1280, 720, file + " none");
            UnityEngine.Object.DestroyImmediate(floor);
            int different, shown;
            Stage.Compare(before, empty, 0.004f, out shown);
            string line = name + ": " + Stage.Compare(before, after, 0.004f, out different) + ", surfaces cover " + shown + "\n";
            if (name.EndsWith("turned") ? shown > 60000 : shown < 100000 || different > shown / 500) code = 1;
            return line;
        }

        /// <summary>Where the game's road shader shows a point of a surface.</summary>
        private static Vector3 Seen(Vector3 v) { return new Vector3(v.x, v.y, v.z * (0.0025f * v.z * v.z - 2.25f)); }

        private static float Between(System.Random random, float a, float b) { return a + (float)random.NextDouble() * (b - a); }

        /// <summary>Evenly spaced points on a straight line, which the shader's curve follows without moving anything.</summary>
        public static Matrix4x4 Straight(float x, float half)
        {
            Matrix4x4 m = new Matrix4x4();
            m.SetColumn(0, new Vector4(x, 0f, -half, 0f));
            m.SetColumn(1, new Vector4(x, 0f, -half / 3f, 0f));
            m.SetColumn(2, new Vector4(x, 0f, half / 3f, 0f));
            m.SetColumn(3, new Vector4(x, 0f, half, 0f));
            return m;
        }

        private static Mesh Join(Mesh asset, List<Piece> pieces, Vector3 middle)
        {
            List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            List<Vector4> tangents = new List<Vector4>();
            List<Vector2> uvs = new List<Vector2>();
            List<Color32> colors = new List<Color32>();
            List<int> triangles = new List<int>();
            Vector3[] n = asset.normals;
            Vector4[] t = asset.tangents;
            Vector2[] uv = asset.uv;
            Color[] c = asset.colors;
            foreach (Piece p in pieces)
            {
                foreach (int i in asset.triangles) triangles.Add(points.Count + i);
                for (int i = 0; i < p.Points.Length; i++)
                {
                    Vector3 v = p.Points[i];
                    float z = v.z, way = z * 0.05f + 0.5f, back = 1f - way;
                    points.Add(p.Turn * Seen(v) + p.Place - middle);
                    normals.Add(p.Turn * new Vector3(-n[i].x, n[i].y, -n[i].z));
                    Vector3 d = p.Turn * new Vector3(-t[i].x, t[i].y, -t[i].z);
                    tangents.Add(new Vector4(d.x, d.y, d.z, t[i].w));
                    float curve = 3f * back * back * way * 0.5f + 3f * back * way * way * 1.5f + way * way * way * 2f;
                    float green = c.Length > 0 ? c[i].g : 1f;
                    uvs.Add(new Vector2(uv[i].x, Mathf.LerpUnclamped(uv[i].y, curve, green)));
                    colors.Add(new Color32(255, 0, 255, 255));
                }
            }
            Mesh m = new Mesh();
            m.SetVertices(points);
            m.SetNormals(normals);
            m.SetTangents(tangents);
            m.SetUVs(0, uvs);
            m.SetColors(colors);
            m.SetTriangles(triangles, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
