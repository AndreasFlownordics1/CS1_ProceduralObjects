using System.Reflection;
using CS1ProceduralObjects;
using UnityEngine;

// On the Workshop it has the version of the old mod's file, so the game takes the two for one and never has both. The copy in Addons\Mods has a
// version of its own, for the reason that is told in Mod.cs. What a city stores says 1.0.0.0 in both, because RecordWriter.cs writes that itself.
[assembly: AssemblyTitle("ProceduralObjects")]
#if WORKSHOP
[assembly: AssemblyVersion("1.0.0.0")]
#else
[assembly: AssemblyVersion("1.0.0.1")]
#endif

namespace ProceduralObjects
{
    // Move It and Find It look for the classes, fields and methods in this file by their names, so those are the ones of the old mod. What they
    // do is ours. Nothing in the mod itself may need this file, because another one with the same name can be there in its place.

    /// <summary>Only our file has this class. The mod itself, CS1_ProceduralObjects.dll, finds it and starts what is in here.</summary>
    public static class Ours
    {
        public static GameObject Start(Outside outside)
        {
            GameObject g = new GameObject("Logic_ProceduralObjects");
            g.AddComponent<ProceduralObjectsLogic>().Begin(outside);
            return g;
        }
    }

    /// <summary>The page with the options of Move It asks here which version there is, and wants to hear one that begins with 1.7.</summary>
    public static class ProceduralObjectsMod
    {
        public static readonly string VERSION = "1.7.8";
    }
}
