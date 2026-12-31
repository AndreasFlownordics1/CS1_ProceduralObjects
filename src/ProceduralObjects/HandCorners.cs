using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The mouse on corners, edges and sides. A corner or an edge goes along one of the three directions, unless Ctrl is held. It sticks to other corners.</summary>
    public sealed partial class Hand
    {
        /// <summary>In units of the interface: how close the mouse has to be to a corner to stick to it, and how far something has to be pulled before that.</summary>
        private const float Sticks = 8f, SticksFrom = 14f;
        /// <summary>A side that faces the player more than this follows the mouse up and down, because nobody could see it come closer. 1 is straight at the player.</summary>
        private const float AtPlayer = 0.95f;
        /// <summary>A plane that is seen more from its edge than this has no place for the mouse.</summary>
        private const float FromEdge = 0.02f;

        private Shaper Shaper { get { return _studio.Shaper; } }

        /// <summary>The corner, edge or side at the mouse, and the place in the city where it is held.</summary>
        private Hold _hold;
        private int _holdNumber;
        private Vector3 _holdAt;
        /// <summary>Along an edge that is held.</summary>
        private Vector3 _line;
        /// <summary>Where the mouse pointed when it took hold, or when a key gave the pull another way.</summary>
        private Ray _pressed;
        private Vector2 _pressedAt;
        /// <summary>The plane that a free pull stays in. It stands straight out from this.</summary>
        private Vector3 _plane;
        /// <summary>Whether it is pulled along <see cref="_way"/>, and not in the plane that this stands straight out from. Alt is for the other one.</summary>
        private bool _goesAlong, _along;
        /// <summary>A corner or an edge goes along one of the three directions, until Ctrl lets it go freely. Then the direction is chosen from the first pull.</summary>
        private bool _snaps, _locked, _free, _alongNormal;
        private int _foundShape = -1;
        private bool _foundCtrl;
        /// <summary>The chosen corner or edge below the arrow at the mouse. Ctrl lets it go freely, also when the arrow is already pulled.</summary>
        private Hold _underArrow;

        // Pointing

        /// <summary>Finds the corner, edge or side at the mouse. An arrow can lie over it.</summary>
        private void FindHold(bool over)
        {
            _hold = Hold.Nothing;
            _foundCtrl = Ctrl;
            if (over)
            {
                // The front of a cage is before everything in it, and a painting can lie a little below the ground.
                bool own = _under != null && E.IsChosen(_under);
                _hold = _handles.HoldUnder(_overlay, _mouse, _ray, own ? float.MaxValue : Vector3.Distance(_ray.origin, _grip) * 1.002f + 0.05f, out _holdNumber, out _holdAt);
            }
            // An arrow can be taken anywhere along it, and a corner only in one place. Ctrl is for corners and edges, and no arrow needs it.
            bool snaps = _hold == Hold.Corner || _hold == Hold.Edge, chosen = snaps && Shaper.Has(_hold, _holdNumber);
            if (snaps && _foundCtrl || _hold == Hold.Corner && !chosen) _handles.Hovered = Handles.None;
            bool handle = _handles.Hovered != Handles.None, free = !handle && _hold == Hold.Nothing;
            _underArrow = handle && chosen ? _hold : Hold.Nothing;
            if (handle) _hold = Hold.Nothing;
            _handles.PointedHold = _hold;
            _handles.PointedNumber = _holdNumber;
            StoredObject other = free && _under != null && !E.IsChosen(_under) ? _under : null;
            Standing standing = free && other == null ? _standing : null;
            Point(other, standing);
            _studio.Panel.MouseAt = _handles.Hovered == Handles.Dot ? MouseAt.Stop : handle ? MouseAt.Side : _hold == Hold.Side ? MouseAt.Wall : _hold != Hold.Nothing ? MouseAt.Corner : standing != null && standing.Stays ? MouseAt.House : MouseAt.Nothing;
            _studio.Panel.Hovered = _handles.Hovered == Handles.Dot ? Text.DragCorners : handle ? Words(_handles.Page) : _hold != Hold.Nothing ? Shaper.IsFlat ? Text.PullFlat : Text.PullHolds[(int)_hold - 1]
                : other != null ? string.Format(Text.ClickFlat, _studio.NameOf(other)) : standing == null ? null : standing.Stays ? _pointedWords : string.Format(Text.ClickFlat, _studio.NameOf(standing));
        }

        // Clicking

        /// <returns>False when the click means another thing, or the ground.</returns>
        private bool ClickHold()
        {
            if (_hold != Hold.Nothing) { Shaper.Choose(_hold, _holdNumber, Ctrl); return true; }
            // One thing more has no corners to pull together with this one, but it can come into a cage.
            if (_standing != null || _under != null && !E.IsChosen(_under)) return Ctrl && !Shaper.IsCage;
            if (Shaper.Count == 0) return _under != null;
            if (!Ctrl) Shaper.LetGo();
            return true;
        }

        /// <summary>The player has clicked an arrow without pulling it, and means what lies below it.</summary>
        private void ClickThrough()
        {
            if (E.IsBusy) E.Cancel();
            Shaper.Look();
            _handles.Hovered = Handles.None;
            FindHold(true);
            if (_hold != Hold.Nothing) ClickHold();
        }

        /// <summary>Ctrl has come while the arrow over a chosen corner or edge is pulled. The player means what lies below it, so that is pulled from where it was.</summary>
        private void PullThrough()
        {
            if (E.IsBusy) E.Cancel();
            Shaper.Look();
            _hold = _underArrow;
            BeginShape();
        }

        /// <summary>What the keys and sliders have begun is finished before something is taken hold of. After that a corner can have another number.</summary>
        private void SettleShape()
        {
            if (!E.IsBusy) return;
            Shaper.Settle();
            _studio.Measure();
            _found = false;
            Find(true);
        }

        // Pulling

        private void BeginShape()
        {
            _handles.PointedHold = Hold.Nothing;
            if (_byRight) { Begin(Work.Turn); return; }
            if (!_byDot && _hold == Hold.Nothing)
            {
                _work = Work.Frame;
                _studio.Panel.Hovered = Text.FrameCorners;
                Point(null, null);
                return;
            }
            // What is not chosen yet is chosen and pulled in one go.
            if (!_byDot && !Shaper.Has(_hold, _holdNumber)) Shaper.Choose(_hold, _holdNumber, Ctrl);
            Vector3 up = Quaternion.Inverse(Shaper.Facing) * Vector3.up;
            bool level = _byDot || Shaper.IsFlat;
            _plane = _way = Shaper.Facing * (level ? up : Shaper.Solid.WayOf(_hold, _holdNumber, Shaper.Own(_ray.origin)));
            _goesAlong = !level && Shaper.Solid.GoesAlong(_hold, _holdNumber);
            _snaps = !_byDot && (_hold == Hold.Corner || _hold == Hold.Edge);
            _free = Ctrl && _snaps;
            _alongNormal = Alt && _snaps && !_free && !Shaper.IsFlat;
            _locked = false;
            _along = _snaps ? !_free : _goesAlong != (Alt && !Shaper.IsFlat);
            if (_alongNormal) { _along = true; _way = _plane; }
            _handles.Held = _byDot ? Handles.Dot : Handles.Itself;
            if (_byDot) { _hold = Hold.Nothing; _holdAt = _handles.Pivot; }
            if (_hold == Hold.Edge)
            {
                int[] corners = Shaper.Solid.Edges[_holdNumber].Corners;
                _line = Shaper.Facing * (Shaper.Solid.Corners[corners[corners.Length - 1]] - Shaper.Solid.Corners[corners[0]]).normalized;
            }
            _work = Work.Hold;
            _done = _moved = Vector3.zero;
            _pressedAt = _from;
            Point(null, null);
            _studio.Panel.Hovered = Text.Dragging;
            _studio.Panel.MouseAt = _byDot ? MouseAt.Stop : _hold == Hold.Side ? MouseAt.Wall : MouseAt.Corner;
        }

        private void PullHold()
        {
            if (_snaps) Aim();
            else
            {
                bool along = _goesAlong != (Alt && !Shaper.IsFlat);
                if (along != _along)
                {
                    // It goes on from here in the other way.
                    _along = along;
                    _done = _moved;
                    _pressed = _ray;
                    _pressedAt = _mouse;
                }
            }
            Vector3 corner;
            bool ready = !_snaps || _free || _alongNormal || _locked;
            bool sticks = ready && _hold != Hold.Nothing && !Shift && !Alt && Vector2.Distance(_mouse, _from) >= SticksFrom * _overlay.Scale;
            if (sticks && StickTo(out corner))
            {
                _handles.Stuck = corner;
                _moved = To(corner);
            }
            else
            {
                _handles.Stuck = null;
                if (ready) _moved = _done + Since();
            }
            Shaper.Move(_moved);
            Info = _along ? Units.Moved(Vector3.Dot(_moved, _way)) : Units.Length(_moved.magnitude);
        }

        /// <summary>A corner or an edge follows one direction, the side it faces, or the mouse freely while Ctrl is held.</summary>
        private void Aim()
        {
            bool free = Ctrl, alongNormal = Alt && !free && !Shaper.IsFlat;
            if (free != _free || alongNormal != _alongNormal)
            {
                _free = free;
                _alongNormal = alongNormal;
                _locked = false;
                _done = _moved;
                _pressed = _ray;
                _pressedAt = _mouse;
            }
            if (_free) { _along = false; _way = _plane; return; }
            if (_alongNormal) { _along = true; _way = _plane; return; }
            _along = true;
            if (_locked || Vector2.Distance(_mouse, _pressedAt) < Still * _overlay.Scale) return;
            _way = AxisOfDrag();
            _locked = true;
        }

        /// <summary>The one of the three directions that the pull on the screen follows best.</summary>
        private Vector3 AxisOfDrag()
        {
            Vector2 drag = _mouse - _pressedAt;
            Vector3 held = _holdAt + _done, found = _handles.Axes * Vector3.right;
            Vector2 from = _overlay.At(held);
            float best = -1f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 axis = _handles.Axes * Handles.Way(i);
                if (Shaper.IsFlat && Mathf.Abs(axis.y) > 0.9f) continue;
                if (_overlay.Depth(held) <= 0f || _overlay.Depth(held + axis) <= 0f) continue;
                Vector2 dir = _overlay.At(held + axis) - from;
                if (dir.sqrMagnitude < 0.25f) continue;
                float score = drag.sqrMagnitude < 0.01f ? dir.sqrMagnitude : Mathf.Abs(Vector2.Dot(drag.normalized, dir.normalized));
                if (score <= best) continue;
                best = score;
                found = axis;
            }
            return found.normalized;
        }

        /// <summary>How far the mouse has gone since it took hold: along the way, or in the plane.</summary>
        private Vector3 Since()
        {
            Vector3 held = _holdAt + _done, a, b;
            if (_along)
            {
                float far = Mathf.Abs(Vector3.Dot(_way, _pressed.direction)) > AtPlayer ? (_mouse.y - _pressedAt.y) * _overlay.PerPixel * Mathf.Max(1f, _overlay.Depth(held)) : Along(_ray, held, _way) - Along(_pressed, held, _way);
                return _way * (Shift ? Snap(far, StepNow) : far);
            }
            // Towards the horizon of the plane there is no place, so it stays where it was.
            if (!InPlane(_pressed, held, out a) || !InPlane(_ray, held, out b)) return _moved - _done;
            if (!Shift) return b - a;
            // In steps along the two directions of the thing that lie in the plane.
            Vector3 own = Quaternion.Inverse(Shaper.Facing) * _way, first = Shaper.Facing * (Mathf.Abs(own.x) <= Mathf.Abs(own.y) && Mathf.Abs(own.x) <= Mathf.Abs(own.z) ? Vector3.right : Mathf.Abs(own.z) <= Mathf.Abs(own.y) ? Vector3.forward : Vector3.up);
            first = (first - _way * Vector3.Dot(first, _way)).normalized;
            Vector3 second = Vector3.Cross(_way, first);
            return first * Snap(Vector3.Dot(b - a, first), StepNow) + second * Snap(Vector3.Dot(b - a, second), StepNow);
        }

        private bool InPlane(Ray line, Vector3 held, out Vector3 at)
        {
            float to = Vector3.Dot(line.direction, _way), far = Vector3.Dot(held - line.origin, _way);
            at = held;
            if (Mathf.Abs(to) < FromEdge || far / to <= 0f || far / to > 100f + 20f * Vector3.Distance(line.origin, held)) return false;
            at = line.GetPoint(far / to);
            return true;
        }

        /// <summary>The corner closest to the mouse, of the thing itself or of another one. What is pulled does not count.</summary>
        private bool StickTo(out Vector3 corner)
        {
            float near = Sticks * _overlay.Scale;
            Vector3 other;
            bool found = _handles.Still(_overlay, _mouse, ref near, out corner);
            if (!_studio.CornerAt(_ray, Sticks * _overlay.Scale * _overlay.PerPixel, out other) || Vector2.Distance(_mouse, _overlay.At(other)) >= near) return found;
            corner = other;
            return true;
        }

        /// <summary>The move that brings what is held to a corner. A side only goes the way it faces, and an edge does not slide along itself.</summary>
        private Vector3 To(Vector3 corner)
        {
            Vector3 move = corner - _holdAt;
            if (_hold == Hold.Side) return Shaper.IsFlat ? move : _way * Vector3.Dot(move, _way);
            return _hold == Hold.Edge ? move - _line * Vector3.Dot(move, _line) : move;
        }
    }
}
