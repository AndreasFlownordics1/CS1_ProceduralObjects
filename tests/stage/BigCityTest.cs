using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using CS1ProceduralObjects;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace Bench
{
    /// <summary>What the panel does when very many objects of the largest old city are chosen at once.</summary>
    public class BigCityTest : HandTest
    {
        /// <summary>In milliseconds. The player waits for one of these, and for the other things only stand still a little.</summary>
        private const float Patience = 1500f, Hitch = 100f;

        protected override IEnumerator Play()
        {
            Longest = 300f;
            Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
            yield return OpenOld("Haneda29", new Dictionary<string, byte[]>());
            yield return Key(KeyCode.Escape);
            GivePictures();
            Ground.Height = delegate { return 205f; };
            List<StoredObject> all = City.Record.Objects;
            byte[] before = Record.WriteObjects(all);
            yield return PointAway();
            yield return Takes("Opening the panel", Patience, delegate { Mod.Toggle(); });
            int pictures = Mod.PictureCount;
            long bytes = Mod.PictureBytes;

            for (int time = 0; time < 2; time++)
            {
                string what = time == 0 ? "One package" : "Everything";
                Action choose = delegate { typeof(Studio).GetMethod("ChooseAll", Hidden).Invoke(S, null); };
                if (time == 0) choose = delegate { E.Choose(all.FindAll(delegate(StoredObject o) { return o.Asset.StartsWith("1414928831.") && Mod.Drawing.AssetOf(o) != null; })); };
                yield return Takes(what + ", chosen", Patience, choose);
                Check(E.Chosen.Count > (time == 0 ? 3000 : 8000), "very many are chosen: " + E.Chosen.Count);
                Note(E.Chosen.Count + " objects are chosen.");
                foreach (Page page in new Page[] { Page.Chosen, Page.Move, Page.Turn, Page.Size, Page.Picture, Page.Color, Page.Text, Page.More })
                {
                    Page to = page;
                    yield return Takes(what + ", the page " + page, Patience, delegate { S.Panel.Show(to); });
                    yield return Look(what + " " + page);
                }
                S.Panel.Show(Page.Move);
                yield return Takes(what + ", up one meter", 2f * Patience, delegate { E.Carry("Test", Vector3.up, Quaternion.identity, Vector3.zero); E.End(); });
                yield return Takes(what + ", undone", 2f * Patience, delegate { S.Undo(); });
                yield return Takes(what + ", painted", 4f * Patience, delegate { E.Do("Color", delegate(StoredObject o) { o.Color = new float[] { 0.5f, 0.2f, 0.2f, 1f }; }); });
                yield return Takes(what + ", undone", 4f * Patience, delegate { S.Undo(); });
                yield return Takes(what + ", deleted", 2f * Patience, delegate { S.Delete(); });
                // To paint all signs again would take three seconds.
                yield return Takes(what + ", undone", Patience, delegate { S.Undo(); });
                Check(Mod.PictureCount == pictures && Mod.PictureBytes == bytes, "the same pictures are shown as before: " + Mod.PictureCount + ", " + Mod.PictureBytes);
                Check(Same(before, Record.WriteObjects(all)), "all of it is taken back");

                // In the hand.
                choose();
                yield return Frames(5);
                // From above one of them, because small things cannot be seen from afar.
                Vector3 near = Editor.At(E.Chosen[E.Chosen.Count / 2]);
                Look(near + new Vector3(25f, 40f, -30f), near);
                yield return Frames(5);
                Vector3 over = Place();
                Check(over != Vector3.zero, "something that is chosen can be seen");
                Input.mousePosition = over;
                yield return Frames(3);
                yield return Press(true);
                float longest = 0f, sum = 0f;
                const int steps = 30;
                for (int i = 1; i <= steps; i++)
                {
                    Stopwatch watch = Stopwatch.StartNew();
                    Input.mousePosition = over + new Vector3(4f * i, 0f, 0f);
                    yield return null;
                    float took = (float)watch.Elapsed.TotalMilliseconds;
                    if (i > 5) { longest = Mathf.Max(longest, took); sum += took / (steps - 5); }
                }
                Note(what + ", pulled: " + sum.ToString("0.0") + " ms for a frame, and " + longest.ToString("0.0") + " ms at most");
                yield return Shoot(what + " in the hand");
                Check(sum < Hitch, what + " can be pulled: " + sum);
                yield return Takes(what + ", let go", 2f * Patience, delegate { Input.Down = false; });
                Check(E.CanUndo != null, "it has been moved");
                yield return Takes(what + ", undone", 2f * Patience, delegate { S.Undo(); });
                Check(Same(before, Record.WriteObjects(all)), "that is taken back too");
                E.Choose();
                Look(new Vector3(-300f, 330f, -900f), new Vector3(0f, 210f, 0f));
                yield return Frames(3);
            }
            Check(E.CanUndo == null, "nothing is left to undo");
            S.Delete();
            typeof(Studio).GetMethod("ChooseAll", Hidden).Invoke(S, null);
            S.Delete();
            yield return Frames(3);
            Pictures shown = (Pictures)typeof(Controller).GetField("_pictures", Hidden).GetValue(Mod);
            int left = ((ICollection)typeof(Pictures).GetField("_left", Hidden).GetValue(shown)).Count;
            Mod.Toggle();
            Check(left > 50 && shown.Count < 5 && ((ICollection)typeof(Pictures).GetField("_all", Hidden).GetValue(shown)).Count == shown.Count, "pictures that nobody shows wait for an undo, but not when the panel is closed: " + left + ", " + shown.Count);
            yield return Leave();
        }

        /// <summary>A place on the screen where the mouse finds something that is chosen.</summary>
        private Vector3 Place()
        {
            float wide = Land.Camera.pixelWidth, tall = Land.Camera.pixelHeight;
            foreach (StoredObject o in E.Chosen)
            {
                // Not under the panel, and with room to pull it.
                Vector3 p = Land.Camera.WorldToScreenPoint(S.BoxOf(o).Middle);
                if (p.z < 0f || p.x < 0.4f * wide || p.x > 0.8f * wide || p.y < 0.25f * tall || p.y > 0.75f * tall) continue;
                float far = float.MaxValue;
                StoredObject found = Mod.Drawing.Under(Land.Camera.ScreenPointToRay(p), ref far, null);
                if (found != null && E.IsChosen(found)) return new Vector3(p.x, p.y, 0f);
            }
            return Vector3.zero;
        }

        /// <summary>How long the player waits for something, and what a frame takes afterwards.</summary>
        private IEnumerator Takes(string what, float most, Action act)
        {
            Stopwatch time = Stopwatch.StartNew();
            act();
            float itself = (float)time.Elapsed.TotalMilliseconds, longest = 0f;
            for (int i = 0; i < 6; i++)
            {
                time.Reset();
                time.Start();
                yield return null;
                longest = Mathf.Max(longest, (float)time.Elapsed.TotalMilliseconds);
            }
            time.Reset();
            time.Start();
            yield return Frames(20);
            float usual = (float)time.Elapsed.TotalMilliseconds / 20f;
            Note(what + ": " + itself.ToString("0") + " ms, the longest frame after it " + longest.ToString("0") + " ms, and then " + usual.ToString("0.0") + " ms for a frame");
            Check(itself + longest < most && usual < Hitch, what + " does not take too long: " + (itself + longest) + ", " + usual);
        }
    }
}
