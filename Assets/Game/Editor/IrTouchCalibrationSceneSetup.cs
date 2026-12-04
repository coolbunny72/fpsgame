using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FPSGame.EditorTools
{
    /// <summary>
    /// Creates the IR touch calibration scene and keeps it in player Build Settings with MainMenu.
    /// </summary>
    public static class IrTouchCalibrationSceneSetup
    {
        public const string ScenePath = IrTouchCalibration.ScenePath;

        /// <summary>
        /// Ensures the calibration scene asset + Build Settings entry exist.
        /// Does not open the scene (calibration is opened from the in-game main menu icon).
        /// </summary>
        [MenuItem("FPSGame/Ensure IR Touch Calibration Scene Asset", priority = 21)]
        public static void EnsureFromMenu()
        {
            EnsureScene(openAfterCreate: false);
            EnsureInBuildSettings();
            Debug.Log($"[FPSGame] IR Touch calibration scene asset ready (not opened): {ScenePath}");
        }

        [InitializeOnLoadMethod]
        static void AutoEnsure()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                // Only create if missing; do not steal the active scene on editor load.
                // Never overwrite an existing scene asset — only ensure Build Settings entry.
                EnsureInBuildSettings();
            };
        }

        public static void EnsureScene(bool openAfterCreate)
        {
            EnsureFolder("Assets/Game/Scenes");
            if (!File.Exists(ScenePath))
                CreateSceneAssetWithoutStealingFocus();

            if (openAfterCreate && File.Exists(ScenePath))
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void CreateSceneAssetWithoutStealingFocus()
        {
            EnsureFolder("Assets/Game/Scenes");
            if (File.Exists(ScenePath)) return;

            string previousPath = SceneManager.GetActiveScene().path;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            var camGo = new GameObject("IrTouchCamera");
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.06f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.tag = "MainCamera";
            camGo.AddComponent<AudioListener>();

            var root = new GameObject("IrTouchCalibration");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<IrTouchCalibrationController>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.Refresh();
            Debug.Log($"[FPSGame] Created {ScenePath}");

            // Restore prior scene if Unity left us on an unexpected setup.
            if (!string.IsNullOrEmpty(previousPath)
                && File.Exists(previousPath)
                && !PathsEqual(SceneManager.GetActiveScene().path, previousPath))
            {
                EditorSceneManager.OpenScene(previousPath, OpenSceneMode.Single);
            }
        }

        public static void EnsureInBuildSettings()
        {
            var list = new List<EditorBuildSettingsScene>();
            bool hasMenu = false;
            bool hasIr = false;

            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s == null || string.IsNullOrEmpty(s.path)) continue;
                string path = s.path.Replace('\\', '/');
                if (PathsEqual(path, RoundToolsWindow.MainMenuScenePath))
                {
                    list.Add(new EditorBuildSettingsScene(RoundToolsWindow.MainMenuScenePath, true));
                    hasMenu = true;
                }
                else if (PathsEqual(path, ScenePath))
                {
                    list.Add(new EditorBuildSettingsScene(ScenePath, true));
                    hasIr = true;
                }
                else
                {
                    // Keep any other non-round utility scenes the user may have added.
                    list.Add(s);
                }
            }

            if (!hasMenu && File.Exists(RoundToolsWindow.MainMenuScenePath))
                list.Insert(0, new EditorBuildSettingsScene(RoundToolsWindow.MainMenuScenePath, true));
            if (!hasIr && File.Exists(ScenePath))
                list.Add(new EditorBuildSettingsScene(ScenePath, true));

            EditorBuildSettings.scenes = list.ToArray();
        }

        static bool PathsEqual(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
            return string.Equals(a.Replace('\\', '/'), b.Replace('\\', '/'), System.StringComparison.OrdinalIgnoreCase);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parts = path.Split('/');
            var cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                var next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
