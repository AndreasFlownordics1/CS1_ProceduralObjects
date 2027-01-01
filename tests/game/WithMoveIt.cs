#if MOVEIT
using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Plugins;
using MoveIt;
using UnityEngine;
using Action = MoveIt.Action;
using Mode = SimulationManager.UpdateMode;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>
    /// A player who has the real Move It in the hand. Everything that has to do with objects goes the way it goes in the game, on the same threads.
    /// Only its buttons and what it draws are left out.
    /// </summary>
    internal sealed class Mover
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly Game _g;
        private MoveItTool _tool;

        public Mover(Game g) { _g = g; }

        // Move It keeps some things to itself

        private static object Hidden(Type t, string name) { return t.GetField(name, Any).GetValue(null); }
        private static void Hide(Type t, string name, object value) { t.GetField(name, Any).SetValue(null, value); }

        /// <summary>Its part for these objects.</summary>
        public static object Part { get { return Hidden(typeof(MoveItTool), "PO"); } }
        public static bool IsJoined { get { return Part != null && (bool)Game.Get(Part, "Enabled"); } }
        public static bool IsActive { get { return Part != null && (bool)Part.GetType().GetProperty("Active", Any).GetValue(Part, null); } }
        private static bool IsBusy { get { return (int)typeof(MoveItTool).GetProperty("POProcessing", Any).GetValue(null, null) > 0; } }

        // Opening and closing

        /// <summary>The player opens Move It. Its button for our objects is on.</summary>
        public void Open()
        {
            if (_tool == null || MoveItTool.instance != _tool)
            {
                // Its own one wants to make its windows, and that cannot be done here.
                if (MoveItTool.instance != null) UnityEngine.Object.DestroyImmediate(MoveItTool.instance);
                MoveItTool.instance = _tool = (MoveItTool)_g.Part(typeof(MoveItTool));
                FieldInfo panel = typeof(MoveItTool).GetField("m_debugPanel", Any);
                panel.SetValue(null, _g.Part(panel.FieldType));
                ActionQueue.instance = new ActionQueue();
                typeof(MoveItTool).Assembly.GetType("MoveIt.PropLayer").GetMethod("Initialise", Any).Invoke(null, null);
            }
            MoveIt.Settings.POShowDeleteWarning.value = false;
            _g.Tool = MoveItTool.instance;
            Part.GetType().GetProperty("Active", Any).SetValue(Part, true, null);
            Game.Call(Part, "ToolEnabled");
            ActionQueue.instance.Push(new TransformAction());
            _g.Frames(2);
        }

        /// <summary>The player takes another tool. Everything is over shortly after.</summary>
        public void Close()
        {
            _g.Tool = null;
            _g.Frames(250);
        }

        /// <summary>The city is closed, and Move It forgets it.</summary>
        public static void Forget()
        {
            Action.selection.Clear();
            GameObject there = (GameObject)Hidden(typeof(MoveItTool).Assembly.GetType("MoveIt.PO_Manager"), "gameObject");
            if (there != null) UnityEngine.Object.Destroy(there);
            Hide(typeof(MoveItTool), "PO", null);
            MoveItTool.instance = null;
        }

        // What there is

        /// <summary>The numbers of the objects that the player can point at.</summary>
        public static List<int> Seen
        {
            get
            {
                List<int> all = new List<int>();
                foreach (uint id in ((System.Collections.IDictionary)Game.Get(Part, "visibleObjects")).Keys) all.Add((int)id - 1);
                all.Sort();
                return all;
            }
        }

        /// <summary>The numbers of the objects that are chosen.</summary>
        public static List<int> Chosen
        {
            get
            {
                List<int> all = new List<int>();
                foreach (Instance i in Action.selection) if (i is MoveableProc) all.Add(((MoveableProc)i).ProcId);
                all.Sort();
                return all;
            }
        }

        private static MoveableProc Instance(int id) { return new MoveableProc(new InstanceID { NetLane = (uint)id + 1 }); }
        public static Vector3 PlaceOf(int id) { return Instance(id).position; }

        // What the player does

        public void Choose(params int[] ids)
        {
            SelectAction a = new SelectAction(false);
            foreach (int id in ids) a.Add(Instance(id));
            ActionQueue.instance.Push(a);
        }

        /// <summary>The player presses an arrow key, or moves the mouse a little while something is dragged.</summary>
        /// <param name="turn">In degrees, against the clock.</param>
        public void Nudge(Vector3 by, float turn, bool onTheGround)
        {
            TransformAction a = ActionQueue.instance.current as TransformAction;
            if (a == null) ActionQueue.instance.Push(a = new TransformAction());
            a.moveDelta += by;
            a.angleDelta += turn * Mathf.Deg2Rad;
            a.followTerrain = onTheGround;
            Go(delegate { ActionQueue.instance.Do(); });
        }

        /// <summary>Puts a copy of everything that is chosen somewhere else. The copies are chosen afterwards.</summary>
        public void Copy(Vector3 by, float turn)
        {
            CloneAction a = new CloneAction { moveDelta = by, angleDelta = turn * Mathf.Deg2Rad };
            ActionQueue.instance.Push(a);
            Go(delegate { ActionQueue.instance.Do(); });
            for (int i = 0; IsBusy; i++)
            {
                if (i > 500) throw new Exception("The copies were never ready.");
                _g.Simulate(delegate { });
                _g.Frames(1);
            }
        }

        public void Delete()
        {
            ActionQueue.instance.Push(new BulldozeAction());
            Go(delegate { ActionQueue.instance.Do(); });
        }

        /// <summary>Makes objects out of the props and buildings that are chosen.</summary>
        public void Convert(params InstanceID[] what)
        {
            Action.selection.Clear();
            foreach (InstanceID i in what) if (i.Prop != 0) Action.selection.Add(new MoveableProp(i)); else Action.selection.Add(new MoveableBuilding(i, false));
            Game.Call(Part, "StartConvertAction");
            _g.Frames(2);
        }

        public void Undo() { Go(delegate { ActionQueue.instance.Undo(); }); }
        public void Redo() { Go(delegate { ActionQueue.instance.Redo(); }); }

        private void Go(System.Action what)
        {
            _g.Simulate(what);
            _g.Frames(2);
        }
    }

    /// <summary>What Move It does with our objects, tried with the real Move It, and what Find It sees of them.</summary>
    internal static class WithMoveIt
    {
        private const string Bench = "1111.Bench_Data", House = "3333.House_Data";
        private static Game G;
        private static Mover M;
        private static Dictionary<string, byte[]> _stored;

        public static void Run(Game g, string part, PluginManager.PluginInfo moveIt, PluginManager.PluginInfo findIt)
        {
            G = g;
            M = new Mover(g);
            g.Map();
            if (part == "ManyInMoveIt") { Many(); return; }
            g.Prop(Bench, 2f);
            g.Building(House, 8f);
            Seeing();
            Moving();
            Dragging();
            Turning();
            Copying();
            Early();
            Groups();
            Deleting();
            Converting();
            TooHigh();
            Switches(moveIt);
            if (findIt != null) FindIt(findIt);
            foreach (string line in System.IO.File.ReadAllLines(System.IO.Path.Combine(g.Unity.Folder, "MoveIt.log"))) Check(!line.StartsWith("[Error]") || line.Contains("[M53]"), "Move It complains: " + line);
            Parts.OnlyOurs(0);
        }

        // Helpers

        private static void Check(bool ok, string name) { GameTests.Check(ok, name); }

        private static void Open(params StoredObject[] objects)
        {
            _stored = Parts.Old(objects);
            G.Open(G.FileWith(_stored), Mode.LoadGame, "Test");
            Check(Mover.IsJoined, "Move It has its part for our objects");
            M.Open();
        }

        private static void Close()
        {
            M.Close();
            G.Menu();
            Mover.Forget();
            Check(GameObject.Find("Logic_ProceduralObjects") == null && Controller.Current == null, "nothing is left when the city is closed");
        }

        private static StoredObject Thing(int id) { return Parts.Thing(id, Bench); }

        private static StoredObject Turned(int id, float x, float y, float z)
        {
            StoredObject o = Thing(id);
            Quaternion q = Quaternion.Euler(x, y, z);
            o.Rotation = new float[] { q.x, q.y, q.z, q.w };
            return o;
        }

        private static StoredObject[] Group(int leader, params int[] all)
        {
            List<StoredObject> group = new List<StoredObject>();
            foreach (int id in all)
            {
                StoredObject o = Thing(id);
                o.InGroup = true;
                o.Group = id == leader ? StoredObject.Root : leader;
                group.Add(o);
            }
            return group.ToArray();
        }

        private static StoredObject Of(int id) { return City.Record.Objects.Find(delegate(StoredObject o) { return o.Id == id; }); }
        private static Editor Ours { get { return Controller.Current.Studio.Editor; } }
        private static int Steps { get { return ((System.Collections.ICollection)Game.Get(Ours, "_done")).Count; } }
        private static void Wait() { G.Frames(30); }

        private static bool Same(StoredObject a, StoredObject b) { return Parts.Same(a, b); }
        /// <summary>The same but for where it stands.</summary>
        private static bool SameLook(StoredObject a, StoredObject b)
        {
            a = a.Copy();
            a.Position = b.Position;
            a.Id = b.Id;
            return Same(a, b);
        }
        private static bool IsAt(StoredObject o, float x, float y, float z) { return (Editor.At(o) - new Vector3(x, y, z)).magnitude < 0.002f; }
        /// <summary>In degrees.</summary>
        private static float Between(Quaternion a, Quaternion b)
        {
            Quaternion q = a * Quaternion.Inverse(b);
            return 2f * Mathf.Rad2Deg * Mathf.Atan2(new Vector3(q.x, q.y, q.z).magnitude, Mathf.Abs(q.w));
        }

        /// <summary>The city stores the same as it did when it was opened.</summary>
        private static bool IsAsStored
        {
            get
            {
                Dictionary<string, byte[]> now = G.Stored(G.Save());
                return Parts.Same(now[CityRecord.ObjectsName], _stored[CityRecord.ObjectsName]) && Parts.Same(now[CityRecord.LayersName], _stored[CityRecord.LayersName]);
            }
        }

        // What can go wrong

        private static void Seeing()
        {
            StoredObject hidden = Thing(2), missing = Parts.Thing(6, "2222.Lamp_Data"), cube = Parts.Thing(7, Shapes.Cube), house = Parts.Thing(8, House);
            hidden.Layer = 7;
            house.Kind = StoredObject.Building;
            house.Form = StoredObject.OwnForm;
            house.Points = new float[] { -4f, 0f, -4f, 4f, 0f, -4f, 4f, 0f, 4f, -4f, 0f, 4f };
            List<StoredObject> all = new List<StoredObject> { Thing(1), hidden, missing, cube, house };
            all.AddRange(Group(4, 3, 4, 5));
            Open(all.ToArray());
            Check(Mover.Seen.Count == 7 && !Mover.Seen.Contains(6), "Move It sees everything that is shown, and nothing else");
            object part = Mover.Part;
            System.Collections.IDictionary seen = (System.Collections.IDictionary)Game.Get(part, "visibleObjects");
            foreach (System.Collections.DictionaryEntry e in seen)
            {
                int id = (int)(uint)e.Key - 1;
                string name = ((IInfo)Game.Get(e.Value, "Info")).Name;
                float size = (float)e.Value.GetType().GetProperty("Size").GetValue(e.Value, null);
                Check(name == Of(id).Asset, "Move It knows what object " + id + " is made from");
                Check((bool)Game.Call(e.Value, "isHidden") == (id == 2), "Move It knows whether object " + id + " is in a hidden layer");
                Check(size == (id >= 7 ? 4f : 2f), "Move It draws a circle of " + size + " meters around object " + id);
            }
            System.Collections.IList groups = (System.Collections.IList)Game.Get(part, "Groups");
            Check(groups.Count == 1 && ((System.Collections.ICollection)Game.Get(groups[0], "objects")).Count == 3 && (int)Game.Get(groups[0], "root").GetType().GetProperty("ProcId").GetValue(Game.Get(groups[0], "root"), null) == 4, "Move It knows the group and who leads it");
            M.Choose(3);
            Check(Mover.Chosen.Count == 3, "one of a group chooses all of them");
            ushort prop = Put(new Vector3(0f, 60f, 0f), 0f);
            Action.selection.Add(new MoveableProp(new InstanceID { Prop = prop }));
            List<int> ours = new List<int>();
            List<InstanceID> others = new List<InstanceID>();
            Studio.ChosenInMoveIt(ours, others);
            ours.Sort();
            Check(ours.Count == 3 && ours[0] == 3 && ours[2] == 5 && others.Count == 1 && others[0].Prop == prop, "our panel knows what is chosen in Move It when it is opened from there");
            G.Simulate(delegate { Singleton<PropManager>.instance.ReleaseProp(prop); });
            M.Close();
            Check(!City.Record.Changed && IsAsStored, "looking changes nothing");
            Close();
        }

        private static void Moving()
        {
            // The last one leans a little too little to stand straight, and Move It makes it stand straight.
            Open(Turned(1, 0f, 0f, 0f), Turned(2, 20f, 35f, 10f), Turned(3, 88f, 200f, 5f), Turned(4, 90f, 77f, 0f));
            StoredObject[] first = City.Record.Objects.ConvertAll<StoredObject>(delegate(StoredObject o) { return o.Copy(); }).ToArray();
            M.Choose(1, 2, 3, 4);
            for (int i = 0; i < 40; i++) M.Nudge(new Vector3(0.25f, 0.125f, -0.25f), 0f, false);
            for (int i = 0; i < 4; i++)
            {
                StoredObject o = City.Record.Objects[i];
                Check(IsAt(o, first[i].Position[0] + 10f, first[i].Position[1] + 5f, first[i].Position[2] - 10f), "object " + o.Id + " has been moved");
                Check(SameLook(o, first[i]), "object " + o.Id + " is turned as before, down to the last bit");
            }
            Check(Ours.IsBusy || Steps == 0, "it is not over while Move It goes on");
            Wait();
            Check(Steps == 1 && Ours.CanUndo == Text.StepOutside && Ours.Chosen.Count == 0, "all of it is one step in our panel");
            StoredObject moved = City.Record.Objects[2].Copy();
            Check(Same(Parts.In(G.Save())[2], moved), "the move is saved");
            M.Undo();
            Wait();
            Check(IsAsStored && Steps == 2, "Move It takes the move back, and the city is as before, down to the last bit");
            M.Redo();
            Wait();
            Check(Same(City.Record.Objects[2], moved), "Move It does it again");
            Ours.Undo();
            Ours.Undo();
            Ours.Undo();
            Check(IsAsStored && Ours.CanUndo == null, "our panel takes all of it back too");
            M.Close();
            M.Open();
            Check((Mover.PlaceOf(1) - Editor.At(first[0])).magnitude == 0f, "Move It sees that when it is opened again");
            M.Choose(2);
            // Up the hill, and there and back in the same step.
            M.Nudge(new Vector3(64f, 0f, 0f), 0f, true);
            Check(IsAt(Of(2), first[1].Position[0] + 64f, first[1].Position[1] + 1f, first[1].Position[2]), "it follows the ground: " + Editor.At(Of(2)));
            M.Nudge(new Vector3(-64f, 0f, 0f), 0f, true);
            Wait();
            Check(Ours.CanUndo == null, "what comes back to where it was is no step");
            Close();
        }

        private static void Dragging()
        {
            Open(Thing(1), Thing(2));
            M.Choose(1);
            G.Unity.Holds = true;
            M.Nudge(new Vector3(3f, 0f, 0f), 0f, false);
            Wait();
            Wait();
            M.Nudge(new Vector3(3f, 0f, 0f), 0f, false);
            Wait();
            Check(Steps == 0, "it is not over while the button of the mouse is held");
            G.Unity.Holds = false;
            Wait();
            Check(Steps == 1 && IsAt(Of(1), 16f, 60f, -1f), "a long drag is one step");
            M.Choose(2);
            M.Nudge(new Vector3(0f, 7f, 0f), 0f, false);
            // The player saves at once.
            Check(IsAt(Parts.In(G.Save())[1], 20f, 67f, -2f), "a move that is not over yet is saved too");
            // The player goes to our panel at once.
            Controller.Current.Outside.Finish();
            Check(Steps == 2, "our panel makes a step of what has been done so far");
            Close();
        }

        private static void Turning()
        {
            float[][] ways = { new float[] { 0f, 0f, 0f }, new float[] { 20f, 35f, 10f }, new float[] { -70f, 300f, 120f }, new float[] { 88f, 200f, 5f }, new float[] { 90f, 77f, 0f }, new float[] { -90f, 10f, 0f } };
            foreach (float[] way in ways)
            {
                StoredObject o = Turned(1, way[0], way[1], way[2]);
                string name = "turned " + way[0] + ", " + way[1] + ", " + way[2] + ": ";
                Open(o);
                M.Choose(1);
                Quaternion last = Editor.Facing(o);
                for (int i = 0; i < 100; i++)
                {
                    M.Nudge(Vector3.zero, 0.9f, false);
                    last = Quaternion.AngleAxis(-0.9f, Vector3.up) * last;
                }
                Check(Between(Editor.Facing(Of(1)), last) < 0.01f, name + "it is turned as it should be, " + Between(Editor.Facing(Of(1)), last) + " degrees off");
                Check((Editor.At(Of(1)) - Editor.At(o)).magnitude < 0.001f, name + "it stays where it is");
                // The smallest turn Move It can make.
                Wait();
                Quaternion before = Editor.Facing(Of(1));
                M.Nudge(Vector3.zero, 0.0137f, false);
                float turned = Between(Editor.Facing(Of(1)), before);
                Check(turned > 0.01f && turned < 0.018f, name + "it is turned a tiny bit, " + turned);
                Wait();
                Ours.Undo();
                Ours.Undo();
                Check(IsAsStored, name + "our panel takes it back");
                Close();
            }
        }

        private static void Copying()
        {
            StoredObject sign = Turned(5, 0f, 88f, 0f);
            sign.HasPicture = true;
            sign.Picture = "LOCALFOLDER/concrete2";
            sign.Color = new float[] { 0.2f, 0.4f, 0.6f, 1f };
            sign.Tiling = 3;
            sign.Layer = 0;
            sign.Visibility = 1;
            sign.Modules = new List<StoredModule> { new StoredModule { Names = new string[] { "TypeName" }, Values = new string[] { "Someone.TheirModule" } } };
            Open(Thing(1), sign, Thing(9));
            StoredObject first = Of(5).Copy();
            M.Choose(5);
            M.Copy(new Vector3(10f, 0f, 0f), 0f);
            StoredObject copy = Of(10);
            Check(City.Record.Objects.Count == 4 && copy != null, "there is a copy with a new number");
            Check(copy != null && IsAt(copy, first.Position[0] + 10f, first.Position[1], first.Position[2]) && SameLook(copy, first), "the copy has everything the first one has, and stands where it should");
            Check(Same(Of(5), first), "the first one is as before");
            Check(Mover.Chosen.Count == 1 && Mover.Chosen[0] == 10, "Move It has chosen the copy");
            M.Nudge(new Vector3(0f, 1f, 0f), 0f, false);
            Check(copy != null && IsAt(copy, first.Position[0] + 10f, first.Position[1] + 1f, first.Position[2]), "the copy can be moved at once");
            Wait();
            Check(Steps == 1, "a copy that is moved at once is one step");
            Ours.Undo();
            Check(IsAsStored, "our panel takes the copy back");
            Ours.Redo();
            Check(City.Record.Objects.Count == 4 && IsAt(Of(10), first.Position[0] + 10f, first.Position[1] + 1f, first.Position[2]), "and makes it again");
            Wait();
            M.Undo();
            M.Undo();
            Wait();
            Check(IsAsStored, "Move It takes the copy back");
            M.Choose(1, 5, 9);
            M.Copy(new Vector3(0f, 0f, 30f), 90f);
            Check(City.Record.Objects.Count == 6 && Mover.Chosen.Count == 3, "three copies at once");
            Wait();
            Check(Steps > 0 && SameLook(Of(10), Of(1)) == false, "the copies are turned");
            Close();
        }

        /// <summary>Move It asks for its copies while it is still making its own list of them. One that it gets then is missing in the list.</summary>
        private static void Early()
        {
            Open(Thing(1));
            object of = Game.Get(((System.Collections.IDictionary)Game.Get(Mover.Part, "visibleObjects"))[2u], "procObj");
            Type asked = of.GetType().Assembly.GetType("ProceduralObjects.Classes.PO_MoveIt");
            object[] with = new object[] { of, null, null };
            bool early = false;
            G.Simulate(delegate
            {
                asked.GetMethod("CallPOCloning").Invoke(null, new object[] { of });
                // There are new pictures on the screen in the meantime.
                for (int i = 0; i < 50 && !early; i++)
                {
                    System.Threading.Thread.Sleep(2);
                    early = (bool)asked.GetMethod("TryRetrieveClone").Invoke(null, with);
                }
            });
            Check(City.Record.Objects.Count == 2, "the copy is seen at once");
            Check(!early, "Move It does not get it before its own step is over");
            G.Simulate(delegate { });
            Check(!early && (bool)asked.GetMethod("TryRetrieveClone").Invoke(null, with) && with[1] != null && with[1] != of, "and gets it then");
            Check(!(bool)asked.GetMethod("TryRetrieveClone").Invoke(null, with), "but only once");
            Wait();
            Ours.Undo();
            Check(IsAsStored, "our panel takes it back");
            Close();
        }

        private static void Groups()
        {
            List<StoredObject> all = new List<StoredObject> { Thing(1) };
            all.AddRange(Group(4, 3, 4, 5));
            Open(all.ToArray());
            M.Choose(5);
            M.Copy(new Vector3(20f, 0f, 0f), 0f);
            Wait();
            StoredObject leader = City.Record.Objects.Find(delegate(StoredObject o) { return o.Id > 5 && o.Group == StoredObject.Root; });
            Check(City.Record.Objects.Count == 7 && leader != null && IsAt(leader, 60f, 60f, -4f), "the copy of the leader leads the copies");
            Check(leader != null && City.Record.Objects.FindAll(delegate(StoredObject o) { return o.InGroup && o.Group == leader.Id; }).Count == 2, "the other copies are in its group");
            Check(Of(3).Group == 4 && Of(4).Group == StoredObject.Root && Of(5).Group == 4, "the first group is as before");
            Check(Steps == 1, "copying a group is one step");
            // It is the same when Move It looks again.
            M.Close();
            M.Open();
            Check(((System.Collections.ICollection)Game.Get(Mover.Part, "Groups")).Count == 2, "Move It sees two groups");
            M.Choose(leader == null ? 3 : leader.Id);
            Check(Mover.Chosen.Count == 3, "one of the copies chooses all of them");
            M.Nudge(new Vector3(0f, 0f, 5f), 0f, false);
            Wait();
            M.Copy(new Vector3(20f, 0f, 0f), 0f);
            Wait();
            Check(City.Record.Objects.Count == 10 && City.Record.Objects.FindAll(delegate(StoredObject o) { return o.InGroup && o.Group == StoredObject.Root; }).Count == 3, "a copy of the copy is a group of its own");
            M.Undo();
            Wait();
            Check(City.Record.Objects.Count == 7, "Move It takes a whole group back");
            while (Ours.CanUndo != null) Ours.Undo();
            Check(IsAsStored, "our panel takes the groups back");
            Close();
        }

        private static void Deleting()
        {
            List<StoredObject> all = new List<StoredObject> { Thing(1), Thing(2) };
            all.AddRange(Group(4, 3, 4, 5));
            Open(all.ToArray());
            M.Choose(2);
            M.Delete();
            Wait();
            Check(City.Record.Objects.Count == 4 && Of(2) == null && Mover.Chosen.Count == 0, "Move It can delete");
            Check(Steps == 1, "to delete is one step");
            // Move It cannot bring it back, and chooses it all the same.
            M.Undo();
            M.Nudge(new Vector3(1f, 0f, 0f), 0f, false);
            Wait();
            Check(City.Record.Objects.Count == 4 && Steps == 1, "what is gone cannot be moved");
            Ours.Undo();
            Check(IsAsStored, "our panel brings it back to its place in the list");
            M.Close();
            M.Open();
            Check(Mover.Seen.Count == 5, "Move It sees it again");
            M.Choose(3);
            M.Delete();
            Wait();
            Check(City.Record.Objects.Count == 2, "Move It can delete a group");
            Ours.Undo();
            Check(IsAsStored, "our panel brings the group back");
            Close();
        }

        private static void Converting()
        {
            Open(Thing(1));
            PropInstance[] props = Singleton<PropManager>.instance.m_props.m_buffer;
            Vector3 at = new Vector3(40f, 70f, 12f);
            ushort prop = Put(at, 0.7f);
            at = props[prop].Position;
            float angle = props[prop].Angle;
            M.Convert(new InstanceID { Prop = prop });
            StoredObject o = Of(2);
            Check(City.Record.Objects.Count == 2 && o != null && (Editor.At(o) - at).magnitude < 0.01f, "Move It makes an object out of a prop, and it stands where the prop stood");
            Check(o != null && Between(Editor.Facing(o), Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.down)) < 0.05f, "it is turned as the prop was");
            Check(Mover.Chosen.Count == 1 && Mover.Chosen[0] == 2, "Move It has chosen it");
            G.Simulate(delegate { });
            Check(Standing == 0, "Move It has taken the prop away");
            Wait();
            Check(Steps == 1, "it is one step");
            Ours.Undo();
            G.Simulate(delegate { });
            Check(IsAsStored && Standing == 1 && props[prop].Info.name == Bench && props[prop].Position == at && props[prop].Angle == angle, "our panel takes it back, and the prop stands there again under its own number");
            Ours.Redo();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 2 && Standing == 0, "our panel makes it again, and the prop goes");
            Ours.Undo();
            G.Simulate(delegate { });
            // This time Move It is the one that takes it back. It looks at the objects again when the player comes back from our panel.
            M.Close();
            M.Open();
            M.Convert(new InstanceID { Prop = prop });
            Wait();
            M.Undo();
            Wait();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 1 && Standing == 1, "Move It takes it back, and the prop is there once");
            Ours.Undo();
            Ours.Undo();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 1 && Standing == 1, "our panel goes back over the same, and the prop is still there once");

            // The player has chosen a prop in Move It, and then changes it in our panel. An object takes its place.
            prop = (ushort)Array.FindIndex(props, delegate(PropInstance p) { return p.m_flags != 0; });
            Action.selection.Clear();
            Action.selection.Add(new MoveableProp(new InstanceID { Prop = prop }));
            M.Close();
            M.Open();
            Check(Action.selection.Count == 1, "what is chosen in Move It is still chosen when it is opened again");
            M.Close();
            Controller.Current.Studio.Invite(CS1ProceduralObjects.Standing.Prop(prop), false);
            Ours.Do("test", delegate(StoredObject changed) { changed.Position = new float[] { 1f, 2f, 3f }; });
            Ours.End();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 2 && Standing == 0, "our panel makes an object of that prop");
            M.Open();
            Check(Action.selection.Count == 0, "Move It lets go of the prop, because it is gone");
            M.Close();
            Ours.Undo();
            G.Simulate(delegate { });
            M.Open();

            // The city has a boat at the bottom of the sea, and the game shows it on the water.
            prop = (ushort)Array.FindIndex(props, delegate(PropInstance p) { return p.m_flags != 0; });
            PropInfo boat = PrefabCollection<PropInfo>.FindLoaded(Bench);
            Func<Vector3, float> water = Ground.Water;
            boat.m_requireWaterMap = boat.m_requireHeightMap = true;
            Ground.Water = delegate { return 95f; };
            M.Convert(new InstanceID { Prop = prop });
            o = Of(City.Record.Objects[City.Record.Objects.Count - 1].Id);
            Check(City.Record.Objects.Count == 2 && (Editor.At(o) - new Vector3(at.x, 95f, at.z)).magnitude < 0.01f, "a boat that Move It makes an object of floats: " + Editor.At(o) + ", stored at " + at);
            M.Nudge(new Vector3(5f, 0f, 0f), 0f, false);
            Wait();
            G.Simulate(delegate { });
            Check(IsAt(o, at.x + 5f, 95f, at.z) && Standing == 0, "and still does when Move It moves it: " + Editor.At(o));
            Ours.Undo();
            Ours.Undo();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 1 && Standing == 1 && Mathf.Abs(props[prop].Position.y - at.y) < 0.01f, "the boat itself comes back where it was");
            Ground.Water = water;
            boat.m_requireWaterMap = boat.m_requireHeightMap = false;
            Close();

            // There are no objects in this city yet, so nothing is shown. Three of the same kind are made into objects at once.
            prop = (ushort)Array.FindIndex(props, delegate(PropInstance p) { return p.m_flags != 0; });
            Open();
            Check(Mover.Seen.Count == 0 && Controller.Current.Drawing == null, "Move It opens in a city without objects");
            ushort second = Put(new Vector3(80f, 70f, 12f), 0f), third = Put(new Vector3(120f, 70f, 12f), 0f);
            M.Convert(new InstanceID { Prop = third }, new InstanceID { Prop = prop }, new InstanceID { Prop = second });
            Wait();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 3 && Standing == 0 && Mathf.Abs(City.Record.Objects[0].Position[0] - 120f) < 0.3f, "Move It makes the first objects in a city");
            Ours.Undo();
            G.Simulate(delegate { });
            Check(City.Record.Objects.Count == 0 && Standing == 3 && props[prop].Position == at && Mathf.Abs(props[second].Position.x - 80f) < 0.3f && Mathf.Abs(props[third].Position.x - 120f) < 0.3f, "each of them comes back where it was");
            Close();
        }

        /// <summary>The player has put a prop of the game in the city.</summary>
        private static ushort Put(Vector3 at, float angle) { return G.Put(Bench, at, angle); }

        /// <summary>How many props of the game there are.</summary>
        private static int Standing { get { return Array.FindAll(Singleton<PropManager>.instance.m_props.m_buffer, delegate(PropInstance p) { return p.m_flags != 0; }).Length; } }

        /// <summary>Move It has no room for the numbers of some objects.</summary>
        private static void TooHigh()
        {
            foreach (int id in new int[] { 0xFFFFFF, int.MaxValue / 2, -5 })
            {
                Open(Thing(1), Thing(id));
                Check(Mover.Seen.Count == 0, "Move It sees nothing when an object has the number " + id);
                M.Close();
                Check(IsAsStored, "nothing has changed when an object has the number " + id);
                Close();
            }
        }

        private static void Switches(PluginManager.PluginInfo moveIt)
        {
            Open(Thing(1));
            M.Choose(1);
            M.Nudge(new Vector3(5f, 0f, 0f), 0f, false);
            Controller.Current.Change(delegate(Settings s) { s.ForOthers = false; });
            G.Frames(3);
            Check(!Mover.IsJoined && !Mover.IsActive && GameObject.Find("Logic_ProceduralObjects") == null, "the option is off: Move It leaves the objects alone");
            Check(IsAt(Of(1), 15f, 60f, -1f) && Steps == 1, "the option is off: what was done before that stays");
            // It still has the object in its hand.
            M.Nudge(new Vector3(5f, 0f, 0f), 0f, false);
            Wait();
            Check(IsAt(Of(1), 15f, 60f, -1f), "the option is off: nothing is done to the objects");
            Controller.Current.Change(delegate(Settings s) { s.ForOthers = true; });
            G.Frames(3);
            Check(Mover.IsJoined, "the option is on again: Move It sees the objects");
            M.Open();
            M.Choose(1);
            M.Nudge(new Vector3(5f, 0f, 0f), 0f, false);
            Check(IsAt(Of(1), 20f, 60f, -1f), "the option is on again: Move It moves the objects");
            M.Close();
            object part = Mover.Part;
            Game.Call(Controller.Current, "MeetOthers");
            Check(Mover.Part == part, "Move It is only told once");
            Close();

            G.Turn(moveIt, false);
            G.Open(G.FileWith(_stored), Mode.LoadGame, "Test");
            Check(Mover.Part == null, "Move It is off: nothing is done to it");
            G.Turn(moveIt, true);
            Check(Mover.IsJoined, "Move It is turned on in an open city: it sees the objects");
            G.Frames(2);
            M.Open();
            Check(Mover.Seen.Count == 1, "Move It is turned on in an open city: it works");
            Close();
        }

        /// <summary>How long it all takes in the largest of the player's cities. Every asset in it is a small square here, so everything is shown.</summary>
        private static void Many()
        {
            byte[] all;
            _stored = Parts.StoredIn("Haneda29", out all);
            Dictionary<string, bool> made = new Dictionary<string, bool>();
            foreach (StoredObject o in Record.ReadObjects(all, new List<string>()))
            {
                if (made.ContainsKey(o.Kind + o.Asset) || Shapes.Known(o.Asset) != null) continue;
                made[o.Kind + o.Asset] = true;
                if (o.Kind == StoredObject.Building) G.Building(o.Asset, 8f); else G.Prop(o.Asset, 2f);
            }
            G.Open(G.FileWith(_stored), Mode.LoadGame, "Haneda29");
            G.Frames(3);
            int shown = Controller.Current.Drawing.Shows;
            Check(shown > 12000, "everything is shown");
            double still = Time(delegate { G.Frames(100); }) / 100;
            Report("opened with " + shown + " objects", Time(M.Open));
            Check(Mover.Seen.Count == shown, "Move It sees all of them");
            Report("a picture on the screen more than without Move It", Time(delegate { G.Frames(100); }) / 100 - still);
            List<StoredObject> objects = City.Record.Objects;
            foreach (int count in new int[] { 1, 300, 1600 })
            {
                int[] some = objects.FindAll(delegate(StoredObject o) { return !o.InGroup; }).GetRange(1000, count).ConvertAll<int>(delegate(StoredObject o) { return o.Id; }).ToArray();
                M.Choose(some);
                Report(count + " objects are moved the first time", Time(delegate { M.Nudge(new Vector3(1f, 0f, 0f), 0f, false); }));
                Report(count + " objects are moved again", Time(delegate { for (int i = 0; i < 10; i++) M.Nudge(new Vector3(1f, 0f, 0f), 0f, false); }) / 10);
                double longest = 0;
                for (int i = 0; i < 30; i++) longest = Math.Max(longest, Time(delegate { G.Frames(1); }));
                Report("the longest time a picture takes while that becomes a step", longest);
                if (count > 300) continue;
                Report(count + " objects are copied", Time(delegate { M.Copy(new Vector3(0f, 0f, 50f), 0f); }));
                Wait();
                Report(count + " objects are deleted", Time(M.Delete));
                Wait();
            }
            Report("our panel takes all of it back", Time(delegate { while (Ours.CanUndo != null) Ours.Undo(); }));
            // The old mod writes the same objects in another way, so they are compared one by one.
            List<StoredObject> before = Record.ReadObjects(all, new List<string>()), now = Parts.In(G.Save());
            bool same = before.Count == now.Count;
            for (int i = 0; same && i < now.Count; i++) same = Same(before[i], now[i]);
            Check(same, "all of them are as they were, down to the last bit");
            Close();
            Parts.OnlyOurs(0);
        }

        private static double Time(System.Action what)
        {
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            what();
            return time.Elapsed.TotalMilliseconds;
        }

        private static void Report(string what, double ms) { Console.WriteLine("  " + what + ": " + ms.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " ms"); }

        private static void FindIt(PluginManager.PluginInfo findIt)
        {
            Type tool = null;
            foreach (Assembly a in findIt.GetAssemblies()) if (a.GetName().Name == "FindIt") tool = a.GetType("FindIt.ProceduralObjectsTool");
            PropInfo bench = PrefabCollection<PropInfo>.FindLoaded(Bench);
            Open(Thing(1), Thing(2), Parts.Thing(3, Shapes.Cube));
            tool.GetMethod("UpdatePOInfoList").Invoke(null, null);
            Check((uint)tool.GetMethod("GetPrefabPOInstanceCount").Invoke(null, new object[] { bench }) == 2, "Find It counts the objects");
            Vector3 one = (Vector3)tool.GetMethod("GetPOInstancePosition").Invoke(null, new object[] { bench }), two = (Vector3)tool.GetMethod("GetPOInstancePosition").Invoke(null, new object[] { bench });
            Check(one == Editor.At(Of(1)) && two == Editor.At(Of(2)), "Find It goes from one to the next");
            Close();
            tool.GetMethod("UpdatePOInfoList").Invoke(null, null);
            Check((uint)tool.GetMethod("GetPrefabPOInstanceCount").Invoke(null, new object[] { bench }) == 0, "Find It finds nothing in the main menu");
        }
    }
}
#endif
