using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization;
using System.Threading;
using ColossalFramework.IO;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>Lets the old mod's own code write and read files with objects in them, and holds what comes out against ours.</summary>
    internal static class WithOldMod
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static Game G;
        private static Assembly Old;
        private static readonly Dictionary<string, Texture> Pictures = new Dictionary<string, Texture>();
        private static readonly Dictionary<string, object> Fonts = new Dictionary<string, object>();

        private static void Check(bool ok, string name) { GameTests.Check(ok, name); }
        private static Type Of(string name) { return Old.GetType("ProceduralObjects." + name, true); }
        private static object New(string name, params object[] with) { return Activator.CreateInstance(Of(name), with); }
        private static void SetShared(string type, string name, object value) { Of(type).GetField(name, Any).SetValue(null, value); }

        /// <param name="old">The old mod's file. Nothing of the mod runs but what is called here.</param>
        public static void Run(Game g, Assembly old)
        {
            G = g;
            Old = old;
            List<StoredObject> some = Some();
            Prepare(some);
            string folder = Path.Combine(DataLocation.localApplicationData, "ProceduralObjects/ExportedObjects");
            Directory.CreateDirectory(folder);
            CultureInfo usual = Thread.CurrentThread.CurrentCulture;
            foreach (string language in new string[] { "", "da-DK", "en-US" })
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(language);
                string name = "Old " + language;
                One(folder, name, some);
                foreach (bool stays in new bool[] { false, true }) Many(folder, name + stays, some, stays);
                Ours(folder, some, language);
            }
            Thread.CurrentThread.CurrentCulture = usual;
            Closed(folder);
            Tied();
        }

        /// <summary>The corners of an asset that its maker lets move together: ours writes them and the old mod reads them, and the other way around.</summary>
        private static void Tied()
        {
            Form cube = Shapes.Make(Shapes.Cube);
            Ties t = new Ties(cube.Points, cube.Triangles, "A box", "Plain");
            t.Tie(new int[] { 5, 2, 0 });
            t.Tie(new int[] { 1, 7 });
            // To the old mod the first point in each place leads the others there, before it reads the name.
            Type vertex = Of("Classes.Vertex"), one = Of("DependencyGroup"), tools = Of("ProceduralObjectAssetUtils");
            IList all = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(vertex));
            for (int i = 0; i < cube.Points.Length; i++)
            {
                object v = Activator.CreateInstance(vertex);
                int first = Array.IndexOf(cube.Points, cube.Points[i]);
                Game.Set(v, "Index", i);
                Game.Set(v, "Position", cube.Points[i]);
                Game.Set(v, "IsDependent", first != i);
                Game.Set(v, "DependencyIndex", first != i ? first : 0);
                all.Add(v);
            }
            tools.GetMethod("LoadDependencies", Any).Invoke(null, new object[] { all, (t.Name + " (Instance)").Replace("[ProceduralObj]", "") });
            bool same = true;
            for (int i = 0; i < all.Count; i++)
            {
                int leads = (bool)Game.Get(all[i], "IsDependent") ? (int)Game.Get(all[i], "DependencyIndex") : i;
                same &= !(bool)Game.Get(all[leads], "IsDependent") && t.Solid.CornerOf[leads] == t.LeadOf(t.Solid.CornerOf[i]);
            }
            Check(same, "the old mod pulls the same corners together: " + t.Name);

            IList groups = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(one));
            foreach (int[] points in new int[][] { new int[] { 3, 0 }, new int[] { 4 }, new int[] { 2, 1, 5 } })
            {
                object group = Activator.CreateInstance(one);
                Game.Set(group, "mainVertex", all[points[0]]);
                for (int i = 1; i < points.Length; i++) ((IList)Game.Get(group, "subVertices")).Add(all[points[i]]);
                groups.Add(group);
            }
            string name = (string)tools.GetMethod("SaveDependencyData", Any).Invoke(null, new object[] { groups, Activator.CreateInstance(typeof(List<>).MakeGenericType(vertex)) });
            List<int[]> read = Ties.Read(name);
            Check(read.Count == 2 && read[0].Length == 2 && read[0][0] == 3 && read[0][1] == 0 && read[1].Length == 3 && read[1][0] == 2, "and ours reads what it writes: " + name);
        }

        /// <summary>Some of every kind from the old cities, and one of everything that is not in them.</summary>
        private static List<StoredObject> Some()
        {
            List<StoredObject> some = new List<StoredObject>();
            foreach (string city in new string[] { "Coop-Bird", "Haneda29" })
            {
                string file = Path.Combine(GameTests.Root, "old/cities/" + city + ".objects.bin");
                if (!File.Exists(file)) continue;
                List<StoredObject> all = Record.ReadObjects(File.ReadAllBytes(file), new List<string>());
                int written = 0, moving = 0;
                for (int i = 0; i < all.Count; i++)
                {
                    StoredObject o = all[i];
                    bool take = i % 200 == 0 || o.Flipped || o.Fields != null && o.Fields.Count > 0 && written++ % 25 == 0 || o.Modules != null && o.Modules.Count > 0 && moving++ < 3;
                    if (take && (o.Points == null || o.Points.Length < 9000)) some.Add(o.Copy());
                }
            }
            StoredObject odd = Parts.Thing(1, "1111.Bench_Data");
            odd.HasPicture = true;
            odd.Picture = "LOCALFOLDER/A picture";
            odd.Tiling = 3;
            odd.FixedPicture = odd.Flipped = odd.NoShadow = odd.FixedRenderDistance = true;
            odd.Smoothing = 4;
            odd.Visibility = 1;
            odd.Rotation = new float[] { 0.5f, -0.5f, 0.5f, -0.5f };
            odd.Color = new float[] { 0.1f, 1f / 3f, 0.7f, 0.25f };
            odd.Form = StoredObject.OwnForm;
            odd.Points = new float[] { 1f / 3f, 1e-6f, -2e5f, 0f, 0f, 0f };
            StoredField field = new StoredField { Kind = StoredField.Rectangle, X = -4f, Y = 2.5f, Width = 90, Height = 30, Border = 4, BorderColor = new float[] { 1f, 0f, 0f, 1f }, Color = new float[] { 0f, 0f, 0f, 0.5f } };
            StoredField text = new StoredField { Kind = StoredField.Letters, Font = "Another font", Text = "Gate 71", Size = 33, Spacing = 5, Style = 2, Turn = 4, X = 12.25f, Y = -8f, ScaleX = 0.3f, ScaleY = 1.7f, Color = new float[] { 1f, 0.2f, 0f, 1f } };
            odd.Fields = new List<StoredField> { field, text };
            some.Add(odd);
            // A group of three.
            for (int i = 0; i < some.Count; i++) { some[i].Id = 500 + i; some[i].Layer = 0; some[i].InGroup = i >= 2 && i < 5; some[i].Group = i == 3 ? StoredObject.Root : some[i].InGroup ? 503 : 0; if (some[i].Color == null) some[i].Color = new float[] { 1f, 1f, 1f, 1f }; }
            return some;
        }

        /// <summary>What the old mod has around it in a city: its fonts, its pictures, and a mod that adds a way to move.</summary>
        private static void Prepare(List<StoredObject> some)
        {
            object fonts = FormatterServices.GetUninitializedObject(Of("ProceduralText.FontManager"));
            IList all = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Of("ProceduralText.TextureFont")));
            List<string> names = new List<string> { "Arial" };
            foreach (StoredObject o in some)
                if (o.Fields != null) foreach (StoredField f in o.Fields) if (f.Kind == StoredField.Letters && !names.Contains(f.Font)) names.Add(f.Font);
            foreach (string name in names)
            {
                object font = Fonts[name] = New("ProceduralText.TextureFont", "");
                Game.Set(font, "m_fontName", name);
                Game.Set(font, "m_boldExists", true);
                Game.Set(font, "m_italicExists", true);
                all.Add(font);
            }
            Game.Set(fonts, "m_fonts", all);
            Game.Set(fonts, "arial", all[0]);
            SetShared("ProceduralText.FontManager", "instance", fonts);

            object pictures = FormatterServices.GetUninitializedObject(Of("Classes.TextureManager"));
            IList packs = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(Of("Classes.TextureResourceInfo")));
            object own = New("Classes.TextureResourceInfo");
            packs.Add(own);
            foreach (StoredObject o in some)
            {
                if (!o.HasPicture || Pictures.ContainsKey(o.Picture)) continue;
                Pictures[o.Picture] = new Texture2D(4, 4) { name = o.Picture };
                ((IDictionary)Game.Get(own, "m_textures")).Add(new Texture2D(4, 4), Pictures[o.Picture]);
            }
            Game.Set(pictures, "TextureResources", packs);
            Game.Set(pictures, "LocalTextures", own);
            SetShared("Classes.TextureManager", "instance", pictures);

            object kind = New("POModuleType");
            Game.Set(kind, "TypeID", Movement.BackAndForth);
            Game.Set(kind, "ModuleType", Remembers());
            ((IList)Of("ProceduralObjectsMod").GetField("ModuleTypes", Any).GetValue(null)).Add(kind);
        }

        /// <summary>A way to move for the old mod that only remembers what it is told. It is made here, so the tests do not need the old mod to be built.</summary>
        private static Type Remembers()
        {
            TypeBuilder t = AppDomain.CurrentDomain.DefineDynamicAssembly(new AssemblyName("Remembers"), AssemblyBuilderAccess.Run).DefineDynamicModule("Remembers").DefineType("Remembers", TypeAttributes.Public, Of("POModule"));
            FieldBuilder kept = t.DefineField("Kept", typeof(Dictionary<string, string>), FieldAttributes.Public);
            Type[] takes = { typeof(Dictionary<string, string>), typeof(bool) };
            ILGenerator load = t.DefineMethod("LoadData", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(void), takes).GetILGenerator();
            load.Emit(OpCodes.Ldarg_0);
            load.Emit(OpCodes.Ldarg_1);
            load.Emit(OpCodes.Stfld, kept);
            load.Emit(OpCodes.Ret);
            ILGenerator get = t.DefineMethod("GetData", MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.HideBySig, typeof(void), takes).GetILGenerator();
            get.Emit(OpCodes.Ldarg_0);
            get.Emit(OpCodes.Ldfld, kept);
            get.Emit(OpCodes.Ldarg_1);
            get.Emit(OpCodes.Call, typeof(Giver).GetMethod("Give"));
            get.Emit(OpCodes.Ret);
            return t.CreateType();
        }

        // From the old mod to ours

        /// <summary>The object as the old mod has it when somebody has copied it.</summary>
        private static object Copied(StoredObject o)
        {
            object c = New("Classes.CacheProceduralObject");
            Game.Set(c, "baseInfoType", o.Kind);
            Game.Set(c, "basePrefabName", o.Asset);
            Game.Set(c, "renderDistance", o.RenderDistance);
            Game.Set(c, "renderDistLocked", o.FixedRenderDistance);
            Game.Set(c, "disableRecalculation", o.FixedPicture);
            Game.Set(c, "flipFaces", o.Flipped);
            Game.Set(c, "disableCastShadows", o.NoShadow);
            Game.Set(c, "tilingFactor", o.Tiling);
            Game.Set(c, "temp_id", o.Id);
            Game.Set(c, "parent", o.InGroup ? o.Group : -1);
            Game.Set(c, "meshStatus", (byte)(o.Form == StoredObject.AssetForm ? 1 : 2));
            Game.Set(c, "m_rotation", new Quaternion(o.Rotation[0], o.Rotation[1], o.Rotation[2], o.Rotation[3]));
            Game.Set(c, "_staticPos", At(o));
            Game.Set(c, "m_color", new Color(o.Color[0], o.Color[1], o.Color[2], o.Color[3]));
            Game.Set(c, "customTexture", o.HasPicture ? Pictures[o.Picture] : null);
            Game.Set(c, "visibility", Enum.ToObject(Of("Classes.ProceduralObjectVisibility"), o.Visibility));
            Game.Set(c, "normalsRecalculation", Enum.ToObject(Of("Classes.NormalsRecalculation"), o.Smoothing));
            if (o.Form != StoredObject.AssetForm)
            {
                Vector3[] points = new Vector3[o.Points.Length / 3];
                for (int i = 0; i < points.Length; i++) points[i] = new Vector3(o.Points[i * 3], o.Points[i * 3 + 1], o.Points[i * 3 + 2]);
                Game.Set(c, "allVertices", points);
            }
            if (o.Fields != null && o.Fields.Count > 0)
            {
                object texts = New("ProceduralText.TextParameters");
                foreach (StoredField f in o.Fields)
                {
                    object t = New("ProceduralText.TextField", f.Kind);
                    Game.Set(t, "x", f.X);
                    Game.Set(t, "y", f.Y);
                    Game.Set(t, "m_fontColor", Shade(f.Color));
                    if (f.Kind == StoredField.Rectangle)
                    {
                        Game.Set(t, "m_width", f.Width);
                        Game.Set(t, "m_height", f.Height);
                        Game.Set(t, "borderSize", f.Border);
                        Game.Set(t, "borderColor", Shade(f.BorderColor));
                    }
                    else
                    {
                        Game.Set(t, "m_text", f.Text);
                        Game.Set(t, "m_fontName", f.Font);
                        Game.Set(t, "m_font", Fonts[f.Font]);
                        Game.Set(t, "m_fontSize", f.Size);
                        Game.Set(t, "m_spacing", f.Spacing);
                        Game.Set(t, "m_style", (FontStyle)f.Style);
                        Game.Set(t, "m_rotation", f.Turn);
                        Game.Set(t, "m_scaleX", f.ScaleX);
                        Game.Set(t, "m_scaleY", f.ScaleY);
                    }
                    Game.Call(texts, "AddField", t);
                }
                Game.Set(c, "textParam", texts);
            }
            if (o.Modules != null && o.Modules.Count > 0)
            {
                List<Dictionary<string, string>> data = new List<Dictionary<string, string>>();
                foreach (StoredModule m in o.Modules)
                {
                    Dictionary<string, string> pairs = new Dictionary<string, string>();
                    for (int i = 0; i < m.Names.Length; i++) pairs[m.Names[i]] = m.Values[i];
                    data.Add(pairs);
                }
                Game.Set(c, "modules", Of("ModuleManager").GetMethod("LoadModulesFromData").Invoke(null, new object[] { data, false, null }));
            }
            return c;
        }

        private static object Shade(float[] c) { return New("SerializableColor", c[0], c[1], c[2], c[3]); }
        private static Vector3 At(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }

        private static void One(string folder, string name, List<StoredObject> some)
        {
            int right = 0, all = 0;
            string first = null;
            for (int i = 0; i < some.Count; i++)
            {
                // It never closes the file of one that has the shape of its asset. See Closed.
                if (some[i].Form == StoredObject.AssetForm) continue;
                all++;
                Game.Call(New("Classes.ExternalProceduralObjectsManager"), "SaveToExternal", name + " " + i, Copied(some[i]));
                Parcel p = From(folder, name + " " + i);
                string wrong = p == null || p.Objects.Count != 1 ? "nothing" : p.Name != name + " " + i ? "the name" : p.HasPlaces ? "it has a place" : Different(some[i], p.Objects[0], false);
                if (wrong == null) right++; else first = first ?? i + ": " + wrong;
            }
            Check(right == all && all > 20, name + ": objects that the old mod has written one by one: " + right + " of " + all + ", " + first);
        }

        private static Parcel From(string folder, string name)
        {
            string path = Path.Combine(folder, name.Replace(" ", "_") + Parcel.End);
            if (!File.Exists(path)) return null;
            using (StreamReader r = new StreamReader(path)) return Parcel.Read(r);
        }

        private static void Many(string folder, string name, List<StoredObject> some, bool stays)
        {
            object copied = New("Classes.ClipboardProceduralObjects", Enum.ToObject(Of("Classes.ClipboardProceduralObjects+ClipboardType"), 1));
            FieldInfo field = copied.GetType().GetField("selection_objects");
            IDictionary objects = (IDictionary)Activator.CreateInstance(field.FieldType);
            foreach (StoredObject o in some) objects.Add(Copied(o), At(o) - At(some[0]));
            field.SetValue(copied, objects);
            Game.Call(copied, "ExportSelection", name, New("Classes.ExternalProceduralObjectsManager"), stays);
            Parcel p = From(folder, name);
            if (p == null || p.Objects.Count != some.Count) { Check(false, name + ": many objects from the old mod: " + (p == null ? "nothing" : p.Objects.Count.ToString())); return; }
            string first = null;
            int right = 0;
            for (int i = 0; i < some.Count; i++)
            {
                string wrong = Different(some[i], p.Objects[i], stays) ?? (Near(At(p.Objects[i]), stays ? At(some[i]) : At(some[i]) - At(some[0])) ? null : "the place");
                if (wrong == null) right++; else first = first ?? i + ": " + wrong;
            }
            Check(right == some.Count && p.HasPlaces == stays && p.Stays == stays && p.Lost == 0, name + ": many objects from the old mod: " + right + " of " + some.Count + ", " + first);
            Check(p.Objects[3].InGroup && p.Objects[3].Group == StoredObject.Root && p.Objects[2].Group == 3 && p.Objects[4].Group == 3 && p.Objects[4].InGroup && !p.Objects[5].InGroup, name + ": the group of three");
        }

        /// <summary>Where two objects differ, or null. The old mod writes seven digits.</summary>
        /// <param name="placed">Whether the file says where on the map it stood.</param>
        private static string Different(StoredObject a, StoredObject b, bool placed)
        {
            if (a.Kind != b.Kind || a.Asset != b.Asset) return "the asset";
            if (a.HasPicture != b.HasPicture || a.HasPicture && a.Picture != b.Picture) return "the picture";
            if (a.Tiling != b.Tiling || a.FixedPicture != b.FixedPicture || a.Flipped != b.Flipped || a.NoShadow != b.NoShadow || a.Smoothing != b.Smoothing || a.Visibility != b.Visibility || a.FixedRenderDistance != b.FixedRenderDistance) return "a choice";
            if (!Near(new float[] { a.RenderDistance }, new float[] { b.RenderDistance }) || !Near(a.Rotation, b.Rotation) || !Near(a.Color, b.Color)) return "a number";
            if (a.Form == StoredObject.AssetForm != (b.Form == StoredObject.AssetForm) || a.Form != StoredObject.AssetForm && !Near(a.Points, b.Points)) return "the shape";
            int fields = a.Fields == null ? 0 : a.Fields.Count;
            if (fields != (b.Fields == null ? 0 : b.Fields.Count)) return "how many fields";
            for (int i = 0; i < fields; i++)
            {
                StoredField f = a.Fields[i], g = b.Fields[i];
                if (f.Kind != g.Kind || !Near(new float[] { f.X, f.Y }, new float[] { g.X, g.Y }) || !Near(f.Color, g.Color)) return "field " + i;
                if (f.Kind == StoredField.Rectangle ? f.Width != g.Width || f.Height != g.Height || f.Border != g.Border || f.Border > 0 && !Near(f.BorderColor, g.BorderColor)
                    : f.Text != g.Text || f.Font != g.Font || f.Size != g.Size || f.Spacing != g.Spacing || f.Style != g.Style || f.Turn != g.Turn || !Near(new float[] { f.ScaleX, f.ScaleY }, new float[] { g.ScaleX, g.ScaleY })) return "what is in field " + i;
            }
            int modules = a.Modules == null ? 0 : a.Modules.Count;
            if (modules != (b.Modules == null ? 0 : b.Modules.Count)) return "how many ways to move";
            Movement m = Movement.Of(a), n = Movement.Of(b);
            if (m == null != (n == null)) return "how it moves";
            // What the old mod writes alone does not say where it stood. It stood as far away from there as it got in one frame.
            if (m != null && ((m.A - n.A).magnitude > (placed ? 0.002f : 0.3f) || (m.B - n.B).magnitude > (placed ? 0.002f : 0.3f) || m.There != n.There || m.RestB != n.RestB || !Near(new float[] { m.Begins }, new float[] { n.Begins }))) return "the way it moves";
            return null;
        }

        private static bool Near(float[] a, float[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return a == b;
            for (int i = 0; i < a.Length; i++) if (Math.Abs(a[i] - b[i]) > 1e-6f * Math.Max(1e-3f, Math.Abs(a[i]))) return false;
            return true;
        }

        private static bool Near(Vector3 a, Vector3 b) { return (a - b).magnitude <= 0.002f; }

        /// <summary>One prop with the shape of its asset. The old mod leaves its file open, so nothing or only a part of it is there.</summary>
        private static void Closed(string folder)
        {
            StoredObject o = Parts.Thing(1, "1111.Bench_Data");
            Game.Call(New("Classes.ExternalProceduralObjectsManager"), "SaveToExternal", "Left open", Copied(o));
            string path = Path.Combine(folder, "Left_open" + Parcel.End);
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader r = new StreamReader(f))
            {
                Parcel p = Parcel.Read(r);
                Console.WriteLine("  The old mod has written " + f.Length + " bytes of a file with one plain prop, and ours finds " + p.Objects.Count + " objects in it");
                Check(p.Objects.Count == 0 && f.Length == 0 || p.Objects.Count == 1 && Different(o, p.Objects[0], false) == null, "a file that the old mod has not closed");
            }
        }

        // From ours to the old mod

        private static void Ours(string folder, List<StoredObject> some, string language)
        {
            object manager = New("Classes.ExternalProceduralObjectsManager"), fonts = Of("ProceduralText.FontManager").GetField("instance", Any).GetValue(null);
            some[some.Count - 1].Painted = new float[] { 2f, 1f, -0.5f };
            Predicate<StoredObject> surface = delegate { return false; };
            int right = 0;
            string first = null;
            for (int i = 0; i < some.Count; i++)
            {
                string path = Path.Combine(folder, "Ours " + i + Parcel.End);
                Parcel one = Parcel.Of("Ours, " + i, new StoredObject[] { some[i] });
                one.Above = 1.5f;
                using (StreamWriter w = new StreamWriter(path)) one.Write(w, surface);
                object info = Load(manager, path, fonts);
                object read = info == null ? null : Game.Get(info, "m_object");
                string wrong = read == null ? "nothing" : (string)Game.Get(info, "m_name") != "Ours, " + i ? "the name" : Told(some[i], read, null);
                if (wrong == null) right++; else first = first ?? i + ": " + wrong;
            }
            Check(right == some.Count, language + ": the old mod reads objects that ours has written one by one: " + right + " of " + some.Count + ", " + first);

            foreach (bool stays in new bool[] { false, true })
            {
                Parcel p = Parcel.Of("Ours together", some);
                p.Above = 1.5f;
                p.Stays = stays;
                string path = Path.Combine(folder, "Ours together " + stays + Parcel.End);
                using (StreamWriter w = new StreamWriter(path)) p.Write(w, surface);
                object info = Load(manager, path, fonts), selection = info == null ? null : Game.Get(info, "m_selection");
                IDictionary read = selection == null ? null : (IDictionary)Game.Get(selection, "selection_objects");
                if (read == null || read.Count != some.Count) { Check(false, language + ": the old mod reads many objects from ours: " + (read == null ? "nothing" : read.Count.ToString())); continue; }
                object[] objects = new object[read.Count];
                read.Keys.CopyTo(objects, 0);
                right = 0;
                first = null;
                for (int i = 0; i < some.Count; i++)
                {
                    string wrong = Told(some[i], objects[i], stays ? some[i].Position : null);
                    if (wrong == null && !stays && (Vector3)read[objects[i]] != At(some[i]) - At(some[0])) wrong = "the place beside the first";
                    if (wrong == null) right++; else first = first ?? i + ": " + wrong;
                }
                Check(right == some.Count && (bool)Game.Get(info, "isStatic") == stays, language + ": the old mod reads many objects from ours: " + right + " of " + some.Count + ", " + first);
                IDictionary groups = (IDictionary)Game.Get(selection, "groupInformation");
                Check(groups != null && groups.Count == 2 && groups[objects[2]] == objects[3] && groups[objects[4]] == objects[3], "and who leads whom");
            }

            Parcel swap = Parcel.Of("Swap", new StoredObject[] { some[0] });
            swap.Instead = "1111.Bench_Data";
            string file = Path.Combine(folder, "Swap" + Parcel.End);
            using (StreamWriter w = new StreamWriter(file)) swap.Write(w, surface);
            Game.Call(manager, "LoadOneExternal", file, false, fonts);
            Check(((IDictionary)Game.Get(manager, "m_defaultPOsUponConversion")).Contains("1111.Bench_Data"), "the old mod knows one that is used instead of an asset");
        }

        /// <summary>The old mod's list of such files, and then what is in this one.</summary>
        private static object Load(object manager, string path, object fonts)
        {
            IList all = (IList)Game.Get(manager, "m_externals");
            all.Clear();
            Game.Call(manager, "LoadOneExternal", path, false, fonts);
            if (all.Count != 1) return null;
            Game.Call(all[0], "CreateClipboard");
            return all[0];
        }

        /// <summary>Where what the old mod has read is another thing than what ours has written, or null. All numbers have to be exactly the same.</summary>
        /// <param name="at">Where it stood on the map, or null when that does not count.</param>
        private static string Told(StoredObject o, object read, float[] at)
        {
            object was = Copied(o);
            foreach (string name in new string[] { "baseInfoType", "basePrefabName", "renderDistance", "renderDistLocked", "disableRecalculation", "flipFaces", "disableCastShadows", "tilingFactor", "meshStatus", "m_rotation", "m_color", "customTexture", "visibility", "normalsRecalculation" })
                if (!Equals(Game.Get(was, name), Game.Get(read, name))) return name + ", " + Game.Get(was, name) + " and " + Game.Get(read, name);
            if (at != null && (Vector3)Game.Get(read, "_staticPos") != At(o)) return "the place on the map";
            Vector3[] a = (Vector3[])Game.Get(was, "allVertices"), b = (Vector3[])Game.Get(read, "allVertices");
            if (a != null != (b != null) || a != null && a.Length != b.Length) return "how many points";
            for (int i = 0; a != null && i < a.Length; i++) if (!a[i].Equals(b[i])) return "point " + i;
            IList f = Fields(was), g = Fields(read);
            if ((f == null ? 0 : f.Count) != (g == null ? 0 : g.Count)) return "how many fields";
            MethodInfo different = null;
            foreach (MethodInfo m in Of("ProceduralText.TextField").GetMethods(Any)) if (m.ReturnType == typeof(bool) && m.IsStatic && m.GetParameters().Length == 2) different = m;
            for (int i = 0; f != null && i < f.Count; i++) if ((bool)different.Invoke(null, new object[] { f[i], g[i] })) return "field " + i;
            IList m1 = (IList)Game.Get(was, "modules"), m2 = (IList)Game.Get(read, "modules");
            if ((m1 == null ? 0 : m1.Count) != (m2 == null ? 0 : m2.Count)) return "how many ways to move";
            for (int i = 0; m1 != null && i < m1.Count; i++)
            {
                Dictionary<string, string> x = (Dictionary<string, string>)Game.Get(m1[i], "Kept"), y = (Dictionary<string, string>)Game.Get(m2[i], "Kept");
                foreach (KeyValuePair<string, string> p in x) if (!y.ContainsKey(p.Key) || y[p.Key] != p.Value && !IsAsMuch(p.Value, y[p.Key])) return "the way it moves, " + p.Key;
            }
            return null;
        }

        /// <summary>The words are others, but the numbers in them are the same when they are read the way the computer writes them.</summary>
        private static bool IsAsMuch(string stored, string read)
        {
            string[] a = stored.Trim('(', ')').Split(new string[] { ", " }, StringSplitOptions.None), b = read.Trim('(', ')').Split(new string[] { ", " }, StringSplitOptions.None);
            for (int i = 0; i < a.Length; i++) if (a.Length != b.Length || float.Parse(a[i], CultureInfo.InvariantCulture) != float.Parse(b[i])) return false;
            return true;
        }

        private static IList Fields(object copied)
        {
            object texts = Game.Get(copied, "textParam");
            return texts == null ? null : (IList)Game.Get(texts, "m_textFields");
        }
    }

    /// <summary>What the type that is made in the tests calls.</summary>
    public static class Giver
    {
        public static void Give(Dictionary<string, string> from, Dictionary<string, string> to) { foreach (KeyValuePair<string, string> p in from) to[p.Key] = p.Value; }
    }
}
