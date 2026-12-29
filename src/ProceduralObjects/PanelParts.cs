using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>What the pages of the panel are built from.</summary>
    public sealed partial class Panel
    {
        private const float RowHigh = 42, RowGap = 6, TrackLeft = 24, Track = Inner - 2 * TrackLeft, TrackTop = 31, ValueWide = 82, ChoiceLeft = 128, ChoiceHigh = 26, SwitchHigh = 24, ButtonHigh = 28, CardGap = 6, DotSize = 7;

        /// <summary>One page of the panel.</summary>
        private sealed class View
        {
            public UIPanel Panel;
            public Func<string> Help;
            /// <summary>Puts everything on it. That is done when it is shown for the first time, and then this is null.</summary>
            public Action<View> Build;
            public readonly List<Part> Parts = new List<Part>();
            /// <summary>Shows everything on it as it is now.</summary>
            public readonly List<Action> Refresh = new List<Action>();
            /// <summary>It was not on the screen, and now it will be. Null when nothing has to be done.</summary>
            public Action Opened;
            /// <summary>Every frame while it can be seen, or null.</summary>
            public Action Tick;
        }

        /// <summary>One line of a page. What lies below moves up when it is not needed.</summary>
        private sealed class Part
        {
            public UIPanel Panel;
            public float Gap, High;
            /// <summary>Null when it is always needed.</summary>
            public Func<bool> Needed;
            /// <summary>What a line shows on its right side. Null for everything else.</summary>
            public UILabel Value;
            /// <summary>A thin line between two parts.</summary>
            public bool IsRule;
        }

        /// <summary>Something to choose that shows more than a word.</summary>
        private sealed class Tile
        {
            public UIButton Button;
            public UISlicedSprite Icon, Edge;
            public UILabel Name;
            private bool _chosen, _over;

            public void Choose(bool chosen) { _chosen = chosen; Show(); }
            public void Point(bool over) { _over = over; Show(); }

            private void Show()
            {
                if (Edge == null) UiKit.Choose(Button, _chosen);
                else
                {
                    Edge.spriteName = _chosen ? UiKit.Thick : UiKit.Thin;
                    Edge.color = _chosen ? UiKit.Accent : _over ? UiKit.Soft : UiKit.Line;
                }
                if (Icon != null) Icon.color = _chosen ? UiKit.Accent : _over ? UiKit.Light : UiKit.Soft;
                if (Name != null) Name.textColor = _chosen || _over ? UiKit.Light : UiKit.Soft;
            }
        }

        /// <summary>A key and what it does together with the mouse.</summary>
        private sealed class Hint
        {
            public UISlicedSprite Cap;
            public UILabel Key, Does;
            /// <summary>Where it begins and ends.</summary>
            public float At = -1f, End;
        }

        private sealed class Search
        {
            public UITextField Field;
            /// <summary>What stands there as long as nothing has been typed.</summary>
            public UILabel Hint;
            public string Words { get { return Field.text.Trim(); } }
        }

        private View MakeView(Func<string> help, Action<View> build)
        {
            View v = new View { Help = help, Build = build, Panel = _kit.Area(_root, 0, HeaderHigh, Width, 100) };
            Put(v, false);
            return v;
        }

        /// <summary>
        /// Takes a page on or off the panel. The game looks at every part of a window in every frame, also at the hidden ones, and all pages
        /// have two thousand of them. So a page that is not shown sleeps.
        /// </summary>
        private static void Put(View v, bool on)
        {
            if (on)
            {
                v.Panel.gameObject.SetActive(true);
                Action<View> build = v.Build;
                v.Build = null;
                if (build != null) build(v);
            }
            v.Panel.isVisible = on;
            if (!on) v.Panel.gameObject.SetActive(false);
        }

        /// <param name="gap">Room above it, except at the top of the page.</param>
        /// <param name="needed">Null when it is always there.</param>
        private Part AddPart(View v, float gap, float high, Func<bool> needed)
        {
            Part p = new Part { Gap = gap, High = high, Needed = needed, Panel = _kit.Area(v.Panel, Pad, 0, Inner, high) };
            v.Parts.Add(p);
            return p;
        }

        private Part AddRule(View v)
        {
            Part part = AddPart(v, Between, 1, null);
            part.IsRule = true;
            _kit.Rule(part.Panel, 0, 0, Inner);
            return part;
        }

        // A number, with a slider and room to type

        /// <summary>What the change that is going on is made with.</summary>
        private object _by;

        /// <summary>Another slider begins a step of its own, also when the last one was turned with the wheel only a moment ago.</summary>
        private void With(object by)
        {
            if (_by != by && _changing) E.End();
            _by = by;
        }

        /// <summary>A change that goes on as long as the player holds something.</summary>
        private void Change(Number n, float v)
        {
            With(n);
            _changing = true;
            _changingUntil = Mathf.Max(_changingUntil, Time.realtimeSinceStartup);
            n.Write(n.Keep(v));
        }

        private void AddRow(View v, float gap, Number n, Func<bool> needed)
        {
            n = Units.In(n);
            UIPanel block = AddPart(v, gap, RowHigh, needed).Panel;
            // The dot has the color of the arrow or ring in the city that does the same.
            if (n.Axis >= 0) _kit.Shape(block, UiKit.Dot, Handles.Colors[n.Axis], 0, 7, DotSize, DotSize);
            float left = n.Axis >= 0 ? DotSize + 7 : 0f;
            _kit.Label(block, n.Name, 14, false, UiKit.Light, left, 0, Inner - ValueWide - 30 - left, 20, UIHorizontalAlignment.Left);

            // It looks like a text, and turns into a field when it is clicked.
            UIButton value = _kit.Button(block, "", 13, Inner - ValueWide, -1, ValueWide, 22, null);
            value.textHorizontalAlignment = UIHorizontalAlignment.Right;
            _kit.Inset(value, 4, 7);
            UISlicedSprite frame = _kit.Shape(value, UiKit.Thin, UiKit.Raise, 0, 0, ValueWide, 22);
            UiKit.OnClick(value, delegate { Type(n, value); });
            value.eventMouseEnter += delegate { frame.color = UiKit.Soft; };
            value.eventMouseLeave += delegate { frame.color = UiKit.Raise; };
            Explain(value, n.Measure == Measure.None ? Text.TypeHelp : n.Measure == Measure.Length ? Text.TypeLengthHelp : Text.TypeAngleHelp);
            UIButton reset = n.Usual == null ? null : _kit.IconButton(block, UiKit.Reset, Inner - ValueWide - 27, -2, delegate { Change(n, n.Usual()); });
            if (reset != null) Explain(reset, n.ResetHelp ?? Text.ResetHelp);
            Stepper(block, n, UiKit.Less, -7, -1);
            Stepper(block, n, UiKit.More, Inner - 17, 1);

            _kit.Shape(block, UiKit.Bar, UiKit.Line, TrackLeft, TrackTop - 1, Track, 2);
            UISlicedSprite fill = _kit.Shape(block, UiKit.Bar, UiKit.Soft, TrackLeft, TrackTop - 1, Track, 2);
            UISlicedSprite mark = _kit.Shape(block, UiKit.Bar, UiKit.Soft, TrackLeft, TrackTop - 5, 1.5f, 10);
            UISlider slider = UiKit.Add<UISlider>(block);
            slider.atlas = _kit.Atlas;
            _kit.Put(slider, TrackLeft, TrackTop - 11, Track, 22);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            // The number has its own steps, because they are not equally long on the slider.
            slider.stepSize = 0f;
            slider.enableMouseWheel = false;
            // The dark ring keeps the knob apart from the line below it.
            UISlicedSprite knob = _kit.Shape(slider, UiKit.Dot, UiKit.Ground, 0, 3, 16, 16);
            _kit.Shape(knob, UiKit.Dot, UiKit.Light, 2.5f, 2.5f, 11, 11);
            slider.thumbObject = knob;
            slider.eventValueChanged += delegate(UIComponent c, float at) { if (!_filling) Change(n, n.At(at)); };
            block.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e)
            {
                e.Use();
                // Several turns of the wheel are one step to take back.
                _changingUntil = Time.realtimeSinceStartup + WheelTime;
                Change(n, n.Next(n.Read(), e.wheelDelta > 0f ? 1 : -1));
            };
            Explain(block, n.Help);
            v.Refresh.Add(delegate
            {
                // With thousands of things chosen it can take a while to work out a number, so that is only done for one that is seen.
                if (needed != null && !needed()) return;
                float now = n.Read();
                _filling = true;
                slider.value = n.Place(now);
                _filling = false;
                bool changed = n.Usual != null && Mathf.Abs(now - n.Usual()) >= n.Step * 0.5f;
                string text = UiKit.Airy(n.Show(now));
                if (value.text != text) value.text = text;
                UiKit.Ink(value, changed ? UiKit.Accent : UiKit.Light);
                if (reset != null) reset.isVisible = changed;
                // Filled from the left end, or from the middle when it goes both ways.
                float usual = n.Usual == null ? n.From : n.Usual(), from = n.Place(n.Way == Number.Ways.FromZero || n.From < 0f ? 0f : n.From) * Track, to = n.Place(now) * Track;
                fill.isVisible = Mathf.Abs(to - from) >= 0.5f;
                fill.color = changed ? UiKit.Accent : UiKit.Soft;
                _kit.Put(fill, TrackLeft + Mathf.Min(from, to), TrackTop - 1, Mathf.Max(1f, Mathf.Abs(to - from)), 2);
                // The mark is where Reset goes.
                mark.isVisible = changed;
                if (changed) _kit.Put(mark, TrackLeft + n.Place(usual) * Track - 0.75f, TrackTop - 5, 1.5f, 10);
            });
        }

        /// <summary>A button that moves the slider one step, and keeps going while it is held.</summary>
        private void Stepper(UIComponent block, Number n, string icon, float x, int direction)
        {
            UIButton b = _kit.IconButton(block, icon, x, TrackTop - 12, null);
            b.eventMouseDown += delegate(UIComponent c, UIMouseEventParameter e)
            {
                if ((e.buttons & UIMouseButton.Left) == 0) return;
                _step = n;
                _stepDirection = direction;
                _stepAt = Time.realtimeSinceStartup + RepeatAfter;
                Change(n, n.Next(n.Read(), direction));
            };
        }

        private void RepeatStep()
        {
            if (_step == null) return;
            if (!Input.GetMouseButton(0)) { _step = null; return; }
            if (Time.realtimeSinceStartup < _stepAt) return;
            _stepAt = Time.realtimeSinceStartup + RepeatEvery;
            Change(_step, _step.Next(_step.Read(), _stepDirection));
        }

        /// <summary>One field for all numbers. It lies over the one that is clicked.</summary>
        private void BuildTyping()
        {
            UISlicedSprite edge;
            _typing = _kit.Field(_root, 13, 0, 0, ValueWide, 22, 4, out edge);
            edge.isVisible = false;
            _typing.normalBgSprite = _typing.hoveredBgSprite = _typing.focusedBgSprite = UiKit.Box;
            _typing.color = UiKit.Raise;
            _typing.horizontalAlignment = UIHorizontalAlignment.Right;
            _typing.selectOnFocus = true;
            _typing.maxLength = 12;
            _typing.isVisible = false;
            _typing.eventTextSubmitted += delegate(UIComponent c, string text)
            {
                Number n = _typed;
                StopTyping();
                float v;
                if (n == null || !Units.TryRead(text, n.Measure, out v)) return;
                if (Mathf.Abs(v - n.Read()) < 0.00005f) return;
                Change(n, v);
            };
            _typing.eventTextCancelled += delegate { StopTyping(); };
        }

        private void Type(Number n, UIComponent over)
        {
            StopTyping();
            _typed = n;
            Vector3 at = Vector3.zero;
            for (UIComponent c = over; c != _root; c = c.parent) at += c.relativePosition;
            _typing.relativePosition = at;
            _typing.text = Number.Exact(n.Read());
            _typing.isVisible = true;
            _typing.BringToFront();
            _typing.Focus();
        }

        private void StopTyping()
        {
            if (_typed == null && _named == null) return;
            _typed = null;
            _named = null;
            _typing.isVisible = _naming.isVisible = false;
            if (_root.isVisible) _root.Focus();
        }

        // The same for a name.
        private UITextField _naming;
        private Action<string> _named;

        private void BuildNaming()
        {
            UISlicedSprite edge;
            _naming = _kit.Field(_root, 13, 0, 0, Inner, LineHigh, 8, out edge);
            edge.isVisible = false;
            _naming.normalBgSprite = _naming.hoveredBgSprite = _naming.focusedBgSprite = UiKit.Box;
            _naming.color = UiKit.Raise;
            _naming.selectOnFocus = true;
            _naming.isVisible = false;
            _naming.eventTextSubmitted += delegate(UIComponent c, string text)
            {
                Action<string> done = _named;
                StopTyping();
                if (done != null) done(text);
            };
            _naming.eventTextCancelled += delegate { StopTyping(); };
        }

        /// <summary>Lets the player write a name in the place of something on the panel.</summary>
        private void Name(UIComponent over, string now, Action<string> done) { Name(over, 0f, now, done); }

        /// <param name="below">How much below a label is covered too.</param>
        private void Name(UIComponent over, float below, string now, Action<string> done)
        {
            StopTyping();
            _named = done;
            Vector3 at = Vector3.zero;
            for (UIComponent c = over; c != _root; c = c.parent) at += c.relativePosition;
            Vector2 size = over.size;
            if (over is UILabel)
            {
                // The letters stay where they were, and the field is a little larger than they are.
                at += new Vector3(-8 * _kit.Scale, (over.height - LineHigh * _kit.Scale) / 2f);
                size = new Vector2(size.x + 8 * _kit.Scale, (LineHigh + below) * _kit.Scale);
            }
            _naming.relativePosition = at;
            _naming.size = size;
            _naming.text = now;
            _naming.isVisible = true;
            _naming.BringToFront();
            _naming.Focus();
        }

        // Choices and buttons

        /// <summary>A few words to choose between, in one frame.</summary>
        private UIButton[] Segments(UIComponent parent, float x, float w, string[] names, string[] help, Action<int> choose)
        {
            _kit.Shape(parent, UiKit.Thin, UiKit.Line, x, 0, w, ChoiceHigh);
            float wide = (w - 4) / names.Length;
            UIButton[] all = new UIButton[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                all[i] = _kit.Button(parent, names[i], 12.5f, x + 2 + i * wide, 2, wide, ChoiceHigh - 4, delegate { choose(index); Refresh(); });
                if (help != null) Explain(all[i], help[i], KeyFor(help[i]));
            }
            return all;
        }

        private static void Mark(UIButton[] all, int chosen) { for (int i = 0; i < all.Length; i++) UiKit.Choose(all[i], i == chosen); }

        private void AddChoices(View v, float gap, string title, string[] names, string[] help, Func<int> chosen, Action<int> choose, Func<bool> needed)
        {
            UIPanel block = AddPart(v, gap, ChoiceHigh, needed).Panel;
            // Letters stand further apart on a small screen, because the game puts each of them on a whole pixel.
            float left = title == null ? 0f : Mathf.Max(ChoiceLeft, _kit.Measure(title, 14, false) + 6);
            if (title != null) _kit.Label(block, title, 14, false, UiKit.Light, 0, 0, left, ChoiceHigh, UIHorizontalAlignment.Left);
            UIButton[] all = Segments(block, left, Inner - left, names, help, choose);
            v.Refresh.Add(delegate { if (needed == null || needed()) Mark(all, chosen()); });
        }

        /// <summary>On or off. The whole line can be clicked.</summary>
        private UIButton AddSwitch(View v, float gap, string name, string help, Func<bool> read, Action<bool> write, Func<bool> needed)
        {
            UIPanel block = AddPart(v, gap, SwitchHigh, needed).Panel;
            UIButton b = _kit.Button(block, name, 14, 0, 0, Inner, SwitchHigh, delegate { write(!read()); Refresh(); });
            b.textHorizontalAlignment = UIHorizontalAlignment.Left;
            UiKit.Plain(b, UiKit.Light);
            UISlicedSprite knob = _kit.Shape(b, UiKit.SwitchOff, UiKit.Soft, Inner - UiKit.SwitchWidth, (SwitchHigh - UiKit.SwitchHeight) / 2, UiKit.SwitchWidth, UiKit.SwitchHeight);
            if (help != null) Explain(b, help);
            v.Refresh.Add(delegate
            {
                bool on = read();
                knob.spriteName = on ? UiKit.SwitchOn : UiKit.SwitchOff;
                knob.color = on ? UiKit.Accent : UiKit.Soft;
            });
            return b;
        }

        /// <summary>Words that are on or off, each by itself.</summary>
        private void AddChips(View v, float gap, string title, string[] names, string[] help, Func<int, bool> read, Action<int, bool> write, Func<bool> needed)
        {
            UIPanel block = AddPart(v, gap, ChoiceHigh, needed).Panel;
            if (title != null) _kit.Label(block, title, 14, false, UiKit.Light, 0, 0, ChoiceLeft, ChoiceHigh, UIHorizontalAlignment.Left);
            UIButton[] all = new UIButton[names.Length];
            float room = Inner - ChoiceLeft - (names.Length - 1) * CardGap, x = ChoiceLeft;
            foreach (string name in names) room -= _kit.Measure(name, 12.5f, false);
            for (int i = 0; i < names.Length; i++)
            {
                int which = i;
                float w = _kit.Measure(names[i], 12.5f, false) + room / names.Length;
                all[i] = _kit.Framed(block, names[i], 12.5f, x, 0, w, ChoiceHigh, delegate { write(which, !read(which)); Refresh(); });
                Explain(all[i], help[i]);
                x += w + CardGap;
            }
            v.Refresh.Add(delegate
            {
                for (int i = 0; i < all.Length; i++)
                {
                    bool on = read(i);
                    UiKit.Choose(all[i], on);
                    if (!on) UiKit.Ink(all[i], UiKit.Faint);
                }
            });
        }

        /// <summary>What there is a key for, found by the help of the button that does the same.</summary>
        private static readonly Dictionary<string, Command> Keyed = new Dictionary<string, Command>
        {
            { Text.OnGroundHelp, Command.PutOnGround }, { Text.OnceMoreHelp, Command.OnceMore }, { Text.MirrorHelp, Command.Mirror }, { Text.StandUpHelp, Command.Upright }, { Text.ShuffleHelp, Command.Shuffle },
            { Text.MakeGroupHelp, Command.Group }, { Text.TakeApartHelp, Command.TakeApart }, { Text.TakeOutHelp, Command.TakeApart }, { Text.ReplaceHelp, Command.Replace }, { Text.MeasureHelp, Command.Measure },
            { Text.FollowHelp[0], Command.Follow }, { Text.FollowHelp[1], Command.Follow }, { Text.FollowHelp[2], Command.Follow }, { Text.FollowHelpDecal[1], Command.Follow }
        };

        private static Command? KeyFor(string help)
        {
            Command c;
            if (help == null) return null;
            int order = Array.IndexOf(Text.LineUpsHelp, help);
            return order >= 0 ? Command.SameHeight + order : Keyed.TryGetValue(help, out c) ? c : (Command?)null;
        }

        /// <summary>Buttons side by side, each with a frame and what it does.</summary>
        private UIButton[] AddButtons(View v, float gap, Func<bool> needed, string[] names, string[] help, params Action[] clicks)
        {
            UIPanel block = AddPart(v, gap, ButtonHigh, needed).Panel;
            UIButton[] all = new UIButton[names.Length];
            // A longer word gets more room.
            float room = Inner - (names.Length - 1) * CardGap, x = 0f;
            float[] wide = Array.ConvertAll<string, float>(names, delegate(string s) { return _kit.Measure(s, 12.5f, false); });
            foreach (float w in wide) room -= w;
            for (int i = 0; i < names.Length; i++)
            {
                float w = wide[i] + room / names.Length;
                all[i] = _kit.Framed(block, names[i], 12.5f, x, 0, w, ButtonHigh, clicks[i]);
                Explain(all[i], help[i], KeyFor(help[i]));
                x += w + CardGap;
            }
            return all;
        }

        /// <summary>A line of colors to click.</summary>
        private Part AddSwatches(View v, string title, string help, Func<int[]> colors)
        {
            Part part = AddPart(v, Between, 20 + 4 + SwatchSize, delegate { return colors().Length > 0; });
            _kit.Label(part.Panel, title, 13, true, UiKit.Soft, 0, 0, Inner, 20, UIHorizontalAlignment.Left);
            v.Refresh.Add(Swatches(part.Panel, 0, 24, Settings.MostRecent, (Inner - Settings.MostRecent * SwatchSize) / (Settings.MostRecent - 1), help, colors));
            return part;
        }

        /// <returns>What shows them as they are now.</returns>
        private Action Swatches(UIComponent parent, float x, float y, int most, float apart, string help, Func<int[]> colors)
        {
            UIButton[] all = new UIButton[most];
            for (int i = 0; i < all.Length; i++)
            {
                int which = i;
                all[i] = _kit.Button(parent, "", 12, x + i * (SwatchSize + apart), y, SwatchSize, SwatchSize, delegate { Give(colors()[which]); E.End(); });
                all[i].normalBgSprite = all[i].hoveredBgSprite = all[i].pressedBgSprite = all[i].focusedBgSprite = UiKit.Box;
                _kit.Shape(all[i], UiKit.Thin, UiKit.Line, 0, 0, SwatchSize, SwatchSize);
                Explain(all[i], help);
            }
            return delegate
            {
                int[] now = colors();
                for (int i = 0; i < all.Length; i++)
                {
                    all[i].isVisible = i < now.Length;
                    if (i < now.Length) all[i].color = all[i].hoveredColor = all[i].pressedColor = all[i].focusedColor = To(now[i]);
                }
            };
        }

        /// <summary>A quiet word to click.</summary>
        private UIButton Link(UIComponent parent, string text, float x, float y, float w, UIHorizontalAlignment align, Action click)
        {
            UIButton b = _kit.Button(parent, text, 12.5f, x, y, w, 20, click);
            b.textHorizontalAlignment = align;
            UiKit.Plain(b, UiKit.Soft);
            return b;
        }

        private Tile StartTile(UIComponent parent, float x, float y, float w, float h, Action click)
        {
            Tile t = new Tile { Button = _kit.Button(parent, "", 12, x, y, w, h, click) };
            t.Button.eventMouseEnter += delegate { t.Point(true); };
            t.Button.eventMouseLeave += delegate { t.Point(false); };
            return t;
        }

        private Search AddSearch(View v, float gap, Action changed, Func<bool> needed)
        {
            UIPanel block = AddPart(v, gap, ChoiceHigh, needed).Panel;
            Search s = new Search();
            UISlicedSprite frame;
            s.Field = _kit.Field(block, 13, 0, 0, Inner, ChoiceHigh, 28, out frame);
            _kit.Shape(block, UiKit.Search, UiKit.Soft, 2, 1, UiKit.IconSize, UiKit.IconSize);
            s.Hint = _kit.Label(block, "", 13, false, UiKit.Faint, 28, 0, Inner - 60, ChoiceHigh, UIHorizontalAlignment.Left);
            UIButton clear = _kit.IconButton(block, UiKit.Close, Inner - 26, 1, delegate { s.Field.text = ""; });
            Explain(s.Field, Text.SearchFieldHelp);
            Explain(clear, Text.ClearSearch);
            clear.isVisible = false;
            s.Field.eventTextChanged += delegate(UIComponent c, string text)
            {
                s.Hint.isVisible = text.Length == 0;
                clear.isVisible = text.Length > 0;
                changed();
            };
            return s;
        }
    }
}
