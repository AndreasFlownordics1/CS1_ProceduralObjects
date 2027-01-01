using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>A place to look from.</summary>
    public sealed class View
    {
        public string Name;
        public Vector3 From, At;
        public float Distance { get { return Vector3.Distance(From, At); } }
    }

    /// <summary>
    /// Finds places in a city that show all kinds of objects. They are kept in a file, so a later test looks from the same places, also when it is
    /// the old mod that draws the objects.
    /// </summary>
    internal static class Views
    {
        private const float Square = 100f;
        private const int MostKinds = 8, MostSigns = 3;

        // The file

        public static void Save(string path, string city, List<View> views)
        {
            using (StreamWriter w = new StreamWriter(path, false))
            {
                w.WriteLine(city);
                foreach (View v in views) w.WriteLine(v.Name + "\t" + Numbers(v.From) + "\t" + Numbers(v.At));
            }
        }

        private static string Numbers(Vector3 v) { return v.x.ToString("R", CultureInfo.InvariantCulture) + " " + v.y.ToString("R", CultureInfo.InvariantCulture) + " " + v.z.ToString("R", CultureInfo.InvariantCulture); }

        /// <returns>Null when there are none for this city.</returns>
        public static List<View> Load(string path, string city)
        {
            if (!File.Exists(path)) return null;
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 2 || lines[0] != city) return null;
            List<View> views = new List<View>();
            for (int i = 1; i < lines.Length; i++)
            {
                string[] parts = lines[i].Split('\t');
                views.Add(new View { Name = parts[0], From = Vector(parts[1]), At = Vector(parts[2]) });
            }
            return views;
        }

        private static Vector3 Vector(string s)
        {
            float[] n = Array.ConvertAll(s.Split(' '), delegate(string f) { return float.Parse(f, CultureInfo.InvariantCulture); });
            return new Vector3(n[0], n[1], n[2]);
        }

        // Finding them

        /// <param name="find">The asset of an object, or null when it is not there.</param>
        /// <param name="ground">The height of the ground and of what stands on it.</param>
        public static List<View> In(List<StoredObject> objects, Func<StoredObject, Asset> find, Func<Vector3, float> ground)
        {
            List<View> views = new List<View>();
            Dictionary<string, List<StoredObject>> kinds = new Dictionary<string, List<StoredObject>>(), signs = new Dictionary<string, List<StoredObject>>();
            List<StoredObject> all = new List<StoredObject>(), moving = new List<StoredObject>(), plain = new List<StoredObject>();
            foreach (StoredObject o in objects)
            {
                Asset a = find(o);
                if (a == null) continue;
                all.Add(o);
                string shader = a.Material.shader.name;
                Put(kinds, a.Known != null ? "cube and square" : (a.Building ? "building, " : "") + shader.Substring(shader.IndexOf('/') + 1).Replace('/', ' '), o);
                if (o.Fields != null && o.Fields.Exists(delegate(StoredField f) { return f.Kind == StoredField.Letters && !string.IsNullOrEmpty(f.Text); })) Put(signs, o.Asset, o);
                if (o.Modules != null && o.Modules.Count > 0) moving.Add(o);
                if (o.HasPicture && PictureIndex.Names(o.Picture)) plain.Add(o);
            }
            if (all.Count == 0) return views;

            Bounds box = new Bounds(Position(all[0]), Vector3.zero);
            foreach (StoredObject o in all) box.Encapsulate(Position(o));
            float wide = Mathf.Clamp(Mathf.Max(box.size.x, box.size.z), 200f, 5000f);
            views.Add(new View { Name = "everything", At = box.center, From = box.center + new Vector3(0f, wide * 0.55f, -wide * 0.7f) });
            List<Vector3> seen = new List<Vector3>();
            views.Add(Around("busiest", Busiest(all, seen), 90f, ground));
            foreach (KeyValuePair<string, List<StoredObject>> k in Largest(kinds, MostKinds)) views.Add(Around(k.Key, Busiest(k.Value, seen), 45f, ground));
            foreach (KeyValuePair<string, List<StoredObject>> s in Largest(signs, MostSigns)) views.Add(InFront("sign, " + Missing.Tidy(s.Key), s.Value[s.Value.Count / 2], find));
            if (moving.Count > 0) views.Add(Around("moving", Position(moving[0]), 30f, ground));
            if (plain.Count > 0) views.Add(Around("own picture", Busiest(plain, seen), 45f, ground));
            return views;
        }

        private static void Put(Dictionary<string, List<StoredObject>> all, string key, StoredObject o)
        {
            List<StoredObject> some;
            if (!all.TryGetValue(key, out some)) all[key] = some = new List<StoredObject>();
            some.Add(o);
        }

        private static List<KeyValuePair<string, List<StoredObject>>> Largest(Dictionary<string, List<StoredObject>> all, int most)
        {
            List<KeyValuePair<string, List<StoredObject>>> list = new List<KeyValuePair<string, List<StoredObject>>>(all);
            list.Sort(delegate(KeyValuePair<string, List<StoredObject>> a, KeyValuePair<string, List<StoredObject>> b) { return a.Value.Count != b.Value.Count ? b.Value.Count.CompareTo(a.Value.Count) : string.CompareOrdinal(a.Key, b.Key); });
            if (list.Count > most) list.RemoveRange(most, list.Count - most);
            return list;
        }

        public static Vector3 Position(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }

        /// <summary>The middle of the square of land with most of these objects. Better one with fewer than a place that was already chosen.</summary>
        private static Vector3 Busiest(List<StoredObject> objects, List<Vector3> seen)
        {
            Dictionary<string, List<StoredObject>> squares = new Dictionary<string, List<StoredObject>>();
            foreach (StoredObject o in objects) Put(squares, Mathf.Floor(o.Position[0] / Square) + " " + Mathf.Floor(o.Position[2] / Square), o);
            List<KeyValuePair<string, List<StoredObject>>> best = Largest(squares, squares.Count);
            Vector3 chosen = Middle(best[0].Value);
            foreach (KeyValuePair<string, List<StoredObject>> s in best)
            {
                Vector3 middle = Middle(s.Value);
                if (s.Value.Count * 5 < best[0].Value.Count) break;
                if (seen.Exists(delegate(Vector3 v) { return (v - middle).sqrMagnitude < 1.5f * Square * 1.5f * Square; })) continue;
                chosen = middle;
                break;
            }
            seen.Add(chosen);
            return chosen;
        }

        private static Vector3 Middle(List<StoredObject> objects)
        {
            Vector3 middle = Vector3.zero;
            foreach (StoredObject o in objects) middle += Position(o) / objects.Count;
            return middle;
        }

        /// <summary>From the side where least stands in between.</summary>
        private static View Around(string name, Vector3 at, float far, Func<Vector3, float> ground)
        {
            Vector3 best = at;
            int least = int.MaxValue;
            for (int turn = 0; turn < 8; turn++)
            {
                Vector3 from = at + Quaternion.Euler(0f, turn * 45f + 20f, 0f) * new Vector3(0f, far * 0.55f, -far);
                from.y = Mathf.Max(from.y, ground(from) + 3f);
                int hidden = 0;
                for (int i = 1; i < 10; i++)
                {
                    Vector3 p = Vector3.Lerp(at, from, i / 10f);
                    if (ground(p) > p.y + 0.5f) hidden++;
                }
                if (hidden >= least) continue;
                least = hidden;
                best = from;
            }
            return new View { Name = name, From = best, At = at };
        }

        /// <summary>Straight in front of the largest side of an object.</summary>
        public static View InFront(string name, StoredObject o, Func<StoredObject, Asset> find)
        {
            Asset asset = find(o);
            Form f = asset.Form == null ? null : Shaping.Of(o, asset.Form, asset.Known, true) ?? asset.Form;
            if (f == null) return new View { Name = name, At = Position(o), From = Position(o) + new Vector3(4f, 4f, 4f) };
            Quaternion turn = new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]);
            Vector3 side = Vector3.up, low = f.Points[0], high = low;
            float largest = 0f;
            foreach (Vector3 p in f.Points) { low = Vector3.Min(low, p); high = Vector3.Max(high, p); }
            foreach (Vector3 to in new Vector3[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                float sum = 0f;
                for (int t = 0; t < f.Triangles.Length; t += 3)
                {
                    Vector3 a = f.Points[f.Triangles[t]];
                    sum += Mathf.Max(0f, Vector3.Dot(Vector3.Cross(f.Points[f.Triangles[t + 1]] - a, f.Points[f.Triangles[t + 2]] - a), to));
                }
                if (sum <= largest) continue;
                largest = sum;
                side = to;
            }
            Vector3 middle = Position(o) + turn * ((low + high) / 2f);
            return new View { Name = name, At = middle, From = middle + turn * side * Mathf.Max(3f, (high - low).magnitude * 1.1f) + new Vector3(0f, 0.05f, 0f) };
        }
    }
}
