using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>Gets a city ready for others: what they need, and the folder with the maker's own pictures.</summary>
    public class ShareTest : HandTest
    {
        private const string Pot = "1179245434.Planter (large)_Data", Net = "1368624040.(JP fence) White Net 16m_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        /// <summary>What the city has stored.</summary>
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();

        private List<StoredObject> Objects { get { return City.Record.Objects; } }
        private static string Folder { get { return Path.Combine(Library.Packs, "First town"); } }

        protected override IEnumerator Play()
        {
            Longest = 200f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            foreach (string name in new string[] { Pot, Net }) city.Prop(name, things[name].Mesh, things[name].Material, false, 1f, 1f);
            Check(Library.Packs.StartsWith(Path.GetFullPath("."), StringComparison.OrdinalIgnoreCase), "the player's own folder is not touched");
            Directory.CreateDirectory(Library.Textures);
            Tiles("Red tiles", new Color32(170, 60, 45, 255), new Color32(120, 40, 30, 255));
            Tiles("Blue tiles", new Color32(60, 95, 170, 255), new Color32(35, 55, 110, 255));

            yield return Open(_stored, LoadMode.NewGame, "First town");
            Look(Middle + new Vector3(0f, 9f, -22f), Middle + 2f * Vector3.up);
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            Check(Labeled(Text.ShareCity) == null, "there is nothing to share in a city without objects");
            Put(Shapes.Cube, false, Middle + 6f * Vector3.right, Quaternion.identity);
            yield return Unfold();
            Check(Says(Text.NothingOwn), "a city that uses none of the player's own pictures says so");
            yield return Click(Labeled(Text.NeedsOfOthers));
            yield return Frames(2);
            Check(Told(Text.NothingNeeded) && Button(Text.CopyList) == null, "and others need nothing");
            yield return Click(Button(Text.Close));

            yield return Collecting();
            yield return Again();
            yield return Off();
            yield return Leave();
        }

        /// <summary>Whether the window in the middle says something.</summary>
        private static bool Told(string words) { return Window != null && Find<UILabel>(Window, delegate(UILabel l) { return l.text.Replace("\n", " ").Contains(UiKit.Airy(words)); }) != null; }

        private static void Tiles(string name, Color32 tile, Color32 line)
        {
            Texture2D t = new Texture2D(256, 256, TextureFormat.RGB24, false);
            for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) t.SetPixel(x, y, x % 64 < 3 || y % 32 < 3 ? line : tile);
            File.WriteAllBytes(Path.Combine(Library.Textures, name + ".png"), t.EncodeToPNG());
        }

        private IEnumerator Unfold()
        {
            E.Choose();
            yield return Frames(3);
            if (Labeled(Text.NeedsOfOthers) == null) yield return Click(Labeled(Text.ShareCity));
            yield return Frames(3);
        }

        private string Pictures()
        {
            List<string> names = new List<string>();
            foreach (StoredObject o in Objects) names.Add(o.HasPicture ? o.Picture : "-");
            return string.Join(", ", names.ToArray());
        }

        /// <summary>How many objects are seen with one of the pictures from above.</summary>
        private int Shown()
        {
            int count = 0;
            foreach (StoredObject o in Objects)
            {
                Texture t = o.HasPicture ? S.Drawing.PictureOf(o) : null;
                if (t != null && t.width == 256) count++;
            }
            return count;
        }

        private IEnumerator Collecting()
        {
            typeof(Library).GetField("_index", Hidden).SetValue(null, new PictureIndex(new string[] { Library.Textures }, Library.FontFiles, new string[] { Library.Packs }));
            Put(Net, false, Middle + new Vector3(-7f, 0f, 3f), Quaternion.Euler(0f, 90f, 0f));
            Put(Pot, false, Middle + new Vector3(-3f, 0f, -2f), Quaternion.identity);
            Put(Pot, false, Middle + new Vector3(-6f, 0f, -2f), Quaternion.identity);
            E.Choose(Objects[0]);
            E.Do("picture", delegate(StoredObject o) { o.HasPicture = true; o.Picture = PictureIndex.Own + "Red tiles"; });
            E.End();
            S.Make(Kind.Wall);
            E.Do("picture", delegate(StoredObject o) { o.HasPicture = true; o.Picture = PictureIndex.Own + "Blue tiles"; });
            E.End();
            S.Make(Kind.Sign);
            E.Do("text", delegate(StoredObject o) { o.Fields = o.Fields.ConvertAll<StoredField>(delegate(StoredField f) { f = f.Copy(); if (f.Kind == StoredField.Letters) f.Font = "Impact"; return f; }); });
            E.End();
            yield return Unfold();
            string before = Pictures();
            Sharing s = S.Shared;
            Check(s.Pictures == 2 && s.Loose == 2 && Says("2") && Labeled(Text.OwnPictures) != null, "the two pictures of the player are counted: " + s.Pictures);
            Check(!Labeled(Text.ThingsFolder).isEnabled, "there is no folder to open yet");
            yield return Look("1 share the city");
            Check(TooLong(Root) == "", "the words fit:" + TooLong(Root));
            yield return PointAway();
            yield return Quiet();
            Check(Costs(delegate { Mod.Studio.Panel.Tick(); }) == 0f, "no new memory while it is open");

            yield return Click(Labeled(Text.NeedsOfOthers));
            yield return Frames(2);
            Check(Told("Planter (large)") && Told("(JP fence) White Net 16m") && Told(MissingList.Objects(2)) && Button(Text.CopyList) != null, "a list says what others need from the Workshop");
            yield return Look("2 what others need");
            yield return Click(Button(Text.Close));

            string first = Objects[0].Picture;
            yield return Click(Labeled(Text.Collect));
            yield return Frames(3);
            Check(Told(Text.CollectedTitle) && Told("2 pictures are in a folder called \"First town\" now") && Told("do not have Impact see Arial"), "a window tells that it has been done, and what comes next");
            yield return Look("3 ready to share");
            Check(TooLong(Window) == "", "all of it can be read:" + TooLong(Window));
            Check(File.ReadAllText(Sharing.ListIn(Folder)).StartsWith("name = First town textures\r\n") && File.Exists(Path.Combine(Folder, "Red tiles.png")) && File.Exists(Path.Combine(Folder, "Blue tiles.png")), "the folder has both pictures and their list");
            Check(Objects[0].Picture == "First town textures/Red tiles" && Shown() == 2 && File.Exists(Path.Combine(Library.Textures, "Red tiles.png")), "the city uses the copies: " + Pictures());
            yield return Click(Button(Text.Close));
            yield return Frames(2);
            Check(Says(string.Format(Text.AllCollected, "2")) && Labeled(Text.ThingsFolder).isEnabled, "the panel says that all are in the folder");
            yield return Look("4 in the folder");
            string after = Pictures();

            yield return Hold(KeyCode.LeftControl, KeyCode.Z);
            yield return Frames(3);
            Check(Pictures() == before && Objects[0].Picture == first && Shown() == 2, "undo gives them the old names again");
            yield return Hold(KeyCode.LeftControl, KeyCode.Y);
            yield return Frames(3);
            Check(Pictures() == after && Shown() == 2, "and redo the new ones");
        }

        private IEnumerator Again()
        {
            string now = Pictures();
            byte[] objects = Record.WriteObjects(Objects);
            yield return Look("5 the city of the maker");
            yield return Save();
            yield return Leave();
            // Somebody else has none of these pictures. The folder came with the city.
            Directory.Move(Library.Textures, Library.Textures + " of the maker");
            string package = Path.Combine(ColossalFramework.IO.DataLocation.addonsPath, "255710/2618000002");
            Directory.CreateDirectory(Path.GetDirectoryName(package));
            Directory.Move(Folder, package);
            yield return Open(_stored, LoadMode.LoadGame, "First town");
            Look(Middle + new Vector3(0f, 9f, -22f), Middle + 2f * Vector3.up);
            yield return PointAway();
            yield return Frames(5);
            Check(Pictures() == now && Same(objects, Record.WriteObjects(Objects)), "the city has the same objects for somebody else");
            Check(Mod.Missing.Plain == 0 && Mod.Missing.Hidden == 0 && Shown() == 2 && Window == null, "and all pictures are there: " + Shown());
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Unfold();
            Check(S.Shared.Pictures == 0 && S.Shared.Needs.Exists(delegate(Sharing.Need n) { return n.Number == 2618000002 && n.Objects == 2; }) && Says(Text.NothingOwn), "for them the pictures come from the Workshop");
            yield return Look("6 the city of somebody else");
        }

        private IEnumerator Off()
        {
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Share, false); });
            yield return Frames(3);
            Check(Labeled(Text.ShareCity) == null, "the line can be turned off");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.Turn(Function.Share, true); });
            yield return Frames(3);
        }
    }
}
