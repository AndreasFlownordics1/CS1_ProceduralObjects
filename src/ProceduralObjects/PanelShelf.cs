using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The list of what the player has kept, and the button that keeps something.</summary>
    public sealed partial class Panel
    {
        private const float KeptHigh = 44, KeptPicture = 36, KeptLeft = 8 + KeptPicture + 10, KeptWide = Inner + 8 - KeptLeft - 34;
        /// <summary>With more things than this, there is a field to search in.</summary>
        private const int MostKept = 6, SearchFrom = 9;
        private const int ShelfFold = 16, ShelfCell = FadeCell + 1;

        /// <summary>One line of the list on the screen.</summary>
        private sealed class KeptRow
        {
            public UIButton Button, More;
            public UISlicedSprite Icon;
            public UILabel Name, About;
        }

        private Shelf Shelf { get { return _studio.Shelf; } }
        /// <summary>The one whose other choices are shown, or null.</summary>
        private Kept _kept;
        private int _shelfSeen = -1;

        /// <summary>A line on the first page that folds out to a list. Everything after it makes room for it.</summary>
        private void BuildShelf(View v)
        {
            if (!S.Has(Function.Keep)) return;
            AddFold(v, Between, ShelfFold, Text.MyThings, Text.MyThingsHelp, delegate { return Shelf.IsReady && Shelf.All.Count > 0 ? Count(Shelf.All.Count) : ""; });
            Func<bool> open = IsOpened(ShelfFold);
            List<Kept> found = new List<Kept>();
            KeptRow[] rows = new KeptRow[MostKept];
            Scroller scroller = null;
            Search search = null;
            bool top = false;
            Action find = delegate
            {
                found.Clear();
                string[] words = search.Words.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (Kept k in Shelf.All)
                {
                    string name = k.Name;
                    if (Array.TrueForAll(words, delegate(string w) { return name.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0; })) found.Add(k);
                }
            };
            search = AddSearch(v, CardGap, delegate { top = true; if (scroller != null) Refresh(); }, delegate { return open() && Shelf.All.Count >= SearchFrom; });
            search.Hint.text = Text.SearchThings;
            Part list = AddPart(v, CardGap, MostKept * KeptHigh, delegate { return open() && found.Count > 0; });
            Action fill = delegate
            {
                // What is asked for last is read first, so the one at the top comes first.
                for (int i = MostKept - 1; i >= 0; i--)
                {
                    int at = scroller.First + i;
                    rows[i].Button.isVisible = rows[i].More.isVisible = at < found.Count;
                    if (at < found.Count) Show(rows[i], ShelfCell + i, found[at]);
                }
            };
            Func<int, Kept> kept = delegate(int row) { int at = scroller.First + row; return at < found.Count ? found[at] : null; };
            for (int i = 0; i < MostKept; i++)
            {
                int row = i;
                KeptRow r = rows[i] = new KeptRow();
                r.Button = _kit.Button(list.Panel, "", 14, -8, i * KeptHigh, Inner + 8, KeptHigh, delegate { Kept k = kept(row); if (k != null) _studio.Fetch(k, k.Stays); });
                _kit.Shape(r.Button, UiKit.Box, UiKit.Raise, 8, (KeptHigh - KeptPicture) / 2, KeptPicture, KeptPicture);
                r.Icon = _kit.Shape(r.Button, UiKit.Cube, UiKit.Faint, 8 + (KeptPicture - UiKit.LargeIcon) / 2, (KeptHigh - UiKit.LargeIcon) / 2, UiKit.LargeIcon, UiKit.LargeIcon);
                _kit.Cells.Sprite(r.Button, ShelfCell + i, 8, (KeptHigh - KeptPicture) / 2, KeptPicture, KeptPicture);
                r.Name = _kit.Label(r.Button, "", 14, false, UiKit.Light, KeptLeft, 5, KeptWide, 19, UIHorizontalAlignment.Left);
                r.About = _kit.Label(r.Button, "", 12, false, UiKit.Soft, KeptLeft, 23, KeptWide, 16, UIHorizontalAlignment.Left);
                r.More = _kit.IconButton(list.Panel, UiKit.OthersIcon, Inner - 30, i * KeptHigh + (KeptHigh - UiKit.IconSize) / 2, delegate { Kept k = kept(row); _kept = _kept == k ? null : k; Refresh(); });
                Explain(r.Button, delegate { Kept k = kept(row); return k == null ? null : k.Stays ? Text.FetchHomeHelp : Text.FetchHelp; }, null);
                Explain(r.More, Text.OtherChoices);
            }
            scroller = new Scroller(_kit, list.Panel, Inner, KeptHigh, MostKept, 1, fill);
            v.Refresh.Insert(0, delegate
            {
                if (_kept != null && !Shelf.All.Contains(_kept)) _kept = Shelf.All.Find(delegate(Kept k) { return k.Path == _kept.Path; });
                if (!open()) return;
                find();
                int many = Math.Min(MostKept, found.Count);
                list.High = many * KeptHigh;
                if (many == 0) return;
                scroller.Show(found.Count, many, top);
                top = false;
                int news = Shelf.Newest == null ? -1 : found.IndexOf(Shelf.Newest);
                if (news < 0) return;
                scroller.See(news);
                Shelf.Newest = null;
            });
            v.Tick += delegate
            {
                scroller.Tick();
                if (_shelfSeen == Shelf.Version) return;
                _shelfSeen = Shelf.Version;
                Refresh();
            };

            Func<bool> any = delegate { return open() && _kept != null && found.Contains(_kept); }, own = delegate { return any() && _kept.IsOwn; }, placed = delegate { return any() && _kept.HasPlaces; };
            Action other = delegate { _studio.Fetch(_kept, !_kept.Stays); }, page = delegate { MissingList.OpenPackage(_kept.Package); }, delete = delegate { _studio.AskDelete(_kept); };
            Action rename = delegate
            {
                int at = found.IndexOf(_kept);
                scroller.See(at);
                Kept k = _kept;
                Name(rows[at - scroller.First].Name, 14f, k.Name, delegate(string name) { _studio.Rename(k, name); });
            };
            AddButtons(v, FoldGap, delegate { return placed() && !_kept.Stays; }, new string[] { Text.WhereItStood }, new string[] { Text.WhereItStoodHelp }, other);
            AddButtons(v, FoldGap, delegate { return placed() && _kept.Stays; }, new string[] { Text.WhereILook }, new string[] { Text.WhereILookHelp }, other);
            AddButtons(v, CardGap, own, new string[] { Text.Rename, Text.DeleteKept }, new string[] { Text.RenameKeptHelp, Text.DeleteKeptHelp }, rename, delete);
            AddButtons(v, CardGap, delegate { return any() && _kept.Package != 0; }, new string[] { Text.ItsPage }, new string[] { Text.ItsPageHelp }, page);
            AddInstead(v, own);

            UILabel none = AddWords(v, CardGap, Text.NothingKept, delegate { return open() && Shelf.IsReady && Shelf.All.Count == 0; });
            none.textColor = UiKit.Soft;
            Func<string> names = delegate { return string.Format(Text.BrokenThingsHelp, string.Join(", ", Shelf.Broken.ConvertAll<string>(Path.GetFileName).ToArray())); };
            Part broken = AddLine(v, CardGap, Text.BrokenThings, names, null, delegate { return Count(Shelf.Broken.Count); }, null, null, delegate { return open() && Shelf.Broken.Count > 0; });
            broken.Value.textColor = UiKit.Accent;
            AddButtons(v, Between, open, new string[] { Text.ThingsFolder, Text.LookAgain }, new string[] { Text.ThingsFolderHelp, Text.LookForThingsHelp }, delegate { MissingList.OpenFolder(Library.Things); }, delegate { Library.Forget(); Shelf.Forget(); });
        }

        private void Show(KeptRow r, int cell, Kept k)
        {
            Shelf.See(k);
            r.Name.text = _kit.Fit(k.Name, 14, false, KeptWide);
            r.About.text = _kit.Fit(About(k), 12, false, KeptWide);
            r.About.textColor = k.IsRead && (k.Count == 0 || k.Missing.Things.Count > 0) ? UiKit.Accent : UiKit.Soft;
            r.Icon.isVisible = k.Picture == null;
            _kit.Cells.Show(cell, k.Picture, 0f);
            UiKit.Choose(r.Button, k == _kept);
        }

        /// <summary>What it is, and what it lacks.</summary>
        private static string About(Kept k)
        {
            List<string> all = new List<string>();
            if (k.IsRead) all.Add(k.Count == 0 ? Text.NothingInIt : MissingList.Objects(k.Count));
            if (k.IsRead && k.Count > 0)
            {
                if (k.Missing.Hidden > 0) all.Add(k.Missing.Hidden == k.Count ? Text.NoneShown : string.Format(Text.SomeShown, Count(k.Missing.Hidden)));
                else if (k.Missing.Plain > 0) all.Add(Text.LacksPictures);
            }
            if (!k.IsOwn) all.Add(Text.CameWith);
            return string.Join(", ", all.ToArray());
        }

        /// <summary>Lets a thing be used each time the player makes an object of its asset.</summary>
        private void AddInstead(View v, Func<bool> own)
        {
            UIButton b = AddSwitch(v, FoldGap, "", null, delegate { return own() && _kept.Instead != null; }, delegate(bool on) { _studio.UseInstead(_kept, on); }, delegate { return own() && _kept.IsRead && (_kept.Leader ?? _kept.Instead) != null; });
            Func<string> asset = delegate { return Missing.Tidy(_kept.Instead ?? _kept.Leader); };
            v.Refresh.Add(delegate { if (own() && _kept.IsRead && (_kept.Leader ?? _kept.Instead) != null) b.text = _kit.Fit(string.Format(Text.InPlaceOf, asset()), 14, false, Inner - UiKit.SwitchWidth - 12); });
            Explain(b, delegate
            {
                string key = _studio.Keys.Name(Command.Open);
                return !own() ? null : string.Format(key == null ? Text.InPlaceNoKey : Text.InPlaceOfHelp, asset(), key);
            }, null);
        }

        /// <summary>The button on the page More that keeps what is chosen. A field for the name comes in its place.</summary>
        private void BuildKeep(View v)
        {
            if (!S.Has(Function.Keep)) return;
            UIButton b = null;
            b = AddButtons(v, Between, null, new string[] { Text.KeepThis }, new string[] { Text.KeepThisHelp }, delegate { Name(b, _studio.NameToKeep, _studio.Keep); })[0];
        }
    }
}
