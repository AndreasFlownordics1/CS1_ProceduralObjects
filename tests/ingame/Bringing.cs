using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using ColossalFramework;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// How the test begins in a new city, where there is nothing to look at. It asks the player, brings in the objects of <see cref="OldCity"/> and
    /// goes on with them as in any other city. They stay there when it is done.
    /// </summary>
    public sealed partial class GameRun
    {
        /// <summary>One of the game's own maps, with a large dry plain.</summary>
        private const string Map = "Diamond Coast";
        /// <summary>
        /// Fewer objects than this in a new city are the player's own, made a moment ago. And when no more than this cannot be seen, there is
        /// enough to look at.
        /// </summary>
        private const int Few = 1000;
        /// <summary>The objects in the city are there because of the test.</summary>
        private bool _brought;
        /// <summary>The city in which the player let the test turn packages on. The game loads them with the next one.</summary>
        private static SimulationMetaData _turnedOnIn;

        /// <param name="there">How many objects are in the city already.</param>
        private IEnumerator BringIn(int there)
        {
            if (there > 0)
            {
                End("There " + (there == 1 ? "is 1 object" : "are " + Many(there) + " objects") + " in this city already, and the test only brings in those of " + OldCity.Name + " when there are none.\n\nDelete what is there, or start a new city on the map " + Map + ". Then press Ctrl + Shift + F7 again.");
                yield break;
            }
            if (!OldCity.IsIn(Folder)) { End("There are no objects in this city to look at."); yield break; }
            if (!IsNew)
            {
                End("There are no objects in this city.\n\nStart a new city on the map " + Map + ", and press Ctrl + Shift + F7 there. The test can bring in the objects of " + OldCity.Name + ".");
                yield break;
            }
            string next = "\n\nGo to the main menu, start a new city on the map " + Map + " again, and press Ctrl + Shift + F7 there.";
            if (ReferenceEquals(_turnedOnIn, About))
            {
                End("The packages are turned on, but the game only loads them with the next city." + next);
                yield break;
            }
            OldCity city = null;
            yield return Aside(delegate { city = new OldCity(Folder); });
            string all = Many(city.Objects.Count);

            // The game does not load what is turned off, and that cannot be changed while a city is open.
            List<string> names = city.Objects.ConvertAll<string>(delegate(StoredObject o) { return o.Asset ?? ""; });
            Dictionary<string, Stock.State> states = Stock.Look(names);
            int hidden = names.FindAll(delegate(string n) { return states[n] == Stock.State.TurnedOff; }).Count;
            bool yes = false;
            if (hidden > 0)
            {
                Dictionary<ulong, bool> packages = new Dictionary<ulong, bool>();
                foreach (string n in names) if (states[n] == Stock.State.TurnedOff) packages[Missing.Number(n)] = true;
                bool one = packages.Count == 1;
                yield return Ask("The test can bring in the " + all + " objects of " + OldCity.Name + ".\n\n" + packages.Count + " of the packages they need " + (one ? "is" : "are") + " turned off in Content Manager. Without " + (one ? "it" : "them") + ", " + Many(hidden) + " of the objects cannot be seen. Turn " + (one ? "it" : "them") + " on?", "Turn on", delegate { yes = true; });
                if (yes)
                {
                    Stock.TurnOn(names);
                    _turnedOnIn = About;
                }
                End(yes ? (one ? "It is turned on now, and the game loads it" : "They are turned on now, and the game loads them") + " with the next city." + next : null);
                yield break;
            }

            // Opened from inside another city, this one got what was loaded already, and the game did not look for anything new.
            Assets loaded = new Assets();
            int late = city.Objects.FindAll(delegate(StoredObject o) { return states[o.Asset ?? ""] == Stock.State.NextTime && loaded.Find(o.Asset, o.Kind == StoredObject.Building) == null; }).Count;
            loaded.Close();
            if (late >= Few)
            {
                yield return Ask(Many(late) + " of the " + all + " objects of " + OldCity.Name + " cannot be seen, because the game has not loaded their packages. It only does that for a city that is started from the main menu.\n\nIt is best to go there, start a new city on the map " + Map + ", and press Ctrl + Shift + F7 again. Go on without them?", "Go on", delegate { yes = true; });
                if (!yes) { End(null); yield break; }
                yes = false;
            }

            yield return Ask("There are no objects in this city yet. The test can bring in the " + all + " objects of " + OldCity.Name + ".\n\nIt makes the land flat for them and takes away the trees and roads that are in the way, so only do it in a new city that you do not need for anything else.", "Bring in", delegate { yes = true; });
            if (!yes) { End(null); yield break; }
            Say(new Message { Title = "Test", Words = "The land is made ready, and the objects are brought in. This takes less than a minute." });
            yield return Frames(3);

            // The tests in Unity have no map.
            TerrainManager terrain = Singleton<TerrainManager>.exists ? Singleton<TerrainManager>.instance : null;
            bool map = terrain != null && terrain.RawHeights != null;
            bool[] wet = new bool[OldCity.Side * OldCity.Side];
            if (map) yield return Try("The water", Look(terrain, wet));
            float water = map ? city.Choose(terrain.RawHeights, wet) : 0f;
            if (water > 1f)
            {
                End("There is not enough dry land on this map for the airport of " + OldCity.Name + ".\n\nStart a new city on the map " + Map + ", and press Ctrl + Shift + F7 there.");
                yield break;
            }
            if (map) yield return Simulate(city.MakeRoom);
            foreach (string s in city.Problems) Problem(s);
            city.BringIn();
            _brought = true;
            _controller = Controller.Current;
            // They are for another city, or for the same one somewhere else.
            File.Delete(Path.Combine(Folder, PlacesName));
            Line("The objects of " + OldCity.Name + " were brought into a new city, and moved by " + city.Move + " m. " + city.Trees + " trees and " + city.Roads + " pieces of road were taken away, and " + Number(water) + " % of the place was under water.");
            if (map) yield return Try("Something of the game's own", Decorate(city.FreePlace()));
            FlyTo(city.Heart);
            // The list of what is missing opens by itself.
            yield return Wait(3f);
        }

        private static string Many(int n) { return n.ToString("#,0", CultureInfo.InvariantCulture); }

        /// <summary>What the game knows about the open city. Each city has its own.</summary>
        private static SimulationMetaData About { get { return Singleton<SimulationManager>.exists ? Singleton<SimulationManager>.instance.m_metaData : null; } }

        /// <summary>Whether the city was made from a map since the game loaded it last, so nothing in it can be lost.</summary>
        private static bool IsNew { get { return About != null && About.m_updateMode == SimulationManager.UpdateMode.NewGameFromMap; } }

        /// <summary>The test does not even begin.</summary>
        /// <param name="why">Null when the player knows.</param>
        private void End(string why)
        {
            _finished = true;
            Report = why ?? "The player did not want it.";
            Say(why == null ? null : new Message { Title = "Test", Words = why });
            Destroy(this);
        }

        /// <summary>Asks the player something, and waits for the answer.</summary>
        private IEnumerator Ask(string words, string button, Action yes)
        {
            Message question = new Message { Title = "Test", Words = words, Yes = button, DoYes = yes };
            Say(question);
            FieldInfo now = typeof(Controller).GetField("_message", Hidden);
            while (ReferenceEquals(now.GetValue(_controller), question)) yield return null;
        }

        private static IEnumerator Aside(Action what)
        {
            Exception wrong = null;
            Thread thread = new Thread(delegate() { try { what(); } catch (Exception e) { wrong = e; } });
            thread.IsBackground = true;
            thread.Start();
            while (thread.IsAlive) yield return null;
            if (wrong != null) throw new Exception("On another thread: " + wrong);
        }

        /// <summary>The game changes its cities on a thread of its own.</summary>
        private static IEnumerator Simulate(Action what)
        {
            Exception wrong = null;
            bool done = false;
            Singleton<SimulationManager>.instance.AddAction(delegate
            {
                try { what(); }
                catch (Exception e) { wrong = e; }
                done = true;
            });
            for (float until = Time.realtimeSinceStartup + 120f; !done;)
            {
                if (Time.realtimeSinceStartup > until) throw new Exception("The game did not change the city.");
                yield return null;
            }
            if (wrong != null) throw new Exception("On the thread of the simulation: " + wrong);
        }

        /// <summary>Finds out where there is water.</summary>
        private static IEnumerator Look(TerrainManager terrain, bool[] wet)
        {
            WaterSimulation.Cell[] cells = terrain.WaterSimulation.BeginRead();
            try { for (int i = 0; i < wet.Length; i++) wet[i] = cells[i].m_height > 8; }
            finally { terrain.WaterSimulation.EndRead(); }
            yield break;
        }

        /// <summary>A map has nothing of the game's own that the test could take hold of, so it puts three props and a small park beside the airport.</summary>
        private IEnumerator Decorate(Vector3 at)
        {
            List<PropInfo> props = new List<PropInfo>();
            for (uint i = 0; i < PrefabCollection<PropInfo>.LoadedCount() && props.Count < 3; i++)
            {
                PropInfo p = PrefabCollection<PropInfo>.GetLoaded(i);
                if (p == null || p.name.IndexOf('.') >= 0 || p.m_mesh == null || p.m_material == null || p.m_isDecal || p.m_isMarker || Some(p.m_variations) || Some(p.m_effects)) continue;
                float size = p.m_mesh.bounds.size.magnitude;
                if (p.m_material.shader.name == "Custom/Props/Prop/Default" && size > 1.5f && size < 6f) props.Add(p);
            }
            BuildingInfo park = null;
            for (uint i = 0; i < PrefabCollection<BuildingInfo>.LoadedCount() && park == null; i++)
            {
                BuildingInfo b = PrefabCollection<BuildingInfo>.GetLoaded(i);
                if (b != null && b.name.IndexOf('.') < 0 && b.m_buildingAI is ParkAI && b.m_mesh != null && b.m_cellWidth <= 4 && b.m_cellLength <= 4 && !Some(b.m_subBuildings)) park = b;
            }
            int made = 0;
            bool built = false;
            yield return Simulate(delegate
            {
                SimulationManager city = Singleton<SimulationManager>.instance;
                ushort one;
                foreach (PropInfo p in props) if (Singleton<PropManager>.instance.CreateProp(out one, ref city.m_randomizer, p, at + new Vector3(8f * made, 0f, 0f), 0f, true)) made++;
                built = !ReferenceEquals(park, null) && Singleton<BuildingManager>.instance.CreateBuilding(out one, ref city.m_randomizer, park, at + new Vector3(0f, 0f, 40f), 0f, 0, city.m_currentBuildIndex);
                if (built) city.m_currentBuildIndex++;
            });
            Line("Beside them it put " + made + " props of the game (" + string.Join(", ", props.ConvertAll<string>(delegate(PropInfo p) { return p.name; }).ToArray()) + ") and " + (built ? "the park " + park.name : "no building") + ", to take hold of later.");
        }

        private static bool Some(Array a) { return a != null && a.Length > 0; }

        /// <summary>The airport lies outside of what the player owns, where the camera cannot go otherwise.</summary>
        private void FlyTo(Vector3 at)
        {
            if (_eye == null) return;
            _eye.m_unlimitedCamera = true;
            _eye.ClearTarget();
            _eye.m_targetPosition = _eye.m_currentPosition = at;
            _eye.m_targetAngle = _eye.m_currentAngle = new Vector2(0f, 40f);
            _eye.m_targetSize = _eye.m_currentSize = 1200f;
        }
    }
}
