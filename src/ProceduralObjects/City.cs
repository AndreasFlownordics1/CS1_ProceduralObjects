using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using ColossalFramework;
using ColossalFramework.IO;

namespace CS1ProceduralObjects
{
    /// <summary>What can be wrong with the objects of a city.</summary>
    public enum Trouble
    {
        None,
        /// <summary>The old mod is turned on. The city is left to it, because both would draw and store the same objects.</summary>
        OldMod,
        /// <summary>What is stored cannot be read, so nothing is shown.</summary>
        Unreadable,
        /// <summary>There is something in it that this version does not know. The objects are shown, but cannot be changed.</summary>
        PartlyRead,
        /// <summary>Something went wrong while the objects were put on the screen.</summary>
        NotShown,
        /// <summary>The last save does not have the latest changes to the objects.</summary>
        NotSaved
    }

    /// <summary>
    /// The objects of the open city. There is one city at most, and nothing of it is left when it is closed. Whoever changes something in the
    /// record locks it first, because the game can be saving on another thread.
    /// </summary>
    public static class City
    {
        private static readonly object Door = new object();

        /// <summary>Null when no city is open, or when it is left to the old mod.</summary>
        public static CityRecord Record { get; private set; }
        public static Trouble Trouble { get; private set; }
        /// <summary>Whether somebody has looked at what the open city has stored.</summary>
        public static bool IsRead { get { return Record != null || Trouble != Trouble.None; } }
        /// <summary>More about the trouble.</summary>
        public static string Reason { get; private set; }
        /// <summary>How often there has been trouble since the game was started. It tells whether there is something new to say.</summary>
        public static int Troubles { get; private set; }

        /// <summary>Our own folder, for copies and everything else that is not part of a city.</summary>
        public static string Folder { get { return Path.Combine(DataLocation.localApplicationData, "CS1_ProceduralObjects"); } }
        public static string Copies { get { return Path.Combine(Folder, "Backups"); } }

        /// <summary>Reads what a city has stored. Never fails, but there can be <see cref="Trouble"/>.</summary>
        public static void Read(IStorage from)
        {
            Close();
            if (Mods.OldModIsOn())
            {
                Set(null, Trouble.OldMod, "The old Procedural Objects is turned on, so this city is left alone.");
                return;
            }
            Stopwatch time = Stopwatch.StartNew();
            CityRecord record = CityRecord.Load(from);
            Set(record, record.Problem == null ? Trouble.None : record.PartlyRead ? Trouble.PartlyRead : Trouble.Unreadable, record.Problem);
            Log.Write("Read " + record.Objects.Count + " objects and " + record.Layers.Count + " layers in " + time.ElapsedMilliseconds + " ms.");
            Library.Forget();
            // It takes a while, so it starts long before the pictures are needed.
            if (Library.IsNeededFor(record.Objects)) Library.Soon();
        }

        /// <summary>Puts what has been changed in the data of the city. Everything there stays as it is when nothing was changed or something went wrong.</summary>
        public static void Write(IStorage to)
        {
            CityRecord record = Record;
            if (record == null) return;
            lock (record)
            {
                if (!record.Changed || record.Problem != null) return;
                Stopwatch time = Stopwatch.StartNew();
                try
                {
                    record.Save(to, delegate(byte[] objects, byte[] layers) { Log.Write("The data of the old mod was copied to " + Path.GetFileName(Backup.Write(Copies, Name, DateTime.Now, objects, layers)) + "."); });
                    Log.Write("Wrote " + record.Objects.Count + " objects in " + time.ElapsedMilliseconds + " ms.");
                    if (Trouble == Trouble.NotSaved) Set(record, Trouble.None, null);
                }
                catch (Exception e)
                {
                    Log.Write(e.ToString());
                    Set(record, Trouble.NotSaved, e.Message);
                }
            }
        }

        /// <summary>
        /// Something went wrong with showing the objects, so nothing more can be changed. What the player has changed before that is whole, and is
        /// still saved with the city.
        /// </summary>
        public static void Stop(Exception why)
        {
            CityRecord record = Record;
            Log.Write(why.ToString());
            if (record != null) lock (record) if (!record.Changed) record.Stop(why.Message);
            Set(record, Trouble.NotShown, why.Message);
        }

        /// <summary>Leaves a city to the old mod after all, when it turns out to be running there.</summary>
        public static void LeaveAlone() { Set(null, Trouble.OldMod, "The old Procedural Objects is still running in this city, so it is left alone."); }

        public static void Close() { Set(null, Trouble.None, null); }

        private static void Set(CityRecord record, Trouble trouble, string reason)
        {
            lock (Door)
            {
                Record = record;
                Trouble = trouble;
                Reason = reason;
                if (trouble != Trouble.None) Troubles++;
            }
            if (reason != null) Log.Write(trouble + ". " + reason);
        }

        /// <summary>What the player has called the city.</summary>
        public static string Name
        {
            get
            {
                SimulationMetaData about = Singleton<SimulationManager>.exists ? Singleton<SimulationManager>.instance.m_metaData : null;
                return about == null ? null : about.m_CityName;
            }
        }
    }
}
