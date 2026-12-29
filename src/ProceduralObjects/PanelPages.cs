using System;
using System.Collections.Generic;
using System.Globalization;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The pages of the panel that move, turn and size things, and the one that is there when nothing is chosen.</summary>
    public sealed partial class Panel
    {
        private const float MakeHigh = 82, LineHigh = 26;
        private const int MostLayers = 6;

        private static string Count(int n) { return n.ToString("N0", CultureInfo.InvariantCulture); }

        private void Title(View v, float gap, string text, Func<bool> needed)
        {
            _kit.Label(AddPart(v, gap, 20, needed).Panel, text, 13, true, UiKit.Soft, 0, 0, Inner, 20, UIHorizontalAlignment.Left);
        }

        /// <summary>A line with a name, what it is now, and a small arrow when it can be clicked.</summary>
        private Part AddLine(View v, float gap, string name, string help, Func<string> value, Func<string> arrow, Action click, Func<bool> needed)
        {
            return AddLine(v, gap, name, delegate { return help; }, KeyFor(help), value, arrow, click, needed);
        }

        private Part AddLine(View v, float gap, string name, Func<string> help, Command? key, Func<string> value, Func<string> arrow, Action click, Func<bool> needed)
        {
            Part part = AddPart(v, gap, LineHigh, needed);
            UIButton b = _kit.Button(part.Panel, name, 14, 0, 0, Inner, LineHigh, click);
            b.textHorizontalAlignment = UIHorizontalAlignment.Left;
            UiKit.Plain(b, UiKit.Light);
            if (click != null)
            {
                // The background is a little wider than the text, so the text still lines up with everything else.
                UISlicedSprite over = _kit.Shape(part.Panel, UiKit.Box, UiKit.Raise, -8, 0, Inner + 16, LineHigh);
                over.zOrder = 0;
                over.isVisible = false;
                b.eventMouseEnter += delegate { over.isVisible = true; };
                b.eventMouseLeave += delegate { over.isVisible = false; };
            }
            float right = arrow == null ? 0f : 22f, left = Mathf.Max(110f, _kit.Measure(name, 14, false) + 12f);
            UILabel now = _kit.Label(b, "", 13, false, UiKit.Soft, left, 0, Inner - left - right, LineHigh, UIHorizontalAlignment.Right);
            UISlicedSprite sign = arrow == null ? null : _kit.Shape(b, UiKit.Next, UiKit.Soft, Inner - 19, 1, UiKit.IconSize, UiKit.IconSize);
            Explain(b, help, key);
            part.Value = now;
            v.Refresh.Add(delegate
            {
                now.text = _kit.Fit(value(), 13, false, Inner - left - right);
                if (sign != null) sign.spriteName = arrow();
            });
            return part;
        }

        // Nothing is chosen

        private void BuildStart(View v)
        {
            Func<bool> make = delegate { return S.Has(Function.Make); };
            Title(v, 0, Text.MakeNew, make);
            UIPanel tiles = AddPart(v, 6, MakeHigh, make).Panel;
            string[] icons = { UiKit.Wall, UiKit.Floor, UiKit.Cube, UiKit.Sign };
            const float wide = (Inner - 3 * CardGap) / 4;
            for (int i = 0; i < icons.Length; i++)
            {
                Kind kind = (Kind)i;
                Tile t = StartTile(tiles, i * (wide + CardGap), 0, wide, MakeHigh, delegate { _studio.Make(kind); });
                t.Edge = _kit.Shape(t.Button, UiKit.Thin, UiKit.Line, 0, 0, wide, MakeHigh);
                t.Icon = _kit.Shape(t.Button, icons[i], UiKit.Soft, (wide - UiKit.LargeIcon) / 2, 9, UiKit.LargeIcon, UiKit.LargeIcon);
                t.Name = _kit.Label(t.Button, Text.Kinds[i], 12.5f, false, UiKit.Soft, 0, 57, wide, 18, UIHorizontalAlignment.Center);
                t.Choose(false);
                Explain(t.Button, Text.KindHelp[i]);
            }

            BuildShelf(v);
            int after = v.Parts.Count;
            Func<string> next = delegate { return UiKit.Next; };
            AddLine(v, Between, Text.Measure, Text.MeasureHelp, Empty, next, _studio.StartMeasuring, delegate { return S.Has(Function.Measure); });

            Func<bool> any = delegate { return _studio.Record.Objects.Count > 0; };
            Part rule = AddRule(v);
            rule.Gap = 16;
            rule.Needed = any;
            Title(v, 14, Text.InThisCity, any);
            BuildNumbers(v, any);
            AddLine(v, 0, Text.CannotBeShown, Text.CannotBeShownHelp, delegate { return Count(_studio.Missing.Hidden); }, next, _studio.TellMissing, delegate { return _studio.Missing != null && _studio.Missing.Hidden > 0; });
            AddLine(v, 0, Text.LacksPicture, Text.LacksPictureHelp, delegate { return Count(_studio.Missing.Plain); }, next, _studio.TellMissing, delegate { return _studio.Missing != null && _studio.Missing.Plain > 0; });
            BuildLayers(v);
            BuildTaking(v);
            BuildSharing(v, any);
            // The list of things can be long, so everything after it makes room.
            for (int i = after; i < v.Parts.Count; i++)
            {
                Func<bool> needed = v.Parts[i].Needed;
                v.Parts[i].Needed = delegate { return _open != ShelfFold && (needed == null || needed()); };
            }
        }

        // A building of the game is chosen

        private void BuildBuilding(View v)
        {
            AddWords(v, 0, Text.BuildingAbout, null);
            AddSwitch(v, Between, Text.WithParts, Text.WithPartsHelp, delegate { return S.WithParts; }, delegate(bool on) { S.WithParts = on; _studio.SaveSoon(); }, delegate { return _studio.House != null && _studio.House.HasParts; });
            AddButtons(v, Between, null, new string[] { Text.FreeCopy }, new string[] { Text.FreeCopyHelp }, _studio.FreeCopy);
            AddButtons(v, CardGap, delegate { return _studio.CanMakeFree; }, new string[] { Text.MakeFree }, new string[] { Text.MakeFreeHelp }, _studio.MakeFree);
            AddWords(v, Between, Text.MustStay, delegate { return !_studio.CanMakeFree; });
        }

        /// <summary>A few lines to read.</summary>
        private UILabel AddWords(View v, float gap, string text, Func<bool> needed)
        {
            float high = Mathf.Ceil(_kit.MeasureHigh(text, 13, Inner)) + 2;
            return _kit.Label(AddPart(v, gap, high, needed).Panel, text, 13, false, UiKit.Soft, 0, 0, Inner, high, UIHorizontalAlignment.Left);
        }

        // Move

        private void BuildMove(View v)
        {
            AddChoices(v, 0, null, Text.Directions, Text.DirectionsHelp, delegate { return S.AlongMap ? 1 : 0; }, delegate(int i) { S.AlongMap = i == 1; _studio.PageChanged(); _studio.SaveSoon(); }, null);
            Func<bool> room = delegate { return !IsTight; }, map = delegate { return S.AlongMap && !IsTight; }, own = delegate { return !S.AlongMap && !IsTight; };
            AddRow(v, Between, Shift(Text.Sideways, 0), own);
            AddRow(v, Between, Shift(Text.East, 0), map);
            AddRow(v, RowGap, Shift(Text.Forward, 2), own);
            AddRow(v, RowGap, Shift(Text.North, 2), map);
            AddRow(v, RowGap, Shift(Text.Up, 1), room);
            foreach (bool boat in new bool[] { false, true })
            {
                bool floats = boat;
                AddRow(v, RowGap, new Number
                {
                    Name = floats ? Text.AboveWater : Text.AboveGround, Help = floats ? Text.AboveWaterHelp : Text.AboveGroundHelp, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -20f, To = 20f,
                    Read = AboveGround,
                    Write = delegate(float h)
                    {
                        StoredObject o = E.Main;
                        E.Carry(Text.StepMove, Editor.At(o) - Editor.At(E.Before(o)) + Vector3.up * (h - AboveGround()), Quaternion.identity, Vector3.zero);
                    }
                }, delegate { return room() && _studio.Floats(E.Main) == floats; });
            }
            foreach (bool decal in new bool[] { false, true })
            {
                bool painted = decal;
                AddChoices(v, Between, Text.Follows, Text.FollowNames, painted ? Text.FollowHelpDecal : Text.FollowHelp, delegate { return S.Follow; }, delegate(int i) { S.Follow = i; _studio.SaveSoon(); }, delegate { return room() && IsDecal == painted; });
            }
            foreach (bool boat in new bool[] { false, true })
            {
                bool floats = boat;
                AddOnceMore(v, AddButtons(v, Between, delegate { return room() && _studio.Floats(E.Main) == floats; }, new string[] { floats ? Text.OnWater : Text.OnGround, Text.OnceMore }, new string[] { floats ? Text.OnWaterHelp : Text.OnGroundHelp, Text.OnceMoreHelp }, _studio.PutOnGround, _studio.OnceMore)[1]);
            }
            Func<bool> several = delegate { return _studio.IsSeveral; };
            AddRule(v).Needed = delegate { return room() && (S.Has(Function.Row) || several() && (S.Has(Function.LineUp) || S.Has(Function.Differ))); };
            AddLine(v, Between, Text.Place, Text.PlaceHelp, Empty, delegate { return UiKit.Next; }, delegate { _open = -1; Refresh(); }, delegate { return IsTight; });
            if (S.Has(Function.LineUp)) BuildLines(v);
            if (S.Has(Function.Row)) BuildRow(v);
            if (S.Has(Function.Differ)) BuildDiffer(v);
        }

        private float AboveGround() { Vector3 foot = _studio.FootOf(E.Main); return foot.y - _studio.FootingOf(E.Main).At(foot); }

        /// <summary>True while one of the lines at the bottom is folded out. Then the sliders make room for it, or the panel would be taller than the screen.</summary>
        private bool IsTight { get { return _open == RowFold || (_open == LineFold || _open == DifferFold) && _studio.IsSeveral; } }

        /// <summary>The button can only be used when something has been moved or turned.</summary>
        private void AddOnceMore(View v, UIButton b)
        {
            v.Refresh.Add(delegate
            {
                b.isEnabled = _studio.CanRepeat;
                b.opacity = b.isEnabled ? 1f : 0.4f;
            });
        }

        /// <summary>How far everything has been moved since it was chosen, in one of three directions.</summary>
        private Number Shift(string name, int axis)
        {
            return new Number
            {
                Name = name, Help = Text.ShiftHelp, ResetHelp = Text.BackMove, Measure = Measure.Length, Way = Number.Ways.FromZero, From = -20f, To = 20f, Signed = true, Axis = axis,
                Usual = delegate { return 0f; },
                Read = delegate { return Moved()[axis]; },
                Write = delegate(float d)
                {
                    StoredObject o = E.Main;
                    Vector3 to = Moved();
                    to[axis] = d;
                    E.Carry(Text.StepMove, Editor.At(E.AtFirst(o)) + _studio.Axes * to - Editor.At(E.Before(o)), Quaternion.identity, Vector3.zero);
                }
            };
        }

        private Vector3 Moved() { return Quaternion.Inverse(_studio.Axes) * (Editor.At(E.Main) - Editor.At(E.AtFirst(E.Main))); }

        // Turn

        /// <summary>Lean forward, around and lean sideways as the sliders have them. The same rotation can be written in several ways, so they are remembered.</summary>
        private Vector3 _angles;
        private StoredObject _anglesOf;
        private float[] _anglesAt;

        private void BuildTurn(View v)
        {
            AddRow(v, 0, Angle(Text.Around, Text.AroundHelp, 1), null);
            string degree = "\u00B0";
            UIButton[] quick = AddButtons(v, RowGap, null, new string[] { "\u2212 90" + degree, "\u2212 45" + degree, "+ 45" + degree, "+ 90" + degree }, new string[] { Text.QuarterHelp, Text.QuarterHelp, Text.QuarterHelp, Text.QuarterHelp },
                delegate { Quarter(-90f); }, delegate { Quarter(-45f); }, delegate { Quarter(45f); }, delegate { Quarter(90f); });
            AddRow(v, Between, Angle(Text.LeanForward, Text.LeanForwardHelp, 0), null);
            AddRow(v, RowGap, Angle(Text.LeanSideways, Text.LeanSidewaysHelp, 2), null);
            AddOnceMore(v, AddButtons(v, Between, null, new string[] { Text.StandUp, Text.OnceMore }, new string[] { Text.StandUpHelp, Text.OnceMoreHelp }, StandUp, _studio.OnceMore)[1]);
        }

        /// <summary>Takes the lean away. Several things stand up one by one.</summary>
        public void StandUp()
        {
            if (_studio.IsSeveral) _studio.LineUp(Order.Upright); else TurnTo(new Vector3(0f, Angles().y, 0f));
            E.End();
        }

        private Number Angle(string name, string help, int axis)
        {
            return new Number
            {
                Name = name, Help = help, ResetHelp = Text.BackTurn, Measure = Measure.Angle, Way = Number.Ways.Even, From = -180f, To = 180f, Step = 1f, Fine = 0.5f, Decimals = 1, Axis = axis,
                Usual = delegate { return First()[axis]; },
                Read = delegate { return Angles()[axis]; },
                Write = delegate(float d)
                {
                    Vector3 to = Angles();
                    to[axis] = Mathf.DeltaAngle(0f, d);
                    TurnTo(to);
                }
            };
        }

        private static Vector3 Read(Quaternion q)
        {
            Vector3 a = q.eulerAngles;
            return new Vector3(Mathf.DeltaAngle(0f, a.x), Mathf.DeltaAngle(0f, a.y), Mathf.DeltaAngle(0f, a.z));
        }

        /// <summary>How the last one stood when it was chosen.</summary>
        private Vector3 First() { return Read(Editor.Facing(E.AtFirst(E.Main))); }

        private Vector3 Angles()
        {
            StoredObject o = E.Main;
            if (_anglesOf != o || _anglesAt != o.Rotation)
            {
                _anglesOf = o;
                _anglesAt = o.Rotation;
                _angles = Read(Editor.Facing(o));
            }
            return _angles;
        }

        private void TurnTo(Vector3 angles)
        {
            StoredObject o = E.Main;
            E.Carry(Text.StepTurn, Vector3.zero, Quaternion.Euler(angles) * Quaternion.Inverse(Editor.Facing(E.Before(o))), _studio.Middle);
            _anglesOf = o;
            _anglesAt = o.Rotation;
            _angles = angles;
        }

        private void Quarter(float degrees)
        {
            TurnBy(1, degrees);
            E.End();
        }

        private void TurnBy(int axis, float degrees)
        {
            Vector3 a = Angles();
            a[axis] = Mathf.DeltaAngle(0f, a[axis] + degrees);
            TurnTo(a);
        }

        // Size

        /// <summary>It tells that the size stays, and then there is nothing to pull.</summary>
        private UIPanel _locked;

        private void BuildSize(View v)
        {
            if (S.Has(Function.Shape)) BuildGrasp(v);
            Func<bool> one = delegate { return !Shaper.IsOn && E.Chosen.Count == 1 && CanSize(); }, many = delegate { return !Shaper.IsOn && E.Chosen.Count > 1; };
            _locked = AddPart(v, 0, 54, delegate { return E.Chosen.Count == 1 && !CanSize(); }).Panel;
            _kit.Label(_locked, Text.ShapeIsLocked, 13, false, UiKit.Soft, 0, 0, Inner, 54, UIHorizontalAlignment.Left);
            AddSwitch(v, Between, Text.KeepShape, Text.KeepShapeHelp, delegate { return S.KeepShape; }, delegate(bool on) { S.KeepShape = on; _studio.SaveSoon(); }, one);
            AddRow(v, Between, Long(Text.WidthName, 0), delegate { return one() && Extent(0) >= Sizing.Thinnest; });
            AddRow(v, RowGap, Long(Text.HeightName, 1), delegate { return one() && Extent(1) >= Sizing.Thinnest && !IsDecal; });
            AddRow(v, RowGap, Long(Text.DepthName, 2), delegate { return one() && Extent(2) >= Sizing.Thinnest; });
            Number high = Long(Text.PaintHeight, 1);
            high.Help = Text.PaintHeightHelp;
            AddRow(v, RowGap, high, delegate { return one() && Extent(1) >= Sizing.Thinnest && IsDecal; });
            AddChoices(v, Between, Text.PaintSides, Text.PaintNames, Text.PaintHelp, delegate { return S.CutDecals ? 1 : 0; }, delegate(int i) { S.CutDecals = i == 1; _studio.SaveSoon(); }, delegate { return one() && IsDecal; });
            AddRow(v, Between, new Number
            {
                Name = Text.Scale, Help = Text.ScaleHelp, ResetHelp = Text.BackScale, Unit = " %", Way = Number.Ways.Growing, From = 10f, To = 1000f, Least = 0.1f, Most = 100000f, Step = 0.1f, Decimals = 1,
                Usual = delegate { return 100f; }, Read = delegate { return _studio.Grown * 100f; }, Write = delegate(float p) { _studio.Grow(p / 100f); }
            }, many);
            // A wall was never made in any size, so there is none to give it back.
            Func<bool> plain = delegate { return one() && Shapes.Known(E.Main.Asset) != null; };
            AddButtons(v, Between, plain, new string[] { Text.Mirror }, new string[] { Text.MirrorHelp }, _studio.Mirror);
            AddButtons(v, Between, delegate { return (one() || many()) && !plain(); }, new string[] { Text.Mirror, Text.OwnSize }, new string[] { Text.MirrorHelp, Text.OwnSizeHelp }, _studio.Mirror, _studio.OwnShape);
            if (!S.Has(Function.Shape)) return;
            BuildLay(v);
            BuildCorners(v);
        }

        private StoredObject _firstOf;
        private Bounds _first;

        /// <summary>The size it had when it was chosen.</summary>
        private Vector3 FirstSize()
        {
            StoredObject first = E.AtFirst(E.Main);
            if (_firstOf != first)
            {
                _firstOf = first;
                _first = Sizing.Box(first, _studio.Drawing.AssetOf(E.Main));
            }
            return _first.size;
        }

        private bool CanSize()
        {
            Asset asset = _studio.Drawing.AssetOf(E.Main);
            return asset != null && Sizing.Can(E.Main, asset);
        }

        /// <summary>Whether what is chosen is painted on the ground.</summary>
        private bool IsDecal { get { Asset asset = _studio.Drawing.AssetOf(E.Main); return asset != null && asset.Decal; } }

        private float Extent(int axis) { return BoxOf(E.Main).size[axis]; }

        private Number Long(string name, int axis)
        {
            return new Number
            {
                Name = name, Help = Text.SizeRowHelp, ResetHelp = Text.BackSize, Measure = Measure.Length, Way = Number.Ways.Growing, From = 0.01f, To = 200f, Least = Sizing.Thinnest, Most = 5000f, Axis = axis,
                Usual = delegate { return FirstSize()[axis]; },
                Read = delegate { return Extent(axis); },
                Write = delegate(float size) { _studio.Stretch(axis, size, null); }
            };
        }
    }
}
