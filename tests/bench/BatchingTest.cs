using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Bench
{
    /// <summary>
    /// Builds two empty games, with and without Unity's own joining of small meshes, so batching.py can find where that setting is stored
    /// and look it up in the real game.
    /// </summary>
    public static class BatchingTest
    {
        public static void Run()
        {
            string report = "";
            try
            {
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene), "Assets/Empty.unity");
                foreach (bool on in new bool[] { false, true })
                {
                    Stage.Batching(on);
                    string place = "Out/batching-" + (on ? "on" : "off");
                    Directory.CreateDirectory(place);
                    report += on + " " + BuildPipeline.BuildPlayer(new string[] { "Assets/Empty.unity" }, place + "/game.exe", BuildTarget.StandaloneWindows64, BuildOptions.None) + "\n";
                }
                Stage.Batching(false);
            }
            catch (Exception e) { report += "EXCEPTION " + e; }
            File.WriteAllText("test.txt", report);
            EditorApplication.Exit(0);
        }
    }
}
