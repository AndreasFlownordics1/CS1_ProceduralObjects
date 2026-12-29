using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>Everything that can be done with a key. The names stand in the settings file.</summary>
    public enum Command
    {
        Open, Undo, Redo, Copy, Put, Replace, Beside, OnceMore, Delete, All,
        /// <summary>Each of these six has its opposite beside it.</summary>
        Left, Right, Down, Up, Near, Away,
        PutOnGround, Follow, Mirror,
        /// <summary>In the order of <see cref="Page"/>.</summary>
        Move, Turn, Size, Picture, Color, Text, More,
        /// <summary>In the order of <see cref="Order"/>.</summary>
        SameHeight, SameWay, Upright, InLine, EvenGaps, EvenSlope, SlopeAndLean,
        Shuffle, Group, TakeApart,
        Measure,
        /// <summary>Makes an object of the prop or building in the hand of the game's own tool.</summary>
        Make
    }

    /// <summary>A key, together with those that are held at the same time.</summary>
    public struct Press
    {
        public KeyCode Key;
        public bool Ctrl, Shift, Alt;

        public Press(KeyCode key, bool ctrl, bool shift, bool alt)
        {
            Key = key;
            Ctrl = ctrl;
            Shift = shift;
            Alt = alt;
        }

        public bool IsNone { get { return Key == KeyCode.None; } }
        public bool Same(Press p) { return Key == p.Key && Ctrl == p.Ctrl && Shift == p.Shift && Alt == p.Alt; }

        /// <summary>As it stands in the settings file, such as Ctrl+Shift+S. No key is an empty text.</summary>
        public override string ToString() { return IsNone ? "" : Held("+") + Key; }

        private string Held(string plus) { return (Ctrl ? "Ctrl" + plus : "") + (Shift ? "Shift" + plus : "") + (Alt ? "Alt" + plus : ""); }

        /// <summary>No key when the text says nothing that can be understood.</summary>
        public static Press Read(string text)
        {
            Press p = new Press();
            if (string.IsNullOrEmpty(text)) return p;
            string[] parts = text.Split('+');
            for (int i = 0; i < parts.Length - 1; i++)
            {
                if (parts[i] == "Ctrl") p.Ctrl = true;
                else if (parts[i] == "Shift") p.Shift = true;
                else if (parts[i] == "Alt") p.Alt = true;
                else return new Press();
            }
            string key = parts[parts.Length - 1];
            if (!Enum.IsDefined(typeof(KeyCode), key)) return new Press();
            p.Key = (KeyCode)Enum.Parse(typeof(KeyCode), key);
            return Can(p.Key) ? p : new Press();
        }

        /// <summary>Whether something can be done with a key. The mouse is for the city, and Escape always lets go.</summary>
        public static bool Can(KeyCode key) { return key != KeyCode.None && key != KeyCode.Escape && key < KeyCode.Mouse0 && !IsHeld(key); }

        /// <summary>Ctrl, Shift and the like. They only count together with another key.</summary>
        public static bool IsHeld(KeyCode key) { return key >= KeyCode.RightShift && key <= KeyCode.AltGr; }

        /// <summary>As the player reads it, such as Ctrl + Page Up.</summary>
        public string Name { get { return IsNone ? "" : Held(" + ") + NameOf(Key); } }

        private static readonly KeyCode[] Signs = { KeyCode.BackQuote, KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket, KeyCode.Backslash, KeyCode.Semicolon, KeyCode.Quote, KeyCode.Comma, KeyCode.Period, KeyCode.Slash };
        private const string SignNames = "`-=[]\\;',./";
        private static readonly string[] PadNames = { ".", "/", "*", "-", "+", "Enter", "=" };

        private static string NameOf(KeyCode key)
        {
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return ((int)(key - KeyCode.Alpha0)).ToString();
            if (key >= KeyCode.Keypad0 && key <= KeyCode.Keypad9) return "Num " + (int)(key - KeyCode.Keypad0);
            if (key >= KeyCode.KeypadPeriod && key <= KeyCode.KeypadEquals) return "Num " + PadNames[key - KeyCode.KeypadPeriod];
            if (key == KeyCode.Return) return "Enter";
            int sign = Array.IndexOf(Signs, key);
            if (sign >= 0) return SignNames[sign].ToString();
            // PageUp is written as two words.
            string name = key.ToString();
            StringBuilder s = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                bool next = i > 0 && char.IsUpper(name[i]) && char.IsLower(name[i - 1]);
                if (next) s.Append(' ');
                s.Append(next && name.EndsWith("Arrow") ? char.ToLowerInvariant(name[i]) : name[i]);
            }
            return s.ToString();
        }
    }

    /// <summary>Which key does what.</summary>
    public sealed class Keys
    {
        /// <summary>What everything begins with. Those that are not here have no key.</summary>
        private static readonly Dictionary<Command, string> Usual = new Dictionary<Command, string>
        {
            { Command.Open, "Ctrl+P" }, { Command.Undo, "Ctrl+Z" }, { Command.Redo, "Ctrl+Y" }, { Command.Copy, "Ctrl+C" }, { Command.Put, "Ctrl+V" },
            { Command.OnceMore, "Ctrl+R" }, { Command.Delete, "Delete" }, { Command.All, "Ctrl+A" }, { Command.Left, "LeftArrow" }, { Command.Right, "RightArrow" },
            { Command.Down, "PageDown" }, { Command.Up, "PageUp" }, { Command.Near, "DownArrow" }, { Command.Away, "UpArrow" }, { Command.Group, "Ctrl+G" }, { Command.TakeApart, "Ctrl+Shift+G" },
            { Command.Make, "Shift+P" }
        };
        /// <summary>Many programs know this one too, so it works as long as nothing else has it.</summary>
        private static readonly Press RedoToo = Press.Read("Ctrl+Shift+Z");
        public static readonly int Count = Enum.GetValues(typeof(Command)).Length;

        private readonly Press[] _all = new Press[Count];

        public Keys(Settings s)
        {
            foreach (KeyValuePair<Command, string> u in Usual) _all[(int)u.Key] = Press.Read(u.Value);
            foreach (Settings.KeyOf k in s.Keys)
            {
                Press p = Press.Read(k.Key);
                // What cannot be understood does not take the usual key away. Only an empty text does.
                if (Enum.IsDefined(typeof(Command), k.Does) && (!p.IsNone || k.Key.Length == 0)) _all[(int)(Command)Enum.Parse(typeof(Command), k.Does)] = p;
            }
        }

        public Press this[Command c] { get { return _all[(int)c]; } }

        /// <summary>The name of the key for something, or null when it has none.</summary>
        public string Name(Command c) { return this[c].IsNone ? null : this[c].Name; }

        /// <summary>What a key does. Shift and Alt can be held together with the six that move, for larger and smaller steps.</summary>
        public Command? Find(Press p)
        {
            for (int i = 0; i < Count; i++) if (!_all[i].IsNone && _all[i].Same(p)) return (Command)i;
            for (Command c = Command.Left; c <= Command.Away; c++) if (!p.IsNone && this[c].Key == p.Key && this[c].Ctrl == p.Ctrl && !this[c].Shift && !this[c].Alt) return c;
            return RedoToo.Same(p) && !this[Command.Redo].IsNone ? Command.Redo : (Command?)null;
        }

        /// <summary>The other things that a key does already.</summary>
        public List<Command> Others(Command c, Press p)
        {
            List<Command> others = new List<Command>();
            for (int i = 0; i < Count; i++) if (i != (int)c && !p.IsNone && _all[i].Same(p)) others.Add((Command)i);
            return others;
        }

        /// <summary>Gives something a key, or takes it away. Whatever had that key is left without.</summary>
        public static void Set(Settings s, Command c, Press p)
        {
            Keys keys = new Keys(s);
            foreach (Command other in keys.Others(c, p)) keys._all[(int)other] = new Press();
            keys._all[(int)c] = p;
            // Only what the player has chosen is remembered.
            List<Settings.KeyOf> chosen = new List<Settings.KeyOf>();
            for (int i = 0; i < Count; i++)
            {
                string usual;
                if (!Usual.TryGetValue((Command)i, out usual)) usual = "";
                if (!Press.Read(usual).Same(keys._all[i])) chosen.Add(new Settings.KeyOf { Does = ((Command)i).ToString(), Key = keys._all[i].ToString() });
            }
            s.Keys = chosen.ToArray();
        }
    }
}
