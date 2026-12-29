using UnityEngine;

namespace CS1ProceduralObjects
{
    /// <summary>Lines in the game's log, all with our name first.</summary>
    public static class Log
    {
        public const string Mark = "[CS1_ProceduralObjects]";

        public static void Write(string message) { Debug.Log(Mark + " " + message); }
    }

    /// <summary>Takes away meshes, pictures and the like. Unity wants it done in another way when no game is running, as in our tests.</summary>
    internal static class Away
    {
        public static void With(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }
    }
}
