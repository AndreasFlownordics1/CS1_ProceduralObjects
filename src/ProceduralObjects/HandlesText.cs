using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>The frame around the text or colored field that is chosen, where it is on the thing in the city.</summary>
    public sealed partial class Handles
    {
        /// <summary>There is a field to show, and its corners: left and right at the top, then right and left at the bottom.</summary>
        public bool Field;
        public readonly Vector3[] FieldCorners = new Vector3[4];
        /// <summary>The same for the field below the mouse.</summary>
        public bool PointedField;
        public readonly Vector3[] PointedCorners = new Vector3[4];
        /// <summary>Where the next letter goes, while the player writes.</summary>
        public bool Caret;
        public Vector3 CaretFrom, CaretTo;
        /// <summary>The lines that a field lies on while it is dragged.</summary>
        public bool Across, Up;
        public Vector3 AcrossFrom, AcrossTo, UpFrom, UpTo;
        /// <summary>In units of the interface.</summary>
        private const float FieldSquare = 4f, RoomForCorners = 20f, RoomForSides = 48f;
        private readonly Vector2[] _corners = new Vector2[4];

        /// <summary>The place in the city that shows a pixel of a picture.</summary>
        /// <param name="copy">Which copy of the picture, when it is repeated.</param>
        public static Vector3 On(Patch p, Vector2 copy, Vector2 at, Vector2 picture) { return p.To(new Vector2(copy.x + at.x / picture.x, copy.y + 1f - at.y / picture.y)); }

        public static void Lay(Vector3[] corners, Patch p, Vector2 copy, Rect box, Vector2 picture)
        {
            corners[0] = On(p, copy, new Vector2(box.xMin, box.yMin), picture);
            corners[1] = On(p, copy, new Vector2(box.xMax, box.yMin), picture);
            corners[2] = On(p, copy, new Vector2(box.xMax, box.yMax), picture);
            corners[3] = On(p, copy, new Vector2(box.xMin, box.yMax), picture);
        }

        private void DrawFields(Overlay o)
        {
            if (Across) o.Line(AcrossFrom, AcrossTo, BoxWide, UiKit.Accent, true);
            if (Up) o.Line(UpFrom, UpTo, BoxWide, UiKit.Accent, true);
            if (PointedField) Around(o, PointedCorners, UiKit.Light);
            if (!Field) return;
            Around(o, FieldCorners, UiKit.Accent);
            if (Caret) o.Line(CaretFrom, CaretTo, Wide, UiKit.Accent, true);
            for (int i = 0; i < 4; i++)
            {
                if (o.Depth(FieldCorners[i]) <= 0f) return;
                _corners[i] = o.At(FieldCorners[i]);
            }
            float wide = Vector2.Distance(_corners[0], _corners[1]) / Unit(o), high = Vector2.Distance(_corners[0], _corners[3]) / Unit(o);
            if (wide < RoomForCorners || high < RoomForCorners / 2f) return;
            for (int i = 0; i < 4; i++)
            {
                DrawSmall(o, _corners[i]);
                if ((i % 2 == 0 ? wide : high) >= RoomForSides) DrawSmall(o, (_corners[i] + _corners[(i + 1) % 4]) / 2f);
            }
        }

        private static void Around(Overlay o, Vector3[] corners, Color32 color) { for (int i = 0; i < 4; i++) o.Line(corners[i], corners[(i + 1) % 4], BoxWide, color, true); }

        private void DrawSmall(Overlay o, Vector2 at)
        {
            Corners(at, FieldSquare * Unit(o));
            o.Fill(_four, UiKit.Light, true);
        }
    }
}
