using System;
using System.IO;
using System.Xml.Serialization;

namespace CS1ProceduralObjects
{
    /// <summary>What the player can turn off. The first seven are the tools of the panel in their order, and the names stand in the settings file.</summary>
    public enum Function { Move, Turn, Size, Picture, Color, Text, More, Make, Layers, Groups, LineUp, Row, Differ, Measure, Movement, Shape, Keep, Blender, Share, Ties }

    /// <summary>Everything the player can choose.</summary>
    public class Settings
    {
        public const int CurrentVersion = 1;
        /// <summary>The choices for the largest side of a picture. The last one is what the game can show at most.</summary>
        public static readonly int[] Sizes = { 512, 1024, 2048, 4096, 8192 };
        public const float NearestFar = 0.25f, FurthestFar = 6f;
        /// <summary>Lists of missing things that are remembered.</summary>
        private const int MostSeen = 50;
        /// <summary>Colors that are remembered.</summary>
        public const int MostRecent = 10, Sources = 4;
        /// <summary>How many kinds of objects there are in <see cref="Sort"/>.</summary>
        public const int SortCount = 5;
        /// <summary>The choices for how many things have to be deleted at once before the player is asked. 0 never asks.</summary>
        public static readonly int[] Asks = { 0, 1, 2, 10, 50, 100 };
        /// <summary>The choices for how far away new things are seen from, in meters. 0 goes by their size.</summary>
        public static readonly int[] NewFars = { 0, 250, 500, 1000, 2000, 5000, 10000 };
        public const float SmallestArrows = 0.5f, LargestArrows = 2f, WeakestArrows = 0.2f;

        /// <summary>A city and the list of missing things the player has already seen for it.</summary>
        public class Seen
        {
            [XmlAttribute] public string City;
            [XmlAttribute] public string List;
        }

        /// <summary>A key the player has chosen for something. Without a key it is an empty text.</summary>
        public class KeyOf
        {
            [XmlAttribute] public string Does;
            [XmlAttribute] public string Key;
        }

        public int Version = CurrentVersion;
        /// <summary>All render distances are multiplied by it.</summary>
        public float Far = 1f;
        /// <summary>A picture that is wider or higher is made smaller.</summary>
        public int LargestPicture = 2048;
        /// <summary>Tell what a city needs and this computer does not have.</summary>
        public bool TellMissing = true;
        public Seen[] SeenMissing = new Seen[0];

        // Opening the panel
        public bool ShowButton = true;
        /// <summary>Until the player has moved the button, it has a place of its own.</summary>
        public bool HasButtonPosition;
        public float ButtonX, ButtonY;

        // What the mouse can choose in the city
        /// <summary>What belongs to the game.</summary>
        public bool TakeProps = true, TakeBuildings = true;
        /// <summary>The kinds of objects it cannot choose, each as one bit: 1 for the first one in <see cref="Sort"/>, 2 for the next.</summary>
        public int Skip;
        /// <summary>One thing at a time, also when it is in a group.</summary>
        public bool OneByOne;
        /// <summary>Move It and Find It can see the objects.</summary>
        public bool ForOthers = true;
        /// <summary>The keys that are not the usual ones. <see cref="CS1ProceduralObjects.Keys"/> knows them all.</summary>
        public KeyOf[] Keys = new KeyOf[0];

        // The panel
        /// <summary>Until the player has moved the panel, it has a place of its own.</summary>
        public bool HasPosition;
        public float PanelX, PanelY;
        /// <summary>Arrows and sliders follow the map, and not the way the object is turned.</summary>
        public bool AlongMap;
        /// <summary>What a thing follows up and down while it is dragged over the map: the ground when it stands on it, whatever it is dragged over, or nothing.</summary>
        public const int Ground = 0, Anything = 1, Nothing = 2;
        public int Follow;
        /// <summary>Width, height and depth follow each other.</summary>
        public bool KeepShape;
        /// <summary>The picture of a decal stays as it is when a side is pulled, and more or less of it is shown.</summary>
        public bool CutDecals;
        /// <summary>Which pictures there are to choose from: all, the player's own, from the Workshop, or in this city.</summary>
        public int Source;
        /// <summary>Colors the player has used, the latest first, each as one number.</summary>
        public int[] Recent = new int[0];
        /// <summary>Meters, feet or yards, as <see cref="Units"/> counts them, and radians in place of degrees.</summary>
        public int Lengths;
        public bool Radians;
        /// <summary>The line of help at the bottom.</summary>
        public bool ShowHelp = true;
        /// <summary>What is turned off, by the names in <see cref="Function"/>. A function that comes later is on.</summary>
        public string[] Off = new string[0];
        /// <summary>How large the arrows and rings in the city are, and how strong their colors are.</summary>
        public float ArrowSize = 1f, ArrowStrength = 1f;

        // Changing things
        /// <summary>Ask before this many things are deleted, or 0 for never. Undo brings them back anyway.</summary>
        public int AskFrom;
        /// <summary>How far away something new is seen from, in meters. 0 goes by its size.</summary>
        public int NewFar;
        /// <summary>A free copy of a building takes the smaller buildings that belong to it along.</summary>
        public bool WithParts = true;
        /// <summary>A prop or building keeps the color it has in the city when it is changed. Otherwise it gets that of its asset.</summary>
        public bool KeepColor = true;
        /// <summary>A new decal only paints the ground, and not what stands on it.</summary>
        public bool FlatDecals = true;

        private string[] _offRead;
        private int _off;

