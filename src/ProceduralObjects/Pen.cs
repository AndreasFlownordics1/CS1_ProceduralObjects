using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// What the player does with the texts and colored fields of an object. It is always about the object that was chosen last, and one of its
    /// fields can be chosen too. The mouse does the same with them on the picture in the panel and on the object itself in the city.
    /// </summary>
    public sealed class Pen
    {
        private delegate StoredField Making(StoredObject o, StoredField f);

        private static readonly Vector2 NoLine = new Vector2(float.NaN, float.NaN);
        private static readonly float[] White = { 1f, 1f, 1f, 1f };
        /// <summary>Colors that can be read on each other. The dark one is not quite black, as on a real sign.</summary>
        private const int Dark = 0x1C1C1C, Bright = 0xFFFFFF;
        /// <summary>From here up a color counts as bright, from 0 to 1.</summary>
        private const float Half = 0.45f;
        /// <summary>In meters. A new text is as tall as a part of the picture, but no less and no more than this.</summary>
        private const float LowestNew = 0.1f, TallestNew = 1f, PartNew = 0.25f;

        private readonly Studio _studio;

        // The field that is chosen
        private StoredObject _of;
        private StoredField _field;
        private int _now = Sheet.Nothing;
        // What it is changed together with
        private readonly List<StoredObject> _none = new List<StoredObject>();
        private List<StoredObject> _which = new List<StoredObject>();
        private bool _all;
        private int _allIn = -1;
        private int[] _allOf;
        // The picture
        private StoredObject _seen;
        private int _seenIn = -1;
        private Vector2 _picture, _pixel;
        // What is going on
        private bool _writes, _copies;
        private int _hold, _at;
        private Vector2 _from, _nudged;
        private StoredField _was;
        private List<Rect> _others = new List<Rect>();
        // What a new one begins with
        private string _lastFont = Fonts.Usual;
        private int _lastStyle;
        // What was copied, and what it was on
        private StoredField _clip;
        private Vector2 _clipPicture, _clipPixel;

        public readonly Func<string, Lettering> Font;

        public Pen(Studio studio)
        {
            _studio = studio;
            Font = delegate(string name) { return _studio.Drawing.Fonts.Find(name); };
            Line = NoLine;
        }

        private Editor E { get { return _studio.Editor; } }

        // Which one is chosen

        /// <summary>Goes up when another field is chosen, or none.</summary>
        public int Version { get; private set; }

        /// <summary>The number of the field that is chosen, or <see cref="Sheet.Nothing"/>.</summary>
        public int Now
        {
            get
            {
                if (_now < 0) return _now;
                List<StoredField> all = E == null || E.Main != _of ? null : _of.Fields;
                if (all != null && (_now >= all.Count || !ReferenceEquals(all[_now], _field)))
                {
                    // A change that is taken back can put it at another place in the list, or take it away.
                    int at = all.IndexOf(_field);
                    if (at >= 0) _now = at;
                    else if (_now < all.Count) _field = all[_now];
                }
                if (all != null && _now < all.Count) return _now;
                _now = Sheet.Nothing;
                _field = null;
                Version++;
                return _now;
            }
        }

        public StoredField Field { get { return Now < 0 ? null : _field; } }
        public bool IsText { get { return Now >= 0 && _field.Kind != StoredField.Rectangle; } }
        /// <summary>Everything that is written on the thing that was chosen last, with the lowest first. It is empty when there is nothing.</summary>
        public IList<StoredField> All { get { return E.Main == null || E.Main.Fields == null ? (IList<StoredField>)Nothing : E.Main.Fields; } }
        private static readonly StoredField[] Nothing = { };

        /// <param name="i">A field of the object that was chosen last, or <see cref="Sheet.Nothing"/>.</param>
        public void Choose(int i)
        {
            if (E.Main == _of && Now == i) return;
            Wrote();
            E.End();
            Set(i);
        }

        private void Set(int i)
        {
            _of = E.Main;
            List<StoredField> all = _of == null ? null : _of.Fields;
            _now = all != null && i >= 0 && i < all.Count ? i : Sheet.Nothing;
            _field = _now < 0 ? null : all[_now];
            OnBorder = false;
            Version++;
            if (_field == null || _field.Kind == StoredField.Rectangle) return;
            _lastFont = _field.Font;
            _lastStyle = _field.Style;
        }

        /// <summary>
        /// Whether everything that is chosen is changed too, where it has a field of the same kind with the same number. It is off again when
        /// something else is chosen.
        /// </summary>
        public bool OnAll
        {
            get
            {
                if (_all && _allIn != E.Choice)
                {
                    // Undo and redo choose again what was chosen, and then nothing is different for the player.
                    _all = Array.TrueForAll(_allOf, IsChosen) && _allOf.Length == E.Chosen.Count;
                    _allIn = E.Choice;
                }
                return _all && E.Chosen.Count > 1;
            }
            set
            {
                E.End();
                _all = value;
                _allIn = E.Choice;
                List<int> of = new List<int>();
                foreach (StoredObject o in E.Chosen) of.Add(o.Id);
                _allOf = of.ToArray();
            }
        }

        private bool IsChosen(int number)
        {
            foreach (StoredObject o in E.Chosen) if (o.Id == number) return true;
            return false;
        }

        // The picture it is on

        private void Look()
        {
            StoredObject o = E.Main;
            if (_seen == o && _seenIn == E.Version) return;
            _seen = o;
            _seenIn = E.Version;
            _picture = o == null ? Vector2.one : _studio.Drawing.SheetOf(o);
            _pixel = o == null ? Vector2.one : PixelOf(o);
        }

        /// <summary>How large the picture is, in pixels.</summary>
        public Vector2 Picture { get { Look(); return _picture; } }
        /// <summary>How many meters a pixel of the picture covers, across and up.</summary>
        public Vector2 Pixel { get { Look(); return _pixel; } }

        private Vector2 PixelOf(StoredObject o)
        {
            Vector2 meters = _studio.Drawing.MetersOf(o), picture = _studio.Drawing.SheetOf(o);
            return new Vector2(meters.x / Mathf.Max(1f, picture.x), meters.y / Mathf.Max(1f, picture.y));
        }

        /// <summary>Where the field is that is chosen.</summary>
        public Rect Box { get { return Now < 0 ? new Rect() : Sheet.Box(_field, Font); } }

        /// <summary>The boxes of all other fields.</summary>
        private List<Rect> Others(StoredObject o, StoredField but, bool texts)
        {
            List<Rect> boxes = new List<Rect>();
            if (o.Fields != null) foreach (StoredField f in o.Fields) if (!ReferenceEquals(f, but) && (!texts || f.Kind != StoredField.Rectangle)) boxes.Add(Sheet.Box(f, Font));
            return boxes;
        }

        // Pointing

        /// <summary>What the mouse is at on the picture of an object. The sides of the field that is chosen come first.</summary>
        /// <param name="near">How close to a side counts as the side, in pixels of the picture.</param>
        /// <param name="hold">What would be held of it, as in <see cref="Sheet"/>.</param>
        /// <returns>The number of the field, or <see cref="Sheet.Nothing"/>.</returns>
        public int Find(StoredObject o, Vector2 at, Vector2 near, out int hold)
        {
            hold = Sheet.Whole;
            if (o == E.Main && Now >= 0)
            {
                int side = Sheet.HoldAt(Box, at, near);
                if (side > Sheet.Whole) { hold = side; return _now; }
            }
            return o.Fields == null ? Sheet.Nothing : Sheet.Under(o.Fields, at, near / 2f, Font, o.Fields.Count);
        }

        /// <summary>The next field below the one that is chosen, at the same place. After the lowest comes the uppermost.</summary>
        public int Below(StoredObject o, Vector2 at, Vector2 near) { return o.Fields == null ? Sheet.Nothing : Sheet.Under(o.Fields, at, near / 2f, Font, o == E.Main && Now >= 0 ? _now : o.Fields.Count); }

        /// <summary>Whether a drag is meant for what the field is on: it covers nearly the whole picture, and it is not the one that is chosen.</summary>
        public bool IsBehind(StoredObject o, int i) { return !(o == E.Main && Now == i) && Sheet.IsBehind(Sheet.Box(o.Fields[i], Font), _studio.Drawing.SheetOf(o)); }

        // Changing it

        private bool Has(StoredObject o, int i, byte kind) { return o.Fields != null && i < o.Fields.Count && o.Fields[i].Kind == kind; }

        /// <summary>What is changed now. It is the same list as long as the same things are in it, because a step goes on only for the same list.</summary>
        private List<StoredObject> Which()
        {
            int i = Now;
            if (i < 0) return _none;
            List<StoredObject> now = new List<StoredObject>();
            if (OnAll) { foreach (StoredObject o in E.Chosen) if (Has(o, i, _field.Kind)) now.Add(o); }
            else now.Add(E.Main);
            bool same = now.Count == _which.Count;
            for (int k = 0; same && k < now.Count; k++) same = now[k] == _which[k];
            return same ? _which : _which = now;
        }

        /// <summary>Changes the field from how it was before the step, however often this is called in the same step.</summary>
        private void Change(string step, Making make)
        {
            int i = Now;
            if (i < 0) return;
            byte kind = _field.Kind;
            E.Do(step, Which(), delegate(StoredObject o) { if (Has(o, i, kind)) o.Fields = Sheet.With(o.Fields, i, make(o, o.Fields[i])); });
        }

        /// <summary>The same for something that can make a text longer or taller.</summary>
        private void Rewrite(string step, Action<StoredField, StoredObject> change)
        {
            Rect side = _studio.Side;
            Change(step, delegate(StoredObject o, StoredField f)
            {
                List<Rect> others = Others(o, f, false);
                // What is in the middle of its side stays there too.
                if (o == E.Main) others.Insert(0, side);
                StoredField n = Sheet.Written(f, delegate(StoredField w) { change(w, o); }, others, _studio.Drawing.SheetOf(o), Font);
                return o == E.Main ? Sheet.Kept(f, Sheet.Kept(f, n, Studio.Within(side), Font), side, Font) : n;
            });
        }

        /// <summary>Writes something else in one of the texts of an object, whether it is chosen or not. It is not a step.</summary>
        internal void WriteIn(StoredObject o, int i, string words)
        {
            o.Fields = Sheet.With(o.Fields, i, Sheet.Written(o.Fields[i], words, Others(o, o.Fields[i], false), _studio.Drawing.SheetOf(o), Font));
        }

        // Writing

        /// <summary>After this many seconds without a letter the next one begins a new step.</summary>
        private const float Pause = 1.5f;
        private float _wroteAt;

        /// <summary>Writes something else in the text. Each word is a step, and so is what comes after a pause.</summary>
        public void Write(string text)
        {
            if (!IsText || _field.Text == text) return;
            string was = _field.Text ?? "";
            float now = Time.realtimeSinceStartup;
            if (_writes && (now - _wroteAt > Pause || was.EndsWith(" ") && text.Length > was.Length && !text.EndsWith(" "))) E.End();
            _writes = true;
            _wroteAt = now;
            Rewrite(Text.StepWrite, delegate(StoredField n, StoredObject o) { n.Text = text; });
        }

        /// <summary>The player has finished writing. A text without any letters goes away.</summary>
        public void Wrote()
        {
            if (!_writes) return;
            _writes = false;
            if (IsText && string.IsNullOrEmpty(_field.Text)) Without(Text.StepWrite);
            E.End();
        }

        private void Without(string step)
        {
            int i = Now;
            if (i < 0) return;
            byte kind = _field.Kind;
            E.Do(step, Which(), delegate(StoredObject o) { if (Has(o, i, kind)) o.Fields = Sheet.Without(o.Fields, i); });
            Set(Sheet.Nothing);
        }

        // New ones

        /// <summary>A place for something new on the picture.</summary>
        public struct Spot
        {
            /// <summary>Where its middle goes, in pixels.</summary>
            public Vector2 At;
            /// <summary>How often a text is turned to the right there, so that it can be read from where the player is.</summary>
            public int Quarters;
            /// <summary>The part of the picture that is on the same side of the thing.</summary>
            public Rect Room;
            /// <summary>How many meters a pixel covers there, across and up.</summary>
            public Vector2 Pixel;
        }

        /// <summary>Puts a new text on the picture and chooses it.</summary>
        public void NewText(Spot s)
        {
            float high = Mathf.Clamp((s.Quarters % 2 == 0 ? s.Pixel.y * s.Room.height : s.Pixel.x * s.Room.width) * PartNew, LowestNew, TallestNew);
            StoredField f = Sheet.Fresh(Text.FirstText, _lastFont, _lastStyle, s.At, s.Room.size, s.Pixel, s.Quarters, high, Font);
            f = Sheet.Inside(Sheet.Beside(f, Others(E.Main, null, true), s.Room, Font), s.Room, Font);
            f.Color = Shade.Stored(Against(Sheet.Box(f, Font)), 1f);
            f.BorderColor = White;
            Put(Text.StepNewText, E.Main.Fields == null ? 0 : E.Main.Fields.Count, f);
        }

        /// <summary>Puts a new colored field on the picture and chooses it. It goes below the text that is chosen, or below all texts.</summary>
        /// <param name="s">Where it goes when no text is chosen.</param>
        public void NewField(Spot s)
        {
            Vector2 pixel = Pixel, picture = Picture, at = s.At;
            StoredField f = new StoredField { Kind = StoredField.Rectangle, Text = "", Font = Fonts.Usual, ScaleX = 1f, ScaleY = 1f, BorderColor = White };
            int below = 0;
            if (IsText)
            {
                Rect box = Box;
                float around = Mathf.Min(box.width * pixel.x, box.height * pixel.y) * PartNew;
                Vector2 by = new Vector2(around / pixel.x, around / pixel.y), min = box.min - by, max = box.max + by;
                // Beside the edge of the picture it ends there.
                if (box.xMin >= 0f && box.yMin >= 0f && box.xMax <= picture.x && box.yMax <= picture.y) { min = Vector2.Max(min, Vector2.zero); max = Vector2.Min(max, picture); }
                box = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                f.Width = (uint)Mathf.Max(1f, Mathf.Round(box.width));
                f.Height = (uint)Mathf.Max(1f, Mathf.Round(box.height));
                f.Color = Shade.Stored(IsBright(Shade.Of(_field.Color ?? White)) ? Dark : Bright, 1f);
                at = box.center;
                below = _now;
            }
            else
            {
                f.Width = (uint)Mathf.Max(1f, Mathf.Round(s.Room.width / 2f));
                f.Height = (uint)Mathf.Max(1f, Mathf.Round(s.Room.height / 4f));
                List<StoredField> all = E.Main.Fields;
                while (all != null && below < all.Count && all[below].Kind == StoredField.Rectangle) below++;
            }
            f = Sheet.Centered(f, at, Font);
            if (f.Color == null) f.Color = Shade.Stored(Against(Sheet.Box(f, Font)), 1f);
            Put(Text.StepNewField, below, f);
        }

        /// <summary>What is on a new sign: a white ground, and a text in the middle that is as tall as a third of it.</summary>
        /// <param name="meters">How large the sign is.</param>
        public List<StoredField> OnSign(Asset asset, Vector2 meters)
        {
            Vector2 picture = new Vector2(asset.PictureWidth, asset.PictureHeight);
            StoredField ground = new StoredField { Kind = StoredField.Rectangle, Text = "", Font = Fonts.Usual, Width = (uint)asset.PictureWidth, Height = (uint)asset.PictureHeight, ScaleX = 1f, ScaleY = 1f, Color = White, BorderColor = White };
            StoredField words = Sheet.Fresh(Text.FirstText, Fonts.Usual, Lettering.Normal, picture / 2f, picture, new Vector2(meters.x / picture.x, meters.y / picture.y), 0, meters.y / 3f, Font);
            words.Color = Shade.Stored(Dark, 1f);
            words.BorderColor = White;
            return new List<StoredField> { ground, words };
        }

        /// <summary>
        /// Gives an object another picture. What is written on it stays as large in the city as it was, also when the new picture is larger or
        /// smaller. A colored field that hides the whole picture goes, or nothing would be different.
        /// </summary>
        /// <param name="name">Null for the picture of its asset.</param>
        /// <returns>True when a field has gone.</returns>
        public bool PutPicture(StoredObject o, string name)
        {
            Vector2 was = _studio.Drawing.SheetOf(o), pixel = PixelOf(o);
            o.HasPicture = name != null;
            o.Picture = name ?? "";
            if (o.Fields == null || o.Fields.Count == 0 || was == Vector2.zero || !Drawing.CanWrite(_studio.Drawing.AssetOf(o))) return false;
            StoredField lowest = o.Fields[0];
            bool hides = lowest.Kind == StoredField.Rectangle && (lowest.Color == null || lowest.Color[3] > 0.99f) && Sheet.IsBehind(Sheet.Box(lowest, Font), was);
            if (hides) o.Fields = Sheet.Without(o.Fields, 0);
            Vector2 now = _studio.Drawing.SheetOf(o), small = PixelOf(o);
            if (o.Fields != null && !Alike(was, now)) o.Fields = o.Fields.ConvertAll<StoredField>(delegate(StoredField f) { return Sheet.Fitted(f, was, now, pixel, small, Font); });
            return hides;
        }

        private void Put(string step, int at, StoredField f)
        {
            Wrote();
            E.Do(step, new List<StoredObject> { E.Main }, delegate(StoredObject o) { o.Fields = Sheet.Inserted(o.Fields, at, f); });
            E.End();
            Set(at);
        }

        private static bool IsBright(int color) { return (0.3f * Shade.Red(color) + 0.59f * Shade.Green(color) + 0.11f * Shade.Blue(color)) / 255f >= Half; }

        /// <summary>A color that can be read on what the picture shows at a place.</summary>
        private int Against(Rect box)
        {
            const int side = 32;
            Texture shows = _studio.Drawing.PictureOf(E.Main);
            if (shows == null) return Bright;
            Color32[] small = Pictures.Read(shows, side, side).Colors;
            Vector2 picture = Picture;
            // Unity has the lowest row first.
            int left = Mathf.Clamp((int)(box.xMin / picture.x * side), 0, side - 1), right = Mathf.Clamp((int)(box.xMax / picture.x * side), left, side - 1);
            int low = Mathf.Clamp((int)((1f - box.yMax / picture.y) * side), 0, side - 1), high = Mathf.Clamp((int)((1f - box.yMin / picture.y) * side), low, side - 1);
            float r = 0f, g = 0f, b = 0f, all = (right - left + 1) * (high - low + 1);
            for (int y = low; y <= high; y++)
                for (int x = left; x <= right; x++)
                {
                    Color32 c = small[y * side + x];
                    r += c.r;
                    g += c.g;
                    b += c.b;
                }
            return IsBright(Shade.Of((int)(r / all), (int)(g / all), (int)(b / all))) ? Dark : Bright;
        }

        // What the buttons do

        /// <summary>
        /// Shows the picture of a plain shape once on each side, and everything that is written on it with it. That is as large in the city as it
        /// was.
        /// </summary>
        public void ShowOnce()
        {
            Wrote();
            List<StoredObject> all = new List<StoredObject>(E.Chosen).FindAll(delegate(StoredObject o) { return Shapes.Known(o.Asset) != null && !o.FixedPicture; });
            Dictionary<StoredObject, Vector2> was = new Dictionary<StoredObject, Vector2>();
            foreach (StoredObject o in all) was[o] = PixelOf(o);
            E.Gather();
            E.Do(Text.StepRepeat, all, delegate(StoredObject o) { o.FixedPicture = true; });
            E.End();
            E.Do(Text.StepRepeat, all, delegate(StoredObject o)
            {
                if (o.Fields == null) return;
                Vector2 picture = _studio.Drawing.SheetOf(o), pixel = PixelOf(o);
                o.Fields = o.Fields.ConvertAll<StoredField>(delegate(StoredField f) { return Sheet.Inside(Sheet.Fitted(f, picture, picture, was[o], pixel, Font), picture, Font); });
            });
            E.Gathered();
        }

        public void Delete()
        {
            Wrote();
            Without(Text.StepDeleteText);
            E.End();
        }

        /// <summary>A second one right below it on the picture, and above it in the list.</summary>
        public void Double()
        {
            Wrote();
            if (Now < 0) return;
            Rect box = Box;
            Put(Text.StepCopyText, _now + 1, Sheet.Moved(_field, Below(box, Painter.Quarters(_field.Turn))));
        }

        /// <summary>One line down, for somebody who reads the text.</summary>
        private static Vector2 Below(Rect box, int quarters)
        {
            return quarters == 0 ? new Vector2(0f, box.height) : quarters == 1 ? new Vector2(-box.width, 0f) : quarters == 2 ? new Vector2(0f, -box.height) : new Vector2(box.width, 0f);
        }

        /// <summary>Turns it a quarter to the right.</summary>
        public void Turn()
        {
            Wrote();
            Change(Text.StepTurnText, delegate(StoredObject o, StoredField f) { return Sheet.Turned(f, Font); });
            E.End();
        }

        /// <summary>Puts it in the middle of the picture, across or up.</summary>
        public void Middle(bool across)
        {
            Wrote();
            Change(Text.StepPlaceText, delegate(StoredObject o, StoredField f)
            {
                Rect box = Sheet.Box(f, Font);
                Vector2 to = _studio.Drawing.SheetOf(o) / 2f - box.center;
                return Sheet.Moved(f, across ? new Vector2(to.x, 0f) : new Vector2(0f, to.y));
            });
            E.End();
        }

        /// <summary>Puts it at another place in the list. What is further on lies above.</summary>
        public void Reorder(int to)
        {
            Wrote();
            int i = Now;
            if (i < 0 || to < 0 || to >= _of.Fields.Count || to == i) return;
            byte kind = _field.Kind;
            E.Do(Text.StepOrder, Which(), delegate(StoredObject o) { if (Has(o, i, kind) && to < o.Fields.Count) o.Fields = Sheet.Reordered(o.Fields, i, to); });
            E.End();
            _now = to;
            _field = _of.Fields[to];
        }

        /// <summary>Puts everything that is written on this one on all others that are chosen too. It has the same size there, also when their picture is another one.</summary>
        public void SameOnAll()
        {
            Wrote();
            StoredObject main = E.Main;
            Vector2 picture = Picture, pixel = Pixel;
            E.Do(Text.StepSameText, E.Chosen, delegate(StoredObject o)
            {
                if (o == main || !Drawing.CanWrite(_studio.Drawing.AssetOf(o))) return;
                Vector2 there = _studio.Drawing.SheetOf(o), small = PixelOf(o);
                o.Fields = main.Fields == null || Alike(picture, there) && Alike(pixel, small) ? main.Fields : main.Fields.ConvertAll<StoredField>(delegate(StoredField f) { return Sheet.Fitted(f, picture, there, pixel, small, Font); });
            });
            E.End();
        }

        private static bool Alike(Vector2 a, Vector2 b) { return Mathf.Abs(a.x - b.x) <= 0.001f * a.x && Mathf.Abs(a.y - b.y) <= 0.001f * a.y; }

        // Copying

        public bool HasClip { get { return _clip != null; } }

        public void Pick()
        {
            Wrote();
            _clip = Field;
            _clipPicture = Picture;
            _clipPixel = Pixel;
        }

        public void ForgetClip() { _clip = null; }

        /// <summary>Puts what was copied on the object that is chosen now. On the same one it goes below what it was copied from.</summary>
        public void PutDown()
        {
            if (_clip == null || E.Main == null) return;
            StoredField f = Alike(_clipPicture, Picture) && Alike(_clipPixel, Pixel) ? _clip.Copy() : Sheet.Fitted(_clip, _clipPicture, Picture, _clipPixel, Pixel, Font);
            List<StoredField> all = E.Main.Fields;
            Vector2 by = Below(Sheet.Box(f, Font), Painter.Quarters(f.Turn));
            for (int i = 0; all != null && i < all.Count; i++) if (all[i].X == f.X && all[i].Y == f.Y && all[i].Kind == f.Kind) { f = Sheet.Moved(f, by); i = -1; }
            Put(Text.StepCopyText, all == null ? 0 : all.Count, f);
        }

        // Dragging

        /// <summary>Whether something is held with the mouse.</summary>
        public bool IsHeld { get; private set; }
        /// <summary>What a drag has done so far, in a few words, or null.</summary>
        public string Info { get; private set; }
        /// <summary>Where the lines are that it lies on now while it is dragged, across and up. Not a number when there is none.</summary>
        public Vector2 Line { get; private set; }

        /// <summary>Takes hold of the field that is chosen.</summary>
        /// <param name="hold">All of it, a side or a corner, as in <see cref="Sheet"/>.</param>
        /// <param name="at">Where the mouse is on the picture.</param>
        /// <param name="copy">Leaves it where it is, and drags a copy away.</param>
        public void Take(int hold, Vector2 at, bool copy)
        {
            Wrote();
            E.End();
            if (Now < 0) return;
            IsHeld = true;
            _hold = hold;
            _from = at;
            _was = _field;
            _at = _now;
            _copies = copy && hold == Sheet.Whole;
            _others = Others(_of, _copies ? null : _field, false);
        }

        /// <param name="near">How close to a line it has to be to go there, in pixels of the picture. Nothing when it goes nowhere by itself.</param>
        /// <param name="straight">Only across or only up. A side or a corner keeps the shape instead.</param>
        public void Drag(Vector2 at, Vector2 near, bool straight)
        {
            if (!IsHeld) return;
            Vector2 by = at - _from, line = NoLine, pixel = Pixel;
            bool whole = _hold == Sheet.Whole, across = Mathf.Abs(by.x * pixel.x) >= Mathf.Abs(by.y * pixel.y);
            if (whole && straight) { if (across) by.y = 0f; else by.x = 0f; }
            // The corner of something that keeps its shape goes along a line of its own.
            bool isCorner = (_hold & (Sheet.Left | Sheet.Right)) != 0 && (_hold & (Sheet.Top | Sheet.Bottom)) != 0;
            if (near != Vector2.zero && !(isCorner && (straight || _was.Kind != StoredField.Rectangle)))
            {
                Vector2 more = Sheet.Snap(Sheet.Box(After(_was, by, straight), Font), _hold, _others, Picture, near, out line);
                if (whole && straight) { if (across) { more.y = 0f; line.y = float.NaN; } else { more.x = 0f; line.x = float.NaN; } }
                by += more;
            }
            Line = line;
            if (_copies)
            {
                E.Do(Text.StepCopyText, _which = _which.Count == 1 && _which[0] == _of ? _which : new List<StoredObject> { _of }, delegate(StoredObject o) { o.Fields = Sheet.Inserted(o.Fields, _at + 1, Sheet.Moved(_was, by)); });
                _now = _at + 1;
                _field = _of.Fields[_now];
            }
            else Change(whole ? Text.StepPlaceText : Text.StepSizeText, delegate(StoredObject o, StoredField f) { return After(f, by, straight); });
            Rect now = Box;
            Info = whole ? Units.Length(new Vector2((now.x - _was.X) * pixel.x, (now.y - _was.Y) * pixel.y).magnitude) : _was.Kind == StoredField.Rectangle ? Units.Size(now.width * pixel.x, now.height * pixel.y) : Units.Length(LetterHigh);
        }

        private StoredField After(StoredField f, Vector2 by, bool keep) { return _hold == Sheet.Whole ? Sheet.Moved(f, by) : Sheet.Pulled(f, _hold, by, keep, Font); }

        /// <summary>Lets go of what is held. It stays where it is.</summary>
        public void Drop()
        {
            if (!IsHeld) return;
            LetGo();
            E.End();
        }

        /// <summary>Puts what is held back to where it was.</summary>
        /// <returns>False when nothing is held.</returns>
        public bool Cancel()
        {
            if (!IsHeld) return false;
            LetGo();
            E.Cancel();
            if (_copies) { _now = _at; _field = _was; }
            return true;
        }

        private void LetGo()
        {
            IsHeld = false;
            Info = null;
            Line = NoLine;
        }

        /// <summary>Moves it in small steps. Several of them are one step to take back.</summary>
        /// <param name="by">In pixels of the picture.</param>
        public void Nudge(Vector2 by)
        {
            Wrote();
            if (!E.IsDoing(Text.StepPlaceText)) _nudged = Vector2.zero;
            _nudged += by;
            Change(Text.StepPlaceText, delegate(StoredObject o, StoredField f) { return Sheet.Moved(f, _nudged); });
        }

        // Its looks

        public string FontName { get { return Now < 0 ? Fonts.Usual : _field.Font; } }
        public int Style { get { return Now < 0 ? Lettering.Normal : _field.Style; } }

        /// <summary>The color that is chosen is the one of the border.</summary>
        public bool OnBorder { get; set; }

        public int Color { get { return Now < 0 ? Bright : Shade.Of((OnBorder ? _field.BorderColor ?? _field.Color : _field.Color) ?? White); } }

        /// <summary>A colored field that gets a color for its border gets a border too, when it had none.</summary>
        public void Paint(int color)
        {
            bool border = OnBorder;
            Change(Text.StepTextColor, delegate(StoredObject o, StoredField f)
            {
                StoredField n = f.Copy();
                if (!border) { n.Color = Shade.Stored(color, f.Color == null ? 1f : f.Color[3]); return n; }
                n.BorderColor = Shade.Stored(color, 1f);
                if (f.Border == 0) n.Border = (uint)Mathf.Max(1f, Mathf.Round(Mathf.Min(f.Width, f.Height) * NewBorder));
                return n;
            });
        }

        /// <summary>As a part of the shorter side.</summary>
        private const float NewBorder = 0.06f;

        public void SetFont(string name)
        {
            Wrote();
            Rewrite(Text.StepFont, delegate(StoredField n, StoredObject o) { n.Font = name; });
            E.End();
            _lastFont = name;
        }

        public void SetStyle(int style)
        {
            Wrote();
            Rewrite(Text.StepFont, delegate(StoredField n, StoredObject o) { n.Style = style; });
            E.End();
            _lastStyle = style;
        }

        // Its numbers, as the panel shows them. All lengths are in meters.

        private static bool Lies(StoredField f) { return f.Kind != StoredField.Rectangle && Painter.Quarters(f.Turn) % 2 != 0; }

        /// <summary>How much a pixel covers along the line of a text, and from the bottom of its letters to the top.</summary>
        private static float Along(StoredField f, Vector2 pixel) { return Lies(f) ? pixel.y : pixel.x; }
        private static float Upward(StoredField f, Vector2 pixel) { return Lies(f) ? pixel.x : pixel.y; }

        /// <summary>From one line of a text to the next.</summary>
        public float LetterHigh
        {
            get { return Now < 0 ? 0f : _field.Size * _field.ScaleY * Upward(_field, Pixel); }
            set { Rewrite(Text.StepSizeText, delegate(StoredField n, StoredObject o) { n.Size = (uint)Mathf.Clamp(Mathf.Round(value / Mathf.Max(1e-6f, n.ScaleY * Upward(n, PixelOf(o)))), 1f, Sheet.Largest); }); }
        }

        /// <summary>The size of a text is a whole number of pixels, and this is how high one of them is.</summary>
        public float LetterGrain { get { return Now < 0 ? 0f : _field.ScaleY * Upward(_field, Pixel); } }

        /// <summary>How wide the letters are, where 100 is how the font was drawn.</summary>
        public float LetterWide
        {
            get { return Now < 0 ? 100f : 100f * _field.ScaleX * Along(_field, Pixel) / Mathf.Max(1e-6f, _field.ScaleY * Upward(_field, Pixel)); }
            set
            {
                Rewrite(Text.StepSizeText, delegate(StoredField n, StoredObject o)
                {
                    Vector2 pixel = PixelOf(o);
                    n.ScaleX = Mathf.Clamp(value / 100f * n.ScaleY * Upward(n, pixel) / Along(n, pixel), Sheet.Narrowest, Sheet.Widest);
                });
            }
        }

        public float Spacing
        {
            get { return Now < 0 ? 0f : _field.Spacing; }
            set { Rewrite(Text.StepSizeText, delegate(StoredField n, StoredObject o) { n.Spacing = (uint)Mathf.Max(0f, Mathf.Round(value)); }); }
        }

        /// <summary>Its size and place on the picture: 0 for across and 1 for up. The place is counted from the upper left corner.</summary>
        public float Side(int way) { return Box.size[way] * Pixel[way]; }
        public void SetSide(int way, float to)
        {
            Change(Text.StepSizeText, delegate(StoredObject o, StoredField f)
            {
                return Sheet.Kept(f, Sheet.Around(f, delegate(StoredField n)
                {
                    uint size = (uint)Mathf.Max(1f, Mathf.Round(to / PixelOf(o)[way]));
                    if (way == 0) n.Width = size; else n.Height = size;
                }, Font), _studio.Drawing.SheetOf(o), Font);
            });
        }

        public float Place(int way) { return Box.position[way] * Pixel[way]; }
        public void SetPlace(int way, float to)
        {
            Change(Text.StepPlaceText, delegate(StoredObject o, StoredField f)
            {
                Vector2 by = Vector2.zero;
                by[way] = to / PixelOf(o)[way] - Sheet.Box(f, Font).position[way];
                return Sheet.Moved(f, by);
            });
        }

        public float Border
        {
            get { return Now < 0 ? 0f : _field.Border * Pixel.y; }
            set { Change(Text.StepBorder, delegate(StoredObject o, StoredField f) { StoredField n = f.Copy(); n.Border = (uint)Mathf.Max(0f, Mathf.Round(value / PixelOf(o).y)); return n; }); }
        }

        /// <summary>How much of what is below it can be seen, in percent.</summary>
        public float Clear
        {
            get { return Now < 0 || _field.Color == null ? 0f : 100f - 100f * _field.Color[3]; }
            set
            {
                Change(Text.StepTextColor, delegate(StoredObject o, StoredField f)
                {
                    StoredField n = f.Copy();
                    n.Color = Shade.Stored(Shade.Of(f.Color ?? White), Mathf.Clamp01(1f - value / 100f));
                    return n;
                });
            }
        }
    }
}
