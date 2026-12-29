using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ColossalFramework.Packaging;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Getting a city ready for other players.</summary>
    public sealed partial class Studio
    {
        /// <summary>What others need to see the city. Null as long as the pictures on this computer are being looked for.</summary>
        public Sharing Shared
        {
            get
            {
                if (!Library.IsReady || Drawing == null) return null;
                return new Sharing(City.Name, Library.Packs, _record.Objects, Library.Index, Drawing.Fonts.FileOf, delegate(string asset) { return PackageManager.FindAssetByName(asset) != null; });
            }
        }

        public void TellNeeds()
        {
            Sharing s = Shared;
            if (s != null) _controller.TellNeeds(s);
        }

        /// <summary>Copies the player's own pictures and fonts to a folder, and lets the objects use the copies. Undo gives them the old names again.</summary>
        public void Collect()
        {
            Editor.End();
            Sharing s = Shared;
            if (s == null || !s.HasOwn) return;
            Dictionary<string, string> now = null;
            if (!Try(delegate { now = s.Collect(); })) return;
            Library.Index.Learn(Sharing.ListIn(s.Folder));
            List<StoredObject> which = _record.Objects.FindAll(delegate(StoredObject o) { return o.HasPicture && o.Picture != null && now.ContainsKey(o.Picture); });
            if (which.Count > 0)
            {
                Editor.Do(Text.StepCollect, which, delegate(StoredObject o) { o.Picture = now[o.Picture]; });
                Editor.End();
            }
            string pictures = Many(s.Pictures, Text.OnePicture, Text.ManyPictures), fonts = Many(s.OwnFonts.Count, Text.OneFont, Text.ManyFonts);
            string all = pictures != null && fonts != null ? string.Format(Text.And, pictures, fonts) : pictures ?? fonts;
            string words = string.Format(s.Pictures + s.OwnFonts.Count == 1 ? Text.CollectedOne : Text.CollectedMany, all, "\"" + Path.GetFileName(s.Folder) + "\"");
            if (which.Count > 0) words += " " + Text.SaveNow;
            words += "\n\n" + Text.HowToShare;
            if (s.Installed.Count > 0) words += "\n\n" + string.Format(Text.InstalledFonts, InWords(s.Installed));
            _controller.Tell(Text.CollectedTitle, words, Text.ThingsFolder, Text.SharedFolderHelp, delegate { MissingList.OpenFolder(s.Folder); });
        }

        private static string Many(int count, string one, string many) { return count == 0 ? null : count == 1 ? one : string.Format(many, count.ToString("#,0", CultureInfo.InvariantCulture)); }

        /// <summary>"Impact", "Impact and Verdana" or "Impact, Verdana and Georgia".</summary>
        private static string InWords(List<string> names)
        {
            string last = names[names.Count - 1];
            return names.Count == 1 ? last : string.Format(Text.And, string.Join(", ", names.GetRange(0, names.Count - 1).ToArray()), last);
        }
    }
}
