using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using ColossalFramework.IO;
using ColossalFramework.PlatformServices;
using ColossalFramework.Threading;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Finds the pictures and fonts on this computer. There can be thousands of folders to look in, so it is done on a thread of its own, and
    /// only when a city has something that needs it.
    /// </summary>
    public static class Library
    {
        private static readonly object Door = new object();
        private static Thread _thread;
        private static PictureIndex _index;

        /// <summary>The player's own files. They are where the old mod had them, so everything that was there before is still found.</summary>
        public static string Own { get { return Path.Combine(DataLocation.localApplicationData, "ProceduralObjects"); } }
        public static string Textures { get { return Path.Combine(Own, "Textures"); } }
        public static string FontFiles { get { return Path.Combine(Own, "Fonts"); } }
        /// <summary>What the player has kept to use in other cities.</summary>
        public static string Things { get { return Path.Combine(Own, "ExportedObjects"); } }
        /// <summary>Shapes for other 3D programs.</summary>
        public static string Shapes { get { return Path.Combine(Own, "Shapes"); } }
        /// <summary>Pictures that have been collected for the Workshop, with a folder for each city.</summary>
        public static string Packs { get { return Path.Combine(Own, "SavesTexturePacks"); } }

        // The first versions of the old mod had some of it in other places. It moved everything itself, but not every player has seen a later one.
        private static string OldPlace { get { return Path.Combine(DataLocation.localApplicationData, "ModConfig"); } }
        private static string OldTextures { get { return Path.Combine(OldPlace, "ProceduralObjects"); } }
        public static string OldThings { get { return Path.Combine(OldPlace, "SavedProceduralObjects"); } }

        /// <summary>What was found before is not used any more. The player may have added something since.</summary>
        public static void Forget()
        {
            lock (Door)
            {
                _index = null;
                _thread = null;
            }
        }

        /// <summary>Whether something in a city has a picture or a font that has to be looked for.</summary>
        public static bool IsNeededFor(List<StoredObject> objects)
        {
            foreach (StoredObject o in objects)
            {
                if (o.HasPicture && PictureIndex.Names(o.Picture)) return true;
                if (o.Fields != null) foreach (StoredField f in o.Fields) if (f.Kind == StoredField.Letters && !string.Equals(f.Font, CS1ProceduralObjects.Fonts.Usual, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>Begins to look as soon as the main thread has time. Can be called from any thread, also from the main one, which cannot be asked to do it later.</summary>
        public static void Soon() { if (Dispatcher.currentSafe == ThreadHelper.dispatcher) Look(); else ThreadHelper.dispatcher.Dispatch(Look); }

        /// <summary>Begins to look, if nobody has yet. Only the main thread can do that, because it is the one that may ask the game for the folders.</summary>
        public static void Look()
        {
            lock (Door) if (_thread != null) return;
            List<string> folders = Folders();
            string[] textures = { Textures, OldTextures };
            string fonts = FontFiles;
            folders.Add(Packs);
            Thread thread = null;
            thread = new Thread(delegate()
            {
                Stopwatch time = Stopwatch.StartNew();
                PictureIndex found;
                try { found = new PictureIndex(textures, fonts, folders); }
                catch (Exception e)
                {
                    Log.Write("The pictures on this computer could not be found. " + e);
                    found = PictureIndex.None;
                }
                foreach (string problem in found.Problems) Log.Write(problem);
                Log.Write("Found " + found.Pictures.Count + " pictures, " + found.Fonts.Count + " fonts and " + found.Parcels.Count + " files with objects in " + folders.Count + " folders in " + time.ElapsedMilliseconds + " ms.");
                lock (Door) if (_thread == thread) _index = found;
            });
            thread.IsBackground = true;
            thread.Name = "CS1_ProceduralObjects pictures";
            lock (Door) _thread = thread;
            thread.Start();
        }

        /// <summary>The folders of everything from the Workshop, and what the player has added by hand.</summary>
        private static List<string> Folders()
        {
            List<string> folders = new List<string>();
            Stopwatch time = Stopwatch.StartNew();
            try
            {
                foreach (PublishedFileId id in PlatformService.workshop.GetSubscribedItems())
                {
                    string path = PlatformService.workshop.GetSubscribedItemPath(id);
                    if (!string.IsNullOrEmpty(path)) folders.Add(path);
                }
            }
            catch (Exception e) { Log.Write("The game cannot tell what there is from the Workshop. " + e.GetType().Name + ": " + e.Message); }
            folders.Add(DataLocation.addonsPath);
            Log.Write("Asked for " + folders.Count + " folders in " + time.ElapsedMilliseconds + " ms.");
            return folders;
        }

        /// <summary>Whether they have been found already, so nobody has to wait.</summary>
        public static bool IsReady { get { lock (Door) return _index != null; } }

        /// <summary>All pictures and fonts. Whoever asks waits until they have been found. Only for the main thread.</summary>
        public static PictureIndex Index
        {
            get
            {
                while (true)
                {
                    Thread thread;
                    lock (Door)
                    {
                        if (_index != null) return _index;
                        thread = _thread;
                    }
                    if (thread == null) { Look(); continue; }
                    thread.Join();
                    // It always leaves something, unless it was stopped from outside.
                    lock (Door) if (_index == null && _thread == thread) _index = PictureIndex.None;
                }
            }
        }
    }
}
