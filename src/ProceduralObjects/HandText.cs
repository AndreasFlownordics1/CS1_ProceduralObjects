using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The mouse on the texts and colored fields of things in the city, while the page for them is open.</summary>
    public sealed partial class Hand
    {
        /// <summary>In units of the interface: how close to a side counts as the side, and to a line as the line.</summary>
        private const float NearSide = 8f, NearLine = 5f;
        /// <summary>However far away a thing is, a field on it can still be moved, and not only pulled larger.</summary>
        private const float MostNear = 0.2f;

        /// <summary>The field of <see cref="_under"/> that the mouse is at, and what would be held of it.</summary>
        private int _field = Sheet.Nothing, _fieldHold;
        /// <summary>The part of the thing where the mouse is, in the thing's own directions.</summary>
        private Patch _patch;
        /// <summary>The copy of the picture there, how large the picture is, and the place on it.</summary>
        private Vector2 _copy, _picture, _onPicture;

        private Pen Pen { get { return _studio.Pen; } }

        /// <summary>A field is dragged in the city.</summary>
        public bool IsWriting { get { return _work == Work.Field; } }

        // What was found, and when
        private int _foundPen = -1;
        private Page _foundOn;

        /// <summary>Finds the field below the mouse.</summary>
        private void FindField()
        {
            _field = Sheet.Nothing;
            _hasPatch = false;
            if (_studio.Panel.Page != Page.Text || _under == null || E.IsFixed || !Drawing.CanWrite(_studio.Drawing.AssetOf(_under)) || !_studio.Drawing.Meets(_under, _ray, out _patch)) return;
            _hasPatch = true;
            _picture = _studio.Drawing.SheetOf(_under);
            _copy = new Vector2(Mathf.Floor(_patch.At.x), Mathf.Floor(_patch.At.y));
            _onPicture = OnPicture(_patch.At);
            _field = Pen.Find(_under, _onPicture, Near(NearSide), out _fieldHold);
        }

        private bool _hasPatch;

        private Vector2 OnPicture(Vector2 at) { return new Vector2((at.x - _copy.x) * _picture.x, (1f - (at.y - _copy.y)) * _picture.y); }

        /// <summary>How many pixels of the picture this many units of the interface are, where the mouse is.</summary>
        private Vector2 Near(float units)
        {
            Patch seen = _studio.Drawing.Stand(_under ?? E.Main, _patch);
            Vector2 here = _overlay.At(seen.Place), near = Vector2.zero;
            const float small = 0.01f;
            for (int i = 0; i < 2; i++)
            {
                float whole = Vector2.Distance(here, _overlay.At(seen.Place + (i == 0 ? seen.Across : seen.Up) * small)) / small;
                near[i] = Mathf.Min(MostNear, units * _overlay.Scale / Mathf.Max(1f, whole)) * _picture[i];
            }
            return near;
        }

        /// <summary>Shows the field below the mouse, unless it is the one that is chosen.</summary>
        internal void ShowField(Handles h)
        {
            if (_work != Work.None && _work != Work.Press || _field < 0 || _under == null || _under == E.Main && _field == Pen.Now || _under.Fields == null || _field >= _under.Fields.Count) return;
            h.PointedField = true;
            Handles.Lay(h.PointedCorners, _studio.Drawing.Stand(_under, _patch), _copy, Sheet.Box(_under.Fields[_field], Pen.Font), _picture);
        }

        private string FieldWords { get { return _fieldHold != Sheet.Whole ? Text.PullText : Pen.IsBehind(_under, _field) ? Text.ClickBehind : _under.Fields[_field].Kind == StoredField.Rectangle ? Text.ClickField : Text.ClickText; } }

        /// <returns>False when the click means the thing and not what is written on it.</returns>
        private bool ClickField()
        {
            if (_studio.Panel.Page != Page.Text || _byRight || Ctrl || _under == null || !_hasPatch) return false;
            bool main = _under == E.Main;
            if (Alt)
            {
                int below = main ? Pen.Below(_under, _onPicture, Near(NearSide)) : Sheet.Nothing;
                if (below < 0 || below == Pen.Now) return false;
                Pen.Choose(below);
                _studio.ShowFieldAt(_patch);
                return true;
            }
            if (_field < 0)
            {
                if (!main || Pen.Now < 0) return false;
                Pen.Choose(Sheet.Nothing);
                return true;
            }
            if (!main) E.Choose(_studio.Whole(new StoredObject[] { _under }));
            Pen.Choose(_field);
            _studio.ShowFieldAt(_patch);
            if (Pen.IsText) _studio.Panel.Write(Sheet.LetterAt(Pen.Field, _onPicture, Pen.Font));
            return true;
        }

        /// <summary>Takes hold of the field where the button was pressed. A thing that is not chosen yet is chosen in one go.</summary>
        /// <returns>False when the drag means the thing.</returns>
        private bool BeginField()
        {
            if (_byRight || _field < 0 || _under == null || Pen.IsBehind(_under, _field)) return false;
            if (_under != E.Main) E.Choose(_studio.Whole(new StoredObject[] { _under }));
            Pen.Choose(_field);
            _studio.ShowFieldAt(_patch);
            Pen.Take(_fieldHold, _onPicture, Ctrl);
            _work = Work.Field;
            Point(null, null);
            _studio.Panel.Hovered = Text.Dragging;
            _studio.Panel.MouseAt = MouseAt.Field;
            return true;
        }

        private void DragField()
        {
            // Something else has let go of it.
            if (!Pen.IsHeld || E.Main == null) { _work = Work.Failed; Info = null; return; }
            Vector2 at;
            if (_studio.Drawing.Stand(E.Main, _patch).Meets(_ray.origin, _ray.direction, out at)) Pen.Drag(OnPicture(at), Alt ? Vector2.zero : Near(NearLine), Shift);
            Info = Pen.Info;
        }
    }
}
