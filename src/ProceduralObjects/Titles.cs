using System;
using System.Collections.Generic;
using ColossalFramework.PlatformServices;

namespace CS1ProceduralObjects
{
    /// <summary>Asks Steam what the packages in the Workshop are called. It takes a moment, and a package that has been taken down has no name any more.</summary>
    internal sealed class Titles
    {
        private readonly Dictionary<ulong, string> _names = new Dictionary<ulong, string>();
        private readonly Action _changed;

        /// <param name="changed">Called when a new name has come.</param>
        public Titles(Action changed)
        {
            _changed = changed;
            // There is none when the game runs without Steam.
            if (PlatformService.workshop != null) PlatformService.workshop.eventUGCRequestUGCDetailsCompleted += Hear;
        }

        public void Close() { if (PlatformService.workshop != null) PlatformService.workshop.eventUGCRequestUGCDetailsCompleted -= Hear; }

        /// <summary>The name of a package, or null as long as it is not known.</summary>
        public string Of(ulong number)
        {
            string name;
            if (_names.TryGetValue(number, out name)) return name;
            _names[number] = null;
            if (PlatformService.workshop == null) return null;
            try { PlatformService.workshop.RequestItemDetails(new PublishedFileId(number)); }
            catch (Exception e) { Log.Write("Steam could not be asked for a name. " + e.Message); }
            return null;
        }

        private void Hear(UGCDetails details, bool failed)
        {
            ulong number = details.publishedFileId.AsUInt64;
            if (failed || string.IsNullOrEmpty(details.title) || !_names.ContainsKey(number) || _names[number] == details.title) return;
            _names[number] = details.title;
            _changed();
        }
    }
}
