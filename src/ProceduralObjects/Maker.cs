using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// For those who make assets. In the game's asset editor it shows the corners of the asset, and its maker can say which of them move together
    /// when somebody pulls them with this mod. There is no city there, so nothing else of the mod is.
    /// </summary>
    public sealed class Maker : MonoBehaviour
    {
        /// <summary>The game always shows the asset here, and not turned.</summary>
        private static readonly Vector3 Place = new Vector3(0f, 60f, 0f);
        /// <summary>In units of the interface: how close the mouse has to be to a corner, half the size of the marks, and how wide the lines are.</summary>
        private const float Near = 10f, Alone = 2.6f, Tied = 3.6f, Leading = 6f, Larger = 1.5f, Thread = 1.5f, FrameWide = 1f;
        /// <summary>The mouse can move this much in a click, in pixels.</summary>
        private const float Still = 4f;
        /// <summary>Of more corners than this, only those are shown that are near the mouse, chosen, or pulled together with others.</summary>
        private const int Many = 2000;
        private const float NearMouse = 160f;
        /// <summary>Groups that come after each other have different colors.</summary>
        private static readonly Color32[] Colors =
        {
            new Color32(98, 168, 240, 255), new Color32(124, 204, 118, 255), new Color32(238, 116, 104, 255), new Color32(186, 140, 238, 255), new Color32(84, 208, 206, 255), new Color32(240, 134, 190, 255), new Color32(188, 210, 76, 255)
        };
        private static readonly Color32 Over = new Color32(255, 255, 255, 255);

        /// <summary>It is there while the asset editor is open.</summary>
        public static Maker Current { get; private set; }

        private Settings _settings;
        private Keys _keys;
        private MakerWindow _window;
        private Overlay _overlay;
        private ObjectTool _tool;

        // The asset
        private PrefabInfo _asset;
        private Mesh _mesh;
        private Material _material;
        private Ties _ties;
        private string _trouble;

        // What is chosen, in turn
        private readonly List<int> _chosen = new List<int>();
        private bool[] _isChosen = new bool[0];

        // The mouse
        private bool _down, _held, _frames;
        private Vector2 _from, _mouse;
        private int _pointed = Solid.None;

        // Where the corners are on the screen
        private Ties _spotsOf;
        private int _spotsFrom = -1;
        private Vector2[] _spots;
        private bool[] _ahead, _fronts;
        private float[] _far;

        // Starting and stopping

        public static void Begin()
        {
            Stop();
            try
            {
                Current = new GameObject("CS1_ProceduralObjects_Maker").AddComponent<Maker>();
                Current.Use(Settings.Load(Controller.FilePath, Log.Write));
            }
            catch (Exception e)
            {
                // The asset editor works as usual without it.
                Log.Write("The corners of assets cannot be shown. " + e);
                Stop();
            }
        }

        public static void Stop()
        {
            Maker m = Current;
            if (ReferenceEquals(m, null)) return;
            Current = null;
            m.Close();
            Away.With(m._tool);
            UiKit.Forget();
            if (m != null) Destroy(m.gameObject);
        }

        /// <summary>The player has changed something in the options.</summary>
        internal void Use(Settings settings)
        {
            _settings = settings;
            _keys = new Keys(settings);
        }

        public bool IsOpen { get { return _window != null; } }

        private void Open()
        {
            if (Camera.main == null) return;
            _overlay = Overlay.On(Camera.main, Draw);
            ObjectTool.Take(ref _tool);
            _window = new MakerWindow(this);
            Look();
        }

        internal void Close()
        {
            if (_window == null) return;
            _window.Destroy();
            _window = null;
            _overlay.Close();
            if (_tool != null) _tool.Leave();
            _held = _frames = false;
        }

        private void LateUpdate()
        {
            try
            {
                if (_settings.Has(Function.Ties) && Shortcuts.Pressed(_keys[Command.Open]) && !Shortcuts.Typing) { if (IsOpen) Close(); else Open(); }
                if (IsOpen) Tick();
            }
            catch (Exception e)
            {
                Log.Write("The corners of the asset cannot be shown. " + e);
                enabled = false;
                Close();
            }
        }

        private void Tick()
        {
            // The player has taken another tool, so the window is in the way.
            if (_tool != null && _tool.IsLost || !_settings.Has(Function.Ties)) { Close(); return; }
            if (_window.Outdated)
            {
                _window.Destroy();
                _window = new MakerWindow(this);
                _window.Refresh();
            }
            _overlay.Follow();
            _overlay.Scale = UiKit.ScreenScale;
            PrefabInfo now = Edited;
            if (now != _asset || MeshOf(now) != _mesh || MaterialOf(now) != _material) Look();
            if (_ties != null)
            {
                FindSpots();
                UseMouse();
            }
            _window.Tick();
        }

        // The asset

        private static PrefabInfo Edited { get { ToolController tools = ToolsModifierControl.toolController; return tools == null ? null : tools.m_editPrefabInfo; } }

        private static Mesh MeshOf(PrefabInfo p)
        {
            PropInfo prop = p as PropInfo;
            BuildingInfo house = p as BuildingInfo;
            return prop != null ? prop.m_mesh : house != null ? house.m_mesh : null;
        }

        private static Material MaterialOf(PrefabInfo p)
        {
            PropInfo prop = p as PropInfo;
            BuildingInfo house = p as BuildingInfo;
            return prop != null ? prop.m_material : house != null ? house.m_material : null;
        }

        /// <summary>Reads the asset, because it is another one than before or has got another shape.</summary>
        private void Look()
        {
            _asset = Edited;
            _mesh = MeshOf(_asset);
            _material = MaterialOf(_asset);
            _ties = null;
            _pointed = Solid.None;
            PropInfo prop = _asset as PropInfo;
            if (prop == null && !(_asset is BuildingInfo)) _trouble = Text.TiesOther;
            else if (prop != null && prop.m_isDecal) _trouble = Text.TiesDecal;
            else if (_mesh == null || _material == null || !_mesh.isReadable) _trouble = Text.TiesShapeless;
            else
            {
                _trouble = null;
                _ties = new Ties(_mesh.vertices, _mesh.triangles, _material.name, _material.shader.name);
            }
            _isChosen = new bool[_ties == null ? 0 : _ties.Solid.Corners.Length];
            Choose(new int[0], false);
        }

        // What the window shows

        internal Ties Ties { get { return _ties; } }

        internal string Words
        {
            get
            {
                int n = _chosen.Count;
                if (_trouble != null) return _trouble;
                if (n == 0) return _ties.Leads.Length == 0 ? Text.TiesNone : Text.TiesSome;
                string many = n.ToString("N0", CultureInfo.InvariantCulture);
                return Group != Solid.None ? string.Format(Text.TiesGroup, many) : n == 1 ? Text.TiesOne : string.Format(Text.TiesMany, many);
            }
        }

        /// <summary>The number of the group that is chosen, or <see cref="Solid.None"/> when it is something else than just one whole group.</summary>
        internal int Group
        {
            get
            {
                if (_chosen.Count < 2) return Solid.None;
                int group = _ties.GroupOf(_chosen[0]);
                return group != Solid.None && _ties.With(_chosen[0]).Count == _chosen.Count && _chosen.TrueForAll(delegate(int c) { return _ties.GroupOf(c) == group; }) ? group : Solid.None;
            }
        }

        internal bool CanTie { get { return _chosen.Count > 1 && Group == Solid.None; } }
        internal bool CanPart { get { return _chosen.Exists(delegate(int c) { return _ties.GroupOf(c) != Solid.None; }); } }

        // What the player can do

        internal void Tie() { Done(CanTie && _ties.Tie(_chosen)); }
        internal void Part() { Done(_ties != null && _ties.Part(_chosen)); }
        internal void Undo() { Done(_ties != null && _ties.Undo()); }
        internal void Redo() { Done(_ties != null && _ties.Redo()); }

        /// <summary>It is written in the asset at once, so it is there whenever the asset is saved.</summary>
        private void Done(bool changed)
        {
            if (!changed) return;
            _material.name = _ties.Name;
            Choose(_chosen.ToArray(), false);
        }

        /// <summary>Chooses the group before or after the one that is chosen.</summary>
        internal void Next(int by)
        {
            int n = _ties.Leads.Length, now = Group;
            if (n > 0) Choose(new int[] { _ties.Leads[now != Solid.None ? (now + by + n) % n : by > 0 ? 0 : n - 1] }, false);
        }

        /// <summary>Chooses corners. Those that are pulled together with them come along.</summary>
        /// <param name="more">Whether those that are chosen now stay chosen.</param>
        private void Choose(IList<int> corners, bool more)
        {
            if (!more)
            {
                _chosen.Clear();
                Array.Clear(_isChosen, 0, _isChosen.Length);
            }
            foreach (int c in corners)
            {
                if (_isChosen[c]) continue;
                foreach (int with in _ties.With(c))
                {
                    if (_isChosen[with]) continue;
                    _isChosen[with] = true;
                    _chosen.Add(with);
                }
            }
            _window.Refresh();
        }

        /// <returns>False when the key does nothing here.</returns>
        internal bool Do(Press p)
        {
            if (p.Key == KeyCode.Escape)
            {
                if (_chosen.Count > 0) Choose(new int[0], false); else Close();
                return true;
            }
            if (_ties == null) return false;
            if (p.Key == KeyCode.Return || p.Key == KeyCode.KeypadEnter) { Tie(); return true; }
            Command? found = _keys.Find(p);
            if (found == null) return false;
            switch (found.Value)
            {
                case Command.Undo: Undo(); return true;
                case Command.Redo: Redo(); return true;
                case Command.Group: Tie(); return true;
                case Command.TakeApart: case Command.Delete: Part(); return true;
                case Command.All: Choose(Array.ConvertAll<Vector3, int>(_ties.Solid.Corners, Counted()), false); return true;
            }
            return false;
        }

        /// <summary>Gives 0, 1, 2 and so on.</summary>
        private static Converter<Vector3, int> Counted()
        {
            int n = 0;
            return delegate { return n++; };
        }

        // The mouse

        private void UseMouse()
        {
            bool down = Input.GetMouseButton(0), over = Studio.IsOverCity, more = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            _mouse = _overlay.Mouse(Input.mousePosition);
            if (down && !_down && over)
            {
                _held = true;
                _from = _mouse;
            }
            _down = down;
            if (_held && (_mouse - _from).sqrMagnitude > Still * Still) _frames = true;
            _pointed = over && !_frames ? Nearest() : Solid.None;
            if (down || !_held) return;
            if (_frames) Choose(Framed(), more); else Click(more);
            _held = _frames = false;
        }

        private void Click(bool more)
        {
            if (_pointed == Solid.None) { if (!more) Choose(new int[0], false); return; }
            if (more && _isChosen[_pointed])
            {
                // Only this one. The others of its group can stay together without it.
                _isChosen[_pointed] = false;
                _chosen.Remove(_pointed);
                _window.Refresh();
            }
            else if (!more && Group != Solid.None && _isChosen[_pointed]) Done(_ties.LetLead(_pointed));
            else Choose(new int[] { _pointed }, more);
        }

        /// <summary>The corners inside the frame that the player has drawn, also those on the other side of the asset.</summary>
        private List<int> Framed()
        {
            Vector2 low = Vector2.Min(_from, _mouse), high = Vector2.Max(_from, _mouse);
            List<int> all = new List<int>();
            for (int i = 0; i < _spots.Length; i++) if (_ahead[i] && _spots[i].x >= low.x && _spots[i].y >= low.y && _spots[i].x <= high.x && _spots[i].y <= high.y) all.Add(i);
            return all;
        }

        /// <summary>The corner at the mouse. One on a side that is turned away counts as farther from it.</summary>
        private int Nearest()
        {
            float near = Near * _overlay.Scale, best = float.MaxValue;
            int found = Solid.None;
            for (int i = 0; i < _spots.Length; i++)
            {
                float off = _ahead[i] ? Vector2.Distance(_spots[i], _mouse) : near;
                if (off >= near) continue;
                if (!_fronts[i]) off += near;
                // Of those in the same place on the screen it is the closest one to the player.
                if (off > best + 0.5f || off > best - 0.5f && _far[i] >= _far[found]) continue;
                best = off;
                found = i;
            }
            return found;
        }

        /// <summary>That is only done again when the asset is seen from somewhere else.</summary>
        private void FindSpots()
        {
            if (_spotsOf == _ties && _spotsFrom == _overlay.Version) return;
            Vector3[] corners = _ties.Solid.Corners;
            if (_spotsOf != _ties)
            {
                _spots = new Vector2[corners.Length];
                _far = new float[corners.Length];
                _ahead = new bool[corners.Length];
                _fronts = new bool[corners.Length];
            }
            _spotsOf = _ties;
            _spotsFrom = _overlay.Version;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 at = corners[i] + Place;
                _far[i] = _overlay.Depth(at);
                _ahead[i] = _far[i] > 0.1f;
                if (_ahead[i]) _spots[i] = _overlay.At(at);
                _fronts[i] = _ties.Solid.IsCornerFront(i, _overlay.Eye - Place);
            }
        }

        // Drawing

        private static readonly Vector2[] Four = new Vector2[4];

        private Color32 ColorOf(int corner) { return _isChosen[corner] ? UiKit.Accent : _ties.GroupOf(corner) == Solid.None ? UiKit.Light : Colors[_ties.GroupOf(corner) % Colors.Length]; }

        private void Draw(Overlay o)
        {
            if (_ties == null || _spotsOf != _ties) return;
            for (int i = 0; i < _spots.Length; i++)
            {
                int lead = _ties.LeadOf(i);
                Vector2 from, to;
                if (lead != i && o.Sees(_ties.Solid.Corners[lead] + Place, _ties.Solid.Corners[i] + Place, out from, out to)) o.Line(from, to, Thread, ColorOf(i), true);
            }
            // Those on the far side come first, so the others lie over them.
            for (int turn = 0; turn < 2; turn++) for (int i = 0; i < _spots.Length; i++) if (_ahead[i] && _fronts[i] == (turn == 1) && i != _pointed && IsShown(i)) DrawCorner(o, i, ColorOf(i), 0f);
            if (_pointed != Solid.None) DrawCorner(o, _pointed, Over, Larger);
            if (_frames) DrawFrame(o);
        }

        private bool IsShown(int corner) { return _spots.Length <= Many || _isChosen[corner] || _ties.GroupOf(corner) != Solid.None || Vector2.Distance(_spots[corner], _mouse) < NearMouse * _overlay.Scale; }

        private void DrawCorner(Overlay o, int corner, Color32 color, float more)
        {
            bool alone = _ties.GroupOf(corner) == Solid.None;
            float half = !alone && _ties.LeadOf(corner) == corner ? Leading : alone && !_isChosen[corner] ? Alone : Tied;
            if (!_fronts[corner]) color.a = 130;
            o.Mark(_spots[corner], (half + more) * o.Scale, Overlay.Ink(color), Overlay.RimInk(color));
        }

        private void DrawFrame(Overlay o)
        {
            Four[0] = _from;
            Four[1] = new Vector2(_mouse.x, _from.y);
            Four[2] = _mouse;
            Four[3] = new Vector2(_from.x, _mouse.y);
            for (int i = 0; i < 4; i++) o.Line(Four[i], Four[(i + 1) % 4], FrameWide, UiKit.Accent, true);
        }
    }
}
