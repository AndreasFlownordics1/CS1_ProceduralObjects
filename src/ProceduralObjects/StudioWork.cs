using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>What the buttons of the panel do with the things that are chosen.</summary>
    public sealed partial class Studio
    {
        private Asset AssetOf(StoredObject o) { return Drawing.AssetOf(o); }

        /// <summary>Thinner than this part of its other sides, and a box looks like a wall or a floor.</summary>
        private const float ThinPart = 0.2f;

        /// <summary>What an object is called. The cube and the square are called what they look like now.</summary>
        public string NameOf(StoredObject o)
        {
            if (Shapes.Known(o.Asset) == null) return Missing.Tidy(o.Asset);
            Vector3 size = Drawing.BoxOf(o).size;
            int thin = size.x < size.y ? size.x < size.z ? 0 : 2 : size.y < size.z ? 1 : 2;
            Kind kind = o.FixedPicture ? Kind.Sign : Kind.Wall;
            if (size[thin] > ThinPart * Mathf.Min(size[(thin + 1) % 3], size[(thin + 2) % 3])) kind = Kind.Box;
            else if (Mathf.Abs((Editor.Facing(o) * Handles.Way(thin)).y) > 0.7f) kind = Kind.Floor;
            return Text.Kinds[(int)kind];
        }

        // Making and copying

        /// <summary>Something new is put where the player looks, unless that is so far away that it could not be seen.</summary>
        private const float FarthestNew = 400f, NearNew = 40f;

        /// <summary>Makes something from the cube or the square, where the player looks.</summary>
        public void Make(Kind kind)
        {
            if (kind == Kind.Sign) { MakeSign(); return; }
            Transform eye = Camera.main.transform;
            Vector3 at = PlaceOn(new Ray(eye.position, eye.forward), false);
            Vector3 size = kind == Kind.Wall ? new Vector3(6f, 3f, 0.2f) : kind == Kind.Floor ? new Vector3(8f, 0.1f, 8f) : new Vector3(4f, 4f, 4f);
            Quaternion turn = Quaternion.Euler(0f, eye.eulerAngles.y + 180f, 0f);
            StoredObject o = new StoredObject
            {
                Asset = Shapes.Cube, Kind = StoredObject.Prop, Picture = "", Form = StoredObject.AssetForm, Scale = 1f, Tiling = 4,
                Position = new float[] { at.x, at.y, at.z }, Rotation = new float[] { turn.x, turn.y, turn.z, turn.w }, Color = new float[] { 1f, 1f, 1f, 1f }, Smoothing = Shaping.Usual, Group = 0, Modules = new List<StoredModule>()
            };
            Asset cube = Drawing.Find(o);
            Vector3 was = Sizing.Own(cube).size;
            Sizing.Stretch(o, cube, new Vector3(size.x / was.x, size.y / was.y, size.z / was.z), Vector3.zero);
            // The sides are flat, so their light is worked out from their points.
            o.Smoothing = Shaping.Usual;
            Sizing.Begin(o, Settings);
            Editor.Put(Text.StepMake, new StoredObject[] { o }, null);
            _panel.Show(Page.Size);
        }

        /// <summary>In meters. The lower edge of a new sign is above the heads of people.</summary>
        private const float SignWide = 3f, SignHigh = 1.5f, SignThick = 0.03f, SignAbove = 1.5f;

        /// <summary>Makes a white sign with a text on it, and lets the player write. It is a plate with a front and a back that both show all of the picture.</summary>
        private void MakeSign()
        {
            Transform eye = Camera.main.transform;
            Vector3 at = PlaceOn(new Ray(eye.position, eye.forward), false);
            Quaternion turn = Quaternion.Euler(0f, eye.eulerAngles.y + 180f, 0f);
            Vector3[] plate = Shapes.Plate(SignWide, SignHigh, SignThick);
            float[] points = new float[plate.Length * 3];
            for (int i = 0; i < points.Length; i++) points[i] = plate[i / 3][i % 3];
            StoredObject o = new StoredObject
            {
                Asset = Shapes.Square, Kind = StoredObject.Prop, Picture = "", Form = StoredObject.OwnForm, Points = points, Scale = 1f, Tiling = 4, FixedPicture = true,
                Position = new float[] { at.x, at.y + SignAbove, at.z }, Rotation = new float[] { turn.x, turn.y, turn.z, turn.w }, Color = new float[] { 1f, 1f, 1f, 1f }, Smoothing = Shaping.Usual, Group = 0, Modules = new List<StoredModule>()
            };
            Asset square = Drawing.Find(o);
            Sizing.Begin(o, Settings);
            Sizing.Reach(o, square);
            bool writes = Settings.Has(Function.Text);
            if (writes) o.Fields = Pen.OnSign(square, new Vector2(SignWide, SignHigh));
            Editor.Put(Text.StepMake, new StoredObject[] { o }, null);
            _panel.Show(writes ? Page.Text : Page.Picture);
            if (!writes) return;
            Pen.Choose(o.Fields.Count - 1);
            _panel.Write(-1);
        }

        /// <summary>A second one of everything that is chosen, beside it.</summary>
        public void Copy()
        {
            if (Editor.IsFixed) return;
            Vector3 way = Axes * Vector3.right;
            Editor.Put(Text.StepCopy, Copies(Editor.Chosen, OnGround(FootingOf(Editor.Chosen), Foot, way * Across(_handles.Boxes, way))), null);
        }

        /// <summary>The same objects in another place. They have to be put in the city at once, because groups are known by numbers.</summary>
        internal List<StoredObject> Copies(IList<StoredObject> objects, Vector3 move)
        {
            int id = _record.NewId();
            List<StoredObject> copies = Copies(objects, ref id);
            Shift(copies, move);
            return copies;
        }

        /// <param name="id">The number the first one gets. Afterwards it is the one for whatever comes next.</param>
        private static List<StoredObject> Copies(IList<StoredObject> objects, ref int id)
        {
            List<StoredObject> copies = new List<StoredObject>();
            Dictionary<int, int> numbers = new Dictionary<int, int>();
            foreach (StoredObject o in objects)
            {
                if (o.InGroup) numbers[o.Id] = id;
                id++;
                copies.Add(o.Copy());
            }
            foreach (StoredObject c in copies)
            {
                if (!c.InGroup || c.Group == StoredObject.Root) continue;
                int root;
                // The one the group followed may not be among them.
                if (numbers.TryGetValue(c.Group, out root)) c.Group = root; else { c.InGroup = false; c.Group = 0; }
            }
            return copies;
        }

        /// <summary>Moves objects that are not in the city yet.</summary>
        private static void Shift(List<StoredObject> objects, Vector3 move)
        {
            foreach (StoredObject o in objects)
            {
                Vector3 p = Editor.At(o) + move;
                o.Position = new float[] { p.x, p.y, p.z };
            }
        }

        /// <summary>How far all of these boxes reach in one direction, from side to side.</summary>
        private static float Across(List<Handles.Box> boxes, Vector3 way)
        {
            float low, high;
            Extent(boxes, way, out low, out high);
            return boxes.Count == 0 ? 0f : high - low;
        }

        /// <summary>Where they begin and end in one direction.</summary>
        private static void Extent(List<Handles.Box> boxes, Vector3 way, out float low, out float high)
        {
            low = float.MaxValue;
            high = -float.MaxValue;
            foreach (Handles.Box b in boxes)
                for (int i = 0; i < 8; i++)
                {
                    float at = Vector3.Dot(b.Corner(i), way);
                    low = Math.Min(low, at);
                    high = Math.Max(high, at);
                }
        }

        // Size and shape

        /// <summary>The place that stays where it is while everything grows.</summary>
        private Vector3 _around;

        /// <summary>How many times as large everything is as when it was chosen.</summary>
        public float Grown { get { return GrownTo(Growing); } }

        /// <summary>One that shows how large all of them are. The game keeps the shape of some assets to itself, and those cannot grow.</summary>
        private StoredObject Growing
        {
            get
            {
                foreach (StoredObject o in Editor.Chosen) { Asset asset = AssetOf(o); if (asset != null && Sizing.Can(o, asset)) return o; }
                return null;
            }
        }

        private float GrownTo(StoredObject o)
        {
            if (o == null) return 1f;
            Asset asset = Drawing.Find(o);
            float first = Sizing.Box(Editor.AtFirst(Growing), asset).size.magnitude;
            return first < Sizing.Thinnest ? 1f : Sizing.Box(o, asset).size.magnitude / first;
        }

        /// <summary>Makes everything larger or smaller together, around the place where it stands.</summary>
        public void Grow(float to)
        {
            StoredObject one = Growing;
            if (one == null) return;
            if (!Editor.IsDoing(Text.StepSize)) _around = Foot;
            float by = to / GrownTo(Editor.Before(one));
            Editor.Do(Text.StepSize, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !Sizing.Can(o, asset)) return;
                Vector3 p = _around + (Editor.At(o) - _around) * by, factor = new Vector3(by, by, by);
                Sizing.Stretch(o, asset, factor, Vector3.zero);
                // A whole mill goes on turning in its place. A larger elevator still stops at the same floors.
                Movement.Each(o, delegate(Movement m) { return Editor.Chosen.Count > 1 ? m.Grown(by) : m.Stretched(factor, Vector3.zero); });
                o.Position = new float[] { p.x, p.y, p.z };
            });
        }

        /// <summary>Gives the one that is chosen a size in meters in one of its directions.</summary>
        /// <param name="still">The place on it that stays where it is. Null for the place it stands with.</param>
        public void Stretch(int axis, float size, Vector3? still)
        {
            Editor.Do(Text.StepSize, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !Sizing.Can(o, asset)) return;
                Bounds b = Sizing.Box(o, asset);
                // The top of a flat decal stays where it is.
                float top = axis == 1 && asset.Decal && Sizing.IsFlat(o, asset) ? Sizing.FlatTop : 0f, by = Math.Max(Sizing.Thinnest, size - top) / Math.Max(Sizing.Thinnest, b.size[axis] - top);
                Vector3 factor = Vector3.one;
                if (Settings.KeepShape) factor *= by; else factor[axis] = by;
                Vector3 stays = still ?? Sizing.Stem(o, asset);
                if (asset.Decal && Settings.CutDecals && axis != 1) Sizing.Cut(o, asset, factor, stays);
                else Sizing.Stretch(o, asset, factor, stays);
                // The hinge of a gate stays at the edge of it.
                Movement.Each(o, delegate(Movement m) { return m.Stretched(factor, asset.Decal ? Vector3.zero : stays); });
            });
        }

        /// <summary>Swaps left and right of everything together.</summary>
        public void Mirror()
        {
            Vector3 across = Editor.Facing(Editor.Main) * Vector3.right, middle = Middle;
            int locked = 0;
            Editor.Do(Text.StepShape, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !Sizing.Can(o, asset)) { locked++; return; }
                Quaternion q = Editor.Facing(o);
                Vector3 up = Vector3.Reflect(q * Vector3.up, across), ahead = Vector3.Reflect(q * Vector3.forward, across), p = middle + Vector3.Reflect(Editor.At(o) - middle, across);
                Sizing.Stretch(o, asset, new Vector3(-1f, 1f, 1f), Vector3.zero);
                q = Quaternion.LookRotation(ahead, up);
                o.Position = new float[] { p.x, p.y, p.z };
                o.Rotation = new float[] { q.x, q.y, q.z, q.w };
                // The triangles would show their backs, and the light of the asset does not fit any more.
                o.Flipped = !o.Flipped;
                if (!asset.Bent) o.Smoothing = Shaping.Usual;
                Movement.Each(o, delegate(Movement m) { return m.Mirrored(); });
            });
            Editor.End();
            if (locked > 0) Say(Text.ShapeIsLocked);
        }

        /// <summary>Lets the decals that are chosen paint the ground and nothing else, or everything that is inside their box.</summary>
        public void SetFlat(bool flat)
        {
            Editor.Do(Text.StepLook, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !asset.Decal || !Sizing.Can(o, asset)) return;
                if (flat) Sizing.Flatten(o, asset); else Sizing.Raise(o, asset);
            });
            Editor.End();
        }

        public void OwnShape()
        {
            Editor.Do(Text.StepShape, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || !Sizing.Can(o, asset)) return;
                Sizing.Reset(o, asset);
            });
            Editor.End();
        }

        // How it is seen

        /// <summary>Whether some of the thing that is chosen shines in the game.</summary>
        public bool CanGlow { get { Asset a = Editor.Main == null ? null : AssetOf(Editor.Main); return a != null && a.Glows; } }

        /// <summary>Turns the lights on or off in all that is chosen and has some.</summary>
        public void SetGlow(bool on)
        {
            Editor.Do(Text.StepLook, delegate(StoredObject o) { Asset a = AssetOf(o); if (a != null && a.Glows) o.Glow = on; });
            Editor.End();
        }

        /// <summary>Whether the ground shapes the thing that is chosen in the game: all of it, or only the foundation of a house.</summary>
        public bool CanFollow { get { Asset a = Editor.Main == null ? null : AssetOf(Editor.Main); return a != null && a.Follows; } }
        public bool HasFoundation { get { Asset a = Editor.Main == null ? null : AssetOf(Editor.Main); return a != null && a.Slopes && !a.Follows; } }

        public bool CanSail { get { return Floats(Editor.Main); } }

        /// <summary>Lets the ground or the waves have all that is chosen as in the game, or not at all.</summary>
        public void SetFollows(bool on)
        {
            Editor.Do(Text.StepLook, delegate(StoredObject o) { Asset a = AssetOf(o); if (a != null && (a.Slopes || a.Floats)) o.Follows = on; });
            Editor.End();
        }

        public void SeenBySize()
        {
            Editor.Do(Text.StepLook, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                o.FixedRenderDistance = false;
                if (asset != null) Sizing.Reach(o, asset);
            });
            Editor.End();
        }

        /// <summary>0 as made, 1 soft and 2 sharp, or -1 for something in between.</summary>
        public int EdgesNow
        {
            get
            {
                StoredObject o = Editor.Main;
                Asset asset = AssetOf(o);
                if (asset == null || Shaping.Points(o) == null || o.Smoothing == Sizing.Light(o, asset)) return 0;
                switch (o.Smoothing)
                {
                    case Shaping.AsAsset: case Shaping.Usual: return 0;
                    case Shaping.Smooth60: return 1;
                    case Shaping.Sharp: return 2;
                    default: return -1;
                }
            }
        }

        public void SetEdges(int edges)
        {
            Editor.Do(Text.StepShape, delegate(StoredObject o)
            {
                Asset asset = AssetOf(o);
                if (asset == null || asset.Bent || !Sizing.Can(o, asset)) return;
                // Without points of its own it has the light of its asset, whatever is stored.
                if (Shaping.Points(o) == null && edges != 0) Sizing.Stretch(o, asset, Vector3.one, Vector3.zero);
                o.Smoothing = edges == 1 ? Shaping.Smooth60 : edges == 2 ? Shaping.Sharp : Sizing.Light(o, asset);
            });
            Editor.End();
        }

        // Groups

        /// <summary>These objects and everything they are in a group with. The last one stays the last.</summary>
        public List<StoredObject> WithGroups(IList<StoredObject> objects)
        {
            Dictionary<int, bool> roots = new Dictionary<int, bool>();
            Dictionary<StoredObject, bool> had = new Dictionary<StoredObject, bool>();
            foreach (StoredObject o in objects) { had[o] = true; if (o.InGroup) roots[RootOf(o)] = true; }
            List<StoredObject> all = new List<StoredObject>();
            if (roots.Count > 0) foreach (StoredObject o in _record.Objects) if (o.InGroup && roots.ContainsKey(RootOf(o)) && !had.ContainsKey(o)) all.Add(o);
            all.AddRange(objects);
            return all;
        }

        private static int RootOf(StoredObject o) { return o.Group == StoredObject.Root ? o.Id : o.Group; }

        /// <summary>Whether everything that is chosen belongs to the same group.</summary>
        public bool IsOneGroup
        {
            get
            {
                StoredObject main = Editor.Main;
                foreach (StoredObject o in Editor.Chosen) if (!o.InGroup || RootOf(o) != RootOf(main)) return false;
                return true;
            }
        }

        public string GroupNow
        {
            get
            {
                if (!Editor.Main.InGroup) return Text.NoGroup;
                int root = RootOf(Editor.Main), n = 0;
                foreach (StoredObject o in _record.Objects) if (o.InGroup && RootOf(o) == root) n++;
                return MissingList.Objects(n);
            }
        }

        public void MakeGroup()
        {
            StoredObject main = Editor.Main;
            Leave(Text.StepGroup, delegate(StoredObject o)
            {
                o.InGroup = true;
                o.Group = o == main ? StoredObject.Root : main.Id;
            });
        }

        /// <summary>Whether all that are in a group with something that is chosen are chosen too.</summary>
        public bool IsWholeGroup { get { return WithGroups(Editor.Chosen).Count == Editor.Chosen.Count; } }

        /// <summary>Lets the others in its group follow the one that is chosen. The way that one faces is the way of the group.</summary>
        public void Lead()
        {
            StoredObject main = Editor.Main;
            int id = main.Id;
            Editor.Do(Text.StepGroup, WithGroups(new StoredObject[] { main }), delegate(StoredObject o) { o.Group = o == main ? StoredObject.Root : id; });
            Editor.End();
        }

        public void TakeApart()
        {
            Leave(Text.StepGroup, delegate(StoredObject o)
            {
                o.InGroup = false;
                o.Group = 0;
            });
        }

        /// <summary>
        /// Lets what is chosen leave its groups. The others in them may be left without the one they follow, and then they follow another one. One
        /// that is left alone is in no group any more.
        /// </summary>
        /// <param name="change">What happens to those that are chosen. Null when they go away altogether.</param>
        private void Leave(string name, Action<StoredObject> change)
        {
            Dictionary<int, int> left = new Dictionary<int, int>();
            foreach (StoredObject o in Editor.Chosen) if (o.InGroup) left[RootOf(o)] = 0;
            List<StoredObject> all = change == null ? new List<StoredObject>() : new List<StoredObject>(Editor.Chosen);
            Dictionary<int, StoredObject> next = new Dictionary<int, StoredObject>();
            foreach (StoredObject o in _record.Objects)
            {
                if (!o.InGroup || Editor.IsChosen(o) || !left.ContainsKey(RootOf(o))) continue;
                all.Add(o);
                left[RootOf(o)]++;
                if (!next.ContainsKey(RootOf(o)) || o.Group == StoredObject.Root) next[RootOf(o)] = o;
            }
            // One of those that leave may be the one that moved the others.
            Dictionary<int, StoredObject> drivers = new Dictionary<int, StoredObject>();
            foreach (StoredObject o in Editor.Chosen) { Movement m = o.InGroup ? Movement.Of(o) : null; if (m != null && m.Group) drivers[RootOf(o)] = o.Copy(); }
            Editor.Do(name, all, delegate(StoredObject o)
            {
                if (Editor.IsChosen(o)) { change(o); return; }
                StoredObject first = next[RootOf(o)], driver;
                if (o == first && drivers.TryGetValue(RootOf(o), out driver)) TakeOver(o, driver);
                bool alone = left[RootOf(o)] == 1;
                o.InGroup = !alone;
                o.Group = alone ? 0 : o == first ? StoredObject.Root : first.Id;
            });
            Editor.End();
        }

        // Pictures

        public void OpenPictures()
        {
            MissingList.OpenFolder(Library.Textures);
        }

        /// <summary>Lets go of what is only needed while pictures and shapes are made.</summary>
        public void Rest() { _controller.Rest(); }
    }
}
