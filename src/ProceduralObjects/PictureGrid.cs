using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Rows of small pictures to choose from. The same few tiles are used again while it scrolls.</summary>
    public sealed class PictureGrid
    {
        public const int Columns = 5;
        private const float Gap = 4;

        private sealed class Tile
        {
            public UIButton Button;
            public UISprite Picture;
            public UISlicedSprite Edge;
            public UIPanel Band;
            public UILabel Word;
            public int Shows = -1;
        }

        /// <summary>The small picture of a thing, or null as long as it is not ready.</summary>
        public Func<int, Pixels> PictureAt;
        /// <summary>A word on top of a picture, or null.</summary>
        public Func<int, string> WordAt;
        public Predicate<int> IsChosen;
        public Action<int> Clicked;
        /// <summary>What the mouse is at now, or -1.</summary>
        public Action<int> Pointed;

        private readonly UiKit _kit;
        private readonly Tile[] _tiles;
        private readonly Scroller _scroller;
        private readonly int _firstCell, _rows;
        private int _count;
        private Tile _over;

        /// <param name="wide">How wide it is. The bar to scroll with is to the right of it.</param>
        /// <param name="firstCell">Its first place on the sheet with small pictures.</param>
        public PictureGrid(UiKit kit, UIPanel area, float wide, int rows, int firstCell)
        {
            _kit = kit;
            _rows = rows;
            _firstCell = firstCell;
            float side = Side(wide);
            _tiles = new Tile[rows * Columns];
            for (int i = 0; i < _tiles.Length; i++) _tiles[i] = Make(area, i, i % Columns * (side + Gap), i / Columns * (side + Gap), side);
            _scroller = new Scroller(kit, area, wide, side + Gap, rows, 2, Fill);
        }

        private static float Side(float wide) { return (wide - (Columns - 1) * Gap) / Columns; }
        public static float High(float wide, int rows) { return rows * (Side(wide) + Gap) - Gap; }

        private Tile Make(UIPanel area, int i, float x, float y, float side)
        {
            Tile t = new Tile();
            t.Button = _kit.Button(area, "", 12, x, y, side, side, delegate { if (t.Shows >= 0) Clicked(t.Shows); });
            UiKit.Fill(t.Button);
            t.Button.color = t.Button.focusedColor = t.Button.hoveredColor = t.Button.pressedColor = UiKit.Raise;
            t.Button.hoveredBgSprite = t.Button.pressedBgSprite = UiKit.Box;
            t.Picture = _kit.Cells.Sprite(t.Button, _firstCell + i, 0, 0, side, side);
            t.Band = _kit.Area(t.Button, 0, side - 18, side, 18);
            t.Band.isInteractive = false;
            _kit.Shape(t.Band, UiKit.Box, new Color32(18, 18, 18, 190), 0, 0, side, 18);
            t.Word = _kit.Label(t.Band, "", 11, false, UiKit.Light, 0, 0, side, 18, UIHorizontalAlignment.Center);
            t.Edge = _kit.Shape(t.Button, UiKit.Thick, UiKit.Accent, 0, 0, side, side);
            t.Button.eventMouseEnter += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); _over = t; Mark(t); Pointed(t.Shows); };
            t.Button.eventMouseLeave += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); if (_over == t) _over = null; Mark(t); Pointed(_over == null ? -1 : _over.Shows); };
            return t;
        }

        /// <param name="top">True starts at the first row again.</param>
        public void Show(int count, bool top)
        {
            _count = count;
            foreach (Tile t in _tiles) t.Shows = -1;
            _scroller.Show((count + Columns - 1) / Columns, _rows, top);
        }

        /// <summary>Moves no more than it has to, so that this one can be seen.</summary>
        public void See(int i) { _scroller.See(i / Columns); }

        // What is asked for last is made first. So both begin at the end, and new pictures come from the top left.

        private void Fill()
        {
            for (int i = _tiles.Length - 1; i >= 0; i--)
            {
                Tile t = _tiles[i];
                int at = _scroller.First * Columns + i;
                t.Button.isVisible = at < _count;
                t.Shows = at < _count ? at : -1;
                if (t.Shows < 0) continue;
                _kit.Cells.Show(_firstCell + i, PictureAt(at), 4f);
                string word = WordAt(at);
                t.Band.isVisible = word != null;
                if (word != null) t.Word.text = word;
                Mark(t);
            }
            if (_over != null) Pointed(_over.Shows);
        }

        /// <summary>Something is chosen, or a small picture is ready.</summary>
        public void Refresh()
        {
            for (int i = _tiles.Length - 1; i >= 0; i--)
            {
                if (_tiles[i].Shows < 0) continue;
                _kit.Cells.Show(_firstCell + i, PictureAt(_tiles[i].Shows), 4f);
                Mark(_tiles[i]);
            }
        }

        private void Mark(Tile t)
        {
            bool chosen = t.Shows >= 0 && IsChosen(t.Shows);
            t.Edge.isVisible = chosen || t == _over;
            t.Edge.spriteName = chosen ? UiKit.Thick : UiKit.Thin;
            t.Edge.color = chosen ? UiKit.Accent : UiKit.Light;
        }

        public void Tick() { _scroller.Tick(); }
    }
}
