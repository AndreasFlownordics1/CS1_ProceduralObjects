using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>A list with a slim bar beside it. Only the rows that can be seen are made, so ten thousand things cost no more than ten.</summary>
    public class Scroller
    {
        /// <summary>The bar is easier to grab than it looks.</summary>
        private const float Zone = 16;

        private readonly UiKit _kit;
        private readonly UIPanel _bar;
        private readonly UISlicedSprite _track, _thumb;
        private readonly float _rowHigh;
        private readonly Action _fill;
        private int _count, _first, _rows;
        private bool _dragging;
        private float _dragFrom, _dragStart;

        /// <param name="area">The room for the rows. The bar is to the right of it.</param>
        /// <param name="wide">How wide the area is.</param>
        /// <param name="step">How many rows the wheel moves.</param>
        /// <param name="fill">Shows the rows again, from First.</param>
        public Scroller(UiKit kit, UIPanel area, float wide, float rowHigh, int rows, int step, Action fill)
        {
            _kit = kit;
            _rowHigh = rowHigh;
            _rows = rows;
            _fill = fill;
            area.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); Go(_first + (e.wheelDelta > 0f ? -step : step)); };
            _bar = kit.Area(area, wide + 1, 0, Zone, High);
            _track = kit.Shape(_bar, UiKit.Slim, UiKit.Raise, 4, 0, UiKit.SlimWidth, High);
            _thumb = kit.Shape(_bar, UiKit.Slim, UiKit.Faint, 4, 0, UiKit.SlimWidth, 24);
            _bar.eventMouseDown += delegate(UIComponent c, UIMouseEventParameter e)
            {
                Vector2 hit;
                if ((e.buttons & UIMouseButton.Left) == 0 || !_bar.GetHitPosition(e.ray, out hit)) return;
                float at = hit.y / _kit.Scale;
                // Beside the thumb, it first jumps there.
                if (at < ThumbTop || at > ThumbTop + ThumbHigh) Go(RowAt(at - ThumbHigh / 2f));
                _dragging = true;
                _dragFrom = Input.mousePosition.y;
                _dragStart = ThumbTop;
            };
            _bar.eventMouseEnter += delegate { _thumb.color = UiKit.Soft; };
            _bar.eventMouseLeave += delegate { if (!_dragging) _thumb.color = UiKit.Faint; };
        }

        /// <summary>The number of the uppermost row.</summary>
        public int First { get { return _first; } }
        /// <summary>How many rows there is room for.</summary>
        public int Rows { get { return _rows; } }
        private float High { get { return _rows * _rowHigh; } }
        private int LastFirst { get { return Mathf.Max(0, _count - _rows); } }
        private float ThumbHigh { get { return Mathf.Max(24f, High * _rows / Mathf.Max(1f, _count)); } }
        private float ThumbTop { get { return LastFirst == 0 ? 0f : (High - ThumbHigh) * _first / LastFirst; } }
        private int RowAt(float top) { return Mathf.RoundToInt(top / Mathf.Max(1f, High - ThumbHigh) * LastFirst); }

        /// <param name="rows">How many rows there is room for.</param>
        /// <param name="top">True starts at the first row again.</param>
        public void Show(int count, int rows, bool top)
        {
            _count = count;
            if (rows != _rows) { _rows = rows; _kit.Put(_bar, _bar.relativePosition.x / _kit.Scale, 0, Zone, High); _kit.Put(_track, 4, 0, UiKit.SlimWidth, High); }
            _first = top ? 0 : Mathf.Clamp(_first, 0, LastFirst);
            Fill();
        }

        /// <summary>Moves no more than it has to, so that this row can be seen.</summary>
        public void See(int row) { Go(row < _first ? row : row >= _first + _rows ? row - _rows + 1 : _first); }

        private void Go(int first)
        {
            first = Mathf.Clamp(first, 0, LastFirst);
            if (first == _first) return;
            _first = first;
            Fill();
        }

        private void Fill()
        {
            _bar.isVisible = LastFirst > 0;
            _kit.Put(_thumb, 4, ThumbTop, UiKit.SlimWidth, ThumbHigh);
            _fill();
        }

        /// <summary>Called every frame, because the mouse can leave the thin bar while it is dragged.</summary>
        public void Tick()
        {
            if (!_dragging) return;
            if (!Input.GetMouseButton(0)) { _dragging = false; _thumb.color = UiKit.Faint; return; }
            Go(RowAt(_dragStart + (_dragFrom - Input.mousePosition.y) / _kit.Scale));
        }
    }
}
