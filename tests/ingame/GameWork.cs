using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using ColossalFramework;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// The part of the test that does what a player does. It watches what moves by itself, opens the panel, makes a wall with a text on it, and takes
    /// hold of props and a building of the game. All of it is undone at the end.
    /// </summary>
    public sealed partial class GameRun
    {
        /// <summary>A trip there and back with its rests takes the elevators in the old cities twelve seconds.</summary>
        private const float Trip = 14f;
        private const int Sides = 16;
        /// <summary>How many of those that are out of sight from the best side are looked at one by one.</summary>
        private const int MostAlone = 6;
        /// <summary>The game changes its props on a thread of its own, in seconds.</summary>
        private const float Patience = 8f;
        private const int MostSteps = 40;

        private Studio Panels { get { return _controller.Studio; } }

        private IEnumerator Work()
        {
            Line("");
            yield return Try("What moves by itself", Moving());
            if (_controller.Drawing == null || Panels == null) { Problem("Nothing can be changed in this city."); yield break; }
            _before = Stored();
            yield return ShowInterface();
            yield return Try("The panel", Pages());
            yield return Try("Making something", Making());
            yield return Try("A prop of the game", TakeProp());
            yield return Try("A building of the game", CopyBuilding());
            yield return Try("The game's own shapes", GameProps());
            TakeBack();
        }

        /// <summary>Undoes all that the test has done, also when it is ended before time.</summary>
        private void TakeBack()
        {
            byte[] before = _before;
            _before = null;
            if (before == null || Controller.Current != _controller) return;
            if (Panels == null || _controller.Drawing == null) { Problem("The panel has gone."); return; }
            // What the player did before the test stays done.
            for (int i = 0; i < MostSteps && Panels.Editor != null && Panels.Editor.CanUndo != null && !Same(before, Stored()); i++) Panels.Undo();
            if (Panels.IsOpen) _controller.Toggle();
            if (Same(before, Stored())) Line("Everything was undone, and the objects are as they were."); else Problem("The objects are not as they were before the test.");
        }

        /// <summary>One part of it. When something goes wrong in it, the next one still comes.</summary>
        private IEnumerator Try(string what, IEnumerator part)
        {
            int errors = _errors.Count;
            yield return Each(part, delegate(Exception e) { Problem(what + ": " + e); });
            if (_errors.Count > errors) Problem(what + " gives " + (_errors.Count - errors) + " errors in the log.");
        }

        /// <summary>How the city keeps the objects. This is also what it takes to write and read all of them.</summary>
        private byte[] Stored()
        {
            Stopwatch time = Stopwatch.StartNew();
            byte[] all = Record.WriteObjects(City.Record.Objects);
            if (_told) return all;
            _told = true;
            long write = time.ElapsedMilliseconds;
            time.Reset();
            time.Start();
            Record.ReadObjects(all, new List<string>());
            Line("Writing all objects takes " + write + " ms, and reading them " + time.ElapsedMilliseconds + " ms. They fill " + Number(all.Length / 1048576f) + " MB.");
            return all;
        }

        private bool _told;
        /// <summary>How the objects were stored before the test touched them. Null when there is nothing to undo.</summary>
        private byte[] _before;

        private static bool Same(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>The game's own windows are there again. The camera still stays where the test puts it.</summary>
        private IEnumerator ShowInterface()
        {
            if (_eye == null) yield break;
            if (_shield != null) _shield.Lower();
            _shield = null;
            // The camera is what shows and hides the interface.
            _eye.enabled = true;
            ToolsModifierControl.SetTool<DefaultTool>();
            yield return Frames(5);
            _eye.enabled = false;
        }

        /// <summary>Saves what is on the screen, and the panel in full size.</summary>
        private IEnumerator Photo(string name)
        {
            Shot shot = null;
            yield return Take(delegate(Shot s) { shot = s; });
            _shots.Save(shot, name);
            UIComponent panel = UIView.Find(Panel.RootName);
            if (panel != null && panel.isVisible)
            {
                float pixels = shot.Full.width / UIView.GetAView().GetScreenResolution().x;
                Vector3 at = panel.absolutePosition;
                _shots.SavePart(shot, new Rect(at.x * pixels, shot.Full.height - (at.y + panel.height) * pixels, panel.width * pixels, panel.height * pixels), name + ", the panel");
            }
            shot.Forget();
        }

        private Asset Find(StoredObject o) { return o.Position == null || o.Rotation == null ? null : _controller.Drawing.AssetOf(o); }

        // What moves by itself

        /// <summary>
        /// Looks at the place where most of them stand together, from the side where most of the movement can be seen. The city stands still
        /// meanwhile, and only our own things go on.
        /// </summary>
        private IEnumerator FindSide(List<StoredObject> moving)
        {
            Drawing d = _controller.Drawing;
            StoredObject middle = null;
            int most = 0;
            foreach (StoredObject o in moving)
            {
                Vector3 place = Views.Position(o);
                int near = moving.FindAll(delegate(StoredObject other) { return (Views.Position(other) - place).sqrMagnitude < 40f * 40f; }).Count;
                if (near <= most) continue;
                most = near;
                middle = o;
            }
            Vector3 at = Views.Position(middle) + Vector3.up * 2f;
            View best = null;
            float changes = -1f;
            for (int i = 0; i < Sides; i++)
            {
                Vector3 from = at + Quaternion.Euler(0f, i * 45f + 20f, 0f) * new Vector3(0f, i < Sides / 2 ? 2f : 13f, -19f);
                from.y = Mathf.Max(from.y, Height(from) + 2f);
                View view = new View { Name = "moving", From = from, At = at };
                Look(view);
                yield return Frames(20);
                Shot one = null, two = null;
                yield return Take(delegate(Shot s) { one = s; });
                d.Run(Trip * 0.43f, false, null);
                yield return Frames(3);
                yield return Take(delegate(Shot s) { two = s; });
                float change = Shots.Change(one.Small, two.Small);
                one.Forget();
                two.Forget();
                if (change <= changes) continue;
                changes = change;
                best = view;
            }
            Look(best);
        }

        /// <summary>Lets the city's time go on, and sees whether everything moves that should.</summary>
        private IEnumerator Moving()
        {
            Drawing d = _controller.Drawing;
            List<StoredObject> all = City.Record.Objects.FindAll(d.Moves);
            if (all.Count == 0) { Line("Nothing in this city moves by itself."); yield break; }
            Set(Show.Ours, false);
            yield return FindSide(all);
            SimulationManager city = Singleton<SimulationManager>.instance;
            float[] far = new float[all.Count];
            bool[] moved = new bool[all.Count];
            float time = 0f, last = Time.realtimeSinceStartup;
            int taken = 0;
            city.SimulationPaused = false;
            // Pictures take their time, and the city goes on meanwhile.
            while (time < Trip && Time.realtimeSinceStartup < last + 3f * Trip)
            {
                Follow(all, far, moved);
                if (time >= taken * 2.5f && taken < 5) yield return Photo("20 what moves, " + ++taken);
                yield return null;
                time += city.m_simulationTimeDelta;
            }
            // What is out of sight stands still, because nobody can see it.
            for (int i = 0, looks = 0; i < all.Count && looks < MostAlone; i++)
            {
                if (moved[i]) continue;
                looks++;
                Vector3 at = Views.Position(all[i]) + Vector3.up * 2f, from = at + new Vector3(0f, 13f, -19f);
                from.y = Mathf.Max(from.y, Height(from) + 2f);
                Look(new View { Name = "moving", From = from, At = at });
                last = Time.realtimeSinceStartup;
                for (float until = time + Trip; !moved[i] && time < until && Time.realtimeSinceStartup < last + 3f * Trip; time += city.m_simulationTimeDelta)
                {
                    yield return null;
                    Follow(all, far, moved);
                }
            }
            city.SimulationPaused = true;
            int went = 0;
            float farthest = 0f;
            for (int i = 0; i < all.Count; i++) { if (moved[i]) went++; farthest = Mathf.Max(farthest, far[i]); }
            Line("Move by themselves: " + all.Count + " objects. In " + Number(time) + " seconds of the city's time " + went + " of them have moved, at most " + Number(farthest) + " m.");
            if (went == 0) Problem("Nothing moves.");
        }

        /// <summary>Notes how far they are from where they are stored. What turns around itself stays in its place, and has moved too.</summary>
        private void Follow(List<StoredObject> all, float[] far, bool[] moved)
        {
            for (int i = 0; i < all.Count; i++)
            {
                Vector3 at;
                Quaternion turn;
                _controller.Drawing.Find(all[i], out at, out turn);
                float[] r = all[i].Rotation;
                far[i] = Mathf.Max(far[i], (at - Views.Position(all[i])).magnitude);
                moved[i] |= far[i] > 0.05f || Quaternion.Angle(turn, new Quaternion(r[0], r[1], r[2], r[3])) > 1f;
            }
        }

        // The panel

        private IEnumerator Pages()
        {
            Drawing d = _controller.Drawing;
            StoredObject sign = null, any = null;
            List<StoredObject> near = new List<StoredObject>();
            foreach (StoredObject o in City.Record.Objects)
            {
                if (Find(o) == null || o.Layer != 0) continue;
                any = any ?? o;
                if (sign == null && o.Fields != null && o.Fields.Exists(delegate(StoredField f) { return f.Kind == StoredField.Letters && !string.IsNullOrEmpty(f.Text); })) sign = o;
            }
            sign = sign ?? any;
            if (sign == null) yield break;
            Look(Views.InFront("sign", sign, Find));
            yield return Measure(15, 60);
            float closed = _frame;
            Stopwatch time = Stopwatch.StartNew();
            _controller.Toggle();
            long opened = time.ElapsedMilliseconds;
            yield return null;
            if (Panels == null || !Panels.IsOpen) { Problem("The panel does not open."); yield break; }
            for (float until = Time.realtimeSinceStartup + 30f; !Library.IsReady && Time.realtimeSinceStartup < until;) yield return null;
            // The small pictures are made on another thread.
            yield return Wait(2f);
            yield return Photo("21 panel, first page");
            Panels.Editor.Choose(sign);
            yield return Frames(3);
            yield return Measure(15, 60);
            float open = _frame;
            foreach (Page page in new Page[] { Page.Move, Page.Turn, Page.Size, Page.Picture, Page.Color, Page.Text, Page.More })
            {
                Panels.Panel.Show(page);
                // The first time, each small picture is made from the whole one.
                yield return Wait(page == Page.Picture ? 6f : 0.5f);
                yield return Photo("22 panel, " + page);
            }
            foreach (StoredObject o in City.Record.Objects) if (near.Count < 200 && Find(o) != null && o.Layer == 0 && (Views.Position(o) - Views.Position(sign)).sqrMagnitude < 2500f) near.Add(o);
            Panels.Editor.Choose(near);
            yield return Frames(3);
            if (near.Count > 1) Panels.Panel.Show(Page.Chosen);
            yield return Wait(0.5f);
            yield return Photo("23 panel, " + near.Count + " chosen");
            Panels.Editor.Choose();
            Line("The panel opened in " + opened + " ms. A whole frame takes " + Number(open) + " ms while it is open and " + Number(closed) + " ms while it is closed. It has " + Api.Pictures.Length + " pictures to choose from.");
        }

        private IEnumerator Making()
        {
            int before = City.Record.Objects.Count;
            Panels.Make(Kind.Wall);
            yield return Frames(3);
            StoredObject wall = Panels.Editor.Main;
            if (wall == null || City.Record.Objects.Count != before + 1) { Problem("A wall cannot be made."); yield break; }
            string[] pictures = Api.Pictures;
            if (pictures.Length > 0) Api.SetPicture(wall.Id, pictures[0]);
            Look(Views.InFront("wall", wall, Find));
            Panels.Panel.Show(Page.Text);
            yield return Frames(3);
            Panels.NewText();
            Panels.Pen.Write("Gate 12 \u00C6\u00D8\u00C5");
            Panels.Pen.Wrote();
            yield return Wait(1f);
            yield return Photo("24 a wall with a picture and a text");
            Panels.Panel.Show(Page.Move);
            yield return Frames(3);
            Panels.Copy();
            yield return Wait(0.5f);
            yield return Photo("25 a copy of it");
            int made = City.Record.Objects.Count - before;
            Line("Made a wall with " + (pictures.Length > 0 ? "the picture \"" + pictures[0] + "\"" : "no picture") + " and a text, and a copy of it.");
            if (made != 2 || wall.Fields == null || wall.Fields.Count == 0) Problem("There should be two walls with a text, and there are " + made + " new objects.");
        }

        // What belongs to the game

        /// <summary>The nearest one that an object can be made from.</summary>
        private Standing Nearest(bool building)
        {
            if (building ? !Singleton<BuildingManager>.exists : !Singleton<PropManager>.exists) return null;
            Vector3 from = _view != null ? _view.At : _place;
            List<KeyValuePair<float, ushort>> all = new List<KeyValuePair<float, ushort>>();
            if (building)
            {
                Building[] b = Singleton<BuildingManager>.instance.m_buildings.m_buffer;
                for (int i = 1; i < b.Length; i++) if ((b[i].m_flags & (Building.Flags.Created | Building.Flags.Deleted | Building.Flags.Untouchable)) == Building.Flags.Created && b[i].m_parentBuilding == 0) all.Add(new KeyValuePair<float, ushort>((b[i].m_position - from).sqrMagnitude, (ushort)i));
            }
            else
            {
                PropInstance[] p = Singleton<PropManager>.instance.m_props.m_buffer;
                for (int i = 1; i < p.Length; i++) if (IsThere(p[i])) all.Add(new KeyValuePair<float, ushort>((p[i].Position - from).sqrMagnitude, (ushort)i));
            }
            all.Sort(delegate(KeyValuePair<float, ushort> a, KeyValuePair<float, ushort> b) { return a.Key.CompareTo(b.Key); });
            for (int i = 0; i < all.Count && i < 500; i++)
            {
                Standing s = building ? Standing.Whole(all[i].Value) : Standing.Prop(all[i].Value);
                if (s != null && !s.Shines && Panels.BoxOf(s) != null) return s;
            }
            return null;
        }

        private static bool IsThere(PropInstance p) { return ((PropInstance.Flags)p.m_flags & (PropInstance.Flags.Created | PropInstance.Flags.Deleted)) == PropInstance.Flags.Created; }

        /// <summary>How many of the same prop stand at the same place, whichever numbers they have. Somebody can have put two there.</summary>
        private static int Count(Standing s)
        {
            int n = 0;
            foreach (PropInstance p in Singleton<PropManager>.instance.m_props.m_buffer)
                if (IsThere(p) && (p.Position - s.At).sqrMagnitude < 0.01f && p.Info != null && p.Info.name == s.AssetName) n++;
            return n;
        }

        private IEnumerator Until(Func<bool> done)
        {
            for (float until = Time.realtimeSinceStartup + Patience; !done() && Time.realtimeSinceStartup < until;) yield return null;
        }

        /// <summary>So close that it can be seen, with something around it.</summary>
        private void LookAt(Standing s)
        {
            Handles.Box b = Panels.BoxOf(s).Value;
            Vector3 from = b.Middle + new Vector3(0.6f, 0.5f, -0.8f) * (5f + 2.5f * b.Half.magnitude);
            from.y = Mathf.Max(from.y, Height(from) + 2f);
            Look(new View { Name = "of the game", From = from, At = b.Middle });
        }

        /// <summary>Moves a prop of the game. An object takes its place, and after an undo the prop is back.</summary>
        private IEnumerator TakeProp()
        {
            Standing prop = Nearest(false);
            if (prop == null) { Line("There is no prop of the game to try."); yield break; }
            LookAt(prop);
            int before = City.Record.Objects.Count, there = Count(prop);
            if (!Panels.Invite(prop, false)) { Problem(prop.AssetName + " cannot be chosen."); yield break; }
            Panels.Panel.Show(Page.Move);
            yield return Wait(1f);
            yield return Photo("26 a prop of the game, chosen");
            if (there == 0 || Count(prop) != there || City.Record.Objects.Count != before) Problem("The city is changed before the player has changed anything.");
            Panels.Editor.Carry("Test", Vector3.up * 2f, Quaternion.identity, prop.At);
            Panels.Editor.End();
            yield return Until(delegate { return Count(prop) < there; });
            bool left = Count(prop) == there - 1;
            yield return Wait(0.5f);
            yield return Photo("27 the same prop, two meters higher");
            Panels.Undo();
            yield return Until(delegate { return Count(prop) == there; });
            bool back = Count(prop) == there;
            Line("The prop " + prop.AssetName + " was moved up and put back.");
            if (!left) Problem("The prop has not left the city, so it could be seen twice.");
            if (!back) Problem("The prop has not come back.");
            if (City.Record.Objects.Count != before) Problem("Its object is still there.");
        }

        /// <summary>Puts a copy of a building beside it. The building itself stays as it is.</summary>
        private IEnumerator CopyBuilding()
        {
            Standing house = Nearest(true);
            if (house == null) { Line("There is no building of the game to try."); yield break; }
            LookAt(house);
            int before = City.Record.Objects.Count;
            if (!Panels.Invite(house, false)) { Problem(house.AssetName + " cannot be chosen."); yield break; }
            yield return Wait(1f);
            yield return Photo("28 a building of the game, chosen");
            Panels.FreeCopy();
            yield return Wait(1f);
            yield return Photo("29 a copy beside it");
            Line("The building " + house.AssetName + " was copied. The copy is " + (City.Record.Objects.Count - before) + " objects.");
            if (City.Record.Objects.Count == before) Problem("There is no copy of the building.");
        }
    }
}
