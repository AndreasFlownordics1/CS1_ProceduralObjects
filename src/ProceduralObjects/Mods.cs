using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;
using ColossalFramework;
using ColossalFramework.Plugins;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The other mods that have to do with ours.</summary>
    internal static class Mods
    {
        private const string OldMod = "ProceduralObjects.ProceduralObjectsMod";
        private const string MoveItTool = "MoveIt.MoveItTool";
        /// <summary>Where it keeps its part for these objects.</summary>
        private const string MoveItPart = "PO";
        private const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>The class of the tool in Move It. Our own mod Select has one with the same name, because other mods look for it.</summary>
        public static bool IsMoveIt(Type tool) { return tool.FullName == MoveItTool; }

        /// <summary>
        /// Whether that tool asks for our objects. The one in Select does not. It only has the names that other mods look for, and what it moves
        /// it finds by itself.
        /// </summary>
        public static bool AsksForObjects(Type tool) { return IsMoveIt(tool) && tool.GetField(MoveItPart, Any) != null; }

        /// <summary>Whether the old mod is turned on. There are copies of it with other numbers, so it is known by what is in it.</summary>
        public static bool OldModIsOn()
        {
            if (!Singleton<PluginManager>.exists) return false;
            Assembly ours = typeof(Mods).Assembly;
            foreach (PluginManager.PluginInfo p in Singleton<PluginManager>.instance.GetPluginsInfo())
            {
                if (!p.isEnabled) continue;
                List<Assembly> files = p.GetAssemblies();
                // The game can count the old mod's file as ours, because both are called the same.
                if (files.Contains(ours)) continue;
                object mod = p.userModInstance;
                if (mod != null && mod.GetType().FullName == OldMod) return true;
                foreach (Assembly a in files) if (a.GetName().Name == OldNames.File && a.GetType(OldNames.Mark) == null) return true;
            }
            return false;
        }

        /// <summary>Whether the old mod still shows its objects in the open city. It does so until the city is closed, also when it is turned off before that.</summary>
        public static bool OldModRuns()
        {
            GameObject logic = GameObject.Find("Logic_ProceduralObjects");
            return logic != null && Array.Exists(logic.GetComponents<MonoBehaviour>(), delegate(MonoBehaviour b) { return b != null && b.GetType().Assembly.GetType(OldNames.Mark) == null; });
        }

        /// <summary>
        /// Turns off the part of Move It that is made for these objects. Move It turns it on by itself, because the name of our folder reminds it
        /// of the old mod, and then finds nothing of what it looks for. Has to be called before the player opens Move It in a city, and again
        /// when Move It is turned on later than that.
        /// </summary>
        /// <param name="ahead">Also when Move It has not made that part yet. It makes it only if there is none, and looks for the old mod then.</param>
        public static void QuietMoveIt(bool ahead)
        {
            try
            {
                FieldInfo field = PartOfMoveIt;
                object part = field == null ? null : field.GetValue(null);
                if (part == null && (field == null || !ahead)) return;
                if (part == null) part = Empty(field.FieldType);
                _joined = null;
                Set(part, "Enabled", false);
                Set(part, "_active", false);
                field.SetValue(null, part);
                Log.Write("Move It leaves these objects alone for now.");
            }
            catch (Exception e) { Log.Write("The part of Move It for these objects could not be turned off. " + e); }
        }

        /// <summary>
        /// Turns on the part of Move It that is made for these objects. Our small file has to have been started, because Move It looks for what is
        /// in there one frame later. It is done here and not left to Move It, which only knows the old mod by the name of its folder, and ours
        /// has another one when it comes from the Workshop.
        /// </summary>
        /// <returns>False when Move It is there but something in it is not as we know it.</returns>
        public static bool JoinMoveIt()
        {
            try
            {
                FieldInfo field = PartOfMoveIt;
                object part = field == null ? null : field.GetValue(null);
                if (field == null || part != null && part == _joined) return true;
                FieldInfo there = field.FieldType.GetField("gameObject", Any);
                // From before ours was ready.
                if (part != null) Away.With((GameObject)there.GetValue(null));
                part = Activator.CreateInstance(field.FieldType, true);
                if (!(bool)field.FieldType.GetField("Enabled", Any).GetValue(part))
                {
                    FieldInfo logic = field.FieldType.GetField("Logic", Any);
                    GameObject g = new GameObject("MIT_POLogic");
                    there.SetValue(null, g);
                    logic.SetValue(part, g.AddComponent(logic.FieldType));
                    Set(part, "Enabled", true);
                }
                field.SetValue(null, part);
                _joined = part;
                Log.Write("Move It can see the objects.");
                return true;
            }
            catch (Exception e)
            {
                Log.Write("Move It cannot see the objects. " + e);
                return false;
            }
        }

        /// <summary>The part of Move It that sees our objects. Move It makes itself forget it when a city is closed.</summary>
        private static object _joined;

        /// <summary>Where Move It keeps its part for these objects. Null when it is not turned on, and when Select is there instead.</summary>
        private static FieldInfo PartOfMoveIt
        {
            get
            {
                Type tool = Find("MoveIt", MoveItTool);
                return tool == null ? null : tool.GetField(MoveItPart, Any);
            }
        }

        /// <summary>Goes through what is chosen in Move It. Our own objects have the number of a lane there, which is one more than their own.</summary>
        /// <param name="stop">Is given one after another, until it says that this was the one.</param>
        public static void InMoveIt(Predicate<InstanceID> stop)
        {
            try { foreach (object one in ChosenInMoveIt) if (stop(NumberOf(one))) return; }
            catch (Exception e) { Log.Write("What is chosen in Move It could not be read. " + e); }
        }

        /// <summary>
        /// Takes something out of what is chosen in Move It, and whatever is not in the city any more. Otherwise the next prop that gets the number
        /// of one that is gone would be chosen there.
        /// </summary>
        public static void LetGoInMoveIt(Predicate<InstanceID> of)
        {
            try
            {
                IEnumerable chosen = ChosenInMoveIt;
                List<object> gone = new List<object>();
                foreach (object one in chosen) if (of(NumberOf(one)) || !IsThere(one)) gone.Add(one);
                foreach (object one in gone) chosen.GetType().GetMethod("Remove").Invoke(chosen, new object[] { one });
            }
            catch (Exception e) { Log.Write("Move It could not let go of something. " + e); }
        }

        private static IEnumerable ChosenInMoveIt
        {
            get
            {
                Type action = Find("MoveIt", "MoveIt.Action");
                return (action == null ? null : action.GetField("selection", Any).GetValue(null) as IEnumerable) ?? new object[0];
            }
        }

        private static bool IsThere(object one)
        {
            PropertyInfo there = one.GetType().GetProperty("isValid", Any);
            return there == null || (bool)there.GetValue(one, null);
        }

        private static InstanceID NumberOf(object one) { return (InstanceID)one.GetType().GetProperty("id", Any).GetValue(one, null); }

        /// <summary>The color that our own mod Select has given a prop of the game, or nothing when the prop has the color of its asset.</summary>
        public static int PaintOf(ushort prop)
        {
            try
            {
                Type colors = Find("CS1_Select", "CS1Select.Colors");
                object store = colors == null ? null : colors.GetField("Store").GetValue(null);
                return store == null || !(bool)colors.GetProperty("On").GetValue(null, null) ? Shade.None : (int)store.GetType().GetProperty("Item").GetValue(store, new object[] { (uint)prop });
            }
            catch (Exception e)
            {
                Log.Write("The colors of Select could not be read. " + e.Message);
                return Shade.None;
            }
        }

        /// <summary>Gives a prop such a color again. The number of a prop loses its color when the prop goes.</summary>
        public static void Paint(ushort prop, int color)
        {
            try
            {
                Type colors = Find("CS1_Select", "CS1Select.Colors");
                object store = colors == null ? null : colors.GetField("Store").GetValue(null);
                if (store == null) return;
                store.GetType().GetProperty("Item").SetValue(store, color, new object[] { (uint)prop });
                colors.GetMethod("Redraw").Invoke(null, new object[] { new uint[] { prop } });
            }
            catch (Exception e) { Log.Write("A prop could not get its color of Select back. " + e.Message); }
        }

        /// <summary>An object with empty lists in it, made without asking the class to make itself.</summary>
        private static object Empty(Type type)
        {
            object o = FormatterServices.GetUninitializedObject(type);
            foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (f.FieldType.IsGenericType && typeof(IEnumerable).IsAssignableFrom(f.FieldType) && f.FieldType.GetConstructor(Type.EmptyTypes) != null) f.SetValue(o, Activator.CreateInstance(f.FieldType));
            return o;
        }

        private static void Set(object o, string field, object value)
        {
            FieldInfo f = o.GetType().GetField(field, Any);
            if (f != null) f.SetValue(o, value);
        }

        /// <summary>A class in the file of a mod that is turned on, or null.</summary>
        private static Type Find(string file, string type)
        {
            if (!Singleton<PluginManager>.exists) return null;
            foreach (PluginManager.PluginInfo p in Singleton<PluginManager>.instance.GetPluginsInfo())
            {
                if (!p.isEnabled) continue;
                foreach (Assembly a in p.GetAssemblies())
                {
                    Type t = a.GetName().Name == file ? a.GetType(type) : null;
                    if (t != null) return t;
                }
            }
            return null;
        }
    }
}
