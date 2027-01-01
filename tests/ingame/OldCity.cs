using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// The objects of an old city and the land they stood on, to try in a new city. The old one needs more roads and tracks than this computer has,
    /// so the game cannot open it. All objects are moved by the same, to where the new land is driest and most even, and the land under them gets
    /// the form it had.
    /// </summary>
    public sealed class OldCity
    {
        public const string Name = "Haneda29";
        /// <summary>The game has the height of the land for every 16 m, in 1/64 m. The first one is in the south west, and the next one east of it.</summary>
        public const int Side = 1081;
        private const int Middle = Side / 2, Meter = 64;
        private const float Wide = 16f;
        /// <summary>The 25 squares in the middle are all that a player can buy.</summary>
        private const int First = 240, Last = 840;
        /// <summary>The land under the airport lay at this height, and the land around it lower.</summary>
        private const int Flat = 250;
        /// <summary>How much the land may rise from one height to the next beside the objects, and how many heights around them it is changed for that.</summary>
        private const int Steep = 8 * Meter, Around = 12;

        public readonly List<StoredObject> Objects;
        public readonly List<StoredLayer> Layers;
        private readonly ushort[] _land = new ushort[Side * Side];
        /// <summary>Where the objects stand, and the flat land between them.</summary>
        private readonly bool[] _mine = new bool[Side * Side];
        private readonly int _minX = Side, _minZ = Side, _maxX = -1, _maxZ = -1;

        /// <summary>How far everything is moved: in steps of 16 m to the east and to the north, and in meters up.</summary>
        public int East { get; private set; }
        public int North { get; private set; }
        public int Up { get; private set; }
        public Vector3 Move { get { return new Vector3(East * Wide, Up, North * Wide); } }
        /// <summary>What was taken away to make room.</summary>
        public int Trees { get; private set; }
        public int Roads { get; private set; }
        /// <summary>What went wrong with that. The objects can be looked at all the same.</summary>
        public readonly List<string> Problems = new List<string>();

        private static string[] Files(string folder) { return new string[] { Path.Combine(folder, Name + ".objects.bin"), Path.Combine(folder, Name + ".layers.bin"), Path.Combine(folder, Name + ".ground.bin") }; }

        /// <summary>Whether a folder has the three files of the city. They are not in the project, because the objects are the player's own.</summary>
        public static bool IsIn(string folder) { return Array.TrueForAll(Files(folder), File.Exists); }

        public OldCity(string folder)
        {
            string[] files = Files(folder);
            List<string> unknown = new List<string>();
            Objects = Record.ReadObjects(File.ReadAllBytes(files[0]), unknown);
            Layers = Record.ReadLayers(File.ReadAllBytes(files[1]), unknown);
            byte[] land = File.ReadAllBytes(files[2]);
            if (unknown.Count > 0 || land.Length != 2 * _land.Length) throw new InvalidDataException("The files of " + Name + " are not what they should be.");
            Buffer.BlockCopy(land, 0, _land, 0, land.Length);
            foreach (StoredObject o in Objects)
            {
                if (o.Position == null) continue;
                int x = Near(o.Position[0]), z = Near(o.Position[2]);
                for (int i = Math.Max(0, z - 2); i <= Math.Min(Side - 1, z + 2); i++)
                    for (int j = Math.Max(0, x - 2); j <= Math.Min(Side - 1, x + 2); j++) _mine[i * Side + j] = true;
                _minX = Math.Min(_minX, x - 2);
                _maxX = Math.Max(_maxX, x + 2);
                _minZ = Math.Min(_minZ, z - 2);
                _maxZ = Math.Max(_maxZ, z + 2);
            }
            for (int z = _minZ; z <= _maxZ; z++)
                for (int x = _minX; x <= _maxX; x++) _mine[z * Side + x] |= _land[z * Side + x] >= Flat * Meter - Meter / 2;
        }

        private static int Near(float at) { return Mathf.RoundToInt(at / Wide) + Middle; }

        /// <summary>Finds the place where the least has to be changed.</summary>
        /// <param name="land">The heights of the new city.</param>
        /// <param name="wet">Where there is water.</param>
        /// <returns>How much of the place is under water, in percent.</returns>
        public float Choose(ushort[] land, bool[] wet)
        {
            // Every third height tells enough.
            List<int> some = new List<int>();
            for (int z = _minZ; z <= _maxZ; z += 3) for (int x = _minX; x <= _maxX; x += 3) if (_mine[z * Side + x]) some.Add(z * Side + x);
            double least = double.MaxValue;
            float water = 100f;
            for (int north = First - _minZ; north <= Last - _maxZ; north += 5)
                for (int east = First - _minX; east <= Last - _maxX; east += 5)
                {
                    int move = north * Side + east, under = 0;
                    double sum = 0.0, squares = 0.0;
                    foreach (int i in some)
                    {
                        double high = land[i + move];
                        sum += high;
                        squares += high * high;
                        if (wet[i + move]) under++;
                    }
                    double mean = sum / some.Count, uneven = Math.Sqrt(Math.Max(0.0, squares / some.Count - mean * mean)) / Meter, share = 100.0 * under / some.Count;
                    if (uneven + 4.0 * share >= least) continue;
                    least = uneven + 4.0 * share;
                    water = (float)share;
                    East = east;
                    North = north;
                    Up = (int)Math.Round(mean / Meter) - Flat;
                }
            return water;
        }

        /// <summary>
        /// Gives the land under the objects the form it had. Beside them it rises or falls to the land that was there before.
        /// </summary>
        public void Shape(ushort[] land)
        {
            int left = _minX - Around, low = _minZ - Around, wide = _maxX - _minX + 1 + 2 * Around, high = _maxZ - _minZ + 1 + 2 * Around;
            int[] least = new int[wide * high], most = new int[wide * high];
            for (int i = 0; i < least.Length; i++)
            {
                int old = (low + i / wide) * Side + left + i % wide;
                least[i] = _mine[old] ? _land[old] + Up * Meter : -1000000;
                most[i] = _mine[old] ? least[i] : 1000000;
            }
            // What the land may be follows from the heights beside it: once from the south west, and once back.
            for (int i = 0; i < least.Length; i++)
            {
                if (i % wide > 0) Follow(least, most, i, i - 1);
                if (i >= wide) Follow(least, most, i, i - wide);
            }
            for (int i = least.Length - 1; i >= 0; i--)
            {
                if (i % wide < wide - 1) Follow(least, most, i, i + 1);
                if (i + wide < least.Length) Follow(least, most, i, i + wide);
            }
            for (int i = 0; i < least.Length; i++)
            {
                int old = (low + i / wide) * Side + left + i % wide, now = old + North * Side + East;
                int height = _mine[old] ? _land[old] + Up * Meter : least[i] > most[i] ? (least[i] + most[i]) / 2 : Mathf.Clamp(land[now], least[i], most[i]);
                land[now] = (ushort)Mathf.Clamp(height, 0, ushort.MaxValue);
            }
        }

        private static void Follow(int[] least, int[] most, int i, int from)
        {
            least[i] = Math.Max(least[i], least[from] - Steep);
            most[i] = Math.Min(most[i], most[from] + Steep);
        }

        /// <summary>Whether something in the new city stands where the objects come.</summary>
        private bool Holds(Vector3 at)
        {
            int x = Near(at.x) - East, z = Near(at.z) - North;
            return x >= _minX && x <= _maxX && z >= _minZ && z <= _maxZ && _mine[z * Side + x];
        }

        /// <summary>Makes the new city ready for the objects. Only on the thread of the simulation, where the game changes its cities.</summary>
        public void MakeRoom()
        {
            foreach (Action step in new Action[] { ClearTrees, ClearRoads, ShapeLand })
                try { step(); }
                catch (Exception e) { Problems.Add(e.ToString()); }
        }

        private void ClearTrees()
        {
            TreeManager trees = Singleton<TreeManager>.instance;
            TreeInstance[] tree = trees.m_trees.m_buffer;
            for (uint i = 1; i < tree.Length; i++)
            {
                if (((TreeInstance.Flags)tree[i].m_flags & (TreeInstance.Flags.Created | TreeInstance.Flags.Deleted)) != TreeInstance.Flags.Created || !Holds(tree[i].Position)) continue;
                trees.ReleaseTree(i);
                Trees++;
            }
        }

        /// <summary>The ways of ships and planes cannot be seen, and the city may need them.</summary>
        private void ClearRoads()
        {
            NetManager nets = Singleton<NetManager>.instance;
            NetSegment[] road = nets.m_segments.m_buffer;
            NetNode[] end = nets.m_nodes.m_buffer;
            for (int i = 1; i < road.Length; i++)
            {
                if ((road[i].m_flags & (NetSegment.Flags.Created | NetSegment.Flags.Deleted)) != NetSegment.Flags.Created) continue;
                NetInfo info = road[i].Info;
                NetAI kind = ReferenceEquals(info, null) ? null : info.m_netAI;
                if (!(kind is RoadBaseAI || kind is TrainTrackBaseAI || kind is PowerLineAI)) continue;
                if (!Holds(road[i].m_middlePosition) && !Holds(end[road[i].m_startNode].m_position) && !Holds(end[road[i].m_endNode].m_position)) continue;
                nets.ReleaseSegment((ushort)i, false);
                Roads++;
            }
        }

        private void ShapeLand()
        {
            Shape(Singleton<TerrainManager>.instance.RawHeights);
            // The game cuts off everything above 128 heights, so it gets the land in parts.
            const int step = 119;
            int maxX = _maxX + East + Around + 2, maxZ = _maxZ + North + Around + 2;
            for (int z = _minZ + North - Around - 2; z <= maxZ; z += step)
                for (int x = _minX + East - Around - 2; x <= maxX; x += step)
                    TerrainModify.UpdateArea(x, z, Math.Min(x + step, maxX), Math.Min(z + step, maxZ), true, false, false);
        }

        /// <summary>A place on the flat land that is as near to the middle as can be, with nothing on it for 48 m around.</summary>
        public Vector3 FreePlace()
        {
            const int far = 3;
            bool[] full = new bool[Side * Side];
            foreach (StoredObject o in Objects)
            {
                if (o.Position == null) continue;
                int x = Near(o.Position[0]), z = Near(o.Position[2]);
                for (int i = Math.Max(0, z - far); i <= Math.Min(Side - 1, z + far); i++)
                    for (int j = Math.Max(0, x - far); j <= Math.Min(Side - 1, x + far); j++) full[i * Side + j] = true;
            }
            int best = -1;
            long least = long.MaxValue;
            for (int z = _minZ; z <= _maxZ; z++)
                for (int x = _minX; x <= _maxX; x++)
                {
                    long dx = 2 * x - _minX - _maxX, dz = 2 * z - _minZ - _maxZ;
                    if (full[z * Side + x] || !_mine[z * Side + x] || _land[z * Side + x] != Flat * Meter || dx * dx + dz * dz >= least) continue;
                    least = dx * dx + dz * dz;
                    best = z * Side + x;
                }
            if (best < 0) throw new InvalidOperationException("There is no free place on the land of " + Name + ".");
            return new Vector3((best % Side - Middle) * Wide, Flat, (best / Side - Middle) * Wide) + Move;
        }

        /// <summary>The middle of all objects in the new city, on the ground.</summary>
        public Vector3 Heart { get { return new Vector3(((_minX + _maxX) / 2f - Middle) * Wide, Flat, ((_minZ + _maxZ) / 2f - Middle) * Wide) + Move; } }

        /// <summary>Puts the objects in the open city, as if they had always been there. Nothing is in its file before it is saved.</summary>
        public void BringIn()
        {
            Vector3 move = Move;
            CityRecord record = new CityRecord();
            foreach (StoredObject o in Objects)
            {
                StoredObject here = o.Copy();
                if (o.Position != null) here.Position = new float[] { o.Position[0] + move.x, o.Position[1] + move.y, o.Position[2] + move.z };
                record.Objects.Add(here);
            }
            record.Layers.AddRange(Layers);
            record.Touch();
            Pocket pocket = new Pocket();
            record.Save(pocket, null);
            City.Read(pocket);
            if (City.Record == null || City.Record.Problem != null) throw new InvalidOperationException("The city does not take the objects. " + City.Reason);
            lock (City.Record) City.Record.Touch();
            Controller.Begin();
        }

        /// <summary>Holds the objects on their way into the city.</summary>
        private sealed class Pocket : IStorage
        {
            private readonly Dictionary<string, byte[]> _all = new Dictionary<string, byte[]>();

            public string[] Names() { return new List<string>(_all.Keys).ToArray(); }

            public byte[] Load(string name)
            {
                byte[] data;
                return _all.TryGetValue(name, out data) ? data : null;
            }

            public void Save(string name, byte[] data) { _all[name] = data; }
            public void Erase(string name) { _all.Remove(name); }
        }
    }
}
