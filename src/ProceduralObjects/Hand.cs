using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>What the mouse is at in the city. It decides what the keys do together with it.</summary>
    public enum MouseAt
    {
        Nothing,
        /// <summary>Something that is chosen.</summary>
        Chosen,
        /// <summary>An arrow or a ring, or one that is held.</summary>
        Handle,
        Side,
        /// <summary>One of the two places a color goes between.</summary>
        End,
        /// <summary>A building of the game.</summary>
        House,
        /// <summary>Something is dragged along.</summary>
        Moved,
        /// <summary>A place on the way of something that moves by itself.</summary>
        Stop,
        /// <summary>A text or a colored field on something.</summary>
        Field,
        /// <summary>A corner or an edge that can be pulled.</summary>
        Corner,
        /// <summary>A whole side that can be pulled.</summary>
        Wall
    }

    /// <summary>
    /// The player's mouse in the city while the panel is open. It points at objects, chooses them, and drags them or their handles. Everything it
    /// changes goes through the <see cref="Editor"/>, and a whole drag is one step to take back.
    /// </summary>
    public sealed partial class Hand
    {
        private enum Work
        {
            None,
            /// <summary>A button is down, and the mouse has not moved enough to be a drag.</summary>
            Press,
            Move, Turn, Arrow, Ring, Side,
            /// <summary>One end of a color that turns into another.</summary>
            End,
            /// <summary>A text or a colored field on something.</summary>
            Field,
            /// <summary>A corner, an edge or a side, or all that is chosen of them.</summary>
            Hold,
            /// <summary>A frame around what is to be chosen.</summary>
            Frame,
            /// <summary>It cannot be dragged. Nothing happens until the button is let go.</summary>
            Failed
        }

        /// <summary>In units of the interface. A click is seldom quite still.</summary>
        private const float Still = 4f;
        /// <summary>In seconds.</summary>
        private const float TwoClicks = 0.35f;
        private const float TurnPerUnit = 0.4f, TurnStep = 15f;
        /// <summary>How much of what the mouse does counts while a handle is pulled slowly.</summary>
        private const float Slowly = 0.1f;

        private readonly Studio _studio;
        private readonly Handles _handles;
        private readonly Overlay _overlay;

        private Work _work;
        private bool _left, _right, _byRight, _byDot;
        /// <summary>A place on the way of something that moves by itself is held, and not the thing.</summary>
        private bool _byStop;
        private Vector2 _mouse, _from;
        private Ray _ray;
        // What was found under the mouse, and from where.
        private StoredObject _under;
        /// <summary>A prop or building of the game that is not chosen. Then there is no object of ours there.</summary>
        private Standing _standing;
        private Vector3 _grip, _eye, _look;
        private Vector2 _foundAt;
        private int _foundIn = -1;
        private bool _found;
        // Two clicks in the same place.
        private float _clickedAt = -10f;
        private StoredObject _clicked;
        // A drag. Everything is counted from where it began.
        /// <summary>What the mouse does while something is dragged by itself. It can change on the way.</summary>
        private enum Way { Along, Up, Around }
        private Way _dragging;
        private Vector3 _done, _moved, _foot, _middle, _way, _low;
        /// <summary>The props of the game among what is dragged.</summary>
        private List<Standing> _dragged;
        private Quaternion _axes;
        /// <summary>From the mouse to the foot of what is dragged, in pixels of the screen.</summary>
        private Vector3 _toFoot;
        private float _turned, _doneTurn, _ring;
        /// <summary>What it stands on that is dragged, and whether it did when the drag began.</summary>
        private Footing _on;
        private bool _stands;
        /// <summary>What is dragged belongs on the water, where there is some.</summary>
        private bool _floats;
        private int _side;
        private Bounds _box;
        private Camera _city;

        public Hand(Studio studio, Handles handles, Overlay overlay)
        {
            _studio = studio;
            _handles = handles;
            _overlay = overlay;
            _heldOver = HeldOver;
        }

        private Editor E { get { return _studio.Editor; } }

        /// <summary>What a drag has done so far, in words beside the mouse. Null when nothing is dragged.</summary>
        public string Info { get; private set; }
        /// <summary>What the player points at, or null.</summary>
        public StoredObject Under { get { return _under; } }
        /// <summary>Whether something is being dragged.</summary>
        public bool IsBusy { get { return _work != Work.None; } }

        private static bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
        private static bool Alt { get { return Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt); } }
        private static bool Ctrl { get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } }

        /// <param name="over">True when the mouse is over the city, and not over a window.</param>
        public void Tick(Camera city, bool over)
        {
            _city = city;
            _mouse = _handles.Mouse = _overlay.Mouse(Input.mousePosition);
            _ray = city.ScreenPointToRay(Input.mousePosition);
            bool left = Input.GetMouseButton(0), right = Input.GetMouseButton(1);
            if (_studio.Outline != null) Draw(_studio.Outline, over, over && left && !_left, over && right && !_right);
            else if (_studio.Ruler != null) Measure(_studio.Ruler, over, over && left && !_left, over && right && !_right);
            else if (_work == Work.None)
            {
                Find(over);
                if (over && left && !_left) Press(false);
                else if (over && right && !_right) Press(true);
            }
            else if (_byRight ? !right : !left) Release();
            else Drag();
            _left = left;
            _right = right;
        }

        /// <summary>Stops what is going on. What has been dragged stays where it is.</summary>
        public void Stop()
        {
            if (_work == Work.Field) Pen.Drop();
            if (_work != Work.None) { _work = Work.None; E.End(); }
            _field = Sheet.Nothing;
            _hold = _handles.PointedHold = Hold.Nothing;
            _handles.Stuck = null;
            _handles.Held = _handles.Hovered = Handles.None;
            Point(null, null);
            _handles.Frame = null;
            _studio.Panel.Hovered = null;
            _studio.Panel.MouseAt = MouseAt.Nothing;
            _under = null;
            _standing = null;
            _found = false;
            Info = null;
        }

        /// <summary>Puts what is dragged back to where it was, also when the button is still held.</summary>
        /// <returns>False when nothing is dragged.</returns>
        public bool Cancel()
        {
            if (_work == Work.None || _work == Work.Press || _work == Work.Failed) return false;
            if (_work == Work.Field) Pen.Cancel(); else E.Cancel();
            _work = Work.Failed;
            _handles.Held = Handles.None;
            _handles.Stuck = null;
            _handles.Frame = null;
            Info = null;
            return true;
        }

        // Measuring

        private Vector3? _place;
        private bool _corner, _exact;

        /// <summary>A click measures. Nothing in the city can be chosen meanwhile.</summary>
        private void Measure(Ruler ruler, bool over, bool click, bool back)
        {
            bool exact = Alt;
            if (!over) _place = null;
            else if (!_found || _foundAt != _mouse || _eye != _ray.origin || _look != _ray.direction || _foundIn != E.Version || _exact != exact)
            {
                _foundAt = _mouse;
                _eye = _ray.origin;
                _look = _ray.direction;
                _foundIn = E.Version;
                _exact = exact;
                _corner = !exact;
                _place = _studio.PlaceOf(_ray, ref _corner);
            }
            _found = over;
            ruler.Point(_place, _place != null && _corner, Ctrl);
            if (click) ruler.Click(Ctrl);
            Tell(ruler.IsDrawing ? ruler.Length : -1f);
            if (back && !ruler.Back()) _studio.StopMeasuring();
        }

        private float _told;

        /// <summary>Writes a length beside the mouse, or nothing when it is below zero. The words are only made when it is another one.</summary>
        private void Tell(float meters)
        {
            if (meters < 0f) { Info = null; return; }
            if (Info != null && meters == _told) return;
            _told = meters;
            Info = Units.Length(meters);
        }

        // Drawing an outline

        private bool _steps, _closes;

        /// <summary>A click sets a corner, and the right button takes the last one back.</summary>
        private void Draw(Outline outline, bool over, bool click, bool back)
        {
            bool exact = Alt, steps = Shift;
            if (!over) { _place = null; _corner = _closes = false; }
            else if (!_found || _foundAt != _mouse || _eye != _ray.origin || _look != _ray.direction || _foundIn != E.Version || _foundCorners != outline.Clicked.Count || _exact != exact || _steps != steps)
            {
                _foundAt = _mouse;
                _eye = _ray.origin;
                _look = _ray.direction;
                _foundIn = E.Version;
                _foundCorners = outline.Clicked.Count;
                _exact = exact;
                _steps = steps;
                Vector2 first;
                _closes = outline.IsWhole && _overlay.Sees(outline.Clicked[0], out first) && Vector2.Distance(first, _mouse) < AtFirst * _overlay.Scale;
                _place = _studio.OutlinePlace(_ray, exact, steps, out _corner);
            }
            _found = over;
            outline.Point(_place, _corner, _closes);
            Tell(_place != null && !_closes && !outline.IsLast && outline.Clicked.Count > 0 ? Vector3.Distance(_place.Value, outline.Clicked[outline.Clicked.Count - 1]) : -1f);
            if (click) { if (outline.Click()) _studio.FinishOutline(); }
            else if (back) _studio.BackOutline();
        }

        private int _foundCorners;
        /// <summary>How close to the first corner a click finishes the outline, in units of the interface.</summary>
        private const float AtFirst = 10f;

        // Pointing

        private void Find(bool over)
        {
            FollowPointed();
            // Nothing is different as long as the mouse, the camera and the objects are where they were.
            if (_found && over && _foundAt == _mouse && _eye == _ray.origin && _look == _ray.direction && _foundIn == E.Version && _foundPen == Pen.Version && _foundShape == Shaper.Version && _foundOn == _studio.Panel.Page && !HaveMoved && (!Shaper.IsOn || _foundCtrl == Ctrl)) return;
            _found = over;
            _foundPen = Pen.Version;
            _foundShape = Shaper.Version;
            _foundOn = _studio.Panel.Page;
            _lookAgain = Time.realtimeSinceStartup + LookAgain;
            _foundAt = _mouse;
            _eye = _ray.origin;
            _look = _ray.direction;
            _foundIn = E.Version;
            _under = null;
            _standing = null;
            _field = Sheet.Nothing;
            _handles.Hovered = over ? _handles.Under(_overlay, _mouse) : Handles.None;
            if (_handles.Stops != null && _handles.Hovered != Handles.None)
            {
                Point(null, null);
                _studio.Panel.MouseAt = _handles.Hovered < Handles.Dot ? MouseAt.Side : MouseAt.Stop;
                _studio.Panel.Hovered = _handles.Hovered >= Handles.Stop ? Text.OtherStop : _handles.Stops.Length == 1 ? Text.PullLine : Text.PullStop;
                return;
            }
            bool dot = _handles.Hovered == Handles.Dot;
            if (over && (_handles.Hovered == Handles.None || dot || Shaper.IsOn))
            {
                Vector3 ground;
                float far = Ground.Hit(_ray, out ground) ? Vector3.Distance(_ray.origin, ground) + 0.3f : 5000f;
                _under = _studio.Drawing.Under(_ray, ref far, _studio.Wanted);
                _standing = _studio.StandingUnder(_ray, ref far, _under);
                if (_standing != null)
                {
                    // One that is chosen can be dragged like any other object, unless it is a building.
                    _under = E.GuestFor(_standing);
                    if (_under != null) _standing = null;
                }
                _grip = _ray.GetPoint(far);
            }
            if (Shaper.IsOn) { FindHold(over); return; }
            FindField();
            if (dot)
            {
                // A drag moves what is chosen, whatever is behind the dot. A click still means what is there.
                _grip = Grip(_ray, _handles.Pivot.y) ?? _handles.Pivot;
                Point(null, null);
                _studio.Panel.MouseAt = MouseAt.Chosen;
                _studio.Panel.Hovered = Text.DragIt;
                return;
            }
            Point(_under, _standing);
            Standing house = _standing != null && _standing.Stays ? _standing : _under != null && E.IsFixed && E.IsChosen(_under) ? _studio.House : null;
            _studio.Panel.MouseAt = _handles.Hovered != Handles.None ? _handles.Page == Page.Size ? MouseAt.Side : _handles.Page == Page.Color ? MouseAt.End : MouseAt.Handle : house != null ? MouseAt.House : _under != null && E.IsChosen(_under) ? MouseAt.Chosen : MouseAt.Nothing;
            _studio.Panel.Hovered = _under != null || _standing != null ? _pointedWords : _handles.Hovered == Handles.None ? null : Words(_handles.Page);
            if (_field < 0) return;
            _studio.Panel.Hovered = FieldWords;
            // What covers the whole picture stays where it is, and a drag moves the thing.
            if (!Pen.IsBehind(_under, _field)) _studio.Panel.MouseAt = MouseAt.Field;
        }

        /// <summary>In seconds. Something that moves by itself can come below the mouse, or go away from there.</summary>
        private const float LookAgain = 0.15f;
        private float _lookAgain;
        private bool HaveMoved { get { return _studio.Drawing.HasMoving && (Time.realtimeSinceStartup >= _lookAgain || _under != null && _studio.Drawing.Moves(_under)); } }

        /// <summary>The boxes around what the mouse points at go along with it.</summary>
        private void FollowPointed()
        {
            if (_pointedAll == null) return;
            _handles.Pointed.Clear();
            foreach (StoredObject o in _pointedAll) _handles.Pointed.Add(_studio.SeenBoxOf(o));
        }

        /// <summary>All that a click would choose, when some of it moves by itself. Otherwise null.</summary>
        private List<StoredObject> _pointedAll;
        private StoredObject _pointed;
        private Standing _pointedAt;
        private string _pointedWords;
        private int _pointedIn = -1;
        /// <summary>It lies flat and is not chosen, so a drag that begins on it draws a frame.</summary>
        private bool _lies;

        /// <summary>Shows what a click would choose. It is one of our objects, something of the game, or nothing.</summary>
        private void Point(StoredObject o, Standing s)
        {
            if (_pointed == o && (s == null ? _pointedAt == null : s.Equals(_pointedAt)) && _pointedIn == E.Version) return;
            _pointed = o;
            _pointedAt = s;
            _pointedIn = E.Version;
            _pointedAll = null;
            _handles.Pointed.Clear();
            if (s != null)
            {
                Handles.Box? box = _studio.BoxOf(s);
                _lies = box != null && !s.Stays && Studio.IsFlat(box.Value);
                _pointedWords = string.Format(box == null ? Text.CannotUse : s.Stays ? Text.ClickBuilding : _lies ? Text.ClickFlat : Text.ClickIt, _studio.NameOf(s));
                if (box != null) _handles.Pointed.Add(box.Value);
                return;
            }
            _lies = o != null && !E.IsChosen(o) && Studio.IsFlat(_studio.BoxOf(o));
            if (o == null) return;
            _pointedWords = E.IsFixed && E.IsChosen(o) ? null : E.IsChosen(o) ? Text.DragIt : string.Format(o.InGroup && !_studio.Settings.OneByOne ? Text.ClickGroup : _lies ? Text.ClickFlat : Text.ClickIt, _studio.NameOf(o));
            if (E.IsChosen(o)) return;
            List<StoredObject> all = _studio.Whole(new StoredObject[] { o }).FindAll(delegate(StoredObject one) { return _studio.Drawing.AssetOf(one) != null; });
            foreach (StoredObject one in all) _handles.Pointed.Add(_studio.SeenBoxOf(one));
            if (all.Exists(_studio.Drawing.Moves)) _pointedAll = all;
        }

        private static string Words(Page page)
        {
            if (page == Page.Move) return Text.PullArrow;
            return page == Page.Turn ? Text.PullRing : page == Page.Color ? Text.PullEnd : Text.PullSide;
        }

        // Buttons

        private void Press(bool right)
        {
            if (Shaper.IsOn) SettleShape();
            _byRight = right;
            _from = _mouse;
            _pressed = _ray;
            _isPulled = false;
            _work = Work.Press;
            // What was said about the last thing does not count for the next one.
            _studio.Say(null);
            _byStop = !right && _handles.Stops != null && _handles.Hovered != Handles.None;
            if (_byStop && _handles.Hovered >= Handles.Dot)
            {
                if (_handles.Hovered >= Handles.Stop)
                {
                    _studio.StopNow = _handles.Hovered - Handles.Stop;
                    _studio.Measure();
                    _handles.Hovered = Handles.Dot;
                }
                _grip = Grip(_ray, _handles.Pivot.y) ?? _handles.Pivot;
                _byDot = true;
                return;
            }
            _byDot = !right && _handles.Hovered == Handles.Dot;
            if (right || _byDot || _handles.Hovered == Handles.None) return;
            _handles.Held = _side = _handles.Hovered;
            Begin(_handles.Page == Page.Move || _byStop ? Work.Arrow : _handles.Page == Page.Turn ? Work.Ring : _handles.Page == Page.Color ? Work.End : Work.Side);
        }

        private void Release()
        {
            Work was = _work;
            _work = Work.None;
            Info = null;
            _handles.Held = Handles.None;
            _handles.Stuck = null;
            _found = false;
            if (was == Work.Press) { if (!_byStop) Click(); return; }
            if (was == Work.Field) { Pen.Drop(); return; }
            if (was != Work.Frame)
            {
                if (Shaper.IsOn && !_isPulled && was != Work.Failed) ClickThrough(); else E.End();
                return;
            }
            Rect frame = _handles.Frame.Value;
            _handles.Frame = null;
            if (Shaper.IsOn) { Shaper.ChooseWithin(delegate(Vector3 p) { return _overlay.Depth(p) > 0f && frame.Contains(_overlay.At(p)); }, Ctrl); return; }
            List<StoredObject> inside = _studio.Drawing.Within(delegate(Vector3 p) { return _overlay.Depth(p) > 0f && frame.Contains(_overlay.At(p)); });
            Predicate<StoredObject> wanted = _studio.Wanted;
            if (wanted != null) inside = inside.FindAll(wanted);
            if (Adds) inside.InsertRange(0, E.Chosen);
            E.Choose(_studio.Whole(inside));
        }

        /// <summary>What is chosen now comes along. A building of the game is always alone.</summary>
        private bool Adds { get { return Ctrl && !E.IsFixed; } }

        private void Click()
        {
            if (_byRight) { if (Shaper.IsOn && Shaper.Count > 0) Shaper.LetGo(); else E.Choose(); return; }
            if (Shaper.IsOn && ClickHold()) return;
            if (ClickField()) return;
            if (Alt) { Behind(); return; }
            if (_standing != null) { _studio.Invite(_standing, Ctrl && E.Main != null); return; }
            // The second click takes one thing out of its group.
            bool twice = _under != null && _under == _clicked && Time.realtimeSinceStartup - _clickedAt < TwoClicks;
            _clicked = _under;
            _clickedAt = Time.realtimeSinceStartup;
            if (_under == null) { if (!Ctrl) E.Choose(); return; }
            if (twice) { E.Choose(_under); return; }
            List<StoredObject> unit = _studio.Whole(new StoredObject[] { _under });
            if (!Adds) { if (!E.IsFixed || !E.IsChosen(_under)) E.Choose(unit); return; }
            List<StoredObject> all = new List<StoredObject>(E.Chosen);
            if (E.IsChosen(_under)) all.RemoveAll(unit.Contains); else all.AddRange(unit);
            E.Choose(all);
        }

        /// <summary>What has been chosen here already, one behind the other.</summary>
        private readonly List<StoredObject> _passed = new List<StoredObject>();
        private Vector2 _passedAt;

        /// <summary>Chooses what lies behind the thing that is chosen here. After the last one it begins with the first again.</summary>
        private void Behind()
        {
            if (Vector2.Distance(_passedAt, _mouse) > Still * _overlay.Scale) _passed.Clear();
            _passedAt = _mouse;
            Predicate<StoredObject> wanted = _studio.Wanted;
            StoredObject next = null;
            for (int i = 0; i < 2 && next == null; i++)
            {
                if (i == 0) _passed.AddRange(E.Chosen); else _passed.Clear();
                Vector3 ground;
                float far = Ground.Hit(_ray, out ground) ? Vector3.Distance(_ray.origin, ground) + Drawing.Together : 5000f;
                next = _studio.Drawing.Under(_ray, ref far, delegate(StoredObject o) { return !_passed.Contains(o) && (wanted == null || wanted(o)); });
            }
            if (next != null) E.Choose(_studio.Whole(new StoredObject[] { next }));
        }

        // Dragging

        private void Drag()
        {
            _isPulled |= Vector2.Distance(_mouse, _from) >= Still * _overlay.Scale;
            if (_work == Work.Press)
            {
                if (!_isPulled) return;
                if (Shaper.IsOn) { BeginShape(); Drag(); return; }
                if (_byDot) { Begin(Work.Move); Move(); return; }
                if (BeginField()) { DragField(); return; }
                // What is not chosen yet is chosen and dragged in one go.
                Standing house = _standing != null && _standing.Stays ? _standing : _under != null && E.IsFixed && E.IsChosen(_under) ? _studio.House : null;
                if (_lies && !_byRight && !Ctrl) { _under = null; _standing = null; }
                if (_standing != null && !_standing.Stays)
                {
                    if (!_studio.Invite(_standing, false)) { _work = Work.Failed; return; }
                    _under = E.Main;
                    _standing = null;
                    _studio.Measure();
                }
                else if (_under != null && !E.IsChosen(_under))
                {
                    E.Choose(_studio.Whole(new StoredObject[] { _under }));
                    _studio.Measure();
                }
                // A building stays where it is, but a free copy of it can be dragged away.
                if (house != null)
                {
                    if (Ctrl && !_byRight && _studio.Lift(house)) Begin(Work.Move);
                    else { _work = Work.Failed; if (!Ctrl) _studio.Say(Text.BuildingStays); }
                }
                else if (E.IsFixed && _byRight) _work = Work.Failed;
                else if (_byRight && E.Main != null) Begin(Work.Turn);
                else if (!_byRight && _under != null) Begin(Work.Move);
                else if (!_byRight) { _work = Work.Frame; _studio.Panel.Hovered = Text.FrameHelp; }
                else return;
            }
            if (_work == Work.Arrow && Shaper.IsOn && _underArrow != Hold.Nothing && Ctrl) PullThrough();
            switch (_work)
            {
                case Work.Move: Move(); break;
                case Work.Turn: Turn(Pulled((_mouse.x - _from.x) / _overlay.Scale * -TurnPerUnit), Vector3.up); break;
                case Work.Arrow: Arrow(); break;
                case Work.Ring: Ring(); break;
                case Work.Side: Side(); break;
                case Work.End: End(); break;
                case Work.Field: DragField(); break;
                case Work.Hold: PullHold(); break;
                case Work.Frame: _handles.Frame = Rect.MinMaxRect(Mathf.Min(_from.x, _mouse.x), Mathf.Min(_from.y, _mouse.y), Mathf.Max(_from.x, _mouse.x), Mathf.Max(_from.y, _mouse.y)); break;
            }
        }

        private void Begin(Work work)
        {
            _handles.PointedHold = Hold.Nothing;
            if (Shaper.IsOn) Shaper.Settle();
            // A copy that was made for this has already ended what came before it.
            else if (!E.IsLifted)
            {
                E.End();
                _studio.ForgetSource();
                if (Ctrl && work != Work.Side && work != Work.End && !_byStop) _studio.Lift();
            }
            _work = work;
            Point(null, null);
            _studio.Panel.Hovered = Text.Dragging;
            _studio.Panel.MouseAt = work == Work.Move ? _byStop ? MouseAt.Stop : MouseAt.Moved : work == Work.Side || _byStop ? MouseAt.Side : work == Work.End ? MouseAt.End : MouseAt.Handle;
            // The sliders are for the one that was clicked or dragged last.
            if (work == Work.End) _studio.Panel.EndNow = _side - Handles.End;
            _middle = _handles.Pivot;
            _axes = _handles.Axes;
            _done = _moved = Vector3.zero;
            _turned = _doneTurn = _ring = 0f;
            _pulled = 0f;
            _dragging = Way.Along;
            StoredObject main = E.Main;
            _low = _studio.Foot + Beside;
            _dragged = _studio.Invited;
            _foot = _studio.FootOf(main) + Beside;
            _floats = _studio.Floats(E.Chosen);
            _on = _studio.FootingOf(E.Chosen, main).From(_foot);
            _stands = _on.Holds(_foot);
            if (work == Work.Move) { _handles.Held = Handles.Dot; Grip(); }
            else if (work == Work.Arrow) { _way = _axes * Handles.Way(_side); _last = Along(_middle, _way); }
            else if (work == Work.Side)
            {
                _box = Shaper.IsOn ? Shaper.Box : _studio.Drawing.BoxOf(main);
                _way = (Shaper.IsOn ? Shaper.Facing : Editor.Facing(main)) * Handles.Way(_side / 2) * (_side % 2 == 0 ? -1f : 1f);
                _grip = _handles.All.Side(_side);
                _last = Along(_grip, _way);
            }
            else if (work == Work.Ring)
            {
                _way = _axes * Handles.Way(_side);
                _handles.TurnedFrom = _middle + OnRing().normalized * _handles.RingSize(_overlay);
                _handles.Turned = 0f;
                _last = 0f;
            }
            else _last = 0f;
        }

        /// <summary>From where a thing is stored to the place on its way that is held. Nothing when the thing itself is.</summary>
        private Vector3 Beside { get { return _byStop ? _studio.StopFrom : Vector3.zero; } }

        // What a handle has been pulled so far, and where the mouse was then.
        private float _pulled, _last;

        /// <summary>How far a handle has been pulled. While Alt is held it follows the mouse ten times slower.</summary>
        private float Pulled(float at)
        {
            _pulled += (at - _last) * (Alt ? Slowly : 1f);
            _last = at;
            return _pulled;
        }

        /// <summary>How far along a line in the city the mouse is, in meters from where the line begins.</summary>
        private float Along(Vector3 from, Vector3 way) { return Along(_ray, from, way); }

        private static float Along(Ray mouse, Vector3 from, Vector3 way)
        {
            Vector3 w = mouse.origin - from;
            float b = Vector3.Dot(way, mouse.direction), off = 1f - b * b;
            // The line points at the player, so the mouse says nothing about it.
            return off < 0.0005f ? 0f : (Vector3.Dot(way, w) - b * Vector3.Dot(mouse.direction, w)) / off;
        }

        /// <summary>A step that fits the size of what is moved.</summary>
        private float StepNow
        {
            get
            {
                float size = Shaper.IsOn ? Shaper.Whole.size.magnitude : _handles.All.Half.magnitude * 2f;
                return size < 2f ? 0.1f : size < 12f ? 0.5f : 1f;
            }
        }

        private static float Snap(float v, float step) { return Mathf.Round(v / step) * step; }

        /// <summary>Along the ground, up and down while Alt is held, or around while the right button is held too.</summary>
        private void Move()
        {
            Way way = Input.GetMouseButton(1) && !_byStop ? Way.Around : Alt ? Way.Up : Way.Along;
            if (way != _dragging)
            {
                // It goes on from here in the other way.
                _dragging = way;
                _done = _moved;
                _doneTurn = _turned;
                _from = _mouse;
                if (way == Way.Along)
                {
                    _grip = Grip(_ray, _grip.y) ?? _grip;
                    _foot = _studio.FootOf(E.Main) + Beside;
                    Grip();
                }
            }
            if (way == Way.Along) _moved = _done + (_studio.Settings.Follow == Settings.Anything ? OnAnything() : OnMap());
            else if (way == Way.Around)
            {
                float degrees = _doneTurn + (_mouse.x - _from.x) / _overlay.Scale * -TurnPerUnit;
                _turned = Shift ? Snap(degrees, TurnStep) : degrees;
            }
            else
            {
                // The city is seen from above, so a meter up is shorter on the screen than a meter to the side.
                float tall = Mathf.Max(0.3f, new Vector2(_ray.direction.x, _ray.direction.z).magnitude);
                float up = (_mouse.y - _from.y) * _overlay.PerPixel * Mathf.Max(1f, _overlay.Depth(_middle)) / tall;
                _moved = _done + Vector3.up * (Shift ? Snap(up, StepNow) : up);
            }
            if (_byStop) { _studio.Pull(_moved); Info = HowLong ?? Units.Length(_moved.magnitude); return; }
            E.Carry(Text.StepMove, _moved, Quaternion.AngleAxis(_turned, Vector3.up), _middle);
            Info = way == Way.Around ? Units.Turned(_turned) : way == Way.Up ? Units.Moved(_moved.y) : Units.Length(new Vector2(_moved.x, _moved.z).magnitude);
        }

        /// <summary>Remembers where on the screen the foot is, seen from where the mouse took hold of it, and where that place is over the ground.</summary>
        private void Grip()
        {
            Vector2 since = _mouse - _from;
            _toFoot = _city.WorldToScreenPoint(_low + _done) - Input.mousePosition + new Vector3(since.x, since.y);
            _below = _on.At(_foot);
            _far = Vector3.Distance(_ray.origin, _grip);
            Vector3 first;
            _isFirst = Relief.Meet(new Ray(_ray.origin, _grip - _ray.origin), _heldOver, out first) && Vector3.Distance(first, _grip) < 0.1f + _far * 0.01f;
        }

        /// <summary>To the place below the mouse, whatever is there. The foot goes along as if the mouse held it.</summary>
        private Vector3 OnAnything()
        {
            Vector3 pixel = Input.mousePosition + _toFoot, at;
            pixel.z = 0f;
            Ray line = _city.ScreenPointToRay(pixel);
            _studio.PassSource(line);
            if (!_studio.Meets(line, _dragged, _floats, out at)) return _moved - _done;
            if (Shift)
            {
                Vector3 to = _low + InSteps(at - _low);
                // The step ends beside the place that was found, so it may be higher or lower there.
                if (!_studio.Meets(new Ray(new Vector3(to.x, at.y + 1f, to.z), Vector3.down), _dragged, _floats, out at)) return _moved - _done;
            }
            return _on.Put(at, 0f) - _low - _done;
        }

        private Vector3 InSteps(Vector3 move)
        {
            Vector3 own = Quaternion.Inverse(_axes) * move;
            float step = StepNow;
            move = _axes * new Vector3(Snap(own.x, step), Snap(own.y, step), Snap(own.z, step));
            move.y = 0f;
            return move;
        }

        private static Vector3? Grip(Ray ray, float height)
        {
            float t = (height - ray.origin.y) / ray.direction.y;
            return t > 0f && t < 5000f ? ray.GetPoint(t) : (Vector3?)null;
        }

        /// <summary>How far the mouse has moved over the map. What stands on the ground follows it up and down, and stays below the mouse.</summary>
        private Vector3 OnMap()
        {
            bool follows = _stands && _studio.Settings.Follow != Settings.Nothing;
            Vector3 at;
            // Towards the sky there is no ground, so it stays where it was.
            if (!follows)
            {
                Vector3? level = Grip(_ray, _grip.y);
                if (level == null) return _moved - _done;
                at = level.Value;
            }
            else if (_isFirst ? !Relief.Meet(_ray, _heldOver, out at) : !Relief.Near(_ray, _heldOver, ref _far, out at)) return _moved - _done;
            Vector3 move = at - _grip;
            move.y = 0f;
            if (Shift) move = InSteps(move);
            if (follows) move.y = _on.At(_foot + move) - _below;
            return move;
        }

        /// <summary>How high the place that the mouse holds is when it is moved over the ground to somewhere else.</summary>
        private float HeldOver(Vector3 at) { return _grip.y + _on.At(_foot + at - _grip) - _below; }

        private readonly Func<Vector3, float> _heldOver;
        /// <summary>How high the ground or the water is where the drag began, and how far from the camera the place is that the mouse holds.</summary>
        private float _below, _far;
        /// <summary>
        /// Nothing hides the place that the mouse holds. When a hill does, because only the top of a house can be seen behind it, or when the mouse
        /// holds something high from below, the house goes on from where it is. Otherwise it would jump to the hill.
        /// </summary>
        private bool _isFirst;

        private void Arrow()
        {
            float far = Pulled(Along(_middle, _way));
            if (Shift) far = Snap(far, StepNow);
            if (_byStop) _studio.Pull(_way * far); else if (Shaper.IsOn) Shaper.Move(_way * far); else E.Carry(Text.StepMove, _way * far, Quaternion.identity, Vector3.zero);
            Info = _byStop && HowLong != null ? HowLong : Units.Moved(far);
        }

        /// <summary>How long the way is that is being changed, or null for something that turns.</summary>
        private string HowLong { get { return _handles.Stops == null || _handles.Stops.Length < 2 ? null : Units.Length(_studio.WayNow.magnitude); } }

        private void Turn(float degrees, Vector3 around)
        {
            if (Shift) degrees = Snap(degrees, TurnStep);
            Quaternion turn = Quaternion.AngleAxis(degrees, around);
            if (!Shaper.IsOn) E.Carry(Text.StepTurn, Vector3.zero, turn, _middle); else if (Shaper.Count > 0) Shaper.Turn(turn, _middle); else Shaper.TurnAll(turn, _middle);
            Info = Units.Turned(degrees);
        }

        /// <summary>From the middle to where the mouse is on the ring that is held. The length means nothing.</summary>
        private Vector3 OnRing()
        {
            float facing = Vector3.Dot(_ray.direction, _way);
            if (Mathf.Abs(facing) > 0.12f)
            {
                Vector3 at = _ray.GetPoint(Vector3.Dot(_middle - _ray.origin, _way) / facing);
                if (at != _middle) return at - _middle;
            }
            // The ring is seen from its edge, so only the direction along the screen counts.
            Vector3 beside = Vector3.Cross(_way, _ray.direction).normalized, toward = Vector3.Cross(beside, _way).normalized;
            float across = Mathf.Clamp(Along(_middle, beside) / Mathf.Max(0.001f, _handles.RingSize(_overlay)), -1f, 1f);
            return beside * across + toward * -Mathf.Sqrt(1f - across * across);
        }

        private void Ring()
        {
            Vector3 from = _handles.TurnedFrom - _middle, to = OnRing();
            float angle = Mathf.Atan2(Vector3.Dot(_way, Vector3.Cross(from, to)), Vector3.Dot(from, to)) * Mathf.Rad2Deg;
            // It can go around more than once.
            _ring += Mathf.DeltaAngle(_ring, angle);
            float turned = Pulled(_ring);
            _handles.Turned = Shift ? Snap(turned, TurnStep) : turned;
            Turn(turned, _way);
        }

        private void Side()
        {
            int axis = _side / 2;
            float size = _box.size[axis] + Pulled(Along(_grip, _way));
            if (Shift) size = Snap(size, StepNow);
            size = Mathf.Max(Sizing.Thinnest, size);
            Vector3 still = _box.center;
            still[axis] += _box.extents[axis] * (_side % 2 == 0 ? 1f : -1f);
            if (Shaper.IsOn) Shaper.Stretch(axis, size, still); else _studio.Stretch(axis, size, still);
            Info = Units.Length(size);
        }

        private bool _isPulled;

        /// <summary>To the thing that is closest to the mouse, among those that are chosen.</summary>
        private void End()
        {
            StoredObject near = _isPulled ? _studio.Nearest(_overlay, _mouse) : null;
            if (near != null) _studio.MoveEnd(_side - Handles.End, near);
        }
    }
}
