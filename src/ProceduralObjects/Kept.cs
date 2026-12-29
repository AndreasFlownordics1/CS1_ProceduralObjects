using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Something the player has kept to use in every city, or that came with a package from the Workshop. It is a <see cref="Parcel"/> in a file.
    /// </summary>
    public sealed class Kept
    {
        /// <summary>The folder of the game in the Workshop. Each package has a folder in it, named by its number.</summary>
        private const string Workshop = "/255710/";

        public string Path { get; private set; }
        public string Name { get; private set; }
        /// <summary>Whether it is one of the player's own, that can be renamed and deleted.</summary>
        public bool IsOwn { get; private set; }
        /// <summary>The number of the package it came with, or 0.</summary>
        public ulong Package { get; private set; }
        /// <summary>The asset it is used instead of, or null.</summary>
        public string Instead { get; private set; }
        /// <summary>Another number when the file has been changed.</summary>
        public long Stamp { get; private set; }

        // What is only known when all of the file has been read

        public bool IsRead;
        /// <summary>How many objects are in it. 0 when nothing in the file can be read.</summary>
        public int Count;
        /// <summary>It can be put where it stood in the city it came from.</summary>
        public bool HasPlaces;
        /// <summary>Its maker wants it to stand there, and nowhere else.</summary>
        public bool Stays;
        /// <summary>The asset it could be used instead of, or null when it is only made from plain shapes.</summary>
        public string Leader;
        /// <summary>What it needs that is not here.</summary>
        public Missing Missing;
        /// <summary>A small picture, or null.</summary>
        public Pixels Picture;

        private Kept() { }

        // Finding

        /// <summary>Finds all of them. The player's own come first, and the others after them, each by their names.</summary>
        /// <param name="own">The folders with the player's own. The first is the one where new ones are put.</param>
        /// <param name="others">Files that came with something from the Workshop.</param>
        /// <param name="broken">Gets the files with nothing in them that can be used.</param>
        public static List<Kept> Find(IEnumerable<string> own, IEnumerable<string> others, List<string> broken)
        {
            List<Kept> all = new List<Kept>();
            foreach (string folder in own)
            {
                if (!Directory.Exists(folder)) continue;
                foreach (string file in Directory.GetFiles(folder, "*" + Parcel.End, SearchOption.AllDirectories)) Take(all, file, true, broken);
            }
            foreach (string file in others) Take(all, file, false, broken);
            all.Sort(Order);
            return all;
        }

        /// <summary>Which of two comes first.</summary>
        public static int Order(Kept a, Kept b)
        {
            if (a.IsOwn != b.IsOwn) return a.IsOwn ? -1 : 1;
            int by = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            return by != 0 ? by : string.CompareOrdinal(a.Path, b.Path);
        }

        private static void Take(List<Kept> all, string file, bool own, List<string> broken)
        {
            // Windows also finds files with a longer end.
            if (!file.EndsWith(Parcel.End, StringComparison.OrdinalIgnoreCase)) return;
            Kept k = At(file, own);
            if (k == null) broken.Add(file); else all.Add(k);
        }

        /// <summary>What is in a file, by its first lines. Null when it is empty or something else.</summary>
        private static Kept At(string file, bool own)
        {
            Kept k = new Kept { Path = file, IsOwn = own, Package = own ? 0 : NumberOf(file) };
            return k.Learn() ? k : null;
        }

        /// <summary>Reads the first lines of its file again.</summary>
        private bool Learn()
        {
            try
            {
                Parcel head;
                using (StreamReader from = new StreamReader(Path, Encoding.UTF8)) head = Parcel.Head(from);
                if (head == null) return false;
                Name = head.Name.Length == 0 ? System.IO.Path.GetFileNameWithoutExtension(Path) : head.Name;
                Instead = head.Instead;
                Stamp = File.GetLastWriteTimeUtc(Path).Ticks ^ new FileInfo(Path).Length;
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>The number of the package a file is in, or 0.</summary>
        internal static ulong NumberOf(string file)
        {
            file = file.Replace('\\', '/');
            int at = file.LastIndexOf(Workshop, StringComparison.Ordinal);
            if (at < 0) return 0;
            at += Workshop.Length;
            int end = file.IndexOf('/', at);
            ulong number;
            return end > 0 && ulong.TryParse(file.Substring(at, end - at), out number) ? number : 0;
        }

        /// <summary>Whether something found again is the same as this, so that what is known about it still counts.</summary>
        public bool Same(Kept k) { return k.Path == Path && k.Stamp == Stamp && k.IsOwn == IsOwn; }

        // Using

        /// <summary>Reads all of it. Can be called from any thread.</summary>
        public Parcel Read() { using (StreamReader from = new StreamReader(Path, Encoding.UTF8)) return Parcel.Read(from); }

        /// <summary>Keeps something in a file of its own.</summary>
        /// <param name="over">What it takes the place of, or null.</param>
        public static Kept Write(string folder, Parcel p, Predicate<StoredObject> isSurface, Kept over)
        {
            StringWriter text = new StringWriter();
            p.Write(text, isSurface);
            string path = over != null ? over.Path : Free(folder, p.Name);
            Put(path, text.ToString());
            return At(path, true);
        }

        public void Rename(string name)
        {
            string[] lines = Parcel.Renamed(Lines(), name);
            string path = System.IO.Path.GetFileName(Path) == Parcel.FileName(name) ? Path : Free(System.IO.Path.GetDirectoryName(Path), name), old = Path;
            Put(path, string.Join(Environment.NewLine, lines) + Environment.NewLine);
            if (path != old) File.Delete(old);
            Path = path;
            Learn();
        }

        /// <summary>Lets it be used each time the player makes something of an asset, or not any more.</summary>
        /// <param name="asset">Null takes it away.</param>
        public void Use(string asset)
        {
            Put(Path, string.Join(Environment.NewLine, Parcel.Used(Lines(), asset)) + Environment.NewLine);
            Learn();
        }

        public void Delete() { File.Delete(Path); }

        private string[] Lines() { return File.ReadAllLines(Path, Encoding.UTF8); }

        /// <summary>A path in a folder that no other file has.</summary>
        private static string Free(string folder, string name)
        {
            string file = Parcel.FileName(name), path = System.IO.Path.Combine(folder, file);
            for (int i = 2; File.Exists(path); i++) path = System.IO.Path.Combine(folder, file.Substring(0, file.Length - Parcel.End.Length) + " (" + i + ")" + Parcel.End);
            return path;
        }

        /// <summary>Writes a file beside the old one first, so that nothing is lost when there is no room for it.</summary>
        internal static void Put(string path, string text) { Put(path, new UTF8Encoding(false).GetBytes(text)); }

        internal static void Put(string path, byte[] bytes)
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            string part = path + ".new";
            File.WriteAllBytes(part, bytes);
            if (File.Exists(path)) File.Delete(path);
            File.Move(part, path);
        }
    }
}
