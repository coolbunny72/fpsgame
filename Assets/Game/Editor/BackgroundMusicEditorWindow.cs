using System.IO;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace FPSGame.EditorTools
{
    /// <summary>
    /// Assign AudioClips for main-menu BGM and round-scene BGM (separate random pools).
    /// Does not generate or invent music — drop your own clips into the lists.
    /// </summary>
    public class BackgroundMusicEditorWindow : EditorWindow
    {
        const string CatalogAssetPath = "Assets/Game/Resources/BackgroundMusicCatalog.asset";

        BackgroundMusicCatalog m_Catalog;
        SerializedObject m_Serialized;
        ReorderableList m_MenuList;
        ReorderableList m_RoundList;
        Vector2 m_Scroll;

        [MenuItem("FPSGame/Background Music", priority = 12)]
        public static void Open()
        {
            var window = GetWindow<BackgroundMusicEditorWindow>("Background Music");
            window.minSize = new Vector2(420f, 360f);
            window.EnsureCatalog();
            window.Show();
        }

        void OnEnable() => EnsureCatalog();

        void OnFocus() => EnsureCatalog();

        void EnsureCatalog()
        {
            m_Catalog = AssetDatabase.LoadAssetAtPath<BackgroundMusicCatalog>(CatalogAssetPath);
            if (m_Catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CatalogAssetPath)
                    ?? "Assets/Game/Resources");
                m_Catalog = ScriptableObject.CreateInstance<BackgroundMusicCatalog>();
                AssetDatabase.CreateAsset(m_Catalog, CatalogAssetPath);
                EditorUtility.SetDirty(m_Catalog);
                AssetDatabase.SaveAssets();
                Debug.Log($"[FPSGame] Created {CatalogAssetPath} (empty track pools — assign clips here).");
            }

            m_Serialized = new SerializedObject(m_Catalog);
            RebuildLists();
            BackgroundMusicCatalog.InvalidateCache();
            Repaint();
        }

        void RebuildLists()
        {
            if (m_Serialized == null) return;

            m_MenuList = BuildClipList(
                m_Serialized.FindProperty("mainMenuTracks"),
                "Main menu tracks (random pick each visit)");
            m_RoundList = BuildClipList(
                m_Serialized.FindProperty("roundTracks"),
                "Round tracks (random pick each round start)");
        }

        static ReorderableList BuildClipList(SerializedProperty property, string header)
        {
            var list = new ReorderableList(property.serializedObject, property, true, true, true, true);
            list.drawHeaderCallback = rect => EditorGUI.LabelField(rect, header);
            list.elementHeight = EditorGUIUtility.singleLineHeight + 4f;
            list.drawElementCallback = (rect, index, active, focused) =>
            {
                var element = property.GetArrayElementAtIndex(index);
                rect.y += 2f;
                rect.height = EditorGUIUtility.singleLineHeight;
                EditorGUI.PropertyField(rect, element, GUIContent.none);
            };
            return list;
        }

        void OnGUI()
        {
            if (m_Catalog == null) EnsureCatalog();
            if (m_Catalog == null || m_Serialized == null)
            {
                EditorGUILayout.HelpBox("Could not load or create BackgroundMusicCatalog.", MessageType.Error);
                return;
            }

            m_Serialized.Update();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Background music pools", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Two separate pools:\n" +
                "• Main menu — random track when the menu scene opens\n" +
                "• Rounds — random track when a combat round starts\n\n" +
                "Add your own AudioClip assets. Empty pools play silence.\n" +
                "Saved to Resources/BackgroundMusicCatalog.asset.",
                MessageType.Info);

            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);

            EditorGUILayout.Space(6f);
            EditorGUILayout.PropertyField(
                m_Serialized.FindProperty("mainMenuVolume"),
                new GUIContent("Main menu volume"));
            m_MenuList?.DoLayoutList();

            EditorGUILayout.Space(12f);
            EditorGUILayout.PropertyField(
                m_Serialized.FindProperty("roundVolume"),
                new GUIContent("Round volume"));
            m_RoundList?.DoLayoutList();

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(8f);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Save", GUILayout.Height(32f)))
                    SaveCatalog();
                if (GUILayout.Button("Ping asset", GUILayout.Height(32f), GUILayout.Width(100f)))
                {
                    EditorGUIUtility.PingObject(m_Catalog);
                    Selection.activeObject = m_Catalog;
                }
            }

            if (m_Serialized.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(m_Catalog);
                BackgroundMusicCatalog.InvalidateCache();
            }
        }

        void SaveCatalog()
        {
            m_Serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(m_Catalog);
            AssetDatabase.SaveAssets();
            BackgroundMusicCatalog.InvalidateCache();
            Debug.Log(
                $"[FPSGame] Background music saved — menu tracks: {CountValid(m_Catalog.mainMenuTracks)}, " +
                $"round tracks: {CountValid(m_Catalog.roundTracks)}.");
        }

        static int CountValid(System.Collections.Generic.List<AudioClip> clips)
        {
            if (clips == null) return 0;
            int n = 0;
            for (int i = 0; i < clips.Count; i++)
                if (clips[i] != null) n++;
            return n;
        }
    }
}
