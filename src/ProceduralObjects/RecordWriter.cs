using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Writes objects and layers byte for byte the way BinaryFormatter in the game does it for the old mod, only ten times as fast. Everything
    /// gets a number the first time it is mentioned, and what is mentioned waits in a queue until it is written itself.
    /// </summary>
    internal sealed class RecordWriter
    {
        private enum What { Object, Position, Rotation, Color, Points, Row, Text, FieldList, FieldItems, Field, ModuleList, ModuleItems, Module, Comparer, Pairs, Layer }

        private struct Waiting
        {
            public What What;
            public int Id;
            public object Thing;
        }

        /// <summary>What a field of a class holds: a plain value by its number, a text, or something of a class.</summary>
        private sealed class Spec
        {
            public byte Kind, Plain;
            public string Class;
        }

        // The old mod names its library in the type of a list with number and all. With another number it cannot read a text.
        private const string Net = ", mscorlib, Version=2.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089";
        private const string Ours = ", " + Record.Library + ", Version=1.0.0.0, Culture=neutral, PublicKeyToken=null";
        private const string Texts = "[[System.String" + Net + "],[System.String" + Net + "]]";
        private const string ModuleClass = "System.Collections.Generic.Dictionary`2" + Texts, PairClass = "System.Collections.Generic.KeyValuePair`2" + Texts;
        private const string ComparerClass = "System.Collections.Generic.GenericEqualityComparer`1[[System.String" + Net + "]]";
        private const string ModuleListClass = "System.Collections.Generic.List`1[[" + ModuleClass + Net + "]]", FieldListClass = "System.Collections.Generic.List`1[[" + Record.FieldClass + Ours + "]]";

        private static readonly Spec Bool = Plain(1), Byte8 = Plain(2), Int32 = Plain(8), Single = Plain(11), UInt32 = Plain(15);
        private static readonly Spec String = new Spec { Kind = 1 };
        private static readonly Spec Rotation = Own(Record.RotationClass), Color = Own(Record.ColorClass);

        private static readonly Spec[] ObjectSpecs =
        {
            Int32, Int32, Byte8, String, String, String, Single, Single, Bool, Bool, Bool, Bool, Bool, UInt32, Int32, Bool, Own(Record.PointClass),
            Rotation, Own(Record.PointClass + "[]"), Own(Record.MeshDataClass), Color, Own(Record.VisibilityClass), Own(Record.SmoothingClass), Own(Record.TextClass), System(ModuleListClass)
        };
        private static readonly Spec[] FieldSpecs =
        {
            String, String, UInt32, UInt32, UInt32, UInt32, UInt32, Byte8, Byte8, Own(Record.StyleClass), Single, Single, Single, Single, Rotation, Color, Color
        };
        private static readonly Spec[] LayerSpecs = { String, Bool, UInt32 };
        private static readonly Spec[] NumberSpecs = { Single, Single, Single, Single };
        private static readonly Spec[] TextSpecs = { System(FieldListClass) }, EnumSpecs = { Int32 };
        private static readonly Spec[] FieldListSpecs = { Own(Record.FieldClass + "[]"), Int32, Int32 }, ModuleListSpecs = { System(ModuleClass + "[]"), Int32, Int32 };
        private static readonly Spec[] ModuleSpecs = { Int32, System(ComparerClass), Int32, System(PairClass + "[]") }, PairSpecs = { String, String };

        private readonly bool _withoutNoShadow;
        private byte[] _b = new byte[1 << 16];
        private int _at;
        private int _next = 1;
        private readonly Queue<Waiting> _queue = new Queue<Waiting>();
        private readonly Dictionary<string, int> _texts = new Dictionary<string, int>(new SameText());
        /// <summary>The first object of each class. The later ones point to it instead of describing the class again.</summary>
        private readonly Dictionary<string, int> _classes = new Dictionary<string, int>();
        private int _library, _unity;
        // Every empty list has the same items, and all modules the same comparer.
        private int _noFields, _noModules, _comparer;
        private readonly float[] _one = new float[1];

        public RecordWriter() { }

        /// <summary>The version of the old mod that saved the cities we have did not know the field for shadows yet. The tests leave it out to compare every byte.</summary>
        public RecordWriter(bool withoutNoShadow) { _withoutNoShadow = withoutNoShadow; }

        private static Spec Plain(byte type) { return new Spec { Plain = type }; }
        private static Spec Own(string name) { return new Spec { Kind = 4, Class = name }; }
        private static Spec System(string name) { return new Spec { Kind = 3, Class = name }; }

        public byte[] Objects(IList<StoredObject> objects)
        {
            // Room for the points at least, so it is not copied again and again while it grows.
            int points = 0;
            foreach (StoredObject o in objects) if (o.Points != null) points += o.Points.Length / 3;
            Need(points * 26 + objects.Count * 400);
            return Write(What.Object, Record.ObjectClass, objects);
        }

        public byte[] Layers(IList<StoredLayer> layers) { return Write(What.Layer, Record.LayerClass, layers); }

        private byte[] Write<T>(What what, string of, IList<T> things) where T : class
        {
            Byte(0);
            Int(1);
            Int(-1);
            Int(1);
            Int(0);
            int id = _next++;
            Library(ref _library, Record.Library);
            List(id, things.Count, Own(of));
            foreach (T thing in things) Later(what, thing);
            while (_queue.Count > 0)
            {
                Waiting w = _queue.Dequeue();
                Write(w);
            }
            Byte(11);
            byte[] all = new byte[_at];
            Buffer.BlockCopy(_b, 0, all, 0, _at);
            return all;
        }

        private void Write(Waiting w)
        {
            switch (w.What)
            {
                case What.Object: Object(w.Id, (StoredObject)w.Thing); break;
                case What.Position: Numbers(w.Id, Record.PointClass, Record.PointFields, (float[])w.Thing); break;
                case What.Rotation: Numbers(w.Id, Record.RotationClass, Record.RotationFields, (float[])w.Thing); break;
                case What.Color: Numbers(w.Id, Record.ColorClass, Record.ColorFields, (float[])w.Thing); break;
                case What.Points: Points(w.Id, (float[])w.Thing); break;
                case What.Row: Row(w.Id, (float[])w.Thing); break;
                case What.Text:
                    Begin(w.Id, Record.TextClass, Record.TextFields, TextSpecs);
                    Later(What.FieldList, w.Thing);
                    break;
                case What.FieldList:
                {
                    int count = ((List<StoredField>)w.Thing).Count;
                    Begin(w.Id, FieldListClass, Record.ListFields, FieldListSpecs);
                    if (count > 0) Later(What.FieldItems, w.Thing);
                    else Shared(ref _noFields, What.FieldItems, w.Thing);
                    Int(count);
                    Int(count);
                    break;
                }
                case What.FieldItems:
                {
                    List<StoredField> fields = (List<StoredField>)w.Thing;
                    List(w.Id, Room(fields.Count), Own(Record.FieldClass));
                    foreach (StoredField f in fields) Later(What.Field, f);
                    Empty(Room(fields.Count) - fields.Count);
                    break;
                }
                case What.Field: Field(w.Id, (StoredField)w.Thing); break;
                case What.ModuleList:
                {
                    int count = ((List<StoredModule>)w.Thing).Count;
                    Begin(w.Id, ModuleListClass, Record.ListFields, ModuleListSpecs);
                    if (count > 0) Later(What.ModuleItems, w.Thing);
                    else Shared(ref _noModules, What.ModuleItems, w.Thing);
                    Int(count);
                    Int(count);
                    break;
                }
                case What.ModuleItems:
                {
                    List<StoredModule> modules = (List<StoredModule>)w.Thing;
                    List(w.Id, Room(modules.Count), System(ModuleClass));
                    foreach (StoredModule m in modules) Later(What.Module, m);
                    Empty(Room(modules.Count) - modules.Count);
                    break;
                }
                case What.Module:
                {
                    int count = ((StoredModule)w.Thing).Names.Length;
                    Begin(w.Id, ModuleClass, Record.ModuleFields, ModuleSpecs);
                    Int(count);
                    Shared(ref _comparer, What.Comparer, null);
                    Int(Slots(count));
                    Later(What.Pairs, w.Thing);
                    break;
                }
                case What.Comparer: Begin(w.Id, ComparerClass, new string[0], new Spec[0]); break;
                case What.Pairs:
                {
                    StoredModule m = (StoredModule)w.Thing;
                    List(w.Id, m.Names.Length, System(PairClass));
                    for (int i = 0; i < m.Names.Length; i++)
                    {
                        Begin(_next++, PairClass, Record.PairFields, PairSpecs);
                        Text(m.Names[i]);
                        Text(m.Values[i]);
                    }
                    break;
                }
                case What.Layer:
                {
                    StoredLayer l = (StoredLayer)w.Thing;
                    Begin(w.Id, Record.LayerClass, Record.LayerFields, LayerSpecs);
                    Text(l.Name);
                    Flag(l.Hidden);
                    Int((int)l.Id);
                    break;
                }
            }
        }

        private void Object(int id, StoredObject o)
        {
            Begin(id, Record.ObjectClass, Record.ObjectFields, ObjectSpecs);
            Int(o.Id);
            Int(o.Tiling);
            Byte(o.Form);
            Text(o.Asset);
            Text(o.Kind);
            Text(o.Picture);
            Float(o.RenderDistance);
            Float(o.Scale);
            Flag(o.HasPicture);
            Flag(o.FixedPicture);
            Flag(o.Flipped);
            if (!_withoutNoShadow) Flag(o.NoShadow);
            Flag(o.FixedRenderDistance);
            Int((int)o.Layer);
            Int(o.Group);
            Flag(o.InGroup);
            Later(What.Position, o.Position);
            Later(What.Rotation, o.Rotation);
            Later(What.Points, o.Points);
            Byte(10);
            Later(What.Color, o.Color);
            Enum(Record.VisibilityClass, o.Visibility);
            Enum(Record.SmoothingClass, o.Smoothing);
            Later(What.Text, o.Fields);
            Later(What.ModuleList, Movement.Saved(o));
        }

        private void Field(int id, StoredField f)
        {
            if (!_classes.ContainsKey(Record.FieldClass)) Library(ref _unity, "UnityEngine");
            Begin(id, Record.FieldClass, Record.FieldFields, FieldSpecs);
            Text(f.Text);
            Text(f.Font);
            Int((int)f.Spacing);
            Int((int)f.Size);
            Int((int)f.Width);
            Int((int)f.Height);
            Int((int)f.Border);
            Byte(f.Turn);
            Byte(f.Kind);
            Enum(Record.StyleClass, f.Style);
            Float(f.X);
            Float(f.Y);
            Float(f.ScaleX);
            Float(f.ScaleY);
            Later(What.Rotation, f.OldColor);
            Later(What.Color, f.Color);
            Later(What.Color, f.BorderColor);
        }

        // Corner points

        private void Points(int id, float[] points)
        {
            int count = points.Length / 3;
            List(id, count, Own(Record.PointClass));
            if (count == 0) return;
            Waiting w = new Waiting();
            w.What = What.Row;
            w.Id = _next;
            w.Thing = points;
            _queue.Enqueue(w);
            Need(count * 5);
            for (int i = 0; i < count; i++)
            {
                _b[_at++] = 9;
                Put(_next++);
            }
        }

        /// <summary>All points of one object, from the number of the first one.</summary>
        private void Row(int first, float[] points)
        {
            int count = points.Length / 3, done = 0;
            if (!_classes.ContainsKey(Record.PointClass))
            {
                Numbers(first, Record.PointClass, Record.PointFields, new float[] { points[0], points[1], points[2] });
                done = 1;
            }
            int of = _classes[Record.PointClass];
            Need((count - done) * 21);
            for (int i = done; i < count; i++)
            {
                _b[_at++] = 1;
                Put(first + i);
                Put(of);
                Buffer.BlockCopy(points, i * 12, _b, _at, 12);
                _at += 12;
            }
        }

        private void Numbers(int id, string of, string[] fields, float[] numbers)
        {
            Begin(id, of, fields, NumberSpecs);
            Need(numbers.Length * 4);
            Buffer.BlockCopy(numbers, 0, _b, _at, numbers.Length * 4);
            _at += numbers.Length * 4;
        }

        // Lists

        private void List(int id, int count, Spec of)
        {
            Byte(7);
            Int(id);
            Byte(0);
            Int(1);
            Int(count);
            Byte(of.Kind);
            Type(of);
        }

        /// <summary>A list in the old mod keeps room for more: 4, 8, 16 and so on.</summary>
        private static int Room(int count)
        {
            int room = count == 0 ? 0 : 4;
            while (room < count) room *= 2;
            return room;
        }

        private void Empty(int places)
        {
            if (places > 255) { Byte(14); Int(places); }
            else if (places > 2) { Byte(13); Byte((byte)places); }
            else for (int i = 0; i < places; i++) Byte(10);
        }

        /// <summary>The size of the table that names and values are kept in. It is only a hint for the one who reads them.</summary>
        private static int Slots(int count)
        {
            foreach (int slots in new int[] { 12, 37, 109, 251, 557, 1237 }) if (count <= (int)(slots * 0.9f)) return slots;
            return count * 2;
        }

        // Things that are mentioned

        private void Later(What what, object thing)
        {
            if (thing == null) { Byte(10); return; }
            Waiting w = new Waiting();
            w.What = what;
            w.Id = _next++;
            w.Thing = thing;
            _queue.Enqueue(w);
            Byte(9);
            Int(w.Id);
        }

        /// <summary>Something that many point to and that is written once.</summary>
        private void Shared(ref int id, What what, object thing)
        {
            if (id == 0)
            {
                Waiting w = new Waiting();
                w.What = what;
                w.Id = id = _next++;
                w.Thing = thing;
                _queue.Enqueue(w);
            }
            Byte(9);
            Int(id);
        }

        private void Text(string text)
        {
            int id;
            if (text == null) Byte(10);
            else if (_texts.TryGetValue(text, out id)) { Byte(9); Int(id); }
            else
            {
                Byte(6);
                Int(_texts[text] = _next++);
                Characters(text);
            }
        }

        private void Enum(string of, int value)
        {
            Begin(_next++, of, Record.EnumFields, EnumSpecs);
            Int(value);
        }

        // Classes

        /// <summary>Begins an object. The first one of a class describes it.</summary>
        private void Begin(int id, string of, string[] fields, Spec[] specs)
        {
            int first;
            if (_classes.TryGetValue(of, out first))
            {
                Byte(1);
                Int(id);
                Int(first);
                return;
            }
            _classes[of] = id;
            int library = of == Record.StyleClass ? _unity : of.StartsWith(Record.Library, StringComparison.Ordinal) ? _library : 0;
            Byte(library == 0 ? (byte)4 : (byte)5);
            Int(id);
            Characters(of);
            List<int> kept = new List<int>();
            for (int i = 0; i < fields.Length; i++) if (!_withoutNoShadow || fields[i] != "disableCastShadows") kept.Add(i);
            Int(kept.Count);
            foreach (int i in kept) Characters(fields[i]);
            foreach (int i in kept) Byte(specs[i].Kind);
            foreach (int i in kept) Type(specs[i]);
            if (library != 0) Int(library);
        }

        private void Type(Spec s)
        {
            if (s.Kind == 0) Byte(s.Plain);
            if (s.Class == null) return;
            Characters(s.Class);
            if (s.Kind == 4) Int(s.Class == Record.StyleClass ? _unity : _library);
        }

        private void Library(ref int id, string name)
        {
            id = _next++;
            Byte(12);
            Int(id);
            Characters(name);
        }

        // Bytes

        private void Need(int more)
        {
            if (_at + more > _b.Length) Array.Resize(ref _b, Math.Max(_at + more, _b.Length * 2));
        }

        private void Byte(byte value)
        {
            Need(1);
            _b[_at++] = value;
        }

        private void Flag(bool value) { Byte(value ? (byte)1 : (byte)0); }

        private void Int(int value)
        {
            Need(4);
            Put(value);
        }

        private void Put(int value)
        {
            _b[_at] = (byte)value;
            _b[_at + 1] = (byte)(value >> 8);
            _b[_at + 2] = (byte)(value >> 16);
            _b[_at + 3] = (byte)(value >> 24);
            _at += 4;
        }

        private void Float(float value)
        {
            Need(4);
            _one[0] = value;
            Buffer.BlockCopy(_one, 0, _b, _at, 4);
            _at += 4;
        }

        private void Characters(string text)
        {
            int n = Encoding.UTF8.GetByteCount(text);
            for (int left = n; ; left >>= 7)
            {
                if (left < 128) { Byte((byte)left); break; }
                Byte((byte)(left | 128));
            }
            Need(n);
            Encoding.UTF8.GetBytes(text, 0, text.Length, _b, _at);
            _at += n;
        }

        /// <summary>Two texts are one only when they are the same one in memory, like BinaryFormatter sees it. It is also faster.</summary>
        private sealed class SameText : IEqualityComparer<string>
        {
            public bool Equals(string a, string b) { return ReferenceEquals(a, b); }
            public int GetHashCode(string s) { return RuntimeHelpers.GetHashCode(s); }
        }
    }
}
