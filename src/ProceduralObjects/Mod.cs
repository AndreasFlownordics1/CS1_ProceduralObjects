using System;
using System.Reflection;
using ColossalFramework;
using ICities;

[assembly: AssemblyTitle("CS1_ProceduralObjects")]
[assembly: AssemblyVersion("0.9.2." + CS1ProceduralObjects.Mod.Copy)]

namespace CS1ProceduralObjects
{
    /// <summary>The only class in our two files that says it is a mod. With two of them the game starts neither.</summary>
    public class Mod : IUserMod
    {
        /// <summary>
        /// The end of the version. The game takes two files with the same name and version for one, and then only the copy from the Workshop is
        /// there, also when that one is turned off. So the copy that install.ps1 puts in Addons\Mods has a version of its own, in both files.
        /// </summary>
#if WORKSHOP
        internal const string Copy = "0";
#else
        internal const string Copy = "1";
#endif

        public string Name { get { return Text.Name; } }
        public string Description { get { return Text.Description; } }

        /// <summary>The game calls this when the mod is turned off or its file is replaced, also while a city is open.</summary>
        public void OnDisabled()
        {
            // The game asks for nothing more from a mod that is off, so what has been changed is put in the city's data now.
            SimulationManager simulation = Singleton<SimulationManager>.exists ? Singleton<SimulationManager>.instance : null;
            if (simulation != null && simulation.m_SerializableDataWrapper != null) City.Write(new GameStorage(simulation.m_SerializableDataWrapper));
            Controller.Stop();
            Maker.Stop();
            City.Close();
        }

        public void OnSettingsUI(UIHelperBase helper) { OptionsPage.Build(helper); }
    }

    /// <summary>The game tells us here when a city opens and closes, on the main thread.</summary>
    public class Loading : LoadingExtensionBase
    {
        /// <summary>The game makes this when a city begins to load, and again when any mod is turned on or off in an open city.</summary>
        public override void OnCreated(ILoading loading)
        {
            base.OnCreated(loading);
            if (!loading.loadingComplete || loading.currentMode == AppMode.ThemeEditor) return;
            if (loading.currentMode == AppMode.AssetEditor) { if (Maker.Current == null) Maker.Begin(); }
            else if (Controller.Current == null) Begin();
            // It may be Move It that has just been turned on.
            else if (City.Trouble != Trouble.OldMod) Controller.Current.MeetOthers();
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            Controller.Stop();
            Maker.Stop();
            bool asset = mode == LoadMode.NewAsset || mode == LoadMode.LoadAsset;
            if (asset || mode == LoadMode.NewTheme || mode == LoadMode.LoadTheme) City.Close(); else Begin();
            if (asset) Maker.Begin();
        }

        private void Begin()
        {
            OldNames.Look();
            // The city was read while it was loaded, unless the mod has just been turned on.
            if (!City.IsRead) City.Read(new GameStorage(managers.serializableData));
            if (City.Record != null && Mods.OldModRuns()) City.LeaveAlone();
            try { Controller.Begin(); }
            catch (Exception e)
            {
                City.Stop(e);
                Controller.Stop();
            }
        }

        public override void OnLevelUnloading()
        {
            Controller.Stop();
            Maker.Stop();
            City.Close();
            base.OnLevelUnloading();
        }
    }
}
