using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page Size while the player pulls at corners, edges and sides, or at a cage.</summary>
    public sealed partial class Panel
    {
        private const int TidyFold = 14, LayFold = 15;

        private Shaper Shaper { get { return _studio.Shaper; } }
        private int _shapeSeen = -1;

        /// <summary>What the player takes hold of, at the top of the page.</summary>
        private void BuildGrasp(View v)
        {
            foreach (Grasp[] some in new Grasp[][] { new Grasp[] { Grasp.Whole, Grasp.Corners, Grasp.Cage }, new Grasp[] { Grasp.Whole, Grasp.Corners }, new Grasp[] { Grasp.Whole, Grasp.Cage } })
            {
                Grasp[] all = some;
                bool corners = Array.IndexOf(all, Grasp.Corners) >= 0, cage = Array.IndexOf(all, Grasp.Cage) >= 0;
                AddChoices(v, 0, null, Array.ConvertAll<Grasp, string>(all, delegate(Grasp g) { return Text.Grasps[(int)g]; }), Array.ConvertAll<Grasp, string>(all, delegate(Grasp g) { return Text.GraspsHelp[(int)g]; }),
                    delegate { return Array.IndexOf(all, Shaper.IsOn ? Shaper.Grasp : Grasp.Whole); }, delegate(int i) { Shaper.Take(all[i]); }, delegate { return Shaper.Can(Grasp.Corners) == corners && Shaper.Can(Grasp.Cage) == cage; });
            }
        }

        private void BuildCorners(View v)
        {
            Func<bool> on = delegate { return Shaper.IsOn; }, some = delegate { return Shaper.IsOn && Shaper.Count > 0; }, several = delegate { return Shaper.IsOn && Shaper.Count > 1; };
            UIPanel line = AddPart(v, Between, 20, on).Panel;
            UILabel now = _kit.Label(line, "", 13, true, UiKit.Soft, 0, 0, 170, 20, UIHorizontalAlignment.Left);
            v.Refresh.Add(delegate { now.text = UiKit.Airy(ChosenCorners); });
            float x = Inner;
            string[] names = { Text.NoCorners, Text.OtherCorners, Text.EveryCorner }, help = { Text.NoCornersHelp, Text.OtherCornersHelp, Text.EveryCornerHelp };
            Action[] clicks = { delegate { Shaper.LetGo(); }, delegate { Shaper.ChooseOthers(); }, delegate { Shaper.ChooseAll(); } };
            for (int i = 0; i < names.Length; i++)
            {
                float w = _kit.Measure(names[i], 12.5f, false) + 2;
                Explain(Link(line, names[i], x - w, 0, w, UIHorizontalAlignment.Right, clicks[i]), help[i], i == 2 ? Command.All : (Command?)null);
                x -= w + 14;
            }
            AddChoices(v, FoldGap, null, new string[] { Text.Tools[0], Text.Tools[1], Text.Tools[2] }, Text.CornerToolsHelp, delegate { return (int)Shaper.Tool; }, delegate(int i) { Shaper.Tool = (Page)i; }, several);

            Func<bool> move = delegate { return some() && Shaper.Tool == Page.Move; }, own = delegate { return move() && !S.AlongMap; }, map = delegate { return move() && S.AlongMap; }, high = delegate { return move() && !Shaper.IsFlat; };
            AddRow(v, Between, CornerShift(Text.Sideways, 0), own);
            AddRow(v, Between, CornerShift(Text.East, 0), map);
            AddRow(v, RowGap, CornerShift(Text.Forward, 2), own);
            AddRow(v, RowGap, CornerShift(Text.North, 2), map);
            AddRow(v, RowGap, CornerShift(Text.Up, 1), high);
            AddRow(v, RowGap, new Number
            {
                Name = Text.AboveGround, Help = Text.CornersAboveHelp, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -20f, To = 20f,
                Read = delegate { return Shaper.Count == 0 ? 0f : Shaper.AboveGround; }, Write = delegate(float h) { Shaper.AboveGround = h; }
            }, high);
            AddChoices(v, Between, null, Text.Directions, Text.DirectionsHelp, delegate { return S.AlongMap ? 1 : 0; }, delegate(int i) { S.AlongMap = i == 1; _studio.PageChanged(); _studio.SaveSoon(); }, delegate { return some() && Shaper.Tool != Page.Size && !Shaper.IsFlat; });

            Func<bool> turn = delegate { return some() && Shaper.Tool == Page.Turn; }, lean = delegate { return turn() && !Shaper.IsFlat; };
            AddRow(v, Between, CornerAngle(Text.Around, 1), turn);
            AddRow(v, RowGap, CornerAngle(Text.LeanForward, 0), lean);
            AddRow(v, RowGap, CornerAngle(Text.LeanSideways, 2), lean);

            for (int i = 0; i < 3; i++)
            {
                int axis = i;
                AddRow(v, i == 0 ? Between : RowGap, CornerSize(i), delegate { return some() && Shaper.Tool == Page.Size && Shaper.Box.size[axis] >= Sizing.Thinnest && !(Shaper.IsFlat && axis == 1); });
            }

            // Under a line that is folded out there is no room for more.
            BuildCage(v, delegate { return Shaper.IsCage && _open != TidyFold; });
            AddButtons(v, Between, delegate { return Shaper.IsOn && !Shaper.IsCage && _open != TidyFold && Shapes.Known(E.Main.Asset) == null; }, new string[] { Text.OwnSize }, new string[] { Text.OwnSizeHelp }, _studio.OwnShape);
            AddRule(v).Needed = on;
            Func<bool> open = delegate { return Shaper.IsOn && _open == TidyFold; }, thing = delegate { return open() && !Shaper.IsCage && !Shaper.IsFlat; };
            AddFold(v, FoldGap, TidyFold, Text.TidyUp, Text.TidyUpHelp, Empty).Needed = on;
            AddButtons(v, FoldGap, open, Text.Tidies, Text.TidiesHelp, _studio.MergeCorners, _studio.LineUpCorners, _studio.FlattenCorners);
            AddButtons(v, CardGap, thing, new string[] { Text.Loosen, Text.TakeSide }, new string[] { Text.LoosenHelp, Text.TakeSideHelp }, _studio.LoosenCorners, _studio.TakeSideAway);
            Func<bool> ground = delegate { return open() && !Shaper.IsFlat; };
            Title(v, Between, Text.CornersOnGround, ground);
            AddButtons(v, CardGap, ground, Text.Landings, Text.LandingsHelp, delegate { _studio.PutCorners(0); }, delegate { _studio.PutCorners(1); }, delegate { _studio.PutCorners(2); });
            AddSwitch(v, FoldGap, Text.OnRoofs, Text.OnRoofsHelp, delegate { return _studio.OnRoofs; }, delegate(bool yes) { _studio.OnRoofs = yes; }, ground);
            AddButtons(v, Between, thing, new string[] { Text.Recenter }, new string[] { Text.RecenterHelp }, _studio.Center);
        }

        /// <summary>Laying the whole thing on something.</summary>
        private void BuildLay(View v)
        {
            Func<bool> outline = delegate { return !Shaper.IsOn && _studio.OutlineMost > 0 && _open != LayFold; };
            AddRule(v).Needed = outline;
            AddLine(v, FoldGap, Text.DrawOutline, Text.DrawOutlineHelp, delegate { return string.Format(Text.MostOutline, Count(_studio.OutlineMost)); }, delegate { return UiKit.Next; }, _studio.StartOutline, outline);
            Func<bool> can = delegate { return !Shaper.IsOn && _studio.CanLay; }, open = delegate { return _open == LayFold && can(); }, laid = delegate { return open() && _studio.LaidNow != null; };
            AddRule(v).Needed = can;
            AddFold(v, FoldGap, LayFold, Text.Lay, Text.LayHelp, delegate { Studio.Laid l = _studio.LaidNow; return l == null ? "" : Text.Lays[(int)l.On]; }).Needed = can;
            AddChoices(v, FoldGap, null, Text.Lays, Text.LaysHelp, delegate { Studio.Laid l = _studio.LaidNow; return l == null ? 0 : (int)l.On; }, delegate(int i) { _studio.LayOn((Against)i); }, open);
            AddSwitch(v, FoldGap, Text.OnRoofs, Text.OnRoofsHelp, delegate { return _studio.OnRoofs; }, delegate(bool yes) { _studio.OnRoofs = yes; }, delegate { return open() && (_studio.LaidNow == null || _studio.LaidNow.On == Against.Below); });
            AddRow(v, Between, OfLaid(new Number { Name = Text.LayGap, Help = Text.LayGapHelp, ResetHelp = Text.BackLayGap, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -3f, To = 3f, Usual = delegate { return Usual(_studio.LaidNow); } },
                delegate(Studio.Laid l) { return l.Gap; }, delegate(Studio.Laid l, float m) { l.Gap = m; }), laid);
            AddRow(v, RowGap, OfLaid(InPercent(new Number { Name = Text.LayMuch, Help = Text.LayMuchHelp, ResetHelp = Text.BackLayMuch }), delegate(Studio.Laid l) { return l.Much * 100f; }, delegate(Studio.Laid l, float p) { l.Much = p / 100f; }), laid);
            AddRow(v, RowGap, OfLaid(InPercent(new Number { Name = Text.LayThick, Help = Text.LayThickHelp, ResetHelp = Text.BackLayThick }), delegate(Studio.Laid l) { return l.Thick * 100f; }, delegate(Studio.Laid l, float p) { l.Thick = p / 100f; }),
                delegate { return laid() && _studio.LaidNow.Meters > 0.002f; });
            float through = 0f;
            UILabel words = AddWords(v, Between, string.Format(Text.WallThrough, "00.00 m", "0,000"), delegate { return through > MostThrough; });
            v.Refresh.Add(delegate
            {
                Studio.Laid l = _studio.LaidNow;
                through = laid() ? l.Through : 0f;
                if (through > MostThrough) words.text = UiKit.Airy(string.Format(l.On == Against.Below ? Text.GroundThrough : Text.WallThrough, Units.Length(through), Count(l.Corners)));
            });
        }

        private View _outline;
        private int _outlineSeen;

        /// <summary>The page while an outline is being drawn.</summary>
        private void BuildOutline(View v)
        {
            Title(v, 0, Text.Outline, null);
            AddLine(v, 4, Text.OutlineCorners, Text.OutlineHelp, delegate { return string.Format(Text.OutlineOf, Count(_studio.Outline.Clicked.Count), Count(_studio.Outline.Most)); }, null, null, null);
            AddLine(v, 0, Text.OutlineArea, Text.OutlineHelp, delegate { return _studio.OutlineArea > 0f ? Units.Area(_studio.OutlineArea) : Text.NotMeasured; }, null, null, null);
            AddWords(v, CardGap, Text.OutlineCrosses, delegate { return _studio.Trouble == Studio.OutlineTrouble.Crosses; });
            AddWords(v, CardGap, Text.OutlineSpills, delegate { return _studio.Trouble == Studio.OutlineTrouble.Spills; });
            AddWords(v, CardGap, string.Format(Text.OutlineTooWide, Units.Length(2f * Bend.Farthest)), delegate { return _studio.Trouble == Studio.OutlineTrouble.TooWide; });
            UIButton done = AddButtons(v, Between, null, new string[] { Text.FinishOutline, Text.CancelOutline }, new string[] { Text.FinishOutlineHelp, Text.CancelOutlineHelp }, _studio.FinishOutline, _studio.CancelOutline)[0];
            v.Refresh.Add(delegate
            {
                _outlineSeen = _studio.Outline.Version;
                done.isEnabled = _studio.Outline.IsWhole;
                done.opacity = done.isEnabled ? 1f : 0.4f;
            });
            v.Tick += delegate { if (_studio.Outline != null && _studio.Outline.Version != _outlineSeen) Refresh(); };
        }

        /// <summary>The player is only told when more than this comes through, in meters.</summary>
        private const float MostThrough = 0.03f;

        private static float Usual(Studio.Laid l) { return l == null ? 0f : l.Usual; }

        private static Number InPercent(Number n)
        {
            n.Unit = " %";
            n.Way = Number.Ways.Even;
            n.From = n.Least = 0f;
            n.To = n.Most = 100f;
            n.Step = 1f;
            n.Decimals = 0;
            n.Usual = delegate { return 100f; };
            return n;
        }

        private Number OfLaid(Number n, Converter<Studio.Laid, float> read, Action<Studio.Laid, float> write)
        {
            n.Read = delegate { Studio.Laid l = _studio.LaidNow; return l == null ? 0f : read(l); };
            n.Write = delegate(float to) { _studio.ChangeLaid(delegate(Studio.Laid l) { write(l, to); }); };
            return n;
        }

        private void BuildCage(View v, Func<bool> cage)
        {
            AddRow(v, Between, new Number
            {
                Name = Text.CageRoom, Help = Text.CageRoomHelp, ResetHelp = Text.BackCageRoom, Unit = " %", Way = Number.Ways.FromZero, From = 0f, To = 100f, Least = 0f, Most = 1000f, Step = 1f, Decimals = 0,
                Usual = delegate { return 0f; }, Read = delegate { return Shaper.Room * 100f; }, Write = delegate(float p) { Shaper.Room = p / 100f; }
            }, cage);
            AddButtons(v, Between, cage, new string[] { Text.NewCage }, new string[] { Text.NewCageHelp }, delegate { Shaper.Renew(); });
        }

        /// <summary>What is chosen, in a few words.</summary>
        private string ChosenCorners
        {
            get
            {
                if (!Shaper.IsOn) return "";
                int n = Shaper.Count;
                if (n == 0) return Text.NoneChosen;
                Hold what = Shaper.What;
                return what == Hold.Side ? Text.OneSide : what == Hold.Edge ? Text.OneEdge : Shaper.IsAll ? Text.AllCorners : n == 1 ? Text.OneCorner : string.Format(Text.ManyCorners, Count(n));
            }
        }

        private Number CornerShift(string name, int axis)
        {
            return new Number
            {
                Name = name, Help = Text.CornerShiftHelp, ResetHelp = Text.BackCorners, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -20f, To = 20f, Signed = true, Axis = axis,
                Usual = delegate { return 0f; },
                Read = delegate { return Shaper.Count == 0 ? 0f : Shaper.Moved[axis]; },
                Write = delegate(float d)
                {
                    if (Shaper.Count == 0) return;
                    Vector3 to = Shaper.Moved;
                    to[axis] = d;
                    Shaper.Moved = to;
                }
            };
        }

        private Number CornerAngle(string name, int axis)
        {
            return new Number
            {
                Name = name, Help = Text.CornerTurnHelp, ResetHelp = Text.BackCornerTurn, Measure = Measure.Angle, Way = Number.Ways.Even, From = -180f, To = 180f, Step = 1f, Fine = 0.5f, Decimals = 1, Axis = axis,
                Usual = delegate { return 0f; }, Read = delegate { return Shaper.Turned[axis]; }, Write = delegate(float d) { TurnCorners(axis, d); }
            };
        }

        private void TurnCorners(int axis, float degrees)
        {
            Vector3 to = Shaper.Turned;
            to[axis] = Mathf.DeltaAngle(0f, degrees);
            Shaper.Turned = to;
        }

        private Number CornerSize(int axis)
        {
            return new Number
            {
                Name = axis == 0 ? Text.WidthName : axis == 1 ? Text.HeightName : Text.DepthName, Help = Text.CornerSizeHelp, Measure = Measure.Length, Way = Number.Ways.Growing, From = 0.01f, To = 200f, Least = Sizing.Thinnest, Most = 5000f, Axis = axis,
                Read = delegate { return Shaper.Count == 0 ? 0f : Shaper.Box.size[axis]; }, Write = delegate(float size) { Shaper.Stretch(axis, size); }
            };
        }

        /// <summary>The arrow keys on corners that are chosen.</summary>
        /// <returns>False when there are none.</returns>
        private bool StepCorners(int axis, float to, bool large, bool small)
        {
            if (Shaper.Count == 0) return false;
            if (Shaper.Tool == Page.Size) Shaper.Grow(Mathf.Pow(large ? 1.1f : small ? 1.001f : 1.01f, to));
            else if (Shaper.Tool == Page.Move) _studio.NudgeCorners(Handles.Way(axis) * to, large ? 1f : small ? 0.01f : 0.1f);
            else
            {
                int around = axis == 0 ? 1 : axis == 1 ? 2 : 0;
                if (!Shaper.IsFlat || around == 1) TurnCorners(around, Shaper.Turned[around] + to * (large ? 15f : small ? 0.1f : 1f));
            }
            return true;
        }
    }
}
