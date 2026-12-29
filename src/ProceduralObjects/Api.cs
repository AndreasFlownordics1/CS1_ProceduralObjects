using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// For other mods and for scripts. The names in here stay the same in later versions of the mod, and everything outside this class can change.
    /// Only types of C# and Unity are used, so another mod can also look the names up and does not need this file to be there.
    ///
    /// An object is known by its number, which it keeps as long as it is in the city. Everything has to be called from the main thread, while
    /// <see cref="IsReady"/>. The player can undo it in the panel. What is done without a pause of a second is one step, and it does not disturb
    /// what the player is doing.
    /// </summary>
    public static class Api
    {
        /// <summary>The number that no object has.</summary>
        public const int Nothing = -1;

        /// <summary>In seconds.</summary>
        private const float Pause = 1f, KeepShapes = 10f;
        /// <summary>Farther away nothing is found, in meters.</summary>
        private const float Farthest = 20000f;
        private static int _main;
        private static object _mark;
        private static float _until, _lookedAt;
        private static CityRecord _of;
        private static readonly Dictionary<int, StoredObject> _known = new Dictionary<int, StoredObject>();

        /// <summary>Called when a city opens.</summary>
        internal static void Begin()
        {
            _main = Thread.CurrentThread.ManagedThreadId;
            _of = null;
            _mark = null;
            _lookedAt = 0f;
            _known.Clear();
        }

        /// <summary>Has to be called each frame. When nobody has asked for a while what is on a line, the shapes that are needed for it are let go.</summary>
        internal static void Tick()
        {
            if (_lookedAt == 0f || Time.realtimeSinceStartup < _lookedAt + KeepShapes) return;
            _lookedAt = 0f;
            Studio s = Controller.Current.Studio;
            if (!s.IsOpen) s.Drawing.Rest();
        }

        // What there is

        /// <summary>Goes up when something is added here. Nothing is taken away.</summary>
        public static int Version { get { return 2; } }

        /// <summary>Whether a city is open and its objects can be seen and changed. The player can turn it off in the options of the mod.</summary>
        public static bool IsReady
        {
            get
            {
                Controller c = Controller.Current;
                return c != null && c.Studio != null && c.Settings.ForOthers;
            }
        }

        /// <summary>Another number than before when something has been changed or chosen since then, by anybody.</summary>
        public static int Changes { get { return Need().Editor.Version; } }

        /// <summary>The numbers of all objects in the city. One whose package is missing is left out, because it cannot be seen.</summary>
        public static int[] All
        {
            get
            {
                Studio s = Need();
                List<int> all = new List<int>();
                foreach (StoredObject o in s.Record.Objects) if (s.Drawing.AssetOf(o) != null) all.Add(o.Id);
                return all.ToArray();
            }
        }

        public static bool Exists(int number) { return Find(Need(), number) != null; }

        /// <summary>What is chosen in the panel. It is empty while the player has chosen something that is not an object yet.</summary>
        public static int[] Chosen
        {
            get
            {
                Editor e = Need().Editor;
                List<int> all = new List<int>();
                foreach (StoredObject o in e.Chosen) if (e.OriginalOf(o) == null) all.Add(o.Id);
                return all.ToArray();
            }
            set
            {
                Studio s = Settle();
                List<StoredObject> which = Find(s, value);
                s.StopHand();
                s.Editor.Choose(which);
            }
        }

        /// <summary>The nearest object that the player can see on a line, such as the one from the camera through the mouse. Since version 2.</summary>
        /// <param name="distance">How far it is from where the line begins to where it meets the object, in meters.</param>
        /// <returns>Its number, or <see cref="Nothing"/>. What belongs to the game is not found, also when it is nearer.</returns>
        public static int Find(Ray line, out float distance)
        {
            Studio s = Need();
            distance = Farthest;
            _lookedAt = Time.realtimeSinceStartup;
            StoredObject o = s.Drawing.Under(line, ref distance, null);
            return o == null ? Nothing : o.Id;
        }

        /// <summary>The objects in the same group, and this one. It is alone when it is in no group.</summary>
        public static int[] GetGroup(int number)
        {
            Studio s = Need();
            StoredObject o = Get(s, number);
            List<int> all = new List<int>();
            if (!o.InGroup) all.Add(o.Id);
            else foreach (StoredObject one in s.Record.Objects) if (one.InGroup && Root(one) == Root(o) && s.Drawing.AssetOf(one) != null) all.Add(one.Id);
            return all.ToArray();
        }

        private static int Root(StoredObject o) { return o.Group == StoredObject.Root ? o.Id : o.Group; }

        // One object

        /// <summary>The name of the prop or building it is made from, as the game has it.</summary>
        public static string GetAsset(int number) { return Get(Need(), number).Asset; }

        /// <summary>Whether it is made from a building, and not from a prop.</summary>
        public static bool IsBuilding(int number) { return Get(Need(), number).Kind == StoredObject.Building; }

        /// <summary>For most things this is where they stand on the ground.</summary>
        public static Vector3 GetPosition(int number) { return Editor.At(Get(Need(), number)); }

        public static void SetPosition(int number, Vector3 position)
        {
            Check(position.x + position.y + position.z);
            Change(number, delegate(StoredObject o) { o.Position = new float[] { position.x, position.y, position.z }; });
        }

        public static Quaternion GetRotation(int number) { return Editor.Facing(Get(Need(), number)); }

        /// <summary>Turns it around its position.</summary>
        public static void SetRotation(int number, Quaternion rotation)
        {
            float[] q = Whole(rotation);
            Change(number, delegate(StoredObject o) { o.Rotation = q; });
        }

        /// <summary>How wide, high and deep it is in its own directions, in meters.</summary>
        public static Vector3 GetSize(int number)
        {
            Studio s = Need();
            StoredObject o = Get(s, number);
            return Sizing.Box(o, s.Drawing.AssetOf(o)).size;
        }

        /// <summary>Makes it larger or smaller. It stays where it stands.</summary>
        /// <returns>False when the game keeps its shape to itself, so that it cannot be changed.</returns>
        public static bool SetSize(int number, Vector3 size)
        {
            Check(size.x + size.y + size.z);
            Studio s = Need();
            StoredObject one = Get(s, number);
            Asset asset = s.Drawing.AssetOf(one);
            if (!Sizing.Can(one, asset)) return false;
            Change(number, delegate(StoredObject o)
            {
                Vector3 was = Sizing.Box(o, asset).size, factor = Vector3.one;
                bool flat = asset.Decal && Sizing.IsFlat(o, asset);
                for (int i = 0; i < 3; i++) if (was[i] > 0f && !(flat && i == 1)) factor[i] = Mathf.Max(Sizing.Thinnest, size[i]) / was[i];
                Vector3 still = Sizing.Stem(o, asset);
                Sizing.Stretch(o, asset, factor, still);
                Movement.Each(o, delegate(Movement m) { return m.Stretched(factor, asset.Decal ? Vector3.zero : still); });
            });
            return true;
        }

        /// <summary>The color it was given, or null when it has that of its asset.</summary>
        public static Color? GetColor(int number)
        {
            float[] c = Get(Need(), number).Color;
            return c == null ? (Color?)null : new Color(c[0], c[1], c[2], c[3]);
        }

        /// <param name="color">Null for the color of its asset.</param>
        public static void SetColor(int number, Color? color)
        {
            Change(number, delegate(StoredObject o) { o.Color = color == null ? null : new float[] { color.Value.r, color.Value.g, color.Value.b, color.Value.a }; });
        }

        /// <summary>The names of all pictures that objects can have: those of the player, and those from the Workshop.</summary>
        public static string[] Pictures
        {
            get
            {
                Need();
                List<string> all = new List<string>();
                foreach (PictureFile p in Library.Index.Pictures) all.Add(p.Name);
                return all.ToArray();
            }
        }

        /// <summary>The name of the picture on it, or null when it has that of its asset.</summary>
        public static string GetPicture(int number)
        {
            StoredObject o = Get(Need(), number);
            return o.HasPicture ? o.Picture : null;
        }

        /// <param name="name">One of <see cref="Pictures"/>, or null for the picture of its asset.</param>
        public static void SetPicture(int number, string name)
        {
            Studio s = Need();
            Change(number, delegate(StoredObject o) { s.Pen.PutPicture(o, name); });
        }

        /// <summary>What is written on it. The lowest text comes first.</summary>
        public static string[] GetTexts(int number)
        {
            StoredObject o = Get(Need(), number);
            List<string> all = new List<string>();
            foreach (int i in Texts(o)) all.Add(o.Fields[i].Text ?? "");
            return all.ToArray();
        }

        /// <summary>Writes something else in one of its texts. The font, the color and all the rest stay as the player has made them.</summary>
        /// <param name="text">Its place in <see cref="GetTexts"/>.</param>
        public static void SetText(int number, int text, string words)
        {
            Studio s = Need();
            List<int> texts = Texts(Get(s, number));
            if (text < 0 || text >= texts.Count) throw new ArgumentException("Object " + number + " has " + texts.Count + " texts, so there is none with the number " + text + ".");
            Change(number, delegate(StoredObject o) { s.Pen.WriteIn(o, texts[text], words ?? ""); });
        }

        private static List<int> Texts(StoredObject o)
        {
            List<int> all = new List<int>();
            if (o.Fields != null) for (int i = 0; i < o.Fields.Count; i++) if (o.Fields[i].Kind == StoredField.Letters) all.Add(i);
            return all;
        }

        // Many objects at once

        /// <summary>
        /// Puts many objects somewhere else. It is quick enough to be called in every frame while the player drags them, and is one step until nothing has
        /// been moved for a moment and no mouse button is held. Since version 2.
        /// </summary>
        /// <param name="numbers">Each of them once.</param>
        /// <param name="positions">One for each, in the same order.</param>
        /// <param name="rotations">One for each. Null leaves them turned as they are.</param>
        public static void Place(int[] numbers, Vector3[] positions, Quaternion[] rotations)
        {
            Studio s = Need();
            if (numbers == null || positions == null || positions.Length != numbers.Length || rotations != null && rotations.Length != numbers.Length) throw new ArgumentException("There have to be as many positions as numbers, and as many rotations when there are any.");
            List<StoredObject> which = Find(s, numbers);
            if (which.Count != numbers.Length) throw new ArgumentException("One of the numbers is there twice.");
            if (which.Count == 0) return;
            float[][] at = new float[which.Count][], turns = rotations == null ? null : new float[which.Count][];
            for (int i = 0; i < at.Length; i++)
            {
                Check(positions[i].x + positions[i].y + positions[i].z);
                at[i] = new float[] { positions[i].x, positions[i].y, positions[i].z };
                if (turns != null) turns[i] = Whole(rotations[i]);
            }
            Outside others = Controller.Current.Outside;
            // The quick way takes them in the hand, and there is only one. While the panel is open it is the player's.
            if (others != null && !s.IsOpen) { others.Place(which, at, turns); return; }
            Dictionary<StoredObject, int> places = new Dictionary<StoredObject, int>();
            for (int i = 0; i < which.Count; i++) places[which[i]] = i;
            if (s.Editor.IsIn(which)) s.StopHand();
            s.Editor.Beside(Text.StepMod, Mark(), which, delegate(StoredObject o)
            {
                int i = places[o];
                o.Position = at[i];
                if (turns != null) o.Rotation = turns[i];
            });
        }

        /// <summary>
        /// How objects are now, for a mod that has an undo of its own. Call it before they are changed or deleted, and give what it returns to
        /// <see cref="Restore"/> later. Since version 2.
        /// </summary>
        /// <returns>Something that only <see cref="Restore"/> can use, as long as this city is open.</returns>
        public static object Keep(params int[] numbers)
        {
            Studio s = Need();
            return new Moment(s.Record, Find(s, numbers));
        }

        /// <summary>
        /// Puts objects back exactly as they were, in the same place, and those that have been deleted come again. The same can be done with it many times.
        /// Since version 2.
        /// </summary>
        /// <param name="kept">From <see cref="Keep"/>.</param>
        /// <returns>
        /// Their numbers now, in the order they were given to <see cref="Keep"/>. One that was deleted has another number than before when a new object
        /// has got its number in the meantime.
        /// </returns>
        public static int[] Restore(object kept)
        {
            Studio s = Settle();
            Moment m = kept as Moment;
            if (m == null || !m.IsOf(s.Record)) throw new ArgumentException("This is not from Keep in the city that is open now.");
            if (s.Editor.IsIn(m.Objects)) s.StopHand();
            return m.Return(s.Editor, Mark());
        }

        // Making and deleting

        /// <summary>Makes an object from a prop or a building that is loaded.</summary>
        /// <param name="asset">Its name, as the game has it, or "Cube" or "Square" for the two plain shapes.</param>
        /// <returns>Its number, or <see cref="Nothing"/> when there is no such asset or nothing can be made from it.</returns>
        public static int Make(string asset, bool building, Vector3 position, Quaternion rotation)
        {
            Check(position.x + position.y + position.z);
            float[] q = Whole(rotation);
            Studio s = Settle();
            Asset a = asset == null ? null : s.Drawing.Catalog.Find(asset == "Cube" ? Shapes.Cube : asset == "Square" ? Shapes.Square : asset, building);
            if (!Studio.CanUse(a)) return Nothing;
            StoredObject o = Standing.Make(s.Settings, a, position, new Quaternion(q[0], q[1], q[2], q[3]), 1f, Standing.ColorOf(a));
            s.Editor.Beside(Text.StepMod, Mark(), new StoredObject[] { o }, false);
            return o.Id;
        }

        /// <summary>Puts a copy of each somewhere else. When all of a group are copied, the copies are a group too.</summary>
        /// <returns>The numbers of the copies, in the same order.</returns>
        public static int[] Copy(int[] numbers, Vector3 move)
        {
            Check(move.x + move.y + move.z);
            Studio s = Settle();
            List<StoredObject> which = Find(s, numbers);
            if (which.Count == 0) return new int[0];
            List<StoredObject> copies = s.Copies(which, move);
            s.Editor.Beside(Text.StepMod, Mark(), copies, false);
            return copies.ConvertAll<int>(delegate(StoredObject o) { return o.Id; }).ToArray();
        }

        public static void Delete(params int[] numbers)
        {
            Studio s = Settle();
            List<StoredObject> which = Find(s, numbers);
            if (which.Count == 0) return;
            s.StopHand();
            s.Editor.DeleteBeside(Text.StepMod, Mark(), which, s.LeaveGroups);
        }

        // Helpers

        private static Studio Need()
        {
            if (Controller.Current != null && Thread.CurrentThread.ManagedThreadId != _main) throw new InvalidOperationException("The objects can only be used from the main thread.");
            Studio s = IsReady ? Controller.Current.Studio : null;
            if (s == null || s.Need() == null) throw new InvalidOperationException("The objects cannot be used now. Ask IsReady before that.");
            return s;
        }

        /// <summary>The same for whoever changes something. What <see cref="Place"/> has in the hand is put down first.</summary>
        private static Studio Settle()
        {
            Studio s = Need();
            Outside others = Controller.Current.Outside;
            if (others != null) others.StopPlacing();
            return s;
        }

        /// <summary>Null when there is none with this number that can be seen.</summary>
        private static StoredObject Find(Studio s, int number)
        {
            StoredObject o;
            if (_of == s.Record && _known.TryGetValue(number, out o) && o.Id == number && s.Drawing.AssetOf(o) != null) return o;
            _of = s.Record;
            _known.Clear();
            foreach (StoredObject one in s.Record.Objects) _known[one.Id] = one;
            return _known.TryGetValue(number, out o) && s.Drawing.AssetOf(o) != null ? o : null;
        }

        private static StoredObject Get(Studio s, int number)
        {
            StoredObject o = Find(s, number);
            if (o == null) throw new ArgumentException("There is no object with the number " + number + " that can be seen in this city.");
            return o;
        }

        /// <summary>Each of them once.</summary>
        private static List<StoredObject> Find(Studio s, int[] numbers)
        {
            List<StoredObject> all = new List<StoredObject>();
            Dictionary<int, bool> seen = new Dictionary<int, bool>();
            if (numbers != null)
                foreach (int n in numbers)
                {
                    if (seen.ContainsKey(n)) continue;
                    seen[n] = true;
                    all.Add(Get(s, n));
                }
            return all;
        }

        private static void Change(int number, Action<StoredObject> change)
        {
            Studio s = Settle();
            StoredObject[] which = { Get(s, number) };
            // The player holds it in the hand, and only one of the two can be right.
            if (s.Editor.IsIn(which)) s.StopHand();
            s.Editor.Beside(Text.StepMod, Mark(), which, change);
        }

        private static object Mark()
        {
            float now = Time.realtimeSinceStartup;
            if (now > _until || _mark == null) _mark = new object();
            _until = now + Pause;
            return _mark;
        }

        /// <summary>One wrong number would take the object out of sight for good.</summary>
        private static void Check(float sum)
        {
            if (float.IsNaN(sum) || float.IsInfinity(sum)) throw new ArgumentException("One of the numbers is not a number.");
        }

        private static float[] Whole(Quaternion q)
        {
            float length = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            Check(length);
            if (length < 0.001f) throw new ArgumentException("This is no rotation. The one that turns nothing is Quaternion.identity.");
            return new float[] { q.x / length, q.y / length, q.z / length, q.w / length };
        }
    }
}
