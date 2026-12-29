using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The colors and pictures of what is chosen: the colors an asset was made with, one color that turns into another over many things, and their order when each gets a picture of its own.</summary>
    public sealed partial class Studio
    {
        /// <summary>The color a thing is seen with: its own, or that of its asset.</summary>
        public int ColorOf(StoredObject o)
        {
            if (o.Color != null) return Shade.Of(o.Color);
            Asset asset = AssetOf(o);
            return asset == null ? 0xFFFFFF : Of(Standing.ColorOf(asset));
        }

        private static int Of(Color c) { return Shade.Of(new float[] { c.r, c.g, c.b, c.a }); }

        /// <summary>The colors an asset was made with. The game picks one of them for each that stands in the city. Empty when there are not two different ones.</summary>
        public static int[] ColorsOf(StoredObject o)
        {
            List<int> all = new List<int>();
            if (o.Kind == StoredObject.Building)
            {
                BuildingInfo b = Assets.BuildingOf(o.Asset);
                if (b != null && b.m_useColorVariations) all.AddRange(new int[] { Of(b.m_color0), Of(b.m_color1), Of(b.m_color2), Of(b.m_color3) });
            }
            else
            {
                PropInfo p = Assets.PropOf(o.Asset);
                if (p != null && p.m_useColorVariations) all.AddRange(new int[] { Of(p.m_color0), Of(p.m_color1), Of(p.m_color2), Of(p.m_color3) });
            }
            List<int> different = new List<int>();
            foreach (int c in all) if (!different.Contains(c)) different.Add(c);
            return different.Count < 2 ? new int[0] : different.ToArray();
        }

        /// <summary>Gives each thing one of the colors its asset was made with, by chance.</summary>
        public void MixColors()
        {
            Dictionary<string, int[]> known = new Dictionary<string, int[]>();
            Editor.End();
            Editor.Do(Text.StepColor, delegate(StoredObject o)
            {
                int[] colors;
                string key = o.Kind + o.Asset;
                if (!known.TryGetValue(key, out colors)) known[key] = colors = ColorsOf(o);
                if (colors.Length > 0) Paint(o, colors[_chance.Next(colors.Length)]);
            });
            Editor.End();
        }

        /// <summary>How much of it can be seen through stays as it is.</summary>
        public static void Paint(StoredObject o, int color) { o.Color = Shade.Stored(color, o.Color == null ? 1f : o.Color[3]); }

        // From one color to another

        /// <summary>Where a color begins and ends when it turns into another over all that are chosen. It stands on the step it was made in, so the player can go on with it.</summary>
        public sealed class Fade
        {
            public StoredObject First, Last;
            internal StoredObject[] Of;
            /// <summary>For the one nobody has changed: when the ends were found.</summary>
            internal int In;
        }

        private Fade _fade;

        /// <summary>As the player has left it, or between the two that are farthest from each other. It begins at the left.</summary>
        public Fade FadeNow
        {
            get
            {
                Fade made = Editor.Mark as Fade;
                if (made != null && AreChosen(made.Of)) return made;
                if (_fade != null && _fade.In == Editor.Version && AreChosen(_fade.Of)) return _fade;
                List<Vector3> at = new List<Vector3>(Editor.Chosen.Count);
                foreach (StoredObject o in Editor.Chosen) at.Add(BoxOf(o).Middle);
                int a, b;
                FarApart(at, out a, out b);
                return _fade = new Fade { First = Editor.Chosen[a], Last = Editor.Chosen[b], Of = new List<StoredObject>(Editor.Chosen).ToArray(), In = Editor.Version };
            }
        }

        /// <summary>The two that are farthest from each other, or almost. The first one is to the left on the screen.</summary>
        private static void FarApart(List<Vector3> at, out int a, out int b)
        {
            Vector3 middle = Vector3.zero;
            foreach (Vector3 p in at) middle += p / at.Count;
            a = Farthest(at, middle);
            b = Farthest(at, at[a]);
            for (int i = 0; i < 4; i++)
            {
                int c = Farthest(at, at[b]);
                if ((at[c] - at[b]).sqrMagnitude <= (at[a] - at[b]).sqrMagnitude) break;
                a = b;
                b = c;
            }
            Transform eye = Camera.main.transform;
            Vector3 way = at[b] - at[a];
            float right = Vector3.Dot(way, eye.right), down = -Vector3.Dot(way, eye.up);
            // One above the other: then it begins at the top.
            if (Mathf.Abs(right) < Mathf.Abs(down) * 0.05f ? down < 0f : right < 0f) { int c = a; a = b; b = c; }
        }

        private static int Farthest(List<Vector3> at, Vector3 from)
        {
            int found = 0;
            for (int i = 1; i < at.Count; i++) if ((at[i] - from).sqrMagnitude > (at[found] - from).sqrMagnitude) found = i;
            return found;
        }

        /// <summary>Gives one of the ends another color, and everything between them what lies between the two colors.</summary>
        /// <param name="end">0 for the first, and 1 for the last.</param>
        public void ChangeFade(int end, int color)
        {
            Fade f = FadeNow;
            Spread(f, end == 0 ? color : ColorOf(f.First), end == 1 ? color : ColorOf(f.Last));
        }

        /// <summary>Lets the two colors change places.</summary>
        public void SwapFade()
        {
            Fade f = FadeNow;
            Editor.End();
            Spread(f, ColorOf(f.Last), ColorOf(f.First));
            Editor.End();
        }

        /// <summary>Lets it begin or end at another thing. The two colors stay.</summary>
        public void MoveEnd(int end, StoredObject to)
        {
            Fade f = FadeNow;
            if (to == f.First || to == f.Last) return;
            Spread(new Fade { First = end == 0 ? to : f.First, Last = end == 1 ? to : f.Last, Of = f.Of }, ColorOf(f.First), ColorOf(f.Last));
        }

        private void Spread(Fade f, int from, int to)
        {
            Vector3 a = BoxOf(f.First).Middle, way = BoxOf(f.Last).Middle - a;
            float far = way.sqrMagnitude;
            Editor.Do(Text.StepColor, delegate(StoredObject o) { Paint(o, Shade.Mix(from, to, far < 1e-6f ? 0f : Vector3.Dot(BoxOf(o).Middle - a, way) / far)); });
            Editor.Mark = f;
        }

        /// <summary>The chosen thing whose middle is closest to the mouse on the screen, or null.</summary>
        public StoredObject Nearest(Overlay overlay, Vector2 mouse)
        {
            StoredObject found = null;
            float best = float.MaxValue;
            foreach (StoredObject o in Editor.Chosen)
            {
                Vector3 p = BoxOf(o).Middle;
                if (overlay.Depth(p) <= 0f) continue;
                float far = (overlay.At(p) - mouse).sqrMagnitude;
                if (far < best) { best = far; found = o; }
            }
            return found;
        }

        // One picture each

        /// <summary>How far a thing may stand beside the others in a row, as a part of how long the row is.</summary>
        private const float InRow = 0.1f;

        /// <summary>
        /// What is chosen, in the order the player would count it: a row from its left end, and a wall of them line by line from the top.
        /// </summary>
        public List<StoredObject> InOrder()
        {
            List<StoredObject> order = new List<StoredObject>(Editor.Chosen);
            if (order.Count < 2) return order;
            List<Vector3> at = order.ConvertAll<Vector3>(delegate(StoredObject o) { return BoxOf(o).Middle; });
            int a, b;
            FarApart(at, out a, out b);
            Vector3 from = at[a], way = (at[b] - from).normalized;
            float far = Vector3.Distance(at[a], at[b]);
            Dictionary<StoredObject, float> along = new Dictionary<StoredObject, float>();
            bool row = true;
            for (int i = 0; i < order.Count; i++)
            {
                float x = Vector3.Dot(at[i] - from, way);
                along[order[i]] = x;
                if (Vector3.Distance(from + way * x, at[i]) > far * InRow) row = false;
            }
            Comparison<StoredObject> byAlong = delegate(StoredObject x, StoredObject y) { return along[x].CompareTo(along[y]); };
            if (row) { order.Sort(byAlong); return order; }

            // Lines on the screen. A new one begins where a thing is more than half of itself below the first of the line.
            Camera eye = Camera.main;
            Dictionary<StoredObject, Vector3> seen = new Dictionary<StoredObject, Vector3>();
            Dictionary<StoredObject, float> high = new Dictionary<StoredObject, float>();
            for (int i = 0; i < order.Count; i++)
            {
                StoredObject o = order[i];
                Handles.Box box = BoxOf(o);
                seen[o] = eye.WorldToViewportPoint(at[i]);
                float low = float.MaxValue, top = float.MinValue;
                for (int k = 0; k < 8; k++)
                {
                    float y = eye.WorldToViewportPoint(box.Corner(k)).y;
                    low = Mathf.Min(low, y);
                    top = Mathf.Max(top, y);
                }
                high[o] = top - low;
            }
            order.Sort(delegate(StoredObject x, StoredObject y) { return seen[y].y.CompareTo(seen[x].y); });
            List<StoredObject> all = new List<StoredObject>(), line = new List<StoredObject>();
            foreach (StoredObject o in order)
            {
                if (line.Count > 0 && seen[line[0]].y - seen[o].y > high[line[0]] / 2f) EndLine(line, seen, all);
                line.Add(o);
            }
            EndLine(line, seen, all);
            return all;
        }

        private static void EndLine(List<StoredObject> line, Dictionary<StoredObject, Vector3> seen, List<StoredObject> all)
        {
            line.Sort(delegate(StoredObject x, StoredObject y) { return seen[x].x.CompareTo(seen[y].x); });
            all.AddRange(line);
            line.Clear();
        }
    }
}
