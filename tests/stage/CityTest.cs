using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using ColossalFramework.IO;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// The whole mod opens the largest old city: it reads what is stored on the thread of the simulation, finds its assets among those the game
    /// has loaded, shows them, tells what is missing, and saves. The assets are those from the Workshop that are on this computer.
    /// </summary>
    public class CityTest : PlayTest
    {
        protected override IEnumerator Play()
        {
            Longest = 150f;
            yield return Open(new Dictionary<string, byte[]>(), LoadMode.LoadGame, "Without objects");
            Check(Mod != null && Mod.Drawing == null && Mod.Missing == null, "a city without objects has nothing to show");
            yield return Leave();

            Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
            Dictionary<string, byte[]> stored = new Dictionary<string, byte[]>();
            yield return OpenOld("Haneda29", stored);
            Dictionary<string, byte[]> before = new Dictionary<string, byte[]>(stored);
            Stopwatch time;
            Check(City.Trouble == Trouble.None && Mod.Drawing != null, "the city is shown");
            Check(!Mod.Missing.Things.Exists(delegate(MissingThing t) { return t.Kind == MissingThing.Kinds.Font; }), "the signs have their font");
            Check(Mod.Drawing.Shows > 8000 && Mod.Drawing.Shows + Mod.Missing.Hidden == City.Record.Objects.Count, "every object with an asset is shown, and the rest are counted: " + Mod.Drawing.Shows + " + " + Mod.Missing.Hidden);
            Check(Window != null, "the player is told what is missing");
            yield return PointAway();
            yield return Shoot("1 opened");
            Check(TooLong(Window) == "", "all texts have room" + TooLong(Window));
            yield return Key(KeyCode.Escape);
            Check(Window == null, "the window is closed");
            Vector3[][] views = { Sign("Airport Taxiway"), new Vector3[] { new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f) }, new Vector3[] { Busy(0) + new Vector3(40f, 25f, 40f), Busy(0) }, new Vector3[] { Busy(5) + new Vector3(-70f, 40f, 30f), Busy(5) }, new Vector3[] { Busy(12) + new Vector3(30f, 60f, -90f), Busy(12) } };
            MethodInfo watch = typeof(Controller).GetMethod("LateUpdate", Hidden);
            for (int i = 0; i < views.Length; i++)
            {
                Look(views[i][0], views[i][1]);
                yield return Shoot("2 view " + (i + 1));
                Action frame = (Action)Delegate.CreateDelegate(typeof(Action), Mod, watch);
                frame();
                long least = long.MaxValue;
                time = Stopwatch.StartNew();
                // Twice, because something may happen once in that time, such as saving the settings. And so often that a few bytes each time
                // cannot hide in what was free before.
                for (int again = 0; again < 2; again++)
                {
                    long bytes = GC.GetTotalMemory(false);
                    for (int k = 0; k < 5000; k++) frame();
                    least = Math.Min(least, Math.Abs(GC.GetTotalMemory(false) - bytes));
                }
                double each = time.Elapsed.TotalMilliseconds / 10000.0;
                Check(least == 0, "our own work in a frame makes no new memory in view " + (i + 1) + ": " + least + " bytes");
                Note("Our own work in a frame takes " + each.ToString("0.000") + " ms in view " + (i + 1) + ".");
            }

            time = Stopwatch.StartNew();
            yield return Save();
            Note("Saved without changes in " + time.ElapsedMilliseconds + " ms.");
            bool same = stored.Count == before.Count;
            foreach (KeyValuePair<string, byte[]> p in before) same &= stored.ContainsKey(p.Key) && ReferenceEquals(stored[p.Key], p.Value);
            Check(same, "the stored data is not touched when nothing has changed");
            int things = Count();
            yield return Leave();
            Note(things + " things in the scene with the city, " + Count() + " without.");
            Check(Count() < 200, "the city takes its things with it");
        }

        private static int Count() { return FindObjectsOfType<MeshRenderer>().Length; }

        /// <summary>In front of the first sign with letters of this font.</summary>
        private static Vector3[] Sign(string font)
        {
            StoredObject o = City.Record.Objects.Find(delegate(StoredObject s) { return s.Asset == "2667019200.Steelplate x_Data" && s.Fields != null && s.Fields.Exists(delegate(StoredField f) { return f.Font == font; }); });
            Vector3 at = new Vector3(o.Position[0], o.Position[1], o.Position[2]);
            return new Vector3[] { at + new Vector3(4f, 9f, 5f), at };
        }

        /// <summary>A place where many objects stand, the busiest first.</summary>
        private static Vector3 Busy(int number)
        {
            Dictionary<string, List<Vector3>> squares = new Dictionary<string, List<Vector3>>();
            foreach (StoredObject o in City.Record.Objects)
            {
                Vector3 p = new Vector3(o.Position[0], o.Position[1], o.Position[2]);
                string key = Mathf.Floor(p.x / 60f) + " " + Mathf.Floor(p.z / 60f);
                if (!squares.ContainsKey(key)) squares[key] = new List<Vector3>();
                squares[key].Add(p);
            }
            List<List<Vector3>> busy = new List<List<Vector3>>(squares.Values);
            busy.Sort(delegate(List<Vector3> a, List<Vector3> b) { return b.Count.CompareTo(a.Count); });
            Vector3 middle = Vector3.zero;
            foreach (Vector3 p in busy[number]) middle += p / busy[number].Count;
            return middle;
        }
    }
}
