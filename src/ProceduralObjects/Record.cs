using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// What a city holds from the old mod: a list of objects and a list of layers. Both are read and written in the old mod's own form, so it
    /// can still read a city that ours has saved. RecordWriter does the writing.
    /// </summary>
    public static class Record
    {
        // The old mod's classes and their fields, in its own order. A field that is not here fails the whole record in the old mod.
        internal const string Library = "ProceduralObjects";
        internal const string ObjectClass = Library + ".ProceduralObjectContainer", LayerClass = Library + ".Classes.Layer";
        internal const string PointClass = Library + ".SerializableVector3", RotationClass = Library + ".SerializableQuaternion", ColorClass = Library + ".SerializableColor";
        internal const string VisibilityClass = Library + ".Classes.ProceduralObjectVisibility", SmoothingClass = Library + ".Classes.NormalsRecalculation";
        internal const string TextClass = Library + ".ProceduralText.TextParameters", FieldClass = Library + ".ProceduralText.TextField", MeshDataClass = Library + ".POSerializableMeshData";
        internal const string StyleClass = "UnityEngine.FontStyle";

        internal static readonly string[] ObjectFields =
        {
            "id", "tilingFactor", "meshStatus", "basePrefabName", "objectType", "customTextureName", "renderDistance", "scale", "hasCustomTexture",
            "disableRecalculation", "flipFaces", "disableCastShadows", "renderDistLocked", "layerId", "groupRootId", "belongsToGroup", "position",
            "rotation", "vertices", "serializedMeshData", "color", "visibility", "normalsRecalculation", "textParam", "modulesData"
        };
        internal static readonly string[] FieldFields =
        {
            "m_text", "m_fontName", "m_spacing", "m_fontSize", "m_width", "m_height", "borderSize", "m_rotation", "m_type", "m_style", "x", "y",
            "m_scaleX", "m_scaleY", "serializableColor", "m_fontColor", "borderColor"
        };
        internal static readonly string[] LayerFields = { "m_name", "m_isHidden", "m_id" };
        internal static readonly string[] PointFields = { "x", "y", "z" }, RotationFields = { "x", "y", "z", "w" }, ColorFields = { "r", "g", "b", "a" };
        internal static readonly string[] TextFields = { "m_textFields" }, ListFields = { "_items", "_size", "_version" };
        internal static readonly string[] ModuleFields = { "Version", "Comparer", "HashSize", "KeyValuePairs" }, PairFields = { "key", "value" };
        internal static readonly string[] EnumFields = { "value__" };

        private static Dictionary<string, string[]> _known;

        /// <summary>Reads the objects of a city.</summary>
        /// <param name="unknown">Gets what is in the record that this version does not know. Writing it back would lose that.</param>
        public static List<StoredObject> ReadObjects(byte[] data, List<string> unknown)
        {
            Formatted f = Open(data, unknown);
            object[] items = f.Items(f.Root);
            List<StoredObject> objects = new List<StoredObject>(items.Length);
            foreach (object item in items)
            {
                // The old mod stores no empty places.
                if (item == null) { Add(unknown, "an empty place"); continue; }
                objects.Add(Object(f, (Formatted.Thing)item, unknown));
            }
            return objects;
        }

        public static List<StoredLayer> ReadLayers(byte[] data, List<string> unknown)
        {
            Formatted f = Open(data, unknown);
            List<StoredLayer> layers = new List<StoredLayer>();
            foreach (object item in f.Items(f.Root))
            {
                if (item == null) { Add(unknown, "an empty place"); continue; }
                Formatted.Thing t = (Formatted.Thing)item;
                StoredLayer layer = new StoredLayer();
                layer.Name = (string)f.Get(t, "m_name");
                layer.Hidden = Convert.ToBoolean(f.Get(t, "m_isHidden"));
                layer.Id = Convert.ToUInt32(f.Get(t, "m_id"));
                layers.Add(layer);
            }
            return layers;
        }

        public static byte[] WriteObjects(IList<StoredObject> objects) { return new RecordWriter().Objects(objects); }

        public static byte[] WriteLayers(IList<StoredLayer> layers) { return new RecordWriter().Layers(layers); }

        private static Formatted Open(byte[] data, List<string> unknown)
        {
            Formatted f = new Formatted(data);
            foreach (Formatted.Class c in f.Classes)
            {
                string[] fields = Known(c.Name);
                if (fields == null) { Add(unknown, "the class " + c.Name); continue; }
                foreach (string field in c.Fields) if (Array.IndexOf(fields, field) < 0) Add(unknown, field + " in " + c.Name);
            }
            return f;
        }

        private static void Add(List<string> unknown, string what) { if (!unknown.Contains(what)) unknown.Add(what); }

        /// <summary>The fields a class may have, or null for a class that is not known.</summary>
        private static string[] Known(string name)
        {
            if (_known == null)
            {
                Dictionary<string, string[]> k = new Dictionary<string, string[]>();
                k[ObjectClass] = ObjectFields;
                k[LayerClass] = LayerFields;
                k[PointClass] = PointFields;
                k[RotationClass] = RotationFields;
                k[ColorClass] = ColorFields;
                k[VisibilityClass] = k[SmoothingClass] = k[StyleClass] = EnumFields;
                k[TextClass] = TextFields;
                k[FieldClass] = FieldFields;
                // Classes of .NET have the whole name of what is in them behind this.
                k["System.Collections.Generic.List`1"] = ListFields;
                k["System.Collections.Generic.Dictionary`2"] = ModuleFields;
                k["System.Collections.Generic.KeyValuePair`2"] = PairFields;
                k["System.Collections.Generic.GenericEqualityComparer`1"] = k["System.Collections.Generic.EqualityComparer`1+DefaultComparer"] = new string[0];
                _known = k;
            }
            int inside = name.IndexOf('[');
            string[] fields;
            return _known.TryGetValue(inside < 0 ? name : name.Substring(0, inside), out fields) ? fields : null;
        }

        private static StoredObject Object(Formatted f, Formatted.Thing t, List<string> unknown)
        {
            StoredObject o = new StoredObject();
            o.Id = Convert.ToInt32(f.Get(t, "id"));
            o.Asset = (string)f.Get(t, "basePrefabName");
            o.Kind = (string)f.Get(t, "objectType");
            o.Picture = (string)f.Get(t, "customTextureName");
            o.HasPicture = Convert.ToBoolean(f.Get(t, "hasCustomTexture"));
            o.Tiling = Convert.ToInt32(f.Get(t, "tilingFactor"));
            o.FixedPicture = Convert.ToBoolean(f.Get(t, "disableRecalculation"));
            o.Form = Convert.ToByte(f.Get(t, "meshStatus"));
            o.Points = f.Points(t, "vertices");
            o.Scale = Convert.ToSingle(f.Get(t, "scale"));
            o.Flipped = Convert.ToBoolean(f.Get(t, "flipFaces"));
            o.Smoothing = Number(f, t, "normalsRecalculation");
            o.Position = f.Numbers(t, "position", 3);
            o.Rotation = f.Numbers(t, "rotation", 4);
            o.Color = f.Numbers(t, "color", 4);
            o.RenderDistance = Convert.ToSingle(f.Get(t, "renderDistance"));
            o.FixedRenderDistance = Convert.ToBoolean(f.Get(t, "renderDistLocked"));
            o.Visibility = Number(f, t, "visibility");
            o.NoShadow = Convert.ToBoolean(f.Get(t, "disableCastShadows"));
            o.Layer = Convert.ToUInt32(f.Get(t, "layerId"));
            o.InGroup = Convert.ToBoolean(f.Get(t, "belongsToGroup"));
            o.Group = Convert.ToInt32(f.Get(t, "groupRootId"));
            o.Fields = Texts(f, t);
            o.Modules = Modules(f, t, o.Position, o.Rotation);
            // A way to store a form that the old mod can still read but does not write any more. No city with it has been seen.
            if (f.Get(t, "serializedMeshData") != null) Add(unknown, "serializedMeshData in " + ObjectClass);
            if (o.Position == null || o.Rotation == null) throw new InvalidDataException("Object " + o.Id + " has no place.");
            return o;
        }

        private static int Number(Formatted f, Formatted.Thing t, string field)
        {
            Formatted.Thing value = (Formatted.Thing)f.Get(t, field);
            return value == null ? 0 : Convert.ToInt32(f.Get(value, EnumFields[0]));
        }

        /// <summary>What is in a list, without the empty places it keeps for more.</summary>
        private static IEnumerable List(Formatted f, Formatted.Thing list)
        {
            object[] items = f.Items(f.Get(list, "_items"));
            int count = Convert.ToInt32(f.Get(list, "_size"));
            if (count > items.Length) throw new InvalidDataException("A list is shorter than it says.");
            for (int i = 0; i < count; i++) yield return items[i];
        }

        private static List<StoredField> Texts(Formatted f, Formatted.Thing o)
        {
            Formatted.Thing texts = (Formatted.Thing)f.Get(o, "textParam");
            if (texts == null) return null;
            List<StoredField> fields = new List<StoredField>();
            Formatted.Thing list = (Formatted.Thing)f.Get(texts, "m_textFields");
            if (list == null) return fields;
            foreach (Formatted.Thing t in List(f, list))
            {
                StoredField s = new StoredField();
                s.Kind = Convert.ToByte(f.Get(t, "m_type"));
                s.Text = (string)f.Get(t, "m_text");
                s.Font = (string)f.Get(t, "m_fontName");
                s.Spacing = Convert.ToUInt32(f.Get(t, "m_spacing"));
                s.Size = Convert.ToUInt32(f.Get(t, "m_fontSize"));
                s.Style = Number(f, t, "m_style");
                s.Width = Convert.ToUInt32(f.Get(t, "m_width"));
                s.Height = Convert.ToUInt32(f.Get(t, "m_height"));
                s.Border = Convert.ToUInt32(f.Get(t, "borderSize"));
                s.Turn = Convert.ToByte(f.Get(t, "m_rotation"));
                s.X = Convert.ToSingle(f.Get(t, "x"));
                s.Y = Convert.ToSingle(f.Get(t, "y"));
                s.ScaleX = Convert.ToSingle(f.Get(t, "m_scaleX"));
                s.ScaleY = Convert.ToSingle(f.Get(t, "m_scaleY"));
                s.OldColor = f.Numbers(t, "serializableColor", 4);
                s.Color = f.Numbers(t, "m_fontColor", 4);
                s.BorderColor = f.Numbers(t, "borderColor", 4);
                fields.Add(s);
            }
            return fields;
        }

        private static List<StoredModule> Modules(Formatted f, Formatted.Thing o, float[] position, float[] rotation)
        {
            Formatted.Thing list = (Formatted.Thing)f.Get(o, "modulesData");
            if (list == null) return null;
            List<StoredModule> modules = new List<StoredModule>();
            foreach (Formatted.Thing t in List(f, list))
            {
                object pairs = f.Get(t, "KeyValuePairs");
                object[] all = pairs == null ? new object[0] : f.Items(pairs);
                StoredModule m = new StoredModule { Position = position, Rotation = rotation };
                m.Names = new string[all.Length];
                m.Values = new string[all.Length];
                for (int i = 0; i < all.Length; i++)
                {
                    m.Names[i] = (string)f.Get((Formatted.Thing)all[i], "key");
                    m.Values[i] = (string)f.Get((Formatted.Thing)all[i], "value");
                }
                modules.Add(m);
            }
            return modules;
        }
    }
}
