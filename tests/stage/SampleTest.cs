using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using CS1ProceduralObjects;
using UnityEngine;

namespace Bench
{
    /// <summary>Things from the game's own files. Each is seen the way the game draws it, and then as an object of ours.</summary>
    public abstract class SampleTest : HandTest
    {
        protected const int Wide = 480, High = 300;
        protected GameCity Town;
        private readonly List<string> _table = new List<string>();
        private Transform _asleep;

        protected static List<StoredObject> Objects { get { return City.Record.Objects; } }

        /// <summary>
        /// One thing of the game: its name here, its shape, the number of its file, its shader, and how much of it can look different, in percent.
        /// Then how many degrees it is turned, when that is not the usual.
        /// </summary>
        protected sealed class Sample
        {
            public readonly string Name, Kind;
            public readonly float Most, Turned = 25f;
            public readonly bool IsHouse;
            /// <summary>One of the two.</summary>
            public PropInfo Prop;
            public BuildingInfo House;

            private readonly string _mesh, _file;

            public Sample(string line, bool house)
            {
                string[] s = line.Split('|');
                Name = s[0];
                _mesh = s[1];
                _file = "sharedassets" + s[2] + ".assets";
                Kind = "Custom/" + s[3];
                Most = float.Parse(s[4], CultureInfo.InvariantCulture);
                if (s.Length > 5) Turned = float.Parse(s[5], CultureInfo.InvariantCulture);
                IsHouse = house;
            }

            public bool Floats { get { return Kind.EndsWith("Floating"); } }
            public bool Spins { get { return IsHouse && (Kind.EndsWith("WindTurbine") || Floats && Material.GetVector("_WindAnimationB").y != 0f); } }
            /// <summary>The game's shader asks for the height of the ground or the water.</summary>
            public bool Asks { get { return Floats || Kind.EndsWith("Fence"); } }
            public Mesh Mesh { get { return IsHouse ? House.m_mesh : Prop.m_mesh; } }
            public Material Material { get { return IsHouse ? House.m_material : Prop.m_material; } }

            /// <summary>Reads it from the game's files and lets the city know it.</summary>
            public Sample Read(SampleTest test)
            {
                GameShapes.Place place = new GameShapes.Place();
                Form f = test.Screen.Files.ShapeOf(_file, _mesh, place);
                Mesh m = new Mesh { name = _mesh, vertices = f.Points, normals = f.Normals, tangents = f.Tangents, uv = f.Picture, triangles = f.Triangles };
                if (f.Colors != null) m.colors32 = f.Colors;
                m.bounds = new Bounds(place.Middle, place.Half * 2f);
                if (!place.Told) m.UploadMeshData(true);
                Material material = test.Screen.Files.MaterialOf(_file, _mesh, test.Land.Named(Kind));
                if (IsHouse)
                {
                    House = test.Town.House(Name, m, material, Cells(m.bounds.size.x), Cells(m.bounds.size.z));
                    return this;
                }
                // The game would begin to work with it as soon as it is awake.
                GameObject holder = new GameObject(Name);
                holder.transform.SetParent(test._asleep, false);
                Prop = test.Town.Prop(Name, m, material, Kind.Contains("/Decal/"), 1f, 1f);
                PropInfo told = test.Screen.Files.SettingsOf<PropInfo>(_file, _mesh, holder);
                if (told == null) return this;
                Prop.m_illuminationOffRange = told.m_illuminationOffRange;
                Prop.m_illuminationBlinkType = told.m_illuminationBlinkType;
                if (told.m_illuminationOffRange.x < 1000f || told.m_illuminationBlinkType != 0) test.Note(Name + " is only on when it is darker than " + told.m_illuminationOffRange + ", and blinks as " + told.m_illuminationBlinkType);
                return this;
            }

            /// <summary>How much land a house of this size has, in the squares of the game.</summary>
            private static int Cells(float meters) { return Mathf.Clamp(Mathf.RoundToInt(meters / 8f), 1, 16); }
        }

