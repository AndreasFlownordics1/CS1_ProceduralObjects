using System;
using System.Collections.Generic;
using System.IO;
using CS1ProceduralObjects.InGame;
using UnityEngine;
using Mode = SimulationManager.UpdateMode;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>The test in the game can bring the objects of an old city into a new one (tests/ingame/OldCity.cs). Here it does that without a map on the screen.</summary>
    internal static class NewCity
    {
        private const int Side = OldCity.Side, Middle = Side / 2, Meter = 64;

        private static void Check(bool ok, string name) { GameTests.Check(ok, name); }

        /// <summary>Hills and lakes, and one plain that is large enough. It is 80 m high, and lies in the north east.</summary>
        private static ushort[] Land(bool[] wet)
        {
            ushort[] land = new ushort[Side * Side];
            for (int z = 0; z < Side; z++)
                for (int x = 0; x < Side; x++)
                {
                    float high = 60f + 25f * Mathf.Sin(x / 7f) * Mathf.Cos(z / 9f);
                    if (OnPlain(x, z)) high = 80f + ((x + z) % 3) / 64f;
                    land[z * Side + x] = (ushort)(high * Meter);
                    wet[z * Side + x] = high < 45f;
                }
            return land;
        }

        private static bool OnPlain(int x, int z) { return x >= 500 && x <= 830 && z >= 560 && z <= 830; }

        private static int Near(float at) { return Mathf.RoundToInt(at / 16f) + Middle; }

        /// <summary>A place on the map in words, as the old mod stores it.</summary>
        private static bool Place(string words, out Vector3 at)
        {
            at = Vector3.zero;
            string[] parts = words.Trim('(', ')', ' ').Split(',');
            if (parts.Length != 3) return false;
            for (int i = 0; i < 3; i++)
            {
                float f;
                if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) return false;
                at[i] = f;
            }
            return true;
        }

        public static void Run(Game G)
        {
            string folder = Path.Combine(GameTests.Root, "old/cities");
            if (!OldCity.IsIn(folder)) { Console.WriteLine("  The files of an old city are not here, so nothing was brought in."); return; }
            Check(!OldCity.IsIn(GameTests.Root), "without the files there is nothing to bring in");
            OldCity city = new OldCity(folder);
            bool[] wet = new bool[Side * Side];
            ushort[] land = Land(wet), before = (ushort[])land.Clone(), old = new ushort[Side * Side];
            Buffer.BlockCopy(File.ReadAllBytes(Path.Combine(folder, OldCity.Name + ".ground.bin")), 0, old, 0, 2 * old.Length);

            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            float water = city.Choose(land, wet);
            long chose = time.ElapsedMilliseconds;
            int outside = 0;
            foreach (StoredObject o in city.Objects) if (!OnPlain(Near(o.Position[0]) + city.East, Near(o.Position[2]) + city.North)) outside++;
            Check(water == 0f && outside == 0 && city.Up == 80 - 250, "it finds the plain: " + city.Move + ", " + outside + " objects outside, " + water + " % water");
            time = System.Diagnostics.Stopwatch.StartNew();
            city.Shape(land);
            Console.WriteLine("  Found the place in " + chose + " ms, and made the land in " + time.ElapsedMilliseconds + " ms. Moved by " + city.Move);
            int wrong = 0, steep = 0, worst = 0, far = 0, changed = 0;
            foreach (StoredObject o in city.Objects)
            {
                int x = Near(o.Position[0]), z = Near(o.Position[2]);
                if (land[(z + city.North) * Side + x + city.East] != old[z * Side + x] + city.Up * Meter) wrong++;
            }
            Check(wrong == 0, "the land under every object has the form it had: " + wrong + " wrong");
            int minX = Side, maxX = 0, minZ = Side, maxZ = 0;
            foreach (StoredObject o in city.Objects) { int x = Near(o.Position[0]) + city.East, z = Near(o.Position[2]) + city.North; minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minZ = Math.Min(minZ, z); maxZ = Math.Max(maxZ, z); }
            for (int i = 0; i < land.Length; i++)
            {
                if (land[i] == before[i]) continue;
                changed++;
                int x = i % Side, z = i / Side;
                if (x < minX - 20 || x > maxX + 20 || z < minZ - 20 || z > maxZ + 20) far++;
                foreach (int beside in new int[] { i - 1, i + 1, i - Side, i + Side })
                {
                    int from = (beside / Side - city.North) * Side + beside % Side - city.East, here = i - city.North * Side - city.East;
                    // In the old city itself there may be a wall of rock.
                    bool same = land[i] == old[here] + city.Up * Meter && land[beside] == old[from] + city.Up * Meter;
                    // It rises by up to 8 m, and a little more where it lies between two old heights that are far apart.
                    if (same || Math.Abs(land[i] - land[beside]) <= 9 * Meter + Math.Abs(before[i] - before[beside])) continue;
                    steep++;
                    worst = Math.Max(worst, Math.Abs(land[i] - land[beside]));
                }
            }
            Check(changed > 1000 && far == 0 && steep == 0, "the land around it is only changed where it has to be: " + changed + " heights changed, " + far + " far away, " + steep + " cliffs of up to " + worst / 64f + " m");
            Vector3 free = city.FreePlace();
            float nearest = float.MaxValue;
            foreach (StoredObject o in city.Objects) nearest = Mathf.Min(nearest, Mathf.Max(Mathf.Abs(o.Position[0] + city.Move.x - free.x), Mathf.Abs(o.Position[2] + city.Move.z - free.z)));
            Check(nearest > 40f && free.y == 80f, "there is a free place beside them: " + free + ", " + nearest + " m from the nearest object");

            G.Open(G.FileWith(new Dictionary<string, byte[]>()), Mode.NewGameFromMap, "New");
            Check(City.Trouble == Trouble.None && City.Record != null && City.Record.Objects.Count == 0, "a new city has no objects");
            Check(GameObject.Find("Logic_ProceduralObjects") != null && TheOldMod.Running == null, "our own small file is there, and the test does not take it for the old mod");
            byte[] empty = G.Save();
            Check(G.Stored(empty).Count == 0, "and nothing is stored in it");
            Controller was = Controller.Current;
            city.BringIn();
            G.Frames(3);
            Check(Controller.Current != null && !ReferenceEquals(Controller.Current, was) && City.Trouble == Trouble.None && City.Record.Objects.Count == 12861 && Controller.Current.Drawing != null, "the objects are in the city");
            Check(G.Stored(empty).Count == 0, "the file is as it was before the player saves");
            byte[] file = G.Save();
            List<StoredObject> there = city.Objects.ConvertAll<StoredObject>(delegate(StoredObject o)
            {
                StoredObject c = o.Copy();
                c.Position = new float[] { o.Position[0] + 16f * city.East, o.Position[1] + city.Up, o.Position[2] + 16f * city.North };
                return c;
            });
            List<StoredObject> now = Parts.In(file);
            Check(now.Count == there.Count && Parts.Same(Record.WriteObjects(now), Record.WriteObjects(there)), "the city stores every one of them, moved by the same and with nothing else changed");
            // The way of an elevator is stored as places on the map.
            int movers = 0, astray = 0;
            for (int i = 0; i < now.Count; i++)
            {
                Movement here = Movement.Of(now[i]), meant = Movement.Of(there[i]);
                if (here == null && meant == null) continue;
                movers++;
                Vector3 way, first;
                Quaternion turn;
                here.At(1.5, out way, out turn);
                meant.At(1.5, out first, out turn);
                string[] words = now[i].Modules[0].Values, old2 = city.Objects[i].Modules[0].Values;
                int places = 0;
                for (int k = 0; k < words.Length; k++)
                {
                    Vector3 a, b;
                    if (Place(words[k], out a) && Place(old2[k], out b) && (a - b - city.Move).magnitude < 0.01f) places++;
                }
                if ((way - first).magnitude > 0.001f || way.magnitude > 40f || places != 2) astray++;
            }
            Check(movers == 29 && astray == 0, "the " + movers + " elevators go the same way in the new place, and " + astray + " go astray");
            Check(G.Stored(file).ContainsKey(CityRecord.LayersName) == (city.Layers.Count > 0), "and their " + city.Layers.Count + " layers");
            Check(!Directory.Exists(City.Copies) || Directory.GetFiles(City.Copies).Length == 0, "there is no copy, because the old mod has stored nothing here");
            now = there = null;
            G.Menu();
            G.Open(file, Mode.LoadGame, "New");
            Check(City.Trouble == Trouble.None && City.Record.Objects.Count == 12861 && Controller.Current.Missing.All == 12861, "they are there when the city is opened again");
            Check(Parts.Same(G.Save(), file) || Parts.Same(G.Stored(G.Save())[CityRecord.ObjectsName], G.Stored(file)[CityRecord.ObjectsName]), "and stay as they are when it is saved again");
            G.Menu();
        }
    }
}
