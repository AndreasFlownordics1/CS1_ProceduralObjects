using System;
using System.Reflection;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// The file ProceduralObjects.dll. Move It and Find It look for it by its name, and so does everything the old mod has stored. The game
    /// takes two files with that name for one, so while the old mod is on the computer, turned on or off, its file is there and not ours.
    /// </summary>
    public static class OldNames
    {
        public enum Owner { Nobody, Us, TheOldMod }

        public const string File = "ProceduralObjects";
        /// <summary>A class that only our file has.</summary>
        internal const string Mark = "ProceduralObjects.Ours";

        public static Owner Whose { get; private set; }
        /// <summary>Our own small file, when the game has loaded that one.</summary>
        internal static Assembly Ours { get; private set; }

        /// <summary>Asks whose file is loaded, without touching a class in it.</summary>
        public static void Look()
        {
            Whose = Owner.Nobody;
            Ours = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (a.GetName().Name != File) continue;
                bool ours = a.GetType(Mark) != null;
                Whose = ours ? Owner.Us : Owner.TheOldMod;
                Ours = ours ? a : null;
                if (!ours) return;
            }
        }
    }
}
