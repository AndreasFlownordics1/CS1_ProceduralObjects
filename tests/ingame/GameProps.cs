using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using ColossalFramework;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// Unity does not tell the shape of most of the game's own props, so ours reads it from the game's files. This part counts how many of them it
    /// finds. Then it hangs some in the air, drawn by us from those numbers and by Unity with the shape it has itself, and makes them larger.
    /// </summary>
    public sealed partial class GameRun
    {
        private const int Samples = 24, SamplesInRow = 6;
        /// <summary>In meters.</summary>
        private const float SmallestSample = 0.8f, LargestSample = 5f, SampleRoom = 6f;
        /// <summary>Nothing that is closer to the middle of them than this can be higher, in meters. The camera is that far away too.</summary>
        private const float SampleSide = 35f;
        /// <summary>A house of the game whose middle is farther away than this does not reach them, in meters.</summary>
        private const float HouseSide = 300f;

        /// <summary>The samples with the game's own shapes. They are only drawn while they are compared.</summary>
        private OldWay _few;

        private IEnumerator GameProps()
        {
            GameShapes files = GameShapes.Running;
            if (files == null || !files.Wait(true)) { Problem("The shapes in the game's files cannot be read."); yield break; }
            List<PropInfo> fit = new List<PropInfo>();
            List<string> lacking = new List<string>();
            int game = 0, closed = 0, others = 0;
            Stopwatch time = new Stopwatch();
            for (int i = 0, all = PrefabCollection<PropInfo>.LoadedCount(); i < all; i++)
            {
                PropInfo p = PrefabCollection<PropInfo>.GetLoaded((uint)i);
                Mesh mesh = p == null ? null : p.m_mesh;
                if (mesh == null) continue;
                if (!p.m_isCustomContent) game++;
                if (mesh.isReadable) continue;
                if (p.m_isCustomContent) { others++; continue; }
                closed++;
                time.Start();
                Form f = files.Of(mesh.name, mesh.vertexCount, mesh.bounds);
                time.Stop();
                if (f == null || f.Triangles.Length != mesh.GetIndexCount(0)) lacking.Add(p.name + " (" + mesh.name + (f == null ? ")" : ", has another number of triangles)"));
                else if (IsSample(p, mesh)) fit.Add(p);
                if (closed % 100 == 0) yield return null;
            }
            Line("The game has " + game + " props of its own. Unity does not tell the shape of " + closed + " of them. " + (closed - lacking.Count) + " of those are in the game's files, and all were read in " + time.ElapsedMilliseconds + " ms. "
                + others + " from the Workshop have a closed shape.");
            if (lacking.Count > 0) Line("  Not in the files: " + string.Join(", ", lacking.ToArray()));
            if (closed > 0 && lacking.Count == closed) Problem("None of these shapes is in the game's files.");
            if (fit.Count > 0) yield return Hang(fit);
            _assets.Rest();
        }

        private static bool IsSample(PropInfo p, Mesh mesh)
        {
            Vector3 size = mesh.bounds.size;
            float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            string shader = p.m_material == null ? "" : p.m_material.shader.name;
            return largest >= SmallestSample && largest <= LargestSample && (shader == "Custom/Props/Prop/Default" || shader == "Custom/Props/Prop/Fence");
        }

        /// <summary>
        /// High enough above everything around it. The game knows how high the ground is and roughly how high its own houses are, but not how high an
        /// airport is that is made of objects of ours.
        /// </summary>
        private Vector3 Free(Vector3 at)
        {
            float high = 0f;
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++) high = Mathf.Max(high, Height(at + new Vector3(x * 15f, 0f, z * 15f)));
            foreach (StoredObject o in City.Record.Objects) if (Find(o) != null) high = Mathf.Max(high, Top(Panels.BoxOf(o), at));
            if (Singleton<BuildingManager>.exists)
            {
                Building[] houses = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                for (int i = 1; i < houses.Length; i++)
                {
                    if ((houses[i].m_flags & (Building.Flags.Created | Building.Flags.Deleted)) != Building.Flags.Created || (houses[i].m_position - at).sqrMagnitude > HouseSide * HouseSide) continue;
                    BuildingInfo info = houses[i].Info;
                    if (info == null || info.m_mesh == null) continue;
                    Vector3 place;
                    Quaternion turn;
                    houses[i].CalculateMeshPosition(out place, out turn);
                    Bounds own = info.m_mesh.bounds;
                    high = Mathf.Max(high, Top(new Handles.Box { Middle = place + turn * own.center, Half = own.extents, Turn = turn }, at));
                }
            }
            return new Vector3(at.x, high + 15f, at.z);
        }

        /// <summary>How high something reaches, or nothing when it is not near the place.</summary>
        private static float Top(Handles.Box box, Vector3 at)
        {
            Bounds all = new Bounds(box.Middle, Vector3.zero);
            for (int i = 0; i < 8; i++) all.Encapsulate(box.Corner(i));
            Vector3 off = all.center - at;
            return Mathf.Abs(off.x) < all.extents.x + SampleSide && Mathf.Abs(off.z) < all.extents.z + SampleSide ? all.max.y : 0f;
        }

        private IEnumerator Hang(List<PropInfo> fit)
        {
            // Nothing of the panel should be in the way.
            if (Panels.IsOpen) _controller.Toggle();
            int before = City.Record.Objects.Count, many = Mathf.Min(Samples, fit.Count), rows = (many + SamplesInRow - 1) / SamplesInRow;
            Vector3 middle = Free(_view != null ? _view.At : _place);
            List<StoredObject> made = new List<StoredObject>();
            List<string> names = new List<string>();
            _few = new OldWay(_assets, _pictures);
            for (int i = 0; i < many; i++)
            {
                Asset asset = _assets.Find(fit[i * fit.Count / many].name, false);
                if (asset == null || asset.Form == null) continue;
                Vector3 at = middle + new Vector3((i % SamplesInRow - (SamplesInRow - 1) / 2f) * SampleRoom, 0f, (i / SamplesInRow - (rows - 1) / 2f) * SampleRoom);
                StoredObject o = Standing.Make(asset, at, Quaternion.Euler(0f, 25f * i, 0f), 1f, Standing.ColorOf(asset));
                made.Add(o);
                names.Add(asset.Name);
                _few.Add(o);
            }
            Look(new View { Name = "shapes", From = middle + new Vector3(0f, 14f, -26f), At = middle });
            Panels.Editor.Put("Test", made, null);
            Panels.Editor.Choose();
            yield return Frames(60);
            Shot ours = null, again = null, none = null, own = null;
            yield return Take(delegate(Shot s) { ours = s; });
            _shots.Save(ours, "30 props of the game, drawn by us");
            _shots.SaveCrop(ours, new Vector2(0.5f, 0.5f), "30 props of the game, drawn by us, in full size");
            Panels.Undo();
            yield return Frames(4);
            yield return Take(delegate(Shot s) { none = s; });
            _few.On = _few.All = true;
            yield return Frames(4);
            yield return Take(delegate(Shot s) { own = s; });
            _few.On = false;
            Panels.Redo();
            yield return Frames(4);
            yield return Take(delegate(Shot s) { again = s; });
            float fills = Shots.Different(ours.Small, none.Small, null), itself = Shots.Different(ours.Small, again.Small, null), different = Shots.Different(own.Small, ours.Small, again.Small);
            Line(made.Count + " of them hang in the air and fill " + Number(fills) + " % of the picture. Drawn by us and with the game's own shape they differ in " + Number(different) + " %, and two pictures of the same in " + Number(itself) + " %.");
            Line("  They are " + string.Join(", ", names.ToArray()));
            if (fills < 1f) Problem("They cannot be seen.");
            if (different > Allowed) Problem("They do not look as they do in the game.");
            if (different > 0.02f)
            {
                _shots.Save(own, "30 props of the game, with its own shapes");
                _shots.SaveDifference(ours, own, "30 props of the game, what differs");
            }
            foreach (Shot s in new Shot[] { ours, none, own, again }) s.Forget();

            _controller.Toggle();
            List<StoredObject> now = City.Record.Objects.GetRange(before, City.Record.Objects.Count - before);
            Panels.Editor.Choose(now);
            Panels.Panel.Show(Page.Size);
            yield return Frames(3);
            Panels.Grow(1.5f);
            Panels.Editor.End();
            yield return Wait(0.5f);
            yield return Photo("31 the same, one and a half times as large");
            int larger = now.FindAll(delegate(StoredObject o) { return o.Points != null; }).Count;
            Line("  " + larger + " of them were made larger.");
            if (larger != made.Count || now.Count != made.Count) Problem("Not all of them could be made larger.");
        }
    }
}