        /// <summary>A city with everything that the shaders of the game ask for. The clock stands still, so everything can be compared.</summary>
        protected void Begin(float seaLevel)
        {
            Town = GameCity.Under(Screen);
            Town.Water = seaLevel;
            _asleep = new GameObject("Asleep").transform;
            _asleep.gameObject.SetActive(false);
            TellAll();
            GameShapes.Running = new GameShapes(Setup[1] + "/Cities_Data", null, Log.Write);
        }

        private static void TellAll()
        {
            const float hour = 13.5f;
            Clock(0f);
            Shader.SetGlobalVector("_DayNightTime", new Vector4(hour, hour / 24f, hour * Mathf.PI * 2f, hour * Mathf.PI / 12f));
            Shader.SetGlobalVector("_WindDirection", new Vector4(0.6f, 0f, 0.8f, 0.7f));
            Rain(false);
            Shader.SetGlobalVector("_TerrainStatus", new Vector4(0f, 0f, 0f, 0f));
            Shader.SetGlobalTexture("_ObjectColorMap", Texture2D.whiteTexture);
            Shader.SetGlobalTexture("_BuildingBaseDiffuse", Stage.Noise(new Color(0.45f, 0.3f, 0.2f), new Color(0.6f, 0.4f, 0.3f)));
            Shader.SetGlobalTexture("_TerrainGrassDiffuse", Stage.Noise(new Color(0.85f, 0.87f, 0.9f), new Color(0.95f, 0.96f, 1f)));
            Shader.SetGlobalVector("_TerrainTextureTiling2", new Vector4(0.1f, 0.1f, 0.1f, 0.1f));
            Shader.SetGlobalTexture("_BuildingFloorDiffuse", Stage.Noise(new Color(0.5f, 0.45f, 0.35f), new Color(0.6f, 0.5f, 0.4f)));
            Texture2D flat = new Texture2D(1, 1, TextureFormat.ARGB32, false, true);
            flat.SetPixel(0, 0, new Color(0.5f, 0.5f, 1f, 0.5f));
            flat.Apply();
            Shader.SetGlobalTexture("_BuildingBaseNormal", flat);
            Shader.SetGlobalTexture("_BuildingLightColorPalette", Stage.Noise(new Color(1f, 0.7f, 0.4f, 0f), new Color(1f, 0.9f, 0.7f, 1f)));
        }

        /// <summary>What the game's clock shows, in seconds after the time that everything is compared at.</summary>
        protected static void Clock(float later)
        {
            float seconds = 12.3f + later;
            Shader.SetGlobalVector("_SimulationTime", new Vector4(seconds, seconds / 60f, seconds * Mathf.PI * 2f, seconds * Mathf.PI / 30f));
            Shader.SetGlobalVector("_SimulationTime2", new Vector4(seconds, seconds / 3600f, seconds * Mathf.PI * 2f, seconds * Mathf.PI / 1800f));
        }

        /// <summary>Whether everything is wet.</summary>
        protected static void Rain(bool on) { Shader.SetGlobalVector("_WeatherParams", new Vector4(20f, 0f, 0f, on ? 1f : 0f)); }

        /// <summary>Whether there is snow on everything, as on the maps of the winter.</summary>
        protected static void Snow(bool on)
        {
            if (on) Shader.EnableKeyword("SNOW_ON"); else Shader.DisableKeyword("SNOW_ON");
            if (on) Shader.DisableKeyword("SHADING"); else Shader.EnableKeyword("SHADING");
        }

        /// <param name="light">1 by day and 0 by night.</param>
        protected void Shine(float light)
        {
            Town.Daylight = light;
            Land.Sun.intensity = Mathf.Lerp(0.08f, 1.2f, light);
            RenderSettings.ambientLight = Color.Lerp(new Color(0.03f, 0.035f, 0.05f), new Color(0.35f, 0.4f, 0.5f), light);
            Land.Camera.backgroundColor = Color.Lerp(new Color(0.01f, 0.015f, 0.03f), new Color(0.5f, 0.65f, 0.85f), light);
            Shader.SetGlobalFloat("_GiantMarshmallow", light);
        }

