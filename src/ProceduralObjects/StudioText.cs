using System;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Writing on things in the city: where a new text goes, and where the one that is chosen is seen.</summary>
    public sealed partial class Studio
    {
        private Pen _pen;

        /// <summary>What the player does with texts and colored fields.</summary>
        public Pen Pen { get { return _pen ?? (_pen = new Pen(this)); } }

        /// <summary>Whether the player can write on what was chosen last, and the panel shows the page for it.</summary>
        public bool Writes { get { return IsOpen && _panel.Page == Page.Text && Editor.Main != null && !Editor.IsFixed && Drawing.CanWrite(AssetOf(Editor.Main)); } }

        /// <summary>The picture of the thing that is written on is painted while that goes on. All others are only read.</summary>
        private void ShowWriting() { if (Drawing != null) Drawing.Written = Writes ? Editor.Main : null; }

        /// <summary>Puts a new text on it, and lets the player write.</summary>
        public void NewText() { if (Writes) NewText(BeforePlayer()); }

        /// <param name="at">Where the player has clicked on the picture.</param>
        public void NewText(Vector2 at)
        {
            if (!Writes) return;
            StoredObject o = Editor.Main;
            Vector2 picture = Pen.Picture;
            Patch p;
            Pen.Spot s = BeforePlayer();
            if (_city != null && Drawing.Finds(o, Place01(at, picture), ToMiddle(o), out p)) s = SpotOn(o, p);
            else s.Room = new Rect(Vector2.zero, picture);
            s.At = at;
            NewText(s);
        }

        private void NewText(Pen.Spot s)
        {
            s.Room = Within(s.Room);
            Pen.NewText(s);
            _panel.Write(-1);
        }

        public void NewField() { if (Writes) Pen.NewField(BeforePlayer()); }

        /// <summary>How close to the middle of a side something new has to be to go right there, as a part of the side.</summary>
        private const float NearMiddle = 0.12f, FromEdge = 0.04f;

        /// <summary>Right beside the edge there can be the same picture the other way around, and letters would run together with their mirror image.</summary>
        internal static Rect Within(Rect side)
        {
            Vector2 free = side.size * FromEdge;
            return Rect.MinMaxRect(side.xMin + free.x, side.yMin + free.y, side.xMax - free.x, side.yMax - free.y);
        }

        /// <summary>A place on the picture as a part of it, from the left and from the bottom. What is at the edge is a little inside.</summary>
        private static Vector2 Place01(Vector2 at, Vector2 picture) { return new Vector2(Mathf.Clamp(at.x / picture.x, 0.001f, 0.999f), Mathf.Clamp(1f - at.y / picture.y, 0.001f, 0.999f)); }

        private Ray ToMiddle(StoredObject o)
        {
            Vector3 eye = _city.transform.position;
            return new Ray(eye, SeenBoxOf(o).Middle - eye);
        }

        /// <summary>The place on the picture that is right before the player, on the side that is seen.</summary>
        private Pen.Spot BeforePlayer()
        {
            StoredObject o = Editor.Main;
            Vector2 picture = Pen.Picture;
            Patch p;
            if (_city == null || !Drawing.Readable(o, ToMiddle(o), out p)) return new Pen.Spot { At = picture / 2f, Room = new Rect(Vector2.zero, picture), Pixel = Pen.Pixel };
            Pen.Spot s = SpotOn(o, p);
            for (int i = 0; i < 2; i++) if (Mathf.Abs(s.At[i] - s.Room.center[i]) <= s.Room.size[i] * NearMiddle) s.At[i] = s.Room.center[i];
            return s;
        }

        /// <param name="p">Where it is on the thing, in the thing's own directions.</param>
        private Pen.Spot SpotOn(StoredObject o, Patch p)
        {
            Vector2 picture = Pen.Picture, copy = new Vector2(Mathf.Floor(p.At.x), Mathf.Floor(p.At.y));
            Pen.Spot s = new Pen.Spot { At = Vector2.Scale(new Vector2(p.At.x - copy.x, 1f - p.At.y + copy.y), picture), Room = RoomOn(o, p) };
            p = Drawing.Stand(o, p);
            s.Pixel = new Vector2(p.Across.magnitude / picture.x, p.Up.magnitude / picture.y);
            // The way that would be up for the player, and the four ways a text can have its top.
            Vector3 up = _city.transform.up;
            float along = Vector3.Dot(p.Up.normalized, up), right = Vector3.Dot(p.Across.normalized, up);
            s.Quarters = Mathf.Abs(along) >= Mathf.Abs(right) - 0.1f ? along >= 0f ? 0 : 2 : right > 0f ? 1 : 3;
            return s;
        }

        private Form _roomOf;
        private Vector3 _roomWay;
        /// <summary>The part of the picture on the side of a thing that was asked for last. It is not looked for anew with every letter.</summary>
        private Rect _room;

        /// <summary>The part of the picture that is on the same side of a thing as this place, in pixels.</summary>
        private Rect RoomOn(StoredObject o, Patch p)
        {
            Form paper = Drawing.PaperOf(o);
            if (_roomOf != paper || !_room.Contains(p.At) || Vector3.Dot(_roomWay, p.Facing) < 0.999f)
            {
                _room = Drawing.Room(o, p);
                _roomOf = paper;
                _roomWay = p.Facing;
            }
            // A picture that is repeated has room for something new once.
            Vector2 picture = Pen.Picture, copy = new Vector2(Mathf.Floor(p.At.x), Mathf.Floor(p.At.y)), low = Vector2.Max(_room.min - copy, Vector2.zero), high = Vector2.Min(_room.max - copy, Vector2.one);
            return Rect.MinMaxRect(low.x * picture.x, (1f - high.y) * picture.y, high.x * picture.x, (1f - low.y) * picture.y);
        }

        /// <summary>The part of the picture on the side of the thing where the text or field is seen that is chosen, in pixels. All of it when nobody knows.</summary>
        public Rect Side
        {
            get
            {
                StoredObject o = Editor.Main;
                return _hasPatch && _paperOf == o && _paper == Drawing.PaperOf(o) ? RoomOn(o, _patch) : new Rect(Vector2.zero, Pen.Picture);
            }
        }

        // For those who make fonts

        /// <summary>The file of the font that the chosen text is written in, when somebody made it and it is in the player's own folder. Otherwise null.</summary>
        public string OwnFont
        {
            get
            {
                string file = Pen.IsText ? Drawing.Fonts.FileOf(Pen.FontName) : null;
                return file != null && Kept.NumberOf(file) == 0 ? file : null;
            }
        }

        /// <summary>Works out how close each two letters of that font can stand, and writes it in the file.</summary>
        public void FitLetters()
        {
            string file = OwnFont, name = Pen.FontName;
            int there = 0;
            if (file == null || !Try(delegate { there = PictureFont.PairsIn(File.ReadAllLines(file)); })) return;
            Action fit = delegate
            {
                int pairs = 0;
                if (!Try(delegate { pairs = Drawing.Fonts.Fit(name); })) return;
                _controller.Again();
                Say(string.Format(Text.LettersFit, pairs));
            };
            if (there == 0) fit(); else _controller.Ask(string.Format(Text.FitAsk, there), Text.FitYes, fit);
        }

        // Keys

        /// <summary>How many pixels an arrow key moves a text, and how many with Shift.</summary>
        private const float OneStep = 1f, LongStep = 10f;

        /// <summary>The keys that work on things also work on the text or field that is chosen.</summary>
        /// <returns>False when the key means the thing.</returns>
        private bool DoText(Command c, Press p)
        {
            if (!Writes) return false;
            if (c == Command.Put && Pen.HasClip) { Pen.PutDown(); return true; }
            if (Pen.Now < 0) return false;
            if (c >= Command.Left && c <= Command.Away)
            {
                if (Shortcuts.MoveCamera(p.Key)) return false;
                int axis = (c - Command.Left) / 2;
                float to = (c - Command.Left) % 2 == 0 ? -1f : 1f;
                _panel.Nudge(OnPicture(axis == 0 ? new Vector2(to, 0f) : new Vector2(0f, to)) * (p.Shift && !Keys[c].Shift ? LongStep : OneStep));
                return true;
            }
            switch (c)
            {
                case Command.Delete: Pen.Delete(); return true;
                case Command.Beside: Pen.Double(); return true;
                case Command.Copy:
                    Pen.Pick();
                    string key = Keys.Name(Command.Put);
                    Say(key == null ? Text.PickedTextNoKey : string.Format(Text.PickedText, key));
                    return true;
                default: return false;
            }
        }

        /// <summary>The way on the picture that is this way for the player, who may see the picture turned.</summary>
        /// <param name="way">To the right and up on the screen.</param>
        /// <returns>To the right and down on the picture.</returns>
        private Vector2 OnPicture(Vector2 way)
        {
            if (!_handles.Field) return new Vector2(way.x, -way.y);
            Vector2 from = _overlay.At(_handles.FieldCorners[0]);
            float across = Vector2.Dot((_overlay.At(_handles.FieldCorners[1]) - from).normalized, way), down = Vector2.Dot((_overlay.At(_handles.FieldCorners[3]) - from).normalized, way);
            return Mathf.Abs(across) >= Mathf.Abs(down) ? new Vector2(Mathf.Sign(across), 0f) : new Vector2(0f, Mathf.Sign(down));
        }

        // Where the field that is chosen is seen on the thing

        private StoredObject _paperOf;
        private Form _paper;
        /// <summary>The part of the thing that shows it, in the thing's own directions.</summary>
        private Patch _patch;
        private bool _hasPatch;
        private int _patchIn = -1, _patchPen = -1;

        /// <summary>The mouse has taken hold of a field here.</summary>
        internal void ShowFieldAt(Patch patch)
        {
            _paperOf = Editor.Main;
            _paper = Drawing.PaperOf(_paperOf);
            _patch = patch;
            _hasPatch = true;
        }

        /// <summary>Tells the handles where the field that is chosen and the one below the mouse are in the city.</summary>
        private void MeasureText()
        {
            Handles h = _handles;
            h.Field = h.Caret = false;
            h.Across = h.Up = false;
            h.PointedField = false;
            if (!Writes) { _hasPatch = false; return; }
            StoredObject main = Editor.Main;
            _hand.ShowField(h);
            if (Pen.Now < 0 || _city == null) { _hasPatch = false; return; }
            Vector2 picture = Pen.Picture;
            Rect box = Pen.Box;
            Form paper = Drawing.PaperOf(main);
            Vector3 eye = _city.transform.position;
            bool known = _hasPatch && _paperOf == main && _paper == paper;
            Patch seen = known ? Drawing.Stand(main, _patch) : new Patch();
            bool away = known && Vector3.Dot(seen.Facing, seen.Place - eye) >= 0f;
            if (!known || away || !_hand.IsWriting && (_patchIn != Editor.Version || _patchPen != Pen.Version))
            {
                // On the same side as before, or on the one before the player.
                Vector2 middle = Place01(box.center, picture);
                Vector3 toward = known && !away ? seen.To(new Vector2(Mathf.Floor(_patch.At.x) + middle.x, Mathf.Floor(_patch.At.y) + middle.y)) : SeenBoxOf(main).Middle;
                Patch found;
                _hasPatch = Drawing.Finds(main, middle, new Ray(eye, toward - eye), out found);
                _paperOf = main;
                _paper = paper;
                _patchIn = Editor.Version;
                _patchPen = Pen.Version;
                if (!_hasPatch) return;
                _patch = found;
                seen = Drawing.Stand(main, _patch);
            }
            Vector2 copy = new Vector2(Mathf.Floor(_patch.At.x), Mathf.Floor(_patch.At.y));
            h.Field = true;
            Handles.Lay(h.FieldCorners, seen, copy, box, picture);
            int letter = _panel.Letter;
            if (letter >= 0 && Pen.IsText && Mathf.Repeat(Time.realtimeSinceStartup - _panel.LetterSince, 0.9f) < 0.45f)
            {
                Rect at = Sheet.Caret(Pen.Field, letter, Pen.Font);
                h.Caret = true;
                h.CaretFrom = Handles.On(seen, copy, at.min, picture);
                h.CaretTo = Handles.On(seen, copy, at.max, picture);
            }
            if (!Pen.IsHeld) return;
            Vector2 line = Pen.Line;
            if (h.Across = !float.IsNaN(line.x)) { h.AcrossFrom = Handles.On(seen, copy, new Vector2(line.x, 0f), picture); h.AcrossTo = Handles.On(seen, copy, new Vector2(line.x, picture.y), picture); }
            if (h.Up = !float.IsNaN(line.y)) { h.UpFrom = Handles.On(seen, copy, new Vector2(0f, line.y), picture); h.UpTo = Handles.On(seen, copy, new Vector2(picture.x, line.y), picture); }
        }
    }
}
