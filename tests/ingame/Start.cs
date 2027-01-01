using ICities;
using UnityEngine;

namespace CS1ProceduralObjects.InGame
{
    /// <summary>
    /// A file of its own that is only installed for a test in the game (install.ps1 -WithTest), so nothing of it is in the mod. It waits for
    /// Ctrl + Shift + F7 in an open city. The same keys again end the test.
    /// </summary>
    public class Start : LoadingExtensionBase
    {
        public override void OnCreated(ILoading loading)
        {
            base.OnCreated(loading);
            // The mod can be turned on while a city is open.
            if (loading.loadingComplete) Keys.Listen();
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            Keys.Listen();
        }

        public override void OnLevelUnloading()
        {
            Keys.Stop();
            base.OnLevelUnloading();
        }
    }

    public sealed class Keys : MonoBehaviour
    {
        private static Keys _one;

        public static void Listen() { if (_one == null) _one = new GameObject("CS1_ProceduralObjects_Test").AddComponent<Keys>(); }

        public static void Stop()
        {
            if (_one != null) Destroy(_one.gameObject);
            _one = null;
        }

        private void Update()
        {
            bool held = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            // Without the mod there is nothing to test.
            if (!held || !Input.GetKeyDown(KeyCode.F7) || Controller.Current == null) return;
            GameRun run = GetComponent<GameRun>();
            if (run == null) gameObject.AddComponent<GameRun>(); else run.Stop();
        }
    }
}
