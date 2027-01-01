using System.Collections;
using System.Collections.Generic;
using CS1ProceduralObjects;
using ICities;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// The game's props and buildings that ask for more than a place: what floats, follows the ground, turns, waves or shines. Each is seen the
    /// way the game draws it, and then as an object of ours, by day and by night.
    /// </summary>
    public class KindsTest : SampleTest
    {
        /// <summary>The water is so shallow that there are no waves.</summary>
        private const float Deep = 0.5f;
        private static readonly Vector3 Middle = new Vector3(0f, 60f, 0f);

        /// <summary>Its name here, its shape, the number of its file, its shader, and how much of it can look different, in percent.</summary>
        private static readonly string[] Props =
        {
            "Motorboat|motorboat_02|11|Props/Prop/Floating|1", "Yacht|Yacht|30|Props/Prop/Floating|1", "Buoy|nautical_marker|61|Props/Prop/Floating|1",
            "Burger sign|Bigbite_sign|11|Props/Prop/Rotating|1", "Revolving door|revolving-door|11|Props/Prop/Rotating|1", "Squirrel|rotating_squirrel|9|Props/Prop/Rotating|1",
            "Clock|Train_Station_clock01|89|Props/Prop/Rotating|1", "Tower clock|clock_tower_clock|69|Props/Prop/Rotating|1", "Air conditioner|rotating-ac|9|Props/Prop/Rotating|1",
            "Flagpole|flagpole|11|Props/Prop/Flag|1", "Corporate flag|corporate_flag|117|Props/Prop/Flag|1", "Corner flag|SoccerFlags|98|Props/Prop/Flag|1",
            "Neon ring|neon-flaming-ring (2)|11|Props/Prop/AnimUV|1|115", "Neon noodles|neon-yakisoba-noodles|11|Props/Prop/AnimUV|1|115", "Moving sign|Pop_soda_anim|11|Props/Prop/AnimUV|1|205",
            "Video screen|video_screen|11|Props/Prop/AnimUV|1|205", "Large screen|Led Screen|63|Props/Prop/AnimUV|1", "Billboard|Billboard_Large|11|Props/Prop/Billboard|1|205",
            "Bollard|pedestrian_street_bollard_02|9|Props/Prop/Bollard|1", "Traffic light|traffic-light01|11|Props/Prop/TrafficLight|1", "Crossing|double_cross_small|11|Props/Prop/TrafficLight|1",
            "Start lights|StartLights|132|Props/Prop/SequencedLight|1", "Race fence|mc-fence-03a|92|Vehicles/Vehicle/Rotors|1", "Manhole|Box01#24|11|Props/Decal/Solid|1",
            "Gate|gate_industrial|11|Props/Prop/Fence|1", "Bench|park_bench_01|9|Props/Prop/Default|1"
        };

        private static readonly string[] Houses =
        {
            "Boulder|boulder_01|11|Buildings/Building/Fence|1", "Cliff|cliff_10|11|Buildings/Building/Fence|1", "Cave|cave_03|11|Buildings/Building/Fence|1",
            // Where they meet the ground, the game shows a thin line of the foundation below them. Ours do not have it.
            "Cemetery|cemetery_fence|11|Buildings/Building/Fence|2", "Rocks|rock_area_01|11|Buildings/Building/Fence|3",
            "Cafe on the water|floating_cafe|11|Buildings/Building/Floating|1", "Ship|Exp13boat01|119|Buildings/Building/Floating|1", "Hotel ship|ship_hotel_sub|119|Buildings/Building/Floating|1",
            "Sea power|ocean-thermal-energy-conversion-plant_base|64|Buildings/Building/Floating|1", "Garbage collector|floating_garbage_collector|64|Buildings/Building/Floating|1",
            "Fountain|fancy_fountain|30|Buildings/Building/AnimUV|1", "Festival screen|festival_area_screen|63|Buildings/Building/AnimUV|1", "Wind turbine|Wind_turbine|11|Buildings/Building/WindTurbine|1",
            "Plaza|future_plaza|11|Buildings/Building/Basement|1", "Pipe|pipe-junction|11|Buildings/Building/Water|1", "Ferris wheel|H_Hub04 sub4|89|Vehicles/Vehicle/Rotors|1",
            "Town hall|town_hall|11|Buildings/Building/Default|1", "Tenement|tenement_hiden_lowtech02_2x3|11|Buildings/Building/Default|1", "Office|H1_3x2_Office15|11|Buildings/Building/Default|1"
        };

        private GameObject _sea, _floor;

        protected override IEnumerator Play()
        {
            Longest = 400f;
            Ground.Height = delegate { return Middle.y; };
            Ground.Water = delegate { return Middle.y + Deep; };
            Begin(Middle.y + Deep);
            _floor = MakeGround(Middle);
            _sea = MakeGround(Middle + Vector3.up * Deep);
            _sea.GetComponent<MeshRenderer>().sharedMaterial = Stage.Floor(new Color(0.1f, 0.25f, 0.4f));
            _sea.SetActive(false);
            TellHeight(Middle.y);
            TellWater(Middle.y + Deep);
            yield return Open(new Dictionary<string, byte[]>(), LoadMode.NewGame, "Town");
            yield return PointAway();
            yield return Hold(KeyCode.LeftControl, KeyCode.P);
            // It takes back everything that has been done, so it comes first.
            if (Wants("Boat")) yield return Boat();
            foreach (string line in Props) yield return Try(new Sample(line, false));
            foreach (string line in Houses) yield return Try(new Sample(line, true));
            Tell();
            if (Wants("Waves")) yield return Waves();
            if (Wants("Lights")) yield return Lights();
            if (Wants("Windows")) yield return Windows();
            if (Wants("Wings"))
            {
                yield return Wings(new Sample(Line("Wind turbine", "A turbine"), true));
                yield return Wings(new Sample(Line("Garbage collector", "A collector in the sea"), true));
                yield return Wings(new Sample(Line("Sea power", "A power plant in the sea"), true));
            }
            yield return Leave();
        }

        private IEnumerator Try(Sample s)
        {
            if (!Wants(s.Name)) yield break;
            _sea.SetActive(s.Floats);
            yield return Try(s.Read(this), Middle, s.Turned, true, "");
            if (!s.Asks) yield break;
            Rain(true);
            yield return Try(s, Middle, s.Turned, false, " in the rain");
            Rain(false);
            Snow(true);
            yield return Try(s, Middle, s.Turned, false, " in the snow");
            Snow(false);
        }

        private static string Line(string name, string other)
        {
            foreach (string[] all in new string[][] { Props, Houses }) foreach (string line in all) if (line.StartsWith(name + "|")) return other + line.Substring(name.Length);
            return null;
        }

        /// <summary>A boat belongs on the water. The mouse takes it over the water, and the panel counts from there.</summary>
        private IEnumerator Boat()
        {
            Sample s = new Sample(Line("Motorboat", "A boat"), false).Read(this);
            _sea.SetActive(true);
            float water = Middle.y + Deep;
            ushort number = Town.Put(s.Prop, Middle, 30f);
            Look(new Vector3(-3f, water + 7f, -14f), new Vector3(2f, water, 0f));
            yield return PointAway();
            Vector3 hold = new Vector3(0f, water + 0.4f, 0f), move = new Vector3(6f, 0f, 2f);
            yield return PointAt(hold);
            yield return Frames(3);
            Check(Handles.Pointed.Count == 1 && Mathf.Abs(Handles.Pointed[0].Corner(0).y - water - s.Mesh.bounds.min.y) < 0.01f, "a boat is found on the water, and not at the bottom");
            Vector3 at = Standing.Prop(number).At;
            yield return Pull(hold, hold + move, false);
            yield return Frames(3);
            StoredObject o = E.Main;
            // The mouse holds the deck, which is closer to the camera than the water, so the boat goes a little shorter.
            Vector3 went = Editor.At(o) - at;
            went.y = 0f;
            float part = Vector3.Dot(went, move) / move.sqrMagnitude;
            Check(Objects.Count == 1 && !Town.Has(number) && part > 0.7f && part < 1.02f && Near(went, move * part, 0.3f) && Mathf.Abs(Editor.At(o).y - water) < 0.001f, "it is pulled over the water: " + Editor.At(o) + " from " + at);
            S.Panel.Show(Page.Move);
            yield return PointAway();
            Check(Says(Text.AboveWater) && !Says(Text.AboveGround) && Labeled(Text.OnWater) != null && Labeled(Text.OnGround) == null, "the panel counts from the water");
            yield return Look("a boat");
            yield return TypeIn(Text.AboveWater, "2");
            float foot = S.FootOf(o).y;
            Check(Mathf.Abs(foot - water - 2f) < 0.01f, "it can be lifted out of the water: " + (foot - water));
            yield return PointAway();
            yield return Look("a boat in the air");
            yield return Click(Labeled(Text.OnWater));
            yield return PointAway();
            Check(Mathf.Abs(S.FootOf(o).y - water) < 0.001f, "and be put back on it: " + (S.FootOf(o).y - water));
            S.Copy();
            yield return Frames(3);
            Check(Objects.Count == 2 && Mathf.Abs(Editor.At(E.Main).y - Editor.At(o).y) < 0.001f, "a copy lies on the water too");
            while (E.CanUndo != null) E.Undo();
            yield return Frames(3);
            Check(Objects.Count == 0 && Town.Has(number), "everything can be taken back");
            E.Choose();
            Town.Props.ReleaseProp(number);
            _sea.SetActive(false);
            yield return Frames(3);
        }

        /// <summary>Where the water is deep there are waves, and what floats goes with them as in the game. It can also lie still.</summary>
        private IEnumerator Waves()
        {
            float water = Middle.y + Deep, bottom = Middle.y - 20f;
            _sea.SetActive(true);
            Ground.Height = delegate { return bottom; };
            TellHeight(bottom);
            Sample boat = new Sample(Line("Motorboat", "A boat in the waves"), false).Read(this), ship = new Sample(Line("Ship", "A ship in the waves"), true).Read(this);
            yield return Try(boat, Middle, 25f, false, "");
            yield return Try(ship, Middle, 25f, false, "");
            StoredObject o = Put(boat.Name, false, new Vector3(0f, water, 0f), Quaternion.identity);
            E.Choose();
            LookAt(boat.Mesh, new Vector3(0f, water, 0f), Quaternion.identity);
            yield return PointAway();
            Color32[] waves = Seen(Wide, High);
            E.Choose(o);
            S.Panel.Show(Page.More);
            yield return PointAway();
            Check(o.Follows && Labeled(Text.OnWaves) != null && Labeled(Text.OnSlopes) == null, "a boat has a switch for the waves, and it is on");
            yield return Look("a boat with its switch");
            yield return Click(Labeled(Text.OnWaves));
            E.Choose();
            yield return PointAway();
            Color32[] still = Seen(Wide, High);
            Check(!o.Follows && Different(waves, still) > 300, "without it the boat lies still: " + Different(waves, still));
            Strip("waves", waves, still);

            // What it does in shallow water is the same as lying still.
            Ground.Height = delegate { return Middle.y; };
            E.Choose(o);
            S.SetFollows(true);
            E.Choose();
            yield return PointAway();
            Check(o.Follows && Different(still, Seen(Wide, High)) < 20, "in shallow water there are no waves: " + Different(still, Seen(Wide, High)));
            Ground.Height = delegate { return bottom; };
            yield return Frames(3);
            Check(Different(waves, Seen(Wide, High)) < 20, "and when the water gets deeper there are: " + Different(waves, Seen(Wide, High)));

            // In the hand, and high above the water.
            E.Choose(o);
            E.Carry("Test", new Vector3(0f, 3f, 0f), Quaternion.identity, Editor.At(o));
            yield return Frames(2);
            Bounds seen = SeenBounds();
            E.End();
            yield return Frames(3);
            Check(Mathf.Abs(Editor.At(o).y - water - 3f) < 0.001f && Mathf.Abs(SeenBounds().min.y - seen.min.y) < 0.001f, "it is carried up into the air");
            LookAt(boat.Mesh, new Vector3(0f, water + 3f, 0f), Quaternion.identity);
            E.Choose();
            yield return PointAway();
            Color32[] high = Seen(Wide, High);
            o = Objects[0];
            E.Choose(o);
            S.SetFollows(false);
            E.Choose();
            yield return PointAway();
            Check(Different(high, Seen(Wide, High)) < 20, "and there are no waves up there: " + Different(high, Seen(Wide, High)));
            Strip("in the air", high, Seen(Wide, High));

            Ground.Height = delegate { return Middle.y; };
            TellHeight(Middle.y);
            _sea.SetActive(false);
            yield return Clear();
        }

        /// <summary>All that ours draws, as Unity sees it.</summary>
        private static Bounds SeenBounds()
        {
            Bounds all = new Bounds();
            foreach (MeshRenderer r in GameObject.Find("CS1_ProceduralObjects").GetComponentsInChildren<MeshRenderer>())
                if (all.size == Vector3.zero) all = r.bounds; else all.Encapsulate(r.bounds);
            return all;
        }

        /// <summary>The lights of a sign can be turned off.</summary>
        private IEnumerator Lights()
        {
            Sample s = new Sample(Line("Large screen", "A sign"), false).Read(this), bench = new Sample(Line("Bench", "A bench"), false).Read(this);
            ushort number = Town.Put(s.Prop, Middle, 25f), dark = Town.Put(bench.Prop, Middle + new Vector3(12f, 0f, 0f), 25f);
            LookAt(s.Mesh, Middle, Quaternion.AngleAxis(25f, Vector3.down));
            yield return PointAway();
            Shine(0f);
            yield return Free(s, number);
            yield return Free(bench, dark);
            StoredObject o = Objects[0];
            E.Choose(o);
            S.Panel.Show(Page.More);
            yield return PointAway();
            Check(Labeled(Text.Glow) != null && o.Glow, "a sign has a switch for its lights, and it is on");
            Color32[] on = Seen(Wide, High);
            yield return Look("a sign at night");
            yield return Click(Labeled(Text.Glow));
            yield return PointAway();
            Color32[] off = Seen(Wide, High);
            float light = Light(on), without = Light(off);
            Check(!o.Glow && E.CanUndo == Text.StepLook && light > without * 1.2f, "turned off it is dark: " + without.ToString("0.0") + " for " + light.ToString("0.0"));
            yield return Look("a sign without light");
            E.Undo();
            yield return Frames(3);
            Check(o.Glow && Different(on, Seen(Wide, High)) < 20, "and back again");
            E.Choose(Objects[1]);
            yield return PointAway();
            Check(Labeled(Text.Glow) == null, "a bench has no lights");
            Strip("lights", on, off);
            Shine(1f);
            yield return Clear();
        }

        /// <summary>When it gets dark, equal houses beside each other do not light the same windows.</summary>
        private IEnumerator Windows()
        {
            Sample s = new Sample(Line("Tenement", "A tenement"), true).Read(this);
            LookAt(s.Mesh, Middle, Quaternion.identity);
            yield return PointAway();
            Shine(0f);
            List<Color32[]> all = new List<Color32[]>();
            for (int i = 0; i < 3; i++)
            {
                StoredObject o = Put(s.Name, true, Middle, Quaternion.identity);
                E.Choose();
                yield return PointAway();
                all.Add(Seen(Wide, High));
                Check(o.Id == i + 1 && (i == 0 || Different(all[i - 1], all[i]) > 60), "house number " + o.Id + " has its own windows" + (i == 0 ? "" : ": " + Different(all[i - 1], all[i])));
                // It is no night in this city, whatever it looks like.
                o.Visibility = 1;
                S.Drawing.Change(o);
                yield return Frames(3);
            }
            Strip("windows", all.ToArray());
            Shine(1f);
            yield return Clear();
        }

        /// <summary>The wings of a turbine go round as long as time does, and the place they turn around goes along when it is made larger.</summary>
        private IEnumerator Wings(Sample s)
        {
            s.Read(this);
            Vector3 at = s.Floats ? Middle + Vector3.up * Deep : Middle;
            StoredObject o = Put(s.Name, true, at, Quaternion.identity);
            E.Choose();
            LookAt(s.Mesh, at, Quaternion.identity);
            // The drum of the collector is inside a ring, so it can only be seen from above.
            if (s.Floats && s.Spins) Look(at + new Vector3(0f, 30f, -8f), at);
            // From farther away another piece of these is behind it, and what turns can be below the water.
            _floor.SetActive(false);
            _sea.SetActive(false);
            yield return PointAway();
            Color32[] still = Seen(Wide, High);
            yield return Frames(3);
            Check(Different(still, Seen(Wide, High)) == 0, s.Name + " stands still while the city does");
            // After a whole second some of them have come all the way round.
            const float Later = 0.37f;
            SimulationManager.instance.m_simulationTimer += Later;
            Clock(Later);
            yield return Frames(3);
            Color32[] later = Seen(Wide, High);
            Check(Different(still, later) > 100 == s.Spins, s.Spins ? "and part of it goes round when time does: " + Different(still, later) : "it has nothing that turns: " + Different(still, later));
            SimulationManager.instance.m_simulationTimer -= Later;
            Clock(0f);
            LookAt(s.Mesh, at, Quaternion.identity);
            yield return Frames(3);
            Color32[] small = Seen(Wide, High);
            E.Choose(o);
            S.Grow(1.5f);
            E.Choose();
            // Everything is half as large again, so from half as far again it looks the same.
            Transform eye = Land.Camera.transform;
            Look(at + (eye.position - at) * 1.5f, at + (eye.position + eye.forward * 40f - at) * 1.5f);
            yield return PointAway();
            Color32[] large = Seen(Wide, High);
            Check(Different(small, large) < 300, "one that is larger looks the same from farther away: " + Different(small, large));
            Strip("wings of " + s.Name, still, later, small, large);
            _floor.SetActive(true);
            yield return Clear();
        }

        /// <summary>How bright a picture is, from 0 to 765.</summary>
        private static float Light(Color32[] picture)
        {
            double sum = 0;
            foreach (Color32 c in picture) sum += c.r + c.g + c.b;
            return (float)(sum / picture.Length);
        }
    }
}
