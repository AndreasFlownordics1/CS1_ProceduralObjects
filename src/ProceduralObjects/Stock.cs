using System.Collections.Generic;
using ColossalFramework.Packaging;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// What this computer has of the assets that the game has not loaded. The player can have turned them off in Content Manager, and what only our
    /// objects use does not count as used for the game.
    /// </summary>
    public static class Stock
    {
        public enum State
        {
            /// <summary>Its package is not on this computer.</summary>
            NotHere,
            /// <summary>Its package is here, and does not have it any more.</summary>
            TakenOut,
            /// <summary>The player has turned it off in Content Manager.</summary>
            TurnedOff,
            /// <summary>
            /// The game loads it with the next city that is opened from the main menu. One that is opened from inside another city gets what is
            /// loaded already.
            /// </summary>
            NextTime
        }

        /// <summary>How it is with each of these assets, by the names they have in a city.</summary>
        public static Dictionary<string, State> Look(IEnumerable<string> assets) { return Go(assets, false); }

        /// <summary>
        /// Turns on those of them that are turned off, as Content Manager does. The game writes that down, and loads them the next time a city is
        /// opened from the main menu.
        /// </summary>
        public static Dictionary<string, State> TurnOn(IEnumerable<string> assets) { return Go(assets, true); }

        private static Dictionary<string, State> Go(IEnumerable<string> assets, bool turnOn)
        {
            Dictionary<string, State> states = new Dictionary<string, State>();
            // By the name of the package. It stands before the first dot.
            Dictionary<string, List<string>> wanted = new Dictionary<string, List<string>>();
            foreach (string asset in assets)
            {
                if (states.ContainsKey(asset)) continue;
                states[asset] = State.NotHere;
                int dot = asset.IndexOf('.');
                if (dot < 0) continue;
                List<string> some;
                if (!wanted.TryGetValue(asset.Substring(0, dot), out some)) wanted[asset.Substring(0, dot)] = some = new List<string>();
                some.Add(asset);
            }
            // There are thousands of packages, so it goes through them once for all. One item from the Workshop can be many packages with the same name.
            foreach (Package p in PackageManager.allPackages)
            {
                List<string> some;
                if (p.packageName == null || !wanted.TryGetValue(p.packageName, out some)) continue;
                foreach (string asset in some)
                {
                    if (!Has(p, asset.Substring(p.packageName.Length + 1)))
                    {
                        if (states[asset] == State.NotHere) states[asset] = State.TakenOut;
                        continue;
                    }
                    if (states[asset] == State.NextTime) continue;
                    if (turnOn && !IsOn(p)) foreach (Package.Asset part in p.FilterAssets(UserAssetType.CustomAssetMetaData)) part.isEnabled = true;
                    states[asset] = IsOn(p) ? State.NextTime : State.TurnedOff;
                }
            }
            return states;
        }

        private static bool Has(Package p, string asset)
        {
            if (p.Find(asset) != null) return true;
            string original = Assets.Original(asset);
            return original != null && p.Find(original) != null;
        }

        /// <summary>What Content Manager shows as one asset is the main one in its package, and that one tells for all of them.</summary>
        private static bool IsOn(Package p)
        {
            Package.Asset main = p.packageMainAsset == null ? null : p.Find(p.packageMainAsset);
            return main == null || main.isEnabled;
        }
    }
}
