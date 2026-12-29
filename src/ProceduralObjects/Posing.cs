using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Objects that are not in the city: whether they could be shown there, and what they look like.</summary>
    public sealed partial class Drawing
    {
        /// <summary>Whether an object could be shown in this city, with what there is on this computer.</summary>
        public bool CanShow(StoredObject o)
        {
            Asset asset = Find(o);
            if (asset == null || !Sound(o.Position, 3) || !Sound(o.Rotation, 4)) return false;
            if (asset.Form == null) return o.Form == StoredObject.AssetForm && !o.Flipped;
            return o.Form == StoredObject.AssetForm || o.Points == null || Sound(o.Points, asset.Form.Points.Length * 3);
        }

        /// <summary>
        /// Gets objects ready for a small picture, a few in each frame. They do not have to be in the city. Of very many only the largest are taken,
        /// because nothing would be seen of the others.
        /// </summary>
        internal sealed class Posing
        {
            private const int MostFigures = 400, MostPoints = 150000, MostPictures = 40;

            private readonly Drawing _drawing;
            private readonly List<StoredObject> _objects;
            private readonly List<Shown> _all = new List<Shown>();
            /// <summary>What they look like is only given back at the end, because many of them often share a picture.</summary>
            private readonly List<Look> _used = new List<Look>();
            private readonly Dictionary<string, Pixels> _pictures = new Dictionary<string, Pixels>();
            private int _measured, _taken, _points;

            public readonly List<Figure> Figures = new List<Figure>();

            public Posing(Drawing drawing, List<StoredObject> objects)
            {
                _drawing = drawing;
                _objects = objects;
            }

            /// <param name="milliseconds">How long it may take. At least one of them is done each time.</param>
            /// <returns>True when all of them are ready.</returns>
            public bool Go(float milliseconds)
            {
                Stopwatch time = Stopwatch.StartNew();
                while (_measured < _objects.Count)
                {
                    Measure(_objects[_measured++]);
                    if (time.Elapsed.TotalMilliseconds >= milliseconds) return false;
                }
                if (_taken == 0) _all.Sort(delegate(Shown a, Shown b) { return Across(b).CompareTo(Across(a)); });
                while (_taken < _all.Count && Figures.Count < MostFigures && _points < MostPoints)
                {
                    Take(_all[_taken++]);
                    if (time.Elapsed.TotalMilliseconds >= milliseconds) return false;
                }
                return true;
            }

            private void Measure(StoredObject o)
            {
                if (!_drawing.CanShow(o)) return;
                Shown s = new Shown { Object = o, Asset = _drawing.Find(o), At = o.Position, Turned = o.Rotation };
                if (s.Asset.Form == null) return;
                try { s.Box = Sizing.Box(o, s.Asset); }
                catch (Exception e) { Tell(s, e); return; }
                s.Measured = true;
                _all.Add(s);
            }

            /// <summary>One strange object must not take the picture of the others with it.</summary>
            private static void Tell(Shown s, Exception e) { Log.Write("There is no small picture of " + s.Object.Asset + ". " + e.GetType().Name + ": " + e.Message); }

            private static float Across(Shown s)
            {
                Vector3 size = s.Box.size;
                // The box of a decal is many meters high, and nothing of that can be seen.
                if (s.Asset.Decal) size.y = 0f;
                return size.sqrMagnitude;
            }

            private void Take(Shown s)
            {
                try
                {
                    s.Look = _drawing._looks.Of(s.Object, s.Asset);
                    _drawing._looks.Use(s.Look);
                    _used.Add(s.Look);
                    if (_pictures.Count >= MostPictures && !_pictures.ContainsKey(s.Look.Key)) return;
                    Figure f = _drawing.FigureOf(s, _all.Count == 1, _pictures);
                    if (f == null) return;
                    _points += f.Form.Points.Length;
                    Figures.Add(f);
                }
                catch (Exception e) { Tell(s, e); }
            }

            /// <summary>Gives back what is not needed any more. The figures can still be used.</summary>
            public void Close()
            {
                foreach (Look look in _used) _drawing._looks.Leave(look);
                _used.Clear();
            }
        }
    }
}
