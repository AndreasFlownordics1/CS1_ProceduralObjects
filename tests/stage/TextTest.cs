using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework.UI;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;
using Canvas = CS1ProceduralObjects.Canvas;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>Writes on things the way a player would: with the keys, on the picture in the panel, and on the thing itself in the city.</summary>
    public class TextTest : HandTest
    {
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private readonly Dictionary<string, byte[]> _stored = new Dictionary<string, byte[]>();
        private StoredObject _sign;

        private Pen Pen { get { return S.Pen; } }
        private Canvas Sheets { get { return (Canvas)typeof(Panel).GetField("_canvas", Hidden).GetValue(S.Panel); } }
        private UITextField Words { get { return (UITextField)typeof(Panel).GetField("_words", Hidden).GetValue(S.Panel); } }
        private StoredField Now { get { return Pen.Field; } }

        protected override IEnumerator Play()
        {
            Longest = 330f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Packages.Thing pot = new List<Packages.Thing>(new Packages(Land, Setup[3] + "/bin/bench/Coop-Bird.assets.bin").Things).Find(delegate(Packages.Thing t) { return t.Name == "1179245434.Planter (large)_Data"; });
            city.Prop(pot.Name, pot.Mesh, pot.Material, false, 1f, 1f);
            yield return Open(_stored, LoadMode.NewGame, "Small town");
            GivePictures();
            Look(Middle + new Vector3(0f, 3.5f, -6f), Middle + new Vector3(0f, 1.5f, 0f));
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);

            yield return NewSign();
            if (Wants("OnPanel")) yield return OnPanel();
            if (Wants("InCity")) yield return InCity();
            if (Wants("Fields")) yield return Fields();
            if (Wants("Folds")) yield return Folds();
            if (Wants("FontsAndSigns")) yield return FontsAndSigns();
            if (Wants("OwnFont")) yield return OwnFont();
            if (Wants("Many")) yield return Many();
            if (Wants("OtherPictures")) yield return OtherPictures(pot);
            if (Wants("Saved")) yield return Saved();
            if (Wants("Quick")) yield return Quick();
            yield return Leave();
        }

        // What a player does

        private static readonly ConstructorInfo Pressed = typeof(UIKeyEventParameter).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)[0];

        /// <summary>Types letters into whatever has the focus.</summary>
        private IEnumerator Type(string letters)
        {
            foreach (char c in letters)
            {
                UIComponent to = UIView.activeComponent;
                if (!(to is UITextField)) throw new Exception("There is nothing to write in.");
                typeof(UIComponent).GetMethod("OnKeyPress", Hidden).Invoke(to, new object[] { Pressed.Invoke(new object[] { to, (KeyCode)c, c, false, false, false }) });
                yield return null;
            }
            yield return Frames(2);
        }

        /// <summary>Points at a place on the picture in the panel.</summary>
        /// <param name="at">In pixels of the picture, from its upper left corner.</param>
        private IEnumerator PointOn(Vector2 at)
        {
            UIPanel area = (UIPanel)typeof(Canvas).GetField("_area", Hidden).GetValue(Sheets);
            Rect shown = (Rect)typeof(Canvas).GetField("_shown", Hidden).GetValue(Sheets);
            Vector2 picture = Pen.Picture;
            float wide = (float)typeof(Canvas).GetField("_wide", Hidden).GetValue(Sheets), high = (float)typeof(Canvas).GetField("_high", Hidden).GetValue(Sheets);
            return Point(area, (shown.x + at.x / picture.x * shown.width) / wide, (shown.y + at.y / picture.y * shown.height) / high);
        }

        private IEnumerator ClickOn(Vector2 at) { yield return PointOn(at); yield return Press(true); yield return Press(false); }

        private IEnumerator PullOn(Vector2 from, Vector2 to)
        {
            yield return PointOn(from);
            Vector3 a = Input.mousePosition;
            yield return PointOn(to);
            Vector3 b = Input.mousePosition;
            Input.mousePosition = a;
            yield return Frames(2);
            yield return Press(true);
            for (int i = 1; i <= 8; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 8f); yield return Frames(1); }
            yield return Frames(2);
        }

        /// <summary>Where a place on the picture of a thing is in the city, on the side that is seen.</summary>
        private Vector3 InTheCity(StoredObject o, Vector2 at)
        {
            Vector2 picture = S.Drawing.SheetOf(o), part = new Vector2(at.x / picture.x, 1f - at.y / picture.y);
            Vector3 eye = Land.Camera.transform.position;
            Patch found;
            if (!S.Drawing.Finds(o, part, new Ray(eye, S.SeenBoxOf(o).Middle - eye), out found)) throw new Exception("That place on the picture is not seen.");
            return S.Drawing.Stand(o, found).Place;
        }

        /// <summary>Drags from one place on the thing to another and holds the button.</summary>
        private IEnumerator PullAt(Vector3 from, Vector3 to)
        {
            yield return PointAt(from);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(from), b = Land.Camera.WorldToScreenPoint(to);
            for (int i = 1; i <= 8; i++) { Input.mousePosition = Vector3.Lerp(a, b, i / 8f); yield return Frames(1); }
            yield return Frames(2);
        }

        private Vector2 Part(Vector2 at) { Vector2 p = Pen.Picture; return new Vector2(at.x / p.x, at.y / p.y); }
        private static string Said(StoredField f) { return f == null ? "nothing" : f.Kind == StoredField.Rectangle ? "a field" : "\"" + f.Text + "\""; }
        private static bool Near(Vector2 a, Vector2 b, float by) { return Math.Abs(a.x - b.x) <= by && Math.Abs(a.y - b.y) <= by; }

        private IEnumerator See(string name, string where)
        {
            yield return Look(name);
            Fits(where);
        }

        // A new sign

        private IEnumerator NewSign()
        {
            S.Make(Kind.Sign);
            yield return Frames(3);
            _sign = E.Main;
            Check(S.Panel.Page == Page.Text && _sign.Fields.Count == 2 && Pen.IsText && Words.hasFocus, "a new sign has a text that can be written at once: " + Said(Now));
            Check(Words.selectionStart == 0 && Words.selectionEnd == Text.FirstText.Length, "all of it is marked, so the first letter takes its place");
            Vector3 size = S.Drawing.BoxOf(_sign).size;
            Check(Mathf.Abs(size.x - 3f) < 0.01f && Mathf.Abs(size.y - 1.5f) < 0.01f && size.z < 0.05f && S.NameOf(_sign) == Text.Kinds[(int)Kind.Sign], "it is three meters wide and thin: " + size + " " + S.NameOf(_sign));
            yield return See("1 a new sign", "with a new sign");
            yield return Type("Gate 12");
            Check(Now.Text == "Gate 12" && Words.text == "Gate 12", "the text is what was typed: " + Said(Now));
            Vector2 middle = Pen.Box.center;
            Check(Near(middle, Pen.Picture / 2f, 2f), "it stays in the middle of the sign: " + middle);
            Check(S.Panel.Letter == 7, "the cursor is after the last letter: " + S.Panel.Letter);
            yield return Look("2 it says something else");

            // Undo takes back one word at a time.
            string steps = "";
            for (int i = 0; i < 2; i++) { yield return Key(KeyCode.Z, EventModifiers.Control); yield return Frames(2); steps += Said(Now) + Words.text.Length + " "; }
            Check(steps == "\"Gate \"5 \"Text\"4 " && Words.hasFocus, "undo takes the words back one by one while the player writes: " + steps);
            for (int i = 0; i < 2; i++) { yield return Key(KeyCode.Y, EventModifiers.Control); yield return Frames(2); }
            Check(Now.Text == "Gate 12" && S.Panel.Letter == 7, "and redo brings them again: " + Said(Now) + " " + S.Panel.Letter);

            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(!Words.hasFocus && Now != null && Now.Text == "Gate 12" && S.Panel.Letter < 0, "Esc ends the writing and keeps what was written");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(Now == null && E.Main == _sign, "the next Esc lets go of the text");
            yield return PointAway();
            yield return See("3 everything on the sign", "with nothing chosen on the sign");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(E.Main == null, "and one more lets go of the sign");
            E.Choose(_sign);
            yield return Frames(3);
        }

        // On the picture in the panel

        private IEnumerator OnPanel()
        {
            Vector2 middle = Sheet.Box(_sign.Fields[1], Pen.Font).center;
            yield return PointOn(middle);
            yield return Frames(2);
            Check(Sheets.Help == Text.ClickText && Says(Text.ClickText), "the panel tells what a click on a text does: " + Sheets.Help);
            yield return PointOn(new Vector2(20f, 20f));
            Check(Sheets.Help == Text.ClickBehind, "and on the ground of the sign: " + Sheets.Help);

            // A click between two letters puts the cursor there.
            Rect between = Sheet.Caret(_sign.Fields[1], 4, Pen.Font);
            yield return ClickOn(between.center);
            yield return Frames(3);
            Check(Pen.Now == 1 && Words.hasFocus && S.Panel.Letter == 4, "a click in the text puts the cursor there: " + S.Panel.Letter);
            yield return Type("s");
            Check(Now.Text == "Gates 12", "and a letter comes in at that place: " + Said(Now));
            E.Undo();
            yield return Frames(2);

            // Dragging it.
            Vector2 at = Pen.Box.center, by = new Vector2(-Pen.Picture.x * 0.2f, Pen.Picture.y * 0.2f);
            yield return PullOn(at, at + by);
            Check(Sheets.IsBusy && S.Panel.IsDrawing && Pen.IsHeld, "it is in the hand");
            yield return Shoot("4 dragged in the panel");
            yield return Press(false);
            Check(Near(Pen.Box.center, at + by, 4f) && E.CanUndo == Text.StepPlaceText, "a text goes where it is dragged: " + Pen.Box.center + " and not " + (at + by));
            // Close to the middle it lies on the line there.
            yield return PullOn(Pen.Box.center, new Vector2(Pen.Picture.x * 0.5f + 5f, Pen.Picture.y * 0.25f));
            Check(!float.IsNaN(Pen.Line.x), "a line shows that it is in the middle");
            yield return Shoot("5 on the line in the middle");
            yield return Press(false);
            Check(Mathf.Abs(Pen.Box.center.x - Pen.Picture.x / 2f) <= 1f && Mathf.Abs(Pen.Box.center.y - Pen.Picture.y * 0.25f) < 6f, "close to the middle it goes there: " + Pen.Box.center);
            Check(_sign.Position[1] == Editor.At(_sign).y && E.Main == _sign, "the sign itself stays");

            // A corner and a side.
            Rect was = Pen.Box;
            uint size = Now.Size;
            yield return PullOn(was.max, was.max + was.size * 0.5f);
            yield return Press(false);
            Check(Now.Size > size * 1.4f && Now.Size < size * 1.6f && Near(Pen.Box.min, was.min, 2f), "a corner makes it larger: " + size + " to " + Now.Size);
            E.Undo();
            yield return Frames(3);
            was = Pen.Box;
            yield return PullOn(new Vector2(was.xMax, was.center.y), new Vector2(was.xMin + was.width * 0.7f, was.center.y));
            yield return Press(false);
            Check(Mathf.Abs(Pen.Box.width - was.width * 0.7f) < 8f && Pen.Box.height == was.height, "a side makes the letters narrower: " + Pen.Box.width + " of " + was.width);
            E.Undo();
            yield return Frames(3);

            // Esc while it is dragged puts it back.
            was = Pen.Box;
            yield return PullOn(was.center, was.center + new Vector2(60f, 90f));
            yield return Hold(KeyCode.Escape);
            Check(!Pen.IsHeld && Pen.Box.min == was.min && Now != null, "Esc puts it back where it was");
            yield return Press(false);

            // Looking more closely.
            yield return PointOn(was.center);
            yield return Wheel(1f);
            yield return Wheel(1f);
            yield return Wheel(1f);
            Rect shown = (Rect)typeof(Canvas).GetField("_shown", Hidden).GetValue(Sheets);
            Check(shown.width > 318f * 1.9f && Sheets.All.isVisible, "the wheel shows a part of it larger: " + shown.width);
            yield return Look("6 a closer look");
            yield return Click(Sheets.All);
            yield return Frames(2);
            Check(!Sheets.All.isVisible, "a button shows all of it again");
            Check(Pen.Now == 1, "the text is still the one that is chosen");
        }

        // On the thing itself

        private IEnumerator InCity()
        {
            Pen.Choose(Sheet.Nothing);
            E.Do(Text.StepPlaceText, delegate(StoredObject o) { o.Fields = Sheet.With(o.Fields, 1, Sheet.Centered(o.Fields[1], Pen.Picture / 2f, Pen.Font)); });
            E.End();
            yield return Frames(3);
            Rect box = Sheet.Box(_sign.Fields[1], Pen.Font);
            float x = _sign.Position[0];
            yield return PointAt(InTheCity(_sign, box.center));
            yield return Frames(2);
            Check(Handles.PointedField && Says(Text.ClickText), "a text is found on the sign in the city");
            yield return Shoot("7 pointing in the city");
            yield return ClickAt(InTheCity(_sign, Sheet.Caret(_sign.Fields[1], 0, Pen.Font).center));
            yield return Frames(3);
            Check(Pen.Now == 1 && Words.hasFocus && S.Panel.Letter == 0, "a click there lets the player write: " + S.Panel.Letter);
            yield return Type("To ");
            Check(Now.Text == "To Gate 12", "on the sign itself: " + Said(Now));
            S.Panel.StopWriting();
            Check(Handles.Field, "a frame is around it in the city");

            box = Pen.Box;
            Vector2 to = new Vector2(Pen.Picture.x * 0.42f, Pen.Picture.y * 0.7f);
            yield return PullAt(InTheCity(_sign, box.center), InTheCity(_sign, to));
            yield return Shoot("8 dragged in the city");
            yield return Press(false);
            Check(Near(Pen.Box.center, to, 8f) && _sign.Position[0] == x, "it is dragged along the sign, and the sign stays: " + Pen.Box.center + " and not " + to);
            box = Pen.Box;
            uint size = Now.Size;
            yield return PullAt(InTheCity(_sign, box.max - Vector2.one), InTheCity(_sign, box.max - box.size * 0.3f));
            yield return Press(false);
            Check(Now.Size < size * 0.8f && Now.Size > size * 0.6f && Near(Pen.Box.min, box.min, 2f), "a corner is pulled there too: " + size + " to " + Now.Size);
            // The arrow keys.
            box = Pen.Box;
            yield return Hold(KeyCode.RightArrow);
            yield return Hold(KeyCode.LeftShift, KeyCode.DownArrow);
            Check(Pen.Box.min == box.min + new Vector2(1f, 10f), "the arrow keys move it by pixels: " + (Pen.Box.min - box.min));

            // Beside the text a drag moves the sign.
            Vector3 beside = InTheCity(_sign, new Vector2(Pen.Picture.x * 0.1f, Pen.Picture.y * 0.12f));
            yield return Pull(beside, beside + new Vector3(1f, 0f, 0f), false);
            Check(Mathf.Abs(_sign.Position[0] - x) > 0.5f, "beside it a drag moves the sign: " + _sign.Position[0]);
            E.Undo();
            yield return Frames(3);

            // From the other side the same picture is seen, and the text can be read there.
            Vector3 eye = Land.Camera.transform.position;
            Look(new Vector3(eye.x, eye.y, 2f * _sign.Position[2] - eye.z), Middle + new Vector3(0f, 1.5f, 0f));
            yield return PointAway();
            Pen.Choose(1);
            yield return Frames(3);
            box = Pen.Box;
            Vector2 left = Overlay.At(Handles.FieldCorners[0]), right = Overlay.At(Handles.FieldCorners[1]);
            Check(Handles.Field && right.x > left.x + 10f, "from behind the text can be read as well");
            yield return Look("9 from behind");
            yield return PullAt(InTheCity(_sign, box.center), InTheCity(_sign, box.center + new Vector2(-60f, 0f)));
            yield return Press(false);
            Check(Near(Pen.Box.center, box.center + new Vector2(-60f, 0f), 8f), "and it follows the mouse there: " + (Pen.Box.center - box.center));
            Look(eye, Middle + new Vector3(0f, 1.5f, 0f));
            yield return PointAway();
        }

        // Colored fields

        private IEnumerator Fields()
        {
            yield return Click(Labeled(Text.NewField));
            yield return Frames(3);
            Check(_sign.Fields.Count == 3 && Pen.Now == 1 && !Pen.IsText && E.CanUndo == Text.StepNewField, "a new colored field comes below the text: " + Pen.Now);
            Rect text = Sheet.Box(_sign.Fields[2], Pen.Font);
            Check(Near(Pen.Box.center, text.center, 2f) && Pen.Box.width > text.width && Pen.Box.height > text.height, "it is around the text");
            yield return See("10 a colored field", "with a colored field chosen");
            int color = Pen.Color;
            Pen.Paint(0x005B8C);
            E.End();
            yield return Frames(2);
            Check(Pen.Color == 0x005B8C && Pen.Color != color, "it gets another color");
            yield return TypeIn(Text.SeeThrough, "40");
            Check(Mathf.Abs(Now.Color[3] - 0.6f) < 0.01f, "it can be seen through: " + Now.Color[3]);
            yield return TypeIn(Text.Border, "0.02");
            Check(Now.Border >= 1 && Mathf.Abs(Pen.Border - 0.02f) <= Pen.Pixel.y, "it has a border: " + Pen.Border);
            yield return TypeIn(Text.FieldWidth, "2");
            Check(Mathf.Abs(Pen.Side(0) - 2f) <= Pen.Pixel.x, "a width in meters: " + Pen.Side(0));
            yield return Click(Choice(Text.FieldParts[1]));
            yield return Frames(2);
            Check(Pen.OnBorder, "the color is for the border now");
            Pen.Paint(0xF7B500);
            E.End();
            yield return Look("11 with a border");
            Check(Shade.Of(Now.BorderColor) == 0xF7B500 && Shade.Of(Now.Color) == 0x005B8C, "the border has a color of its own");
            yield return Click(Choice(Text.FieldParts[0]));

            // Turned, one more, and gone.
            Rect box = Pen.Box;
            UIButton turn = Icon(UiKit.TurnIcon), copy = Icon(UiKit.Copy), delete = Icon(UiKit.Delete);
            yield return Click(turn);
            yield return Frames(2);
            Check(Pen.Box.width == box.height && Pen.Box.height == box.width, "it is turned a quarter");
            yield return Click(copy);
            yield return Frames(2);
            Check(_sign.Fields.Count == 4, "there is a second one: " + _sign.Fields.Count);
            yield return Click(delete);
            yield return Frames(2);
            Check(_sign.Fields.Count == 3 && Pen.Now < 0, "it goes away again");
            E.Undo(); E.Undo(); E.Undo();
            yield return Frames(3);
        }

        private IEnumerator Click(UIComponent c, float across, float down) { yield return Point(c, across, down); yield return Press(true); yield return Press(false); }

        /// <summary>A button with this word on it, when a line has the same name.</summary>
        private UIButton Choice(string word) { return Find<UIButton>(Root, delegate(UIButton b) { return b.text == UiKit.Airy(word); }); }

        /// <summary>One of the small buttons beside those that make something new.</summary>
        private UIButton Icon(string sprite)
        {
            UIComponent line = Labeled(Text.NewText).parent;
            while (!(line is UIPanel)) line = line.parent;
            return Find<UIButton>(line, delegate(UIButton b) { return b.normalFgSprite == sprite || Find<UISlicedSprite>(b, delegate(UISlicedSprite s) { return s.spriteName == sprite; }) != null; });
        }

        // What folds out

        private IEnumerator Folds()
        {
            Pen.Choose(2);
            yield return PointAway();
            yield return See("12 a text", "with a text chosen");
            yield return TypeIn(Text.TextSize, "0.5");
            Check(Mathf.Abs(Pen.LetterHigh - 0.5f) <= Pen.LetterGrain, "a text has a size in meters: " + Pen.LetterHigh);
            yield return Click(Labeled(Text.Styles[1]));
            yield return Frames(2);
            Check(Now.Style == Lettering.Bold, "bold");

            // Colors: the button folds the mixer out.
            foreach (KeyValuePair<string, string> fold in new Dictionary<string, string> { { Text.FontName, "13 fonts" }, { Text.Signs, "13 signs" }, { Text.TextPlace, "14 place" }, { Text.AllTexts, "15 all texts" } })
            {
                yield return Click(Labeled(fold.Key));
                yield return PointAway();
                yield return Frames(12);
                yield return See(fold.Value, "with " + fold.Key + " folded out");
                yield return Click(Labeled(fold.Key));
                yield return Frames(2);
            }
            typeof(Panel).GetField("_open", Hidden).SetValue(S.Panel, 9);
            S.Panel.Refresh();
            yield return PointAway();
            yield return See("16 colors", "with the colors folded out");
            typeof(Panel).GetField("_open", Hidden).SetValue(S.Panel, -1);
            S.Panel.Refresh();
            yield return Frames(2);

            yield return Click(Labeled(Text.TextPlace));
            yield return Frames(3);
            yield return TypeIn(Text.FromLeft, "0.25");
            Check(Mathf.Abs(Pen.Place(0) - 0.25f) <= Pen.Pixel.x, "it is a quarter of a meter from the edge: " + Pen.Place(0));
            yield return TypeIn(Text.LetterWidth, "80");
            Check(Mathf.Abs(Pen.LetterWide - 80f) < 0.6f, "the letters are narrower: " + Pen.LetterWide);
            yield return Click(Labeled(Text.CenterAcross));
            yield return Frames(2);
            Check(Mathf.Abs(Pen.Box.center.x - Pen.Picture.x / 2f) <= 1f, "a button puts it in the middle: " + Pen.Box.center);
            yield return Click(Labeled(Text.TextPlace));

            // The order.
            yield return Click(Labeled(Text.AllTexts));
            yield return Frames(3);
            yield return Click(Icon2(UiKit.Down));
            yield return Frames(2);
            Check(Pen.Now == 1 && Pen.IsText && _sign.Fields[2].Kind == StoredField.Rectangle, "a text can go below a field: " + Pen.Now);
            yield return Look("17 the text is below");
            E.Undo();
            yield return Frames(2);
            Check(Pen.Now == 2, "and undo brings it on top again: " + Pen.Now);
            yield return Click(Labeled(Text.AllTexts));
        }

        /// <summary>One of the small buttons on the chosen line of the list.</summary>
        private UIButton Icon2(string sprite)
        {
            UIButton found = null;
            foreach (UIButton b in Root.GetComponentsInChildren<UIButton>())
                if (b.isVisible && (b.normalFgSprite == sprite || Find<UISlicedSprite>(b, delegate(UISlicedSprite s) { return s.spriteName == sprite; }) != null)) found = b;
            return found;
        }

        // Other fonts, and signs that are not on the keyboard

        private IEnumerator FontsAndSigns()
        {
            Pen.Choose(2);
            Pen.SetStyle(Lettering.Normal);
            Pen.Write("Gate 12");
            Pen.Wrote();
            yield return Click(Labeled(Text.FontName));
            System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
            while (!S.Drawing.Fonts.IsReady && time.ElapsedMilliseconds < 20000) yield return null;
            Note("The computer has " + Installed.All.Count + " fonts in " + Installed.Files + " files. They were found in " + Installed.Took + " ms.");
            yield return Frames(3);
            UITextField search = Find<UITextField>(Root, delegate(UITextField f) { return f != Words; });
            search.Focus();
            yield return Type("imp");
            yield return Frames(10);
            yield return Look("20 a search for a font");
            UIButton impact = Find<UIButton>(Root, delegate(UIButton b) { return b.text == "Impact"; });
            Check(impact != null, "Impact is among the fonts of Windows");
            if (impact != null)
            {
                Rect was = Pen.Box;
                yield return Click(impact);
                yield return Frames(3);
                Check(Pen.FontName == "Impact" && Now.Font == "Impact" && Pen.Box.height == was.height && Pen.Box.width < was.width, "the text gets the font: " + Pen.FontName);
            }
            yield return Click(Labeled(Text.FontName));
            yield return Frames(3);

            yield return Click(Labeled(Text.Signs));
            yield return Frames(12);
            UIPanel area = (UIPanel)typeof(Canvas).GetField("_area", Hidden).GetValue(Sheets);
            UITextureSprite row = Find<UITextureSprite>(Root, delegate(UITextureSprite t) { return t.parent != area; });
            Check(row != null, "there is a table of signs");
            UIComponent table = row.parent;
            yield return Point(table, 0.5f / 12f, 0.5f / 6f);
            yield return Frames(2);
            Check(Says(Text.SignHelp), "the panel tells what a click on a sign does");
            yield return See("21 signs", "with the signs folded out");
            yield return Click(table, 0.5f / 12f, 0.5f / 6f);
            yield return Frames(3);
            Check(Now.Text == "Gate 12\u2708" && Words.hasFocus && S.Panel.Letter == 8, "a click puts a plane at the end of the text: " + Now.Text.Length + " " + S.Panel.Letter);
            yield return Click(table, 1.5f / 12f, 0.5f / 6f);
            yield return Frames(3);
            Check(Now.Text == "Gate 12\u2708\U0001F68C" && S.Panel.Letter == 10, "and the next one a bus after it: " + Now.Text.Length + " " + S.Panel.Letter);
            yield return Type("!");
            Check(Now.Text == "Gate 12\u2708\U0001F68C!", "the player can write on after it");
            yield return Look("21 a plane and a bus");
            yield return Key(KeyCode.Backspace);
            yield return Key(KeyCode.Backspace);
            yield return Frames(3);
            Check(Now.Text == "Gate 12\u2708" && Words.text == Now.Text && S.Panel.Letter == 8, "the bus is deleted as one letter: " + Now.Text.Length + " " + S.Panel.Letter);
            Words.SelectAll();
            yield return Frames(2);
            yield return Click(Choice(Text.SignKinds[1]));
            yield return Frames(12);
            yield return Look("21 arrows");
            yield return Click(table, 1.5f / 12f, 0.5f / 6f);
            yield return Frames(3);
            Check(Now.Text == "\u2192", "a sign takes the place of what is marked: " + Now.Text.Length);
            yield return Wheel(-1f);
            yield return Frames(12);
            yield return Click(Labeled(Text.Signs));
            yield return Frames(3);
            while (E.CanUndo != null && Now != null && Now.Text != "Gate 12") E.Undo();
            Pen.Choose(2);
            yield return Frames(3);
        }

        // A font that the player has made

        private IEnumerator OwnFont()
        {
            // Letters of 40 pixels: a straight one, and two that lean away from each other.
            Directory.CreateDirectory(Library.FontFiles);
            string file = Path.Combine(Library.FontFiles, "Shapes.pofont");
            File.WriteAllLines(file, new string[] { "name = Shapes", "normal = shapes", "spaceWidth = 10", "defaultSpacing = 3", "charSize = 40", "characters = 48;41;56" });
            Texture2D picture = new Texture2D(124, 40, TextureFormat.ARGB32, false);
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 124; x++)
                {
                    int c = x / 42, at = x % 42, in1 = c == 0 ? 0 : (c == 1 ? y : 30 - y) / 2;
                    picture.SetPixel(x, y, new Color(0f, 0f, 0f, y <= 30 && at >= in1 && at < 34 - in1 ? 1f : 0f));
                }
            File.WriteAllBytes(Path.Combine(Library.FontFiles, "shapes.png"), picture.EncodeToPNG());
            S.LookForPictures();
            yield return Frames(3);
            E.Choose(_sign);
            Pen.Choose(2);
            yield return Frames(3);
            yield return Click(Labeled(Text.FontName));
            yield return Frames(3);
            Check(Labeled(Text.FitLetters) == null, "the letters of Arial cannot be changed");
            Pen.SetFont("Shapes");
            Pen.Write("HAVAH");
            Pen.Wrote();
            yield return Frames(3);
            Check(S.Drawing.Fonts.Has("Shapes") && Labeled(Text.FitLetters) != null, "there is a button for a font of the player's own");
            float wide = Pen.Box.width;
            yield return PointAway();
            yield return See("22 a font of my own", "with a button for its letters");
            yield return Click(Labeled(Text.FitLetters));
            yield return Frames(3);
            string[] lines = File.ReadAllLines(file);
            Check(PictureFont.PairsIn(lines) >= 2 && lines[0] == "name = Shapes", "the distances are in the file: " + PictureFont.PairsIn(lines) + " in " + lines.Length + " lines");
            Check(E.Main == _sign && Now != null && Now.Text == "HAVAH" && Pen.Box.width < wide * 0.93f, "and the text is shorter at once: " + Pen.Box.width + " after " + wide);
            Check(Says(string.Format(Text.LettersFit, PictureFont.PairsIn(lines))), "the panel tells how many");
            yield return Look("22 its letters fit");
            yield return Click(Labeled(Text.FitLetters));
            yield return Frames(3);
            Check(Window != null && Button(Text.FitYes) != null, "the next time it asks first, because the player can have changed them");
            yield return Click(Button(Text.Cancel));
            yield return Frames(3);
            Check(File.ReadAllLines(file).Length == lines.Length, "and leaves them alone when the answer is no");
            Pen.SetFont(CS1ProceduralObjects.Fonts.Usual);
            Pen.Write("Gate 12");
            Pen.Wrote();
            yield return Click(Labeled(Text.FontName));
            GivePictures();
            yield return Frames(3);
        }

        // Several things

        private IEnumerator Many()
        {
            StoredObject[] signs = new StoredObject[3];
            signs[0] = _sign;
            for (int i = 1; i < 3; i++)
            {
                E.Choose(signs[i - 1]);
                S.Copy();
                signs[i] = E.Main;
            }
            E.Choose(signs);
            Look(Middle + new Vector3(3f, 6f, -12f), Middle + new Vector3(3f, 1.5f, 0f));
            yield return Frames(3);
            Pen.Choose(2);
            yield return PointAway();
            Check(Labeled(Text.Writings[1]) != null && !Pen.OnAll, "with several signs the player can choose whether all are changed");
            Pen.Write("Gate 13");
            Pen.Wrote();
            Check(signs[2].Fields[2].Text == "Gate 13" && signs[0].Fields[2].Text != "Gate 13", "usually only the last one is");
            yield return Click(Labeled(Text.Writings[1]));
            yield return Frames(2);
            Pen.Write("Exit");
            Pen.Wrote();
            Check(Pen.OnAll && Array.TrueForAll(signs, delegate(StoredObject o) { return o.Fields[2].Text == "Exit"; }), "but it can be all of them");
            yield return See("18 three signs", "with three signs chosen");
            E.Undo();
            Check(signs[2].Fields[2].Text == "Gate 13" && signs[0].Fields[2].Text != "Exit", "undo takes that back on all of them");
            Check(Pen.OnAll, "and the next change is still for all of them");
            E.Choose(signs[0], signs[1]);
            Check(!Pen.OnAll, "but not when others are chosen");
            E.Choose(signs);
            Check(!Pen.OnAll, "also not when they are chosen again");
            Pen.Choose(Sheet.Nothing);
            yield return Frames(3);
            yield return Click(Labeled(Text.SameText));
            yield return Frames(2);
            Check(Array.TrueForAll(signs, delegate(StoredObject o) { return o.Fields.Count == 3 && o.Fields[2].Text == "Gate 13"; }), "everything on one sign can be put on the others");

            // From one thing to another.
            E.Choose(signs[0]);
            Pen.Choose(2);
            yield return Frames(3);
            yield return Hold(KeyCode.LeftControl, KeyCode.C);
            S.Make(Kind.Wall);
            StoredObject wall = E.Main;
            S.Panel.Show(Page.Text);
            yield return Frames(3);
            Check(wall.Fields == null && Labeled(Text.PasteText) != null, "nothing is written on a new wall");
            yield return Look("19 a wall with nothing on it");
            float high = Pen.Pixel.y;
            yield return Hold(KeyCode.LeftControl, KeyCode.V);
            Check(wall.Fields != null && wall.Fields.Count == 1 && Pen.IsText && Now.Text == "Gate 13", "the copied text goes on the wall: " + Said(Now));
            float tall = Sheet.Box(signs[0].Fields[2], Pen.Font).height * 1.5f / S.Drawing.SheetOf(signs[0]).y, here = Pen.Box.height * Pen.Pixel.y;
            Check(Mathf.Abs(tall - here) < 0.03f, "it is as large there as it was: " + here + " and not " + tall);
            Check(Says(Text.PictureRepeats), "the panel tells that the picture repeats on the wall");
            yield return See("20 the text repeats on a wall", "with a text on a wall");
            yield return Click(Labeled(Text.ShowOnce));
            yield return Frames(3);
            Check(wall.FixedPicture && !Says(Text.PictureRepeats), "one click shows it once");
            yield return Look("21 the text is there once");
            E.Undo();
            E.Choose(wall);
            S.Delete();
            yield return Frames(2);
            E.Choose(signs[1], signs[2]);
            S.Delete();
            yield return Frames(2);
        }

        // On other pictures

        private IEnumerator OtherPictures(Packages.Thing pot)
        {
            Look(Middle + new Vector3(0f, 3.5f, -6f), Middle + new Vector3(0f, 1.5f, 0f));
            // A picture under the text of a sign.
            E.Choose(_sign);
            S.Panel.Show(Page.Picture);
            yield return Frames(5);
            float tall = Sheet.Box(_sign.Fields[2], Pen.Font).height * 1.5f / S.Drawing.SheetOf(_sign).y;
            string name = Library.Index.Pictures[3].Name;
            bool gone = false;
            E.Do(Text.StepPicture, delegate(StoredObject o) { gone = Pen.PutPicture(o, name); });
            E.End();
            yield return Frames(3);
            float now = Sheet.Box(_sign.Fields[_sign.Fields.Count - 1], Pen.Font).height * 1.5f / S.Drawing.SheetOf(_sign).y;
            Check(gone && _sign.Fields.Count == 2 && _sign.Picture == name, "the field that hid the whole picture goes when the player chooses a picture");
            Check(Mathf.Abs(tall - now) < 0.03f, "the text stays as large as it was: " + now + " and not " + tall);
            S.Panel.Show(Page.Text);
            yield return PointAway();
            yield return Look("22 a picture under the text");
            E.Undo();

            // A prop from the Workshop, with a picture of its own.
            Asset asset = S.Drawing.Catalog.Find(pot.Name, false);
            E.Put(Text.StepMake, new StoredObject[] { Standing.Make(asset, Middle, Quaternion.identity, 1f, Color.white) }, null);
            StoredObject tub = E.Main;
            Look(Middle + new Vector3(0f, 2f, -3.5f), Middle + new Vector3(0f, 0.4f, 0f));
            yield return Frames(4);
            Check(Labeled(Text.NewText) != null && !Says(Text.CannotWrite), "something can be written on a prop too");
            yield return Click(Labeled(Text.NewText));
            yield return Frames(3);
            yield return Type("Roses");
            Check(tub.Fields != null && Now != null && Now.Text == "Roses", "a text on a prop: " + Said(Now));
            Check(Handles.Field, "it is where the player sees it");
            // The other half of the soil shows the same picture the other way around.
            Rect half = S.Side, box = Pen.Box;
            Check(half.height < Pen.Picture.y * 0.6f && box.xMin >= half.xMin && box.yMin >= half.yMin && box.xMax <= half.xMax && box.yMax <= half.yMax, "it stays on its own half when it gets longer: " + box + " in " + half);
            Vector3[] frame = Handles.FieldCorners;
            Check(Vector3.Dot(Vector3.Cross(frame[1] - frame[0], frame[3] - frame[0]), Vector3.up) > 0f, "and on the half where it can be read");
            yield return PointAway();
            yield return See("23 a text on a prop", "with a text on a prop");
            // An empty text does not stay.
            yield return Key(KeyCode.A, EventModifiers.Control);
            yield return Key(KeyCode.Delete);
            Check(Now != null && Now.Text == "", "all of it is gone");
            yield return Key(KeyCode.Escape);
            yield return Frames(2);
            Check(tub.Fields == null || tub.Fields.Count == 0, "a text with nothing in it goes away");
            E.Choose(tub);
            S.Delete();
            yield return Frames(2);
        }

        // The city

        private IEnumerator Saved()
        {
            E.Choose(_sign);
            Look(Middle + new Vector3(0f, 3.5f, -6f), Middle + new Vector3(0f, 1.5f, 0f));
            Pen.Choose(2);
            yield return Frames(3);
            Pen.Write("Byt\u00E5rn \u00D8 \u20AC 5");
            Pen.Wrote();
            yield return Frames(2);
            byte[] before = Record.WriteObjects(City.Record.Objects);
            yield return Save();
            yield return Leave();
            yield return Open(_stored, LoadMode.LoadGame, "Small town");
            GivePictures();
            byte[] after = Record.WriteObjects(City.Record.Objects);
            Check(Same(before, after), "the texts are the same when the city is opened again: " + before.Length + " and " + after.Length);
            S.Toggle();
            _sign = City.Record.Objects[0];
            E.Choose(_sign);
            S.Panel.Show(Page.Text);
            yield return PointAway();
            Check(_sign.Fields[2].Text == "Byt\u00E5rn \u00D8 \u20AC 5", "Danish letters and signs too: " + Said(_sign.Fields[2]));
            yield return Look("24 opened again");
        }

        // How long it takes

        private IEnumerator Quick()
        {
            E.Choose(_sign);
            Pen.Choose(_sign.Fields.Count - 1);
            yield return PointAway();
            yield return Frames(5);
            System.Diagnostics.Stopwatch time = new System.Diagnostics.Stopwatch();
            double most = 0, all = 0;
            const int letters = 40;
            for (int i = 0; i < letters; i++)
            {
                string words = "Gate " + i;
                time.Reset();
                time.Start();
                Pen.Write(words);
                time.Stop();
                all += time.Elapsed.TotalMilliseconds;
                if (i > 0) most = Math.Max(most, time.Elapsed.TotalMilliseconds);
                yield return null;
            }
            Note("A letter in the text of the sign takes " + (all / letters).ToString("0.0") + " ms, and " + most.ToString("0.0") + " ms at most. The picture has " + Pen.Picture + " pixels.");
            Check(all / letters < 16.0, "the text follows the keys without delay");
            Vector2 at = Pen.Box.center;
            Pen.Take(Sheet.Whole, at, false);
            all = most = 0;
            for (int i = 0; i < letters; i++)
            {
                time.Reset();
                time.Start();
                Pen.Drag(at + new Vector2(i * 3f, i), Vector2.zero, false);
                time.Stop();
                all += time.Elapsed.TotalMilliseconds;
                if (i > 0) most = Math.Max(most, time.Elapsed.TotalMilliseconds);
                yield return null;
            }
            Pen.Drop();
            Note("Dragging it one step takes " + (all / letters).ToString("0.0") + " ms, and " + most.ToString("0.0") + " ms at most.");
            Check(all / letters < 16.0, "and it follows the mouse");
            time.Reset();
            time.Start();
            E.Choose(new StoredObject[0]);
            time.Stop();
            yield return Frames(3);
            Note("The finished picture takes " + time.Elapsed.TotalMilliseconds.ToString("0.0") + " ms when something else is chosen.");

            // Nothing new in a frame while the player looks at it.
            E.Choose(_sign);
            Pen.Choose(_sign.Fields.Count - 1);
            yield return PointAway();
            yield return Quiet();
            Action frame = (Action)Delegate.CreateDelegate(typeof(Action), Mod, typeof(Controller).GetMethod("LateUpdate", Hidden));
            S.Panel.Write(2);
            yield return Frames(3);
            Check(S.Panel.Letter == 2, "the player writes: " + S.Panel.Letter);
            float bytes = Costs(frame);
            Check(bytes < 28f, "a frame while the player writes makes no more new memory than the cursor of the box needs: " + bytes + " bytes");
            S.Panel.StopWriting();
            yield return Frames(3);
            bytes = Costs(frame);
            Check(bytes == 0f, "a frame with the page open makes no new memory: " + bytes + " bytes");
            if (bytes == 0f) yield break;
            Note("The picture " + Costs(Sheets.Tick) + ", the panel " + Costs(S.Panel.Tick) + ", where the text is in the city " + Costs((Action)Delegate.CreateDelegate(typeof(Action), S, typeof(Studio).GetMethod("MeasureText", Hidden)))
                + ", all of the hand " + Costs((Action)Delegate.CreateDelegate(typeof(Action), S, typeof(Studio).GetMethod("Tick", Hidden | BindingFlags.Public))) + ", the box of the text " + Costs(delegate { Rect r = Pen.Box; }));
        }
    }
}