        /// <summary>Looks at a thing from the side and a little from above.</summary>
        protected void LookAt(Mesh mesh, Vector3 at, Quaternion turn)
        {
            Vector3 middle = at + turn * mesh.bounds.center;
            middle.y = Mathf.Max(middle.y, at.y);
            Look(middle + new Vector3(-0.5f, 0.45f, -1f).normalized * Mathf.Max(3f, mesh.bounds.size.magnitude * 1.25f), middle);
        }

        private IEnumerator Both(List<Color32[]> into, bool night)
        {
            for (int light = 1; light >= (night ? 0 : 1); light--)
            {
                Shine(light);
                yield return Frames(3);
                into.Add(Seen(Wide, High));
            }
        }

        /// <summary>Whether something of the game looks the same after it has been made into an object. Then it is gone again.</summary>
        /// <param name="at">Where the city stores it.</param>
        /// <param name="night">It is also looked at by night.</param>
        /// <param name="weather">Added to its name, or nothing.</param>
        protected IEnumerator Try(Sample s, Vector3 at, float turned, bool night, string weather)
        {
            LookAt(s.Mesh, s.Floats ? new Vector3(at.x, Town.Water, at.z) : at, Quaternion.AngleAxis(turned, Vector3.down));
            yield return PointAway();
            List<Color32[]> all = new List<Color32[]>();
            yield return Both(all, night);
            // Every building has windows of its own, so the game's gets those that ours will have.
            Town.Windows = Drawing.Windows(s.Spins ? 0 : City.Record.NewId());
            ushort number = s.IsHouse ? Town.Put(s.House, at, turned, 0) : Town.Put(s.Prop, at, turned);
            yield return Both(all, night);

            E.Choose();
            Shine(1f);
            yield return Free(s, number);
            Check(Objects.Count == 1 && Town.PropCount == 0 && Town.HouseCount == 0, s.Name + " is an object now");
            E.Choose();
            yield return PointAway();
            yield return Both(all, night);

            int n = all.Count / 3, day = Different(all[0], all[n]), dark = night ? Different(all[1], all[3]) : 0;
            float byDay = 100f * Different(all[n], all[2 * n]) / Mathf.Max(1, day), byNight = night ? 100f * Different(all[3], all[5]) / Mathf.Max(1, dark) : 0f;
            Asset asset = S.Drawing.Catalog.Find(s.Name, s.IsHouse);
            string say = s.Name + weather + " (" + s.Kind + ") covers " + day + " pixels by day" + (night ? " and " + dark + " by night" : "") + ". Ours is different in " + byDay.ToString("0.0") + " %" + (night ? " by day and " + byNight.ToString("0.0") + " % by night" : "");
            Check(day > 300 && byDay < s.Most && byNight < s.Most, say + (asset == null ? "" : ". " + asset.Material.shader.name));
            Strip(s.Name + weather, night ? new Color32[][] { all[2], all[4], all[3], all[5] } : new Color32[][] { all[1], all[2] });
            _table.Add(say);

            // The next one stands alone.
            yield return Clear();
            Shine(1f);
        }

        /// <summary>Makes an object of it without changing anything.</summary>
        protected IEnumerator Free(Sample s, ushort number)
        {
            bool chosen = S.Invite(s.IsHouse ? Standing.Whole(number) : Standing.Prop(number), false);
            Check(chosen, s.Name + " can be chosen");
            if (!chosen) yield break;
            if (s.IsHouse) S.MakeFree(); else { E.Do("Test", delegate { }); E.End(); }
            yield return Frames(3);
        }

        protected void Tell() { foreach (string line in _table) Note(line); }

        /// <summary>Pictures beside each other, first the game and then ours.</summary>
        protected static void Strip(string name, params Color32[][] all)
        {
            Texture2D t = new Texture2D(Wide * all.Length, High, TextureFormat.RGB24, false);
            for (int i = 0; i < all.Length; i++) t.SetPixels32(Wide * i, 0, Wide, High, all[i]);
            t.Apply();
            File.WriteAllBytes(Path.GetFullPath("Out") + "/" + name + ".png", t.EncodeToPNG());
            Destroy(t);
        }
    }
}
