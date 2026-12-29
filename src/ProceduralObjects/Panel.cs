using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// The panel. It shows what is chosen and changes it through the <see cref="Editor"/>. This part of it is what lies around the pages: the
    /// frame, the card with the chosen object, the tools, the help at the bottom, and moving it.
    /// </summary>
    public sealed partial class Panel
    {
        public const string RootName = "CS1_ProceduralObjects_Panel";
        private const float Width = 372, Pad = 20, Inner = Width - 2 * Pad, HeaderHigh = 50, CardHigh = 56, ToolHigh = 52, FootHigh = 98, HelpHigh = 51, Between = 12;
        /// <summary>The places on the sheet with small pictures: the card, three bands of color, and the pictures to choose from.</summary>
        private const int CardCell = 0, BandCell = 1, GridCell = 4, FadeCell = GridCell + GridRows * PictureGrid.Columns;
        private const float FadeTime = 0.12f, RepeatAfter = 0.4f, RepeatEvery = 0.06f, WheelTime = 0.7f, ShadowDark = 0.66f, ToolSize = 11;

        private static readonly string[] ToolIcons = { UiKit.MoveIcon, UiKit.TurnIcon, UiKit.SizeIcon, UiKit.PictureIcon, UiKit.ColorIcon, UiKit.TextIcon, UiKit.OthersIcon };

        private readonly Studio _studio;
        private readonly UiKit _kit;
        private readonly UIPanel _root;
        private readonly UISlicedSprite _shadow, _sheet;
        private readonly Vector2 _screen = UiKit.ScreenSize;

        // Around the page
        private UIButton _undo, _redo;
        private UIButton _copy, _delete;
        private UIPanel _card, _footer;
        private UISprite _cardPicture;
        private UISlicedSprite _cardIcon, _cardEdge;
        private UILabel _cardName, _cardAbout, _help;
        private readonly Tile[] _tools = new Tile[ToolIcons.Length];
        private UISlicedSprite _toolRule;
        private readonly Hint[] _hints = new Hint[3];

        // The pages
        private View _start, _building;
        private readonly View[] _pages = new View[ToolIcons.Length + 1];
        private View _view;
        private float _height;

        // Help
        /// <summary>The help for what the mouse points at, or null.</summary>
        private Func<string> _pointed;
        /// <summary>The key that does the same as what the mouse points at, or null.</summary>
        private Command? _pointedKey;
        /// <summary>What the studio has told the player. It counts for more than what the mouse points at, until the mouse points at something else.</summary>
        private string _told;
        private bool _isNew;

        // Changes that are going on
        private int _seen = -1, _penSeen = -1;
        private bool _filling, _changing;
        private float _changingUntil;
        private Number _step;
        private int _stepDirection;
        private float _stepAt, _opacity = 1f;

        // Typing a number
        private UITextField _typing;
        private Number _typed;

        // Moving the panel
        private bool _held;
        private Vector3 _dragFrom;
        private Vector2 _dragStart;

        private Settings S { get { return _studio.Settings; } }
        private Editor E { get { return _studio.Editor; } }

        /// <summary>Which tool is chosen. It stays from one object to the next.</summary>
        public Page Page { get; private set; }
        /// <summary>The help to show when the mouse is over the city, or null.</summary>
        public string Hovered
        {
            get { return _hovered; }
            set
            {
                if (_hovered == value) return;
                _hovered = value;
                ShowHelp();
            }
        }
        private string _hovered;
        public MouseAt MouseAt
        {
            get { return _mouseAt; }
            set
            {
                if (_mouseAt == value) return;
                _mouseAt = value;
                ShowKeys();
            }
        }
        private MouseAt _mouseAt;

        public Panel(Studio studio)
        {
            _studio = studio;
            Page = Allowed(Page.Move);
            _kit = UiKit.Shared;
            _root = _kit.Root<UIPanel>(RootName, Width, HeaderHigh + FootHigh);
            _root.canFocus = true;
            _root.isVisible = false;
            _root.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); };
            _root.eventMouseDown += delegate { _studio.Say(null); };
            _root.eventKeyDown += OnKey;
            _shadow = _kit.Shape(_root, UiKit.Shadow, new Color(0f, 0f, 0f, ShadowDark), 0, 0, Width, HeaderHigh);
            _sheet = _kit.Shape(_root, UiKit.Sheet, UiKit.Ground, 0, 0, Width, HeaderHigh);
            BuildHeader();
            BuildCard();
            BuildTools();
            _start = MakeView(delegate { return Text.StartHelp; }, BuildStart);
            _measure = MakeView(delegate { return Text.MeasuringHelp; }, BuildMeasure);
            _building = MakeView(delegate { return Text.BuildingHelp; }, BuildBuilding);
            _outline = MakeView(delegate { return Text.OutlineHelp; }, BuildOutline);
            _pages[(int)Page.Move] = MakeView(delegate { return Text.MoveHelp; }, BuildMove);
            _pages[(int)Page.Turn] = MakeView(delegate { return Text.TurnHelp; }, BuildTurn);
            _pages[(int)Page.Size] = MakeView(delegate { return Shaper.IsCage ? Text.CageHelp : Shaper.IsOn ? Text.CornersHelp : _locked != null && _locked.isVisible ? "" : Text.SizeHelp; }, BuildSize);
            _pages[(int)Page.Picture] = MakeView(delegate { return Text.PictureHelp; }, BuildPicture);
            _pages[(int)Page.Color] = MakeView(delegate { return Text.ColorHelp; }, BuildColor);
            _pages[(int)Page.Text] = MakeView(delegate { return Text.TextHelp; }, BuildText);
            _pages[(int)Page.More] = MakeView(delegate { return Text.MoreHelp; }, BuildMore);
            _pages[(int)Page.Chosen] = MakeView(delegate { return Text.ChosenHelp; }, BuildChosen);
            BuildFooter();
            BuildTyping();
            BuildNaming();
            _beside = MakeTag("Beside");
            Letter = -1;
            _root.gameObject.SetActive(false);
        }

        // Around the page

        private void BuildHeader()
        {
            UIPanel header = _kit.Area(_root, 0, 0, Width, HeaderHigh);
            header.eventMouseDown += delegate
            {
                // The game tells about every button of the mouse.
                if (!Input.GetMouseButton(0)) return;
                _root.BringToFront();
                _held = true;
                _dragFrom = Input.mousePosition;
                _dragStart = PlaceOf(_root);
            };
            Explain(header, Text.DragHelp);
            _kit.Label(header, Text.Title, 16, true, UiKit.Light, Pad, 13, 200, 24, UIHorizontalAlignment.Left);
            _undo = _kit.IconButton(_root, UiKit.Undo, 272, 13, _studio.Undo);
            Explain(_undo, delegate { return E == null || E.CanUndo == null ? Text.NothingToUndo : string.Format(Text.UndoHelp, E.CanUndo); }, Command.Undo);
            _redo = _kit.IconButton(_root, UiKit.Redo, 299, 13, _studio.Redo);
            Explain(_redo, delegate { return E == null || E.CanRedo == null ? Text.NothingToRedo : string.Format(Text.RedoHelp, E.CanRedo); }, Command.Redo);
            Explain(_kit.IconButton(_root, UiKit.Close, 333, 13, _studio.Toggle), Text.CloseHelp, Command.Open);
        }

        /// <summary>What is chosen, with a picture and its size.</summary>
        private void BuildCard()
        {
            _card = _kit.Area(_root, Pad, HeaderHigh, Inner, CardHigh);
            _kit.Shape(_card, UiKit.Box, UiKit.Raise, 0, 0, Inner, CardHigh);
            _kit.Shape(_card, UiKit.Box, UiKit.Chosen, 0, 0, CardHigh, CardHigh);
            _cardIcon = _kit.Shape(_card, UiKit.Cube, UiKit.Soft, 6, 6, UiKit.LargeIcon, UiKit.LargeIcon);
            _cardPicture = _kit.Cells.Sprite(_card, CardCell, 3, 3, CardHigh - 6, CardHigh - 6);
            _cardName = _kit.Label(_card, "", 14, false, UiKit.Light, CardHigh + 12, 8, Inner - CardHigh - 76, 20, UIHorizontalAlignment.Left);
            _cardAbout = _kit.Label(_card, "", 12, false, UiKit.Soft, CardHigh + 12, 29, Inner - CardHigh - 76, 18, UIHorizontalAlignment.Left);
            // It is a button too: behind it is the page with everything that is chosen.
            _cardEdge = _kit.Shape(_card, UiKit.Thin, UiKit.Soft, 0, 0, Inner, CardHigh);
            _cardEdge.isVisible = false;
            UiKit.OnClick(_card, delegate { if (!E.IsFixed) Show(Page == Page.Chosen ? _before : Page.Chosen); });
            _card.eventMouseEnter += delegate { _overCard = true; ShowEdge(); };
            _card.eventMouseLeave += delegate { _overCard = false; ShowEdge(); };
            Explain(_card, delegate { return E == null || E.IsFixed ? null : Page == Page.Chosen ? Text.CardBackHelp : Text.CardHelp; }, null);
            Explain(_copy = _kit.IconButton(_card, UiKit.Copy, Inner - 60, 16, _studio.Copy), Text.CopyHelp, Command.Beside);
            Explain(_delete = _kit.IconButton(_card, UiKit.Delete, Inner - 32, 16, _studio.AskDelete), Text.DeleteHelp, Command.Delete);
        }

        private bool _overCard;
        /// <summary>The tool that was chosen before the page with what is chosen was opened.</summary>
        private Page _before;

        private void ShowEdge()
        {
            bool open = E != null && !E.IsFixed && Page == Page.Chosen;
            _cardEdge.isVisible = open || _overCard && E != null && !E.IsFixed;
            _cardEdge.color = open ? UiKit.Accent : UiKit.Soft;
        }

        /// <summary>Whether a tool is on the panel. The player can turn those off that are never used.</summary>
        private bool Has(Page page) { return S.Has((Function)page); }

        /// <summary>The page that is asked for, or the first one that is not turned off. Without any there is only the one behind the card.</summary>
        private Page Allowed(Page page)
        {
            if (page == Page.Chosen || Has(page)) return page;
            for (Page p = Page.Move; p < Page.Chosen; p++) if (Has(p)) return p;
            return Page.Chosen;
        }

        private bool HasTools { get { return Allowed(Page.Move) != Page.Chosen; } }

        private void BuildTools()
        {
            for (int i = 0; i < _tools.Length; i++)
            {
                Page page = (Page)i;
                Tile t = _tools[i] = StartTile(_root, 0, 0, 50, ToolHigh, delegate { Show(page); });
                t.Icon = _kit.Shape(t.Button, ToolIcons[i], UiKit.Soft, 0, 6, UiKit.IconSize, UiKit.IconSize);
                t.Name = _kit.Label(t.Button, Text.Tools[i], ToolSize, false, UiKit.Soft, 0, 31, 50, 16, UIHorizontalAlignment.Center);
                Explain(t.Button, Text.ToolHelp[i], Command.Move + i);
            }
            _toolRule = _kit.Rule(_root, Pad, HeaderHigh + CardHigh + ToolHigh + 16, Inner);
            // They share the room, with the same space around every name.
            const float gap = 2;
            float around = Inner + gap, left = Pad;
            int shown = 0;
            for (int i = 0; i < _tools.Length; i++) if (Has((Page)i)) { around -= gap + _kit.Measure(Text.Tools[i], ToolSize, false); shown++; }
            around /= Math.Max(1, shown);
            for (int i = 0; i < _tools.Length; i++)
            {
                if (!Has((Page)i)) continue;
                float wide = _kit.Measure(Text.Tools[i], ToolSize, false) + around;
                _kit.Put(_tools[i].Button, left, HeaderHigh + CardHigh + 8, wide, ToolHigh);
                _kit.Put(_tools[i].Icon, (wide - UiKit.IconSize) / 2f, 6, UiKit.IconSize, UiKit.IconSize);
                _kit.PutText(_tools[i].Name, 0, 31, wide, 16);
                left += wide + gap;
            }
        }

        private void BuildFooter()
        {
            _footer = _kit.Area(_root, Pad, 0, Inner, FootHigh);
            _kit.Rule(_footer, 0, 0, Inner);
            _help = _kit.Label(_footer, "", 12, false, UiKit.Soft, 0, 10, Inner, HelpHigh, UIHorizontalAlignment.Left);
            for (int i = 0; i < _hints.Length; i++)
            {
                Hint h = _hints[i] = new Hint();
                h.Cap = _kit.Shape(_footer, UiKit.Thin, UiKit.Line, 0, 67, 30, 16);
                h.Key = _kit.Label(h.Cap, "", 10, false, UiKit.Soft, 0, 0, 30, 16, UIHorizontalAlignment.Center);
                h.Does = _kit.Label(_footer, "", 11, false, Quiet, 0, 67, 10, 16, UIHorizontalAlignment.Left);
            }
        }

        private static readonly Color32 Quiet = new Color32(142, 142, 142, 255);

        /// <summary>What the keys do together with the mouse.</summary>
        /// <param name="words">A key and what it does, in turn.</param>
        private void ShowHints(params string[] words)
        {
            float x = 0;
            for (int i = 0; i < _hints.Length; i++)
            {
                Hint h = _hints[i];
                bool used = i * 2 < words.Length;
                h.Cap.isVisible = h.Does.isVisible = used;
                if (!used) continue;
                if (h.At == x && h.Key.text == words[i * 2] && h.Does.text == words[i * 2 + 1]) { x = h.End; continue; }
                h.At = x;
                float cap = _kit.Measure(words[i * 2], 10, false) + 10, wide = _kit.Measure(words[i * 2 + 1], 11, false) + 1;
                h.Key.text = words[i * 2];
                h.Does.text = words[i * 2 + 1];
                _kit.Put(h.Cap, x, 67, cap, 16);
                _kit.PutText(h.Key, 0, 0, cap, 16);
                _kit.PutText(h.Does, x + cap + 5, 67, wide, 16);
                h.End = x += cap + 5 + wide + 12;
            }
        }

        // Help at the bottom

        private void Explain(UIComponent c, string text) { Explain(c, delegate { return text; }, null); }
        private void Explain(UIComponent c, string text, Command? key) { Explain(c, delegate { return text; }, key); }

        /// <param name="key">What does the same, or null. Its key is shown below the help.</param>
        private void Explain(UIComponent c, Func<string> text, Command? key)
        {
            // A part inside another one gets the event first and uses it up, so its own help wins.
            c.eventMouseEnter += delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); Point(text, key); };
            c.eventMouseLeave += delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); Point(null, null); };
        }

        private void Point(Func<string> text, Command? key)
        {
            _pointed = text;
            if (text != null) _isNew = false;
            if (_pointedKey != key) { _pointedKey = key; ShowKeys(); }
            ShowHelp();
        }

        /// <summary>What it says now. The label can have it a little different.</summary>
        private string _helps;

        public void ShowHelp()
        {
            if (_view == null) return;
            bool tell = _told != null && (_pointed == null || _isNew);
            string text = (tell ? _told : _pointed != null ? _pointed() : Hovered) ?? _view.Help();
            if (_helps != text) { _helps = text; _help.text = UiKit.Airy(text); }
            _help.textColor = tell ? UiKit.Accent : UiKit.Soft;
        }

        /// <summary>The lines at the bottom. When the player does without them, they still come up when there is something to tell.</summary>
        private bool HasFoot { get { return S.ShowHelp || _told != null; } }

        // Showing

        public bool IsOpen { get { return _root.isVisible; } }
        /// <summary>True when the player has chosen another resolution. Everything in the panel is drawn for one size.</summary>
        public bool Outdated { get { return _kit.Outdated || _kit.Atlas == null || _screen != UiKit.ScreenSize; } }

        public void Destroy()
        {
            // Unity removes it at the end of the frame, and a new panel can be there before that.
            _root.isVisible = _beside.Root.isVisible = false;
            HideTags();
            if (_canvas != null) _canvas.Close();
            UnityEngine.Object.Destroy(_root.gameObject);
            UnityEngine.Object.Destroy(_beside.Root.gameObject);
            foreach (Tag t in _tags) UnityEngine.Object.Destroy(t.Root.gameObject);
        }

        public void Open(bool open)
        {
            _step = null;
            if (!open)
            {
                StopTyping();
                _root.Unfocus();
                _root.isVisible = _beside.Root.isVisible = false;
                HideTags();
                if (_view != null) Put(_view, false);
                _view = null;
                // Nothing of it costs any time until it is opened again.
                _root.gameObject.SetActive(false);
                return;
            }
            _root.gameObject.SetActive(true);
            _root.isVisible = true;
            _root.BringToFront();
            _root.opacity = _opacity = 0f;
            Refresh();
        }

        public void Show(Page page)
        {
            page = Allowed(page);
            if (page == Page.Chosen && Page != Page.Chosen) _before = Page;
            Page = page;
            Refresh();
            _studio.PageChanged();
        }

        /// <summary>Every frame. Does nothing while the panel is closed.</summary>
        public void Tick()
        {
            if (!_root.isVisible) return;
            Drag();
            UiKit.Settle(_root);
            // Escape and Ctrl + Z only come here while the panel has the focus. A click in the city takes it away, and a click on a button
            // somewhere else gives it to that button, which has no use for it.
            UIComponent focus = UIView.activeComponent;
            if ((focus == null || focus is UIButton && !UIView.ContainsFocus(_root)) && !UIView.HasModalInput()) _root.Focus();
            if (_opacity < 1f) _root.opacity = _opacity = Mathf.Min(1f, _opacity + Time.unscaledDeltaTime / FadeTime);
            RepeatStep();
            if (_changing && _step == null && !Input.GetMouseButton(0) && Time.realtimeSinceStartup > _changingUntil)
            {
                _changing = false;
                E.End();
            }
            if (_view != null && _view.Tick != null) _view.Tick();
            if (_told != _studio.Message)
            {
                _told = _studio.Message;
                _isNew = true;
                Refresh();
            }
            if (E != null && (E.Version != _seen || Pen.Version != _penSeen || Shaper.Version != _shapeSeen)) Refresh();
            ShowBeside(_studio.Dragged);
        }

        /// <summary>Shows everything as it is now.</summary>
        public void Refresh()
        {
            if (!_root.isVisible) return;
            Editor e = E;
            _seen = e == null ? 0 : e.Version;
            _penSeen = Pen.Version;
            _shapeSeen = Shaper.Version;
            bool chosen = e != null && e.Main != null, free = chosen && !e.IsFixed, measures = !chosen && _studio.Ruler != null, draws = free && _studio.Outline != null;
            if (!measures) HideTags();
            // The next thing begins with the tool that was used last.
            if (!free && Page == Page.Chosen) Page = Allowed(_before);
            View now = draws ? _outline : free ? _pages[(int)Page] : chosen ? _building : measures ? _measure : _start;
            if (now != _view)
            {
                StopTyping();
                if (_view == _pages[(int)Page.Text]) { StopWriting(); _canvas.Rest(); }
                if (_view != null) Put(_view, false);
                Put(now, true);
                _view = now;
                _pointed = null;
                _pointedKey = null;
                if (now.Opened != null) now.Opened();
            }
            _undo.isEnabled = draws || e != null && e.CanUndo != null;
            _redo.isEnabled = !draws && e != null && e.CanRedo != null;
            _undo.opacity = _undo.isEnabled ? 1f : 0.35f;
            _redo.opacity = _redo.isEnabled ? 1f : 0.35f;
            _card.isVisible = chosen;
            _copy.isVisible = _delete.isVisible = free && !draws;
            bool tools = _toolRule.isVisible = free && HasTools && !draws;
            for (int i = 0; i < _tools.Length; i++)
            {
                _tools[i].Button.isVisible = free && Has((Page)i) && !draws;
                _tools[i].Choose(i == (int)Page);
            }
            if (chosen) ShowCard();
            ShowEdge();
            foreach (Action show in _view.Refresh) show();
            Arrange(tools ? HeaderHigh + CardHigh + ToolHigh + 16 + Between : chosen ? HeaderHigh + CardHigh + Between : HeaderHigh);
            ShowKeys();
            ShowHelp();
        }

        /// <summary>What the keys do now, together with the mouse.</summary>
        private void ShowKeys()
        {
            bool chosen = E != null && E.Main != null;
            string same = _pointedKey == null ? null : _studio.Keys.Name(_pointedKey.Value), put = _studio.Keys.Name(Command.Put), open = _studio.Keys.Name(Command.Open), make = _studio.Keys.Name(Command.Make);
            if (same != null) ShowHints(same, Text.KeyDoesSame);
            else if (_view == _outline) ShowHints(Text.KeyEnter, Text.EnterDone, Text.KeyRight, Text.RightBack, Text.KeyShift, Text.ShiftDoes);
            else if (_view == _measure) ShowHints(Text.KeyCtrl, Text.CtrlMeasure, Text.KeyAlt, Text.AltMeasure, Text.KeyRight, Text.RightMeasure);
            else if (_mouseAt == MouseAt.House) ShowHints(Text.KeyCtrl, Text.CtrlHouse);
            else if (chosen && !E.IsFixed)
            {
                if (_mouseAt == MouseAt.Field || _view == _pages[(int)Page.Text] && _canvas.Help != null) ShowHints(Text.KeyCtrl, Text.CtrlChosen, Text.KeyShift, Text.ShiftStraight, Text.KeyAlt, Text.AltFreely);
                else if (_mouseAt == MouseAt.Moved) ShowHints(Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltThing, Text.KeyRight, Text.RightDoes);
                else if (_mouseAt == MouseAt.Corner || _mouseAt == MouseAt.Wall)
                {
                    if (_hovered == Text.Dragging && _mouseAt == MouseAt.Corner)
                    {
                        if (Shaper.IsFlat) ShowHints(Text.KeyCtrl, Text.CtrlFreely, Text.KeyShift, Text.ShiftDoes);
                        else ShowHints(Text.KeyCtrl, Text.CtrlFreely, Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltCorner);
                    }
                    else if (Shaper.IsFlat) ShowHints(Text.KeyCtrl, Text.CtrlOther, Text.KeyShift, Text.ShiftDoes);
                    else ShowHints(Text.KeyCtrl, Text.CtrlOther, Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, _mouseAt == MouseAt.Corner ? Text.AltCorner : Text.AltWall);
                }
                else if (Shaper.IsOn && _mouseAt == MouseAt.Nothing) ShowHints(Text.KeyCtrl, Text.CtrlOther, Text.KeyDrag, Text.DragCornerFrame);
                else if (_mouseAt == MouseAt.Stop) ShowHints(Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltThing);
                else if (_mouseAt == MouseAt.End) ShowHints(Text.KeyDrag, Text.DragEnd);
                else if (_mouseAt == MouseAt.Side) ShowHints(Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltHandle);
                else if (_mouseAt == MouseAt.Handle) ShowHints(Text.KeyCtrl, Text.CtrlChosen, Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltHandle);
                else ShowHints(Text.KeyCtrl, _mouseAt == MouseAt.Chosen ? Text.CtrlChosen : Text.CtrlOther, Text.KeyShift, Text.ShiftDoes, Text.KeyAlt, Text.AltThing);
            }
            else if (_studio.HasClip && put != null) ShowHints(put, Text.KeyPasteDoes);
            else if (!chosen && S.Has(Function.Make) && (make != null || open != null)) ShowHints(make ?? open, Text.KeyMakeDoes);
            else ShowHints();
        }

        private void ShowCard()
        {
            StoredObject main = E.Main;
            int n = E.Chosen.Count;
            string name = n == 1 ? _studio.NameOf(main) : MissingList.Objects(n);
            _cardName.text = _kit.Fit(name, 14, false, _cardName.width / _kit.Scale);
            string about;
            if (n == 1)
            {
                Vector3 size = BoxOf(main).size;
                about = IsDecal ? Units.Size(size.x, size.z) : Units.Size(size.x, size.y, size.z);
            }
            else about = Kinds();
            _cardAbout.text = _kit.Fit(about, 12, false, _cardAbout.width / _kit.Scale);
            Pixels small = _studio.PictureOf(main);
            _cardPicture.isVisible = small != null;
            _cardIcon.isVisible = small == null;
            if (small != null) _kit.Cells.Show(CardCell, small, 0f);
        }

        /// <summary>The names of what is chosen, or the first two of them.</summary>
        private string Kinds()
        {
            List<Studio.Bunch> all = _studio.Bunches;
            string first = all.Count == 1 ? all[0].Name : all[0].Name + ", " + all[1].Name;
            return all.Count <= 2 ? first : string.Format(Text.ManyAssets, first, all.Count - 2);
        }

        private Bounds BoxOf(StoredObject o)
        {
            return _studio.Drawing.BoxOf(o);
        }

        /// <summary>Puts the needed parts below each other, and makes the panel as tall as they are.</summary>
        private void Arrange(float top)
        {
            float y = 0f;
            foreach (Part p in _view.Parts)
            {
                // A line between two parts has nothing to do at the top.
                bool needed = (p.Needed == null || p.Needed()) && !(p.IsRule && y == 0f);
                p.Panel.isVisible = needed;
                if (!needed) continue;
                if (y > 0f) y += p.Gap;
                _kit.Put(p.Panel, Pad, y, Inner, p.High);
                y += p.High;
            }
            bool foot = _footer.isVisible = HasFoot;
            float high = top + y + (foot ? 12 + FootHigh : Pad);
            _kit.Put(_view.Panel, 0, top, Width, y);
            if (high == _height) return;
            _height = high;
            _root.size = new Vector2(_root.width, Mathf.Round(high * _kit.Scale));
            _kit.Put(_sheet, 0, 0, Width, high);
            const float around = UiKit.ShadowSize;
            _kit.Put(_shadow, -around, 8 - around, Width + 2 * around, high + 2 * around);
            _kit.Put(_footer, Pad, high - FootHigh, Inner, FootHigh);
            Place(false);
        }

        // Places on the screen

        private static Vector2 PlaceOf(UIComponent c) { return new Vector2(c.relativePosition.x, c.relativePosition.y); }

        private void Place(bool moved)
        {
            Vector2 screen = UIView.GetAView().GetScreenResolution();
            _kit.Move(_root, moved ? PlaceOf(_root) : S.HasPosition ? new Vector2(S.PanelX, S.PanelY) : new Vector2(20, 70), screen);
        }

        private void Drag()
        {
            if (!_held) return;
            Vector2 screen = UIView.GetAView().GetScreenResolution(), pixels = UiKit.ScreenSize;
            Vector3 moved = Input.mousePosition - _dragFrom;
            _kit.Move(_root, _dragStart + new Vector2(moved.x * screen.x / pixels.x, -moved.y * screen.y / pixels.y), screen);
            if (Input.GetMouseButton(0)) return;
            _held = false;
            if (moved == Vector3.zero) return;
            S.HasPosition = true;
            S.PanelX = _root.relativePosition.x;
            S.PanelY = _root.relativePosition.y;
            _studio.SaveSoon();
        }

        // Keys

        private void OnKey(UIComponent c, UIKeyEventParameter e)
        {
            if (e.used) return;
            UITextField writing = UIView.activeComponent as UITextField;
            if (e.keycode == KeyCode.Escape)
            {
                e.Use();
                if (writing != null) _root.Focus(); else _studio.Escape();
                return;
            }
            Press pressed = new Press(e.keycode, e.control, e.shift, e.alt);
            if (writing == null ? _studio.Do(pressed) : writing == _words && TakesBack(pressed)) e.Use();
        }

        /// <summary>
        /// Moves what is chosen in small steps. On the page Turn it is turned, and on the page Size it gets larger and smaller.
        /// </summary>
        /// <param name="which">Left, right, down, up, nearer or farther away, counted from 0.</param>
        /// <param name="large">Takes larger steps.</param>
        /// <param name="small">Takes smaller ones.</param>
        /// <returns>False when there is nothing to do.</returns>
        public bool Step(int which, bool large, bool small)
        {
            if (E == null || E.Main == null || E.IsFixed) return false;
            // To the right, up, and away from the player. Each has its opposite before it.
            int axis = which / 2;
            float to = which % 2 == 0 ? -1f : 1f;
            With(_root);
            if (Shaper.IsOn) { if (!StepCorners(axis, to, large, small)) return false; }
            else if (Page == Page.Turn) TurnBy(axis == 0 ? 1 : axis == 1 ? 2 : 0, to * (large ? 15f : small ? 0.1f : 1f));
            else if (Page == Page.Size) _studio.Grow(_studio.Grown * Mathf.Pow(large ? 1.1f : small ? 1.001f : 1.01f, to));
            else if (!Has(Page.Move)) return false;
            else _studio.Nudge(Handles.Way(axis) * to, large ? 1f : small ? 0.01f : 0.1f);
            GoesOn(_root);
            return true;
        }

        /// <summary>Several changes with the same key are one step to take back.</summary>
        private void GoesOn(object by)
        {
            _by = by;
            _changing = true;
            _changingUntil = Time.realtimeSinceStartup + WheelTime;
        }
    }
}
