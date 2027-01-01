using System;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>The old mod, while it shows the objects in the open city.</summary>
    public static class TheOldMod
    {
        /// <summary>
        /// What it draws them with. Null when it does not run. Our own small file has a part with the same names, because Move It and Find It look
        /// for them. That one only tells about our objects, and is known by the class that the old mod does not have.
        /// </summary>
        public static MonoBehaviour Running
        {
            get
            {
                GameObject logic = GameObject.Find("Logic_ProceduralObjects");
                if (logic == null) return null;
                foreach (MonoBehaviour b in logic.GetComponents<MonoBehaviour>())
                    if (b != null && b.GetType().Name == "ProceduralObjectsLogic" && b.GetType().Assembly.GetType("ProceduralObjects.Ours") == null) return b;
                return null;
            }
        }
    }
}
