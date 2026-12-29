using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Goes through what .NET's BinaryFormatter has written, without BinaryFormatter. That one takes 6 to 9 seconds for the 57 MB of a large
    /// city, because it makes an object for each of two million corner points. Here the points go straight into one array. The format is
    /// described in Microsoft's [MS-NRBF].
    /// </summary>
    internal sealed class Formatted
    {
        /// <summary>A class as the record describes it: its name, and what its fields are called and hold.</summary>
        public sealed class Class
        {
            public string Name;
            public string[] Fields;
            public byte[] Kinds, Plain;
            /// <summary>Where each field is.</summary>
            public readonly Dictionary<string, int> Places = new Dictionary<string, int>();
            /// <summary>How many numbers it has, when it is a point, a rotation or a color. Otherwise 0.</summary>
            public int Numbers;
        }

        /// <summary>One object of a class.</summary>
        public sealed class Thing
        {
            public Class Class;
            public object[] Values;
        }

        /// <summary>Stands in the place of something that is written elsewhere in the record.</summary>
        private sealed class Pointer { public int Id; }

        /// <summary>The numbers of the points in an array. Mostly they follow each other, and then the first one is enough.</summary>
        private sealed class PointList { public int First, Count; public int[] Ids; }

        // The kinds of a field that matter here.
        private const byte IsPlain = 0, IsOther = 2, IsOwnClass = 4, IsPlainArray = 7, IsSystemClass = 3;
        private const byte IsFloat = 11, IsText = 18;

        private readonly byte[] _b;
        private int _at = 17;
        private readonly Dictionary<int, Class> _classes = new Dictionary<int, Class>();
        private readonly Dictionary<int, object> _things = new Dictionary<int, object>();
        /// <summary>The numbers of all points, rotations and colors, and for each object where its own begin, plus one.</summary>
        private float[] _numbers = new float[1 << 16];
        private int[] _begin = new int[1 << 14];
        private int _used;
        private int[] _ids = new int[256];
        /// <summary>How many empty places the last thing that was read stands for.</summary>
        private int _empty;
        private readonly object _root;

        public Formatted(byte[] data)
        {
            _b = data;
            if (data.Length < 18 || data[0] != 0) throw new InvalidDataException("It does not begin like a record.");
            bool first = true;
            while (_b[_at] != 11)
            {
                object thing = Read();
                if (first) _root = thing;
                first = false;
            }
        }

        /// <summary>What was stored.</summary>
        public object Root { get { return Follow(_root); } }

        public IEnumerable<Class> Classes { get { return _classes.Values; } }

        // What is asked for afterwards

        private object Follow(object o)
        {
            Pointer p = o as Pointer;
            if (p == null) return o;
            object thing;
            if (!_things.TryGetValue(p.Id, out thing)) throw new InvalidDataException("Object " + p.Id + " is not there.");
            return thing;
        }

        private static int Place(Thing t, string field)
        {
            int i;
            return t.Class.Places.TryGetValue(field, out i) ? i : -1;
        }

        /// <summary>What a field holds. An older version of the old mod may not have had it, and then it is null.</summary>
        public object Get(Thing t, string field)
        {
            int i = Place(t, field);
            return i < 0 ? null : Follow(t.Values[i]);
        }

        public object[] Items(object list)
        {
            object[] items = (object[])list, found = new object[items.Length];
            for (int i = 0; i < items.Length; i++) found[i] = Follow(items[i]);
            return found;
        }

        /// <summary>A point, a rotation or a color.</summary>
        public float[] Numbers(Thing t, string field, int count)
        {
            int i = Place(t, field);
            if (i < 0 || t.Values[i] == null) return null;
            float[] numbers = new float[count];
            Array.Copy(_numbers, Begin(((Pointer)t.Values[i]).Id), numbers, 0, count);
            return numbers;
        }

        /// <summary>The points of an array, three numbers for each.</summary>
        public float[] Points(Thing t, string field)
        {
            PointList list = (PointList)Get(t, field);
            if (list == null) return null;
            float[] points = new float[list.Count * 3];
            for (int i = 0, to = 0; i < list.Count; i++)
            {
                int from = Begin(list.Ids == null ? list.First + i : list.Ids[i]);
                points[to++] = _numbers[from];
                points[to++] = _numbers[from + 1];
                points[to++] = _numbers[from + 2];
            }
            return points;
        }

        private int Begin(int id)
        {
            int begin = id > 0 && id < _begin.Length ? _begin[id] : 0;
            if (begin == 0) throw new InvalidDataException("Point " + id + " is not there.");
            return begin - 1;
        }

        // Going through the bytes

        private int Int()
        {
            _at += 4;
            return BitConverter.ToInt32(_b, _at - 4);
        }

        /// <summary>The number of an object. They are handed out one after the other, and each object takes more than one byte.</summary>
        private int Id()
        {
            int id = Int();
            if (id <= 0 || id > _b.Length) throw new InvalidDataException("There can be no object " + id + ".");
            return id;
        }

        /// <summary>A number of things that are to follow. In damaged data it can be anything, and memory for it is asked for before they are read.</summary>
        private int Count()
        {
            int n = Int();
            if (n < 0 || n > _b.Length) throw new InvalidDataException(n + " things cannot be right.");
            return n;
        }

        private string String()
        {
            int n = 0, shift = 0, c;
            do
            {
                c = _b[_at++];
                n |= (c & 127) << shift;
                shift += 7;
            }
            while (c > 127);
            _at += n;
            return Encoding.UTF8.GetString(_b, _at - n, n);
        }

        private object Plain(byte type)
        {
            int at = _at;
            switch (type)
            {
                case 1: _at += 1; return _b[at] != 0;
                case 2: _at += 1; return _b[at];
                case 6: _at += 8; return BitConverter.ToDouble(_b, at);
                case 7: _at += 2; return BitConverter.ToInt16(_b, at);
                case 8: _at += 4; return BitConverter.ToInt32(_b, at);
                case 9: _at += 8; return BitConverter.ToInt64(_b, at);
                case 10: _at += 1; return (sbyte)_b[at];
                case IsFloat: _at += 4; return BitConverter.ToSingle(_b, at);
                case 14: _at += 2; return BitConverter.ToUInt16(_b, at);
                case 15: _at += 4; return BitConverter.ToUInt32(_b, at);
                case 16: _at += 8; return BitConverter.ToUInt64(_b, at);
                case IsText: return String();
            }
            throw new InvalidDataException("Values of type " + type + " are not known.");
        }

        /// <summary>The kinds of n fields, and for the plain ones which plain type. Gives the last class that was named.</summary>
        private string Types(int n, out byte[] kinds, out byte[] plain)
        {
            string named = null;
            kinds = new byte[n];
            plain = new byte[n];
            Buffer.BlockCopy(_b, _at, kinds, 0, n);
            _at += n;
            for (int i = 0; i < n; i++)
            {
                if (kinds[i] == IsPlain || kinds[i] == IsPlainArray) plain[i] = _b[_at++];
                else if (kinds[i] == IsSystemClass) named = String();
                else if (kinds[i] == IsOwnClass) { named = String(); Int(); }
            }
            return named;
        }

        private object Fields(int id, Class c)
        {
            if (c.Numbers > 0)
            {
                if (id >= _begin.Length) Array.Resize(ref _begin, Math.Max(id + 1, _begin.Length * 2));
                if (_used + c.Numbers > _numbers.Length) Array.Resize(ref _numbers, _numbers.Length * 2);
                Buffer.BlockCopy(_b, _at, _numbers, _used * 4, c.Numbers * 4);
                _begin[id] = _used + 1;
                _used += c.Numbers;
                _at += c.Numbers * 4;
                return null;
            }
            Thing t = new Thing();
            t.Class = c;
            t.Values = new object[c.Fields.Length];
            _things[id] = t;
            for (int i = 0; i < t.Values.Length; i++) t.Values[i] = c.Kinds[i] == IsPlain ? Plain(c.Plain[i]) : Read();
            return t;
        }

        private Class Describe(byte record)
        {
            Class c = new Class();
            c.Name = String();
            c.Fields = new string[Count()];
            for (int i = 0; i < c.Fields.Length; i++) c.Places[c.Fields[i] = String()] = i;
            Types(c.Fields.Length, out c.Kinds, out c.Plain);
            if (record == 5) Int();
            string all = string.Join(" ", c.Fields);
            bool numbers = all == "x y z" || all == "x y z w" || all == "r g b a";
            if (numbers && Array.TrueForAll(c.Kinds, delegate(byte k) { return k == IsPlain; }) && Array.TrueForAll(c.Plain, delegate(byte p) { return p == IsFloat; })) c.Numbers = c.Fields.Length;
            return c;
        }

        /// <summary>Reads one thing, or a pointer to it, or a number of empty places.</summary>
        private object Read()
        {
            byte record = _b[_at++];
            _empty = 0;
            switch (record)
            {
                case 1: // An object of a class that has been described.
                {
                    int id = Id();
                    return Fields(id, _classes[Int()]);
                }
                case 4: // The same, with the description first: 5 for a class of a mod, 4 for one of .NET.
                case 5:
                {
                    int id = Id();
                    return Fields(id, _classes[id] = Describe(record));
                }
                case 6:
                {
                    int id = Id();
                    string text = String();
                    _things[id] = text;
                    return text;
                }
                case 7:
                    return List();
                case 8:
                    return Plain(_b[_at++]);
                case 9:
                {
                    Pointer p = new Pointer();
                    p.Id = Int();
                    return p;
                }
                case 10:
                    _empty = 1;
                    return null;
                case 12: // The name of a library. What it belongs to comes right after.
                    Int();
                    String();
                    return Read();
                case 13:
                    _empty = _b[_at++];
                    return null;
                case 14:
                    _empty = Count();
                    return null;
            }
            // There are also arrays of plain values, of texts and of any object. The old mod stores none.
            throw new InvalidDataException("Part " + record + " at " + (_at - 1) + " is not known.");
        }

        private object List()
        {
            int id = Id();
            if (_b[_at++] != 0 || Int() != 1) throw new InvalidDataException("A list has more than one row.");
            int n = Count();
            byte[] kind, plain;
            string of = Types(1, out kind, out plain);
            if (kind[0] == IsPlain) throw new InvalidDataException("A list of plain values is not known.");
            object list = of != null && of.EndsWith(".SerializableVector3", StringComparison.Ordinal) ? (object)Pointers(n) : All(n);
            _things[id] = list;
            return list;
        }

        private object[] All(int n)
        {
            object[] items = new object[n];
            for (int i = 0; i < n;)
            {
                object item = Read();
                if (item == null && _empty > 0) i += _empty;
                else items[i++] = item;
            }
            return items;
        }

        private PointList Pointers(int n)
        {
            if (_ids.Length < n) _ids = new int[n];
            bool inRow = true;
            for (int i = 0; i < n; i++)
            {
                if (_b[_at++] != 9) throw new InvalidDataException("A corner point is missing.");
                _ids[i] = Int();
                if (_ids[i] != _ids[0] + i) inRow = false;
            }
            PointList list = new PointList();
            list.Count = n;
            if (n > 0) list.First = _ids[0];
            if (!inRow)
            {
                list.Ids = new int[n];
                Array.Copy(_ids, list.Ids, n);
            }
            return list;
        }
    }
}
