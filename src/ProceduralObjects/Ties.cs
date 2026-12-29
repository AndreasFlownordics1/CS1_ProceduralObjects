using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Only Unity's numbers

    /// <summary>
    /// Which corners of an asset move together when somebody pulls one of them. The maker of the asset decides it. It stands in the name of the
    /// asset's material, where the old mod put it, so both mods can read it.
    /// </summary>
    public sealed class Ties
    {
        private const string Mark = "[ProceduralObj]dependencyGroups", Group = "group";
        private const int MostSteps = 200;

        /// <summary>The corners of the asset, each by itself.</summary>
        public readonly Solid Solid;
        /// <summary>Goes up each time some of them are pulled in another way than before.</summary>
        public int Version { get; private set; }
        /// <summary>The corners that lead others.</summary>
        public int[] Leads { get; private set; }

        /// <summary>For each corner the one that leads it. One that is alone leads itself. The array is replaced, and never changed.</summary>
        private int[] _lead;
        private int[] _groupOf;
        /// <summary>The points that each corner is known by in the name.</summary>
        private readonly List<int>[] _numbers;
        private readonly string _plain;
        private readonly List<int[]> _before = new List<int[]>(), _after = new List<int[]>();

        /// <param name="name">What the material of the asset is called now.</param>
        /// <param name="plain">What to call it when no corners belong together, and its name does not say what it was called before.</param>
        public Ties(Vector3[] points, int[] triangles, string name, string plain)
        {
            Solid = new Solid(null, points, triangles, null, null, null);
            _plain = name.IndexOf(Mark, StringComparison.Ordinal) < 0 ? name : plain;
            int n = Solid.Corners.Length;
            Dictionary<Shaping.Place, int> at = new Dictionary<Shaping.Place, int>(n);
            _numbers = new List<int>[n];
            int[] lead = new int[n], of = new int[points.Length];
            for (int i = 0; i < n; i++)
            {
                at[new Shaping.Place(Solid.Corners[i])] = lead[i] = i;
                _numbers[i] = new List<int>();
            }
            // To the old mod, points are one corner when they are in exactly the same place, and it knows the corner by the first of them.
            HashSet<Vector3> had = new HashSet<Vector3>();
            for (int i = 0; i < of.Length; i++)
            {
                int corner;
                of[i] = at.TryGetValue(new Shaping.Place(points[i]), out corner) ? corner : Solid.None;
                if (of[i] != Solid.None && had.Add(points[i])) _numbers[corner].Add(i);
            }
            foreach (int[] group in Read(name))
            {
                if (group[0] < 0 || group[0] >= of.Length || of[group[0]] == Solid.None) continue;
                int first = lead[of[group[0]]];
                foreach (int p in group) if (p >= 0 && p < of.Length && of[p] != Solid.None) Follow(lead, lead[of[p]], first);
            }
            Use(lead);
        }

        // What there is

        /// <summary>The corner that leads another one. One that is alone leads itself.</summary>
        public int LeadOf(int corner) { return _lead[corner]; }

        /// <summary>The number of its group among <see cref="Leads"/>, or <see cref="Solid.None"/> when the corner is alone.</summary>
        public int GroupOf(int corner) { return _groupOf[corner]; }

        /// <summary>All that are pulled as one with a corner, the leading one first.</summary>
        public List<int> With(int corner)
        {
            List<int> all = new List<int> { _lead[corner] };
            if (_groupOf[corner] != Solid.None) for (int i = 0; i < _lead.Length; i++) if (_lead[i] == all[0] && i != all[0]) all.Add(i);
            return all;
        }

        /// <summary>What the material has to be called.</summary>
        public string Name
        {
            get
            {
                if (Leads.Length == 0) return _plain;
                StringBuilder s = new StringBuilder(Mark).Append(' ');
                foreach (int lead in Leads)
                {
                    s.Append(Group).Append(' ');
                    foreach (int corner in With(lead)) foreach (int p in _numbers[corner]) s.Append(p).Append(' ');
                }
                return s.ToString();
            }
        }

        /// <summary>The points that belong together in an asset. The first one of each group leads the others.</summary>
        /// <param name="name">What its material is called, such as "[ProceduralObj]dependencyGroups group 4 7 9 group 12 13".</param>
        public static List<int[]> Read(string name)
        {
            List<int[]> all = new List<int[]>();
            int at = name.IndexOf(Mark, StringComparison.Ordinal);
            if (at < 0) return all;
            foreach (string group in name.Substring(at + Mark.Length).Split(new string[] { Group }, StringSplitOptions.RemoveEmptyEntries))
            {
                List<int> points = new List<int>();
                foreach (string word in group.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int n;
                    // Unity can have put something behind the name.
                    if (int.TryParse(word, out n)) points.Add(n);
                }
                if (points.Count > 1) all.Add(points.ToArray());
            }
            return all;
        }

        // What can be done. Each returns false when everything is as it was.

        /// <summary>Lets these corners be pulled as one, and no others with them. The one that has led the first of them leads them all.</summary>
        public bool Tie(IList<int> corners)
        {
            if (corners.Count == 0) return false;
            int[] now = Without(corners);
            int first = corners.IndexOf(_lead[corners[0]]) >= 0 ? _lead[corners[0]] : corners[0];
            foreach (int c in corners) now[c] = first;
            return Take(now);
        }

        /// <summary>Lets each of these corners be pulled by itself.</summary>
        public bool Part(IList<int> corners) { return Take(Without(corners)); }

        /// <summary>The same without these corners in any group. When one of them led others, the first of those that stay leads them.</summary>
        private int[] Without(IList<int> corners)
        {
            int[] now = (int[])_lead.Clone(), next = new int[now.Length];
            for (int i = 0; i < next.Length; i++) next[i] = i;
            foreach (int c in corners) next[c] = Solid.None;
            // Of a corner that stays it is the one that leads it, and of one that goes it is the first that followed it and stays.
            for (int i = 0; i < now.Length; i++)
            {
                int lead = _lead[i];
                if (next[i] != i) { now[i] = i; continue; }
                if (next[lead] == Solid.None) next[lead] = i;
                now[i] = next[lead];
            }
            return now;
        }

        /// <summary>Lets a corner lead those that it is pulled together with. The player sees their dot there.</summary>
        public bool LetLead(int corner)
        {
            int[] now = (int[])_lead.Clone();
            Follow(now, now[corner], corner);
            return Take(now);
        }

        public bool CanUndo { get { return _before.Count > 0; } }
        public bool CanRedo { get { return _after.Count > 0; } }
        public bool Undo() { return Back(_before, _after); }
        public bool Redo() { return Back(_after, _before); }

        private bool Back(List<int[]> from, List<int[]> to)
        {
            if (from.Count == 0) return false;
            to.Add(_lead);
            Use(from[from.Count - 1]);
            from.RemoveAt(from.Count - 1);
            return true;
        }

        private bool Take(int[] lead)
        {
            bool same = true;
            for (int i = 0; same && i < lead.Length; i++) same = lead[i] == _lead[i];
            if (same) return false;
            _before.Add(_lead);
            if (_before.Count > MostSteps) _before.RemoveAt(0);
            _after.Clear();
            Use(lead);
            return true;
        }

        private void Use(int[] lead)
        {
            _lead = lead;
            _groupOf = new int[lead.Length];
            bool[] leads = new bool[lead.Length];
            for (int i = 0; i < lead.Length; i++) if (lead[i] != i) leads[lead[i]] = true;
            List<int> all = new List<int>();
            for (int i = 0; i < lead.Length; i++)
            {
                _groupOf[i] = Solid.None;
                if (!leads[i]) continue;
                _groupOf[i] = all.Count;
                all.Add(i);
            }
            for (int i = 0; i < lead.Length; i++) _groupOf[i] = _groupOf[lead[i]];
            Leads = all.ToArray();
            Version++;
        }

        /// <summary>Lets all that followed one corner follow another one.</summary>
        private static void Follow(int[] lead, int from, int to) { for (int i = 0; from != to && i < lead.Length; i++) if (lead[i] == from) lead[i] = to; }
    }
}
