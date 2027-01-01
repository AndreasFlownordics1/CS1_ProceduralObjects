using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>What moves by itself: where it is at any time, and how that is stored.</summary>
    internal static class MovementTests
    {
        public static void Run(string cities)
        {
            Elevators(Path.Combine(cities, "Haneda29.objects.bin"));
            Ways();
            Turns();
            GoesAlong();
            Words();
            Kinds();
        }

        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        private static StoredObject Thing(Vector3 at, Quaternion turn)
        {
            return new StoredObject { Id = 7, Asset = "a", Kind = StoredObject.Prop, Position = new float[] { at.x, at.y, at.z }, Rotation = new float[] { turn.x, turn.y, turn.z, turn.w }, Modules = new List<StoredModule>() };
        }

        private static Vector3 At(StoredObject o) { return new Vector3(o.Position[0], o.Position[1], o.Position[2]); }

        /// <summary>Where a place on the object is on the map at a time.</summary>
        private static Vector3 On(StoredObject o, Vector3 place, double time)
        {
            Vector3 move;
            Quaternion turn;
            Movement.Of(o).At(time, out move, out turn);
            return At(o) + Movement.Facing(o.Rotation) * (move + turn * place);
        }

        private static bool Near(Vector3 a, Vector3 b, float far) { return (a - b).magnitude <= far; }

        /// <summary>The old mod has stored where the cabins were, and how far into their round. The two have to fit together.</summary>
        private static void Elevators(string file)
        {
            if (!File.Exists(file)) return;
            int found = 0, fits = 0;
            List<StoredObject> all = Record.ReadObjects(File.ReadAllBytes(file), new List<string>());
            foreach (StoredObject o in all)
            {
                Movement m = Movement.Of(o);
                if (m == null) continue;
                found++;
                // It put them in their places before it moved its clock on, and a frame took 0.08 seconds.
                if (Near(On(o, Vector3.zero, -0.08), At(o), 0.004f) && m.Round == 12f && m.Curve == 1 && !m.Group && Near(m.B - m.A, new Vector3(0f, 6.4461f, 0f), 0.001f)) fits++;
            }
            Check(found == 29 && fits == 29, "the 29 cabins of Haneda29 are where the old mod left them: " + fits + " of " + found);
            byte[] again = Record.WriteObjects(all);
            foreach (StoredObject o in all) if (Movement.Of(o) != null) o.Position = new float[] { o.Position[0] + 10f, o.Position[1], o.Position[2] };
            Record.WriteObjects(all);
            foreach (StoredObject o in all) if (Movement.Of(o) != null) o.Position = new float[] { o.Position[0] - 10f, o.Position[1], o.Position[2] };
            Check(again.Length == Record.WriteObjects(all).Length, "their data is as long as before when they are back again");
        }

        private static void Ways()
        {
            StoredObject o = Thing(new Vector3(100f, 60f, -30f), Quaternion.identity);
            Check(Movement.Of(o) == null, "nothing moves until somebody wants it");
            Movement.Put(o, new Movement { B = new Vector3(0f, 6f, 0f), There = 2f, Back = 4f, RestA = 1f, RestB = 3f, Curve = Movement.Even });
            float[][] times = { new float[] { 0f, 0f }, new float[] { 0.99f, 0f }, new float[] { 2f, 3f }, new float[] { 3f, 6f }, new float[] { 5.9f, 6f }, new float[] { 8f, 3f }, new float[] { 10f, 0f }, new float[] { 12f, 3f }, new float[] { -2f, 3f } };
            foreach (float[] t in times) Check(Near(On(o, Vector3.zero, t[0]), At(o) + new Vector3(0f, t[1], 0f), 0.001f), "after " + t[0] + " s it is " + t[1] + " m up: " + On(o, Vector3.zero, t[0]));
            Movement m = Movement.Of(o);
            Check(m.Round == 10f && m.Progress(m.Leaves(0)) < 0.001f && m.Progress(m.Leaves(0) + 0.1) > 0.01f && m.Progress(m.Leaves(1)) > 0.999f && m.Progress(m.Leaves(1) + 0.1) < 0.99f, "it can be shown from where it leaves");
            foreach (int curve in new int[] { 0, 1, 2 })
            {
                bool up = true;
                for (int i = 1; i <= 100; i++) up &= Movement.Ease(i / 100f, curve) > Movement.Ease((i - 1) / 100f, curve);
                Check(up && Math.Abs(Movement.Ease(0f, curve)) < 1e-6f && Math.Abs(Movement.Ease(1f, curve) - 1f) < 1e-6f, "curve " + curve + " goes from end to end");
            }
            Check(Movement.Ease(0.1f, 2) < 0.05f && Math.Abs(Movement.Ease(0.5f, 2) - 0.5f) < 0.001f, "the soft one begins slowly");
            Movement.Put(o, new Movement { B = Vector3.up, There = 0f, Back = 0f });
            Check(On(o, Vector3.zero, 3.0) == At(o), "without any time it stands still");
            Movement.Put(o, new Movement { B = Vector3.up, There = 0f, Back = 0f, RestA = 1f, RestB = 1f });
            Check(On(o, Vector3.zero, 0.5) == At(o) && On(o, Vector3.zero, 1.5) == At(o) + Vector3.up, "it can jump");
        }

        private static void Turns()
        {
            StoredObject o = Thing(new Vector3(100f, 60f, -30f), Quaternion.identity);
            Movement.Put(o, new Movement { Turns = true, There = 8f, Around = new Vector3(1f, 0f, 0f) });
            Movement m = Movement.Of(o);
            Check(m.IsRound && m.Round == 8f && Near(On(o, new Vector3(1f, 5f, 0f), 3.3), At(o) + new Vector3(1f, 5f, 0f), 0.0001f), "what is on the line stays");
            // Seen from above it goes the way of the clock, as everything does that turns by more than 0 degrees here.
            Check(Near(On(o, new Vector3(1f, 0f, 2f), 2.0), At(o) + new Vector3(3f, 0f, 0f), 0.0001f) && Near(On(o, new Vector3(1f, 0f, 2f), 8.0), At(o) + new Vector3(1f, 0f, 2f), 0.0001f), "a quarter of the time is a quarter of a turn: " + (On(o, new Vector3(1f, 0f, 2f), 2.0) - At(o)));
            Movement back = m.Copy();
            back.Degrees = -360f;
            Movement.Put(o, back);
            Check(Near(On(o, new Vector3(1f, 0f, 2f), 2.0), At(o) + new Vector3(-1f, 0f, 0f), 0.0001f), "it can go the other way around");
            Movement.Put(o, new Movement { Turns = true, Degrees = 90f, There = 2f, Back = 2f, RestA = 1f, RestB = 1f, Curve = Movement.Even });
            Check(!Movement.Of(o).IsRound && Near(On(o, Vector3.forward, 3.5), At(o) + Vector3.right, 0.0001f) && Near(On(o, Vector3.forward, 6.0), At(o) + Vector3.forward, 0.0001f), "a gate opens and closes");
        }

        /// <summary>Whoever moves an object does not have to know that it moves by itself.</summary>
        private static void GoesAlong()
        {
            Quaternion first = Movement.About(new Vector3(0.2f, 1f, 0.1f), 40f), turn = Movement.About(new Vector3(0.3f, 1f, -0.4f), 77f);
            foreach (bool turns in new bool[] { false, true })
            {
                StoredObject o = Thing(new Vector3(600f, 80f, -200f), first);
                Movement.Put(o, new Movement { Turns = turns, A = new Vector3(0.5f, 0f, 1f), B = new Vector3(2f, 6f, -3f), Around = new Vector3(1f, 2f, 3f), Axis = new Vector3(0f, 0.6f, 0.8f), Degrees = 200f, RestA = 1f });
                Vector3 was = At(o), at = On(o, new Vector3(1f, 1f, 1f), 2.7);
                o.Position = new float[] { 610f, 85f, -190f };
                Quaternion q = turn * first;
                o.Rotation = new float[] { q.x, q.y, q.z, q.w };
                Check(Near(On(o, new Vector3(1f, 1f, 1f), 2.7), At(o) + turn * (at - was), 0.001f), "its way is moved and turned with it, " + turns);
                StoredObject read = Record.ReadObjects(Record.WriteObjects(new StoredObject[] { o }), new List<string>())[0];
                Check(Near(On(read, new Vector3(1f, 1f, 1f), 2.7), On(o, new Vector3(1f, 1f, 1f), 2.7), 0.002f), "and it is saved like that, " + turns);
                StoredObject other = Thing(new Vector3(590f, 70f, -180f), Movement.About(new Vector3(1f, 1f, 1f), 130f));
                Movement given = Movement.Of(o).Given(o, other);
                Movement.Put(other, given);
                Vector3 on = Movement.Undo(Movement.Facing(other.Rotation)) * (At(o) + Movement.Facing(o.Rotation) * new Vector3(1f, 1f, 1f) - At(other));
                Check(Near(On(other, on, 2.7) - (At(other) + Movement.Facing(other.Rotation) * on), On(o, new Vector3(1f, 1f, 1f), 2.7) - (At(o) + Movement.Facing(o.Rotation) * new Vector3(1f, 1f, 1f)), 0.002f), "another one can take over its way, " + turns);
                StoredObject large = o.Copy();
                Movement.Put(large, Movement.Of(o).Grown(3f));
                Check(Near(On(large, new Vector3(3f, 3f, 3f), 2.7) - At(large), 3f * (On(o, new Vector3(1f, 1f, 1f), 2.7) - At(o)), 0.003f), "its way grows with it, " + turns);

                // A mirror across the object's own left and right.
                StoredObject straight = Thing(Vector3.zero, Quaternion.identity), mirror = straight.Copy();
                Movement.Put(straight, Movement.Of(o));
                Movement.Put(mirror, Movement.Of(o).Mirrored());
                Vector3 a = On(straight, new Vector3(1f, 2f, 3f), 2.7), b = On(mirror, new Vector3(-1f, 2f, 3f), 2.7);
                Check(Near(new Vector3(-a.x, a.y, a.z), b, 0.001f), "its way can be mirrored, " + turns + ": " + a + " " + b);
            }
        }

        private static void Words()
        {
            string[] names = { "TypeID", "enabled", "pointA", "pointB", "speedCurve", "groupFollows", "timer", "animDurationAB", "animDurationBA", "restingTimePointA", "restingTimePointB" };
            StoredObject o = Thing(new Vector3(577.7285f, 253.0925f, 101.187f), Quaternion.identity);
            string[] words = { "BackAndForthModule", "True", "(577.7285, 247.2734, 101.187)", "(577.7285, 253.7195, 101.187)", "1", "False", "5.399633", "3", "3", "3", "3" };
            o.Modules.Add(new StoredModule { Names = new string[] { "TypeID", "x" }, Values = new string[] { "Other", "(1, 2, 3)" } });
            o.Modules.Add(new StoredModule { Names = names, Values = words, Position = o.Position, Rotation = o.Rotation });
            Movement m = Movement.Of(o);
            Check(m != null && m.On && !m.Turns && Near(m.A, new Vector3(0f, -5.8191f, 0f), 0.0001f) && m.Begins == 5.399633f && ReferenceEquals(Movement.Saved(o), o.Modules), "what the old mod has stored is read, and saved as it is");
            o.Position = new float[] { 577.7285f, 263.0925f, 101.187f };
            List<StoredModule> saved = Movement.Saved(o);
            Check(saved[0] == o.Modules[0] && saved[1].Values[2] == "(5777285E-4, 2572734E-4, 101187E-3)" && saved[1].Values[6] == "5.399633" && string.Join(" ", saved[1].Names) == string.Join(" ", names), "after a move only the places are new: " + string.Join(" ", saved[1].Values));
            Check(ReferenceEquals(o.Modules[1].Values, words), "and what is in the object is left alone");
            Movement slow = m.Copy();
            slow.There = 4.5f;
            Movement.Put(o, slow);
            Check(o.Modules[1].Values[7] == "45E-1" && o.Modules[1].Values[8] == "3" && o.Modules.Count == 2 && Movement.Of(o).There == 4.5f, "a number can be changed");

            StoredObject own = Thing(new Vector3(1f, 2f, 3f), Quaternion.identity);
            Movement.Put(own, new Movement { B = new Vector3(0f, 5f, 0f), RestA = 1f, RestB = 2f });
            Check(string.Join(" ", own.Modules[0].Names) == string.Join(" ", names) && string.Join(" ", own.Modules[0].Values) == "BackAndForthModule True (1, 2, 3) (1, 7, 3) 2 False 0 3 3 1 2", "ours is stored in the same words: " + string.Join(" ", own.Modules[0].Values));

            // What cannot be read stands still, and is saved as it is.
            foreach (int bad in new int[] { 2, 3, 6, 7 })
            {
                string[] wrong = (string[])words.Clone();
                wrong[bad] = bad < 4 ? "(1, 2)" : "soon";
                StoredObject w = Thing(Vector3.zero, Quaternion.identity);
                w.Modules.Add(new StoredModule { Names = names, Values = wrong });
                w.Position = new float[] { 9f, 9f, 9f };
                Check(Movement.Of(w) == null && ReferenceEquals(Movement.Saved(w), w.Modules), "\"" + wrong[bad] + "\" is not understood, and stays");
            }
            StoredObject comma = Thing(Vector3.zero, Quaternion.identity);
            string[] danish = (string[])words.Clone();
            danish[2] = "(1,5, 2,25, -3)";
            danish[6] = "0,5";
            comma.Modules.Add(new StoredModule { Names = names, Values = danish });
            Check(Movement.Of(comma) != null && Movement.Of(comma).A == new Vector3(1.5f, 2.25f, -3f) && Movement.Of(comma).Begins == 0.5f, "numbers with a comma are read too");
            StoredObject nothing = Thing(Vector3.zero, Quaternion.identity);
            nothing.Modules = null;
            Check(Movement.Of(nothing) == null && Movement.Saved(nothing) == null, "an object from before there was any of this stands still");
            Movement.Stop(nothing);
            Movement.Put(nothing, new Movement());
            Check(nothing.Modules.Count == 1, "and can be moved");
        }

        private static void Kinds()
        {
            StoredObject o = Thing(Vector3.zero, Quaternion.identity);
            List<StoredModule> before = o.Modules;
            Movement way = new Movement { B = Vector3.up }, turn = new Movement { Turns = true, There = 9f };
            Movement.Put(o, way);
            Movement.Put(o, turn);
            Check(before.Count == 0 && o.Modules.Count == 2 && Movement.Of(o).Turns && !Movement.Of(o, false).On && Movement.Of(o, false).B == Vector3.up, "it moves in one way at a time, and the other is remembered");
            List<StoredModule> now = o.Modules;
            Movement.Put(o, Movement.Of(o));
            Check(ReferenceEquals(now, o.Modules), "the same again is no change");
            Movement.Stop(o);
            Check(Movement.Of(o) == null && Movement.Of(o, true).There == 9f && o.Modules.Count == 2 && o.Modules[1].Values[1] == "False", "it can stand still, and is still remembered");
            Movement again = Movement.Of(o, false).Copy();
            again.On = true;
            Movement.Put(o, again);
            Check(!Movement.Of(o).Turns && o.Modules.Count == 2, "and it can go on");
        }
    }
}
