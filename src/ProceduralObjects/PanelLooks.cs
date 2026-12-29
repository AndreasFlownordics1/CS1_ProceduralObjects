using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The pages with pictures and colors.</summary>
    public sealed partial class Panel
    {
        private const int GridRows = 4;
        private const float SwatchSize = 26, SwatchHigh = 52;

        // Picture

        private PictureGrid _grid;
        private Search _search;
        private UILabel _lost, _none;
        /// <summary>What there is to choose from now. The asset's own picture comes before them.</summary>
        private readonly List<PictureFile> _choices = new List<PictureFile>();
        /// <summary>The objects that have the same picture as the one on the card.</summary>
        private List<StoredObject> _same = new List<StoredObject>();
        private bool _everywhere, _listed;
        /// <summary>Each of several things gets a picture of its own.</summary>
        private bool _each;
        private Texture _assetPicture;
        private Pixels _assetSmall;
        private string _pictureHelp;

        private void BuildPicture(View v)
        {
            Part lost = AddPart(v, 0, 36, delegate { return Lost(E.Main) != null; });
            _lost = _kit.Label(lost.Panel, "", 13, false, UiKit.Accent, 0, 0, Inner, 36, UIHorizontalAlignment.Left);

            // One or all with the same picture. Only when there are others.
            Func<bool> others = delegate { return _same.Count > E.Chosen.Count; };
            UIPanel scope = AddPart(v, FoldGap, ChoiceHigh, others).Panel;
            UIButton[] both = Segments(scope, 0, Inner, new string[] { Text.OnlyThis, "" }, new string[] { Text.OnlyThisHelp, Text.EverywhereHelp }, delegate(int i) { _everywhere = i == 1; if (_everywhere) _each = false; });

            AddChoices(v, FoldGap, null, Text.Picturings, Text.PicturingsHelp, delegate { return _each ? 1 : 0; }, delegate(int i) { _each = i == 1; if (_each) _everywhere = false; }, delegate { return E.Chosen.Count > 1; });
            _search = AddSearch(v, FoldGap, delegate { List(true); }, null);
            AddChoices(v, FoldGap, null, Text.Sources, Text.SourcesHelp, delegate { return S.Source; }, delegate(int i) { S.Source = i; _studio.SaveSoon(); List(true); }, null);

            Part area = AddPart(v, Between, PictureGrid.High(Inner, GridRows), null);
            _grid = new PictureGrid(_kit, area.Panel, Inner, GridRows, GridCell)
            {
                PictureAt = delegate(int i) { return i == 0 ? _assetSmall : _studio.Small.Of(_choices[i - 1]); },
                WordAt = delegate(int i) { return i == 0 ? Text.OwnPictureTile : null; },
                // The mouse can still leave a picture after nothing is chosen any more.
                IsChosen = delegate(int i) { return E.Main != null && (i == 0 ? !E.Main.HasPicture : E.Main.HasPicture && E.Main.Picture == _choices[i - 1].Name); },
                Clicked = PutPicture,
                Pointed = delegate(int i) { _pictureHelp = i < 0 ? null : i == 0 ? Text.OwnPictureHelp : About(_choices[i - 1]); Point(_pictureHelp == null ? (Func<string>)null : delegate { return _pictureHelp; }, null); }
            };
            _none = _kit.Label(area.Panel, "", 13, false, UiKit.Soft, 0, 80, Inner, 20, UIHorizontalAlignment.Center);

            Func<bool> plain = delegate { return Shapes.Known(E.Main.Asset) != null; };
            AddSwitch(v, Between, Text.Once, Text.OnceHelp, delegate { return E.Main.FixedPicture; }, delegate(bool on) { E.Do(Text.StepRepeat, delegate(StoredObject o) { if (Shapes.Known(o.Asset) != null) o.FixedPicture = on; }); E.End(); }, plain);
            AddRow(v, RowGap, new Number
            {
                Name = Text.RepeatEvery, Help = Text.RepeatHelp, Unit = " m", Way = Number.Ways.Growing, From = 1f, To = 64f, Least = 1f, Most = 1000f, Step = 1f, Decimals = 0, Fine = 1f,
                Read = delegate { return E.Main.Tiling == 0 ? Shapes.Usual : E.Main.Tiling; },
                Write = delegate(float m) { E.Do(Text.StepRepeat, delegate(StoredObject o) { if (Shapes.Known(o.Asset) != null) o.Tiling = Mathf.RoundToInt(m); }); }
            }, delegate { return plain() && !E.Main.FixedPicture; });
            AddButtons(v, Between, null, new string[] { Text.MyFolder, Text.LookAgain }, new string[] { Text.MyFolderHelp, Text.LookForPicturesHelp }, _studio.OpenPictures, delegate { _studio.LookForPictures(); _listed = false; });

            v.Opened = delegate { _everywhere = _each = false; };
            v.Refresh.Insert(0, delegate
            {
                FindSame();
                both[1].text = UiKit.Airy(string.Format(Text.Everywhere, Count(_same.Count)));
                both[0].text = E.Chosen.Count == 1 ? Text.OnlyThis : Text.OnlyThese;
                Mark(both, _everywhere ? 1 : 0);
                string gone = Lost(E.Main);
                if (gone != null) _lost.text = _kit.FitBox(string.Format(Text.PictureIsGone, gone), 13, Inner, 36);
                ShowAssetPicture();
                if (!_listed) List(false); else _grid.Refresh();
            });
            v.Tick += delegate
            {
                _grid.Tick();
                if (_studio.Small.Tick()) _grid.Refresh();
                if (!_listed && Library.IsReady) List(false);
            };
        }

        /// <summary>The name of a picture that is not on this computer, or null.</summary>
        private static string Lost(StoredObject o)
        {
            if (!o.HasPicture || !PictureIndex.Names(o.Picture) || !Library.IsReady || Library.Index.Find(o.Picture) != null) return null;
            return o.Picture.Substring(o.Picture.LastIndexOfAny(new char[] { '/', '\\' }) + 1);
        }

        private void FindSame()
        {
            StoredObject main = E.Main;
            Predicate<StoredObject> looksSame = delegate(StoredObject o) { return main.HasPicture ? o.HasPicture && o.Picture == main.Picture : !o.HasPicture && o.Asset == main.Asset; };
            _same = _studio.Record.Objects.FindAll(looksSame);
            // What still belongs to the game is not among them.
            foreach (StoredObject o in E.Chosen) if (E.OriginalOf(o) != null && looksSame(o)) _same.Add(o);
            if (_same.Count <= E.Chosen.Count) _everywhere = false;
        }

        /// <summary>The asset's own picture is on the graphics card, so it is read from there.</summary>
        private void ShowAssetPicture()
        {
            Asset asset = _studio.Drawing.AssetOf(E.Main);
            Texture picture = asset == null ? null : asset.Material.mainTexture;
            if (picture == _assetPicture) return;
            _assetPicture = picture;
            _assetSmall = picture == null ? null : Pictures.Read(picture, SmallPictures.Side, SmallPictures.Side);
            if (_assetSmall != null) for (int i = 0; i < _assetSmall.Colors.Length; i++) _assetSmall.Colors[i].a = 255;
        }

        /// <summary>Finds the pictures that fit what the player has typed and chosen.</summary>
        /// <param name="top">True starts at the top again.</param>
        private void List(bool top)
        {
            _choices.Clear();
            _listed = Library.IsReady;
            if (_listed)
            {
                Dictionary<string, bool> used = null;
                if (S.Source == 3)
                {
                    used = new Dictionary<string, bool>();
                    foreach (StoredObject o in _studio.Record.Objects) if (o.HasPicture && o.Picture != null) used[o.Picture] = true;
                }
                string[] words = _search.Words.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (PictureFile p in Library.Index.Pictures)
                {
                    if (S.Source == 1 && p.Pack != null || S.Source == 2 && p.Pack == null || used != null && !used.ContainsKey(p.Name)) continue;
                    if (Array.TrueForAll(words, delegate(string w) { return p.Name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0; })) _choices.Add(p);
                }
                _search.Hint.text = UiKit.Airy(string.Format(Text.SearchPictures, Count(Library.Index.Pictures.Count)));
            }
            _none.text = !_listed ? Text.LookingForPictures : _choices.Count == 0 ? _search.Words.Length > 0 ? Text.NoPictures : Text.NoneHere : "";
            _grid.Show(_choices.Count + 1, top);
        }

        private void PutPicture(int i)
        {
            string name = i == 0 ? null : _choices[i - 1].Name;
            Dictionary<StoredObject, string> each = null;
            if (_each && i > 0 && E.Chosen.Count > 1)
            {
                // The first one gets the picture that was clicked, and the others those that follow it. After the last picture comes the first.
                each = new Dictionary<StoredObject, string>();
                foreach (StoredObject o in _studio.InOrder()) each[o] = _choices[(i - 1 + each.Count) % _choices.Count].Name;
            }
            bool gone = false;
            E.Do(Text.StepPicture, _everywhere ? _same : new List<StoredObject>(E.Chosen), delegate(StoredObject o) { gone |= Pen.PutPicture(o, each != null ? each[o] : name); });
            E.End();
            if (gone) _studio.Say(Text.FieldGone);
            _studio.Rest();
        }

        private static string About(PictureFile p)
        {
            string name = p.Name.Substring(p.Name.LastIndexOf('/') + 1);
            int wide, high;
            if (!Png.Size(p.Path, out wide, out high)) return name;
            return p.Pack == null ? string.Format(Text.MyPictureAbout, name, wide, high) : string.Format(Text.PictureAbout, name, p.Pack, wide, high);
        }

        // Color

        private float _hue, _much, _bright;
        /// <summary>The color the sliders stand for.</summary>
        private int _shade = Shade.None;

        /// <summary>Whether the color goes from one to another over what is chosen. The player can only ask for it when there are several.</summary>
        public bool IsFading { get { return Page == Page.Color && _fades && E.Chosen.Count > 1 && !E.IsFixed; } }
        private bool _fades;
        /// <summary>The end that the sliders are for: 0 where it begins, and 1 where it ends.</summary>
        public int EndNow { get { return _end; } set { if (_end == value) return; _end = value; Refresh(); } }
        private int _end;

        /// <summary>The color the page is about.</summary>
        private int ColorNow { get { return _studio.ColorOf(!IsFading ? E.Main : _end == 0 ? _studio.FadeNow.First : _studio.FadeNow.Last); } }

        private void BuildColor(View v)
        {
            AddChoices(v, 0, null, Text.Colorings, Text.ColoringsHelp, delegate { return _fades ? 1 : 0; }, delegate(int i) { _fades = i == 1; _end = 0; }, delegate { return E.Chosen.Count > 1; });
            UIPanel ends = AddPart(v, FoldGap, SwatchSize, delegate { return IsFading; }).Panel;
            _kit.Cells.Band(ends, FadeCell, SwatchSize + CardGap, 4, Inner - 2 * (SwatchSize + CardGap), SwatchSize - 8);
            UIButton[] two = new UIButton[2];
            UISlicedSprite[] frames = new UISlicedSprite[2];
            for (int i = 0; i < 2; i++)
            {
                int which = i;
                two[i] = _kit.Button(ends, "", 12, i * (Inner - SwatchSize), 0, SwatchSize, SwatchSize, delegate { EndNow = which; });
                two[i].normalBgSprite = two[i].hoveredBgSprite = two[i].pressedBgSprite = two[i].focusedBgSprite = UiKit.Box;
                frames[i] = _kit.Shape(two[i], UiKit.Thin, UiKit.Line, 0, 0, SwatchSize, SwatchSize);
                Explain(two[i], Text.EndHelps[i]);
            }

            UIPanel top = AddPart(v, Between, SwatchHigh, null).Panel;
            UISlicedSprite now = _kit.Shape(top, UiKit.Box, UiKit.Light, 0, 0, SwatchHigh, SwatchHigh);
            _kit.Shape(top, UiKit.Thin, UiKit.Line, 0, 0, SwatchHigh, SwatchHigh);
            UISlicedSprite edge;
            _kit.Label(top, "#", 14, false, UiKit.Soft, SwatchHigh + 14, 13, 12, ChoiceHigh, UIHorizontalAlignment.Left);
            UITextField hex = _kit.Field(top, 14, SwatchHigh + 28, 13, 88, ChoiceHigh, 8, out edge);
            hex.maxLength = 7;
            hex.selectOnFocus = true;
            hex.eventTextSubmitted += delegate(UIComponent c, string text)
            {
                int color = Shade.Read(text);
                if (color != Shade.None && (color != ColorNow || !IsFading && E.Main.Color == null)) { Give(color); E.End(); Remember(color); }
                Refresh();
            };
            Explain(hex, Text.HexHelp);
            UIButton none = _kit.Framed(top, Text.AssetColor, 12.5f, Inner - 110, 13, 110, ChoiceHigh, delegate { E.Do(Text.StepColor, delegate(StoredObject o) { o.Color = null; }); E.End(); });
            Explain(none, Text.AssetColorHelp);
            UIButton swap = _kit.Framed(top, Text.SwapEnds, 12.5f, Inner - 110, 13, 110, ChoiceHigh, delegate { _studio.SwapFade(); });
            Explain(swap, Text.SwapEndsHelp);

            Part own = AddSwatches(v, Text.OwnColors, Text.OwnColorsHelp, delegate { return Studio.ColorsOf(E.Main); });
            UIButton mix = Link(own.Panel, Text.MixColors, Inner - 160, 0, 160, UIHorizontalAlignment.Right, delegate { _studio.MixColors(); });
            Explain(mix, Text.MixColorsHelp);

            UISlider[] sliders = new UISlider[3];
            for (int i = 0; i < 3; i++) sliders[i] = ColorSlider(v, i, null);
            AddSwatches(v, Text.Recent, Text.RecentHelp, delegate { return S.Recent; });

            // Someone who comes back to a fade goes on with it.
            v.Opened = delegate { _fades = E.Mark is Studio.Fade; _end = 0; };
            v.Refresh.Insert(0, delegate
            {
                int color = ColorNow;
                bool fades = IsFading, all = true;
                foreach (StoredObject o in E.Chosen) if (o.Color != null) { all = false; break; }
                now.color = To(color);
                if (!hex.hasFocus) hex.text = !fades && E.Main.Color == null ? "" : Shade.Write(color);
                none.isVisible = !fades;
                none.isEnabled = !all;
                none.opacity = !all ? 1f : 0.4f;
                swap.isVisible = fades;
                mix.isVisible = !fades && E.Chosen.Count > 1;
                ShowMixer(sliders, color);
                if (!fades) return;
                int from = _studio.ColorOf(_studio.FadeNow.First), to = _studio.ColorOf(_studio.FadeNow.Last);
                _kit.Cells.ShowBand(FadeCell, delegate(float x) { return To(Shade.Mix(from, to, x)); });
                for (int i = 0; i < 2; i++)
                {
                    two[i].color = two[i].hoveredColor = two[i].pressedColor = two[i].focusedColor = To(i == 0 ? from : to);
                    frames[i].spriteName = i == _end ? UiKit.Thick : UiKit.Thin;
                    frames[i].color = i == _end ? UiKit.Accent : UiKit.Line;
                }
            });
            v.Tick += RememberMixed;
        }

        private bool _mixed;

        /// <summary>A color counts as used when the slider is let go.</summary>
        private void RememberMixed()
        {
            if (!_mixed || Input.GetMouseButton(0) || _changing) return;
            _mixed = false;
            Remember(_shade);
        }

        /// <summary>Lets the three sliders stand for a color.</summary>
        private void ShowMixer(UISlider[] sliders, int color)
        {
            if (color != _shade)
            {
                _shade = color;
                Shade.ToHue(color, ref _hue, ref _much, out _bright);
            }
            _filling = true;
            sliders[0].value = _hue;
            sliders[1].value = _much;
            sliders[2].value = _bright;
            _filling = false;
            _kit.Cells.ShowBand(BandCell, delegate(float x) { return To(Shade.FromHue(Mathf.Min(x, 0.9999f), 1f, 1f)); });
            _kit.Cells.ShowBand(BandCell + 1, delegate(float x) { return To(Shade.FromHue(_hue, x, _bright)); });
            _kit.Cells.ShowBand(BandCell + 2, delegate(float x) { return To(Shade.FromHue(_hue, _much, x)); });
        }

        /// <param name="which">The color itself, how much of it there is, or how bright it is.</param>
        private UISlider ColorSlider(View v, int which, Func<bool> needed)
        {
            UIPanel block = AddPart(v, which == 0 ? Between + 2 : RowGap, RowHigh, needed).Panel;
            _kit.Label(block, which == 0 ? Text.Hue : which == 1 ? Text.Much : Text.Bright, 14, false, UiKit.Light, 0, 0, 200, 20, UIHorizontalAlignment.Left);
            _kit.Cells.Band(block, BandCell + which, 0, TrackTop - 4, Inner, 8);
            UISlider s = UiKit.Add<UISlider>(block);
            s.atlas = _kit.Atlas;
            // The knob stands with its middle at the ends of the band.
            _kit.Put(s, 0, TrackTop - 11, Inner, 22);
            s.minValue = 0f;
            s.maxValue = 1f;
            s.stepSize = 0f;
            s.enableMouseWheel = false;
            UISlicedSprite knob = _kit.Shape(s, UiKit.Dot, UiKit.Ground, 0, 3, 16, 16);
            _kit.Shape(knob, UiKit.Dot, UiKit.Light, 2.5f, 2.5f, 11, 11);
            s.thumbObject = knob;
            s.eventValueChanged += delegate(UIComponent c, float at) { if (!_filling) Mix(which, at); };
            block.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e)
            {
                e.Use();
                _changingUntil = Time.realtimeSinceStartup + WheelTime;
                Mix(which, Mathf.Clamp01((which == 0 ? _hue : which == 1 ? _much : _bright) + (e.wheelDelta > 0f ? 0.01f : -0.01f)));
            };
            Explain(block, Text.ColorSliderHelp);
            return s;
        }

        private void Mix(int which, float at)
        {
            if (which == 0) _hue = at; else if (which == 1) _much = at; else _bright = at;
            With(_kit);
            // The sliders stay where they are, also when the color has become grey.
            _shade = Shade.FromHue(_hue, _much, _bright);
            _changing = _mixed = true;
            _changingUntil = Mathf.Max(_changingUntil, Time.realtimeSinceStartup);
            Give(_shade);
        }

        private void Give(int color)
        {
            if (Page == Page.Text) Pen.Paint(color);
            else if (IsFading) _studio.ChangeFade(_end, color);
            else E.Do(Text.StepColor, delegate(StoredObject o) { Studio.Paint(o, color); });
        }

        private void Remember(int color)
        {
            S.Use(color);
            _studio.SaveSoon();
            Refresh();
        }

        internal static Color32 To(int c) { return new Color32((byte)Shade.Red(c), (byte)Shade.Green(c), (byte)Shade.Blue(c), 255); }
    }
}
