using System.Collections.Generic;

namespace CS1ProceduralObjects
{
    /// <summary>
    /// One object as the city remembers it, in the old mod's own terms and with nothing left out. What is shown is worked out from this, never
    /// the other way around. An object that cannot be shown, or only in part, is therefore still saved as it was. An array in here may belong
    /// to several objects, so it is replaced and never changed.
    /// </summary>
    public sealed class StoredObject
    {
        public const string Prop = "PROP", Building = "BUILDING";
        /// <summary>What <see cref="Form"/> can be. The first one is from before the old mod knew the difference.</summary>
        public const byte OldForm = 0, AssetForm = 1, OwnForm = 2;
        /// <summary>What <see cref="Group"/> is in the object that the others in its group point to.</summary>
        public const int Root = -1;

        public int Id;
        /// <summary>The prop or building it was made from, and which of the two that is.</summary>
        public string Asset, Kind;
        /// <summary>Only counts with <see cref="HasPicture"/>.</summary>
        public string Picture;
        public bool HasPicture;
        /// <summary>How many meters a picture covers on the cube and the square. 0 stands for 8.</summary>
        public int Tiling;
        /// <summary>The picture stays as it lies on the cube or the square when a corner is moved.</summary>
        public bool FixedPicture;

        public byte Form;
        /// <summary>The corner points of an object with a form of its own: x, y and z of each in turn. Otherwise null.</summary>
        public float[] Points;
        /// <summary>The points are multiplied by it, unless it is 0. The old mod always saves 1.</summary>
        public float Scale;
        public bool Flipped;
        /// <summary>How light falls on a form of its own, by the numbers of the old mod.</summary>
        public int Smoothing;

        /// <summary>
        /// How many times as large as usual a decal paints its picture, along its own x, y and z. Less than 0 is mirrored, and null is as its asset
        /// has it. The old mod cannot do this. It is stored under our own name, and the old mod shows the picture in its usual size.
        /// </summary>
        public float[] Painted;
        /// <summary>
        /// The lit parts of it shine as they do in the game. In the old mod they are always dark, so this too is stored under our own name.
        /// </summary>
        public bool Glow;
        /// <summary>
        /// The ground shapes it as in the game, see <see cref="Slope"/>. The old mod shows it as it is on flat ground, so this too is stored under our
        /// own name.
        /// </summary>
        public bool Follows;

        /// <summary>x, y, z, and x, y, z, w.</summary>
        public float[] Position, Rotation;
        /// <summary>Red, green, blue and alpha. Null is the color of the asset.</summary>
        public float[] Color;
        public float RenderDistance;
        /// <summary>The player has chosen the render distance, so it does not follow the size any more.</summary>
        public bool FixedRenderDistance;
        /// <summary>0 always, 1 at night, 2 by day.</summary>
        public int Visibility;
        public bool NoShadow;
        public uint Layer;
        public bool InGroup;
        /// <summary>The number of the object that leads the group, or <see cref="Root"/>.</summary>
        public int Group;

        /// <summary>What is written on its picture, from the bottom up. Null when there never was anything.</summary>
        public List<StoredField> Fields;
        /// <summary>What other mods have added to the object.</summary>
        public List<StoredModule> Modules;

        /// <summary>A second one with the same in it. Arrays and lists are never changed, so both can have the same ones.</summary>
        public StoredObject Copy() { return (StoredObject)MemberwiseClone(); }

        /// <summary>Makes this one the same as another.</summary>
        public void Take(StoredObject o)
        {
            Id = o.Id; Asset = o.Asset; Kind = o.Kind; Picture = o.Picture; HasPicture = o.HasPicture; Tiling = o.Tiling; FixedPicture = o.FixedPicture;
            Form = o.Form; Points = o.Points; Scale = o.Scale; Flipped = o.Flipped; Smoothing = o.Smoothing; Painted = o.Painted; Glow = o.Glow; Follows = o.Follows;
            Position = o.Position; Rotation = o.Rotation; Color = o.Color; RenderDistance = o.RenderDistance; FixedRenderDistance = o.FixedRenderDistance;
            Visibility = o.Visibility; NoShadow = o.NoShadow; Layer = o.Layer; InGroup = o.InGroup; Group = o.Group; Fields = o.Fields; Modules = o.Modules;
        }

        /// <summary>Whether nothing is different, not even one number.</summary>
        public bool Same(StoredObject o)
        {
            return Id == o.Id && LooksLike(o) && Same(Position, o.Position) && Same(Rotation, o.Rotation) && InGroup == o.InGroup && Group == o.Group && ReferenceEquals(Modules, o.Modules);
        }

        /// <summary>Whether the two would look the same if they stood in the same place, turned the same way.</summary>
        public bool LooksLike(StoredObject o) { return Bears(o) && ReferenceEquals(Fields, o.Fields); }

        /// <summary>Whether they would look the same without the texts and colored fields on them.</summary>
        public bool Bears(StoredObject o)
        {
            return Asset == o.Asset && Kind == o.Kind && Picture == o.Picture && HasPicture == o.HasPicture && Tiling == o.Tiling && FixedPicture == o.FixedPicture
                && Form == o.Form && Same(Points, o.Points) && Scale == o.Scale && Flipped == o.Flipped && Smoothing == o.Smoothing && Same(Painted, o.Painted) && Glow == o.Glow && Follows == o.Follows
                && Same(Color, o.Color) && RenderDistance == o.RenderDistance && FixedRenderDistance == o.FixedRenderDistance
                && Visibility == o.Visibility && NoShadow == o.NoShadow && Layer == o.Layer;
        }

        private static bool Same(float[] a, float[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }
    }

    /// <summary>A text or a colored rectangle on an object's picture. Places and sizes are in pixels of that picture.</summary>
    public sealed class StoredField
    {
        public const byte Letters = 0, Rectangle = 1;

        public byte Kind;
        public string Text, Font;
        public uint Spacing, Size;
        /// <summary>Bold and italic, by Unity's own numbers.</summary>
        public int Style;
        public uint Width, Height, Border;
        /// <summary>Which way it is turned, by the numbers of the old mod.</summary>
        public byte Turn;
        public float X, Y, ScaleX, ScaleY;
        public float[] Color, BorderColor;
        /// <summary>From before there was <see cref="Color"/>. The old mod saves nothing here any more.</summary>
        public float[] OldColor;

        /// <summary>A second one with the same in it. The colors are never changed, so both can have the same ones.</summary>
        public StoredField Copy() { return (StoredField)MemberwiseClone(); }
    }

    /// <summary>Names and values that another mod has stored with an object, in the order it stored them.</summary>
    public sealed class StoredModule
    {
        public string[] Names, Values;
        /// <summary>Where its object stood and how it was turned when this was stored, because there can be places on the map in it.</summary>
        public float[] Position, Rotation;
        /// <summary>What it means, when it is a movement and has been read. See <see cref="CS1ProceduralObjects.Movement.Of(StoredObject)"/>.</summary>
        internal Movement Movement;
        internal bool IsRead;
    }

    public sealed class StoredLayer
    {
        public uint Id;
        public string Name;
        public bool Hidden;
    }
}
