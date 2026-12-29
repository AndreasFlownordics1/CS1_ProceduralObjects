using System;
using System.IO;
using ColossalFramework.UI;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The line on the first page that gets the city ready for other players.</summary>
    public sealed partial class Panel
    {
        private const int ShareFold = 18;

        private void BuildSharing(View v, Func<bool> any)
        {
            if (!S.Has(Function.Share)) return;
            Sharing now = null;
            Func<bool> open = delegate { return _open == ShareFold && any(); }, ready = delegate { return open() && now != null; };
            v.Refresh.Insert(0, delegate { now = open() ? _studio.Shared : null; });
            // The pictures on this computer are still being looked for, or a city is opened.
            v.Tick += delegate { if (now == null && open() && Library.IsReady) Refresh(); };
            AddRule(v).Needed = any;
            AddFold(v, FoldGap, ShareFold, Text.ShareCity, Text.ShareCityHelp, Empty).Needed = any;
            AddWords(v, CardGap, Text.LookingForPictures, delegate { return open() && now == null; }).textColor = UiKit.Soft;
            AddTucked(v, Text.NeedsOfOthers, Text.NeedsOfOthersHelp, delegate { return Count(now.Needs.Count); }, _studio.TellNeeds, ready);
            AddTucked(v, Text.OwnPictures, Text.OwnPicturesHelp, delegate { return now.Loose == 0 ? string.Format(Text.AllCollected, Count(now.Pictures)) : now.Loose == now.Pictures ? Count(now.Pictures) : string.Format(Text.SomeCollected, Count(now.Loose), Count(now.Pictures)); }, null, delegate { return ready() && now.Pictures > 0; });
            AddTucked(v, Text.OwnFonts, Text.OwnFontsHelp, delegate { return Count(now.OwnFonts.Count); }, null, delegate { return ready() && now.OwnFonts.Count > 0; });
            AddWords(v, CardGap, Text.NothingOwn, delegate { return ready() && !now.HasOwn; }).textColor = UiKit.Soft;
            UIButton folder = AddButtons(v, FoldGap, delegate { return ready() && now.HasOwn; }, new string[] { Text.Collect, Text.ThingsFolder }, new string[] { Text.CollectHelp, Text.SharedFolderHelp }, _studio.Collect, delegate { MissingList.OpenFolder(now.Folder); })[1];
            v.Refresh.Add(delegate
            {
                folder.isEnabled = ready() && Directory.Exists(now.Folder);
                folder.opacity = folder.isEnabled ? 1f : 0.4f;
            });
        }
    }
}
