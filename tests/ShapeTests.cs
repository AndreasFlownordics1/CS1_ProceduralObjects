using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The shapes of objects, worked out from what a city has stored.</summary>
    internal static class ShapeTests
    {
        public static void Run(string root)
        {
            OurOwn(root);
            Repeating();
            FromTheCity();
            Light();
            ChangedAssets();
            Bending();
            FarPoints();
            Stretching();
            Shining();
            Sloping();
            Meeting();
        }

        /// <summary>A fence and a house on a hill.</summary>
        private static void Sloping()
        {
            // 1 m up for each 10 m to the east, and a ditch to the north.
            Func<Vector3, float> hill = delegate(Vector3 p) { return 50f + p.x * 0.1f - (p.z > 20f ? 3f : 0f); };
            Quaternion around = Movement.About(Vector3.up, 90f), over = Movement.About(Vector3.forward, 90f);
            Form fence = new Form { Points = new Vector3[] { new Vector3(-8f, 0f, 0f), new Vector3(8f, 0f, 0f), new Vector3(8f, 2f, 0f), new Vector3(0f, 1f, 0.1f) }, Triangles = new int[] { 0, 1, 2 } };
            Vector3 at = new Vector3(10f, 51f, 0f);
            Slope s = new Slope(at, Quaternion.identity, hill);
            Form here = s.Follow(fence, 1f);
            Check(Near(here.Points[0], new Vector3(-8f, -0.8f, 0f)) && Near(here.Points[1], new Vector3(8f, 0.8f, 0f)) && Near(here.Points[2], new Vector3(8f, 2.8f, 0f)) && Near(here.Points[3], new Vector3(0f, 1f, 0.1f)) && fence.Points[0].y == 0f, "a fence goes up and down with a hill: " + here.Points[0] + " " + here.Points[2]);
            Check(new Slope(at, around, hill).Follow(fence, 1f) == fence, "along the hill it is the same as on flat ground");
            here = new Slope(at, over, hill).Follow(fence, 1f);
            // Its own x points up now, and its own y to the west.
            Check(Near(here.Points[0], new Vector3(-8f, 0f, 0f)) && Near(here.Points[2], new Vector3(8f - 0.2f, 2f, 0f)), "one that lies on its end still goes up and down, and not to the side: " + here.Points[2]);
            Check(new Slope(at + Vector3.up * 0.4f, Quaternion.identity, hill).Follow(fence, 1f) != fence && new Slope(at + Vector3.up * 0.6f, Quaternion.identity, hill).Follow(fence, 1f) == fence, "on a wall it is straight");
            Check(new Slope(at - Vector3.up * 5f, Quaternion.identity, hill).Follow(fence, 1f) != fence, "one that is sunk into the ground still follows it");
            here = s.Follow(fence, 0.5f);
            Check(Near(here.Points[2], new Vector3(8f, 3f + 0.4f, 0f)), "half as large, the game makes it three quarters as high: " + here.Points[2] * 0.5f);
            Check(Near(s.Rise(new Vector3(5f, 9f, 9f)), new Vector3(0f, 0.5f, 0f)), "how much one point goes up: " + s.Rise(new Vector3(5f, 9f, 9f)));
            Quaternion leaning = Movement.About(new Vector3(0.6f, 0f, 0.8f), 40f);
            Slope lean = new Slope(at, leaning, hill);
            Vector3[] seen = lean.Rise(fence.Points);
            Check(!Near(seen[2], fence.Points[2]) && Near(lean.Flat(seen[0]), fence.Points[0]) && Near(lean.Flat(seen[2]), fence.Points[2]) && Near(lean.Flat(seen[3]), fence.Points[3]), "and back again, also when it leans: " + seen[2] + " " + lean.Flat(seen[2]));
            Slope none = new Slope();
            Check(none.Rise(fence.Points) == fence.Points && none.Flat(at) == at && none.Follow(fence, 1f) == fence, "where nothing is said about the ground, nothing is changed");

            Vector4 low, high;
            s.Corners(new Bounds(new Vector3(0f, 1f, 0f), new Vector3(16f, 2f, 1f)), out low, out high);
            Check(Mathf.Abs(low.x + 0.8f) + Mathf.Abs(low.y - 0.8f) + Mathf.Abs(low.z + 0.8f) + Mathf.Abs(high.w - 0.8f) < 0.0001f, "and so does the frame around it: " + low + " " + high);
            new Slope(at + Vector3.up * 3f, Quaternion.identity, hill).Corners(new Bounds(Vector3.zero, Vector3.one * 9f), out low, out high);
            Check(low == Vector4.zero && high == Vector4.zero, "but not up on a wall");

            // The game puts a house on the highest ground below it. The points are the four corners of the floor, and those of the foundation.
            Form house = new Form { Points = new Vector3[8], Picture = new Vector2[8], Triangles = new int[] { 0, 1, 5 } };
            for (int i = 0; i < 8; i++)
            {
                house.Points[i] = new Vector3((i & 1) == 0 ? -10f : 10f, i < 4 ? 0f : -1f, (i & 2) == 0 ? -5f : 5f);
                house.Picture[i] = new Vector2(i, house.Points[i].y * 0.25f);
            }
            at = new Vector3(30f, 54f, 0f);
            here = new Slope(at, Quaternion.identity, hill).Found(house, house);
            // The lowest ground is 2 m down, and the game goes one meter more.
            Check(here != house && here.Points[0].y == 0f && here.Points[4].y == -3f && here.Points[5].y == -3f && here.Picture[4].y == -0.75f && here.Picture[1].y == 0f && house.Points[4].y == -1f && house.Picture[4].y == -0.25f, "the foundation of a house reaches the ground on a slope: " + here.Points[4] + " " + here.Picture[4]);
            Check(new Slope(new Vector3(30f, 53f, 0f), around, delegate(Vector3 p) { return 52.5f; }).Found(house, house) == house, "nothing is changed where it does already");
            Check(new Slope(at + Vector3.up * 0.9f, Quaternion.identity, hill).Found(house, house).Points[4].y == -4f, "it is still there when the house is a little higher");
            Check(new Slope(at + Vector3.up * 5f, Quaternion.identity, hill).Found(house, house) == house && new Slope(at, over, hill).Found(house, house) == house, "but not up in the air, and not when it lies on its side");
            Form large = house.Copy();
            large.Points = Array.ConvertAll<Vector3, Vector3>(house.Points, delegate(Vector3 p) { return p * 2f; });
            here = new Slope(at, Quaternion.identity, hill).Found(large, house);
            Check(here.Points[4].y == -4f && here.Picture[4].y == -0.5f && here.Points[2].y == 0f, "one that is twice as large has a foundation twice as deep: " + here.Points[4] + " " + here.Picture[4]);
            Form painted = house.Copy();
            painted.Colors = new Color32[8];
            painted.Colors[4].a = 255;
            painted.Colors[5].a = 51;
            here = new Slope(at, Quaternion.identity, hill).Found(painted, painted);
            Check(here.Points[4].y == -3f && Mathf.Abs(here.Points[5].y + 1.4f) < 0.0001f && here.Points[6].y == -1f, "the colors of its points say how much they go along: " + here.Points[5].y);
            Check(new Slope(at, Quaternion.identity, hill).Found(fence, house) == fence, "one with other points than its asset is left alone");
            Bounds box = new Bounds(new Vector3(1f, 0f, 0f), new Vector3(4f, 2f, 6f));
            List<Vector3> places = new List<Vector3>();
            for (int i = 0; i < Slope.Places; i++) places.Add(Slope.Place(i, box, at, Quaternion.identity));
            Check(places[0] == at && Near(places[1], at + new Vector3(-1f, 0f, -3f)) && Near(places[5], at + new Vector3(1f, 0f, 0f)) && Near(places[9], at + new Vector3(3f, 0f, 3f)), "the ground is looked at below its middle, its corners and between them");
        }

        /// <summary>What the mouse points at on a hill, and what it goes on holding.</summary>
        private static void Meeting()
        {
            // A ridge of 10 m, 20 m in front of the camera, and flat ground behind it.
            Func<Vector3, float> ridge = delegate(Vector3 p) { return Math.Max(0f, 10f - Math.Abs(p.z - 20f)); };
            Vector3 eye = new Vector3(0f, 15f, 0f), at;
            Check(Relief.Meet(To(eye, new Vector3(0f, 5f, 15f)), ridge, out at) && Near(at, new Vector3(0f, 5f, 15f)), "the mouse points at the near side of a hill: " + at);
            Check(Relief.Meet(To(eye, new Vector3(3f, 0f, 60f)), ridge, out at) && Near(at, new Vector3(3f, 0f, 60f)), "over the top it points at what is behind: " + at);
            Check(!Relief.Meet(new Ray(eye, new Vector3(0f, 0.1f, 1f)), ridge, out at), "and not at anything in the sky");
            Vector3 low = new Vector3(0f, 1.7f, 0f);
            Check(Relief.Meet(To(low, new Vector3(900f, 0f, 0f)), ridge, out at) && Vector3.Distance(at, new Vector3(900f, 0f, 0f)) < 0.5f, "far away it is found too, by somebody who stands on the ground: " + at);

            // Only the top of a tower behind the ridge can be seen. It is held 9 m up.
            Func<Vector3, float> held = delegate(Vector3 p) { return ridge(p) + 9f; };
            Vector3 top = new Vector3(0f, 9f, 40f), from = new Vector3(0f, 13f, 0f);
            float far = Vector3.Distance(from, top);
            Check(Relief.Meet(To(from, top), held, out at) && at.z < 20f, "the hill is in front of a tower: " + at);
            Check(Relief.Near(To(from, top), held, ref far, out at) && Near(at, top) && Mathf.Abs(far - Vector3.Distance(from, top)) < 0.01f, "the tower is still where it was: " + at);
            for (int i = 1; i <= 10; i++) if (!Relief.Near(To(from, top + new Vector3(i, 0f, i)), held, ref far, out at)) break;
            Check(Near(at, top + new Vector3(10f, 0f, 10f)), "and goes on from there with the mouse: " + at);

            // The camera is below the place that is held.
            Func<Vector3, float> flat = delegate { return 30f; };
            top = new Vector3(0f, 30f, 50f);
            far = Vector3.Distance(from, top);
            Check(Relief.Near(To(from, top + Vector3.forward * 5f), flat, ref far, out at) && Near(at, top + Vector3.forward * 5f), "something high can be held from below: " + at);
            Check(!Relief.Near(new Ray(from, Vector3.forward), flat, ref far, out at) && far > 50f, "and stays when the mouse points past it");
        }

        private static Ray To(Vector3 from, Vector3 to) { return new Ray(from, to - from); }

        /// <summary>What a wheel turns around has to go along when the wheel is made larger.</summary>
        private static void Stretching()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            StoredObject o = new StoredObject { Asset = "Wheel", Form = StoredObject.AssetForm };
            Vector3 times, plus;
            Shaping.Stretched(o, cube, out times, out plus);
            Check(times == Vector3.one && plus == Vector3.zero, "a thing with the shape of its asset is not stretched");
            o.Form = StoredObject.OwnForm;
            o.Points = Points(cube, delegate(Vector3 p) { return new Vector3(p.x * 3f + 1f, p.y * -0.5f, p.z - 2f); });
            Shaping.Stretched(o, cube, out times, out plus);
            Check(Near(times, new Vector3(3f, -0.5f, 1f)) && Near(plus, new Vector3(1f, 0f, -2f)), "longer, mirrored and moved: " + times + " " + plus);
            o.Scale = 2f;
            Shaping.Stretched(o, cube, out times, out plus);
            Check(Near(times, new Vector3(6f, -1f, 2f)) && Near(plus, new Vector3(2f, 0f, -4f)), "and twice as large");
            o.Scale = 1f;
            float middle = 0f;
            foreach (Vector3 p in cube.Points) middle += p.y / cube.Points.Length;
            o.Points = Points(cube, delegate(Vector3 p) { return new Vector3(p.x, 5f, p.z); });
            Shaping.Stretched(o, cube, out times, out plus);
            Check(times == Vector3.one && Near(plus, new Vector3(0f, 5f - middle, 0f)), "what was in the middle of one that has been pressed flat still is: " + times + " " + plus + ", " + middle);
            o.Points = new float[9];
            Shaping.Stretched(o, cube, out times, out plus);
            Check(times == Vector3.one && plus == Vector3.zero, "and so does one with other points than its asset");
        }

        private static float[] Points(Form f, Converter<Vector3, Vector3> how)
        {
            List<float> all = new List<float>();
            foreach (Vector3 p in f.Points) { Vector3 q = how(p); all.Add(q.x); all.Add(q.y); all.Add(q.z); }
            return all.ToArray();
        }

        private static void Shining()
        {
            Shine always = new Shine(1000f, Vector4.zero), dark = new Shine(0.4f, Vector4.zero), blinks = new Shine(1000f, new Vector4(0.49f, 0.5f, 0.99f, 1f)), both = new Shine(0.4f, new Vector4(0f, 6f, 4f, 10f));
            Check(!always.Changes && always.At(1f, 3f) == 1f && always.At(0f, 0f) == 1f, "most signs always shine");
            Check(dark.Changes && dark.At(1f, 0f) == 0f && dark.At(0f, 0f) == 1f && Mathf.Abs(dark.At(0.4f, 0f) - 0.5f) < 0.001f && dark.At(0.45f, 0f) == 0f && dark.At(0.35f, 0f) == 1f, "some only do when it gets dark");
            int on = 0, off = 0;
            for (int i = 0; i < 1000; i++) { float now = blinks.At(1f, i * 0.01f); if (now > 0.99f) on++; else if (now < 0.01f) off++; }
            Check(blinks.Changes && Math.Abs(on - 500) < 25 && Math.Abs(off - 490) < 25 && Mathf.Abs(blinks.At(0.3f, 0.2f) - blinks.At(0.3f, 7.2f)) < 0.001f, "some go on and off each second: " + on + " on and " + off + " off");
            float most = 0f, least = 1f;
            for (int i = 0; i < 100; i++) { float now = both.At(0f, i * 0.1f); most = Mathf.Max(most, now); least = Mathf.Min(least, now); if (both.At(1f, i * 0.1f) != 0f) least = -1f; }
            Check(most > 0.99f && least >= 0f && least < 0.2f, "and some do both: from " + least + " to " + most);
        }

        /// <summary>Points that are only there to make the box of an asset larger do not count.</summary>
        private static void FarPoints()
        {
            Form f = new Form
            {
                Points = new Vector3[] { new Vector3(8f, 0f, 4f), new Vector3(-8f, 0f, 4f), new Vector3(8f, 0f, -4f), new Vector3(-8f, 0f, -4f), new Vector3(12f, -7f, -7f), new Vector3(-13f, 8f, 7f), new Vector3(12f, -7f, -7f) },
                Triangles = new int[] { 0, 2, 1, 1, 2, 3, 4, 5, 6 }
            };
            bool[] real = f.Real();
            Check(real != null && real[0] && real[3] && !real[4] && !real[5] && !real[6], "far points without a side are found");
            Form seen = f.Seen(real);
            Check(seen.Triangles.Length == 6 && seen.Points.Length == 7 && seen.Points[4] == f.Points[0] && f.Points[4].x == 12f, "and left out, without a change to the shape itself");
            Check(Shapes.Make(Shapes.Cube).Real() == null && f.Seen(null) == f, "a cube has none");
            Form tiny = new Form { Points = System.Array.ConvertAll<Vector3, Vector3>(Shapes.Make(Shapes.Cube).Points, delegate(Vector3 p) { return p * 0.0005f; }), Triangles = Shapes.Make(Shapes.Cube).Triangles };
            Check(tiny.Real() == null, "nor does something tiny");
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }
        private static bool Near(Vector3 a, Vector3 b) { return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y) + Mathf.Abs(a.z - b.z) < 0.0001f; }

        /// <summary>The cube and the square against the measurements of the old ones.</summary>
        private static void OurOwn(string root)
        {
            string all = File.ReadAllText(Path.Combine(root, "research/measurements/cube-and-square.json"));
            foreach (string shape in new string[] { Shapes.Cube, Shapes.Square })
            {
                string own = all.Substring(all.IndexOf("\"" + shape + "\""));
                List<float[]> corners = Rows(own, "corner"), picture = Rows(own, "picture"), triangles = Rows(own, "triangles");
                Form f = Shapes.Make(shape);
                bool points = f.Points.Length == corners.Count, places = f.Picture.Length == picture.Count, sides = f.Triangles.Length == triangles.Count * 3;
                for (int i = 0; points && i < corners.Count; i++) points = Near(f.Points[i], new Vector3(corners[i][0], corners[i][1], corners[i][2]));
                for (int i = 0; places && i < picture.Count; i++) places = Near(f.Picture[i], new Vector3(picture[i][0], picture[i][1], 0f));
                for (int i = 0; sides && i < f.Triangles.Length; i++) sides = f.Triangles[i] == (int)triangles[i / 3][i % 3];
                Check(points, shape + ": the corners are where they were");
                Check(places, shape + ": the picture lies as it did");
                Check(sides, shape + ": the triangles are the same");
                bool light = true;
                Vector3[] even = Shaping.Even(f.Points, f.Triangles);
                for (int i = 0; i < even.Length; i++) light &= Near(even[i], f.Normals[i]) && Mathf.Abs(Vector3.Dot(f.Tangents[i], f.Normals[i])) < 0.0001f;
                Check(light, shape + ": every side faces out");
            }
            Check(Shapes.Known("1094334744.Cube_Data") == Shapes.Cube && Shapes.Known("NativeSquare_Procedural.Square_Data") == Shapes.Square && Shapes.Known("1.Cube_Data") == null, "the names of the cube and the square");
        }

        private static List<float[]> Rows(string json, string name)
        {
            int at = json.IndexOf('[', json.IndexOf("\"" + name + "\"")), depth = 0, end = at;
            do { if (json[end] == '[') depth++; else if (json[end] == ']') depth--; end++; } while (depth > 0);
            List<float[]> rows = new List<float[]>();
            foreach (Match m in Regex.Matches(json.Substring(at + 1, end - at - 2), @"\[([^\]]*)\]"))
            {
                string[] parts = m.Groups[1].Value.Split(',');
                float[] row = new float[parts.Length];
                for (int i = 0; i < row.Length; i++) row[i] = float.Parse(parts[i].Trim(), CultureInfo.InvariantCulture);
                rows.Add(row);
            }
            return rows;
        }

        private static void Repeating()
        {
            foreach (string shape in new string[] { Shapes.Cube, Shapes.Square })
            {
                Form f = Shapes.Make(shape);
                Vector2[] eight = Shapes.Repeat(shape, f.Points, 0), four = Shapes.Repeat(shape, f.Points, 4);
                bool usual = true, twice = true, corner = true;
                for (int i = 0; i < eight.Length; i++)
                {
                    twice &= Near(four[i], eight[i] * 2f);
                    // A side of 8 m has the picture once, and the thin edges of the square nearly nothing of it.
                    usual &= eight[i].x >= 0f && eight[i].x <= 1.0001f && eight[i].y >= 0f && eight[i].y <= 1.0001f;
                }
                for (int t = 0; t < f.Triangles.Length; t += 3)
                {
                    // Every triangle covers as much of the picture as it covers of the world.
                    Vector3 a = f.Points[f.Triangles[t]], b = f.Points[f.Triangles[t + 1]], c = f.Points[f.Triangles[t + 2]];
                    Vector2 ua = eight[f.Triangles[t]], ub = eight[f.Triangles[t + 1]], uc = eight[f.Triangles[t + 2]];
                    float world = Vector3.Cross(b - a, c - a).magnitude, seen = Math.Abs((ub.x - ua.x) * (uc.y - ua.y) - (ub.y - ua.y) * (uc.x - ua.x)) * 64f;
                    corner &= Math.Abs(world - seen) < 0.001f;
                }
                Check(usual && twice, shape + ": the picture repeats by the number of meters");
                Check(corner, shape + ": the picture is not stretched");
            }
        }

        private static StoredObject Object(Vector3[] points)
        {
            StoredObject o = new StoredObject { Form = StoredObject.AssetForm, Scale = 1f, Smoothing = Shaping.AsAsset, Tiling = 8 };
            if (points == null) return o;
            o.Form = StoredObject.OwnForm;
            o.Points = new float[points.Length * 3];
            for (int i = 0; i < points.Length; i++) { o.Points[i * 3] = points[i].x; o.Points[i * 3 + 1] = points[i].y; o.Points[i * 3 + 2] = points[i].z; }
            return o;
        }

        private static void FromTheCity()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Check(ReferenceEquals(Shaping.Of(Object(null), cube, Shapes.Cube, true), cube), "an object with the shape of its asset needs nothing of its own");
            StoredObject o = Object(null);
            o.Flipped = true;
            Form turned = Shaping.Of(o, cube, Shapes.Cube, true);
            bool inside = true;
            Vector3[] light = Shaping.Even(turned.Points, turned.Triangles);
            for (int i = 0; i < light.Length; i++) inside &= Near(light[i], cube.Normals[i] * -1f);
            Check(inside && cube.Triangles[0] == 0, "a flipped object shows its inside, and the asset stays as it is");

            Vector3[] longer = (Vector3[])cube.Points.Clone();
            for (int i = 0; i < longer.Length; i++) longer[i].x *= 3f;
            o = Object(longer);
            Form wall = Shaping.Of(o, cube, Shapes.Cube, true);
            float most = 0f;
            foreach (Vector2 p in wall.Picture) most = Math.Max(most, p.x);
            Check(Near(wall.Points[1], longer[1]) && Math.Abs(most - 3f) < 0.001f, "a wall three times as long has the picture three times");
            o.FixedPicture = true;
            Check(ReferenceEquals(Shaping.Of(o, cube, Shapes.Cube, true).Picture, cube.Picture), "a fixed picture is stretched with the wall");
            o.Scale = 2f;
            Check(Near(Shaping.Of(o, cube, Shapes.Cube, true).Points[1], longer[1] * 2f), "an old object with a scale");
            o.Scale = 0f;
            Check(Near(Shaping.Of(o, cube, Shapes.Cube, true).Points[1], longer[1]), "a scale of nothing does not count");
            Check(Shaping.Of(Object(new Vector3[5]), cube, Shapes.Cube, true) == null, "another number of points than the asset has");
        }

        private static void Light()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            StoredObject o = Object(cube.Points);
            foreach (int smoothing in new int[] { Shaping.AsAsset, Shaping.Usual, Shaping.Smooth60, Shaping.Smooth30, Shaping.Sharp })
            {
                o.Smoothing = smoothing;
                Form f = Shaping.Of(o, cube, Shapes.Cube, true);
                bool same = true;
                for (int i = 0; i < f.Normals.Length; i++) same &= Near(f.Normals[i], cube.Normals[i]);
                Check(same, "the edges of a cube are sharp with smoothing " + smoothing);
            }
            // A roof with a flat angle: soft with 60 degrees, sharp without.
            Vector3[] roof = { new Vector3(-1, 0, 0), new Vector3(0, 0.2f, 0), new Vector3(0, 0.2f, 1), new Vector3(0, 0.2f, 0), new Vector3(1, 0, 0), new Vector3(0, 0.2f, 1) };
            int[] triangles = { 0, 2, 1, 3, 5, 4 };
            Vector3[] soft = Shaping.Soft(roof, triangles, 60f), sharp = Shaping.Soft(roof, triangles, 0f);
            Check(Near(soft[1], Vector3.up) && Near(soft[3], Vector3.up) && Near(soft[2], soft[5]), "a flat edge is soft");
            Check(sharp[1].x < -0.1f && sharp[3].x > 0.1f, "and sharp when the player wants it");
            Check(Shaping.Soft(new Vector3[] { new Vector3(0, 0, 0), new Vector3(0, 0, 0.00003f), new Vector3(0.00003f, 0, 0) }, new int[] { 0, 1, 2 }, 60f)[0].y > 0.99f, "a very small triangle has its light as well");
        }

        /// <summary>An asset that its author has changed since the city was built, such as the glass elevator in Haneda29.</summary>
        private static void ChangedAssets()
        {
            // The new one: a car of 90 points and a frame around it. The city has only the car, moved up, in another order, with the rest pushed together.
            System.Random dice = new System.Random(7);
            List<Vector3> car = new List<Vector3>(), frame = new List<Vector3>();
            for (int i = 0; i < 90; i++) car.Add(new Vector3((float)dice.NextDouble() * 2f - 1f, (float)dice.NextDouble() * 2f, (float)dice.NextDouble() * 2f - 1f));
            for (int i = 0; i < 60; i++) frame.Add(new Vector3((i % 2) * 6f - 3f + (float)dice.NextDouble() * 0.2f, i * 0.2f, (i / 2 % 2) * 6f - 3f));
            Form now = new Form { Points = new Vector3[150], Triangles = new int[150] };
            for (int i = 0; i < 60; i++) now.Points[i] = frame[i];
            for (int i = 0; i < 90; i++) now.Points[60 + i] = car[i];
            for (int i = 0; i < 150; i++) now.Triangles[i] = i;
            Vector3 up = new Vector3(0.75f, 3f, -0.125f), away = new Vector3(-1.5f, 4.7f, 0f);
            Vector3[] stored = new Vector3[140];
            for (int i = 0; i < 90; i++) stored[139 - i] = car[i] + up;
            for (int i = 0; i < 50; i++) stored[i] = away;
            Form part = Refit.To(now, stored);
            bool found = part.Triangles.Length == 90, exact = true;
            foreach (int i in part.Triangles) exact &= i >= 60 && Near(part.Points[i], car[i - 60] + up);
            Check(found && exact, "the part of a changed asset that an object shows is found again");

            // Now all of it, drawn out in one direction with the ends kept as they are.
            stored = new Vector3[150];
            for (int i = 0; i < 150; i++) { stored[i] = now.Points[149 - i]; stored[i].y += stored[i].y < 5.9f ? -2f : 3f; }
            Form drawn = Refit.To(now, stored);
            Vector3 low = drawn.Points[0], high = low;
            foreach (Vector3 p in drawn.Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
            Check(Math.Abs(low.y + 2f) < 0.01f && Math.Abs(high.y - 14.8f) < 0.01f && drawn.Triangles.Length == 150, "otherwise the new one gets the size of the old object");
        }

        private static void Bending()
        {
            bool back = true, reach = true;
            for (float z = -25.9f; z <= 25.9f; z += 0.37f) back &= Near(Bend.Point(Bend.Back(new Vector3(3f, 2f, z))), new Vector3(3f, 2f, z));
            for (float z = -40f; z < 40f; z += 0.1f) if (Math.Abs(z) < 17.3f) reach &= Math.Abs(Bend.Point(new Vector3(0f, 0f, z)).z) <= Bend.Farthest + 0.001f;
            Check(back, "where a surface is seen, and back");
            Check(reach, "no point of a surface is seen beyond the curve");
            Check(Near(Bend.Point(new Vector3(1f, 1f, 8f)), new Vector3(1f, 1f, -16.72f)), "a surface of 16 m");
            Check(Math.Abs(Bend.Picture(5f, 0.3f, 0f) - 0.3f) < 0.0001f && Math.Abs(Bend.Picture(0f, 0.3f, 1f) - 1f) < 0.0001f, "the picture on a surface");
        }
    }
}
