using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// The part of a window that moves it. The game's own one moves a window in units of the game's interface, and when it is let go it moves
    /// everything in the window to them too. On most screens they are not whole pixels, and then neither lines nor text are sharp.
    /// </summary>
    public class Grip : UIDragHandle
    {
        public Action Dropped;
        private Vector3 _mouse, _from;

        protected override void OnMouseDown(UIMouseEventParameter p)
        {
            base.OnMouseDown(p);
            _mouse = Input.mousePosition;
            _from = target.transform.position;
        }

        protected override void OnMouseMove(UIMouseEventParameter p)
        {
            p.Use();
            if ((p.buttons & UIMouseButton.Left) == 0) return;
            // The mouse is always on a whole pixel, so the window stays on them.
            Camera camera = GetUIView().uiCamera;
            target.transform.position = _from + camera.ScreenToWorldPoint(Input.mousePosition) - camera.ScreenToWorldPoint(_mouse);
        }

        protected override void OnMouseUp(UIMouseEventParameter p) { p.Use(); Dropped(); }
    }

    /// <summary>What a <see cref="Dialog"/> says.</summary>
    public class Message
    {
        public sealed class Item
        {
            public string Name, About, Button, Help;
            public Action Click;
        }

        public string Title, Words;
        /// <summary>How many rows there are in the list, and what is in each. A row is only asked for when it can be seen.</summary>
        public int Rows;
        public Func<int, Item> Row;
        /// <summary>The button to the left, or null.</summary>
        public string Other, OtherHelp;
        public Action DoOther;
        /// <summary>When it is a question, what the button that does it says. The other one is Cancel, and nothing else can be used until one of them is clicked.</summary>
        public string Yes;
        public Action DoYes;
    }

    /// <summary>A window in the middle of the screen that tells the player something, with a list if there is one.</summary>
    public sealed class Dialog
    {
        public const string RootName = "CS1_ProceduralObjects_Dialog";
        private const float Width = 460, Pad = 20, Inner = Width - 2 * Pad, HeaderHigh = 50, WordSize = 13, RowHigh = 48, ButtonHigh = 30, ButtonWide = 88;
        private const int MostRows = 7;

        /// <summary>One line of the list on the screen.</summary>
        private sealed class Line
        {
            public UIPanel Panel;
            public UILabel Name, About;
            public UIButton Button;
            public Action Click;
        }

        private readonly Message _message;
        private readonly Action _closed;
        private readonly UiKit _kit;
        private readonly UIPanel _root;
        private readonly Line[] _lines;
        private readonly Scroller _scroller;

        /// <param name="closed">Called when the player closes the window.</param>
        public Dialog(Message message, Action closed)
        {
            _message = message;
            _closed = closed;
            _kit = UiKit.Shared;
            int rows = Math.Min(message.Rows, MostRows);
            string said = _kit.Breakable(message.Words, WordSize, Inner);
            float words = Mathf.Ceil(_kit.MeasureHigh(said, WordSize, Inner)) + 4f, list = HeaderHigh + words + 14f, foot = rows == 0 ? HeaderHigh + words + 10f : list + rows * RowHigh + 14f, high = foot + ButtonHigh + Pad;
            _root = _kit.Root<UIPanel>(RootName, Width, high);
            _root.canFocus = true;
            _root.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); };
            _root.eventKeyDown += delegate(UIComponent c, UIKeyEventParameter e)
            {
                if (e.keycode != KeyCode.Escape && e.keycode != KeyCode.Return) return;
                e.Use();
                if (e.keycode == KeyCode.Return && message.Yes != null) Agree(); else _closed();
            };
            const float around = UiKit.ShadowSize;
            _kit.Shape(_root, UiKit.Shadow, new Color(0f, 0f, 0f, 0.66f), -around, 8 - around, Width + 2 * around, high + 2 * around);
            _kit.Shape(_root, UiKit.Sheet, UiKit.Ground, 0, 0, Width, high);

            UIPanel header = _kit.Area(_root, 0, 0, Width, HeaderHigh);
            Grip grip = UiKit.Add<Grip>(header);
            grip.target = _root;
            // The game would measure the window in the wrong pixels, so the edges of the screen are checked when it is let go.
            grip.constrainToScreen = false;
            grip.Dropped = delegate { _kit.Move(_root, _root.relativePosition, UIView.GetAView().GetScreenResolution()); };
            _kit.Put(grip, 0, 0, Width, HeaderHigh);
            _kit.Label(header, message.Title, 16, true, UiKit.Light, Pad, 13, Inner - 40, 24, UIHorizontalAlignment.Left);
            _kit.IconButton(header, UiKit.Close, Width - Pad - 21, 13, _closed);
            _kit.Label(_root, said, WordSize, false, UiKit.Light, Pad, HeaderHigh, Inner, Mathf.Max(words, 2f * WordSize + 1f), UIHorizontalAlignment.Left);

            _lines = new Line[rows];
            if (rows > 0)
            {
                UIPanel area = _kit.Area(_root, Pad, list, Inner, rows * RowHigh);
                for (int i = 0; i < rows; i++) _lines[i] = MakeLine(area, i);
                _scroller = new Scroller(_kit, area, Inner, RowHigh, rows, 1, Refresh);
                _scroller.Show(message.Rows, rows, true);
            }

            float right = Width - Pad - ButtonWide;
            _kit.Framed(_root, message.Yes == null ? Text.Close : Text.Cancel, 13, right, foot, ButtonWide, ButtonHigh, _closed);
            if (message.Yes != null) UiKit.Ink(_kit.Framed(_root, message.Yes, 13, right - ButtonWide - 10, foot, ButtonWide, ButtonHigh, Agree), UiKit.Accent);
            if (message.Other != null)
            {
                float wide = Mathf.Ceil(_kit.Measure(message.Other, 13, false)) + 32f;
                _kit.Framed(_root, message.Other, 13, Pad, foot, wide, ButtonHigh, message.DoOther).tooltip = message.OtherHelp;
            }

            Vector2 screen = UIView.GetAView().GetScreenResolution();
            _kit.Move(_root, new Vector2((screen.x - Width) / 2f, (screen.y - high) / 2f), screen);
            _root.BringToFront();
            if (message.Yes != null) UIView.PushModal(_root);
            _root.Focus();
        }

        private void Agree()
        {
            _closed();
            _message.DoYes();
        }

        private Line MakeLine(UIPanel area, int i)
        {
            const float top = (RowHigh - 26f) / 2f;
            Line line = new Line { Panel = _kit.Area(area, 0, i * RowHigh, Inner, RowHigh) };
            _kit.Rule(line.Panel, 0, 0, Inner);
            line.Name = _kit.Label(line.Panel, "", 14, true, UiKit.Light, 0, 5, Inner - ButtonWide - 12, 20, UIHorizontalAlignment.Left);
            line.About = _kit.Label(line.Panel, "", 12, false, UiKit.Soft, 0, 25, Inner - ButtonWide - 12, 17, UIHorizontalAlignment.Left);
            line.Button = _kit.Framed(line.Panel, "", 12, Inner - ButtonWide, top, ButtonWide, 26, delegate
            {
                if (line.Click == null) return;
                line.Click();
                Refresh();
            });
            return line;
        }

        /// <summary>Shows the rows again, because something in them is new.</summary>
        public void Refresh()
        {
            for (int i = 0; i < _lines.Length; i++)
            {
                Line line = _lines[i];
                Message.Item row = _message.Row(i + (_scroller == null ? 0 : _scroller.First));
                bool button = row.Button != null;
                float wide = button ? Inner - ButtonWide - 12 : Inner;
                _kit.PutText(line.Name, 0, 5, wide, 20);
                _kit.PutText(line.About, 0, 25, wide, 17);
                line.Name.text = _kit.Fit(row.Name, 14, true, wide);
                line.About.text = _kit.Fit(row.About, 12, false, wide);
                line.About.tooltip = row.About;
                line.Click = row.Click;
                line.Button.isVisible = button;
                line.Button.text = row.Button ?? "";
                line.Button.tooltip = row.Help;
            }
        }

        /// <summary>True when the player has chosen another resolution. Everything in the window is drawn for one size.</summary>
        public bool Outdated { get { return _kit.Outdated; } }

        /// <summary>Has to be called each frame.</summary>
        public void Tick()
        {
            UiKit.Settle(_root);
            if (_scroller != null) _scroller.Tick();
        }

        public void Destroy()
        {
            // Unity removes it at the end of the frame, and a new window can be there before that.
            if (_root == null) return;
            if (UIView.GetModalComponent() == _root) UIView.PopModal();
            _root.isVisible = false;
            UnityEngine.Object.Destroy(_root.gameObject);
        }
    }
}
