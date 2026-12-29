using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ColossalFramework.PlatformServices;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Puts what is missing in a city into words, and says where the player can get it.</summary>
    internal static class MissingList
    {
        private const string SearchPage = "https://steamcommunity.com/workshop/browse/?appid=255710&searchtext=";

        /// <param name="again">Looks for pictures and fonts again, and shows the list anew.</param>
        /// <param name="tell">Only shows the list anew.</param>
        public static Message Of(Missing m, Titles titles, Action again, Action tell)
        {
            string words = "";
            if (m.Hidden > 0) words = string.Format(Text.MissingHidden, Number(m.Hidden), Objects(m.All)) + " ";
            if (m.Plain > 0) words += m.Plain == 1 ? Text.OnePlain : string.Format(Text.ManyPlain, Number(m.Plain));
            words = m.Things.Count == 0 ? Text.NothingMissing : words.Trim() + "\n\n" + Text.MissingStays;
            Dictionary<string, Stock.State> states = Look(m);
            bool files = m.Things.Exists(delegate(MissingThing t) { return !t.Hides; }), off = m.Things.Exists(delegate(MissingThing t) { return IsOff(t, states); });
            return new Message
            {
                Title = Text.MissingTitle,
                Words = words,
                Rows = m.Things.Count,
                Row = delegate(int i) { return Row(m.Things[i], titles, states); },
                // What is turned off comes first. When it has been turned on, the button is for the files.
                Other = off ? Text.TurnAllOn : files ? Text.LookAgain : null,
                OtherHelp = off ? Text.TurnAllOnHelp : Text.LookAgainHelp,
                DoOther = delegate
                {
                    if (!off) { again(); return; }
                    foreach (MissingThing t in m.Things) TurnOn(t, states);
                    tell();
                }
            };
        }

        /// <summary>The same for something the player wants to put in the city. Nothing of it is there yet.</summary>
        /// <param name="lost">How many objects cannot be read.</param>
        public static Message Of(string name, Missing m, int lost, Titles titles)
        {
            int all = m.All + lost, not = m.Hidden + lost;
            string words = not >= all ? Text.LacksAll : string.Format(Text.LacksSome, Number(not), Objects(all));
            if (m.Hidden > 0) words += "\n\n" + Text.LacksHelp;
            if (lost > 0) words += "\n\n" + string.Format(Text.LacksLost, Objects(lost));
            Dictionary<string, Stock.State> states = Look(m);
            return new Message { Title = name, Words = words, Rows = m.Things.Count, Row = delegate(int i) { return Row(m.Things[i], titles, states); } };
        }

        /// <summary>What other players need who want to see the city.</summary>
        /// <param name="copied">Tells the player that the list has been copied.</param>
        public static Message Of(Sharing s, Titles titles, Action copied)
        {
            // Steam takes a moment to answer, and the names have to be there when the list is copied.
            foreach (Sharing.Need n in s.Needs) if (n.Number != 0) titles.Of(n.Number);
            bool any = s.Needs.Count > 0;
            return new Message
            {
                Title = Text.NeedsTitle,
                Words = any ? Text.NeedsWords : Text.NothingNeeded,
                Rows = s.Needs.Count,
                Row = delegate(int i)
                {
                    Sharing.Need n = s.Needs[i];
                    if (n.Number == 0) return new Message.Item { Name = n.Name, About = Objects(n.Objects) + ". " + Text.OnlyHere };
                    return new Message.Item { Name = titles.Of(n.Number) ?? n.Name, About = Objects(n.Objects), Button = Text.Workshop, Help = Text.ItsPageHelp, Click = delegate { OpenPackage(n.Number); } };
                },
                Other = s.Needs.Exists(delegate(Sharing.Need n) { return n.Number != 0; }) ? Text.CopyList : null,
                OtherHelp = Text.CopyListHelp,
                DoOther = delegate
                {
                    GUIUtility.systemCopyBuffer = s.Links(titles.Of);
                    copied();
                }
            };
        }

        private static Dictionary<string, Stock.State> Look(Missing m)
        {
            List<string> assets = new List<string>();
            foreach (MissingThing t in m.Things) assets.AddRange(t.Assets);
            return Stock.Look(assets);
        }

        private static bool IsOff(MissingThing t, Dictionary<string, Stock.State> states) { return t.Assets.Exists(delegate(string a) { return states[a] == Stock.State.TurnedOff; }); }

        private static void TurnOn(MissingThing t, Dictionary<string, Stock.State> states)
        {
            if (!IsOff(t, states)) return;
            foreach (KeyValuePair<string, Stock.State> now in Stock.TurnOn(t.Assets)) states[now.Key] = now.Value;
        }

        /// <summary>Where a package or an asset is. What the player can do something about counts first.</summary>
        private static string Where(MissingThing t, Dictionary<string, Stock.State> states)
        {
            if (IsOff(t, states)) return Text.TurnedOff;
            string gone = t.Assets.Find(delegate(string a) { return states[a] == Stock.State.TakenOut; });
            if (gone != null) return string.Format(Text.Changed, Missing.Tidy(gone));
            if (t.Assets.Exists(delegate(string a) { return states[a] == Stock.State.NextTime; })) return Text.NextTime;
            // The name of an asset from a package has a dot in it.
            return t.Name.IndexOf('.') < 0 && t.Number == 0 ? Text.FromGame : Text.NotHere;
        }

        private static Message.Item Row(MissingThing t, Titles titles, Dictionary<string, Stock.State> states)
        {
            Message.Item row = new Message.Item { Name = t.Name };
            string about;
            switch (t.Kind)
            {
                case MissingThing.Kinds.Package:
                case MissingThing.Kinds.Asset:
                    string first = Missing.Tidy(t.Assets[0]);
                    row.Name = (t.Number == 0 ? null : titles.Of(t.Number)) ?? (t.Assets.Count == 1 ? first : string.Format(Text.ManyAssets, first, t.Assets.Count - 1));
                    about = Where(t, states);
                    if (IsOff(t, states))
                    {
                        row.Button = Text.TurnOn;
                        row.Help = Text.TurnOnHelp;
                        row.Click = delegate { TurnOn(t, states); };
                    }
                    else if (t.Number != 0)
                    {
                        row.Button = Text.Workshop;
                        row.Help = Text.WorkshopHelp;
                        row.Click = delegate { OpenPackage(t.Number); };
                    }
                    break;
                case MissingThing.Kinds.Picture:
                    row.Name = t.Name + ".png";
                    if (t.Pack == null)
                    {
                        about = Text.OwnPicture;
                        row.Button = Text.Folder;
                        row.Help = Text.FolderHelp;
                        row.Click = delegate { OpenFolder(Library.Textures); };
                    }
                    else
                    {
                        about = string.Format(Text.PackPicture, t.Pack);
                        Search(row, t.Pack);
                    }
                    break;
                default:
                    about = Text.FontMissing;
                    Search(row, t.Name);
                    break;
            }
            row.About = Objects(t.Objects) + ". " + about;
            return row;
        }

        private static void Search(Message.Item row, string words)
        {
            row.Button = Text.Search;
            row.Help = Text.SearchHelp;
            row.Click = delegate { OpenPage(SearchPage + Uri.EscapeDataString(words)); };
        }

        public static string Objects(int count) { return count == 1 ? Text.OneObject : string.Format(Text.ManyObjects, Number(count)); }

        private static string Number(int count) { return count.ToString("#,0", CultureInfo.InvariantCulture); }

        /// <summary>Opens the page of a Workshop item.</summary>
        public static void OpenPackage(ulong number)
        {
            if (PlatformService.IsOverlayEnabled()) PlatformService.ActivateGameOverlayToWorkshopItem(new PublishedFileId(number));
            else Application.OpenURL("https://steamcommunity.com/sharedfiles/filedetails/?id=" + number);
        }

        private static void OpenPage(string address)
        {
            if (PlatformService.IsOverlayEnabled()) PlatformService.ActivateGameOverlayToWebPage(address);
            else Application.OpenURL(address);
        }

        public static void OpenFolder(string folder)
        {
            try
            {
                Directory.CreateDirectory(folder);
                ColossalFramework.Utils.OpenInFileBrowser(folder);
            }
            catch (Exception e) { Log.Write("The folder " + Path.GetFileName(folder) + " could not be opened. " + e.Message); }
        }
    }
}