        /// <summary>Whether something is turned on.</summary>
        public bool Has(Function f)
        {
            if (_offRead != Off)
            {
                _offRead = Off;
                _off = 0;
                foreach (string name in Off) if (Enum.IsDefined(typeof(Function), name)) _off |= 1 << (int)(Function)Enum.Parse(typeof(Function), name);
            }
            return (_off & 1 << (int)f) == 0;
        }

        /// <summary>Turns something on or off.</summary>
        public void Turn(Function f, bool on)
        {
            string name = f.ToString();
            string[] others = Array.FindAll(Off, delegate(string s) { return s != name; });
            if (!on)
            {
                Array.Resize(ref others, others.Length + 1);
                others[others.Length - 1] = name;
            }
            Off = others;
        }

        /// <summary>What the panel is built from. When it is another one afterwards, the panel has to be made anew.</summary>
        public string Look
        {
            get
            {
                string look = Lengths + " " + Radians + " " + ShowHelp;
                foreach (string s in Off) look += " " + s;
                foreach (KeyOf k in Keys) look += " " + k.Does + k.Key;
                return look;
            }
        }

        /// <summary>Whether the player has seen this list for this city. Afterwards it counts as seen.</summary>
        public bool See(string city, string list)
        {
            int at = Array.FindIndex(SeenMissing, delegate(Seen s) { return s.City == city; });
            bool before = at >= 0 && SeenMissing[at].List == list;
            // The latest is the last, and the oldest goes when there are too many.
            Seen[] others = Array.FindAll(SeenMissing, delegate(Seen s) { return s.City != city; });
            int keep = Math.Min(others.Length, MostSeen - 1);
            Seen[] all = new Seen[keep + 1];
            Array.Copy(others, others.Length - keep, all, 0, keep);
            all[keep] = new Seen { City = city, List = list };
            SeenMissing = all;
            return before;
        }

        /// <summary>Puts a color first among those that have been used.</summary>
        public void Use(int color)
        {
            int[] others = Array.FindAll(Recent, delegate(int c) { return c != color; }), all = new int[Math.Min(MostRecent, others.Length + 1)];
            all[0] = color;
            Array.Copy(others, 0, all, 1, all.Length - 1);
            Recent = all;
        }

        /// <summary>Puts every choice back in range. A file that is damaged or written by hand must not break anything.</summary>
        public void Repair()
        {
            Far = float.IsNaN(Far) ? 1f : Math.Max(NearestFar, Math.Min(FurthestFar, Far));
            int size = Sizes[0];
            foreach (int s in Sizes) if (s <= LargestPicture) size = s;
            LargestPicture = size;
            SeenMissing = SeenMissing == null ? new Seen[0] : Array.FindAll(SeenMissing, delegate(Seen s) { return s != null && s.City != null && s.List != null; });
            HasPosition &= !float.IsNaN(PanelX) && !float.IsNaN(PanelY);
            HasButtonPosition &= !float.IsNaN(ButtonX) && !float.IsNaN(ButtonY);
            Keys = Keys == null ? new KeyOf[0] : Array.FindAll(Keys, delegate(KeyOf k) { return k != null && k.Does != null && k.Key != null; });
            Off = Off == null ? new string[0] : Array.FindAll(Off, delegate(string s) { return s != null; });
            if (Lengths < 0 || Lengths > 2) Lengths = 0;
            ArrowSize = float.IsNaN(ArrowSize) ? 1f : Math.Max(SmallestArrows, Math.Min(LargestArrows, ArrowSize));
            ArrowStrength = float.IsNaN(ArrowStrength) ? 1f : Math.Max(WeakestArrows, Math.Min(1f, ArrowStrength));
            if (Array.IndexOf(Asks, AskFrom) < 0) AskFrom = 0;
            if (Array.IndexOf(NewFars, NewFar) < 0) NewFar = 0;
            if (Source < 0 || Source >= Sources) Source = 0;
            if (Follow < Ground || Follow > Nothing) Follow = Ground;
            Skip &= (1 << SortCount) - 1;
            Recent = Recent == null ? new int[0] : Array.FindAll(Recent, delegate(int c) { return c >= 0 && c <= 0xFFFFFF; });
            if (Recent.Length > MostRecent) Array.Resize(ref Recent, MostRecent);
            Version = CurrentVersion;
        }

        /// <summary>Reads the file. One that is damaged is kept as .bad, and everything is as in the beginning.</summary>
        public static Settings Load(string path, Action<string> log)
        {
            try
            {
                // A crash between the two steps in Save leaves only the finished new file.
                if (!File.Exists(path) && File.Exists(path + ".new")) File.Move(path + ".new", path);
                if (!File.Exists(path)) return new Settings();
                using (StreamReader r = new StreamReader(path))
                {
                    Settings s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(r);
                    s.Repair();
                    return s;
                }
            }
            catch (Exception e)
            {
                log("The settings could not be read, so everything is as in the beginning. " + e);
                try { File.Copy(path, path + ".bad", true); } catch (Exception x) { log(x.Message); }
                return new Settings();
            }
        }

        /// <summary>Everything in it as one text, to see whether something has been changed.</summary>
        public string Whole()
        {
            using (StringWriter w = new StringWriter())
            {
                new XmlSerializer(typeof(Settings)).Serialize(w, this);
                return w.ToString();
            }
        }

        /// <summary>Writes a new file first and then swaps it in, so a crash cannot leave half a file.</summary>
        public void Save(string path)
        {
            string temp = path + ".new";
            using (StreamWriter w = new StreamWriter(temp)) new XmlSerializer(typeof(Settings)).Serialize(w, this);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
    }
}
