using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>Another mod uses the objects through the names that stay the same, also while the player is in the middle of something.</summary>
    public class ApiTest : HandTest
    {
        private const string Pot = "1179245434.Planter (large)_Data", Net = "1368624040.(JP fence) White Net 16m_Data";
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);
        private const int Many = 2000;

        private List<StoredObject> Objects { get { return City.Record.Objects; } }

        protected override IEnumerator Play()
        {
            Longest = 300f;
            Ground.Height = delegate { return Middle.y; };
            GameCity city = GameCity.Under(Screen);
            MakeGround(Middle);
            Dictionary<string, Packages.Thing> things = new Dictionary<string, Packages.Thing>();
            foreach (string from in new string[] { "Coop-Bird", "Haneda29" }) foreach (Packages.Thing t in new Packages(Land, Setup[3] + "/bin/bench/" + from + ".assets.bin").Things) things[t.Name] = t;
            foreach (string name in new string[] { Pot, Net }) city.Prop(name, things[name].Mesh, things[name].Material, false, 1f, 1f);

            Check(!Api.IsReady && Fails<InvalidOperationException>(delegate { Note(Api.All.Length.ToString()); }), "nothing can be done before a city is open");
            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "First town");
            Look(Middle + new Vector3(0f, 7f, -18f), Middle + 1.5f * Vector3.up);
            yield return PointAway();
            Check(Api.IsReady && Api.All.Length == 0 && Api.Chosen.Length == 0 && Api.Version == 2, "it can be used in a city without objects");

            yield return Making();
            yield return Changing();
            yield return Beside();
            yield return InHand();
            yield return Quick();
            yield return Kept();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            Check(!S.IsOpen, "the panel is closed");
            foreach (bool quick in new bool[] { false, true })
            {
                Note(quick ? "With the bridge that Move It uses too" : "Without that bridge, as when the old mod is still on the computer");
                Bridge(quick);
                yield return Mover(quick);
            }
            Bridge(false);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            yield return Wrong();
            yield return Leave();
            Check(!Api.IsReady, "nothing can be done after the city has been closed");
        }

        private static bool Fails<T>(Action act) where T : Exception
        {
            try { act(); }
            catch (T) { return true; }
            return false;
        }

        private static byte[] Now { get { return Record.WriteObjects(City.Record.Objects); } }

        /// <summary>The time in which everything another mod does is one step.</summary>
        private IEnumerator Pause() { return Wait(1.2f); }

        private int _pot, _box, _sign;

        private IEnumerator Making()
        {
            // Without the panel
            _box = Api.Make("Cube", false, Middle + new Vector3(5f, 0f, 2f), Quaternion.Euler(0f, 30f, 0f));
            _pot = Api.Make(Pot, false, Middle + new Vector3(-5f, 0f, -2f), Quaternion.identity);
            Check(Api.Make("nothing", false, Middle, Quaternion.identity) == Api.Nothing && Api.Make(null, true, Middle, Quaternion.identity) == Api.Nothing, "what is not there cannot be made");
            yield return Frames(3);
            Check(Api.All.Length == 2 && Api.Exists(_pot) && Api.Exists(_box) && !Api.Exists(77777), "two objects were made: " + _box + " and " + _pot);
            Check(Api.GetAsset(_pot) == Pot && !Api.IsBuilding(_pot) && Near(Api.GetPosition(_pot), Middle + new Vector3(-5f, 0f, -2f), 0.001f), "the pot stands where it was put");
            Vector3 size = Api.GetSize(_box);
            Check(Near(size, new Vector3(8f, 8f, 8f), 0.01f), "the box has the size it is made with: " + size);
            Check(E.CanUndo == Text.StepMod && E.Chosen.Count == 0, "it is one step, and nothing is chosen: " + E.CanUndo);
            Check(Api.SetSize(_box, new Vector3(4f, 3f, 2f)) && Near(Api.GetSize(_box), new Vector3(4f, 3f, 2f), 0.001f), "the box is smaller now");
            Check(Near(Api.GetPosition(_box), Middle + new Vector3(5f, 0f, 2f), 0.001f), "and stands where it stood");
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            S.Make(Kind.Sign);
            _sign = E.Main.Id;
            E.Choose();
            yield return Shoot("1 made by another mod");
        }

        private IEnumerator Changing()
        {
            yield return Pause();
            byte[] before = Now;
            Check(string.Join("|", Api.GetTexts(_sign)) == "Text" && Api.GetTexts(_pot).Length == 0, "the sign says: " + string.Join("|", Api.GetTexts(_sign)));
            Check(Api.GetPicture(_box) == null && Api.GetColor(_box) == null, "the box has the picture and the color of its asset");
            int changes = Api.Changes;
            Api.SetText(_sign, 0, "GATE 12");
            Api.SetColor(_box, new Color(0.8f, 0.3f, 0.2f, 1f));
            Api.SetRotation(_pot, Quaternion.Euler(0f, 45f, 0f));
            Api.SetPosition(_pot, Middle + new Vector3(-4f, 0f, -3f));
            yield return Frames(3);
            Check(Api.Changes != changes, "whoever looks can see that something has changed");
            Check(string.Join("|", Api.GetTexts(_sign)) == "GATE 12" && Api.GetColor(_box) == new Color(0.8f, 0.3f, 0.2f, 1f) && Near(Api.GetPosition(_pot), Middle + new Vector3(-4f, 0f, -3f), 0.001f), "all of it has changed");
            StoredObject sign = Objects.Find(delegate(StoredObject o) { return o.Id == _sign; });
            StoredField text = sign.Fields.Find(delegate(StoredField f) { return f.Kind == StoredField.Letters; });
            Rect box = Sheet.Box(text, S.Pen.Font);
            Vector2 whole = S.Drawing.SheetOf(sign);
            Check(Mathf.Abs(box.center.x - whole.x / 2f) <= 1f, "a longer text stays in the middle of the sign: " + box.center.x + " of " + whole.x);
            yield return Shoot("2 changed by another mod");
            byte[] after = Now;
            E.Undo();
            Check(Same(Now, before) && E.CanUndo != Text.StepMod, "the player takes all of it back in one step");
            yield return Frames(2);
            E.Redo();
            Check(Same(Now, after), "and does it again");
            yield return Frames(2);

            // What the player does in between is a step of its own
            yield return Pause();
            Api.SetText(_sign, 0, "GATE 13");
            E.Choose(sign);
            E.Do(Text.StepMove, delegate(StoredObject o) { o.Position = new float[] { o.Position[0], o.Position[1] + 0.2f, o.Position[2] }; });
            E.End();
            E.Choose();
            Api.SetText(_sign, 0, "GATE 14");
            E.Undo();
            Check(Api.GetTexts(_sign)[0] == "GATE 13" && E.CanUndo == Text.StepMove, "what the player does is not mixed with it");
            E.Undo();
            Check(E.CanUndo == Text.StepMod, "what came before the player's step was the other mod: " + E.CanUndo);
            E.Undo();
            Check(Api.GetTexts(_sign)[0] == "GATE 12", "and that comes back too");
            E.Choose();
            yield return Frames(2);
        }

        private IEnumerator Beside()
        {
            yield return Pause();
            // The player drags the pot, and another mod writes on the sign in every frame
            StoredObject pot = Objects.Find(delegate(StoredObject o) { return o.Id == _pot; });
            Vector3 from = Api.GetPosition(_pot) + 0.4f * Vector3.up, to = from + new Vector3(4f, 0f, 1f);
            E.Choose(pot);
            yield return Frames(2);
            int pictures = Mod.PictureCount;
            yield return PointAt(from);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(from), b = Land.Camera.WorldToScreenPoint(to);
            for (int i = 1; i <= 20; i++)
            {
                CS1ProceduralObjects.Input.mousePosition = Vector3.Lerp(a, b, i / 20f);
                Api.SetText(_sign, 0, "GATE " + (20 + i));
                yield return Frames(1);
            }
            yield return Frames(2);
            Check(E.IsBusy && E.IsDoing(Text.StepMove), "the player still drags: " + E.CanUndo);
            yield return Shoot("3 while the player drags");
            Vector3 held = Api.GetPosition(_pot);
            yield return Press(false);
            Check(Near(Api.GetPosition(_pot), held, 0.001f) && Near(held, to - 0.4f * Vector3.up, 0.6f), "the pot is where the player let it go: " + held);
            Check(Api.GetTexts(_sign)[0] == "GATE 40" && E.CanUndo == Text.StepMove, "and the sign says what was written last");
            E.Undo();
            Check(E.CanUndo == Text.StepMod && Near(Api.GetPosition(_pot), from - 0.4f * Vector3.up, 0.01f), "the player's step is one of its own");
            E.Undo();
            Check(Api.GetTexts(_sign)[0] == "GATE 12", "and all that was written meanwhile is one, too: " + Api.GetTexts(_sign)[0]);
            yield return Frames(3);
            Check(Mod.PictureCount <= pictures, "no pictures are left over: " + pictures + ", then " + Mod.PictureCount);
        }

        private IEnumerator InHand()
        {
            yield return Pause();
            // The other mod moves the very thing that the player drags
            Vector3 from = Api.GetPosition(_pot) + 0.4f * Vector3.up, to = from + new Vector3(4f, 0f, 1f), there = Middle + new Vector3(0f, 0f, 6f);
            yield return PointAt(from);
            yield return Press(true);
            Vector3 a = Land.Camera.WorldToScreenPoint(from), b = Land.Camera.WorldToScreenPoint(to);
            for (int i = 1; i <= 5; i++) { CS1ProceduralObjects.Input.mousePosition = Vector3.Lerp(a, b, i / 5f); yield return Frames(1); }
            Api.SetPosition(_pot, there);
            for (int i = 1; i <= 5; i++) { CS1ProceduralObjects.Input.mousePosition = Vector3.Lerp(b, a, i / 5f); yield return Frames(1); }
            yield return Press(false);
            Check(Near(Api.GetPosition(_pot), there, 0.001f), "what the other mod says counts, and the player has let go: " + Api.GetPosition(_pot));
            E.Undo();
            E.Undo();
            Check(Near(Api.GetPosition(_pot), from - 0.4f * Vector3.up, 0.01f), "both can be taken back");

            // The player writes on the sign
            StoredObject sign = Objects.Find(delegate(StoredObject o) { return o.Id == _sign; });
            E.Choose(sign);
            S.Panel.Show(Page.Text);
            yield return Frames(3);
            S.Pen.Choose(sign.Fields.FindIndex(delegate(StoredField f) { return f.Kind == StoredField.Letters; }));
            S.Pen.Write("GATE 1");
            yield return Frames(2);
            Api.SetText(_sign, 0, "CLOSED");
            yield return Frames(3);
            Check(Api.GetTexts(_sign)[0] == "CLOSED" && S.Pen.Field != null && S.Pen.Field.Text == "CLOSED", "the player sees what somebody else has written: " + (S.Pen.Field == null ? "nothing" : S.Pen.Field.Text));
            yield return Shoot("4 somebody else writes too");
            Api.Chosen = new int[] { _pot, _box };
            yield return Frames(3);
            Check(E.Chosen.Count == 2 && Api.Chosen.Length == 2 && Api.Chosen[1] == _box, "another mod can choose for the player");
            Api.Chosen = null;
            Check(E.Chosen.Count == 0, "and let go again");
        }

        private IEnumerator Quick()
        {
            yield return Pause();
            byte[] before = Now;
            Stopwatch time = Stopwatch.StartNew();
            List<int> made = new List<int>();
            for (int i = 0; i < Many; i++) made.Add(Api.Make(Pot, false, Middle + new Vector3(i % 50 * 3f - 75f, 0f, 10f + i / 50 * 3f), Quaternion.identity));
            float make = Ms(time);
            for (int i = 0; i < Many; i++) Api.SetRotation(made[i], Quaternion.Euler(0f, i, 0f));
            float turn = Ms(time);
            yield return Frames(5);
            Check(Objects.Count == 3 + Many && E.CanUndo == Text.StepMod, Many + " objects are one step");
            byte[] full = Now;
            time = Stopwatch.StartNew();
            // Every third one goes, one at a time
            for (int i = 0; i < Many; i += 3) Api.Delete(made[i]);
            float delete = Ms(time);
            Api.Delete(_pot, _box);
            yield return Frames(3);
            Check(Objects.Count == 1 + Many - (Many + 2) / 3, "and a third of them has gone: " + Objects.Count);
            byte[] left = Now;
            time = Stopwatch.StartNew();
            E.Undo();
            float undo = Ms(time);
            Check(Same(Now, before), "everything is one step, and the city is as it was");
            yield return Frames(2);
            time = Stopwatch.StartNew();
            E.Redo();
            float redo = Ms(time);
            Check(Same(Now, left), "that can be done again");
            Note("  " + Many + " objects by themselves: made in " + make.ToString("0") + " ms, turned in " + turn.ToString("0") + " ms, a third deleted in " + delete.ToString("0") + " ms, taken back in " + undo.ToString("0") + " ms and done again in " + redo.ToString("0") + " ms.");
            Check(make < 1500f && turn < 1500f && delete < 3000f && undo < 1500f, "that takes no longer than the game can wait");
            yield return Frames(2);
            E.Undo();

            // What was made in one step and goes in another
            yield return Pause();
            int[] three = { Api.Make(Pot, false, Middle, Quaternion.identity), Api.Make(Net, false, Middle, Quaternion.identity), Api.Make("Square", false, Middle, Quaternion.identity) };
            yield return Pause();
            byte[] with = Now;
            Api.Delete(three[1]);
            Api.Delete(_box);
            Api.Delete(three[0], _pot);
            Check(Objects.Count == 2, "only the sign and the square are left");
            E.Undo();
            Check(Same(Now, with), "all come back in the order they were stored in");
            E.Undo();

            // A group
            E.Choose(Objects.FindAll(delegate(StoredObject o) { return o.Id == _pot || o.Id == _box; }));
            S.MakeGroup();
            E.Choose();
            Check(Api.GetGroup(_pot).Length == 2 && Api.GetGroup(_sign).Length == 1, "a group is known");
            int[] copies = Api.Copy(new int[] { _pot, _box }, new Vector3(0f, 0f, 8f));
            Check(copies.Length == 2 && Api.GetGroup(copies[0]).Length == 2 && Array.IndexOf(Api.GetGroup(copies[0]), _pot) < 0, "and the copies are a group of their own");
            Check(Near(Api.GetPosition(copies[1]) - Api.GetPosition(_box), new Vector3(0f, 0f, 8f), 0.001f), "eight meters away");
            yield return Shoot("5 a copy by another mod");
            Api.Delete(copies[1]);
            Check(Api.GetGroup(copies[0]).Length == 1, "when one goes, the other one is left alone");
            E.Undo();
            E.Undo();
        }

        /// <summary>The object with this number, as the city would store it.</summary>
        private StoredObject Stored(int number) { return Objects.Find(delegate(StoredObject o) { return o.Id == number; }); }

        private static bool Alike(StoredObject a, StoredObject b) { return a != null && b != null && a.Same(b); }

        /// <summary>Another mod has an undo of its own.</summary>
        private IEnumerator Kept()
        {
            yield return Pause();
            // Three in a group, and the one that leads them goes back and forth
            int[] three = { Api.Make(Pot, false, Middle + new Vector3(-6f, 0f, 6f), Quaternion.identity), Api.Make(Pot, false, Middle + new Vector3(0f, 0f, 6f), Quaternion.identity), Api.Make("Cube", false, Middle + new Vector3(6f, 0f, 6f), Quaternion.identity) };
            Api.SetSize(three[2], new Vector3(2f, 2f, 2f));
            E.Choose(Stored(three[0]), Stored(three[1]), Stored(three[2]));
            S.MakeGroup();
            S.SetMovement(1);
            E.Choose();
            yield return Pause();
            Check(Stored(three[2]).Group == StoredObject.Root && Movement.Of(Stored(three[2])) != null && Movement.Of(Stored(three[2])).Group && Api.GetGroup(three[0]).Length == 3, "three are in a group, and the last one leads it and moves all of them");
            StoredObject[] were = Array.ConvertAll<int, StoredObject>(three, delegate(int n) { return Stored(n).Copy(); });

            object kept = Api.Keep(three[2]);
            Api.SetColor(three[2], Color.red);
            Api.SetPosition(three[2], Middle);
            Check(Api.Restore(kept)[0] == three[2] && Alike(Stored(three[2]), were[2]), "what was changed is as it was");
            Api.Delete(three[2]);
            Check(!Api.Exists(three[2]) && Api.GetGroup(three[0]).Length == 2 && (Movement.Of(Stored(three[0])) ?? Movement.Of(Stored(three[1]))) != null, "without it another one leads the group and moves it");
            yield return Frames(3);
            int[] now = Api.Restore(kept);
            yield return Frames(3);
            Check(now.Length == 1 && now[0] == three[2], "it comes back with its number: " + now[0]);
            Check(Alike(Stored(three[0]), were[0]) && Alike(Stored(three[1]), were[1]) && Alike(Stored(three[2]), were[2]), "and the whole group is as it was");
            Api.Delete(three);
            Check(Objects.Count == 3, "all three are gone");
            Check(Api.Restore(kept)[0] == three[2] && !Stored(three[2]).InGroup, "one that comes back alone is in no group");
            Api.Delete(three[2]);
            yield return Pause();

            // All of them
            E.Undo();
            Check(Alike(Stored(three[0]), were[0]) && Alike(Stored(three[2]), were[2]), "the player can take all of that back in one step");
            yield return Pause();
            kept = Api.Keep(three);
            Api.Delete(three);
            int other = Api.Make(Pot, false, Middle + new Vector3(3f, 0f, 9f), Quaternion.identity);
            Check(other == three[0], "a new one gets the number that is free: " + other);
            now = Api.Restore(kept);
            yield return Frames(3);
            Check(now[0] != other && now[1] == three[1] && now[2] == three[2] && Api.GetGroup(now[0]).Length == 3 && Api.GetGroup(other).Length == 1, "then the old one gets another number, and is in its group: " + string.Join(", ", Array.ConvertAll<int, string>(now, delegate(int n) { return n.ToString(); })));
            Check(Stored(now[0]).Group == Stored(now[2]).Id && Stored(now[2]).Group == StoredObject.Root && Near(Api.GetPosition(now[0]), Editor.At(were[0]), 0f), "it follows the same one, and stands where it stood");
            Api.Delete(now);
            now = Api.Restore(kept);
            Check(now[0] != other && Api.Exists(other) && Api.GetGroup(now[1]).Length == 3, "the same can be put back many times");
            Api.Delete(now);
            Api.Delete(other);
            yield return Frames(2);

            // Somebody else has joined the group meanwhile
            yield return Pause();
            now = Api.Restore(kept);
            kept = Api.Keep(now[2]);
            Api.Delete(now[2]);
            E.Choose(Stored(now[0]), Stored(now[1]), Stored(_box));
            S.MakeGroup();
            E.Choose();
            byte[] group = Record.WriteObjects(Objects.FindAll(delegate(StoredObject o) { return o.InGroup; }));
            Check(Api.Restore(kept)[0] == now[2] && !Stored(now[2]).InGroup && Same(Record.WriteObjects(Objects.FindAll(delegate(StoredObject o) { return o.InGroup; })), group), "what the player has made of them stays");
            Api.Delete(now);
            yield return Frames(2);
        }

        /// <summary>The place on the screen where the player sees an object.</summary>
        private Ray Through(int number) { return Land.Camera.ScreenPointToRay(Land.Camera.WorldToScreenPoint(Api.GetPosition(number) + Vector3.up * Api.GetSize(number).y / 2f)); }

        /// <summary>The bridge belongs to our small file, and there is none in the editor.</summary>
        private void Bridge(bool on)
        {
            if (Mod.Outside != null) Mod.Outside.Finish();
            object there = on ? typeof(Outside).GetConstructor(Hidden, null, new Type[] { typeof(Controller), typeof(CityRecord) }, null).Invoke(new object[] { Mod, City.Record }) : null;
            typeof(Controller).GetProperty("Outside").GetSetMethod(true).Invoke(Mod, new object[] { there });
            if (on) Mod.gameObject.AddComponent<Ticks>(); else if (Mod.GetComponent<Ticks>() != null) Destroy(Mod.GetComponent<Ticks>());
        }

        /// <summary>What our small file does in each frame.</summary>
        private class Ticks : MonoBehaviour
        {
            private void LateUpdate() { if (Controller.Current.Outside != null) Controller.Current.Outside.Tick(); }
        }

        /// <summary>A small tool that finds, drags and puts back objects as a mod for moving things does.</summary>
        /// <param name="quick">It takes them in the hand.</param>
        private IEnumerator Mover(bool quick)
        {
            yield return Pause();
            Action watch = (Action)Delegate.CreateDelegate(typeof(Action), Mod, typeof(Controller).GetMethod("LateUpdate", Hidden));
            int objects = Objects.Count;
            float away;
            Api.SetPosition(_pot, Middle + new Vector3(-3f, 0f, 0f));
            Ray line = Through(_pot);
            Check(Api.Find(line, out away) == _pot && Mathf.Abs(away - Vector3.Distance(line.origin, Api.GetPosition(_pot))) < 2f, "the pot is under the mouse, " + away + " m away");
            Check(Api.Find(new Ray(line.origin, Vector3.up), out away) == Api.Nothing, "there is nothing in the sky");
            yield return Pause();

            foreach (int many in new int[] { 1, 300, Many })
            {
                int[] numbers = new int[many];
                Vector3[] at = new Vector3[many], to = new Vector3[many];
                Quaternion[] turned = new Quaternion[many];
                for (int i = 0; i < many; i++) numbers[i] = Api.Make(Pot, false, at[i] = Middle + new Vector3(i % 50 * 3f - 75f, 0f, 10f + i / 50 * 3f), Quaternion.identity);
                yield return Frames(3);
                yield return Pause();
                int meshes = S.Drawing.Meshes;
                byte[] before = Now;
                object kept = Api.Keep(numbers);
                float first = 0f, most = 0f, all = 0f, shown = 0f;
                yield return Press(true);
                for (int f = 1; f <= 30; f++)
                {
                    for (int i = 0; i < many; i++)
                    {
                        to[i] = at[i] + new Vector3(0f, 0f, f * 0.2f);
                        turned[i] = Quaternion.Euler(0f, f * 3f, 0f);
                    }
                    Stopwatch time = Stopwatch.StartNew();
                    Api.Place(numbers, to, turned);
                    float ms = Ms(time);
                    // What the mod does in each frame, with what has changed
                    watch();
                    float rest = Ms(time);
                    if (f == 1) first = ms + rest; else { most = Mathf.Max(most, ms + rest); all += ms + rest; shown += rest; }
                    yield return Frames(1);
                    // The mouse is held still for longer than a step may rest
                    if (f == 15) yield return Wait(0.6f);
                }
                Check(E.IsBusy == quick && Near(Api.GetPosition(numbers[many - 1]), at[many - 1] + new Vector3(0f, 0f, 6f), 0.001f) && Mathf.Abs(Quaternion.Dot(Api.GetRotation(numbers[0]), Quaternion.Euler(0f, 90f, 0f))) > 0.9999f, many + " are being dragged");
                Vector3 seen;
                Quaternion turn;
                S.Drawing.Find(Stored(numbers[0]), out seen, out turn);
                Check(Near(seen, at[0] + new Vector3(0f, 0f, 6f), 0.001f), "they are seen where they are");
                if (many == 300) yield return Shoot("6 dragged by another mod, " + (quick ? "quick" : "slow"));
                yield return Press(false);
                yield return Wait(0.6f);
                Check(!E.IsBusy && E.Chosen.Count == 0 && S.Drawing.Meshes <= meshes + 4, "they are put down again, in " + S.Drawing.Meshes + " meshes and " + meshes + " before");
                Note("  " + many + " dragged by another mod: " + first.ToString("0.0") + " ms for the first frame, then " + (all / 29f).ToString("0.00") + " ms and " + most.ToString("0.0") + " at most. Of that " + (shown / 29f).ToString("0.00") + " ms are for showing them.");
                Check(all / 29f < (quick ? 0.5f + many * 0.005f : 1f + many * 0.05f), "that is quick enough for every frame");
                if (many == Many)
                {
                    Stopwatch looks = Stopwatch.StartNew();
                    int right = 0;
                    foreach (int n in Api.All) if (Api.GetPosition(n).x > 0f) right++;
                    float frame = Ms(looks);
                    line = Through(numbers[10]);
                    int found = Api.Find(line, out away);
                    float look = Ms(looks);
                    for (int i = 0; i < 100; i++) Api.Find(line, out away);
                    Check(found != Api.Nothing && right > many / 4, "one of them is under the mouse, and many are in a frame: " + right);
                    Note("  Where all " + many + " stand is known in " + frame.ToString("0.0") + " ms. To find what is under the mouse takes " + look.ToString("0.0") + " ms the first time, then " + (Ms(looks) / 100f).ToString("0.00") + " ms.");
                }
                byte[] after = Now;
                E.Undo();
                Check(Same(Now, before), "the player takes it back in one step");
                yield return Frames(2);
                E.Redo();
                Check(Same(Now, after), "and does it again");
                Api.Restore(kept);
                Check(Same(Now, before), "the other mod can do the same");
                yield return Frames(2);
                Api.Delete(numbers);
                yield return Pause();
            }

            // Something else is said about it at once
            object was = Api.Keep(_pot, _box);
            Vector3 a = Api.GetPosition(_pot), b = Api.GetPosition(_box);
            Api.Place(new int[] { _pot }, new Vector3[] { a + Vector3.right }, null);
            Api.SetPosition(_pot, a + 2f * Vector3.right);
            Api.Place(new int[] { _box }, new Vector3[] { b + Vector3.forward }, null);
            yield return Frames(3);
            Check(Near(Api.GetPosition(_pot), a + 2f * Vector3.right, 0.001f) && Near(Api.GetPosition(_box), b + Vector3.forward, 0.001f), "what was said last counts");
            Api.Restore(was);
            Check(Near(Api.GetPosition(_pot), a, 0.001f) && Near(Api.GetPosition(_box), b, 0.001f) && !E.IsBusy, "both are put back before they have been put down");
            yield return Frames(2);

            // The player has the panel open
            yield return Pause();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
            Check(S.IsOpen, "the panel is open");
            E.Choose(Stored(_sign));
            for (int f = 1; f <= 5; f++)
            {
                Api.Place(new int[] { _pot, _box }, new Vector3[] { a + f * Vector3.up, b + f * Vector3.up }, null);
                yield return Frames(1);
            }
            Check(E.Chosen.Count == 1 && E.Main.Id == _sign && Near(Api.GetPosition(_box), b + 5f * Vector3.up, 0.001f), "what the player has chosen stays chosen while others are moved");
            E.Undo();
            Check(Near(Api.GetPosition(_box), b, 0.001f) && Near(Api.GetPosition(_pot), a, 0.001f), "and that is one step too");
            E.Choose();
            Check(Objects.Count == objects, "nothing is left over: " + Objects.Count);
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            yield return Frames(3);
        }

        private static float Ms(Stopwatch time)
        {
            float ms = (float)time.Elapsed.TotalMilliseconds;
            time.Reset();
            time.Start();
            return ms;
        }

        private IEnumerator Wrong()
        {
            byte[] before = Now;
            Check(Fails<ArgumentException>(delegate { Api.SetPosition(_pot, new Vector3(float.NaN, 0f, 0f)); }), "a place that is nowhere is refused");
            Check(Fails<ArgumentException>(delegate { Api.SetRotation(_pot, new Quaternion()); }), "and a turn that is none");
            Check(Fails<ArgumentException>(delegate { Api.SetText(_pot, 0, "x"); }) && Fails<ArgumentException>(delegate { Api.GetSize(4711); }) && Fails<ArgumentException>(delegate { Api.Delete(_pot, 4711); }), "and what is not there");
            Check(Fails<ArgumentException>(delegate { Api.Place(new int[] { _pot }, new Vector3[0], null); }) && Fails<ArgumentException>(delegate { Api.Place(new int[] { _pot, _pot }, new Vector3[2], null); }) && Fails<ArgumentException>(delegate { Api.Place(new int[] { _pot }, new Vector3[1], new Quaternion[1]); }), "and places that do not fit");
            Check(Fails<ArgumentException>(delegate { Api.Restore(null); }) && Fails<ArgumentException>(delegate { Api.Restore("x"); }) && Api.Restore(Api.Keep()).Length == 0, "and what is not from Keep");
            Api.Place(new int[0], new Vector3[0], null);
            bool refused = false;
            Thread other = new Thread((ThreadStart)delegate { refused = Fails<InvalidOperationException>(delegate { Api.SetText(_sign, 0, "x"); }); });
            other.Start();
            other.Join();
            Check(refused, "another thread is told that it cannot do it");
            Check(Same(Now, before), "and nothing has changed");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.ForOthers = false; });
            Check(!Api.IsReady && Fails<InvalidOperationException>(delegate { Api.SetText(_sign, 0, "x"); }), "the player can turn it off");
            Mod.Change(delegate(CS1ProceduralObjects.Settings s) { s.ForOthers = true; });
            Check(Api.IsReady, "and on");
            yield return Frames(2);
        }
    }
}
