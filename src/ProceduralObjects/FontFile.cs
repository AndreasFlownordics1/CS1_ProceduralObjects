using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Reads single parts of a font file. Some of the files in Windows are as large as 30 MB, and a sign needs a few thousand bytes of them.
    /// </summary>
    internal sealed class FontFile : IDisposable
    {
        private struct Table { public long At; public int Length; }

        private readonly FileStream _file;
        private readonly long[] _fonts;
        private readonly Dictionary<string, Table> _tables = new Dictionary<string, Table>();

        /// <summary>How many fonts are in the file. Nearly always there is one.</summary>
        public int Count { get { return _fonts.Length; } }

        public FontFile(string path)
        {
            _file = Open(path);
            try
            {
                byte[] first = Part(0, 12);
                if (Name(first, 0) != "ttcf") { _fonts = new long[1]; return; }
                int n = (int)U32(first, 8);
                if (n < 1 || n > 256) throw new InvalidDataException("There are no fonts in the file.");
                byte[] all = Part(12, n * 4);
                _fonts = new long[n];
                for (int i = 0; i < n; i++) _fonts[i] = U32(all, i * 4);
            }
            catch { _file.Close(); throw; }
        }

        public static FileStream Open(string path) { return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }

        /// <summary>From now on everything is about this font of those in the file.</summary>
        public void Choose(int number)
        {
            _tables.Clear();
            int n = U16(Part(_fonts[number], 12), 4);
            byte[] all = Part(_fonts[number] + 12, n * 16);
            for (int i = 0; i < n; i++) _tables[Name(all, i * 16)] = new Table { At = U32(all, i * 16 + 8), Length = (int)U32(all, i * 16 + 12) };
        }

        public bool Has(string table) { return _tables.ContainsKey(table); }
        /// <summary>Where a table begins in the file.</summary>
        public long Start(string table) { return _tables[table].At; }

        /// <summary>All of a table, or null when the font does not have it.</summary>
        public byte[] All(string table)
        {
            Table t;
            return _tables.TryGetValue(table, out t) ? Part(t.At, (int)Math.Min(t.Length, _file.Length - t.At)) : null;
        }

        private byte[] Part(long at, int length) { return Part(_file, at, length); }

        public static byte[] Part(FileStream file, long at, int length)
        {
            if (length < 0 || at < 0 || at + length > file.Length) throw new InvalidDataException("The font ends before it should.");
            byte[] part = new byte[length];
            file.Position = at;
            for (int have = 0, more; have < length; have += more) if ((more = file.Read(part, have, length - have)) <= 0) throw new InvalidDataException("The font ends before it should.");
            return part;
        }

        public void Dispose() { _file.Close(); }

        // Numbers with their highest byte first

        public static int U16(byte[] b, int at) { return b[at] << 8 | b[at + 1]; }
        public static int S16(byte[] b, int at) { return (short)U16(b, at); }
        public static uint U32(byte[] b, int at) { return (uint)U16(b, at) << 16 | (uint)U16(b, at + 2); }
        public static string Name(byte[] b, int at) { return "" + (char)b[at] + (char)b[at + 1] + (char)b[at + 2] + (char)b[at + 3]; }

        // What it is called

        /// <summary>The name a font has in other programs, in English when it has more than one. Null when it has none.</summary>
        public string Family()
        {
            byte[] names = All("name");
            if (names == null || names.Length < 6) return null;
            string best = null;
            int good = 0, text = U16(names, 4);
            for (int i = 0, n = U16(names, 2); i < n && 6 + i * 12 + 12 <= names.Length; i++)
            {
                int at = 6 + i * 12, system = U16(names, at), language = U16(names, at + 4), length = U16(names, at + 8), from = text + U16(names, at + 10);
                if (U16(names, at + 6) != 1 || from + length > names.Length) continue;
                int now = system == 3 ? language == 0x409 ? 4 : 2 : system == 0 ? 3 : language == 0 ? 1 : 0;
                if (now <= good) continue;
                string name = (system == 1 ? Encoding.ASCII : Encoding.BigEndianUnicode).GetString(names, from, length).Trim('\0', ' ');
                if (name.Length == 0) continue;
                best = name;
                good = now;
            }
            return best;
        }

        /// <summary>Whether its letters are bold, and whether they lean.</summary>
        public void Style(out bool bold, out bool italic)
        {
            byte[] head = All("head");
            int style = head == null || head.Length < 46 ? 0 : U16(head, 44);
            bold = (style & 1) != 0;
            italic = (style & 2) != 0;
        }
    }
}
