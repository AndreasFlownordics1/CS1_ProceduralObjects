using System.Collections.Generic;
using ColossalFramework;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1ProceduralObjects
{
    // Needs the game

    /// <summary>
    /// Finds the building that a line meets. The game itself only looks inside the lot of a building, and many from the Workshop reach far beyond
    /// that. The player means what can be seen.
    /// </summary>
    public sealed partial class Finder
    {
        /// <summary>Outside its lot a building is only found when its place is no farther from the line than this, in meters.</summary>
        private const float WidestHouse = 200f;
        /// <summary>The shape of a building can lie a little beside its place, when its lot has another size than the building was made for.</summary>
        private const float Beside = 40f;
        private const Building.Flags Known = Building.Flags.Created | Building.Flags.Deleted | Building.Flags.Hidden | Building.Flags.Collapsed;

        private readonly Dictionary<BuildingInfo, Shape> _houses = new Dictionary<BuildingInfo, Shape>();
        /// <summary>The nearest building so far.</summary>
        private ushort _house;
        private float _houseAt;

        /// <summary>The number of the building that the line meets first, or 0. Its lot counts too.</summary>
        /// <param name="far">Where the line ends, in meters. Afterwards it is how far away the building is, when there is one.</param>
        private ushort House(Ray line, ref float far)
        {
            BuildingManager all = Singleton<BuildingManager>.instance;
            Vector3 at;
            if (!all.RayCast(new Segment3(line.origin, line.GetPoint(far)), ItemClass.Service.None, ItemClass.SubService.None, ItemClass.Layer.None, Building.Flags.None, out at, out _house)) _house = 0;
            // Then only what is found below counts. The game cannot be asked to look past one of its buildings.
            if (Has(_source, _house, true)) _house = 0;
            _houseAt = _house == 0 ? far : Vector3.Distance(line.origin, at);
            Building[] houses = all.m_buildings.m_buffer;
            ushort[] squares = all.m_buildingGrid;
            Along(WidestHouse, delegate(int square)
            {
                int count = 0;
                for (ushort b = squares[square]; b != 0 && ++count < 65536; b = houses[b].m_nextGridBuilding) LookAt(b, ref houses[b]);
            });
            if (_house != 0) far = _houseAt;
            return _house;
        }

        private void LookAt(ushort number, ref Building b)
        {
            if ((b.m_flags & Known) != Building.Flags.Created || Has(_source, number, true)) return;
            BuildingInfo info = b.Info;
            Shape shape = info == null ? null : RoughOf(info);
            if (shape == null) return;
            Vector3 to = Standing.Seen(b.m_position, info.m_requireWaterMap, info.m_requireHeightMap) - _from;
            float along = Vector3.Dot(to, _way), reach = (Follows(info) ? shape.Reach * Steep : shape.Reach) + Beside;
            if (along < -reach || along - reach > _houseAt || to.sqrMagnitude - along * along > reach * reach) return;
            Vector3 middle;
            Quaternion turn;
            Standing.PlaceOf(info, ref b, out middle, out turn);
            Quaternion back = Quaternion.Inverse(turn);
            Vector3 from = back * (_from - middle), way = back * _way;
            if (Follows(info)) shape = Here(Rough + number, shape.Form, middle, turn, 1f);
            if (Enters(shape.Box, from, way) > _houseAt) return;
            float hit = Drawing.Hit(shape.Form, from, way);
            if (hit >= _houseAt) return;
            _house = number;
            _houseAt = hit;
        }

        /// <summary>The shape that the game shows from far away, or null when there is none. It is always at hand, and the finer one has to be read first.</summary>
        private Shape RoughOf(BuildingInfo info)
        {
            Shape s;
            if (_houses.TryGetValue(info, out s)) return s;
            RenderGroup.MeshData rough = info.m_lodMeshData;
            if (rough != null && rough.m_triangles != null && rough.m_vertices != null && rough.m_vertices.Length > 0)
            {
                Vector3 low = rough.m_vertices[0], high = low;
                foreach (Vector3 p in rough.m_vertices)
                {
                    low = Vector3.Min(low, p);
                    high = Vector3.Max(high, p);
                }
                s = new Shape { Form = new Form { Points = rough.m_vertices, Triangles = rough.m_triangles }, Reach = Vector3.Max(high, -low).magnitude };
                s.Box.SetMinMax(low, high);
            }
            return _houses[info] = s;
        }
    }
}
