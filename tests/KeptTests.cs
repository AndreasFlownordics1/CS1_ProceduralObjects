using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CS1ProceduralObjects.Testing
{
    /// <summary>What the player keeps to use in other cities, as files in a folder.</summary>
    internal static class KeptTests
    {
        private static void Check(bool ok, string name) { Tests.Check(ok, name); }

        public static void Run()
        {
            string home = Path.Combine(Path.GetTempPath(), "CS1_ProceduralObjects tests");
            if (Directory.Exists(home)) Directory.Delete(home, true);
            try
            {
                Keeping(Path.Combine(home, "ExportedObjects"));
                Finding(home);
            }
            finally { if (Directory.Exists(home)) Directory.Delete(home, true); }
        }

        private static Parcel Thing(string name, params string[] assets)
        {
            List<StoredObject> all = new List<StoredObject>();
            foreach (string asset in assets) all.Add(new StoredObject { Id = 10 + all.Count, Asset = asset, Kind = StoredObject.Prop, Form = StoredObject.AssetForm, Scale = 1f, Tiling = 8, Position = new float[] { all.Count, 60f, 0f }, Rotation = new float[] { 0f, 0f, 0f, 1f }, Modules = new List<StoredModule>() });
            return Parcel.Of(name, all);
        }

        private static bool None(StoredObject o) { return false; }

        private static List<Kept> In(params string[] folders) { return Kept.Find(folders, new string[0], new List<string>()); }

        private static string Names(List<Kept> all) { return string.Join(", ", all.ConvertAll<string>(delegate(Kept k) { return k.Name; }).ToArray()); }

        private static void Keeping(string folder)
        {
            Check(In(folder).Count == 0, "nothing has been kept yet, and there is not even a folder");
            Parcel lamp = Thing("lamp: 6 m?", "12.Lamp_Data");
            lamp.Above = 1.25f;
            Kept a = Kept.Write(folder, lamp, None, null), b = Kept.Write(folder, Thing("Gate", "12.Lamp_Data", "Tree"), None, null), c = Kept.Write(folder, Thing("lamp_ 6 m_", "Tree"), None, null);
            Check(Path.GetFileName(a.Path) == "lamp_ 6 m_.pobj" && Path.GetFileName(c.Path) == "lamp_ 6 m_ (2).pobj", "two things that need the same name for their file both get one: " + Path.GetFileName(a.Path) + ", " + Path.GetFileName(c.Path));
            Check(Names(In(folder)) == "Gate, lamp_ 6 m_, lamp: 6 m?" || Names(In(folder)) == "Gate, lamp: 6 m?, lamp_ 6 m_", "all of them are found by their names: " + Names(In(folder)));
            Check(a.IsOwn && a.Package == 0 && a.Instead == null && a.Read().Objects.Count == 1 && a.Read().Above == 1.25f && b.Read().Above == 0f, "and read again, with how high they hang");

            Kept again = Kept.Write(folder, Thing("Gate", "a", "b", "c"), None, b);
            Check(again.Path == b.Path && In(folder).Count == 3 && again.Read().Objects.Count == 3 && !again.Same(b), "one can take the place of another");
            Check(In(folder)[0].Same(again), "what has not changed is the same when it is found again");

            string old = again.Path;
            again.Rename("Main gate");
            Check(again.Name == "Main gate" && Path.GetFileName(again.Path) == "Main gate.pobj" && !File.Exists(old) && again.Read().Objects.Count == 3 && Names(In(folder)).EndsWith("Main gate"), "another name, also for the file");
            again.Rename("main gate");
            Check(again.Name == "main gate" && again.Read().Name == "main gate" && File.Exists(again.Path) && In(folder).Count == 3, "only with another letter: " + Path.GetFileName(again.Path));
            again.Rename("lamp: 6 m?");
            Check(In(folder).Count == 3 && a.Read().Objects.Count == 1 && again.Read().Objects.Count == 3 && again.Path != a.Path, "a name that another one has does not take its file");

            again.Use("12.Lamp_Data");
            Check(again.Instead == "12.Lamp_Data" && In(folder).Exists(delegate(Kept k) { return k.Instead == "12.Lamp_Data" && k.Path == again.Path; }) && again.Read().Objects.Count == 3, "used instead of an asset");
            again.Use(null);
            Check(again.Instead == null && again.Read().Instead == null && again.Read().Objects.Count == 3, "and not any more");
            again.Delete();
            Check(In(folder).Count == 2 && Directory.GetFiles(folder).Length == 2, "deleted, and nothing is left behind");
        }

        private static void Finding(string home)
        {
            string own = Path.Combine(home, "ExportedObjects"), older = Path.Combine(home, "SavedProceduralObjects"), package = Path.Combine(home, "255710/2618/deep/in/it");
            Directory.CreateDirectory(older);
            Directory.CreateDirectory(package);
            Directory.CreateDirectory(Path.Combine(own, "for the airport"));
            File.WriteAllText(Path.Combine(own, "for the airport/Tower.pobj"), "name = Tower\nbaseInfoType = PROP\nbasePrefabName = Tree\nORIGINALMODEL\n");
            File.WriteAllText(Path.Combine(own, "empty.pobj"), "");
            File.WriteAllText(Path.Combine(own, "letter.pobj"), "Dear Sir or Madam");
            File.WriteAllText(Path.Combine(own, "backup.pobj2"), "name = Not this\n");
            File.WriteAllText(Path.Combine(own, "no name.pobj"), "name = \nbaseInfoType = PROP\nbasePrefabName = Tree\nORIGINALMODEL\n");
            File.WriteAllText(Path.Combine(older, "Shed.pobj"), "name = Shed\nbaseInfoType = PROP\nbasePrefabName = Tree\nORIGINALMODEL\n");
            File.WriteAllText(Path.Combine(package, "Art.pobj"), "externaltype = static\nname = Art\nOBJECT\n{\nbaseInfoType = PROP\nbasePrefabName = Tree\nabsPosition = (1, 2, 3)\nORIGINALMODEL\n}\n");
            PictureIndex index = new PictureIndex(new string[0], null, new string[] { Path.Combine(home, "255710/2618") });
            Check(index.Parcels.Count == 1 && index.Problems.Count == 0, "a file that came with a package is found with the pictures");
            List<string> broken = new List<string>();
            List<Kept> all = Kept.Find(new string[] { own, older, Path.Combine(home, "not there") }, index.Parcels, broken);
            Kept art = all[all.Count - 1], tower = all.Find(delegate(Kept k) { return k.Name == "Tower"; });
            Check(all.Count == 6 && all.Exists(delegate(Kept k) { return k.Name == "Shed" && k.IsOwn; }) && all.Exists(delegate(Kept k) { return k.Name == "no name"; }), "the player's own are found in all their folders, and one without a name has that of its file: " + Names(all));
            Check(art.Name == "Art" && !art.IsOwn && art.Package == 2618 && art.Read().Stays && art.Read().HasPlaces, "the ones from the Workshop come last, with the number of their package");
            Check(broken.Count == 2, "an empty file and one with something else are told: " + broken.Count);
            tower.Rename("High tower");
            Check(Path.GetDirectoryName(tower.Path) == Path.GetDirectoryName(Path.Combine(own, "for the airport/Tower.pobj")), "a file stays in its folder when it gets another name");

            StoredObject cube = new StoredObject { Asset = Shapes.Cube }, tree = new StoredObject { Asset = "Tree" }, lamp = new StoredObject { Asset = "Lamp", InGroup = true, Group = StoredObject.Root };
            Parcel p = new Parcel();
            p.Objects.AddRange(new StoredObject[] { cube, tree, lamp });
            Check(p.Leader == "Lamp", "the leader of a group stands for all of it");
            p.Objects.Remove(lamp);
            Check(p.Leader == "Tree", "without one it is the first that is not a plain shape");
            p.Objects.Remove(tree);
            Check(p.Leader == null, "a plain shape stands for nothing in the game");
        }
    }
}
