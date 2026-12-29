using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What an object is made from, in the order of the words the player sees.</summary>
    public enum Sort { Prop, Building, Decal, Surface, Shape }

    /// <summary>What objects have in common with others in the city.</summary>
    public enum Same { Thing, Picture, Color, Layer }

    /// <summary>Which kinds of things are chosen, how to choose others like them, and what the mouse can choose at all. The layers belong here too.</summary>
    public sealed partial class Studio
    {
        /// <summary>Things with the same name among those that are chosen.</summary>
        public sealed class Bunch
        {
            public string Name;
            public readonly List<StoredObject> Objects = new List<StoredObject>();
        }

        private readonly List<Bunch> _bunches = new List<Bunch>();
        private int _bunchesOf = -1, _bunchesIn = -1;

        /// <summary>What is chosen, by name. The one with the most comes first.</summary>
        public List<Bunch> Bunches
        {
            get
            {
                // A box can become a wall, but not while it is still being pulled.
                if (_bunchesOf == Editor.Choice && (_bunchesIn == Editor.Version || Editor.IsBusy)) return _bunches;
                _bunchesOf = Editor.Choice;
                _bunchesIn = Editor.Version;
                _bunches.Clear();
                Dictionary<string, Bunch> named = new Dictionary<string, Bunch>();
                foreach (StoredObject o in Editor.Chosen)
                {
                    string name = NameOf(o);
                    Bunch b;
                    if (!named.TryGetValue(name, out b)) { named[name] = b = new Bunch { Name = name }; _bunches.Add(b); }
                    b.Objects.Add(o);
                }
                _bunches.Sort(delegate(Bunch a, Bunch b) { return a.Objects.Count != b.Objects.Count ? b.Objects.Count.CompareTo(a.Objects.Count) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
                return _bunches;
            }
        }

        /// <summary>Lets go of everything else.</summary>
        public void Keep(Bunch b) { Editor.Choose(b.Objects); }

        public void LetGo(Bunch b)
        {
            Dictionary<StoredObject, bool> of = new Dictionary<StoredObject, bool>();
            foreach (StoredObject o in b.Objects) of[o] = true;
            Editor.Choose(new List<StoredObject>(Editor.Chosen).FindAll(delegate(StoredObject o) { return !of.ContainsKey(o); }));
        }

        // Others like it

        /// <summary>Everything in the city that can be seen and has this in common with something that is chosen.</summary>
        public List<StoredObject> Like(Same what)
        {
            Dictionary<string, bool> marks = new Dictionary<string, bool>();
            foreach (StoredObject o in Editor.Chosen) marks[Mark(o, what)] = true;
            List<StoredObject> all = _record.Objects.FindAll(delegate(StoredObject o) { return !Editor.IsChosen(o) && Drawing.AssetOf(o) != null && !IsHidden(o.Layer) && marks.ContainsKey(Mark(o, what)); });
            // What was chosen last stays the one that is shown.
            all.AddRange(Editor.Chosen);
            return all;
        }

        /// <summary>The same words for all that have this in common.</summary>
        private string Mark(StoredObject o, Same what)
        {
            switch (what)
            {
                case Same.Picture: return o.HasPicture ? "\n" + o.Picture : o.Kind + o.Asset;
                case Same.Color: return Shade.Write(Shade.Of(o.Color));
                case Same.Layer: return o.Layer.ToString();
                // All walls and boxes are made from the same cube.
                default: return Shapes.Known(o.Asset) == null ? o.Kind + o.Asset : NameOf(o);
            }
        }

        public void ChooseLike(Same what) { Editor.Choose(Like(what)); }

        // What the mouse can choose

        public Sort SortOf(StoredObject o)
        {
            if (Shapes.Known(o.Asset) != null) return Sort.Shape;
            Asset asset = Drawing.Find(o);
            if (asset != null && asset.Bent) return Sort.Surface;
            if (asset != null && asset.Decal) return Sort.Decal;
            return o.Kind == StoredObject.Building ? Sort.Building : Sort.Prop;
        }

        public bool Takes(Sort sort) { return (Settings.Skip & 1 << (int)sort) == 0; }

        public void Take(Sort sort, bool take)
        {
            if (take) Settings.Skip &= ~(1 << (int)sort); else Settings.Skip |= 1 << (int)sort;
            SaveSoon();
        }

        /// <summary>Which objects the mouse can choose. Null when it can choose all of them.</summary>
        public Predicate<StoredObject> Wanted
        {
            get
            {
                if (Settings.Skip == 0) return null;
                // What is chosen can always be dragged.
                return delegate(StoredObject o) { return Takes(SortOf(o)) || Editor.IsChosen(o); };
            }
        }

        /// <summary>What one click chooses: the things themselves, or everything they are in a group with.</summary>
        public List<StoredObject> Whole(IList<StoredObject> objects) { return TakesGroups ? WithGroups(objects) : new List<StoredObject>(objects); }

        /// <summary>Whether a click chooses everything in a group.</summary>
        public bool TakesGroups { get { return !Settings.OneByOne && Settings.Has(Function.Groups); } }

        // Layers

        private StoredLayer Find(uint layer) { return _record.Layers.Find(delegate(StoredLayer l) { return l.Id == layer; }); }

        private bool IsHidden(uint layer)
        {
            StoredLayer l = layer == 0 ? null : Find(layer);
            return l != null && l.Hidden;
        }

        public string LayerNow
        {
            get
            {
                if (!IsInLayer(Editor.Main.Layer)) return Text.Mixed;
                StoredLayer l = Find(Editor.Main.Layer);
                return l == null ? Text.NoLayer : l.Name;
            }
        }

        /// <summary>Whether everything that is chosen is in this layer.</summary>
        public bool IsInLayer(uint layer)
        {
            foreach (StoredObject o in Editor.Chosen) if (o.Layer != layer) return false;
            return true;
        }

        public void PutInLayer(uint layer)
        {
            Editor.Do(Text.StepLayer, delegate(StoredObject o) { o.Layer = layer; });
            Editor.End();
        }

        /// <summary>Makes a layer and puts everything that is chosen in it.</summary>
        /// <returns>Its place in the list.</returns>
        public int NewLayer()
        {
            uint id = 1;
            foreach (StoredLayer l in _record.Layers) id = Math.Max(id, l.Id + 1);
            Editor.Relayer(Text.StepLayer, delegate(List<StoredLayer> all) { all.Add(new StoredLayer { Id = id, Name = string.Format(Text.LayerName, id) }); }, new List<StoredObject>(Editor.Chosen), delegate(StoredObject o) { o.Layer = id; });
            return _record.Layers.Count - 1;
        }

        public void HideLayer(StoredLayer layer)
        {
            lock (_record)
            {
                _record.Touch();
                layer.Hidden = !layer.Hidden;
            }
            Drawing.Hide(layer.Id, layer.Hidden);
            _panel.Refresh();
        }

        /// <summary>How many objects are in each layer.</summary>
        public Dictionary<uint, int> InLayers()
        {
            Dictionary<uint, int> all = new Dictionary<uint, int>();
            foreach (StoredObject o in _record.Objects)
            {
                int n;
                all.TryGetValue(o.Layer, out n);
                all[o.Layer] = n + 1;
            }
            return all;
        }

        /// <summary>Chooses everything in a layer that can be shown. A layer that is hidden is shown first.</summary>
        public void ChooseLayer(StoredLayer layer)
        {
            List<StoredObject> all = _record.Objects.FindAll(delegate(StoredObject o) { return o.Layer == layer.Id && Drawing.AssetOf(o) != null; });
            if (all.Count == 0) { Say(Text.LayerIsEmpty); return; }
            if (layer.Hidden) HideLayer(layer);
            Editor.Choose(all);
        }

        private static readonly StoredObject[] Nobody = new StoredObject[0];

        public void NameLayer(uint layer, string name)
        {
            name = name.Trim();
            StoredLayer l = Find(layer);
            if (l == null || name.Length == 0 || l.Name == name) return;
            Editor.Relayer(Text.StepLayer, delegate(List<StoredLayer> all) { Find(layer).Name = name; }, Nobody, null);
        }

        /// <summary>Takes a layer away. What was in it stays in the city.</summary>
        public void RemoveLayer(uint layer)
        {
            Editor.Relayer(Text.StepLayer, delegate(List<StoredLayer> all) { all.RemoveAll(delegate(StoredLayer l) { return l.Id == layer; }); },
                _record.Objects.FindAll(delegate(StoredObject o) { return o.Layer == layer; }), delegate(StoredObject o) { o.Layer = 0; });
        }

        /// <param name="by">-1 moves it up in the list, and 1 moves it down.</param>
        public void MoveLayer(uint layer, int by)
        {
            int at = _record.Layers.FindIndex(delegate(StoredLayer l) { return l.Id == layer; });
            if (at < 0 || at + by < 0 || at + by >= _record.Layers.Count) return;
            Editor.Relayer(Text.StepLayer, delegate(List<StoredLayer> all) { StoredLayer l = all[at]; all.RemoveAt(at); all.Insert(at + by, l); }, Nobody, null);
        }
    }
}
