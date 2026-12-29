using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>What the game's shaders are told about one thing alone: which windows of a house are lit, and where the water is for a boat.</summary>
    public sealed partial class Drawing
    {
        /// <summary>
        /// The game's shaders for boats put them on the water, wherever they are stored. They also make the lower side wet and let it go with the
        /// waves, so boats of ours keep them. Each is told that the water reaches up to just where it stands.
        /// </summary>
        private sealed class Boat
        {
            public Shown Of;
            public Renderer Renderer;
            public Transform At;
            public float High, Deep;
        }

        /// <summary>With this much water below them the waves are far less than a millimeter. With less, the shader divides by nothing. In meters.</summary>
        private const float Still = 0.9f;
        /// <summary>What a white picture says to a shader that puts a height together from two of its colors.</summary>
        private const float White = 0.996094f + 0.003891f;
        /// <summary>How far above or below the water something can be and still go with the waves, in meters.</summary>
        private const float OnWater = 1f;

        private readonly List<Boat> _boats = new List<Boat>();
        private int _boatNow;
        private MaterialPropertyBlock _told;

        /// <summary>How high the water is at a place in the city, or the ground where there is none. As long as nobody can tell, boats lie still.</summary>
        public Func<Vector3, float> WaterAt { get; set; }

        /// <summary>
        /// Which windows of a building are lit, when that is, and in what color. The game's shader takes it all from the place that the building has
        /// on a map of colors for the views with information. That map begins again after each whole number, so all of these are its first place,
        /// which has no color of its own, and still no two buildings beside each other light the same windows.
        /// </summary>
        /// <param name="id">The number of the object.</param>
        public static Vector4 Windows(int id)
        {
            uint spread = (uint)id * 2654435761u;
            return new Vector4((spread >> 24) % 100 + 0.5f / 512f, (spread >> 16 & 255) % 100 + 0.5f / 256f, 1f, 0f);
        }

        /// <param name="r">It has to stand in its place.</param>
        private void Tell(Piece piece, Shown s, Renderer r)
        {
            if (s.Asset.Floats)
            {
                Boat b = piece.Boat = new Boat { Of = s, Renderer = r, At = r.transform };
                _boats.Add(b);
                Tell(b, DepthOf(b));
            }
            // How far the wings of a wind turbine have come is said in the same number, and all of them go together.
            else if (s.Asset.Building && !s.Asset.Spins)
            {
                if (_told == null) _told = new MaterialPropertyBlock();
                _told.Clear();
                _told.SetVector("_ObjectIndex", Windows(s.Object.Id));
                r.SetPropertyBlock(_told);
            }
        }

        private void Tell(Boat b, float deep)
        {
            b.High = b.At.position.y;
            b.Deep = deep;
            if (_told == null) _told = new MaterialPropertyBlock();
            _told.Clear();
            if (b.Of.Asset.Building && !b.Of.Asset.Spins) _told.SetVector("_ObjectIndex", Windows(b.Of.Object.Id));
            // Two maps of heights with one place each.
            _told.SetTexture("_HeightMap", Texture2D.whiteTexture);
            _told.SetTexture("_WaterHeightMap", Texture2D.whiteTexture);
            _told.SetVector("_SurfaceMapping", Vector4.zero);
            _told.SetVector("_HeightMapping", new Vector4(1f, b.High - deep, 1f, 0f));
            _told.SetVector("_WaterHeightMapping", new Vector4(1f, b.High / White, 1f, 0f));
            b.Renderer.SetPropertyBlock(_told);
        }

        /// <summary>How deep the water is below a boat. The waves are higher where it is deep.</summary>
        private float DepthOf(Boat b)
        {
            if (!b.Of.Object.Follows || b.Of.Ride != null || GroundAt == null || WaterAt == null || b.At.up.y < Slope.Upright) return Still;
            Vector3 at = b.At.position;
            float water = WaterAt(at);
            return Math.Abs(at.y - water) > OnWater ? Still : Math.Max(Still, water - GroundAt(at));
        }

        /// <summary>Has to be called when the hand has taken something along, or something has moved by itself.</summary>
        private void Sail() { foreach (Boat b in _boats) Sail(b); }

        /// <param name="b">Can be null.</param>
        private void Sail(Boat b) { if (b != null && b.At.position.y != b.High) Tell(b, b.Deep); }

        /// <summary>Looks at the water below one of the boats. After some frames all have had their turn.</summary>
        private void WatchWater()
        {
            if (_boats.Count == 0) return;
            Boat b = _boats[_boatNow = (_boatNow + 1) % _boats.Count];
            float deep = DepthOf(b);
            if (Math.Abs(deep - b.Deep) > b.Deep * 0.02f) Tell(b, deep);
        }
    }
}
