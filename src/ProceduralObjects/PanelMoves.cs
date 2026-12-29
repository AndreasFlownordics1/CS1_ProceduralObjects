using System;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The fold that lets things move by themselves.</summary>
    public sealed partial class Panel
    {
        /// <summary>The player is choosing how something moves. It is shown in the city meanwhile.</summary>
        public bool ShowsMovement { get { return _open == MovementFold && _view != null && _view == _pages[(int)Page.More] && S.Has(Function.Movement); } }

        /// <summary>The player wants other times for the way back.</summary>
        private bool _twoTimes;

        private void BuildMovement(View v)
        {
            Func<bool> open = IsOpened(MovementFold);
            Func<Movement> now = delegate { return open() ? _studio.MovementNow : null; };
            Func<bool> moves = delegate { return now() != null; }, goes = delegate { Movement m = now(); return m != null && !m.Turns; }, turns = delegate { Movement m = now(); return m != null && m.Turns; };
            Func<bool> back = delegate { Movement m = now(); return m != null && !m.IsRound; }, same = delegate { return back() && !TwoTimes(now()); }, two = delegate { return back() && TwoTimes(now()); };

            AddFold(v, FoldGap, MovementFold, Text.Moving, Text.MovingHelp, delegate { return _studio.MovementWords; });
            AddChoices(v, FoldGap, null, Text.Movings, Text.MovingsHelp, delegate { Movement m = now(); return m == null ? 0 : m.Turns ? 2 : 1; }, delegate(int i) { _twoTimes = false; _studio.SetMovement(i); }, open);

            Func<bool> own = delegate { return goes() && !S.AlongMap; }, map = delegate { return goes() && S.AlongMap; };
            AddRow(v, Between, HowFar(Text.Sideways, 0), own);
            AddRow(v, Between, HowFar(Text.East, 0), map);
            AddRow(v, RowGap, HowFar(Text.Forward, 2), own);
            AddRow(v, RowGap, HowFar(Text.North, 2), map);
            AddRow(v, RowGap, HowFar(Text.Up, 1), goes);

            AddChoices(v, Between, Text.TurnsLike, Text.TurnLikes, Text.TurnLikesHelp, delegate { return Array.IndexOf(TurnAxes, _studio.TurnsLike); }, delegate(int i) { _studio.SetTurnsLike(TurnAxes[i]); }, turns);
            AddRow(v, Between, OfMovement(new Number { Name = Text.TurnsFar, Help = Text.TurnsFarHelp, Measure = Measure.Angle, Way = Number.Ways.Even, From = -360f, To = 360f, Least = -360f, Most = 360f, Step = 5f, Fine = 5f, Decimals = 0, Signed = true }, 1,
                delegate(Movement m) { return m.Degrees; }, delegate(Movement m, float d) { if (m.Turns) m.Degrees = d == 0f ? 1f : d; }), turns);

            AddRow(v, Between, Seconds(Text.TurnTime, Text.TurnTimeHelp, false, delegate(Movement m) { return m.There; }, delegate(Movement m, float s) { m.There = s; }), delegate { Movement m = now(); return m != null && m.IsRound; });
            AddRow(v, Between, Seconds(Text.TimeEach, Text.TimeEachHelp, false, delegate(Movement m) { return m.There; }, delegate(Movement m, float s) { m.There = m.Back = s; }), same);
            AddRow(v, RowGap, Seconds(Text.RestEach, Text.RestEachHelp, true, delegate(Movement m) { return m.RestA; }, delegate(Movement m, float s) { m.RestA = m.RestB = s; }), same);
            AddRow(v, Between, Seconds(Text.TimeThere, Text.TimeThereHelp, false, delegate(Movement m) { return m.There; }, delegate(Movement m, float s) { m.There = s; }), two);
            AddRow(v, RowGap, Seconds(Text.RestThere, Text.RestThereHelp, true, delegate(Movement m) { return m.RestB; }, delegate(Movement m, float s) { m.RestB = s; }), two);
            AddRow(v, RowGap, Seconds(Text.TimeBack, Text.TimeBackHelp, false, delegate(Movement m) { return m.Back; }, delegate(Movement m, float s) { m.Back = s; }), two);
            AddRow(v, RowGap, Seconds(Text.RestHere, Text.RestHereHelp, true, delegate(Movement m) { return m.RestA; }, delegate(Movement m, float s) { m.RestA = s; }), two);
            AddSwitch(v, FoldGap, Text.TwoTimes, Text.TwoTimesHelp, delegate { Movement m = now(); return m != null && TwoTimes(m); }, delegate(bool on)
            {
                _twoTimes = on;
                if (on) return;
                _studio.ChangeMovement(-1, delegate(StoredObject o, Movement m) { m.Back = m.There; m.RestB = m.RestA; });
                E.End();
            }, back);
            AddChoices(v, FoldGap, Text.Speed, Text.Speeds, Text.SpeedsHelp, delegate { Movement m = now(); return m == null || m.Curve == Movement.Even ? 0 : 1; },
                delegate(int i) { _studio.ChangeMovement(-1, delegate(StoredObject o, Movement m) { if (i == 0) m.Curve = Movement.Even; else if (m.Curve == Movement.Even) m.Curve = Movement.Soft; }); E.End(); }, back);
            AddSwitch(v, FoldGap, Text.GroupAlong, Text.GroupAlongHelp, delegate { Movement m = now(); return m != null && m.Group; }, delegate(bool on) { _studio.ChangeMovement(-1, delegate(StoredObject o, Movement m) { m.Group = on; }); E.End(); },
                delegate { return moves() && _studio.CanTakeGroup; });
            AddButtons(v, Between, delegate { return moves() && _studio.IsSeveral; }, new string[] { Text.InStep, Text.OutOfStep }, new string[] { Text.InStepHelp, Text.OutOfStepHelp }, delegate { _studio.KeepStep(true); }, delegate { _studio.KeepStep(false); });
        }

        /// <summary>The lines it can turn around, in the order of <see cref="Text.TurnLikes"/>: upright, to the side, and to the front.</summary>
        private static readonly int[] TurnAxes = { 1, 0, 2 };

        private bool TwoTimes(Movement m) { return _twoTimes || m.There != m.Back || m.RestA != m.RestB; }

        private Number HowFar(string name, int axis)
        {
            return new Number
            {
                Name = name, Help = Text.GoesHelp, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -100f, To = 100f, Least = -5000f, Most = 5000f, Signed = true, Axis = axis,
                Read = delegate { return _studio.WayNow[axis]; }, Write = delegate(float far) { _studio.SetWay(axis, far); }
            };
        }

        private Number Seconds(string name, string help, bool rests, Converter<Movement, float> read, Action<Movement, float> write)
        {
            // There may be no rest at all, but no way takes no time.
            Number n = rests ? new Number { Way = Number.Ways.Even, From = 0f, To = 30f, Step = 0.5f, Fine = 0.5f } : new Number { Way = Number.Ways.Growing, From = 0.5f, To = 120f, Step = 0.1f };
            n.Name = name;
            n.Help = help;
            n.Unit = " s";
            n.Decimals = 1;
            n.Least = rests ? 0f : 0.1f;
            n.Most = 3600f;
            return OfMovement(n, -1, read, write);
        }

        /// <param name="end">The end it is shown at while the number is changed, or -1.</param>
        private Number OfMovement(Number n, int end, Converter<Movement, float> read, Action<Movement, float> write)
        {
            n.Read = delegate { Movement m = _studio.MovementNow; return m == null ? 0f : read(m); };
            n.Write = delegate(float to) { _studio.ChangeMovement(end, delegate(StoredObject o, Movement m) { write(m, to); }); };
            return n;
        }
    }
}
