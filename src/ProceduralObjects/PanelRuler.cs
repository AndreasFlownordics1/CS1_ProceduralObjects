using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page for measuring, the small numbers that lie over the city, and the numbers of the city.</summary>
    public sealed partial class Panel
    {
        private const float TagHigh = 24;
        private const int MostTags = 60;

        /// <summary>A few words in a small box over the city.</summary>
        private sealed class Tag
        {
            public UIPanel Root;
            public UISlicedSprite Box;
            public UILabel Words;
            /// <summary>What it says. The label can have it a little different.</summary>
            public string Said;
            /// <summary>The place in the city it belongs to, and how far below that it is, in units of the interface.</summary>
            public Vector3 Place;
            public float Down;
            /// <summary>Where on the screen it has been put. Nowhere yet when it is new or has other words.</summary>
            public Vector2? Pixel;
        }

        private Tag MakeTag(string name)
        {
            Tag t = new Tag { Root = _kit.Root<UIPanel>(RootName + name, 80, TagHigh) };
            t.Root.isInteractive = false;
            t.Box = _kit.Shape(t.Root, UiKit.Box, UiKit.Ground, 0, 0, 80, TagHigh);
            t.Words = _kit.Label(t.Root, "", 13, false, UiKit.Light, 0, 0, 80, TagHigh, UIHorizontalAlignment.Center);
            t.Root.isVisible = false;
            return t;
        }

        private void Write(Tag t, string words)
        {
            if (t.Said == words) return;
            t.Said = words;
            float wide = _kit.Measure(words, 13, false) + 18;
            t.Words.text = UiKit.Airy(words);
            t.Pixel = null;
            t.Root.size = new Vector2(Mathf.Round(wide * _kit.Scale), t.Root.height);
            _kit.Put(t.Box, 0, 0, wide, TagHigh);
            _kit.PutText(t.Words, 0, 0, wide, TagHigh);
        }

        /// <param name="pixel">On the screen, counted from the bottom like the mouse.</param>
        private void Put(Tag t, Vector2 pixel, float right, float down)
        {
            // The interface would lay it out once more.
            if (t.Pixel == pixel) return;
            t.Pixel = pixel;
            Vector2 screen = UIView.GetAView().GetScreenResolution(), pixels = UiKit.ScreenSize;
            _kit.Move(t.Root, new Vector2(pixel.x * screen.x / pixels.x + right, (pixels.y - pixel.y) * screen.y / pixels.y + down), screen);
        }

        // Beside the mouse

        private Tag _beside;

        /// <summary>A few words that follow the mouse, such as how far something has been dragged.</summary>
        private void ShowBeside(string words)
        {
            bool shown = _beside.Root.isVisible;
            _beside.Root.isVisible = words != null;
            if (words == null) return;
            // The game sorts all its windows for this.
            if (!shown) _beside.Root.BringToFront();
            Write(_beside, words);
            Put(_beside, Input.mousePosition, 18, 20);
        }

        // Measuring

        private View _measure;
        private int _measured;
        private readonly List<Tag> _tags = new List<Tag>();
        private int _tagged;

        private void BuildMeasure(View v)
        {
            Title(v, 0, Text.Measuring, null);
            Func<bool> line = delegate { return _studio.Ruler.HasLine; }, angle = delegate { return _studio.Ruler.HasAngle; };
            AddMeasured(v, 4, Text.Distance, Text.DistanceHelp, line, delegate(Ruler r) { return Units.Length(r.Length); });
            AddMeasured(v, 0, Text.OnMap, Text.OnMapHelp, line, delegate(Ruler r) { return Units.Length(r.OnMap); });
            AddMeasured(v, 0, Text.HigherUp, Text.HigherUpHelp, line, delegate(Ruler r) { return Units.Moved(r.Up); });
            AddMeasured(v, 0, Text.Steep, Text.SteepHelp, line, delegate(Ruler r) { return Units.Turned(r.Slope); });
            AddMeasured(v, 0, Text.AngleBetween, Text.AngleBetweenHelp, angle, delegate(Ruler r) { return Units.Angle(r.LastAngle); });
            AddMeasured(v, 0, Text.AllLines, Text.AllLinesHelp, angle, delegate(Ruler r) { return Units.Length(r.Whole); });
            UIButton clear = AddButtons(v, Between, null, new string[] { Text.Clear, Text.Done }, new string[] { Text.ClearHelp, Text.DoneHelp }, delegate { _studio.Ruler.Clear(); }, _studio.StopMeasuring)[0];
            v.Refresh.Add(delegate
            {
                _measured = _studio.Ruler.Version;
                clear.isEnabled = _studio.Ruler.Places.Count > 0;
                clear.opacity = clear.isEnabled ? 1f : 0.4f;
                FillTags(_studio.Ruler);
            });
            v.Tick += delegate
            {
                if (_studio.Ruler.Version != _measured) Refresh();
                for (int i = 0; i < _tagged; i++) PutOver(_tags[i]);
            };
        }

        private void AddMeasured(View v, float gap, string name, string help, Func<bool> known, Converter<Ruler, string> value)
        {
            Part part = AddLine(v, gap, name, help, delegate { return known() ? value(_studio.Ruler) : Text.NotMeasured; }, null, null, null);
            v.Refresh.Add(delegate { part.Value.textColor = known() ? UiKit.Accent : UiKit.Faint; });
        }

        /// <summary>The numbers of all lines but the one that follows the mouse. That one is beside the mouse.</summary>
        private void FillTags(Ruler r)
        {
            List<Vector3> p = r.Places;
            _tagged = 0;
            for (int i = 1; i < (r.IsDrawing ? p.Count - 1 : p.Count); i++) AddTag(Units.Length(Vector3.Distance(p[i - 1], p[i])), (p[i - 1] + p[i]) / 2f, -TagHigh / 2f);
            for (int i = 1; i < p.Count - 1; i++) AddTag(Units.Angle(r.Angle(i)), p[i], 10f);
            for (int i = _tagged; i < _tags.Count; i++) _tags[i].Root.isVisible = false;
        }

        private void AddTag(string words, Vector3 place, float down)
        {
            if (_tagged == MostTags) return;
            if (_tagged == _tags.Count) _tags.Add(MakeTag("Tag"));
            Tag t = _tags[_tagged++];
            Write(t, words);
            t.Place = place;
            t.Down = down;
            t.Pixel = null;
            // The panel lies over it.
            t.Root.SendToBack();
        }

        private void PutOver(Tag t)
        {
            Vector2 pixel;
            bool seen = t.Root.isVisible = _studio.Sees(t.Place, out pixel);
            if (seen) Put(t, pixel, -t.Root.width / 2f, t.Down);
        }

        private void HideTags()
        {
            _tagged = 0;
            foreach (Tag t in _tags) t.Root.isVisible = false;
        }

        // The numbers of the city

        private void BuildNumbers(View v, Func<bool> any)
        {
            Studio.Numbers n = null;
            Func<bool> open = delegate { return _open == CityFold && any(); };
            v.Refresh.Add(delegate { if (open()) n = _studio.CountAll(); });
            AddFold(v, 4, CityFold, Text.Objects, Text.ObjectsHelp, delegate { return Count(_studio.Record.Objects.Count); }).Needed = any;
            for (int i = 0; i < Settings.SortCount; i++)
            {
                Sort sort = (Sort)i;
                AddCount(v, Text.Sorts[i], Text.SortHelp, delegate { return n.Sorts[(int)sort]; }, delegate { _studio.ChooseSort(sort); }, open);
            }
            AddCount(v, Text.Groups, Text.GroupsHelp, delegate { return n.Groups; }, null, open);
            AddCount(v, Text.Reshaped, Text.ReshapedHelp, delegate { return n.Reshaped; }, null, open);
            AddCount(v, Text.MovingNow, Text.MovingNowHelp, delegate { return n.Moving; }, _studio.ChooseMoving, open);
            AddTucked(v, Text.PicturesShown, Text.PicturesShownHelp, delegate { return string.Format(Text.InMemory, Count(_studio.PictureCount), Count((int)Mathf.Ceil(_studio.PictureBytes / 1048576f))); }, null, delegate { return open() && _studio.PictureCount > 0; });
            AddTucked(v, Text.Pieces, Text.PiecesHelp, delegate { return Count(_studio.Drawing.Meshes); }, null, delegate { return open() && _studio.Drawing != null; });
        }

        private void AddCount(View v, string name, string help, Func<int> count, Action click, Func<bool> open)
        {
            AddTucked(v, name, help, delegate { return open() ? Count(count()) : ""; }, click, delegate { return open() && count() > 0; });
        }

        /// <summary>A line that belongs to the one above it.</summary>
        private void AddTucked(View v, string name, string help, Func<string> value, Action click, Func<bool> needed)
        {
            Func<string> now = delegate { return needed() ? value() : ""; };
            Part part = AddLine(v, 0, name, help, now, null, click, needed);
            _kit.Inset((UIButton)part.Value.parent, Tuck, 0);
        }
    }
}
