using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// What other mods see of our objects and may do with them. Move It and Find It only know how to talk with the old mod, so our small file
    /// answers to its names and asks here. Whatever they do is a step that can be taken back in our panel too. All of it is for the main thread.
    /// </summary>
    public sealed class Outside
    {
        /// <summary>What another mod does belongs to the same step until nothing has happened for this long, in seconds.</summary>
        private const float Pause = 0.4f;
        /// <summary>Move It finishes its copies a moment after its tool has been put away. In seconds.</summary>
        private const float After = 3f;
        /// <summary>Move It adds one to the number of an object and hides it in a number of the game that has room for this much.</summary>
        private const int HighestId = 0xFFFFFE;

        private readonly Controller _controller;
        private readonly CityRecord _record;
        private readonly Dictionary<string, PrefabInfo> _props = new Dictionary<string, PrefabInfo>(), _buildings = new Dictionary<string, PrefabInfo>();
        /// <summary>What the small file has made.</summary>
        private GameObject _there;
        /// <summary>What Move It has just made, and what each of them was made from.</summary>
        private readonly Dictionary<StoredObject, Standing> _landing = new Dictionary<StoredObject, Standing>();
        private Type _moveIt, _lookedAt;
        private float _inUse, _last;
        /// <summary>Another mod than Move It says all the time where things are to be, and where that is.</summary>
        private bool _placing;
        private readonly Dictionary<StoredObject, Spot> _placed = new Dictionary<StoredObject, Spot>();

        /// <summary>Without a turn it stays turned as it is.</summary>
        private struct Spot { public float[] At, Turn; }

        private Outside(Controller controller, CityRecord record)
        {
            _controller = controller;
            _record = record;
        }

        /// <summary>Lets other mods see our objects from now on. That needs our own small file, so the old mod must not be on this computer.</summary>
        /// <returns>Null when it cannot be done. Then everything else works as usual.</returns>
        public static Outside Begin(Controller controller, CityRecord record)
        {
            if (OldNames.Whose != OldNames.Owner.Us) return null;
            Outside o = new Outside(controller, record);
            try
            {
                o._there = (GameObject)OldNames.Ours.GetType(OldNames.Mark).GetMethod("Start").Invoke(null, new object[] { o });
                return o;
            }
            catch (Exception e)
            {
                Log.Write("Other mods cannot see the objects. " + e);
                return null;
            }
        }

        public void Close()
        {
            Finish();
            Away.With(_there);
            _there = null;
        }

        /// <summary>Something went wrong. Other mods do not see the objects any more, and everything else goes on.</summary>
        public void Fail(Exception e) { _controller.FailOthers(e); }

        // What there is

        /// <summary>Everything that can be seen in this city, in the order of the city.</summary>
        public List<StoredObject> Objects
        {
            get
            {
                List<StoredObject> all = new List<StoredObject>();
                if (_controller.Drawing == null || _controller.Studio == null) return all;
                foreach (StoredObject o in _record.Objects) if (_controller.Drawing.AssetOf(o) != null) all.Add(o);
                // A new object gets a higher number than all others, so one that is too high would spoil the copies too.
                if (_record.NewId() > HighestId / 2 || all.Exists(delegate(StoredObject o) { return o.Id < 0; })) all.Clear();
                return all;
            }
        }

        public bool IsHidden(uint layer)
        {
            foreach (StoredLayer l in _record.Layers) if (l.Id == layer) return l.Hidden;
            return false;
        }

        /// <summary>How far an object reaches to the sides, in meters.</summary>
        public float SizeOf(StoredObject o)
        {
            Bounds b = _controller.Drawing.BoxOf(o);
            return Mathf.Max(b.extents.x, b.extents.z);
        }

        /// <summary>The prop or building that an object is made from. Our own shapes, and what was made from a vehicle, have one that is only a name.</summary>
        public PrefabInfo InfoOf(StoredObject o)
        {
            bool building = o.Kind == StoredObject.Building;
            Dictionary<string, PrefabInfo> known = building ? _buildings : _props;
            PrefabInfo info;
            if (known.TryGetValue(o.Asset, out info) && info != null) return info;
            if (building) info = Assets.BuildingOf(o.Asset); else info = Assets.PropOf(o.Asset);
            if (info == null) info = NameOnly(o.Asset);
            return known[o.Asset] = info;
        }

        private PropInfo NameOnly(string name)
        {
            GameObject g = new GameObject(name);
            // The game must not take it for one of its own.
            g.SetActive(false);
            if (_there != null) g.transform.parent = _there.transform;
            return g.AddComponent<PropInfo>();
        }

        /// <summary>All props and buildings that an object can be made from.</summary>
        public static List<PrefabInfo> Usable
        {
            get
            {
                List<PrefabInfo> all = new List<PrefabInfo>();
                for (uint i = 0; i < PrefabCollection<PropInfo>.LoadedCount(); i++)
                {
                    PropInfo p = PrefabCollection<PropInfo>.GetLoaded(i);
                    if (p != null && p.m_mesh != null && p.m_material != null) all.Add(p);
                }
                for (uint i = 0; i < PrefabCollection<BuildingInfo>.LoadedCount(); i++)
                {
                    // The city stores the shape of every building, so it has to be there to be read.
                    BuildingInfo b = PrefabCollection<BuildingInfo>.GetLoaded(i);
                    if (b != null && b.m_mesh != null && b.m_mesh.isReadable && b.m_material != null) all.Add(b);
                }
                return all;
            }
        }

        // What is done to them

        /// <summary>Whether Move It is open, or was a moment ago. Only then it is worth the time to look at what it has done.</summary>
        public bool IsInUse
        {
            get
            {
                ToolController tools = ToolsModifierControl.toolController;
                ToolBase tool = tools == null ? null : tools.CurrentTool;
                Type type = tool == null ? null : tool.GetType();
                // The name of a type is made anew each time somebody asks for it.
                if (type != null && _moveIt == null && type != _lookedAt)
                {
                    _lookedAt = type;
                    if (Mods.AsksForObjects(type)) _moveIt = type;
                }
                if (type != null && type == _moveIt) _inUse = Time.realtimeSinceStartup + After;
                return IsBusy || Time.realtimeSinceStartup < _inUse;
            }
        }

        /// <summary>Another mod is doing something, and it is not finished.</summary>
        public bool IsBusy { get; private set; }

        private Editor Editor { get { return _controller.Studio.Need(); } }

        /// <param name="placing">Somebody uses <see cref="Place"/>. Otherwise it is Move It.</param>
        private void Go(bool placing)
        {
            if (placing != _placing) Finish();
            _placing = placing;
            _last = Time.realtimeSinceStartup;
            if (IsBusy) return;
            Editor.Choose();
            Editor.Gather();
            _controller.Drawing.Loose = true;
            IsBusy = true;
        }

        /// <summary>Gives objects another place, turn, color or group.</summary>
        /// <param name="change">Gives an object everything the way it is to be now. It is asked for all that have been changed in this step.</param>
        public void Change(IEnumerable<StoredObject> which, Action<StoredObject> change)
        {
            Go(false);
            Do(Text.StepOutside, which, change);
        }

        /// <summary>
        /// Puts many objects somewhere else, for another mod than Move It. It is quick enough to be done in every frame, and is one step until it has
        /// not been done for a while.
        /// </summary>
        /// <param name="turns">Null leaves them turned as they are.</param>
        public void Place(IList<StoredObject> which, float[][] at, float[][] turns)
        {
            Go(true);
            for (int i = 0; i < which.Count; i++)
            {
                Spot s;
                _placed.TryGetValue(which[i], out s);
                _placed[which[i]] = new Spot { At = at[i], Turn = turns == null ? s.Turn : turns[i] };
            }
            Do(Text.StepMod, which, delegate(StoredObject o)
            {
                Spot s;
                if (!_placed.TryGetValue(o, out s)) return;
                o.Position = s.At;
                if (s.Turn != null) o.Rotation = s.Turn;
            });
        }

        /// <summary>What was placed is put down, because the same mod does something else now.</summary>
        public void StopPlacing() { if (_placing) Finish(); }

        private void Do(string name, IEnumerable<StoredObject> which, Action<StoredObject> change)
        {
            // Who was changed before stays in the hand, because the next change is most often about the same ones.
            List<StoredObject> more = null;
            foreach (StoredObject o in which)
            {
                if (Editor.IsChosen(o)) continue;
                if (more == null) more = new List<StoredObject>(Editor.Chosen);
                more.Add(o);
            }
            if (more != null) Editor.Choose(more);
            Editor.Do(name, change);
        }

        /// <summary>Puts a second one of each where the first one is. They are in no group.</summary>
        public List<StoredObject> Copy(IEnumerable<StoredObject> which)
        {
            Go(false);
            List<StoredObject> all = new List<StoredObject>();
            foreach (StoredObject o in which)
            {
                StoredObject c = o.Copy();
                c.InGroup = false;
                c.Group = 0;
                all.Add(c);
            }
            Editor.Put(Text.StepOutside, all, null);
            return all;
        }

        /// <summary>
        /// A new object that looks as its asset does in the game, for one of the props and buildings that are chosen in Move It. It has to be
        /// moved to its place. Move It takes the original away, and when the step is taken back in our panel, that comes back too.
        /// </summary>
        /// <returns>Null when no object can be made from it.</returns>
        public StoredObject Make(PrefabInfo info)
        {
            Drawing drawing = _controller.Need();
            PropInfo prop = info as PropInfo;
            BuildingInfo building = info as BuildingInfo;
            Asset asset = drawing == null || info == null ? null : drawing.Catalog.Find(info.name, building != null);
            if (!Studio.CanUse(asset)) return null;
            Go(false);
            StoredObject o = Standing.Make(_controller.Settings, asset, Vector3.zero, Quaternion.identity, 1f, building != null ? building.m_color0 : prop.m_color0);
            // Those that are objects already are not chosen any more, so it is the first one that is left.
            Standing original = null;
            Mods.InMoveIt(delegate(InstanceID id) { return (original = Standing.Going(id, info)) != null; });
            if (original != null) _landing[o] = original;
            Editor.Put(Text.StepOutside, new StoredObject[] { o }, original);
            return o;
        }

        /// <summary>
        /// Move It puts a new object where the thing it is made from is stored. A boat is stored at the bottom of the sea, so its object has to
        /// come up to where the game has shown it.
        /// </summary>
        public Vector3 Land(StoredObject o, Vector3 at)
        {
            Standing was;
            if (_landing.Count == 0 || !_landing.TryGetValue(o, out was)) return at;
            _landing.Remove(o);
            if (at.Equals(was.Stored)) at.y = was.At.y;
            return at;
        }

        public void Delete(IEnumerable<StoredObject> which)
        {
            Go(false);
            Editor.Choose(which);
            _controller.Studio.Delete();
        }

        /// <summary>Has to be called each frame. When nothing has happened for a while, all that was done becomes one step.</summary>
        public void Tick()
        {
            if (!IsBusy) return;
            // While a button is held the player may go on.
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1)) _last = Math.Max(_last, Time.realtimeSinceStartup - Pause / 2f);
            if (Time.realtimeSinceStartup > _last + Pause) Finish();
        }

        /// <summary>What our panel has taken away since then is not chosen in Move It any more. It does not find that out by itself when it is opened.</summary>
        public void LetGo()
        {
            Dictionary<int, bool> here = null;
            Mods.LetGoInMoveIt(delegate(InstanceID i)
            {
                if (i.NetLane == 0) return false;
                if (here == null)
                {
                    here = new Dictionary<int, bool>();
                    foreach (StoredObject o in _record.Objects) here[o.Id] = true;
                }
                return !here.ContainsKey((int)i.NetLane - 1);
            });
        }

        /// <summary>The next thing is a step of its own.</summary>
        public void Finish()
        {
            if (!IsBusy) return;
            IsBusy = false;
            _landing.Clear();
            _placed.Clear();
            if (_controller.Studio == null || _controller.Drawing == null) return;
            Editor.Gathered();
            Editor.Choose();
            _controller.Drawing.Loose = false;
            _controller.Rest();
        }
    }
}
