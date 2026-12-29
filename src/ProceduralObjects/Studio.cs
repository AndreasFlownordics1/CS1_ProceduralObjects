using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>What the player can make without an asset.</summary>
    public enum Kind { Wall, Floor, Box, Sign }

    /// <summary>
    /// Where the player makes things: the panel, what is chosen, and the handles in the city. All of it is only there while the panel is open,
    /// except what is needed to open it and to take changes back.
    /// </summary>
    public sealed partial class Studio
    {
        /// <summary>In seconds.</summary>
        private const float MessageTime = 6f;
        private const int PortraitSide = 100;

        private readonly Controller _controller;
        private readonly CityRecord _record;
        private readonly Handles _handles = new Handles();
        private Panel _panel;
        private Overlay _overlay;
        private Hand _hand;
        private SmallPictures _small;
        private int _seen = -1;
        private Page _page;
        private string _message;
        private float _messageUntil;
        private StoredObject _portraitOf, _portraitLike;
        private Pixels _portrait;

        public Editor Editor { get; private set; }

        /// <param name="record">The open city, where everything has been read.</param>
        public Studio(Controller controller, CityRecord record)
        {
            _controller = controller;
            _record = record;
        }

        public Settings Settings { get { return _controller.Settings; } }
        public Drawing Drawing { get { return _controller.Drawing; } }
        public Missing Missing { get { return _controller.Missing; } }
        public CityRecord Record { get { return _record; } }
        public Panel Panel { get { return _panel; } }
        public bool IsOpen { get { return _panel != null && _panel.IsOpen; } }
        /// <summary>What a drag in the city has done so far, in a few words, or null.</summary>
        public string Dragged { get { return _hand == null ? null : _hand.Info; } }
        /// <summary>Where on the screen a place in the city is seen. False when it is not.</summary>
        public bool Sees(Vector3 place, out Vector2 pixel) { return _overlay.Sees(place, out pixel); }
        /// <summary>The pictures that are shown now, and how much memory they take.</summary>
        public int PictureCount { get { return _controller.PictureCount; } }
        public long PictureBytes { get { return _controller.PictureBytes; } }
        /// <summary>Small copies of all pictures on this computer.</summary>
        public SmallPictures Small { get { return _small ?? (_small = new SmallPictures(System.IO.Path.Combine(City.Folder, "Small"))); } }

        public void SaveSoon() { _controller.SaveSoon(); }
        public void TellMissing() { _controller.TellMissing(); }

        // Opening and closing

        public void Toggle() { if (IsOpen) Shut(); else Open(); }

        public void Open()
        {
            if (IsOpen) return;
            // When something is wrong, the player has been told about it.
            if (Need() == null) return;
            Library.Look();
            if (Settings.Has(Function.Keep)) Shelf.Look();
            if (_panel == null) _panel = new Panel(this);
            if (_overlay == null)
            {
                _overlay = Overlay.On(_city = Camera.main, _handles.Paint);
                _hand = new Hand(this, _handles, _overlay);
            }
            ObjectTool.Take(ref _tool);
            _overlay.IsOn = true;
            _panel.Open(true);
            _seen = -1;
        }

        /// <summary>What changes the objects, also without the panel. Null when they cannot be shown.</summary>
        internal Editor Need()
        {
            if (_controller.Need() == null) return null;
            return Editor ?? (Editor = new Editor(_record, Drawing));
        }

        private void Shut()
        {
            if (_tool != null) _tool.Leave();
            _panel.StopWriting();
            Pen.Drop();
            CancelOutline();
            _hand.Stop();
            _handles.Ruler = null;
            Shaper.Take(Grasp.Whole);
            Editor.Choose();
            Drawing.Written = null;
            _panel.Open(false);
            _overlay.IsOn = false;
            FinishOut();
            Drawing.Rest();
            if (_finder != null) _finder.Rest();
            _message = null;
        }

        /// <summary>The objects are shown anew, for example after the player has asked to look for pictures again.</summary>
        public void Renew()
        {
            if (Editor != null && Drawing != null) Editor.Use(Drawing);
            _portrait = null;
            _portraitOf = null;
        }

        /// <summary>The city is closed.</summary>
        public void Close()
        {
            if (Editor != null) Editor.End();
            FinishOut();
            if (_tool != null) _tool.Leave();
            Away.With(_tool);
            _tool = null;
            if (_panel != null) _panel.Destroy();
            if (_overlay != null) _overlay.Close();
            if (_small != null) _small.Close();
            if (_shelf != null) _shelf.Close();
            _panel = null;
            _overlay = null;
            _small = null;
            _shelf = null;
        }

        // Every frame

        public void Tick()
        {
            if (!IsOpen) return;
            if (_tool != null && _tool.IsLost) { Shut(); return; }
            if (Standing.Full) { Standing.Full = false; Say(Text.NoRoom); }
            if (_panel.Outdated || _remake)
            {
                // The player has chosen another resolution, or something in the settings that the panel is built from.
                Page page = _panel.Page;
                _remake = false;
                _panel.Destroy();
                _panel = new Panel(this);
                _panel.Show(page);
                _panel.Open(true);
            }
            _overlay.Follow();
            _overlay.Scale = UiKit.ScreenScale;
            _handles.Size = Settings.ArrowSize;
            _handles.Strength = Settings.ArrowStrength;
            Shaper.Look();
            if (IsStale) Measure();
            // Something has been chosen in another way, for example by putting down a copy.
            if (Ruler != null && Editor.Main != null) StopMeasuring();
            ShowWriting();
            _hand.Tick(_city, IsOverCity && !_panel.IsDrawing);
            TickOutline();
            ShowWriting();
            Shaper.Look();
            if (IsStale) Measure();
            if (Settings.Has(Function.Keep)) Shelf.Tick();
            TickOut();
            _panel.Tick();
            MeasureText();
            UiKit.Shared.Cells.Tick();
        }

        private Camera _city;
        private bool _remake;

        /// <summary>The panel is made anew, because it does not fit the settings any more.</summary>
        internal void Remake() { _remake = true; }

        /// <summary>Whether the mouse is over the city, and not over a window or outside the screen.</summary>
        internal static bool IsOverCity
        {
            get
            {
                Vector3 m = Input.mousePosition;
                Vector2 screen = UiKit.ScreenSize;
                return Cursor.visible && m.x >= 0f && m.y >= 0f && m.x < screen.x && m.y < screen.y && !UIView.IsInsideUI();
            }
        }

        // What is chosen, and where it is

        /// <summary>The boxes and handles are not where they should be any more.</summary>
        private bool IsStale { get { return _seen != Editor.Version || _shapeSeen != Shaper.Version || _page != _panel.Page || (_handles.Ends != null) != _panel.IsFading || _handles.EndNow != _panel.EndNow || _showsWay != _panel.ShowsMovement; } }

        /// <summary>The directions that arrows, sliders and rings follow now.</summary>
        public Quaternion Axes
        {
            get
            {
                StoredObject main = Editor.Main;
                if (main == null) return Quaternion.identity;
                if (Shaper.IsOn) return Settings.AlongMap && Shaper.Tool != Page.Size ? Quaternion.identity : Shaper.Facing;
                Quaternion q = Editor.Facing(main);
                // A side is always pulled along the object itself, and leaning needs the way it faces.
                if (_panel.Page == Page.Size) return q;
                if (_panel.Page == Page.Turn) return Heading(q);
                return Settings.AlongMap ? Quaternion.identity : q;
            }
        }

        /// <summary>The way something faces on the map, without its lean.</summary>
        public static Quaternion Heading(Quaternion q) { return Quaternion.Euler(0f, q.eulerAngles.y, 0f); }

        /// <summary>The place that turns and changes of size go around. The arrows stand somewhere else while corners are chosen.</summary>
        public Vector3 Middle { get { return _middle; } }
        private Vector3 _middle;

        /// <summary>Where what is chosen stands. For many that is below the middle of them, at the height of the lowest.</summary>
        public Vector3 Foot
        {
            get
            {
                if (Editor.Chosen.Count == 1) return FootOf(Editor.Main);
                Vector3 foot = Middle;
                foreach (StoredObject o in Editor.Chosen) foot.y = Math.Min(foot.y, FootOf(o).y);
                return foot;
            }
        }

        /// <summary>Where an object stands: on its lowest point, or where its asset was made to meet the ground.</summary>
        public Vector3 FootOf(StoredObject o)
        {
            Asset asset = AssetOf(o);
            return asset == null ? Editor.At(o) : Editor.At(o) + Sizing.Foot(o, asset);
        }

        /// <summary>Whether it lies on the water where there is some, as the boats of the game do.</summary>
        public bool Floats(StoredObject o)
        {
            Asset asset = Drawing.Find(o);
            return asset != null && asset.Floats;
        }

        /// <summary>Whether something among them does. Then all of them belong on the water.</summary>
        public bool Floats(IList<StoredObject> all)
        {
            for (int i = 0; i < all.Count; i++) if (Floats(all[i])) return true;
            return false;
        }

        /// <summary>What an object stands on.</summary>
        public Footing FootingOf(StoredObject o)
        {
            Asset asset = Drawing.Find(o);
            if (asset == null || asset.Floats) return new Footing(asset != null);
            if (!o.Follows || !asset.Slopes || asset.Follows) return new Footing();
            Bounds box = Sizing.Box(o, asset);
            Quaternion turn = Editor.Facing(o);
            return new Footing(turn * box.center - Sizing.Foot(o, asset), turn * new Vector3(box.extents.x, 0f, 0f), turn * new Vector3(0f, 0f, box.extents.z));
        }

        /// <summary>What all of these stand on together, below the middle of them. See <see cref="Foot"/>.</summary>
        public Footing FootingOf(IList<StoredObject> all) { return all.Count == 1 ? FootingOf(all[0]) : new Footing(Floats(all)); }

        /// <param name="lead">It is about the foot of this one, and the others go along.</param>
        public Footing FootingOf(IList<StoredObject> all, StoredObject lead) { return Floats(all) ? new Footing(true) : FootingOf(lead); }

        /// <summary>Finds the boxes of what is chosen.</summary>
        public void Measure()
        {
            _seen = Editor.Version;
            _page = _panel.Page;
            _showsWay = _panel.ShowsMovement;
            _shapeSeen = Shaper.Version;
            MeasureBoxes();
            _middle = _handles.Pivot;
            if (Shaper.IsOn) MeasureShape();
            MeasureWay();
        }

        /// <summary>How often the boxes have been worked out.</summary>
        private int _measured;

        private void MeasureBoxes()
        {
            Handles h = _handles;
            _measured++;
            // A building of the game stays where it is, so there is nothing to pull.
            h.Page = Editor.IsFixed ? Page.More : _page;
            h.Boxes.Clear();
            h.CanSize = false;
            h.Ends = null;
            h.EndNow = _panel.EndNow;
            if (_panel.IsFading)
            {
                Fade f = FadeNow;
                h.Ends = new Vector3[] { BoxOf(f.First).Middle, BoxOf(f.Last).Middle };
                h.EndColors = new Color32[] { Panel.To(ColorOf(f.First)), Panel.To(ColorOf(f.Last)) };
            }
            foreach (StoredObject o in Editor.Chosen) if (Drawing.AssetOf(o) != null) h.Boxes.Add(BoxOf(o));
            if (h.Boxes.Count == 0) return;
            h.Axes = Axes;
            if (h.Boxes.Count == 1)
            {
                h.All = h.Boxes[0];
                StoredObject one = Editor.Chosen[0];
                foreach (StoredObject o in Editor.Chosen) if (Drawing.AssetOf(o) != null) one = o;
                Asset asset = Drawing.AssetOf(one);
                h.CanSize = one == Editor.Main && Sizing.Can(one, asset);
                h.Pivot = Editor.At(one) + Sizing.Pivot(one, asset);
                return;
            }
            h.All = Together(h.Boxes);
            h.Pivot = h.All.Middle;
        }

        /// <summary>The box around several others, along the map.</summary>
        private static Handles.Box Together(List<Handles.Box> boxes)
        {
            Vector3 low = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), high = -low;
            foreach (Handles.Box b in boxes)
                for (int i = 0; i < 8; i++)
                {
                    Vector3 p = b.Corner(i);
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
            return new Handles.Box { Middle = (low + high) / 2f, Half = (high - low) / 2f, Turn = Quaternion.identity };
        }

        /// <summary>
        /// Whether something lies flat like a floor, so that the player sees it as the ground: a painting, a surface or a wide slab. A frame can
        /// begin on it, because it is only dragged when it has been chosen first.
        /// </summary>
        public static bool IsFlat(Handles.Box b)
        {
            Vector3 low = b.Corner(0), high = low;
            for (int i = 1; i < 8; i++) { low = Vector3.Min(low, b.Corner(i)); high = Vector3.Max(high, b.Corner(i)); }
            Vector3 size = high - low;
            float across = Mathf.Min(size.x, size.z);
            return across >= WideSlab && size.y <= across * FlatPart;
        }

        /// <summary>In meters, and as a part of how wide it is.</summary>
        private const float WideSlab = 3f, FlatPart = 0.1f;

        /// <summary>The box around an object where it stands.</summary>
        public Handles.Box BoxOf(StoredObject o) { return Around(Drawing.BoxOf(o), AssetOf(o), Editor.At(o), Editor.Facing(o), Drawing.SlopeOf(o)); }

        /// <summary>The same where it is seen now, because it may be moving by itself.</summary>
        public Handles.Box SeenBoxOf(StoredObject o)
        {
            Vector3 at;
            Quaternion turn;
            Drawing.Find(o, out at, out turn);
            return Around(Drawing.BoxOf(o), AssetOf(o), at, turn, Drawing.SlopeOf(o));
        }

        private static Handles.Box Around(Bounds b, Asset asset, Vector3 at, Quaternion turn, Slope hill)
        {
            // The box of a painting on the ground is many meters high, and nothing of that can be seen.
            if (asset != null && asset.Decal) b = new Bounds(new Vector3(b.center.x, 0f, b.center.z), new Vector3(b.size.x, 0f, b.size.z));
            Handles.Box box = new Handles.Box { Middle = at + turn * b.center, Half = b.extents, Turn = turn };
            hill.Corners(b, out box.Low, out box.High);
            return box;
        }

        /// <summary>A small picture of an object as it looks now, or null when there is none.</summary>
        public Pixels PictureOf(StoredObject o)
        {
            if (_portraitOf == o && (Editor.IsBusy || Alike(_portraitLike, o))) return _portrait;
            _portraitOf = o;
            _portraitLike = o.Copy();
            _portrait = Drawing.Portrait(o, PortraitSide);
            return _portrait;
        }

        /// <summary>Whether two objects look the same, wherever they stand.</summary>
        private static bool Alike(StoredObject a, StoredObject b)
        {
            StoredObject c = a.Copy();
            c.Position = b.Position;
            return c.Same(b);
        }

        // What the player asks for

        /// <summary>Something to tell the player for a moment, or null. It is over with the next thing they do.</summary>
        public string Message { get { return _message != null && Time.realtimeSinceStartup < _messageUntil ? _message : null; } }

        public void Say(string message)
        {
            _message = message;
            _messageUntil = Time.realtimeSinceStartup + MessageTime;
        }

        public void Undo() { if (Outline != null) BackOutline(); else Editor.Undo(); }
        public void Redo() { if (Outline == null) Editor.Redo(); }
        public void Delete() { Editor.Delete(Text.StepDelete, LeaveGroups); }
        /// <summary>What is chosen leaves its groups, and the others get somebody else to lead them.</summary>
        internal void LeaveGroups() { Leave(Text.StepDelete, null); }

        /// <summary>What the player drags stays where it is now.</summary>
        internal void StopHand()
        {
            if (_hand != null) _hand.Stop();
            Pen.Drop();
        }

        public void PageChanged() { _seen = -1; }

        /// <summary>Escape puts back what is being dragged. Otherwise it lets go of the text or the corners, then of what is chosen, and then closes the panel.</summary>
        public void Escape()
        {
            if (_hand.Cancel() || Pen.Cancel()) return;
            if (Outline != null) CancelOutline();
            else if (Ruler != null) StopMeasuring();
            else if (Writes && Pen.Now >= 0) Pen.Choose(Sheet.Nothing);
            else if (LeaveShape()) return;
            else if (Editor.Main != null) Editor.Choose();
            else Shut();
        }

        public void LookForPictures()
        {
            _controller.Again();
            if (_small != null) _small.Close();
            _small = null;
            if (_shelf != null) _shelf.Forget();
        }
    }
}
