using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The ways to put several things in order.</summary>
    public enum Order { Height, Way, Upright, Line, Gaps, Slope, Lean }

    /// <summary>
    /// What the studio does with many things at once: it lines them up, lets them differ from each other, makes rows of them, and puts others in
    /// their place. A group is always one thing here.
    /// </summary>
    public sealed partial class Studio
    {
        /// <summary>What is moved as one: a group, or something by itself.</summary>
        private sealed class Unit
        {
            public readonly List<StoredObject> Objects = new List<StoredObject>();
            /// <summary>The one the others follow. The way it faces is the way of all of them.</summary>
            public StoredObject First;
            /// <summary>Where it stands. For a group that is below the middle of it, at the height of the lowest.</summary>
            public Vector3 At;
        }

        /// <summary>The things that are chosen.</summary>
        private List<Unit> Units() { return Units(Editor.Chosen); }

        private List<Unit> Units(IList<StoredObject> objects)
        {
            List<Unit> units = Apart(objects);
            foreach (Unit u in units)
            {
                u.At = FootOf(u.First);
                if (u.Objects.Count == 1) continue;
                float low = u.At.y;
                foreach (StoredObject o in u.Objects) low = Math.Min(low, FootOf(o).y);
                Vector3 middle = Around(u.Objects).center;
                u.At = new Vector3(middle.x, low, middle.z);
            }
            return units;
        }

        /// <summary>The same, but without the places where they stand. To find those takes a while for thousands of things.</summary>
        private static List<Unit> Apart(IList<StoredObject> objects)
        {
            List<Unit> units = new List<Unit>();
            Dictionary<int, Unit> groups = new Dictionary<int, Unit>();
            foreach (StoredObject o in objects)
            {
                Unit u = null;
                if (o.InGroup && groups.TryGetValue(RootOf(o), out u))
                {
                    u.Objects.Add(o);
                    if (o.Group == StoredObject.Root) u.First = o;
                    continue;
                }
                units.Add(u = new Unit { First = o });
                u.Objects.Add(o);
                if (o.InGroup) groups[RootOf(o)] = u;
            }
            return units;
        }

        /// <summary>Whether more than one thing is chosen.</summary>
        public bool IsSeveral { get { return Editor.Chosen.Count > 1 && !IsOneGroup; } }

        /// <summary>The box along the directions of the map that all of these objects are in.</summary>
        private Bounds Around(IList<StoredObject> objects)
        {
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            foreach (StoredObject o in objects)
            {
                Handles.Box b = BoxOf(o);
                for (int i = 0; i < 8; i++)
                {
                    low = Vector3.Min(low, b.Corner(i));
                    high = Vector3.Max(high, b.Corner(i));
                }
            }
            return new Bounds((low + high) / 2f, high - low);
        }

        /// <summary>Moves and turns each thing in its own way. What nothing is said about stays where it is.</summary>
        private void Each(string name, List<Unit> units, Converter<Unit, Motion> how)
        {
            Dictionary<StoredObject, Motion> motions = new Dictionary<StoredObject, Motion>();
            foreach (Unit u in units)
            {
                Motion m = how(u);
                if (m != null) foreach (StoredObject o in u.Objects) motions[o] = m;
            }
            Editor.Do(name, delegate(StoredObject o) { Motion m; if (motions.TryGetValue(o, out m)) m.Apply(o); });
        }

        private static Motion By(Vector3 move) { return new Motion { Move = move }; }
        private static Motion Around(Unit u, Quaternion turn) { return new Motion { Turn = turn, Around = u.At }; }

        /// <summary>A move over the map. What stands on the ground stays on it, unless the player wants it to keep its height.</summary>
        private Vector3 OnGround(Footing on, Vector3 foot, Vector3 move)
        {
            on = on.From(foot);
            if (Settings.Follow != Settings.Nothing && on.Holds(foot)) move.y = on.At(foot + move) - on.At(foot);
            return move;
        }

        private Vector3 OnGround(Unit u, Vector3 move) { return OnGround(FootingOf(u.Objects), u.At, move); }

        /// <summary>What floats is put on the water.</summary>
        public void PutOnGround()
        {
            Each(Text.StepMove, Units(), delegate(Unit u) { return By(Vector3.up * (FootingOf(u.Objects).At(u.At) - u.At.y)); });
            Editor.End();
        }

        // Lining up

        /// <summary>Puts what is chosen in order. The one that was chosen last shows how.</summary>
        /// <returns>False when there are too few of them, or when they stand in the same place.</returns>
        public bool LineUp(Order order)
        {
            List<Unit> units = Units();
            Unit last = units.Find(delegate(Unit u) { return u.Objects.Contains(Editor.Main); });
            if (order == Order.Height) { Each(Text.StepLineUp, units, delegate(Unit u) { return By(Vector3.up * (last.At.y - u.At.y)); }); return true; }
            if (order == Order.Way) { Each(Text.StepLineUp, units, delegate(Unit u) { return Around(u, Editor.Facing(last.First) * Quaternion.Inverse(Editor.Facing(u.First))); }); return true; }
            if (order == Order.Upright)
            {
                Each(Text.StepLineUp, units, delegate(Unit u)
                {
                    Quaternion q = Editor.Facing(u.First);
                    Asset asset = u.Objects.Count == 1 ? AssetOf(u.First) : null;
                    // The player leans it around the same place.
                    return new Motion { Turn = Heading(q) * Quaternion.Inverse(q), Around = asset != null ? Editor.At(u.First) + Sizing.Pivot(u.First, asset) : Around(u.Objects).center };
                });
                return true;
            }

            // The others go between the two that are farthest apart, and those stay.
            if (units.Count < 3) return false;
            Unit a, b;
            Ends(units, out a, out b);
            Vector3 way = Flat(b.At - a.At);
            float far = way.magnitude;
            if (far < 0.01f) return false;
            way /= far;
            Converter<Unit, float> along = delegate(Unit u) { return Vector3.Dot(u.At - a.At, way); };
            if (order == Order.Line) { Each(Text.StepLineUp, units, delegate(Unit u) { return By(OnGround(u, Flat(a.At + way * along(u) - u.At))); }); return true; }
            if (order == Order.Gaps) { EvenGaps(units, way, along); return true; }
            Vector3 slope = (b.At - a.At).normalized;
            Quaternion lean = order == Order.Lean ? Quaternion.FromToRotation(way, slope) : Quaternion.identity;
            Each(Text.StepLineUp, units, delegate(Unit u)
            {
                Motion m = Around(u, lean);
                m.Move = Vector3.up * (Mathf.LerpUnclamped(a.At.y, b.At.y, along(u) / far) - u.At.y);
                return m;
            });
            return true;
        }

        private static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        /// <summary>The two that are farthest apart on the map, or almost.</summary>
        private static void Ends(List<Unit> units, out Unit a, out Unit b)
        {
            Vector3 middle = Vector3.zero;
            foreach (Unit u in units) middle += u.At / units.Count;
            // The one farthest from any place stands at an edge, and the one farthest from that at another. To look at every two of them would
            // take a long time with thousands.
            a = Farthest(units, middle);
            b = Farthest(units, a.At);
            for (int i = 0; i < 4; i++)
            {
                Unit c = Farthest(units, b.At);
                if (Flat(c.At - b.At).sqrMagnitude <= Flat(a.At - b.At).sqrMagnitude) return;
                a = b;
                b = c;
            }
        }

        private static Unit Farthest(List<Unit> units, Vector3 from)
        {
            Unit found = null;
            float most = -1f;
            foreach (Unit u in units)
            {
                float far = Flat(u.At - from).sqrMagnitude;
                if (far > most) { most = far; found = u; }
            }
            return found;
        }

        /// <summary>Moves everything between the first and the last along the line, so there is the same room between them. How far beside the line they stand stays.</summary>
        private void EvenGaps(List<Unit> units, Vector3 way, Converter<Unit, float> along)
        {
            List<Unit> order = new List<Unit>(units);
            order.Sort(delegate(Unit x, Unit y) { return along(x).CompareTo(along(y)); });
            Dictionary<Unit, float> low = new Dictionary<Unit, float>(), high = new Dictionary<Unit, float>(), move = new Dictionary<Unit, float>();
            float room = 0f;
            foreach (Unit u in order)
            {
                float l, h;
                Extent(u.Objects.ConvertAll<Handles.Box>(BoxOf), way, out l, out h);
                low[u] = l;
                high[u] = h;
                room -= h - l;
            }
            Unit first = order[0], last = order[order.Count - 1];
            room = (room + high[last] - low[first]) / (order.Count - 1);
            float at = low[first];
            foreach (Unit u in order)
            {
                move[u] = u == first || u == last ? 0f : at - low[u];
                at += high[u] - low[u] + room;
            }
            Each(Text.StepLineUp, units, delegate(Unit u) { return move[u] == 0f ? null : By(OnGround(u, way * move[u])); });
        }

        // Letting them differ

        /// <summary>How much things may differ from how they were. It stands on the step they were changed in, so the sliders can go on with it.</summary>
        private sealed class Dice
        {
            public int Seed;
            /// <summary>In degrees around and to any side, and in size as a part of 1.</summary>
            public float Turn, Lean, Size;
            public StoredObject[] Of;
        }

        private readonly System.Random _chance = new System.Random();

        /// <summary>What the last step did, if it was that and nothing else has happened since. Otherwise it is all 0.</summary>
        private Dice DiceNow
        {
            get
            {
                Dice d = Editor.Mark as Dice;
                return d != null && AreChosen(d.Of) ? d : null;
            }
        }

        private bool AreChosen(StoredObject[] objects)
        {
            if (objects.Length != Editor.Chosen.Count) return false;
            for (int i = 0; i < objects.Length; i++) if (objects[i] != Editor.Chosen[i]) return false;
            return true;
        }

        /// <summary>0 for around, 1 for the lean, and 2 for the size.</summary>
        public float Differs(int what)
        {
            Dice d = DiceNow;
            return d == null ? 0f : what == 0 ? d.Turn : what == 1 ? d.Lean : d.Size;
        }

        /// <summary>Turns each thing around by up to so much, tips it, or makes it larger or smaller.</summary>
        public void Differ(int what, float much) { Throw(delegate(Dice d) { if (what == 0) d.Turn = much; else if (what == 1) d.Lean = much; else d.Size = much; }); }

        /// <summary>The same again, with other luck.</summary>
        public void ThrowAgain()
        {
            Throw(delegate(Dice d)
            {
                d.Seed = _chance.Next();
                // A click without any slider would do nothing, and turning is what is wanted most.
                if (d.Turn == 0f && d.Lean == 0f && d.Size == 0f) d.Turn = 180f;
            });
            Editor.End();
        }

        private void Throw(Action<Dice> change)
        {
            Dice was = DiceNow, now = was == null ? new Dice { Seed = _chance.Next(), Of = new List<StoredObject>(Editor.Chosen).ToArray() } : new Dice { Seed = was.Seed, Turn = was.Turn, Lean = was.Lean, Size = was.Size, Of = was.Of };
            change(now);
            // It begins from how they were before, and not from what the dice have made of them.
            if (was != null && !Editor.IsBusy) Editor.Withdraw();
            System.Random luck = new System.Random(now.Seed);
            Dictionary<StoredObject, Motion> motions = new Dictionary<StoredObject, Motion>();
            Dictionary<StoredObject, float> sizes = new Dictionary<StoredObject, float>();
            Dictionary<StoredObject, Vector3> feet = new Dictionary<StoredObject, Vector3>();
            bool again = Editor.IsDoing(Text.StepDiffer);
            if (!again) _differ = Units();
            foreach (Unit u in _differ)
            {
                float around = Wide(luck) * now.Turn, tip = (float)luck.NextDouble() * now.Lean, to = (float)luck.NextDouble() * 360f, size = 1f + Wide(luck) * now.Size;
                Motion m = new Motion { Around = u.At, Turn = Quaternion.AngleAxis(tip, Quaternion.AngleAxis(to, Vector3.up) * Vector3.right) * Quaternion.AngleAxis(around, Vector3.up) };
                foreach (StoredObject o in u.Objects) { motions[o] = m; sizes[o] = size; feet[o] = u.At; }
            }
            Editor.Do(Text.StepDiffer, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                float size = sizes[o];
                if (now.Size > 0f && asset != null && Sizing.Can(o, asset))
                {
                    Vector3 p = feet[o] + (Editor.At(o) - feet[o]) * size;
                    Sizing.Stretch(o, asset, new Vector3(size, size, size), Vector3.zero);
                    o.Position = new float[] { p.x, p.y, p.z };
                }
                motions[o].Apply(o);
            });
            Editor.Mark = now;
        }

        /// <summary>The things as they were before the dice.</summary>
        private List<Unit> _differ;

        private static float Wide(System.Random luck) { return (float)luck.NextDouble() * 2f - 1f; }

        // Rows

        /// <summary>A row of copies. It stands on the step it was made in, so it can be changed for as long as nothing else has happened.</summary>
        public sealed class Row
        {
            public int Copies;
            /// <summary>Which way it goes: 0 sideways, 1 up and 2 forward.</summary>
            public int Way;
            /// <summary>From one to the next, in meters.</summary>
            public float Apart, Up;
            /// <summary>The player has said how far apart they are. Otherwise they stand side by side.</summary>
            public bool IsApart;
            /// <summary>In degrees. The row goes in a circle with it.</summary>
            public float Turn;
            internal StoredObject[] Of;
            internal List<StoredObject> Made = new List<StoredObject>();
            internal Row Copy() { return (Row)MemberwiseClone(); }
        }

        /// <summary>More objects than this are not made in one go.</summary>
        private const int MostInRow = 3000;
        private Row _row;

        /// <summary>The row that begins with what is chosen. There may be no copies in it yet.</summary>
        public Row RowNow
        {
            get
            {
                Row made = Editor.Mark as Row;
                if (made != null && AreChosen(made.Of)) return made;
                if (_row == null || _row.Copies > 0 || !AreChosen(_row.Of))
                {
                    int way = _row == null ? 0 : _row.Way;
                    _row = new Row { Way = way, Of = new List<StoredObject>(Editor.Chosen).ToArray() };
                }
                // The size may have been changed in the meantime.
                if (!_row.IsApart) _row.Apart = SideBySide(_row.Way);
                return _row;
            }
        }

        /// <summary>How many copies the row has now. Unlike the rest of it, this is known at once.</summary>
        public int CopiesInRow
        {
            get
            {
                Row made = Editor.Mark as Row;
                return made != null && AreChosen(made.Of) ? made.Copies : 0;
            }
        }

        public int MostCopies { get { return Math.Max(1, MostInRow / Math.Max(1, Editor.Chosen.Count)); } }

        /// <summary>The distance at which two of them just touch.</summary>
        public float SideBySide(int way)
        {
            Vector3 to = Axes * Handles.Way(way);
            // The panel asks for the same several times in a row.
            if (_besideOf != _measured || !_besideWay.Equals(to))
            {
                _besideOf = _measured;
                _besideWay = to;
                _beside = Math.Max(0.01f, Mathf.Round(Across(_handles.Boxes, to) * 1000f) / 1000f);
            }
            return _beside;
        }

        private int _besideOf = -1;
        private Vector3 _besideWay;
        private float _beside;

        /// <summary>Changes the row, and shows it at once.</summary>
        public void ChangeRow(Action<Row> change)
        {
            Row was = RowNow, now = was.Copy();
            change(now);
            now.Copies = Mathf.Clamp(now.Copies, 0, MostCopies);
            if (ReferenceEquals(Editor.Mark, was)) Editor.Withdraw();
            _row = now;
            if (now.Copies == 0) return;
            now.Made = new List<StoredObject>();
            Vector3 foot = Foot, way = Axes * Handles.Way(now.Way), to = Vector3.zero;
            Footing on = FootingOf(Editor.Chosen);
            int id = _record.NewId();
            for (int i = 1; i <= now.Copies; i++)
            {
                // Each step goes halfway between the way this one faces and the way the next one does, so all of them stand on one circle.
                to += Quaternion.AngleAxis(now.Turn * (i - 0.5f), Vector3.up) * way * now.Apart + Vector3.up * now.Up;
                Motion m = new Motion { Around = foot, Turn = Quaternion.AngleAxis(now.Turn * i, Vector3.up), Move = now.Up == 0f && now.Way != 1 ? OnGround(on, foot, to) : to };
                List<StoredObject> copies = Copies(Editor.Chosen, ref id);
                foreach (StoredObject o in copies) m.Apply(o);
                now.Made.AddRange(copies);
            }
            Editor.Add(Text.StepRow, now.Made);
            Editor.Mark = now;
        }

        /// <summary>Turns each copy so much that the last one stands beside the first.</summary>
        public void CloseCircle() { ChangeRow(delegate(Row r) { if (r.Copies < 2) r.Copies = 11; r.Turn = 360f / (r.Copies + 1); }); }

        /// <summary>Chooses the whole row, also what it began with.</summary>
        public void ChooseRow()
        {
            Row r = RowNow;
            if (r.Copies == 0) return;
            List<StoredObject> all = new List<StoredObject>(r.Made);
            all.AddRange(Editor.Chosen);
            _row = null;
            Editor.Choose(all);
        }

        // Small steps

        /// <summary>
        /// Moves what is chosen a little to one side, as the player sees it. It goes along the directions of the arrows in the city. Several steps
        /// after each other are one to take back.
        /// </summary>
        /// <param name="to">1 or -1 in one of them: to the right, up, and away from the player.</param>
        public void Nudge(Vector3 to, float far)
        {
            Vector3 done = Editor.IsDoing(Text.StepMove) ? Editor.At(Editor.Main) - Editor.At(Editor.Before(Editor.Main)) : Vector3.zero, step = WayTo(to) * far;
            if (to.y == 0f) step = OnGround(FootingOf(Editor.Chosen, Editor.Main), FootOf(Editor.Main), step);
            Editor.Carry(Text.StepMove, done + step, Quaternion.identity, Vector3.zero);
        }

        /// <summary>The direction among those of the arrows that is closest to where the player wants to go.</summary>
        private Vector3 WayTo(Vector3 to)
        {
            Transform eye = Camera.main.transform;
            Quaternion axes = Axes;
            // The direction that goes up the most is for up and down, and the other two for the rest.
            int high = 0;
            for (int i = 1; i < 3; i++) if (Mathf.Abs((axes * Handles.Way(i)).y) > Mathf.Abs((axes * Handles.Way(high)).y)) high = i;
            Vector3 wish = to.y != 0f ? Vector3.up * to.y : Flat(eye.right).normalized * to.x + Flat(eye.forward + eye.up).normalized * to.z, way = Vector3.zero;
            float best = 0f;
            for (int i = 0; i < 3; i++)
            {
                if ((i == high) != (to.y != 0f)) continue;
                float fits = Vector3.Dot(axes * Handles.Way(i), wish);
                if (Mathf.Abs(fits) <= Mathf.Abs(best)) continue;
                best = fits;
                way = axes * Handles.Way(i) * Mathf.Sign(fits);
            }
            return way;
        }

        // Once more

        public bool CanRepeat { get { return Editor.Last != null; } }

        /// <summary>
        /// Moves or turns what is chosen the same way as the last thing was, and leaves a copy behind when that did. Turned and moved again and
        /// again, it goes around in a circle.
        /// </summary>
        public void OnceMore()
        {
            Motion m = Editor.Last;
            if (m == null || Editor.Main == null || Editor.IsFixed) return;
            Vector3 move = AreChosen(m.Of) ? m.Turn * m.Move : m.Move;
            if (m.Copied) Lift(); else Editor.End();
            Editor.Carry(m.Name, move, m.Turn, Middle);
            Editor.End();
        }

        /// <summary>Makes copies in the same place, to be dragged away at once.</summary>
        public void Lift()
        {
            Lift(Copies(Editor.Chosen, Vector3.zero), new Source { Ours = new HashSet<StoredObject>(Editor.Chosen), Theirs = Invited });
        }

        // Putting others in their place

        /// <summary>
        /// Takes away each thing that is chosen, and puts what was copied where it stood. It stands on the same place and faces the same way.
        /// </summary>
        public void PutInPlace()
        {
            if (_clip.Count == 0) { Say(Text.NothingPicked); return; }
            if (Editor.Main == null || Editor.IsFixed) return;
            List<Unit> units = Units();
            StoredObject first = _clip.Find(delegate(StoredObject o) { return o.Group == StoredObject.Root; }) ?? _clip[_clip.Count - 1];
            Quaternion back = Quaternion.Inverse(Editor.Facing(first));
            Editor.Swap(Text.StepSwap, delegate
            {
                List<StoredObject> all = new List<StoredObject>();
                int id = _record.NewId();
                foreach (Unit u in units)
                {
                    List<StoredObject> copies = Copies(_clip, ref id);
                    Motion m = new Motion { Around = _clipFoot, Turn = Editor.Facing(u.First) * back, Move = u.At - _clipFoot };
                    foreach (StoredObject o in copies) m.Apply(o);
                    all.AddRange(copies);
                }
                return all;
            }, delegate { Leave(Text.StepDelete, null); });
        }
    }
}
