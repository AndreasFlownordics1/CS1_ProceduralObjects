using System.Collections;
using ColossalFramework.UI;
using CS1ProceduralObjects.InGame;
using UnityEngine;
using Input = CS1ProceduralObjects.Input;

namespace ProceduralObjects
{
    /// <summary>The class by which our own small file is known. That file itself is not in Unity.</summary>
    public static class Ours { }

    /// <summary>What it puts in the city for Move It and Find It. The old mod has one with the same name.</summary>
    public class ProceduralObjectsLogic : MonoBehaviour { }
}

namespace Bench
{
    /// <summary>What it takes to let the test for the game (tests/ingame) run in Unity.</summary>
    public abstract class GameRunTest : HandTest
    {
        /// <summary>Some of the game's own props whose shape Unity does not tell.</summary>
        protected static readonly string[] Closed = { "bus-stop", "small-fountain", "large-fountain", "park_table_set_01", "beergarden_bench", "oil-barrel-pile", "high-bench", "oil-barrel", "bus-stop-sign", "high-table-set", "park_tableset_02", "rider_statue" };

        /// <summary>The city's own time goes on when it is not paused.</summary>
        protected class Clock : MonoBehaviour
        {
            private void Update()
            {
                SimulationManager city = SimulationManager.instance;
                city.m_simulationTimeDelta = city.SimulationPaused ? 0f : Time.deltaTime;
            }
        }

        /// <summary>In the game our small file has put this in the city. The test may not take it for the old mod.</summary>
        protected static void PutSmallFile() { new GameObject("Logic_ProceduralObjects").AddComponent<ProceduralObjects.ProceduralObjectsLogic>(); }

        protected IEnumerator PressKeys()
        {
            Input.Keys = new KeyCode[] { KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.F7 };
            Input.PressedAt = Time.frameCount + 1;
            yield return Frames(3);
            Input.Keys = new KeyCode[0];
            yield return Frames(2);
        }

        /// <summary>Whether the window on the screen has these words in it. A 1 has a second space after it there.</summary>
        protected static bool Tells(string words) { return Window != null && Find<UILabel>(Window, delegate(UILabel l) { return l.text.Replace("  ", " ").Contains(words); }) != null; }

        /// <summary>There is no screen here, so the picture comes from the camera, and from that of the interface while the panel is open.</summary>
        protected Texture2D Picture()
        {
            Camera camera = Land.Camera;
            camera.Render();
            if (S != null && S.IsOpen)
            {
                GameObject over = GameObject.Find("CS1_ProceduralObjects_Overlay");
                if (over != null) over.GetComponent<Camera>().Render();
                Screen.Camera.clearFlags = CameraClearFlags.Depth;
                Screen.Camera.Render();
            }
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = camera.targetTexture;
            Texture2D t = new Texture2D(camera.targetTexture.width, camera.targetTexture.height, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0, false);
            t.Apply(false);
            RenderTexture.active = before;
            return t;
        }
    }
}
