using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>The page behind the card, with what is chosen and how to choose more or less of it. Also what the mouse can choose, and the layers.</summary>
    public sealed partial class Panel
    {
        private const int MostBunches = 8;
        /// <summary>Room for the small button at the end of a row.</summary>
        private const float RowEnd = 30;

        private void BuildChosen(View v)
        {
            Func<bool> several = delegate { return _studio.Bunches.Count > 1; };
            Title(v, 0, Text.ChosenNow, several);
            Part part = AddPart(v, 4, MostBunches * LineHigh, several);
            UIButton[] rows = new UIButton[MostBunches], ends = new UIButton[MostBunches];
            UILabel[] counts = new UILabel[MostBunches];
            Scroller scroller = null;
            Action fill = delegate
            {
                List<Studio.Bunch> all = _studio.Bunches;
                for (int i = 0; i < MostBunches; i++)
                {
                    int at = scroller.First + i;
                    rows[i].isVisible = ends[i].isVisible = at < all.Count;
                    if (at >= all.Count) continue;
                    counts[i].text = Count(all[at].Objects.Count);
                    rows[i].text = _kit.Fit(all[at].Name, 14, false, Inner - RowEnd - 26 - _kit.Measure(counts[i].text, 13, false));
                }
            };
            for (int i = 0; i < MostBunches; i++)
            {
                int row = i;
                rows[i] = ListRow(part.Panel, i, Inner - RowEnd + 8, delegate { _studio.Keep(_studio.Bunches[scroller.First + row]); });
                counts[i] = _kit.Label(rows[i], "", 13, false, UiKit.Soft, 0, 0, Inner - RowEnd, LineHigh, UIHorizontalAlignment.Right);
                ends[i] = _kit.IconButton(part.Panel, UiKit.Close, Inner - 24, i * LineHigh + 1, delegate { _studio.LetGo(_studio.Bunches[scroller.First + row]); });
                Explain(rows[i], Text.KeepHelp);
                Explain(ends[i], Text.LetGoHelp);
            }
            scroller = new Scroller(_kit, part.Panel, Inner, LineHigh, MostBunches, 1, fill);
            v.Refresh.Add(delegate
            {
                int many = Math.Min(MostBunches, _studio.Bunches.Count);
                part.High = many * LineHigh;
                if (many > 1) scroller.Show(_studio.Bunches.Count, many, false);
            });
            v.Tick += scroller.Tick;

            AddLine(v, FoldGap, Text.BetweenThem, Text.BetweenThemHelp, delegate { return E.Chosen.Count == 2 ? Units.Length(_studio.Between) : ""; }, null, null, delegate { return E.Chosen.Count == 2; });
            Func<bool> one = delegate { return !several(); };
            AddLine(v, 0, Text.From, Text.FromHelp, delegate { return PackageOf(E.Main) != 0 ? Text.FromWorkshop : Shapes.Known(E.Main.Asset) != null ? Text.FromHere : Text.FromTheGame; }, delegate { return PackageOf(E.Main) != 0 ? UiKit.Next : ""; },
                delegate { if (PackageOf(E.Main) != 0) MissingList.OpenPackage(PackageOf(E.Main)); }, one);

            AddRule(v);
            Title(v, 12, Text.ChooseLike, null);
            // The layer is the last one.
            string[] names = Array.FindAll(Text.Likes, delegate(string s) { return s != Text.Likes[(int)Same.Layer] || S.Has(Function.Layers); });
            UIButton[] likes = AddButtons(v, 6, null, names, new string[names.Length], Array.ConvertAll<string, Action>(names, delegate(string s) { Same what = (Same)Array.IndexOf(Text.Likes, s); return delegate { _studio.ChooseLike(what); }; }));
            for (int i = 0; i < likes.Length; i++)
            {
                Same what = (Same)i;
                Explain(likes[i], delegate
                {
                    int n = _studio.Like(what).Count;
                    return n <= E.Chosen.Count ? Text.NoOthers : string.Format(Text.LikesHelp[(int)what], Count(n));
                }, null);
            }
            if (S.Has(Function.Layers)) v.Refresh.Add(delegate
            {
                // Everything without a layer has nothing in common.
                bool layer = E.Main.Layer != 0;
                likes[(int)Same.Layer].isEnabled = layer;
                likes[(int)Same.Layer].opacity = layer ? 1f : 0.4f;
            });
        }

        /// <summary>One row of a list that can be clicked. Its background is a little wider than its text.</summary>
        private UIButton ListRow(UIComponent parent, int row, float wide, Action click)
        {
            UIButton b = _kit.Button(parent, "", 14, -8, row * LineHigh, wide, LineHigh, click);
            b.textHorizontalAlignment = UIHorizontalAlignment.Left;
            _kit.Inset(b, 8, 8);
            return b;
        }

        /// <summary>The number of the Workshop package that an object's asset comes from, or 0.</summary>
        private static ulong PackageOf(StoredObject o)
        {
            // Boxes and squares are named after the old mod, but they are ours.
            return Shapes.Known(o.Asset) != null ? 0 : Missing.Number(o.Asset);
        }

        // What the mouse can choose

        private void BuildTaking(View v)
        {
            AddRule(v);
            Part line = AddFold(v, FoldGap, TakeFold, Text.CanBeClicked, Text.CanBeClickedHelp, delegate { string not = LeftOut(); return not == null ? Text.Everything : string.Format(Text.NotThese, not); });
            v.Refresh.Add(delegate { line.Value.textColor = LeftOut() == null ? UiKit.Soft : UiKit.Accent; });
            Func<bool> open = IsOpened(TakeFold);
            AddChips(v, FoldGap, Text.OfTheGame, new string[] { Text.Sorts[0], Text.Sorts[1] }, new string[] { Standing.HasProps ? Text.TakeHelp : Text.PropsElsewhere, Text.TakeHelp }, delegate(int i) { return i == 0 ? S.TakeProps && Standing.HasProps : S.TakeBuildings; },
                delegate(int i, bool on) { if (i == 0) S.TakeProps = on; else S.TakeBuildings = on; _studio.SaveSoon(); }, open);
            Chips(v, Between, Text.Objects, 0, 2, open);
            Chips(v, CardGap, null, 2, 2, open);
            Chips(v, CardGap, null, 4, 1, open);
            if (S.Has(Function.Groups)) AddChoices(v, Between, Text.Groups, Text.GroupWays, Text.GroupWaysHelp, delegate { return S.OneByOne ? 1 : 0; }, delegate(int i) { S.OneByOne = i == 1; _studio.SaveSoon(); }, open);
        }

        private void Chips(View v, float gap, string title, int first, int count, Func<bool> needed)
        {
            string[] names = new string[count], help = new string[count];
            for (int i = 0; i < count; i++) { names[i] = Text.Sorts[first + i]; help[i] = Text.TakeHelp; }
            AddChips(v, gap, title, names, help, delegate(int i) { return _studio.Takes((Sort)(first + i)); }, delegate(int i, bool on) { _studio.Take((Sort)(first + i), on); }, needed);
        }

        /// <summary>What the mouse cannot choose now, or null when that is nothing.</summary>
        private string LeftOut()
        {
            List<string> not = new List<string>();
            for (int i = 0; i < Settings.SortCount; i++) if (!_studio.Takes((Sort)i)) not.Add(Text.Sorts[i].ToLowerInvariant());
            if (!S.TakeProps || !Standing.HasProps) not.Add(Text.PropsOfGame);
            if (!S.TakeBuildings) not.Add(Text.BuildingsOfGame);
            return not.Count == 0 ? null : string.Join(", ", not.ToArray());
        }

        // The layers

        /// <summary>The layer the player has clicked on the start page, or 0.</summary>
        private uint _layer;
        private UIButton[] _layerRows;
        private Scroller _layerScroller;

        /// <summary>The layers of the city, each with an eye to hide it.</summary>
        private void BuildLayers(View v)
        {
            List<StoredLayer> layers = _studio.Record.Layers;
            if (!S.Has(Function.Layers)) return;
            Func<bool> any = delegate { return layers.Count > 0; }, picked = delegate { return layers.Exists(delegate(StoredLayer l) { return l.Id == _layer; }); };
            Title(v, 10, Text.Layers, any);
            Part part = AddPart(v, 4, MostLayers * LineHigh, any);
            UIButton[] rows = _layerRows = new UIButton[MostLayers], eyes = new UIButton[MostLayers];
            UILabel[] counts = new UILabel[MostLayers];
            Scroller scroller = null;
            Dictionary<uint, int> full = null;
            Action fill = delegate
            {
                for (int i = 0; i < MostLayers; i++)
                {
                    int at = scroller.First + i, n;
                    rows[i].isVisible = eyes[i].isVisible = at < layers.Count;
                    if (at >= layers.Count) continue;
                    full.TryGetValue(layers[at].Id, out n);
                    counts[i].text = Count(n);
                    rows[i].text = _kit.Fit(layers[at].Name ?? "", 14, false, Inner - RowEnd - 26 - _kit.Measure(counts[i].text, 13, false));
                    UiKit.Choose(rows[i], layers[at].Id == _layer);
                    UiKit.Ink(rows[i], layers[at].Hidden ? UiKit.Faint : UiKit.Light);
                    UiKit.ShowIcon(eyes[i], layers[at].Hidden ? UiKit.NoEye : UiKit.Eye);
                }
            };
            for (int i = 0; i < MostLayers; i++)
            {
                int row = i;
                rows[i] = ListRow(part.Panel, i, Inner - RowEnd + 8, delegate { uint id = layers[scroller.First + row].Id; _layer = _layer == id ? 0 : id; Refresh(); });
                counts[i] = _kit.Label(rows[i], "", 13, false, UiKit.Soft, 0, 0, Inner - RowEnd, LineHigh, UIHorizontalAlignment.Right);
                eyes[i] = _kit.IconButton(part.Panel, UiKit.Eye, Inner - 24, i * LineHigh + 1, delegate { _studio.HideLayer(layers[scroller.First + row]); });
                Explain(rows[i], Text.LayerRowHelp);
                Explain(eyes[i], delegate { int at = scroller.First + row; return at < layers.Count && layers[at].Hidden ? Text.ShowLayer : Text.HideLayer; }, null);
            }
            _layerScroller = scroller = new Scroller(_kit, part.Panel, Inner, LineHigh, MostLayers, 1, fill);
            v.Refresh.Add(delegate
            {
                int many = Math.Min(MostLayers, layers.Count);
                if (many == 0) return;
                full = _studio.InLayers();
                part.High = many * LineHigh;
                scroller.Show(layers.Count, many, false);
            });
            v.Tick += scroller.Tick;
            AddButtons(v, CardGap, picked, new string[] { Text.ChooseLayer, Text.Rename, Text.MoveUp, Text.MoveDown, Text.Remove }, new string[] { Text.ChooseLayerHelp, Text.RenameHelp, Text.MoveUpHelp, Text.MoveDownHelp, Text.RemoveLayerHelp },
                delegate { _studio.ChooseLayer(layers.Find(IsPicked)); }, delegate { NameLayer(); }, delegate { ShiftLayer(-1); }, delegate { ShiftLayer(1); }, delegate { _studio.RemoveLayer(_layer); _layer = 0; });
        }

        private bool IsPicked(StoredLayer l) { return l.Id == _layer; }

        private void ShiftLayer(int by)
        {
            _studio.MoveLayer(_layer, by);
            Refresh();
            _layerScroller.See(_studio.Record.Layers.FindIndex(IsPicked));
        }

        private void NameLayer()
        {
            int at = _studio.Record.Layers.FindIndex(IsPicked);
            _layerScroller.See(at);
            uint id = _layer;
            Name(_layerRows[at - _layerScroller.First], _studio.Record.Layers[at].Name, delegate(string name) { _studio.NameLayer(id, name); });
        }
    }
}
