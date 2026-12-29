using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What the studio does with what belongs to the game: the props and buildings in the city, and the game's own tools.</summary>
    public sealed partial class Studio
    {
        /// <summary>How many props of the game are taken over from Move It when the panel is opened.</summary>
        private const int MostInvited = 50;

        private Finder _finder;
        private ObjectTool _tool;
        /// <summary>What the player has copied, and the place on the map below the middle of it.</summary>
        private readonly List<StoredObject> _clip = new List<StoredObject>();
        private Vector3 _clipFoot;
        public bool HasClip { get { return _clip.Count > 0; } }

        // Props and buildings that stand in the city

        /// <summary>The prop or building of the game that the player points at, or null.</summary>
        /// <param name="far">How far away the ground is or an object of ours. Afterwards it is how far away the thing is.</param>
        /// <param name="ours">The object of ours that is there, or null.</param>
        public Standing StandingUnder(Ray line, ref float far, StoredObject ours)
        {
            if (!Settings.TakeProps && !Settings.TakeBuildings) return null;
            return Found.Under(line, ref far, ours == null ? 0f : Drawing.BoxOf(ours).extents.magnitude, Settings.TakeProps, Settings.TakeBuildings);
        }

        private Asset AssetOf(Standing s) { return Drawing.Catalog.Find(s.AssetName, s.IsBuilding); }

        public string NameOf(Standing s) { return Missing.Tidy(s.AssetName); }

        /// <summary>Whether an object can be made from it. A building needs its shape for that, because the city stores it with every building.</summary>
        internal static bool CanUse(Asset asset) { return asset != null && (!asset.Building || asset.Form != null); }

        /// <summary>The box around it, or null when nothing can be made from it.</summary>
        public Handles.Box? BoxOf(Standing s)
        {
            Asset asset = AssetOf(s);
            if (!CanUse(asset)) return null;
            Bounds b = Sizing.Own(asset);
            Vector3 size = Standing.SizeOf(asset, s.Scale);
            return Around(new Bounds(Vector3.Scale(b.center, size), Vector3.Scale(b.size, size)), asset, s.At, s.Turn, Drawing.SlopeOf(asset, s.At, s.Turn));
        }

        /// <summary>Chooses something that belongs to the game. When that cannot be done, the player is told why.</summary>
        /// <param name="more">Together with what is chosen already.</param>
        public bool Invite(Standing s, bool more)
        {
            Asset asset = AssetOf(s);
            if (!CanUse(asset)) { Say(string.Format(Text.CannotUse, NameOf(s))); return false; }
            if (more && (s.Stays || Editor.IsFixed)) { Say(Text.BuildingAlone); return false; }
            if (!Editor.Invite(s.Like(asset, Settings), s, more ? new List<StoredObject>(Editor.Chosen) : null)) { Say(string.Format(Text.CannotUse, NameOf(s))); return false; }
            if (s.Shines) Say(Text.NoLight);
            return true;
        }

        /// <summary>The props of the game that are chosen.</summary>
        public List<Standing> Invited
        {
            get
            {
                List<Standing> all = new List<Standing>();
                foreach (StoredObject o in Editor.Chosen) { Standing s = Editor.OriginalOf(o) as Standing; if (s != null) all.Add(s); }
                return all;
            }
        }

        /// <summary>The building of the game that is chosen, or null.</summary>
        public Standing House { get { return Editor.Main == null ? null : Editor.OriginalOf(Editor.Main) as Standing; } }

        /// <summary>Whether the chosen building can leave the city without taking roads or pipes with it.</summary>
        public bool CanMakeFree { get { return House != null && House.CanLeave; } }

        /// <summary>The same as <see cref="Lift()"/> for a building of the game.</summary>
        /// <returns>False when nothing in it can be shown.</returns>
        public bool Lift(Standing house)
        {
            List<StoredObject> parts = house.All(Drawing.Catalog, Settings, Settings.WithParts);
            if (parts.Count == 0) { Say(string.Format(Text.CannotUse, NameOf(house))); return false; }
            Join(parts);
            Lift(parts, new Source { Theirs = new List<Standing> { house } });
            return true;
        }

        /// <summary>Puts an object that looks like the chosen building beside it. The building stays as it is.</summary>
        public void FreeCopy()
        {
            List<StoredObject> parts = House.All(Drawing.Catalog, Settings, Settings.WithParts);
            List<Handles.Box> boxes = parts.ConvertAll<Handles.Box>(delegate(StoredObject o) { Asset asset = Drawing.Find(o); return Around(Sizing.Box(o, asset), asset, Editor.At(o), Editor.Facing(o), new Slope()); });
            Vector3 way = House.Turn * Vector3.right;
            Shift(parts, way * Across(boxes, way));
            Join(parts);
            Editor.Put(Text.StepCopy, parts, null);
            _panel.Show(Page.Move);
        }

        /// <summary>Puts an object that looks like the chosen building in its place. The building leaves the city.</summary>
        public void MakeFree()
        {
            Standing house = House;
            if (!CanMakeFree) return;
            List<StoredObject> parts = house.All(Drawing.Catalog, Settings, true);
            Join(parts);
            Editor.Put(Text.StepFree, parts, house);
        }

        /// <summary>Makes a group of objects that are not in the city yet. The first one leads it.</summary>
        private void Join(List<StoredObject> parts)
        {
            if (parts.Count < 2) return;
            // They get their numbers in the same order.
            int first = _record.NewId();
            for (int i = 0; i < parts.Count; i++) { parts[i].InGroup = true; parts[i].Group = i == 0 ? StoredObject.Root : first; }
        }

        // The game's tools

        /// <summary>
        /// The key that opens the panel was pressed. When there is a prop or building in the hand of the game's own tool, an object is made of it
        /// where the mouse is. What is chosen in Move It, or in our own mod Select, is chosen here too.
        /// </summary>
        public void KeyPressed()
        {
            ToolController tools = ToolsModifierControl.toolController;
            if (tools != null && tools.CurrentTool != null && Mods.IsMoveIt(tools.CurrentTool.GetType()))
            {
                List<int> chosen = new List<int>();
                List<InstanceID> others = new List<InstanceID>();
                ChosenInMoveIt(chosen, others);
                OpenWith(chosen, others);
                return;
            }
            if (FromHand()) return;
            Toggle();
        }

        /// <summary>
        /// The key that makes an object of what is in the hand. Find It puts the chosen prop, building or decal in the game's own tool, so this
        /// works there too. With nothing in the hand it does nothing.
        /// </summary>
        public void MakePressed() { FromHand(); }

        /// <summary>Makes an object of the prop, building or decal in the hand of the game's own tool, where the mouse is.</summary>
        /// <returns>False when there is nothing in the hand that can be made into an object.</returns>
        private bool FromHand()
        {
            ToolController tools = ToolsModifierControl.toolController;
            PropTool props = tools == null ? null : tools.CurrentTool as PropTool;
            BuildingTool buildings = tools == null ? null : tools.CurrentTool as BuildingTool;
            PropInfo prop = props != null && props.m_mode == PropTool.Mode.Single ? props.m_prefab : null;
            BuildingInfo building = buildings != null && buildings.m_relocate == 0 ? buildings.m_prefab : null;
            if (prop == null && building == null || !Settings.Has(Function.Make)) return false;
            float angle = prop != null ? props.m_angle : buildings.m_angle;
            Open();
            if (!IsOpen) return true;
            PrefabInfo info = prop != null ? (PrefabInfo)prop : building;
            Quaternion turn = Quaternion.AngleAxis(angle, Vector3.down);
            if (FetchInstead(info.name, turn)) return true;
            Asset asset = Drawing.Catalog.Find(info.name, building != null);
            if (!CanUse(asset)) { Say(string.Format(Text.CannotUse, Missing.Tidy(info.name))); return true; }
            Color color = prop != null ? prop.m_color0 : building.m_color0;
            Vector3 at = Pointed(asset.Decal, asset.Floats);
            List<StoredObject> parts = new List<StoredObject> { Standing.Make(Settings, asset, at, turn, 1f, color) };
            if (building != null && building.m_subBuildings != null && Settings.WithParts)
                foreach (BuildingInfo.SubInfo s in building.m_subBuildings)
                {
                    Asset part = s.m_buildingInfo == null ? null : Drawing.Catalog.Find(s.m_buildingInfo.name, true);
                    // The game keeps its parts in its own directions, and turned the same way around as itself.
                    if (CanUse(part)) parts.Add(Standing.Make(Settings, part, at + turn * s.m_position, Quaternion.AngleAxis(angle + s.m_angle, Vector3.down), 1f, color));
                }
            Join(parts);
            Editor.Put(Text.StepMake, parts, null);
            _panel.Show(Page.Move);
            return true;
        }

        /// <param name="ours">Gets the numbers of our objects.</param>
        /// <param name="others">Gets the props and buildings of the game.</param>
        public static void ChosenInMoveIt(List<int> ours, List<InstanceID> others)
        {
            Mods.InMoveIt(delegate(InstanceID i)
            {
                if (i.NetLane != 0) ours.Add((int)i.NetLane - 1);
                else if (i.Prop != 0 || i.Building != 0) others.Add(i);
                return false;
            });
        }

        /// <summary>Opens the panel with these objects chosen, and as many of the props and buildings as can be.</summary>
        private void OpenWith(List<int> ours, List<InstanceID> others)
        {
            Open();
            if (!IsOpen) return;
            Dictionary<int, bool> chosen = new Dictionary<int, bool>();
            foreach (int id in ours) chosen[id] = true;
            Editor.Choose(_record.Objects.FindAll(delegate(StoredObject o) { return chosen.ContainsKey(o.Id) && Drawing.AssetOf(o) != null; }));
            // Each of them is made into something that can be changed, so a whole part of the city would take its time.
            if (others.Count > MostInvited) return;
            foreach (InstanceID i in others)
            {
                Standing s = i.Prop != 0 ? Standing.Prop(i.Prop) : Standing.Whole(i.Building);
                if (s != null && CanUse(AssetOf(s)) && (!s.Stays || Editor.Main == null) && !Editor.IsFixed) Invite(s, Editor.Main != null);
            }
        }

        // Copying and putting down

        /// <summary>The place the mouse points at. Over a window it is what the player looks at.</summary>
        /// <param name="painted">Whether it is for a decal.</param>
        /// <param name="floats">Whether it is for a boat.</param>
        private Vector3 Pointed(bool painted, bool floats)
        {
            Transform eye = Camera.main.transform;
            Ray line = IsOverCity ? Camera.main.ScreenPointToRay(Input.mousePosition) : new Ray(eye.position, eye.forward);
            Vector3 at;
            return Meets(line, null, null, painted, floats, out at) && Vector3.Distance(line.origin, at) <= FarthestNew ? at : PlaceOn(line, floats);
        }

        /// <summary>Whether all of them are decals. Those are only painted on some things, and go past everything else.</summary>
        private bool ArePainted(IList<StoredObject> all)
        {
            foreach (StoredObject o in all) { Asset asset = AssetOf(o) ?? Drawing.Catalog.Find(o.Asset, o.Kind == StoredObject.Building); if (asset == null || !asset.Decal) return false; }
            return all.Count > 0;
        }

        /// <summary>Nothing is farther away than this, in meters.</summary>
        private const float Sky = 6000f;

        /// <summary>The first place that a line meets in the city: on the ground, a road, a roof, a prop or an object of ours.</summary>
        /// <param name="dragged">What of the game is being dragged. The line goes through that and through all that is chosen. Null when nothing is dragged.</param>
        /// <param name="floats">The line also ends on the water.</param>
        public bool Meets(Ray line, IList<Standing> dragged, bool floats, out Vector3 at) { return Meets(line, dragged, dragged == null ? null : _source, dragged != null && ArePainted(Editor.Chosen), floats, out at); }

        private bool Meets(Ray line, IList<Standing> dragged, Source source, bool painted, bool floats, out Vector3 at)
        {
            bool ground = Relief.Meet(line, floats ? Ground.Water : Ground.Height, out at);
            float far = ground ? Vector3.Distance(line.origin, at) : Sky;
            Predicate<StoredObject> counts = delegate(StoredObject o) { return !AssetOf(o).Decal && (!painted || AssetOf(o).TakesPaint) && !(dragged != null && Editor.IsChosen(o)) && !(source != null && source.Ours.Contains(o)); };
            bool found = Drawing.Under(line, ref far, counts) != null;
            float stops = Found.Stops(line, far, dragged, source == null ? null : source.Theirs, painted);
            if (stops < far) { far = stops; found = true; }
            if (found) at = line.GetPoint(far);
            return ground || found;
        }

        /// <summary>What a copy was taken from, while the copy is dragged away.</summary>
        private sealed class Source
        {
            public HashSet<StoredObject> Ours = new HashSet<StoredObject>();
            public List<Standing> Theirs;
            /// <summary>The boxes around all of it.</summary>
            public List<Handles.Box> Boxes = new List<Handles.Box>();
        }

        /// <summary>It does not count until the mouse has been beside it. Otherwise the copy would lie on top of it at once.</summary>
        private Source _source;

        private void Lift(IList<StoredObject> copies, Source from)
        {
            Editor.Lift(Text.StepCopy, copies);
            // The copies are still in the same place.
            foreach (StoredObject o in copies) from.Boxes.Add(BoxOf(o));
            _source = from;
            Measure();
        }

        /// <summary>For a drag that leaves nothing behind.</summary>
        public void ForgetSource() { _source = null; }

        /// <summary>From when a line has gone past what the copy was taken from, the copy can be put on that too.</summary>
        public void PassSource(Ray line)
        {
            if (_source == null) return;
            foreach (Handles.Box b in _source.Boxes) if (Finder.Meets(line, b)) return;
            _source = null;
        }

        private Finder Found { get { return _finder ?? (_finder = new Finder(Drawing.Catalog)); } }

        /// <summary>Where a line meets the ground, or a place near the player when that is far away.</summary>
        private static Vector3 PlaceOn(Ray line, bool floats)
        {
            Vector3 at;
            if (Relief.Meet(line, floats ? Ground.Water : Ground.Height, out at) && Vector3.Distance(line.origin, at) <= FarthestNew) return at;
            at = line.GetPoint(NearNew);
            at.y = new Footing(floats).At(at);
            return at;
        }

        /// <summary>Remembers what is chosen, so it can be put down in other places.</summary>
        public void Pick()
        {
            if (Editor.Main == null || Editor.IsFixed) return;
            _clip.Clear();
            foreach (StoredObject o in Editor.Chosen) _clip.Add(o.Copy());
            Pen.ForgetClip();
            _clipFoot = Foot;
            Say(Picked);
        }

        /// <summary>Puts what was remembered where the mouse points. What hangs over the ground hangs as high there, unless it is put on something.</summary>
        public void PutDown()
        {
            if (_clip.Count == 0) { Say(NothingPicked); return; }
            Footing on = FootingOf(_clip);
            float over = _clipFoot.y - on.From(_clipFoot).At(_clipFoot);
            Editor.Put(Text.StepCopy, Copies(_clip, on.Put(Pointed(ArePainted(_clip), Floats(_clip)), over > Footing.Hangs ? over : 0f) - _clipFoot), null);
        }
    }
}
