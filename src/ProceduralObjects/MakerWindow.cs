using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The window of the <see cref="Maker"/>.</summary>
    internal sealed class MakerWindow
    {
        public const string RootName = "CS1_ProceduralObjects_Ties";
        private const float Width = 372, Pad = 20, Inner = Width - 2 * Pad, HeaderHigh = 50, WordSize = 13, WordsHigh = 58, ButtonHigh = 28, RowHigh = 24, FootHigh = 36;
        private const float ButtonsAt = HeaderHigh + WordsHigh + 6, RowAt = ButtonsAt + ButtonHigh + 14, FootAt = RowAt + RowHigh + 12, High = FootAt + 10 + FootHigh + 12, OnlyWords = HeaderHigh + WordsHigh;

        /// <summary>Where the player has put it. The next one comes there too.</summary>
        private static Vector2 _place = new Vector2(80, 90);

        private readonly Maker _maker;
        private readonly UiKit _kit;
        private readonly UIPanel _root, _row;
        private readonly UISlicedSprite _shadow, _sheet, _rule;
        private readonly UILabel _words, _group, _saved;
        private readonly UIButton _undo, _redo, _tie, _part, _before, _next;

        public MakerWindow(Maker maker)
        {
            _maker = maker;
            _kit = UiKit.Shared;
            _root = _kit.Root<UIPanel>(RootName, Width, High);
            _root.canFocus = true;
            _root.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); };
            _root.eventKeyDown += delegate(UIComponent c, UIKeyEventParameter e) { if (!e.used && _maker.Do(new Press(e.keycode, e.control, e.shift, e.alt))) e.Use(); };
            _shadow = _kit.Shape(_root, UiKit.Shadow, new Color(0f, 0f, 0f, 0.66f), 0, 0, Width, High);
            _sheet = _kit.Shape(_root, UiKit.Sheet, UiKit.Ground, 0, 0, Width, High);

            UIPanel header = _kit.Area(_root, 0, 0, Width, HeaderHigh);
            Grip grip = UiKit.Add<Grip>(header);
            grip.target = _root;
            // The game would measure the window in the wrong pixels, so the edges of the screen are checked when it is let go.
            grip.constrainToScreen = false;
            grip.Dropped = delegate { Put(_root.relativePosition); };
            _kit.Put(grip, 0, 0, Width, HeaderHigh);
            _kit.Label(header, Text.TiesTitle, 16, true, UiKit.Light, Pad, 13, 246, 24, UIHorizontalAlignment.Left);
            _undo = _kit.IconButton(header, UiKit.Undo, 272, 13, _maker.Undo);
            _redo = _kit.IconButton(header, UiKit.Redo, 299, 13, _maker.Redo);
            _kit.IconButton(header, UiKit.Close, 333, 13, _maker.Close);

            _words = _kit.Label(_root, "", WordSize, false, UiKit.Light, Pad, HeaderHigh, Inner, WordsHigh, UIHorizontalAlignment.Left);
            _tie = _kit.Framed(_root, Text.TieThem, 13, Pad, ButtonsAt, (Inner - 8) / 2, ButtonHigh, _maker.Tie);
            _tie.tooltip = Text.TieThemHelp;
            _part = _kit.Framed(_root, Text.PartThem, 13, Pad + (Inner + 8) / 2, ButtonsAt, (Inner - 8) / 2, ButtonHigh, _maker.Part);
            _part.tooltip = Text.PartThemHelp;

            _row = _kit.Area(_root, Pad, RowAt, Inner, RowHigh);
            _kit.Label(_row, Text.TieGroups, 13, false, UiKit.Soft, 0, 2, 100, 20, UIHorizontalAlignment.Left);
            _before = _kit.IconButton(_row, UiKit.Before, Inner - 130, 1, delegate { _maker.Next(-1); });
            _next = _kit.IconButton(_row, UiKit.Next, Inner - UiKit.IconSize, 1, delegate { _maker.Next(1); });
            _group = _kit.Label(_row, "", 13, false, UiKit.Light, Inner - 130 + UiKit.IconSize, 2, 130 - 2 * UiKit.IconSize, 20, UIHorizontalAlignment.Center);

            _rule = _kit.Rule(_root, Pad, FootAt, Inner);
            _saved = _kit.Label(_root, Text.TiesSaved, 12, false, UiKit.Soft, Pad, FootAt + 10, Inner, FootHigh, UIHorizontalAlignment.Left);
            Put(_place);
            _root.BringToFront();
            _root.Focus();
        }

        private void Put(Vector2 at)
        {
            _kit.Move(_root, at, UIView.GetAView().GetScreenResolution());
            _place = _root.relativePosition;
        }

        /// <summary>Shows what is chosen now, and what can be done with it.</summary>
        public void Refresh()
        {
            Ties ties = _maker.Ties;
            bool any = ties != null;
            _words.text = UiKit.Airy(_maker.Words);
            _tie.isVisible = _part.isVisible = _row.isVisible = _rule.isVisible = _saved.isVisible = any;
            // When there is nothing to choose it only says why.
            const float around = UiKit.ShadowSize;
            float high = any ? High : OnlyWords;
            _kit.Put(_shadow, -around, 8 - around, Width + 2 * around, high + 2 * around);
            _kit.Put(_sheet, 0, 0, Width, high);
            _root.size = new Vector2(_root.width, Mathf.Round(high * _kit.Scale));
            Turn(_undo, any && ties.CanUndo);
            Turn(_redo, any && ties.CanRedo);
            if (!any) return;
            Turn(_tie, _maker.CanTie);
            Turn(_part, _maker.CanPart);
            int group = _maker.Group, all = ties.Leads.Length;
            _group.text = UiKit.Airy(all == 0 ? Text.TieNoGroups : group == Solid.None ? string.Format(Text.TieAllGroups, all) : string.Format(Text.TieGroup, group + 1, all));
            _before.isVisible = _next.isVisible = all > 0;
        }

        private static void Turn(UIButton b, bool on)
        {
            b.isEnabled = on;
            b.opacity = on ? 1f : 0.4f;
        }

        /// <summary>True when the player has chosen another resolution. Everything in the window is drawn for one size.</summary>
        public bool Outdated { get { return _kit.Outdated; } }

        /// <summary>Has to be called each frame.</summary>
        public void Tick()
        {
            UiKit.Settle(_root);
            // The keys only come here while the window has the focus. A click on the asset takes it away.
            UIComponent focus = UIView.activeComponent;
            if ((focus == null || focus is UIButton && !UIView.ContainsFocus(_root)) && !UIView.HasModalInput()) _root.Focus();
        }

        public void Destroy()
        {
            // Unity removes it at the end of the frame, and a new window can be there before that.
            if (_root == null) return;
            _root.isVisible = false;
            Object.Destroy(_root.gameObject);
        }
    }
}
