using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>Finds where something of the game stops a line, so an object can be put there: on a roof, a road or a prop.</summary>
    public sealed partial class Finder
    {
        /// <summary>Props that leave the city because they are being dragged. The simulation takes a moment for that.</summary>
        private IList<Standing> _dragged;
        /// <summary>What a copy is being dragged away from. It stays in the city.</summary>
        private IList<Standing> _source;
        /// <summary>Only what a decal can be painted on counts.</summary>
        private bool _painted;

        /// <summary>How far away the line meets something that things can stand on, in meters.</summary>
        /// <param name="far">Where the line ends. It is also the answer when there is nothing before that.</param>
        /// <param name="dragged">What does not count, or null.</param>
        /// <param name="source">The same for what is not dragged itself. It can also be a building.</param>
        /// <param name="painted">Whether it is for a decal. Roofs and most props do not stop that.</param>
        public float Stops(Ray line, float far, IList<Standing> dragged, IList<Standing> source, bool painted)
        {
            _dragged = dragged;
            _source = source;
            _painted = painted;
            _from = line.origin;
            _way = line.direction;
            _end = far;
            _solid = _beside = _flat = new Best();
            _house = 0;
            if (Singleton<PropManager>.exists) LookAtProps();
            if (_solid.Number != 0) far = Mathf.Min(far, _solid.At);
            if (_flat.Number != 0) far = Mathf.Min(far, _flat.At);
            if (!painted && Singleton<BuildingManager>.exists) far = Roof(line, far);
            return Singleton<NetManager>.exists ? Road(line, far) : far;
        }

        /// <summary>The corners close to a line, of the prop and the building that stopped it last.</summary>
        /// <param name="at">Where the line has met something, or null.</param>
        /// <param name="wide">How far beside the line a corner can be, for each meter that it is away.</param>
        public void Corners(Ray line, Vector3? at, float wide, List<Vector3> found)
        {
            ushort number = _solid.Number != 0 ? _solid.Number : _flat.Number != 0 ? _flat.Number : _beside.Number;
            if (number != 0 && Singleton<PropManager>.exists)
            {
                PropInstance p = Singleton<PropManager>.instance.m_props.m_buffer[number];
                if (p.Info != null)
                {
                    Vector3 place = Standing.Seen(p.Position, p.Info.m_requireWaterMap, p.Info.m_requireHeightMap);
                    Quaternion facing = Quaternion.AngleAxis(-p.Angle * Mathf.Rad2Deg, Vector3.up);
                    float scale = Standing.ScaleOf(number, p.Info);
                    Form f = ShapeOf(p.Info).Form;
                    Drawing.Corners(Follows(p.Info) ? Here(number, f, place, facing, scale).Form : f, place, facing, scale, line, at, wide, found);
                }
            }
            if (_house == 0 || !Singleton<BuildingManager>.exists) return;
            Building b = Singleton<BuildingManager>.instance.m_buildings.m_buffer[_house];
            Asset asset = b.Info == null ? null : _catalog.Find(b.Info.name, true);
            if (asset == null || asset.Form == null) return;
            Vector3 middle;
            Quaternion turn;
            Standing.PlaceOf(b.Info, ref b, out middle, out turn);
            Drawing.Corners(Whole(_house, b.Info, asset, middle, turn), middle, turn, 1f, line, at, wide, found);
        }

        /// <summary>The finer shape of a building where it stands.</summary>
        private Form Whole(ushort number, BuildingInfo info, Asset asset, Vector3 middle, Quaternion turn)
        {
            return Follows(info) ? Here(Fine + number, asset.Form, middle, turn, 1f).Form : Drawing.Solid(asset);
        }

        /// <summary>How high the ground is at a place, or the road that lies there. A bridge high above it does not count.</summary>
        public static float GroundAt(Vector3 place)
        {
            const float over = 2f;
            float ground = Ground.Height(place);
            if (!Singleton<NetManager>.exists) return ground;
            float far = Road(new Ray(place + Vector3.up * over, Vector3.down), 2f * over);
            return far < 2f * over ? Mathf.Max(ground, place.y + over - far) : ground;
        }

        private float Roof(Ray line, float far)
        {
            float rough = far;
            ushort number = House(line, ref rough);
            if (number == 0) return far;
            Building b = Singleton<BuildingManager>.instance.m_buildings.m_buffer[number];
            Asset asset = _catalog.Find(b.Info.name, true);
            if (asset == null || asset.Form == null) return rough;
            Vector3 middle;
            Quaternion turn;
            Standing.PlaceOf(b.Info, ref b, out middle, out turn);
            Quaternion back = Quaternion.Inverse(turn);
            float hit = Drawing.Hit(Whole(number, b.Info, asset, middle, turn), back * (line.origin - middle), back * line.direction);
            if (hit < far) return hit;
            // The line goes past the finer shape, for example through a gap. The house can also have parts with a shape of their own.
            return b.Info.m_subMeshes != null && b.Info.m_subMeshes.Length > 0 ? rough : far;
        }

        private static float Road(Ray line, float far)
        {
            NetManager nets = Singleton<NetManager>.instance;
            Vector3 hit;
            ushort node, number;
            if (!nets.RayCast(null, new Segment3(line.origin, line.GetPoint(far)), 0f, false, ItemClass.Service.None, ItemClass.Service.None, ItemClass.SubService.None, ItemClass.SubService.None, ItemClass.Layer.Default, ItemClass.Layer.None, NetNode.Flags.All, NetSegment.Flags.None, out hit, out node, out number) || number == 0) return far;
            NetSegment road = nets.m_segments.m_buffer[number];
            NetInfo info = road.Info;
            // Nothing can stand on a wire.
            if (info.m_netAI.IsUnderground() || info.m_class.m_service == ItemClass.Service.Electricity || line.direction.y > -0.001f) return far;
            float at = Vector3.Distance(line.origin, hit);
            for (int i = 0; i < 4; i++)
            {
                // The road goes up and down, so the place on it is only known when the height is, and the other way around.
                Vector3 p = line.GetPoint(at), middle = road.GetClosestPosition(p);
                float beside = new Vector2(p.x - middle.x, p.z - middle.z).magnitude;
                if (beside > info.m_halfWidth) return far;
                float height = middle.y + (beside < info.m_halfWidth - info.m_pavementWidth ? info.m_surfaceLevel : 0f);
                at = (height - line.origin.y) / line.direction.y;
                if (at <= 0f) return far;
            }
            return Mathf.Min(at, far);
        }
    }
}
