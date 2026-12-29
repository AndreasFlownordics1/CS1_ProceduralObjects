using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Keeps a copy of what the old mod has stored in a city, before our mod writes over it for the first time. The files have the same form as
    /// the ones from research/probe/cities.py --export.
    /// </summary>
    public static class Backup
    {
        /// <summary>Writes the two files, or fails. A file only gets its name when all of it is on the disk.</summary>
        /// <returns>The path of the first one.</returns>
        public static string Write(string folder, string city, DateTime now, byte[] objects, byte[] layers)
        {
            Directory.CreateDirectory(folder);
            string name = Clean(city, "City") + " " + now.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture), path = Path.Combine(folder, name);
            for (int i = 2; File.Exists(path + ".objects.bin") || File.Exists(path + ".layers.bin"); i++) path = Path.Combine(folder, name + " (" + i + ")");
            if (layers != null) One(path + ".layers.bin", layers);
            if (objects != null) One(path + ".objects.bin", objects);
            return path + (objects != null ? ".objects.bin" : ".layers.bin");
        }

        private static void One(string path, byte[] data)
        {
            string part = path + ".part";
            File.WriteAllBytes(part, data);
            if (new FileInfo(part).Length != data.Length) throw new IOException("Not all of " + part + " was written.");
            File.Move(part, path);
        }

        /// <summary>A name for a file. Players write all kinds of things in the name of a city.</summary>
        /// <param name="none">What it is called when nothing is left.</param>
        internal static string Clean(string city, string none)
        {
            StringBuilder s = new StringBuilder();
            foreach (char c in city ?? "") s.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0 ? c : '_');
            string name = s.ToString().Trim(' ', '.');
            if (name.Length > 60) name = name.Substring(0, 60).Trim(' ', '.');
            return name.Length == 0 ? none : name;
        }
    }
}
