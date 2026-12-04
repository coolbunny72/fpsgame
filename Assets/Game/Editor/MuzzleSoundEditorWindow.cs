using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FPSGame.EditorTools
{
    /// <summary>
    /// Pick fire + impact clips per muzzle type (not part of Round Tools).
    /// </summary>
    public class MuzzleSoundEditorWindow : EditorWindow
    {
        const string CatalogAssetPath = "Assets/Game/Resources/MuzzleSoundCatalog.asset";
        const string EffectSoundsFolder = "Assets/Game/Resources/EffectSounds";
        const string MuzzlePrefabsFolder = "Assets/Game/Prefabs/Effects";

        static readonly string[] DefaultMuzzleTypes =
        {
            "FX_Handgun01_Muzzle",
            "FX_Handgun02_Muzzle",
            "FX_Handgun03_Muzzle",
            "FX_Handgun04_Muzzle",
            "FX_Boss_Muzzle",
            "FX_Player_Muzzle"
        };

        MuzzleSoundCatalog m_Catalog;
        Vector2 m_Scroll;
        Dictionary<string, AudioClip> m_ClipCache;

        [MenuItem("FPSGame/Muzzle Sounds", priority = 11)]
        public static void Open()
        {
            var window = GetWindow<MuzzleSoundEditorWindow>("Muzzle Sounds");
            window.minSize = new Vector2(520f, 320f);
            window.EnsureCatalog();
            window.Show();
        }

        void OnEnable() => EnsureCatalog();

        void OnFocus() => EnsureCatalog();

        void EnsureCatalog()
        {
            m_Catalog = AssetDatabase.LoadAssetAtPath<MuzzleSoundCatalog>(CatalogAssetPath);
            if (m_Catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CatalogAssetPath)
                    ?? "Assets/Game/Resources");
                m_Catalog = ScriptableObject.CreateInstance<MuzzleSoundCatalog>();
                AssetDatabase.CreateAsset(m_Catalog, CatalogAssetPath);
                SeedDefaults(m_Catalog);
                EditorUtility.SetDirty(m_Catalog);
                AssetDatabase.SaveAssets();
                Debug.Log($"[FPSGame] Created {CatalogAssetPath}");
            }
            else
            {
                EnsureKnownMuzzleRows(m_Catalog);
            }

            MuzzleSoundCatalog.InvalidateCache();
            Repaint();
        }

        void OnGUI()
        {
            if (m_Catalog == null) EnsureCatalog();
            if (m_Catalog == null)
            {
                EditorGUILayout.HelpBox("Could not load or create MuzzleSoundCatalog.", MessageType.Error);
                return;
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Muzzle sound mapping", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Assign a fire clip and impact clip for each muzzle type.\n" +
                "Muzzle type matches the muzzleFlashPrefab name on enemies.\n" +
                "Saved to Resources/MuzzleSoundCatalog.asset — used at runtime.",
                MessageType.Info);
            EditorGUILayout.Space(6f);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Rescan muzzle prefabs", GUILayout.Height(28f)))
                {
                    EnsureKnownMuzzleRows(m_Catalog);
                    EditorUtility.SetDirty(m_Catalog);
                    AssetDatabase.SaveAssets();
                }
                if (GUILayout.Button("Restore defaults", GUILayout.Height(28f)))
                {
                    SeedDefaults(m_Catalog, overwriteClips: true);
                    EditorUtility.SetDirty(m_Catalog);
                    AssetDatabase.SaveAssets();
                }
            }

            EditorGUILayout.Space(8f);

            // Header
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Muzzle type", EditorStyles.boldLabel, GUILayout.Width(180f));
                GUILayout.Label("Fire clip", EditorStyles.boldLabel, GUILayout.MinWidth(140f));
                GUILayout.Label("Impact clip", EditorStyles.boldLabel, GUILayout.MinWidth(140f));
                GUILayout.Label("", GUILayout.Width(28f));
            }

            m_Scroll = EditorGUILayout.BeginScrollView(m_Scroll);
            SerializedObject so = new SerializedObject(m_Catalog);
            so.Update();
            var entriesProp = so.FindProperty("entries");

            for (int i = 0; i < entriesProp.arraySize; i++)
            {
                var entry = entriesProp.GetArrayElementAtIndex(i);
                var typeProp = entry.FindPropertyRelative("muzzleType");
                var fireProp = entry.FindPropertyRelative("fireClip");
                var impactProp = entry.FindPropertyRelative("impactClip");

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginChangeCheck();
                    EditorGUILayout.PropertyField(typeProp, GUIContent.none, GUILayout.Width(180f));
                    EditorGUILayout.PropertyField(fireProp, GUIContent.none, GUILayout.MinWidth(140f));
                    EditorGUILayout.PropertyField(impactProp, GUIContent.none, GUILayout.MinWidth(140f));
                    if (GUILayout.Button("X", GUILayout.Width(28f)))
                    {
                        entriesProp.DeleteArrayElementAtIndex(i);
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(m_Catalog);
                        break;
                    }
                    if (EditorGUI.EndChangeCheck())
                    {
                        so.ApplyModifiedProperties();
                        EditorUtility.SetDirty(m_Catalog);
                        MuzzleSoundCatalog.InvalidateCache();
                    }
                }
            }

            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space(6f);
            if (GUILayout.Button("Add muzzle type", GUILayout.Height(28f)))
            {
                int idx = entriesProp.arraySize;
                entriesProp.InsertArrayElementAtIndex(idx);
                var added = entriesProp.GetArrayElementAtIndex(idx);
                added.FindPropertyRelative("muzzleType").stringValue = "FX_New_Muzzle";
                added.FindPropertyRelative("fireClip").objectReferenceValue = null;
                added.FindPropertyRelative("impactClip").objectReferenceValue = null;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(m_Catalog);
            }

            if (GUILayout.Button("Save", GUILayout.Height(32f)))
            {
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(m_Catalog);
                AssetDatabase.SaveAssets();
                MuzzleSoundCatalog.InvalidateCache();
                Debug.Log("[FPSGame] Muzzle sound catalog saved.");
            }
        }

        void EnsureKnownMuzzleRows(MuzzleSoundCatalog catalog)
        {
            var names = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var name in DefaultMuzzleTypes)
                names.Add(name);

            foreach (var guid in AssetDatabase.FindAssets("t:Prefab FX_", new[] { MuzzlePrefabsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var file = Path.GetFileNameWithoutExtension(path);
                if (file.EndsWith("_Muzzle", System.StringComparison.OrdinalIgnoreCase))
                    names.Add(file);
            }

            bool dirty = false;
            foreach (var name in names)
            {
                if (catalog.Find(name) != null) continue;
                var entry = catalog.GetOrCreate(name);
                ApplyDefaultClips(entry, name, overwrite: false);
                dirty = true;
            }

            if (dirty)
            {
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
        }

        void SeedDefaults(MuzzleSoundCatalog catalog, bool overwriteClips = false)
        {
            if (catalog.entries == null)
                catalog.entries = new List<MuzzleSoundEntry>();

            foreach (var name in DefaultMuzzleTypes)
            {
                var entry = catalog.GetOrCreate(name);
                ApplyDefaultClips(entry, name, overwriteClips);
            }
        }

        void ApplyDefaultClips(MuzzleSoundEntry entry, string muzzleType, bool overwrite)
        {
            if (entry == null) return;

            string fireName = "shot-robots";
            if (muzzleType.IndexOf("Handgun01", System.StringComparison.OrdinalIgnoreCase) >= 0)
                fireName = "shot-blue";
            else if (muzzleType.IndexOf("Boss", System.StringComparison.OrdinalIgnoreCase) >= 0)
                fireName = "shot-boss";
            else if (muzzleType.IndexOf("Player", System.StringComparison.OrdinalIgnoreCase) >= 0)
                fireName = "shot-user";

            const string impactName = "explode-self-destruct";

            if (overwrite || entry.fireClip == null)
                entry.fireClip = FindEffectClip(fireName);
            if (overwrite || entry.impactClip == null)
                entry.impactClip = FindEffectClip(impactName);
        }

        AudioClip FindEffectClip(string fileNameNoExt)
        {
            m_ClipCache ??= new Dictionary<string, AudioClip>(System.StringComparer.OrdinalIgnoreCase);
            if (m_ClipCache.TryGetValue(fileNameNoExt, out var cached) && cached != null)
                return cached;

            string[] exts = { ".wav", ".mp3", ".ogg" };
            foreach (var ext in exts)
            {
                var path = $"{EffectSoundsFolder}/{fileNameNoExt}{ext}";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    m_ClipCache[fileNameNoExt] = clip;
                    return clip;
                }
            }

            // Fallback: any matching name under EffectSounds.
            foreach (var guid in AssetDatabase.FindAssets(fileNameNoExt + " t:AudioClip", new[] { EffectSoundsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip != null)
                {
                    m_ClipCache[fileNameNoExt] = clip;
                    return clip;
                }
            }

            return null;
        }
    }
}
