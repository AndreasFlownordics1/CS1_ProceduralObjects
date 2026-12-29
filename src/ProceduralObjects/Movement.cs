using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// How an object moves by itself: back and forth between two places, or around. The first one is stored the way the example for the old mod
    /// stores it, so what was made with that one runs here, and the other way around. In here everything is seen from the object: where it goes
    /// is counted from where it is stored, along its own directions. So its way goes along when somebody moves or turns the object. It is never
    /// changed after it has been put in an object.
    /// </summary>
    public sealed class Movement
    {
        /// <summary>What the two kinds are called in the city. The second is our own, and the old mod passes it by.</summary>
        public const string BackAndForth = "BackAndForthModule", Turning = "CS1_Turning";
        /// <summary>How the speed changes on the way. The old example has another soft one between these two.</summary>
        public const int Even = 0, Soft = 2;
        /// <summary>From here on it goes round and round.</summary>
        public const float WholeTurn = 360f;

        private const string Type = "TypeID", Enabled = "enabled", PointA = "pointA", PointB = "pointB", Pivot = "around", Line = "axis", Far = "degrees", Speed = "speedCurve", Follows = "groupFollows", Timer = "timer",
            Going = "animDurationAB", Returning = "animDurationBA", AtA = "restingTimePointA", AtB = "restingTimePointB";
        /// <summary>In the order they are stored.</summary>
        private static readonly string[] NamesOfWay = { Type, Enabled, PointA, PointB, Speed, Follows, Timer, Going, Returning, AtA, AtB },
            NamesOfTurn = { Type, Enabled, Pivot, Line, Far, Speed, Follows, Timer, Going, Returning, AtA, AtB };

        /// <summary>It moves. Otherwise it only remembers how.</summary>
        public bool On = true;
        /// <summary>It turns. Otherwise it goes back and forth.</summary>
        public bool Turns;
        /// <summary>The two places it goes between.</summary>
        public Vector3 A, B;
        /// <summary>A place on the line it turns around, and the direction of that line.</summary>
        public Vector3 Around, Axis = Vector3.up;
        /// <summary>How far it turns before it comes back. Below 0 is the other way around.</summary>
        public float Degrees = WholeTurn;
        public int Curve = Soft;
        /// <summary>The whole group of the object goes along.</summary>
        public bool Group;
        /// <summary>In seconds: the way there, the way back, and the rest at each end. For what goes round and round only the first counts, and it is a whole turn.</summary>
        public float There = 3f, Back = 3f, RestA, RestB;
        /// <summary>How long it is into its round when the city opens, in seconds.</summary>
        public float Begins;

        public Movement Copy() { return (Movement)MemberwiseClone(); }

        public bool Same(Movement m)
        {
            return On == m.On && Turns == m.Turns && A == m.A && B == m.B && Around == m.Around && Axis == m.Axis && Degrees == m.Degrees && Curve == m.Curve && Group == m.Group
                && There == m.There && Back == m.Back && RestA == m.RestA && RestB == m.RestB && Begins == m.Begins;
        }

        // Where it is

        public bool IsRound { get { return Turns && Math.Abs(Degrees) >= WholeTurn; } }

        /// <summary>How long it takes before it all begins again, in seconds.</summary>
        public float Round { get { return IsRound ? There : RestA + There + RestB + Back; } }

        /// <summary>How far on its way it is, from 0 to 1.</summary>
        /// <param name="time">In seconds. At 0 it is as it was stored.</param>
        public float Progress(double time)
        {
            float round = Round;
            if (!(round > 0f)) return 0f;
            float t = (float)((time + Begins) % round);
            if (t < 0f) t += round;
            if (IsRound) return t / round;
            if (t < RestA) return 0f;
            t -= RestA;
            if (t < There) return Ease(t / There, Curve);
            t -= There;
            if (t < RestB) return 1f;
            t -= RestB;
            return t < Back ? 1f - Ease(t / Back, Curve) : 0f;
        }

        /// <summary>When it stands at an end and is about to leave it, as a time for <see cref="Progress"/>.</summary>
        /// <param name="end">0 for the first, and 1 for the second.</param>
        public double Leaves(int end) { return (IsRound ? 0f : end == 0 ? RestA : RestA + There + RestB) - Begins; }

        /// <summary>How far it has been moved and turned then, counted from where it is stored.</summary>
        public void At(double time, out Vector3 move, out Quaternion turn) { Go(Progress(time), out move, out turn); }

        /// <param name="progress">From 0 to 1.</param>
        public void Go(float progress, out Vector3 move, out Quaternion turn)
        {
            if (!Turns)
            {
                move = A + (B - A) * progress;
                turn = Quaternion.identity;
                return;
            }
            turn = About(Axis, (IsRound ? WholeTurn * Math.Sign(Degrees) : Degrees) * progress);
            move = Around - turn * Around;
        }

        /// <summary>Where a place on the map goes with an object that is so far on its way.</summary>
        /// <param name="turn">How everything around it is turned there.</param>
        public Vector3 Take(StoredObject of, float progress, Vector3 place, out Quaternion turn)
        {
            Vector3 move, at = Place(of.Position);
            Quaternion facing = Facing(of.Rotation);
            Go(progress, out move, out turn);
            turn = facing * turn * Undo(facing);
            return at + facing * move + turn * (place - at);
        }

        /// <summary>The old example's own curves. They miss their ends by a few millimeters, and here they do not.</summary>
        internal static float Ease(float t, int curve)
        {
            if (curve != 1 && curve != 2) return t;
            float from = Raw(0f, curve);
            return (Raw(t, curve) - from) / (Raw(1f, curve) - from);
        }

        private static float Raw(float t, int curve) { return (float)(curve == 1 ? 1.063 / (1.0 + Math.Exp(3.4 - 7.0 * t)) - 0.035 : 1.0135 / (1.0 + Math.Exp(5.0 - 10.0 * t)) - 0.0067); }

        public static Quaternion About(Vector3 axis, float degrees)
        {
            double half = degrees * Math.PI / 360.0, length = Math.Sqrt((double)axis.x * axis.x + (double)axis.y * axis.y + (double)axis.z * axis.z);
            if (length < 1e-9) return Quaternion.identity;
            double s = Math.Sin(half) / length;
            return new Quaternion((float)(axis.x * s), (float)(axis.y * s), (float)(axis.z * s), (float)Math.Cos(half));
        }

        // How it is changed together with its object

        /// <summary>The same way for something that is this many times as large.</summary>
        public Movement Grown(float by)
        {
            Movement m = Copy();
            m.A *= by;
            m.B *= by;
            m.Around *= by;
            return m;
        }

        /// <summary>The same for something that is not made larger alike in all directions. What it turns around stays in the same place on it, and how far it goes stays as it is.</summary>
        /// <param name="still">The place on it that stays where it is.</param>
        public Movement Stretched(Vector3 factor, Vector3 still)
        {
            Movement m = Copy();
            m.Around = still + Vector3.Scale(Around - still, factor);
            return m;
        }

        /// <summary>The same way when the place of its object is another one, and nothing else is.</summary>
        /// <param name="by">How far that place goes, along the directions of the object.</param>
        public Movement Shifted(Vector3 by)
        {
            Movement m = Copy();
            m.Around -= by;
            return m;
        }

        /// <summary>The same way seen in a mirror that swaps left and right of its object.</summary>
        public Movement Mirrored()
        {
            Movement m = Copy();
            m.A.x = -A.x;
            m.B.x = -B.x;
            m.Around.x = -Around.x;
            m.Axis.x = -Axis.x;
            m.Degrees = -Degrees;
            return m;
        }

        /// <summary>The same way on the map for another object, which may stand and be turned in any way.</summary>
        public Movement Given(StoredObject from, StoredObject to)
        {
            Quaternion turn = Undo(Facing(to.Rotation)) * Facing(from.Rotation);
            Movement m = Copy();
            m.A = turn * A;
            m.B = turn * B;
            m.Axis = turn * Axis;
            m.Around = Undo(Facing(to.Rotation)) * (Place(from.Position) - Place(to.Position)) + turn * Around;
            return m;
        }

        // In the object

        /// <summary>What an object moves by, or null when it stands still.</summary>
        public static Movement Of(StoredObject o)
        {
            if (o.Modules == null) return null;
            foreach (StoredModule s in o.Modules)
            {
                Movement m = Read(s, o);
                if (m != null && m.On) return m;
            }
            return null;
        }

        /// <summary>The way back and forth or the turn that an object has, also when it stands still now. Otherwise null.</summary>
        public static Movement Of(StoredObject o, bool turns)
        {
            int i = Find(o, turns);
            return i < 0 ? null : Read(o.Modules[i], o);
        }

        private static int Find(StoredObject o, bool turns)
        {
            if (o.Modules == null) return -1;
            // One that runs is the one that counts.
            int found = -1;
            for (int i = o.Modules.Count - 1; i >= 0; i--)
            {
                Movement m = Read(o.Modules[i], o);
                if (m != null && m.Turns == turns && (found < 0 || m.On || !Read(o.Modules[found], o).On)) found = i;
            }
            return found;
        }

        /// <summary>Lets an object move this way. If it moved in another way before, that is still there but does not run.</summary>
        public static void Put(StoredObject o, Movement m)
        {
            int at = Find(o, m.Turns);
            if (at < 0 || !Read(o.Modules[at], o).Same(m)) Set(o, at, m);
            if (m.On) Stop(o, at < 0 ? o.Modules.Count - 1 : at);
        }

        /// <summary>Lets it stand still. How it moved is still there.</summary>
        public static void Stop(StoredObject o) { Stop(o, -1); }

        /// <summary>Changes all the ways an object has, also those that do not run now.</summary>
        public static void Each(StoredObject o, Converter<Movement, Movement> change)
        {
            for (int i = 0; o.Modules != null && i < o.Modules.Count; i++)
            {
                Movement m = Read(o.Modules[i], o), to = m == null ? null : change(m);
                if (m != null && !to.Same(m)) Set(o, i, to);
            }
        }

        private static void Stop(StoredObject o, int but)
        {
            for (int i = 0; o.Modules != null && i < o.Modules.Count; i++)
            {
                Movement m = i == but ? null : Read(o.Modules[i], o);
                if (m == null || !m.On) continue;
                m = m.Copy();
                m.On = false;
                Set(o, i, m);
            }
        }

        /// <param name="i">Where it stands in the list, or -1 to put it at the end.</param>
        private static void Set(StoredObject o, int i, Movement m)
        {
            List<StoredModule> all = o.Modules == null ? new List<StoredModule>() : new List<StoredModule>(o.Modules);
            StoredModule s = m.Write(i < 0 ? null : all[i], o);
            if (i < 0) all.Add(s); else all[i] = s;
            o.Modules = all;
        }

        /// <summary>What other mods have added to an object, as it has to be saved now. The places in it are on the map, so they are new when the object has been moved.</summary>
        internal static List<StoredModule> Saved(StoredObject o)
        {
            if (o.Modules == null) return null;
            List<StoredModule> all = o.Modules;
            for (int i = 0; i < o.Modules.Count; i++)
            {
                StoredModule s = o.Modules[i];
                Movement m = Read(s, o);
                if (m == null || Same(s.Position, o.Position) && Same(s.Rotation, o.Rotation)) continue;
                if (all == o.Modules) all = new List<StoredModule>(o.Modules);
                all[i] = m.Write(s, o);
            }
            return all;
        }

        /// <summary>The same, with all numbers in words that are the same on every computer.</summary>
        internal static List<StoredModule> Everywhere(StoredObject o)
        {
            List<StoredModule> all = Saved(o);
            return all == null ? null : all.ConvertAll<StoredModule>(delegate(StoredModule s) { return Read(s, o) == null ? s : new StoredModule { Names = s.Names, Values = Array.ConvertAll<string, string>(s.Values, Everywhere) }; });
        }

        private static string Everywhere(string text)
        {
            float f;
            Vector3 v;
            return Number(text, out f) ? Digits.Of(f) : Vector(text, out v) ? Words(v, null) : text;
        }

        /// <summary>
        /// Where the object of this stood on the map when it was stored, worked out from how far it was on its way. A thing that was exported on its
        /// own does not say it.
        /// </summary>
        /// <returns>Null when it cannot be told.</returns>
        internal static float[] Stood(StoredModule s)
        {
            Movement m = Read(new StoredModule { Names = s.Names, Values = s.Values, Position = new float[3], Rotation = new float[] { 0f, 0f, 0f, 1f } }, null);
            if (m == null || m.Turns) return null;
            Vector3 at = m.A + (m.B - m.A) * m.Progress(0.0);
            return new float[] { at.x, at.y, at.z };
        }

        private static bool Same(float[] a, float[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // As words

        /// <returns>Null when it is something else, or when it cannot be read. Then it is saved as it is.</returns>
        private static Movement Read(StoredModule s, StoredObject o)
        {
            if (s.IsRead) return s.Movement;
            if (s.Position == null) { s.Position = o.Position; s.Rotation = o.Rotation; }
            Movement m = new Movement();
            string type = Value(s, Type);
            m.Turns = type == Turning;
            if (type != null && (m.Turns || type.Trim() == BackAndForth) && m.Fill(s)) s.Movement = m;
            s.IsRead = true;
            return s.Movement;
        }

        private static string Value(StoredModule s, string name)
        {
            for (int i = 0; i < s.Names.Length; i++) if (s.Names[i] == name) return s.Values[i];
            return null;
        }

        private bool Fill(StoredModule s)
        {
            Vector3 place = Place(s.Position);
            Quaternion back = Undo(Facing(s.Rotation));
            string on = Value(s, Enabled), group = Value(s, Follows);
            On = on == null || !on.Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
            Group = group != null && group.Trim().Equals("true", StringComparison.OrdinalIgnoreCase);
            float curve = Even;
            if (!Seconds(s, Going, ref There) || !Seconds(s, Returning, ref Back) || !Seconds(s, AtA, ref RestA) || !Seconds(s, AtB, ref RestB) || !Seconds(s, Timer, ref Begins)) return false;
            string speed = Value(s, Speed);
            if (speed != null && !Number(speed, out curve)) return false;
            Curve = curve >= 0f && curve <= 2f ? (int)curve : Even;
            if (!Turns)
            {
                if (!Vector(Value(s, PointA), out A) || !Vector(Value(s, PointB), out B)) return false;
                A = back * (A - place);
                B = back * (B - place);
                return true;
            }
            if (!Vector(Value(s, Pivot), out Around) || !Vector(Value(s, Line), out Axis) || !Number(Value(s, Far), out Degrees) || Axis.sqrMagnitude < 1e-6f) return false;
            Around = back * (Around - place);
            Axis = (back * Axis).normalized;
            return true;
        }

        private static bool Seconds(StoredModule s, string name, ref float to)
        {
            string text = Value(s, name);
            float v;
            if (text == null) return true;
            if (!Number(text, out v)) return false;
            to = Math.Max(0f, v);
            return true;
        }

        /// <param name="was">What it stood as before, or null. What is not different keeps its words, and so does everything we do not know.</param>
        private StoredModule Write(StoredModule was, StoredObject o)
        {
            Vector3 place = Place(o.Position);
            Quaternion turn = Facing(o.Rotation);
            string[] names = was == null ? Turns ? NamesOfTurn : NamesOfWay : was.Names;
            // Something may be missing in what others have written.
            if (was != null)
            {
                List<string> all = new List<string>(names);
                foreach (string n in Turns ? NamesOfTurn : NamesOfWay) if (!all.Contains(n)) all.Add(n);
                if (all.Count > names.Length) names = all.ToArray();
            }
            StoredModule s = new StoredModule { Names = names, Values = new string[names.Length], Position = o.Position, Rotation = o.Rotation, Movement = this, IsRead = true };
            for (int i = 0; i < names.Length; i++)
            {
                string before = was == null || i >= was.Values.Length ? null : was.Values[i];
                switch (names[i])
                {
                    case Type: s.Values[i] = before ?? (Turns ? Turning : BackAndForth); break;
                    case Enabled: s.Values[i] = On ? "True" : "False"; break;
                    case Follows: s.Values[i] = Group ? "True" : "False"; break;
                    case PointA: s.Values[i] = Turns ? before : Words(place + turn * A, before); break;
                    case PointB: s.Values[i] = Turns ? before : Words(place + turn * B, before); break;
                    case Pivot: s.Values[i] = Turns ? Words(place + turn * Around, before) : before; break;
                    case Line: s.Values[i] = Turns ? Words(turn * Axis, before) : before; break;
                    case Far: s.Values[i] = Turns ? Words(Degrees, before) : before; break;
                    case Speed: s.Values[i] = Words(Curve, before); break;
                    case Timer: s.Values[i] = Words(Begins, before); break;
                    case Going: s.Values[i] = Words(There, before); break;
                    case Returning: s.Values[i] = Words(Back, before); break;
                    case AtA: s.Values[i] = Words(RestA, before); break;
                    case AtB: s.Values[i] = Words(RestB, before); break;
                    default: s.Values[i] = before; break;
                }
            }
            return s;
        }

        private static string Words(float v, string before)
        {
            float was;
            return before != null && Number(before, out was) && was == v ? before : Digits.Of(v);
        }

        private static string Words(Vector3 v, string before)
        {
            Vector3 was;
            if (before != null && Vector(before, out was) && (was - v).sqrMagnitude < 1e-8f) return before;
            return "(" + Words(v.x, null) + ", " + Words(v.y, null) + ", " + Words(v.z, null) + ")";
        }

        private static bool Number(string text, out float v)
        {
            v = 0f;
            return text != null && float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v);
        }

        private static bool Vector(string text, out Vector3 v)
        {
            v = Vector3.zero;
            if (text == null) return false;
            string[] parts = text.Replace("(", "").Replace(")", "").Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 3 && Number(parts[0], out v.x) && Number(parts[1], out v.y) && Number(parts[2], out v.z);
        }

        private static Vector3 Place(float[] p) { return new Vector3(p[0], p[1], p[2]); }

        internal static Quaternion Facing(float[] r)
        {
            double length = Math.Sqrt((double)r[0] * r[0] + (double)r[1] * r[1] + (double)r[2] * r[2] + (double)r[3] * r[3]);
            return length < 1e-6 ? Quaternion.identity : new Quaternion((float)(r[0] / length), (float)(r[1] / length), (float)(r[2] / length), (float)(r[3] / length));
        }

        /// <summary>The turn that takes this one back.</summary>
        internal static Quaternion Undo(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
    }
}
