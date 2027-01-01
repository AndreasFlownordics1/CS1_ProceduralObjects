using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework.Packaging;
using ColossalFramework.PlatformServices;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Uses the mod's windows the way a player would, and takes a picture of each.</summary>
    public class WindowTest : PlayTest
    {
        protected override IEnumerator Play()
        {
            yield return MissingList();
            yield return Troubles();
            yield return Options();
        }

        private static Dictionary<string, byte[]> Stored(IList<StoredObject> objects)
        {
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            stored[CityRecord.ObjectsName] = Record.WriteObjects(objects);
            return stored;
        }

        /// <summary>The player's own city on a computer without any packages, and with some words that are hard to find room for.</summary>
        private static List<StoredObject> Objects(int least)
        {
            List<StoredObject> all = Record.ReadObjects(File.ReadAllBytes(Setup[3] + "/old/cities/Haneda29.objects.bin"), new List<string>());
            StoredObject like = all.Find(delegate(StoredObject o) { return o.Fields == null && !o.HasPicture; });
            foreach (string asset in new string[] { "987654321.A prop with a very long name that somebody has given it because it was fun to do so_Data", "Delineator 02", "W" + new string('W', 70) })
                all.Add(new StoredObject { Id = 900000 + all.Count, Asset = asset, Kind = like.Kind, Picture = "", Form = like.Form, Scale = 1f, Tiling = 8, RenderDistance = 1400f, Smoothing = 1, Position = like.Position, Rotation = like.Rotation, Color = like.Color, Modules = new List<StoredModule>() });
            // Fewer of them take less time.
            if (all.Count > least) all.RemoveRange(0, all.Count - least);
            return all;
        }

        private IEnumerator MissingList()
        {
            Check(Mod == null && Window == null, "nothing is there before a city is open");
            yield return Open(Stored(Objects(3000)), LoadMode.LoadGame, "Haneda29");
            Check(Mod != null && City.Trouble == Trouble.None && Mod.Missing != null, "the city is open");
            Check(Window != null, "the player is told what is missing");
            string long_ = TooLong(Window);
            Check(long_ == "", "all texts have room" + long_);
            yield return PointAway();
            yield return Shoot("1 missing");

            // Steam answers with the names.
            MethodInfo answer = typeof(Workshop).GetMethod("EventUGCRequestUGCDetailsCompleted", Hidden);
            foreach (MissingThing t in Mod.Missing.Things)
                if (t.Kind == MissingThing.Kinds.Package) answer.Invoke(PlatformService.workshop, new object[] { new UGCDetails { publishedFileId = new PublishedFileId(t.Number), title = t.Number == 987654321 ? "A package with a name that is much too long for the window, and then a little more" : "The name of " + t.Number + " in the Workshop" }, false });
            yield return Frames(2);
            Check(Find<UILabel>(Window, delegate(UILabel l) { return l.text.StartsWith("The name of "); }) != null, "the names from Steam are shown when they come");
            long_ = TooLong(Window);
            Check(long_ == "", "they have room" + long_);
            yield return Shoot("2 names from Steam");

            yield return Point(Window, 0.4f, 0.6f);
            for (int i = 0; i < 60; i++) yield return Wheel(-1f);
            yield return Shoot("3 the end of the list");
            long_ = TooLong(Window);
            Check(long_ == "", "all texts at the end of the list have room" + long_);
            Check(Find<UILabel>(Window, delegate(UILabel l) { return l.text.EndsWith(".png"); }) != null && Find<UILabel>(Window, delegate(UILabel l) { return l.text == "Delineator 02"; }) != null, "the end of the list can be reached");
            // Only names may be cut, and the whole name is shown when somebody points at it.
            string cut = "";
            foreach (UILabel l in Window.GetComponentsInChildren<UILabel>()) if (l.isVisible && l.text.EndsWith("...") && !l.text.StartsWith("A prop with") && !l.text.StartsWith("WWW")) cut += "\n    " + l.text;
            Check(cut == "", "nothing else is cut" + cut);

            UIButton again = Button(Text.LookAgain);
            if (again != null)
            {
                yield return Point(again);
                yield return Shoot("4 pointing at a button");
                UIComponent before = Window;
                yield return Click(again);
                Check(Window != null && Window != before, "looking again shows the list anew");
            }

            // By the title.
            Vector3 at = Window.GetCorners()[0];
            yield return Point(Window, 0.3f, 0.02f);
            yield return Press(true);
            yield return Drag(150f, 90f);
            yield return Press(false);
            Vector3 moved = Screen.Camera.WorldToScreenPoint(Window.GetCorners()[0]) - Screen.Camera.WorldToScreenPoint(at);
            Check(Mathf.Abs(moved.x - 150f) < 1.5f && Mathf.Abs(moved.y - 90f) < 1.5f, "the window can be moved: " + moved);
            yield return Point(Window, 0.3f, 0.02f);
            yield return Press(true);
            yield return Drag(9000f, 9000f);
            yield return Press(false);
            yield return Shoot("5 in the corner");
            Vector3[] corners = Window.GetCorners();
            Vector3 high = Screen.Camera.WorldToScreenPoint(corners[1]);
            Check(high.x <= Screen.Camera.pixelWidth + 1f && high.y <= Screen.Camera.pixelHeight + 1f, "but not out of the screen: " + high);
            Check(Whole(high), "it stands on whole pixels: " + high);

            yield return Click(Button(Text.Close));
            Check(Window == null, "the button closes it");
            Mod.TellMissing();
            yield return Frames(2);
            Check(Window != null, "it can be opened again");
            yield return Key(KeyCode.Escape);
            Check(Window == null, "Esc closes it");
            Mod.TellMissing();
            yield return Frames(2);
            yield return Click(Find<UIButton>(Window, delegate(UIButton b) { return b.normalFgSprite == UiKit.Close; }));
            Check(Window == null, "the cross closes it");
            yield return TurnOn();
            yield return Leave();

            yield return Open(Stored(Objects(3000)), LoadMode.LoadGame, "Haneda29");
            Check(Mod.Missing != null && Window == null, "the player is not told the same twice");
            Mod.TellMissing();
            yield return Leave();
            Check(Window == null, "the window goes with the city");
        }

        /// <summary>The first three packages on the list are on this computer, but turned off.</summary>
        private IEnumerator TurnOn()
        {
            PackageManager.assetStateSettingsFile = global::Settings.userGameState;
            List<Package> packages = new List<Package>();
            foreach (MissingThing t in Mod.Missing.Things)
            {
                if (t.Kind != MissingThing.Kinds.Package || packages.Count == 3) continue;
                Package p = new Package(t.Number.ToString());
                foreach (string asset in t.Assets) p.AddAsset(asset.Substring(p.packageName.Length + 1), new System.Text.UTF8Encoding().GetBytes("the model of " + asset), Package.AssetType.Object, false);
                p.AddAsset("Main", new System.Text.UTF8Encoding().GetBytes("about " + t.Number), UserAssetType.CustomAssetMetaData, false).isEnabled = false;
                p.packageMainAsset = "Main";
                packages.Add(p);
            }
            Mod.TellMissing();
            yield return Frames(2);
            string long_ = TooLong(Window);
            Check(long_ == "" && Buttons(Text.TurnOn) == 3 && Button(Text.TurnAllOn) != null && Says(Text.TurnedOff) == 3, "three packages can be turned on, and the words have room" + long_);
            yield return PointAway();
            yield return Shoot("5b turned off");
            yield return Click(Button(Text.TurnOn));
            long_ = TooLong(Window);
            Check(long_ == "" && packages[0].Find("Main").isEnabled && !packages[1].Find("Main").isEnabled && Buttons(Text.TurnOn) == 2 && Says(Text.NextTime) == 1, "a click turns on the first one, and its row says so" + long_);
            yield return PointAway();
            yield return Shoot("5c one is turned on");
            UIComponent before = Window;
            yield return Click(Button(Text.TurnAllOn));
            long_ = TooLong(Window);
            Check(long_ == "" && packages[1].Find("Main").isEnabled && packages[2].Find("Main").isEnabled && Buttons(Text.TurnOn) == 0 && Says(Text.NextTime) == 3, "one click turns on the others" + long_);
            Check(Window != null && Window != before && Button(Text.TurnAllOn) == null && Button(Text.LookAgain) != null, "then the button at the bottom looks for files again");
            yield return PointAway();
            yield return Shoot("5d all are turned on");
            yield return Key(KeyCode.Escape);
            foreach (Package p in packages) PackageManager.Remove(p, false);
        }

        private static int Buttons(string text) { return Array.FindAll(Window.GetComponentsInChildren<UIButton>(), delegate(UIButton b) { return b.isVisible && b.text == text; }).Length; }
        private static int Says(string end) { return Array.FindAll(Window.GetComponentsInChildren<UILabel>(), delegate(UILabel l) { return l.isVisible && l.text.EndsWith(end); }).Length; }

        private static bool Whole(Vector3 at) { return Mathf.Abs(at.x - Mathf.Round(at.x)) < 0.05f && Mathf.Abs(at.y - Mathf.Round(at.y)) < 0.05f; }

        /// <summary>Everything the mod can say about a city as a whole.</summary>
        private IEnumerator Troubles()
        {
            Dictionary<string, byte[]> broken = new Dictionary<string, byte[]>();
            broken[CityRecord.ObjectsName] = new byte[] { 1, 2, 3 };
            yield return Open(broken, LoadMode.LoadGame, "Broken");
            Check(Window != null && Find<UILabel>(Window, delegate(UILabel l) { return l.text == Text.Unreadable; }) != null, "the player is told that a city cannot be read");
            yield return PointAway();
            yield return Shoot("6 unreadable");
            MethodInfo say = typeof(Controller).GetMethod("Say", Hidden);
            string[] words = { Text.OldModOn, Text.OldModRuns, Text.PartlyRead, Text.NotShown, string.Format(Text.NotSaved, "Disk full. Path C:\\Users\\somebody\\AppData\\Local\\Colossal Order\\Cities_Skylines\\CS1_ProceduralObjects\\Backups\\Haneda29 2026-12-24 13.52.10.objects.bin.part") };
            for (int i = 0; i < words.Length; i++)
            {
                say.Invoke(Mod, new object[] { new Message { Title = Text.Title, Words = words[i] } });
                yield return Frames(2);
                string bad = TooLong(Window);
                Check(bad == "", "the words have room" + bad);
                yield return Shoot("7 message " + (i + 1));
            }
            yield return Key(KeyCode.Return);
            Check(Window == null, "Enter closes a message");
            yield return Leave();
        }

        private static UICheckBox Box(UIComponent page, string words) { return Find<UICheckBox>(page, delegate(UICheckBox c) { return c.text == words; }); }

        /// <summary>The page in the game's options, made by the game's own code.</summary>
        private static UIButton Binding(UIComponent page, string key) { return Find<UIButton>(page, delegate(UIButton b) { return b.name == "Binding" && b.text == key; }); }

        private void Change(bool city, Action<CS1ProceduralObjects.Settings> change)
        {
            if (city) { Mod.Change(change); return; }
            CS1ProceduralObjects.Settings s = CS1ProceduralObjects.Settings.Load(Controller.FilePath, Note);
            change(s);
            s.Save(Controller.FilePath);
        }

        /// <summary>What is clicked has to be on the screen.</summary>
        private IEnumerator Into(UIScrollablePanel content, UIComponent c)
        {
            for (int i = 0; i < 300 && c.absolutePosition.y > content.absolutePosition.y + 300f; i++) { content.scrollPosition += new Vector2(0f, 20f); yield return Frames(1); }
            yield return Frames(3);
        }

        /// <summary>Clicks on the rows with keys and presses others.</summary>
        private IEnumerator ChooseKeys(UIComponent page, bool city, string about)
        {
            Change(city, delegate(CS1ProceduralObjects.Settings s) { s.Keys = new CS1ProceduralObjects.Settings.KeyOf[0]; });
            Func<Command, string> key = delegate(Command c) { return new CS1ProceduralObjects.Keys(city ? Mod.Settings : CS1ProceduralObjects.Settings.Load(Controller.FilePath, Note)).Name(c); };
            UIScrollablePanel content = Find<UIScrollablePanel>(page, delegate(UIScrollablePanel p) { return p.name == "ScrollContent"; });
            UIButton row = Binding(page, "Ctrl + P");
            yield return Into(content, row);
            yield return Click(row);
            Check(row.text == Text.OptionsPress && UIView.GetModalComponent() == row, "a click asks for a key" + about);
            yield return PointAway();
            yield return Shoot("9 asking for a key" + about);
            yield return Key(KeyCode.LeftControl, EventModifiers.Control);
            Check(row.text == Text.OptionsPress, "Ctrl alone is not a key" + about);
            yield return Key(KeyCode.K, EventModifiers.Control | EventModifiers.Shift);
            Check(row.text == "Ctrl + Shift + K" && key(Command.Open) == "Ctrl + Shift + K" && !UIView.HasModalInput(), "the key is chosen: " + row.text + about);
            yield return Click(row);
            yield return Key(KeyCode.Escape);
            Check(row.text == "Ctrl + Shift + K" && !UIView.HasModalInput(), "Esc keeps it" + about);
            yield return Click(row);
            yield return Key(KeyCode.Backspace);
            Check(row.text == Text.OptionsNoKey && key(Command.Open) == null, "Backspace takes it away" + about);
            yield return Click(row);
            yield return Click(row);
            Check(row.text == Text.OptionsNoKey && !UIView.HasModalInput(), "another click lets go" + about);
            // A key that something else has.
            yield return Click(row);
            yield return Key(KeyCode.Z, EventModifiers.Control);
            Check(row.text == "Ctrl + Z" && key(Command.Undo) == null, "a key is taken from what had it" + about);
            UIButton usual = Find<UIButton>(page, delegate(UIButton b) { return b.text == Text.OptionsUsualKeys; });
            yield return Into(content, usual);
            yield return Click(usual);
            Check(row.text == "Ctrl + P" && key(Command.Undo) == "Ctrl + Z", "the usual keys come back" + about);
        }

        private IEnumerator Options()
        {
            foreach (bool city in new bool[] { false, true })
            {
                string about = city ? " in a city" : " in the main menu";
                if (city) yield return Open(Stored(Objects(30)), LoadMode.LoadGame, "Haneda29");
                UIPanel panel = Screen.View.AddUIComponent(typeof(UIPanel)) as UIPanel;
                panel.size = new Vector2(764f, 500f);
                panel.backgroundSprite = "MenuPanel";
                panel.relativePosition = new Vector3(120f, 120f);
                panel.BringToFront();
                UIComponent page = panel.AttachUIComponent(UITemplateManager.GetAsGameObject("OptionsScrollPanelTemplate"));
                page.isVisible = true;
                page.relativePosition = Vector3.zero;
                page.size = panel.size;
                new CS1ProceduralObjects.Mod().OnSettingsUI(new UIHelper(page.Find("ScrollContent")));
                yield return Frames(5);
                UISlider far = Find<UISlider>(page, delegate { return true; });
                UIDropDown largest = Find<UIDropDown>(page, delegate(UIDropDown d) { return d.items.Length == CS1ProceduralObjects.Settings.Sizes.Length && d.items[0] == CS1ProceduralObjects.Settings.Sizes[0].ToString(); });
                UIButton key = Find<UIButton>(page, delegate(UIButton b) { return b.name == "Binding" && b.text == "Ctrl + P"; });
                UICheckBox tell = Box(page, Text.OptionsTell), button = Box(page, Text.OptionsButton), props = Box(page, Text.OptionsProps), buildings = Box(page, Text.OptionsBuildings), others = Box(page, Text.OptionsForOthers);
                UIButton missing = Find<UIButton>(page, delegate(UIButton b) { return b.text == Text.OptionsMissing; });
                Check(far != null && largest != null && tell != null && missing != null && key != null && button != null && props != null && buildings != null && others != null, "everything is on the page" + about);
                Check(missing.isEnabled == city, "what is missing can only be seen in a city" + about);
                yield return PointAway();
                yield return Shoot("8 options" + about);
                far.value = 1.5f;
                largest.selectedIndex = 1;
                tell.isChecked = props.isChecked = buildings.isChecked = button.isChecked = others.isChecked = false;
                yield return Frames(2);
                CS1ProceduralObjects.Settings now = city ? Mod.Settings : CS1ProceduralObjects.Settings.Load(Controller.FilePath, Note);
                Check(now.Far == 1.5f && now.LargestPicture == 1024 && !now.TellMissing && !now.TakeProps && !now.TakeBuildings && !now.ShowButton && !now.ForOthers, "the choices are kept" + about);
                if (city)
                {
                    UIComponent open = UIView.Find(OpenButton.RootName);
                    Check(open != null && !open.isVisible, "the button in the city goes away when it is turned off");
                    Mod.Change(delegate(CS1ProceduralObjects.Settings s) { Keys.Set(s, Command.Open, new Press()); });
                    yield return Frames(2);
                    Check(open.isVisible, "but not when there is no key either");
                }
                Check(Find<UILabel>(page, delegate(UILabel l) { return l.text == string.Format(Text.OptionsFar, 150); }) != null, "the words follow the slider" + about);
                yield return ChooseKeys(page, city, about);
                // The panel can change the settings while the page is hidden.
                Change(city, delegate(CS1ProceduralObjects.Settings s) { s.TakeProps = true; s.Far = 2f; Keys.Set(s, Command.Open, new Press(KeyCode.J, true, false, false)); });
                panel.isVisible = false;
                yield return Frames(2);
                panel.isVisible = true;
                yield return Frames(5);
                Check(Box(page, Text.OptionsProps).isChecked && !Box(page, Text.OptionsBuildings).isChecked && Find<UISlider>(page, delegate { return true; }).value == 2f && Binding(page, "Ctrl + J") != null, "the page shows what has been changed in the meantime" + about);
                Check(page.GetComponentsInChildren<UISlider>().Length == 3, "and shows everything once" + about);
                missing = Find<UIButton>(page, delegate(UIButton b) { return b.text == Text.OptionsMissing; });
                yield return Shoot("9 other options" + about);
                if (city)
                {
                    Check(Window == null, "nothing is told by itself when the player has turned that off");
                    Find<UIScrollablePanel>(page, delegate(UIScrollablePanel p) { return p.name == "ScrollContent"; }).ScrollToBottom();
                    yield return Frames(2);
                    yield return Shoot("10 the end of the options");
                    yield return Click(missing);
                    Check(Window != null, "the button shows what is missing");
                }
                Destroy(panel.gameObject);
                Change(city, delegate(CS1ProceduralObjects.Settings s) { s.Keys = new CS1ProceduralObjects.Settings.KeyOf[0]; });
                yield return Frames(2);
                if (city) yield return Leave();
            }
        }
    }
}
