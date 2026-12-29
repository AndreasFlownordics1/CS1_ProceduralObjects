using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// One object or more in a file of their own, so that they can be used in any city. It is the kind of file the old mod exports: what was
    /// made with that one is read here, and it can read ours. It passes by the few lines that only we know.
    /// </summary>
    public sealed class Parcel
    {
        /// <summary>What the name of such a file ends with.</summary>
        public const string End = ".pobj";
        private const string Several = "externaltype", Title = "name", Swap = "substituteForConversionOf", Stands = "absPosition", Beside = "relativePosition", Follows = "parenting", Painted = "CS1_painted", Glows = "CS1_glows", Slopes = "CS1_follows_ground", Hangs = "CS1_above";
        private const string Module = "MODULE", AsAsset = "ORIGINALMODEL", Count = "VERTICES ", Point = "vertex ", Letters = "textParam:", Area = "colorRect:", Is = " = ";
        /// <summary>The names the old mod has for its own numbers.</summary>
        private static readonly string[] Smoothings = { "Tolerance60", "None", "Default", "Tolerance30", "Tolerance0" }, Times = { "Always", "NightOnly", "DayOnly" };
        /// <summary>How many meters a picture covers when nothing is said about it, and how far away a prop or a building is seen then.</summary>
        private const int UsualTiling = 8, FarProp = 1400, FarBuilding = 2000;

        public string Name;
        /// <summary>The objects stand where they stood on the map. Otherwise their places are only counted from the first one.</summary>
        public bool HasPlaces;
        /// <summary>Its maker wants it to stand in its own place, on the map it was made for.</summary>
        public bool Stays;
        /// <summary>The asset that it is used instead of, each time the player makes something of that one. Null for most.</summary>
        public string Instead;
        /// <summary>How far its lowest point was above the ground, in meters. It hangs as high wherever it is put.</summary>
        public float Above;
        /// <summary>Numbered from 0. A group is led by the number of its leader.</summary>
        public readonly List<StoredObject> Objects = new List<StoredObject>();
        /// <summary>How many objects in the file could not be read.</summary>
        public int Lost;

        /// <summary>Takes copies of objects from a city. What is left of a group is only one when its leader and somebody else are among them.</summary>
        public static Parcel Of(string name, IList<StoredObject> objects)
        {
            Parcel p = new Parcel { Name = name, HasPlaces = true };
            Dictionary<int, int> numbers = new Dictionary<int, int>();
            for (int i = 0; i < objects.Count; i++) if (objects[i].InGroup && objects[i].Group == StoredObject.Root) numbers[objects[i].Id] = i;
            bool[] leads = new bool[objects.Count];
            foreach (StoredObject o in objects)
            {
                int i;
                if (o.InGroup && o.Group != StoredObject.Root && numbers.TryGetValue(o.Group, out i)) leads[i] = true;
            }
            for (int i = 0; i < objects.Count; i++)
            {
                StoredObject o = objects[i].Copy();
                int leader = 0;
                o.InGroup = o.InGroup && (o.Group == StoredObject.Root ? leads[i] : numbers.TryGetValue(o.Group, out leader));
                o.Group = !o.InGroup ? 0 : leads[i] ? StoredObject.Root : leader;
                o.Id = i;
                // It belongs to the city and not to the object.
                o.Layer = 0;
                p.Objects.Add(o);
            }
            return p;
        }

        /// <summary>The asset of the object that stands for all of them: the one that leads, or else the first that is not a plain shape. Null when there is none.</summary>
        public string Leader
        {
            get
            {
                foreach (StoredObject o in Objects) if (o.InGroup && o.Group == StoredObject.Root && Shapes.Known(o.Asset) == null) return o.Asset;
                foreach (StoredObject o in Objects) if (Shapes.Known(o.Asset) == null) return o.Asset;
                return null;
            }
        }

        // Writing

        /// <param name="isSurface">Whether an object is made from an asset for the ground. The old mod asks for it.</param>
        public void Write(TextWriter to, Predicate<StoredObject> isSurface)
        {
            bool one = Objects.Count == 1 && !Stays;
            if (!one) Line(to, Several, Stays ? "static" : "selection");
            Line(to, Title, OneLine(Name));
            if (Instead != null) Line(to, Swap, Instead);
            if (Above != 0f) Line(to, Hangs, Text(Above));
            foreach (StoredObject o in Objects)
            {
                if (!one) { to.WriteLine("OBJECT"); to.WriteLine("{"); }
                Write(to, o, one, isSurface(o));
                if (!one) to.WriteLine("}");
            }
        }

        private void Write(TextWriter to, StoredObject o, bool one, bool surface)
        {
            Line(to, "baseInfoType", o.Kind);
            Line(to, "basePrefabName", o.Asset);
            if (HasPlaces) Line(to, Stands, Text(o.Position));
            if (!one && !Stays) Line(to, Beside, Text(new float[] { o.Position[0] - Objects[0].Position[0], o.Position[1] - Objects[0].Position[1], o.Position[2] - Objects[0].Position[2] }));
            Line(to, "isPloppableAsphalt", Text(surface));
            if (!one) Line(to, Follows, Text(o.Id) + ";" + Text(o.InGroup ? o.Group : StoredObject.Root));
            Line(to, "customTexture", o.HasPicture && PictureIndex.Names(o.Picture) ? OneLine(o.Picture) : "null");
            Line(to, "renderDistance", Text(o.RenderDistance));
            Line(to, "renderDistLocked", Text(o.FixedRenderDistance));
            Line(to, "rotation", Text(o.Rotation));
            Line(to, "disableRecalculation", Text(o.FixedPicture));
            if (o.Tiling != 0 && o.Tiling != UsualTiling) Line(to, "tilingFactor", Text(o.Tiling));
            if (o.Color != null) Line(to, "color", Text(o.Color));
            Line(to, "flipFaces", Text(o.Flipped));
            Line(to, "disableCastShadows", Text(o.NoShadow));
            Line(to, "normalsRecalc", Word(Smoothings, o.Smoothing));
            Line(to, "visibility", Word(Times, o.Visibility));
            if (o.Painted != null) Line(to, Painted, Text(o.Painted));
            if (o.Glow) Line(to, Glows, Text(true));
            if (o.Follows) Line(to, Slopes, Text(true));
            if (o.Fields != null) foreach (StoredField f in o.Fields) to.WriteLine(Field(f));
            // The places in a movement are on the map, so they have to belong to where the object stands now.
            List<StoredModule> modules = Movement.Everywhere(o);
            if (modules != null)
                foreach (StoredModule m in modules)
                {
                    to.WriteLine(Module);
                    to.WriteLine("{");
                    for (int i = 0; i < m.Names.Length; i++) Line(to, m.Names[i], OneLine(i < m.Values.Length ? m.Values[i] : null));
                    to.WriteLine("}");
                }
            if (o.Points == null || o.Form == StoredObject.AssetForm) { to.WriteLine(AsAsset); return; }
            float scale = o.Scale == 0f ? 1f : o.Scale;
            to.WriteLine(Count + Text(o.Points.Length / 3));
            for (int i = 0; i + 2 < o.Points.Length; i += 3) Line(to, Point + Text(i / 3), Text(new float[] { o.Points[i] * scale, o.Points[i + 1] * scale, o.Points[i + 2] * scale }));
        }

        private static string Field(StoredField f)
        {
            string at = " m_x:" + Text(f.X) + " m_y:" + Text(f.Y), color = Text(f.Color ?? f.OldColor ?? White);
            if (f.Kind == StoredField.Rectangle)
                return Area + at + " m_width:" + f.Width + " m_height:" + f.Height + (f.Border == 0 ? "" : " m_borderSize:" + f.Border + " m_borderColor:" + Text(f.BorderColor ?? White)) + " m_color:" + color;
            return Letters + " m_font:" + OneLine(f.Font) + " m_size:" + f.Size + " m_spacing:" + f.Spacing + " m_style:" + f.Style + at + " m_scaleX:" + Text(f.ScaleX) + " m_scaleY:" + Text(f.ScaleY)
                + " m_rotation:" + f.Turn + " m_fontcolor:" + color + " m_text:" + OneLine(f.Text);
        }

        private static float[] White { get { return new float[] { 1f, 1f, 1f, 1f }; } }

        private static void Line(TextWriter to, string name, string value) { to.WriteLine(name + Is + value); }
        private static string Text(int v) { return v.ToString(CultureInfo.InvariantCulture); }
        private static string Text(bool v) { return v ? "True" : "False"; }
        private static string Text(float v) { return Digits.Of(v); }
        private static string Text(float[] v) { return "(" + string.Join(", ", Array.ConvertAll<float, string>(v, Text)) + ")"; }
        private static string Word(string[] words, int number) { return number >= 0 && number < words.Length ? words[number] : Text(number); }
        /// <summary>Nothing in the file may go on in the next line.</summary>
        private static string OneLine(string s) { return s == null ? "" : s.Replace("\r", "").Replace('\n', ' '); }

        // Reading

        /// <summary>One object while it is read.</summary>
        private sealed class Part
        {
            public readonly StoredObject Object = new StoredObject { Kind = StoredObject.Prop, Picture = "", Form = StoredObject.AssetForm, Scale = 1f, Tiling = UsualTiling, Rotation = new float[] { 0f, 0f, 0f, 1f }, RenderDistance = -1f, Modules = new List<StoredModule>() };
            public float[] At, Beside;
            public int Number = -1, Leader = -1, Missing;
        }

        /// <summary>Reads such a file. What cannot be read is left out and counted.</summary>
        public static Parcel Read(TextReader from)
        {
            Parcel p = new Parcel();
            List<Part> parts = new List<Part>();
            Part part = null;
            bool several = false, module = false;
            List<string> names = null, values = null;
            for (string raw = from.ReadLine(); raw != null; raw = from.ReadLine())
            {
                string line = raw.Trim();
                if (names != null)
                {
                    if (line == "{") continue;
                    int to = line.IndexOf(Is, StringComparison.Ordinal);
                    if (line == "}")
                    {
                        part.Object.Modules.Add(new StoredModule { Names = names.ToArray(), Values = values.ToArray() });
                        names = null;
                    }
                    else if (to > 0) { names.Add(line.Substring(0, to).Trim()); values.Add(line.Substring(to + Is.Length).Trim()); }
                    // A name without a value has lost the space at its end.
                    else if (line.EndsWith(" =", StringComparison.Ordinal)) { names.Add(line.Substring(0, line.Length - 2).Trim()); values.Add(""); }
                    continue;
                }
                if (line == Module) { module = true; continue; }
                if (line == "{")
                {
                    if (module && part != null) { names = new List<string>(); values = new List<string>(); }
                    else parts.Add(part = new Part());
                    module = false;
                    continue;
                }
                module = false;
                if (line == "}") { part = null; continue; }
                int split = line.IndexOf(Is, StringComparison.Ordinal);
                string name = split < 0 ? line : line.Substring(0, split).Trim(), value = split < 0 ? "" : line.Substring(split + Is.Length).Trim();
                if (split < 0 && line.EndsWith(" =", StringComparison.Ordinal)) name = line.Substring(0, line.Length - 2).Trim();
                if (name == Several) { several = true; p.Stays = value == "static"; continue; }
                if (name == Title) { p.Name = value; continue; }
                if (string.Equals(name, Swap, StringComparison.OrdinalIgnoreCase)) { p.Instead = value.Length == 0 ? null : value; continue; }
                if (name == Hangs) { float[] above = Numbers(value, 1); if (above != null) p.Above = above[0]; continue; }
                if (line.Length == 0 || line == "OBJECT") continue;
                // A file with one object has it standing free.
                if (part == null) { if (several) continue; parts.Add(part = new Part()); }
                // The spaces at the end of a text belong to it.
                Take(part, line.StartsWith(Letters, StringComparison.Ordinal) ? raw.TrimStart() : line, name, value);
            }
            p.Finish(parts);
            return p;
        }

        private static void Take(Part part, string line, string name, string value)
        {
            StoredObject o = part.Object;
            float[] v;
            int i;
            if (line.StartsWith(Point, StringComparison.Ordinal))
            {
                if (o.Points == null || !int.TryParse(name.Substring(Point.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out i) || i < 0 || i * 3 + 2 >= o.Points.Length || (v = Numbers(value, 3)) == null) return;
                if (float.IsNaN(o.Points[i * 3])) part.Missing--;
                Array.Copy(v, 0, o.Points, i * 3, 3);
                return;
            }
            if (line.StartsWith(Count, StringComparison.Ordinal))
            {
                if (!int.TryParse(line.Substring(Count.Length).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out i) || i < 0 || i > MostPoints) { part.Missing = 1; return; }
                o.Form = StoredObject.OwnForm;
                o.Points = new float[i * 3];
                for (int k = 0; k < i; k++) o.Points[k * 3] = float.NaN;
                part.Missing = i;
                return;
            }
            if (line.StartsWith(Letters, StringComparison.Ordinal) || line.StartsWith(Area, StringComparison.Ordinal))
            {
                StoredField f = Field(line);
                if (f != null) (o.Fields ?? (o.Fields = new List<StoredField>())).Add(f);
                return;
            }
            switch (name)
            {
                case AsAsset: o.Form = StoredObject.AssetForm; o.Points = null; part.Missing = 0; break;
                case "baseInfoType": o.Kind = value; break;
                case "basePrefabName": o.Asset = value; break;
                case Stands: part.At = Numbers(value, 3); break;
                case Beside: part.Beside = Numbers(value, 3); break;
                case Follows:
                    string[] both = value.Split(';');
                    if (both.Length == 2 && int.TryParse(both[0].Trim(), out part.Number) && int.TryParse(both[1].Trim(), out i)) part.Leader = i;
                    break;
                case "customTexture": o.HasPicture = PictureIndex.Names(value); o.Picture = o.HasPicture ? value : ""; break;
                case "renderDistance": if ((v = Numbers(value, 1)) != null) o.RenderDistance = v[0]; break;
                case "renderDistLocked": o.FixedRenderDistance = Truth(value); break;
                case "rotation": if ((v = Numbers(value, 4)) != null) o.Rotation = v; break;
                case "disableRecalculation": o.FixedPicture = Truth(value); break;
                case "tilingFactor": if (int.TryParse(value, out i)) o.Tiling = i; break;
                case "color": o.Color = Color(value); break;
                case "flipFaces": o.Flipped = Truth(value); break;
                case "disableCastShadows": o.NoShadow = Truth(value); break;
                case "normalsRecalc": o.Smoothing = Number(Smoothings, value); break;
                case "visibility": o.Visibility = Number(Times, value); break;
                case Painted: o.Painted = Numbers(value, 3); break;
                case Glows: o.Glow = Truth(value); break;
                case Slopes: o.Follows = Truth(value); break;
            }
        }

        /// <summary>Unity cannot have more in one mesh.</summary>
        private const int MostPoints = 65535;

        private void Finish(List<Part> parts)
        {
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                StoredObject o = parts[i].Object;
                // The old mod never closes a file with one prop that has the shape of its asset, so the last lines can be missing there.
                bool building = o.Kind == StoredObject.Building;
                if (!string.IsNullOrEmpty(o.Asset) && (building || o.Kind == StoredObject.Prop) && parts[i].Missing == 0 && (o.Points != null || !building)) continue;
                parts.RemoveAt(i);
                Lost++;
            }
            HasPlaces = parts.Count > 0 && parts.TrueForAll(delegate(Part p) { return p.At != null; });
            for (int i = 0; i < parts.Count; i++)
            {
                StoredObject o = parts[i].Object;
                o.Id = i;
                o.Position = HasPlaces ? parts[i].At : parts[i].Beside ?? new float[3];
                if (o.RenderDistance < 0f) o.RenderDistance = o.Kind == StoredObject.Building ? FarBuilding : FarProp;
                foreach (StoredModule m in o.Modules)
                {
                    m.Position = HasPlaces ? o.Position : Movement.Stood(m) ?? o.Position;
                    m.Rotation = o.Rotation;
                }
                int leader = parts[i].Leader < 0 ? -1 : parts.FindIndex(delegate(Part p) { return p.Number == parts[i].Leader; });
                if (leader >= 0 && leader != i && parts[leader].Leader < 0)
                {
                    o.InGroup = parts[leader].Object.InGroup = true;
                    o.Group = leader;
                    parts[leader].Object.Group = StoredObject.Root;
                }
                Objects.Add(o);
            }
        }

        private static StoredField Field(string line)
        {
            StoredField f = new StoredField { Kind = line.StartsWith(Area, StringComparison.Ordinal) ? StoredField.Rectangle : StoredField.Letters, Text = "", Font = Fonts.Usual, Size = 20, Spacing = 2, ScaleX = 1f, ScaleY = 1f, Color = White, BorderColor = White };
            const string text = " m_text:";
            // The text is the last, and there can be anything in it.
            int words = f.Kind == StoredField.Letters ? line.IndexOf(text, StringComparison.Ordinal) : -1;
            if (words >= 0) f.Text = line.Substring(words + text.Length);
            foreach (string part in (words < 0 ? line : line.Substring(0, words)).Split(new string[] { " m_" }, StringSplitOptions.None))
            {
                int colon = part.IndexOf(':');
                if (colon < 0) continue;
                string value = part.Substring(colon + 1).Trim();
                float[] v;
                switch (part.Substring(0, colon))
                {
                    case "font": f.Font = value; break;
                    case "size": uint.TryParse(value, out f.Size); break;
                    case "spacing": uint.TryParse(value, out f.Spacing); break;
                    case "style": int.TryParse(value, out f.Style); break;
                    case "x": if ((v = Numbers(value, 1)) != null) f.X = v[0]; break;
                    case "y": if ((v = Numbers(value, 1)) != null) f.Y = v[0]; break;
                    case "scaleX": if ((v = Numbers(value, 1)) != null) f.ScaleX = v[0]; break;
                    case "scaleY": if ((v = Numbers(value, 1)) != null) f.ScaleY = v[0]; break;
                    case "rotation": byte.TryParse(value, out f.Turn); break;
                    case "width": uint.TryParse(value, out f.Width); break;
                    case "height": uint.TryParse(value, out f.Height); break;
                    case "borderSize": uint.TryParse(value, out f.Border); break;
                    case "borderColor": f.BorderColor = Color(value) ?? White; break;
                    case "fontcolor":
                    case "color": f.Color = Color(value) ?? White; break;
                }
            }
            return f;
        }

        private static bool Truth(string value) { return value.Equals("true", StringComparison.OrdinalIgnoreCase); }

        private static int Number(string[] words, string value)
        {
            int i = Array.FindIndex(words, delegate(string w) { return w.Equals(value, StringComparison.OrdinalIgnoreCase); });
            return i >= 0 ? i : int.TryParse(value, out i) ? i : 0;
        }

        private static float[] Color(string value)
        {
            if (value.StartsWith("RGBA", StringComparison.Ordinal)) value = value.Substring(4);
            float[] v = Numbers(value, 4);
            if (v != null || (v = Numbers(value, 3)) == null) return v;
            return new float[] { v[0], v[1], v[2], 1f };
        }

        /// <summary>
        /// Reads (1.5, 2, 3). The old mod writes numbers the way the computer does, so on many there is a comma in them: (1,5, 2, 3). It always has
        /// a space between two of them.
        /// </summary>
        /// <returns>Null when there is not this many.</returns>
        private static float[] Numbers(string value, int count)
        {
            string[] parts = value.Trim('(', ')', ' ').Split(new string[] { ", " }, StringSplitOptions.None);
            // Somebody may have written it by hand.
            if (parts.Length != count) parts = value.Trim('(', ')', ' ').Split(',');
            if (parts.Length != count) return null;
            float[] v = new float[count];
            for (int i = 0; i < count; i++)
                if (!float.TryParse(parts[i].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || float.IsNaN(v[i]) || float.IsInfinity(v[i])) return null;
            return v;
        }

        // The file

        /// <summary>Reads only the first lines of a file, to see what it is.</summary>
        /// <returns>Null when it is not such a file, or when nothing is in it.</returns>
        public static Parcel Head(TextReader from)
        {
            StringBuilder first = new StringBuilder();
            string line;
            // As far as the old mod looks.
            for (int i = 0; i < 12 && (line = from.ReadLine()) != null; i++) if (line.Trim() == "{") break; else first.AppendLine(line);
            Parcel p = Read(new StringReader(first.ToString()));
            return p.Name == null ? null : p;
        }

        /// <summary>A name for the file. Players write all kinds of things in a name.</summary>
        public static string FileName(string name) { return Backup.Clean(name, "Thing") + End; }

        /// <summary>The lines of a file with another name in it. Everything else stays as it is, also what we do not know.</summary>
        public static string[] Renamed(string[] lines, string name) { return With(lines, Title, OneLine(name), true); }

        /// <summary>The lines of a file that is used instead of an asset from now on.</summary>
        /// <param name="asset">Null when it is not any more.</param>
        public static string[] Used(string[] lines, string asset) { return With(lines, Swap, asset, false); }

        private static string[] With(string[] lines, string name, string value, bool first)
        {
            List<string> all = new List<string>(lines);
            int at = all.FindIndex(delegate(string l) { return l.Trim().StartsWith(name + Is, StringComparison.OrdinalIgnoreCase); }), objects = all.FindIndex(delegate(string l) { return l.Trim() == "{"; });
            // The names and values of other mods come later, and they are not ours to change.
            if (at >= 0 && objects >= 0 && at > objects) at = -1;
            if (at >= 0) all.RemoveAt(at);
            else at = first ? 0 : 1 + all.FindIndex(delegate(string l) { return l.StartsWith(Title + Is, StringComparison.Ordinal); });
            if (value != null) all.Insert(at, name + Is + value);
            return all.ToArray();
        }
    }
}
