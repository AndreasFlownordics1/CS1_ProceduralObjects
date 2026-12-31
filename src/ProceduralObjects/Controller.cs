using System;
using System.Diagnostics;
using System.IO;
using ColossalFramework;
using ColossalFramework.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// Shows the objects of the open city and talks with the player. There is one from when a city has been loaded until it is closed. All of it
    /// happens on the main thread.
    /// </summary>
    public sealed class Controller : MonoBehaviour
    {
        /// <summary>How long it may take in one frame to make meshes for what has been changed, in milliseconds.</summary>
        private const float BuildTime = 4f;
        /// <summary>In seconds. A slider changes many times before it is let go.</summary>
        private const float SaveAfter = 1f;

        public static Controller Current { get; private set; }
        public static string FilePath { get { return Path.Combine(DataLocation.localApplicationData, "CS1_ProceduralObjects.xml"); } }

        public Settings Settings { get; private set; }
        public Keys Keys { get; private set; }
        /// <summary>Null as long as there is nothing to show.</summary>
        public Drawing Drawing { get; private set; }
        /// <summary>What the objects in this city need and this computer does not have. Null when there are no objects.</summary>
        public Missing Missing { get; private set; }
        /// <summary>Where the player changes things. Null when nothing can be changed in this city.</summary>
        public Studio Studio { get; private set; }
        /// <summary>What Move It and Find It see of the objects. Null when they cannot see them.</summary>
        public Outside Outside { get; private set; }

        internal int PictureCount { get { return _pictures == null ? 0 : _pictures.Count; } }
        internal long PictureBytes { get { return _pictures == null ? 0 : _pictures.Bytes; } }

        private Assets _assets;
        private Pictures _pictures;
        private Transform _camera;
        private OpenButton _button;
        private Dialog _dialog;
        private Message _message;
        private Titles _titles;
        private int _troubles;
        private bool _tell, _unsaved, _hasButton;
        private float _saveAt;

        /// <summary>A city is open. What it has stored was read while it was loaded.</summary>
        public static void Begin()
        {
            Stopwatch time = Stopwatch.StartNew();
            Stop();
            Controller c = new GameObject("CS1_ProceduralObjects_Controller").AddComponent<Controller>();
            Current = c;
            c.Open();
            Log.Write("Ready " + time.ElapsedMilliseconds + " ms after the city was loaded.");
        }

        public static void Stop()
        {
            Controller c = Current;
            if (ReferenceEquals(c, null)) return;
            Current = null;
            c.Close();
            if (c != null) Destroy(c.gameObject);
        }

        private void Open()
        {
            Api.Begin();
            Settings = Settings.Load(FilePath, Log.Write);
            Use();
            // There may be something to tell from when the city was read.
            _troubles = City.Trouble == Trouble.None ? City.Troubles : City.Troubles - 1;
            if (City.Trouble == Trouble.OldMod) return;
            _hasButton = true;
            Assets.Look();
            if (City.Record != null && City.Record.Objects.Count > 0) Show();
            if (City.Record != null && City.Record.Problem == null) Studio = new Studio(this, City.Record);
            if (!Standing.HasProps) Log.Write("Another mod keeps the props of this city in a list of its own, as Extended Managers Library does for Prop Anarchy. The props of the game are left alone.");
            MeetOthers();
            _tell = Missing != null && Missing.Things.Count > 0 && !Settings.See(City.Name ?? "", Missing.Mark) && Settings.TellMissing;
            if (_tell) SaveSoon();
        }

        private void Close()
        {
            if (_unsaved) Save();
            Say(null);
            LeaveOthers();
            if (Studio != null) Studio.Close();
            Studio = null;
            if (_button != null) _button.Destroy();
            _button = null;
            UiKit.Forget();
            Hide();
            if (_titles != null) _titles.Close();
        }

        // The objects

        private void Show()
        {
            CityRecord record = City.Record;
            try
            {
                Stopwatch time = Stopwatch.StartNew();
                _assets = new Assets();
                _pictures = new Pictures(delegate { return Library.Index; }) { Largest = Settings.LargestPicture };
                Drawing = new Drawing(_assets, _pictures) { Far = Settings.Far, GroundAt = delegate(Vector3 at) { return Ground.Height(at); }, WaterAt = delegate(Vector3 at) { return Ground.Water(at); } };
                foreach (StoredLayer l in record.Layers) if (l.Hidden) Drawing.Hide(l.Id, true);
                _pictures.Learn(record.Objects);
                foreach (StoredObject o in record.Objects) Drawing.Add(o);
                long added = time.ElapsedMilliseconds;
                Drawing.Build(float.MaxValue);
                Missing = Missing.In(record.Objects, delegate(StoredObject o) { return _assets.Find(o.Asset, o.Kind == StoredObject.Building) != null; }, delegate(string p) { return Library.Index.Find(p) != null; }, _pictures.Fonts.Has);
                Log.Write("Shows " + Drawing.Shows + " of " + record.Objects.Count + " objects in " + Drawing.Meshes + " meshes with " + Drawing.Looks + " looks and " + _pictures.Count + " pictures of " + _pictures.Bytes / 1048576 + " MB. It took " + added + " + " + (time.ElapsedMilliseconds - added) + " ms.");
                for (int i = 0; i < Drawing.Problems.Count && i < 20; i++) Log.Write(Drawing.Problems[i]);
                foreach (string problem in _pictures.Fonts.Problems) Log.Write(problem);
                if (Missing.Things.Count > 0) Log.Write(Missing.Hidden + " objects have no asset here, and " + Missing.Plain + " lack a picture or a font. That comes to " + Missing.Things.Count + " missing things.");
                Rest();
            }
            catch (Exception e) { Fail(e); }
        }

        private void Hide()
        {
            if (Drawing != null) Drawing.Close();
            if (_pictures != null) _pictures.Close();
            if (_assets != null) _assets.Close();
            Drawing = null;
            _pictures = null;
            _assets = null;
            Missing = null;
        }

        /// <summary>What shows the objects. In a city without any it is only made when the player wants to add some.</summary>
        internal Drawing Need()
        {
            if (Drawing == null) Show();
            return Drawing;
        }

        /// <summary>Lets go of what is only needed while pictures and shapes are made.</summary>
        internal void Rest()
        {
            _pictures.Rest();
            _assets.Rest();
        }

        /// <summary>Nothing is shown any more, and the city keeps its objects.</summary>
        private void Fail(Exception e)
        {
            City.Stop(e);
            LeaveOthers();
            Drop();
            try { Hide(); }
            catch (Exception x)
            {
                Log.Write(x.ToString());
                Drawing = null;
            }
        }

        /// <summary>Something went wrong in the panel. It is closed, everything is shown anew, and the player can open it again.</summary>
        private void FailPanel(Exception e)
        {
            Log.Write(e.ToString());
            Drop();
            try { Hide(); } catch (Exception x) { Fail(x); return; }
            Show();
            if (Drawing == null) return;
            Studio = new Studio(this, City.Record);
            Say(new Message { Title = Text.Title, Words = Text.PanelBroke });
        }

        private void Drop()
        {
            Studio s = Studio;
            Studio = null;
            try { if (s != null) s.Close(); }
            catch (Exception x) { Log.Write(x.ToString()); }
        }

        /// <summary>Looks for pictures and fonts again, and shows everything anew.</summary>
        public void Again()
        {
            if (Drawing == null) { Library.Forget(); return; }
            if (Studio != null && Studio.Editor != null) Studio.Editor.End();
            Library.Forget();
            Hide();
            Show();
            if (Studio != null) Studio.Renew();
        }

        private void LookAgain()
        {
            Again();
            TellMissing();
        }

        // Other mods

        /// <summary>Lets Move It and Find It see the objects. When that cannot be, Move It is kept from looking for them.</summary>
        internal void MeetOthers()
        {
            if (Outside == null && Studio != null && Settings.ForOthers) Outside = Outside.Begin(this, City.Record);
            if (Outside == null || !Mods.JoinMoveIt()) Mods.QuietMoveIt(true);
        }

        private void LeaveOthers()
        {
            Outside o = Outside;
            Outside = null;
            if (o == null) return;
            Mods.QuietMoveIt(false);
            try { o.Close(); }
            catch (Exception e) { Log.Write(e.ToString()); }
        }

        /// <summary>Something went wrong between another mod and ours. Everything else goes on.</summary>
        internal void FailOthers(Exception e)
        {
            Log.Write("Other mods cannot see the objects any more. " + e);
            LeaveOthers();
        }

        // Every frame

        private void LateUpdate()
        {
            if (Drawing != null)
                try { Watch(); }
                catch (Exception e) { Fail(e); }
            if (_hasButton) TickButton();
            if (_troubles != City.Troubles)
            {
                _troubles = City.Troubles;
                if (City.Trouble != Trouble.None) Say(new Message { Title = Text.Title, Words = Words(City.Trouble) });
            }
            // The game is still busy with its own windows when a city opens, so ours waits for the first frame.
            else if (_tell) TellMissing();
            if (_dialog != null) TickDialog();
            if (_unsaved && Time.realtimeSinceStartup > _saveAt) Save();
        }

        /// <summary>The name under which the game tells its shaders how light it is.</summary>
        private const string Daylight = "_GiantMarshmallow";

        private void Watch()
        {
            Drawing.Build(BuildTime);
            if (_camera == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                _camera = main.transform;
            }
            SimulationManager city = Singleton<SimulationManager>.instance;
            Drawing.Watch(_camera.position, city.m_isNightTime);
            Drawing.Light(Shader.GetGlobalFloat(Daylight), city.m_simulationTimer);
            // Move It asks where things are stored, so they have to stand there while it is open.
            if (Drawing.HasMoving) Drawing.Run(city.m_simulationTimeDelta, !Settings.Has(Function.Movement) || Outside != null && Outside.IsInUse, Studio == null ? null : Studio.PreviewNow());
            if (Studio == null) return;
            try
            {
                Api.Tick();
                Studio.Tick();
            }
            catch (Exception e) { FailPanel(e); }
        }

        // Opening the panel

        private void TickButton()
        {
            try
            {
                if (_button != null && _button.Outdated) { _button.Destroy(); _button = null; }
                if (_button == null) _button = new OpenButton(this);
                _button.Tick();
                if (Shortcuts.Pressed(Keys[Command.Open]) && !Shortcuts.Typing) Open(delegate { Studio.KeyPressed(); });
                if (Shortcuts.Pressed(Keys[Command.Make]) && !Shortcuts.Typing) Open(delegate { Studio.MakePressed(); });
            }
            catch (Exception e)
            {
                Log.Write("The panel cannot be opened in this city. " + e);
                _hasButton = false;
            }
        }

        /// <summary>Opens the panel, or closes it.</summary>
        public void Toggle() { Open(delegate { Studio.Toggle(); }); }

        private void Open(Action how)
        {
            // The objects in this city are left alone, and the player is told why once more.
            if (Studio == null) { if (City.Trouble != Trouble.None) Say(new Message { Title = Text.Title, Words = Words(City.Trouble) }); return; }
            if (Outside != null) Outside.Finish();
            try { how(); }
            catch (Exception e) { FailPanel(e); }
        }

        // Windows

        private static string Words(Trouble trouble)
        {
            switch (trouble)
            {
                case Trouble.OldMod: return Mods.OldModIsOn() ? Text.OldModOn : Text.OldModRuns;
                case Trouble.Unreadable: return Text.Unreadable;
                case Trouble.PartlyRead: return Text.PartlyRead;
                case Trouble.NotSaved: return string.Format(Text.NotSaved, City.Reason);
                default: return Text.NotShown;
            }
        }

        /// <summary>Shows the list of what is missing in this city.</summary>
        public void TellMissing()
        {
            _tell = false;
            if (Missing == null) return;
            Say(MissingList.Of(Missing, Titles, LookAgain, TellMissing));
        }

        private Titles Titles { get { return _titles ?? (_titles = new Titles(delegate { if (_dialog != null) _dialog.Refresh(); })); } }

        /// <summary>Shows what others need to see the objects in the city.</summary>
        internal void TellNeeds(Sharing s) { Say(MissingList.Of(s, Titles, delegate { if (Studio != null) Studio.Say(Text.ListCopied); })); }

        internal void Tell(string title, string words, string other, string help, Action act) { Say(new Message { Title = title, Words = words, Other = other, OtherHelp = help, DoOther = act }); }

        /// <summary>Shows what something needs that the player wants to put in the city.</summary>
        /// <param name="lost">How many objects in its file cannot be read.</param>
        /// <param name="put">Puts in the ones that can be shown. Null when there are none.</param>
        internal void TellLacks(string name, Missing missing, int lost, Action put)
        {
            Message m = MissingList.Of(name, missing, lost, Titles);
            if (put != null)
            {
                m.Yes = Text.PutRest;
                m.DoYes = delegate
                {
                    try { put(); }
                    catch (Exception e) { FailPanel(e); }
                };
            }
            Say(m);
        }

        /// <summary>Asks the player before something is done.</summary>
        internal void Ask(string words, string yes, Action act)
        {
            Say(new Message
            {
                Title = Text.Title, Words = words, Yes = yes,
                DoYes = delegate
                {
                    try { act(); }
                    catch (Exception e) { FailPanel(e); }
                }
            });
        }

        /// <param name="message">Null closes the window.</param>
        private void Say(Message message)
        {
            if (_dialog != null) _dialog.Destroy();
            _dialog = null;
            _message = message;
            if (message == null) return;
            try { _dialog = new Dialog(message, delegate { Say(null); }); }
            // The player cannot see it, but the objects are still there.
            catch (Exception e) { Log.Write("A window could not be opened. " + message.Words + " " + e); }
        }

        private void TickDialog()
        {
            try { if (_dialog.Outdated) Say(_message); else _dialog.Tick(); }
            catch (Exception e)
            {
                Log.Write("A window was closed. " + e);
                Say(null);
            }
        }

        // Settings

        public void Change(Action<Settings> change)
        {
            int largest = Settings.LargestPicture;
            bool others = Settings.ForOthers;
            string look = Settings.Look;
            change(Settings);
            Settings.Repair();
            if (look != Settings.Look)
            {
                Use();
                if (Studio != null) Studio.Remake();
            }
            if (others != Settings.ForOthers) { if (others) LeaveOthers(); else MeetOthers(); }
            if (_button != null) _button.Refresh();
            if (Drawing != null) Drawing.Far = Settings.Far;
            if (Drawing != null && largest != Settings.LargestPicture) Again();
            SaveSoon();
        }

        /// <summary>The keys and units are asked for all the time, so they are only looked up when they are new.</summary>
        private void Use()
        {
            Keys = new Keys(Settings);
            Units.Use(Settings);
        }

        internal void SaveSoon()
        {
            _unsaved = true;
            _saveAt = Time.realtimeSinceStartup + SaveAfter;
        }

        private void Save()
        {
            _unsaved = false;
            try { Settings.Save(FilePath); }
            catch (Exception e) { Log.Write("The settings could not be saved. " + e.Message); }
        }
    }
}
