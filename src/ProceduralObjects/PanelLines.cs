using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The folds for many things at once: lining them up, making a row, and letting them differ.</summary>
    public sealed partial class Panel
    {
        private static readonly Func<string> Empty = delegate { return ""; };

        // Lining up

        private void BuildLines(View v)
        {
            Func<bool> several = delegate { return _studio.IsSeveral; }, open = delegate { return _open == LineFold && several(); };
            AddFold(v, FoldGap, LineFold, Text.LineUp, Text.LineUpHelp, Empty).Needed = several;
            AddOrders(v, FoldGap, open, Order.Height, Order.Way, Order.Upright);
            AddOrders(v, CardGap, open, Order.Line, Order.Gaps);
            AddOrders(v, CardGap, open, Order.Slope, Order.Lean);
        }

        /// <summary>Buttons that show in the city what they do for as long as the mouse is over them.</summary>
        private void AddOrders(View v, float gap, Func<bool> needed, params Order[] orders)
        {
            UIButton[] all = AddButtons(v, gap, needed, Array.ConvertAll<Order, string>(orders, delegate(Order o) { return Text.LineUps[(int)o]; }), Array.ConvertAll<Order, string>(orders, delegate(Order o) { return Text.LineUpsHelp[(int)o]; }),
                Array.ConvertAll<Order, Action>(orders, delegate(Order o) { return delegate { E.End(); if (!_studio.LineUp(o)) _studio.Say(Text.TooFew); E.End(); }; }));
            for (int i = 0; i < all.Length; i++)
            {
                Order order = orders[i];
                // A number that was changed just before must not end it.
                all[i].eventMouseEnter += delegate { _changing = false; E.Try(delegate { _studio.LineUp(order); }); };
                all[i].eventMouseLeave += delegate { E.End(); };
            }
        }

        // A row

        /// <summary>The directions in the order the player sees them: sideways, forward and up.</summary>
        private static readonly int[] RowWays = { 0, 2, 1 };

        private void BuildRow(View v)
        {
            Func<bool> open = IsOpened(RowFold);
            AddFold(v, FoldGap, RowFold, Text.InRow, Text.InRowHelp, delegate { int n = _studio.CopiesInRow; return n == 0 ? "" : string.Format(n == 1 ? Text.OneCopy : Text.ManyCopies, n); });
            AddRow(v, FoldGap, InRow(new Number { Name = Text.Copies, Help = Text.CopiesHelp, Way = Number.Ways.Even, From = 0f, To = 50f, Least = 0f, Step = 1f, Decimals = 0 },
                delegate(Studio.Row r) { return r.Copies; }, delegate(Studio.Row r, float n) { r.Copies = Mathf.RoundToInt(n); }), open);
            AddChoices(v, RowGap, null, Text.RowWays, Text.RowWaysHelp, delegate { return Array.IndexOf(RowWays, _studio.RowNow.Way); },
                delegate(int i) { _studio.ChangeRow(delegate(Studio.Row r) { r.Way = RowWays[i]; r.Apart = _studio.SideBySide(r.Way); r.IsApart = false; }); }, open);
            AddRow(v, RowGap, InRow(new Number { Name = Text.Apart, Help = Text.ApartHelp, ResetHelp = Text.BackApart, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -100f, To = 100f, Usual = delegate { return _studio.SideBySide(_studio.RowNow.Way); } },
                delegate(Studio.Row r) { return r.Apart; }, delegate(Studio.Row r, float m) { r.Apart = m; r.IsApart = m != _studio.SideBySide(r.Way); }), open);
            AddRow(v, RowGap, InRow(new Number { Name = Text.EachTurn, Help = Text.EachTurnHelp, ResetHelp = Text.BackEachTurn, Measure = Measure.Angle, Way = Number.Ways.FromZero, From = -180f, To = 180f, Decimals = 1, Usual = delegate { return 0f; } },
                delegate(Studio.Row r) { return r.Turn; }, delegate(Studio.Row r, float d) { r.Turn = d; }), open);
            AddRow(v, RowGap, InRow(new Number { Name = Text.EachUp, Help = Text.EachUpHelp, ResetHelp = Text.BackEachUp, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -20f, To = 20f, Signed = true, Usual = delegate { return 0f; } },
                delegate(Studio.Row r) { return r.Up; }, delegate(Studio.Row r, float m) { r.Up = m; }), delegate { return open() && _studio.RowNow.Way != 1; });
            UIButton all = AddButtons(v, FoldGap, open, new string[] { Text.Circle, Text.ChooseRow }, new string[] { Text.CircleHelp, Text.ChooseRowHelp }, delegate { _studio.CloseCircle(); Refresh(); }, _studio.ChooseRow)[1];
            v.Refresh.Add(delegate
            {
                all.isEnabled = _studio.CopiesInRow > 0;
                all.opacity = all.isEnabled ? 1f : 0.4f;
            });
        }

        private Number InRow(Number n, Converter<Studio.Row, float> read, Action<Studio.Row, float> write)
        {
            n.Read = delegate { return read(_studio.RowNow); };
            n.Write = delegate(float to)
            {
                _studio.ChangeRow(delegate(Studio.Row r) { write(r, to); });
                // Without copies nothing changes in the city, so nobody tells the panel.
                Refresh();
            };
            return n;
        }

        // Letting them differ

        private void BuildDiffer(View v)
        {
            Func<bool> several = delegate { return _studio.IsSeveral; }, open = delegate { return _open == DifferFold && several(); };
            AddFold(v, FoldGap, DifferFold, Text.Differ, Text.DifferHelp, Empty).Needed = several;
            AddRow(v, FoldGap, Differs(0, Text.DifferTurn, Text.DifferTurnHelp, 180f, 180f, 1f), open);
            AddRow(v, RowGap, Differs(1, Text.DifferLean, Text.DifferLeanHelp, 45f, 180f, 1f), open);
            AddRow(v, RowGap, Differs(2, Text.DifferSize, Text.DifferSizeHelp, 50f, 95f, 100f), open);
            AddButtons(v, FoldGap, open, new string[] { Text.Shuffle }, new string[] { Text.ShuffleHelp }, _studio.ThrowAgain);
        }

        /// <param name="whole">What the number is multiplied by when it is shown.</param>
        private Number Differs(int what, string name, string help, float to, float most, float whole)
        {
            return new Number
            {
                Name = name, Help = help, ResetHelp = Text.BackDiffer, Unit = " %", Measure = what == 2 ? Measure.None : Measure.Angle, Way = Number.Ways.Even, From = 0f, To = to, Least = 0f, Most = most, Step = 1f, Decimals = 0,
                Usual = delegate { return 0f; }, Read = delegate { return _studio.Differs(what) * whole; }, Write = delegate(float v) { _studio.Differ(what, v / whole); }
            };
        }
    }
}
