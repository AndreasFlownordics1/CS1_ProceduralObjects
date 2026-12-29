using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page for what is written on a thing. It shows the picture, and what can be done with the text or colored field that is chosen.</summary>
    public sealed partial class Panel
    {
        /// <summary>The lines of this page that fold out.</summary>
        private const int InkFold = 9, FontFold = 10, SignsFold = 11, PlaceFold = 12, ListFold = 13;
        private const float WordsHigh = 30, InkWide = 46;
        private const int MostLetters = 1000, FontRows = 7, FieldRows = 7, QuickInks = 8, UsedInks = 7, SignRows = 6, SignsAcross = 12;
        /// <summary>How much of a line in the list of fonts is for the name, and how high the letters beside it are.</summary>
        private const float FontNameWide = 164, SampleHigh = 18, SignHigh = 28, SignLetter = 20;
        /// <summary>The colors of real signs.</summary>
        private static readonly int[] SignInks = { 0xFFFFFF, 0x1C1C1C, 0x8F9695, 0xF7B500, 0xDE5307, 0xBB1E10, 0x008351, 0x005B8C };
        /// <summary>The game does not tell where the cursor of a text box stands.</summary>
        private static readonly FieldInfo Cursor = typeof(UITextField).GetField("m_CursorIndex", BindingFlags.Instance | BindingFlags.NonPublic);

        private Canvas _canvas;
        private UITextField _words;
        /// <summary>What was marked in the text box when it was last written in, and the text it had. Without a mark both are the place of the cursor.</summary>
        private int _markFrom, _markTo;
        private string _marked;

        private Pen Pen { get { return _studio.Pen; } }

        /// <summary>Something is dragged on the picture in the panel, so the mouse has nothing to do with the city.</summary>
        public bool IsDrawing { get { return _view != null && _view == _pages[(int)Page.Text] && _canvas.IsBusy; } }

        private bool CanWrite { get { return Drawing.CanWrite(_studio.Drawing.AssetOf(E.Main)); } }
        /// <summary>One of the lines is folded out, and the rest makes room for it.</summary>
        private bool IsWritingMore { get { return Pen.Now >= 0 && _open >= InkFold && _open <= ListFold; } }

        private void BuildText(View v)
        {
            Func<bool> can = delegate { return CanWrite; }, any = delegate { return CanWrite && Pen.Now >= 0; }, none = delegate { return CanWrite && Pen.Now < 0; };
            Func<bool> text = delegate { return CanWrite && Pen.IsText; }, field = delegate { return CanWrite && Pen.Now >= 0 && !Pen.IsText; };
            AddWords(v, 0, Text.CannotWrite, delegate { return !CanWrite; });

            Part sheet = AddPart(v, 0, 100, can);
            _canvas = new Canvas(_kit, sheet.Panel, Inner, _studio);
            Explain(_canvas.All, Text.WholePicture);
            _canvas.Pointed = delegate
            {
                if (_canvas.Help == null) Point(null, null); else Point(delegate { return _canvas.Help; }, null);
                ShowKeys();
            };
            v.Refresh.Add(delegate
            {
                if (!CanWrite) return;
                sheet.High = _canvas.Need(IsWritingMore || E.Chosen.Count > 1);
                _canvas.Show(sheet.High);
            });
            v.Tick += _canvas.Tick;

            BuildPenButtons(v, can);
            UIPanel again = AddPart(v, CardGap, 20, delegate { return CanWrite && Pen.All.Count > 0 && Shapes.Known(E.Main.Asset) != null && !E.Main.FixedPicture; }).Panel;
            _kit.Label(again, Text.PictureRepeats, 12.5f, false, UiKit.Soft, 0, 0, Inner - 90, 20, UIHorizontalAlignment.Left);
            UIButton once = Link(again, Text.ShowOnce, Inner - 90, 0, 90, UIHorizontalAlignment.Right, Pen.ShowOnce);
            UiKit.Ink(once, UiKit.Accent);
            Explain(once, Text.ShowOnceHelp);
            AddChoices(v, Between, null, Text.Writings, Text.WritingsHelp, delegate { return Pen.OnAll ? 1 : 0; }, delegate(int i) { Pen.OnAll = i == 1; }, delegate { return CanWrite && Pen.Now >= 0 && E.Chosen.Count > 1; });

            BuildWords(v, text);
            BuildField(v, field);
            BuildInk(v, any);
            Func<bool> size = delegate { return CanWrite && !Pen.IsText && Pen.Now >= 0 && !IsWritingMore; }, clear = delegate { return CanWrite && !Pen.IsText && Pen.Now >= 0 && (!IsWritingMore || _open == InkFold); };
            AddRow(v, Between, new Number { Name = Text.SeeThrough, Help = Text.SeeThroughHelp, Unit = " %", From = 0f, To = 100f, Least = 0f, Most = 100f, Step = 1f, Decimals = 0, Read = delegate { return Pen.Clear; }, Write = delegate(float p) { Pen.Clear = p; }, Usual = delegate { return 0f; } }, clear);
            AddRow(v, RowGap, new Number
            {
                Name = Text.Border, Help = Text.BorderHelp, Measure = Measure.Length, From = 0f, To = 1f, Least = 0f, Step = 0.005f, Decimals = 3,
                Read = delegate { return Pen.Border; }, Write = delegate(float m) { Pen.Border = m; }, Usual = delegate { return 0f; }, Reach = delegate { return Mathf.Min(Pen.Side(0), Pen.Side(1)) / 2f; }, Grain = delegate { return Pen.Pixel.y; }
            }, size);
            AddRow(v, RowGap, Side(Text.FieldWidth, 0), size);
            AddRow(v, RowGap, Side(Text.FieldHeight, 1), size);

            BuildFonts(v, text);
            BuildSigns(v, text);
            BuildPlace(v, any);
            BuildList(v, any, none);
            AddWords(v, Between, Text.NothingWritten, delegate { return CanWrite && Pen.All.Count == 0; });
            AddButtons(v, Between, delegate { return none() && E.Chosen.Count > 1 && Pen.All.Count > 0; }, new string[] { Text.SameText }, new string[] { Text.SameTextHelp }, Pen.SameOnAll);
            AddButtons(v, Between, delegate { return none() && Pen.HasClip; }, new string[] { Text.PasteText }, new string[] { Text.PasteTextHelp }, Pen.PutDown);
        }

        /// <summary>What makes a new text or field, and what can be done at once with the one that is chosen.</summary>
        private void BuildPenButtons(View v, Func<bool> needed)
        {
            UIPanel line = AddPart(v, Between, ButtonHigh, needed).Panel;
            const float apart = UiKit.IconSize + 3f;
            float first = _kit.Measure(Text.NewText, 12.5f, false), second = _kit.Measure(Text.NewField, 12.5f, false), around = (Inner - 3f * apart - 2f * CardGap - first - second) / 2f;
            Explain(_kit.Framed(line, Text.NewText, 12.5f, 0, 0, first + around, ButtonHigh, _studio.NewText), Text.NewTextHelp);
            Explain(_kit.Framed(line, Text.NewField, 12.5f, first + around + CardGap, 0, second + around, ButtonHigh, _studio.NewField), Text.NewFieldHelp);
            string[] icons = { UiKit.TurnIcon, UiKit.Copy, UiKit.Delete }, help = { Text.TurnText, Text.CopyText, Text.DeleteText };
            Command?[] keys = { null, Command.Beside, Command.Delete };
            Action[] does = { Pen.Turn, Pen.Double, Pen.Delete };
            UIButton[] all = new UIButton[icons.Length];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = _kit.IconButton(line, icons[i], Inner - (3 - i) * apart + 3f, 2, does[i]);
                Explain(all[i], help[i], keys[i]);
            }
            v.Refresh.Add(delegate { foreach (UIButton b in all) b.isVisible = Pen.Now >= 0; });
        }

        // What it says

        /// <summary>Where the next letter goes while the player writes, counted from 0. Otherwise -1.</summary>
        public int Letter { get; private set; }
        /// <summary>When that was somewhere else for the last time, so that the cursor is seen right after it has moved.</summary>
        public float LetterSince { get; private set; }

        private void BuildWords(View v, Func<bool> needed)
        {
            UIPanel box = AddPart(v, Between, WordsHigh, needed).Panel;
            UISlicedSprite edge;
            _words = _kit.Field(box, 14, 0, 0, Inner, WordsHigh, 10, out edge);
            _words.maxLength = MostLetters;
            _words.eventTextChanged += delegate(UIComponent c, string s)
            {
                if (_filling) return;
                // One half of a sign that takes up two places has been deleted. When one is typed, its halves come one after the other.
                int at = (int)Cursor.GetValue(_words);
                string whole = s.Length < (Pen.Field.Text ?? "").Length ? Lettering.Whole(s, ref at) : s;
                Pen.Write(whole);
                if (whole != s) Write(at);
            };
            _words.eventTextSubmitted += delegate { Pen.Wrote(); };
            Explain(_words, Text.WordsHelp);

            UIPanel line = AddPart(v, FoldGap, ChoiceHigh, delegate { return needed() && !IsWritingMore; }).Panel;
            UIButton[] styles = Segments(line, 0, Inner, Text.Styles, Text.StylesHelp, Pen.SetStyle);
            v.Refresh.Add(delegate
            {
                if (!Pen.IsText) return;
                string now = Pen.Field.Text ?? "";
                if (_words.text != now)
                {
                    _filling = true;
                    _words.text = now;
                    _filling = false;
                }
                Lettering font = Pen.Font(Pen.FontName);
                Mark(styles, font.HasStyle(Pen.Style) ? Pen.Style : Lettering.Normal);
                for (int i = 1; i < styles.Length; i++)
                {
                    bool has = font.HasStyle(i);
                    styles[i].isEnabled = has;
                    styles[i].opacity = has ? 1f : 0.4f;
                }
            });
            v.Tick += delegate
            {
                int at = _words.hasFocus && _words.isVisible ? (int)Cursor.GetValue(_words) : -1;
                if (at >= 0)
                {
                    bool any = _words.selectionStart != _words.selectionEnd;
                    _markFrom = any ? _words.selectionStart : at;
                    _markTo = any ? _words.selectionEnd : at;
                    _marked = _words.text;
                }
                if (at == Letter) return;
                Letter = at;
                LetterSince = Time.realtimeSinceStartup;
            };
            AddRow(v, Between, new Number
            {
                Name = Text.TextSize, Help = Text.TextSizeHelp, Measure = Measure.Length, Way = Number.Ways.Growing, From = 0.05f, To = 20f, Least = 0.001f, Most = 2000f, Step = 0.01f,
                Read = delegate { return Pen.LetterHigh; }, Write = delegate(float m) { Pen.LetterHigh = m; }, Grain = delegate { return Pen.LetterGrain; }
            }, delegate { return needed() && !IsWritingMore; });
        }

        /// <summary>Lets the player write in the text that is chosen.</summary>
        /// <param name="letter">The next letter goes before this one. With -1 everything is marked, so that it goes away with the first letter.</param>
        public void Write(int letter)
        {
            Refresh();
            if (!Pen.IsText || !_words.isVisible) return;
            _words.Focus();
            if (letter < 0) _words.SelectAll();
            else
            {
                _words.MoveToStart();
                for (int i = 0; i < letter; i++) _words.MoveToNextChar();
            }
            LetterSince = Time.realtimeSinceStartup;
        }

        /// <summary>
        /// Undo and redo while the player writes. The box could do it itself, but it also remembers what was written in other texts, and it would
        /// put that here.
        /// </summary>
        private bool TakesBack(Press p)
        {
            string was = _words.text;
            if (!_studio.TakesBack(p)) return false;
            Refresh();
            string now = _words.text;
            if (!Pen.IsText || was == now) return true;
            // The cursor goes to the end of what is different.
            int begin = 0, same = 0, least = Math.Min(was.Length, now.Length);
            while (begin < least && was[begin] == now[begin]) begin++;
            while (same < least - begin && was[was.Length - 1 - same] == now[now.Length - 1 - same]) same++;
            Write(now.Length - same);
            return true;
        }

        /// <summary>What has been written stays.</summary>
        public void StopWriting()
        {
            if (_words != null && _words.hasFocus) _root.Focus();
            Letter = -1;
            Pen.Wrote();
        }

        /// <summary>Moves the text or field that is chosen a little.</summary>
        /// <param name="by">In pixels of the picture.</param>
        public void Nudge(Vector2 by)
        {
            With(_canvas);
            Pen.Nudge(by);
            GoesOn(_canvas);
        }

        // Colors

        private void BuildField(View v, Func<bool> needed)
        {
            AddChoices(v, Between, null, Text.FieldParts, Text.FieldPartsHelp, delegate { return Pen.OnBorder ? 1 : 0; }, delegate(int i) { E.End(); Pen.OnBorder = i == 1; }, delegate { return needed() && (!IsWritingMore || _open == InkFold); });
        }

        /// <summary>The color it has, the usual colors of signs, and everything to mix another one with.</summary>
        private void BuildInk(View v, Func<bool> needed)
        {
            UIPanel line = AddPart(v, FoldGap, SwatchSize, needed).Panel;
            UIButton now = _kit.Framed(line, "", 12, 0, 0, InkWide, SwatchSize, delegate { _open = _open == InkFold ? -1 : InkFold; Refresh(); });
            UISlicedSprite ink = _kit.Shape(now, UiKit.Box, UiKit.Light, 4, 4, SwatchSize - 8, SwatchSize - 8);
            _kit.Shape(now, UiKit.Thin, UiKit.Line, 4, 4, SwatchSize - 8, SwatchSize - 8);
            UISlicedSprite arrow = _kit.Shape(now, UiKit.Next, UiKit.Soft, InkWide - UiKit.IconSize + 1, (SwatchSize - UiKit.IconSize) / 2f, UiKit.IconSize, UiKit.IconSize);
            Explain(now, Text.InkHelp);
            const float left = InkWide + 15f, apart = (Inner - left - QuickInks * SwatchSize) / (QuickInks - 1);
            Action quick = Swatches(line, left, 0, QuickInks, apart, Text.QuickInkHelp, delegate { return SignInks; });

            Func<bool> open = delegate { return needed() && _open == InkFold; };
            UIPanel own = AddPart(v, FoldGap, ChoiceHigh, open).Panel;
            _kit.Label(own, "#", 14, false, UiKit.Soft, 0, 0, 12, ChoiceHigh, UIHorizontalAlignment.Left);
            UISlicedSprite edge;
            UITextField hex = _kit.Field(own, 14, 14, 0, 82, ChoiceHigh, 8, out edge);
            hex.maxLength = 7;
            hex.selectOnFocus = true;
            hex.eventTextSubmitted += delegate(UIComponent c, string s)
            {
                int color = Shade.Read(s);
                if (color != Shade.None && color != Pen.Color) { Give(color); E.End(); Remember(color); }
                Refresh();
            };
            Explain(hex, Text.HexHelp);
            const float from = 14f + 82f + 15f, between = (Inner - from - UsedInks * SwatchSize) / (UsedInks - 1);
            Action used = Swatches(own, from, 0, UsedInks, between, Text.RecentHelp, delegate { return S.Recent; });
            UISlider[] sliders = new UISlider[3];
            for (int i = 0; i < 3; i++) sliders[i] = ColorSlider(v, i, open);
            v.Refresh.Add(delegate
            {
                if (Pen.Now < 0) return;
                int color = Pen.Color;
                ink.color = To(color);
                arrow.spriteName = _open == InkFold ? UiKit.Down : UiKit.Next;
                quick();
                if (_open != InkFold) return;
                if (!hex.hasFocus) hex.text = Shade.Write(color);
                used();
                ShowMixer(sliders, color);
            });
            v.Tick += RememberMixed;
        }

        private Number Side(string name, int way)
        {
            return new Number
            {
                Name = name, Help = Text.FieldSizeHelp, Measure = Measure.Length, Way = Number.Ways.Growing, From = 0.02f, To = 100f, Least = 0.001f, Most = 10000f, Step = 0.01f,
                Read = delegate { return Pen.Side(way); }, Write = delegate(float m) { Pen.SetSide(way, m); }, Reach = delegate { return Pen.Picture[way] * Pen.Pixel[way]; }, Grain = delegate { return Pen.Pixel[way]; }
            };
        }

        // Fonts

        private void BuildFonts(View v, Func<bool> needed)
        {
            AddFold(v, FoldGap, FontFold, Text.FontName, Text.FontHelp, delegate { return !Pen.IsText ? "" : _studio.Drawing.Fonts.Has(Pen.FontName) ? Pen.FontName : string.Format(Text.FontIsGone, Pen.FontName); }).Needed = needed;
            Func<bool> open = delegate { return needed() && _open == FontFold; };
            List<string> all = new List<string>(), found = new List<string>();
            bool whole = false;
            Action list = null;
            Search search = AddSearch(v, FoldGap, delegate { if (list != null) list(); }, open);
            Part part = AddPart(v, FoldGap, FontRows * LineHigh, open);
            UIButton[] rows = new UIButton[FontRows];
            Scroller scroller = null;
            Strips samples = null;
            Action fill = delegate
            {
                string sample = Pen.IsText ? Pen.Field.Text ?? "" : "";
                for (int i = 0; i < rows.Length; i++)
                {
                    int at = scroller.First + i;
                    bool there = at < found.Count;
                    samples.Show(i, there ? found[at] + "\n" + Pen.Style + sample : null);
                    if (!(rows[i].isVisible = there)) continue;
                    rows[i].text = _kit.Fit(found[at], 14, false, FontNameWide - 12);
                    UiKit.Choose(rows[i], string.Equals(found[at], Pen.FontName, StringComparison.OrdinalIgnoreCase));
                }
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                rows[i] = ListRow(part.Panel, i, Inner + 8, delegate { Pen.SetFont(found[scroller.First + row]); });
                Explain(rows[i], Text.FontRowHelp);
            }
            // Their own text in each font, so that they do not have to try them one after another.
            samples = new Strips(_kit, part.Panel, FontRows, FontNameWide, 0, Inner - FontNameWide, LineHigh, delegate(int i)
            {
                samples.Write(Pen.Font(found[scroller.First + i]), string.IsNullOrEmpty(Pen.Field.Text) ? Text.FirstText : Pen.Field.Text, Pen.Style, SampleHigh, 0, Inner - FontNameWide, false);
            });
            AddButtons(v, FoldGap, delegate { return open() && _studio.OwnFont != null; }, new string[] { Text.FitLetters }, new string[] { Text.FitLettersHelp }, delegate { _studio.FitLetters(); });
            UILabel no = _kit.Label(part.Panel, Text.NoFonts, 13, false, UiKit.Soft, 0, 0, Inner, LineHigh, UIHorizontalAlignment.Left);
            scroller = new Scroller(_kit, part.Panel, Inner, LineHigh, FontRows, 2, fill);
            Action<bool> show = delegate(bool top)
            {
                no.isVisible = found.Count == 0;
                int many = Mathf.Clamp(found.Count, 1, FontRows);
                part.High = many * LineHigh;
                scroller.Show(found.Count, many, top);
            };
            list = delegate
            {
                string words = search.Words;
                found.Clear();
                foreach (string name in all) if (name.IndexOf(words, StringComparison.OrdinalIgnoreCase) >= 0) found.Add(name);
                show(true);
                Refresh();
            };
            bool was = false;
            v.Refresh.Add(delegate
            {
                bool now = open();
                if (now && !was)
                {
                    whole = _studio.Drawing.Fonts.IsReady;
                    // Files may have come since the last time.
                    all.Clear();
                    all.AddRange(_studio.Drawing.Fonts.Names());
                    all.Sort(StringComparer.OrdinalIgnoreCase);
                    search.Hint.text = UiKit.Airy(string.Format(Text.SearchFonts, Count(all.Count)));
                    was = true;
                    if (search.Field.text.Length > 0) search.Field.text = "";
                    else { found.Clear(); found.AddRange(all); }
                    show(true);
                    scroller.See(found.FindIndex(delegate(string n) { return string.Equals(n, Pen.FontName, StringComparison.OrdinalIgnoreCase); }));
                }
                else if (now) show(false);
                was = now;
            });
            v.Tick += delegate
            {
                // The computer has many fonts, and not all of them are known at once.
                if (was && !whole && _studio.Drawing.Fonts.IsReady) { was = false; Refresh(); }
                scroller.Tick();
                samples.Tick();
            };
        }

        // Signs that are not on the keyboard

        private void BuildSigns(View v, Func<bool> needed)
        {
            AddFold(v, FoldGap, SignsFold, Text.Signs, Text.SignsHelp, Empty).Needed = needed;
            Func<bool> open = delegate { return needed() && _open == SignsFold; };
            int kind = 0;
            UIButton[] kinds = Segments(AddPart(v, FoldGap, ChoiceHigh, delegate { return open() && Pen.Font(Pen.FontName).CanBorrow; }).Panel, 0, Inner, Text.SignKinds, Text.SignKindsHelp, delegate(int i) { kind = i; });
            Part part = AddPart(v, FoldGap, SignRows * SignHigh, open);
            UIPanel table = _kit.Area(part.Panel, 0, 0, Inner, SignRows * SignHigh);
            UISlicedSprite here = _kit.Shape(table, UiKit.Box, UiKit.Chosen, 0, 0, SignHigh, SignHigh);
            here.isVisible = false;
            const float wide = Inner / SignsAcross;
            List<int> signs = new List<int>();
            string made = null;
            Scroller scroller = null;
            Strips strips = null;
            Action fill = delegate
            {
                for (int i = 0; i < SignRows; i++) strips.Show(i, (scroller.First + i) * SignsAcross < signs.Count ? made + (scroller.First + i) : null);
            };
            strips = new Strips(_kit, table, SignRows, 0, 0, Inner, SignHigh, delegate(int i)
            {
                Lettering font = Pen.Font(Pen.FontName);
                for (int k = 0, at = (scroller.First + i) * SignsAcross; k < SignsAcross && at < signs.Count; k++, at++)
                    strips.Write(font, char.ConvertFromUtf32(signs[at]), Pen.Style, SignLetter, k * wide + 1, wide - 2, true);
            });
            scroller = new Scroller(_kit, part.Panel, Inner, SignHigh, SignRows, 2, fill);
            // The sign under the mouse, or -1.
            Func<int> pointed = delegate
            {
                Vector2 m = _kit.MouseIn(table);
                int across = Mathf.FloorToInt(m.x / wide), down = Mathf.FloorToInt(m.y / SignHigh), at = (scroller.First + down) * SignsAcross + across;
                return across >= 0 && across < SignsAcross && down >= 0 && down < SignRows && at < signs.Count ? at : -1;
            };
            bool over = false;
            table.eventMouseEnter += delegate { over = true; };
            table.eventMouseLeave += delegate { over = false; };
            table.eventMouseWheel += delegate { };
            UiKit.OnClick(table, delegate { int at = pointed(); if (at >= 0) PutSign(signs[at]); });
            Explain(table, Text.SignHelp);
            v.Refresh.Add(delegate
            {
                if (!open()) { over = false; return; }
                Lettering font = Pen.Font(Pen.FontName);
                Mark(kinds, kind);
                string now = Pen.FontName + "\n" + Pen.Style + " " + kind + " ";
                bool other = now != made;
                if (other)
                {
                    made = now;
                    signs = Signs.In(kind, font, Pen.Style, _studio.Drawing.Fonts.Signs);
                }
                int count = (signs.Count + SignsAcross - 1) / SignsAcross, many = Mathf.Clamp(count, 1, SignRows);
                part.High = many * SignHigh;
                scroller.Show(count, many, other);
            });
            v.Tick += delegate
            {
                scroller.Tick();
                strips.Tick();
                int at = over && open() ? pointed() : -1;
                if (here.isVisible != at >= 0) here.isVisible = at >= 0;
                if (at < 0) return;
                int row = at / SignsAcross - scroller.First, across = at % SignsAcross;
                _kit.Put(here, across * wide, row * SignHigh, wide, SignHigh);
            };
        }

        /// <summary>Puts a sign where the cursor of the text box is, or where it was. It takes the place of what is marked.</summary>
        private void PutSign(int code)
        {
            string now = Pen.Field.Text ?? "", sign = char.ConvertFromUtf32(code);
            if (_marked != now) _markFrom = _markTo = now.Length;
            Pen.Write(now.Substring(0, _markFrom) + sign + now.Substring(_markTo));
            Write(_markFrom + sign.Length);
        }

        // Where it is

        private void BuildPlace(View v, Func<bool> needed)
        {
            Part one = AddFold(v, FoldGap, PlaceFold, Text.TextPlace, Text.TextPlaceHelp, Empty), other = AddFold(v, FoldGap, PlaceFold, Text.FieldPlace, Text.FieldPlaceHelp, Empty);
            one.Needed = delegate { return needed() && Pen.IsText; };
            other.Needed = delegate { return needed() && !Pen.IsText; };
            Func<bool> open = delegate { return needed() && _open == PlaceFold; }, text = delegate { return needed() && Pen.IsText && _open == PlaceFold; };
            AddRow(v, FoldGap, new Number { Name = Text.LetterWidth, Help = Text.LetterWidthHelp, Unit = " %", Way = Number.Ways.Growing, From = 25f, To = 400f, Least = 5f, Most = 2000f, Step = 1f, Decimals = 0, Read = delegate { return Pen.LetterWide; }, Write = delegate(float p) { Pen.LetterWide = p; }, Usual = delegate { return 100f; } }, text);
            AddRow(v, RowGap, new Number { Name = Text.LetterGap, Help = Text.LetterGapHelp, From = 0f, To = 30f, Least = 0f, Most = 500f, Step = 1f, Decimals = 0, Read = delegate { return Pen.Spacing; }, Write = delegate(float n) { Pen.Spacing = n; }, Usual = delegate { return Pen.Font(Pen.FontName).Spacing; } }, text);
            AddRow(v, FoldGap, Place(Text.FromLeft, 0), open);
            AddRow(v, RowGap, Place(Text.FromTop, 1), open);
            AddButtons(v, FoldGap, open, new string[] { Text.CenterAcross, Text.CenterUp }, new string[] { Text.CenterHelp, Text.CenterHelp }, delegate { Pen.Middle(true); }, delegate { Pen.Middle(false); });
        }

        private Number Place(string name, int way)
        {
            return new Number
            {
                Name = name, Help = Text.FromSideHelp, Measure = Measure.Length, From = 0f, To = 100f, Step = 0.01f,
                Read = delegate { return Pen.Place(way); }, Write = delegate(float m) { Pen.SetPlace(way, m); }, Reach = delegate { return Pen.Picture[way] * Pen.Pixel[way]; }, Grain = delegate { return Pen.Pixel[way]; }
            };
        }

        // Everything that is on the picture

        /// <summary>All texts and fields, with the uppermost first. It is folded out by itself as long as none is chosen.</summary>
        private void BuildList(View v, Func<bool> any, Func<bool> none)
        {
            AddFold(v, FoldGap, ListFold, Text.AllTexts, Text.AllTextsHelp, delegate { return Count(Pen.All.Count); }).Needed = any;
            Title(v, Between, Text.AllTexts, delegate { return none() && Pen.All.Count > 0; });
            Part part = AddPart(v, CardGap, FieldRows * LineHigh, delegate { return none() && Pen.All.Count > 0 || any() && _open == ListFold; });
            UIButton[] rows = new UIButton[FieldRows], raise = new UIButton[FieldRows], lower = new UIButton[FieldRows];
            UISlicedSprite[] inks = new UISlicedSprite[FieldRows], edges = new UISlicedSprite[FieldRows];
            Scroller scroller = null;
            Action fill = delegate
            {
                IList<StoredField> all = Pen.All;
                for (int i = 0; i < rows.Length; i++)
                {
                    int at = all.Count - 1 - scroller.First - i;
                    bool there = at >= 0, now = there && at == Pen.Now;
                    rows[i].isVisible = inks[i].isVisible = edges[i].isVisible = there;
                    raise[i].isVisible = now && at < all.Count - 1;
                    lower[i].isVisible = now && at > 0;
                    if (!there) continue;
                    StoredField f = all[at];
                    bool words = f.Kind != StoredField.Rectangle;
                    rows[i].text = !words ? Text.FieldRow : string.IsNullOrEmpty(f.Text) ? Text.EmptyRow : _kit.Fit(f.Text, 14, false, Inner - 24 - 60);
                    UiKit.Choose(rows[i], now);
                    UiKit.Ink(rows[i], words ? UiKit.Light : UiKit.Soft);
                    inks[i].color = f.Color == null ? (Color32)UiKit.Light : To(Shade.Of(f.Color));
                }
            };
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                rows[i] = ListRow(part.Panel, i, Inner + 8, delegate { Pen.Choose(Pen.All.Count - 1 - scroller.First - row); });
                _kit.Inset(rows[i], 8 + 24, 8);
                inks[i] = _kit.Shape(rows[i], UiKit.Box, UiKit.Light, 9, (LineHigh - 14) / 2f, 14, 14);
                edges[i] = _kit.Shape(rows[i], UiKit.Thin, UiKit.Line, 9, (LineHigh - 14) / 2f, 14, 14);
                raise[i] = _kit.IconButton(part.Panel, UiKit.Up, Inner - 2 * UiKit.IconSize - 2, i * LineHigh + 1, delegate { Pen.Reorder(Pen.Now + 1); });
                lower[i] = _kit.IconButton(part.Panel, UiKit.Down, Inner - UiKit.IconSize, i * LineHigh + 1, delegate { Pen.Reorder(Pen.Now - 1); });
                Explain(rows[i], Text.TextRowHelp);
                Explain(raise[i], Text.RaiseText);
                Explain(lower[i], Text.LowerText);
            }
            scroller = new Scroller(_kit, part.Panel, Inner, LineHigh, FieldRows, 1, fill);
            int seen = -1;
            v.Refresh.Add(delegate
            {
                int count = Pen.All.Count, many = Math.Min(FieldRows, count);
                if (many == 0) return;
                part.High = many * LineHigh;
                scroller.Show(count, many, false);
                // The one that is chosen comes into sight, and then the player can scroll away from it.
                if (Pen.Now >= 0 && Pen.Version != seen) scroller.See(count - 1 - Pen.Now);
                seen = Pen.Version;
            });
            v.Tick += scroller.Tick;
        }
    }
}
