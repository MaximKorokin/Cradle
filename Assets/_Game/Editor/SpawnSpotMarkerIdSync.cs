using Assets._Game.Scripts.Locations.Markers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class SpawnSpotMarkerIdSync
{
    private const string GameRootFolder = "Assets/_Game";

    static SpawnSpotMarkerIdSync()
    {
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorSceneManager.sceneSaved += OnSceneSaved;
    }

    public static bool SyncScene(Scene scene)
    {
        if (!scene.isLoaded)
        {
            return false;
        }

        var changed = false;
        var roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            var markers = roots[i].GetComponentsInChildren<EntitySpawnSpotMarker>(true);
            for (int j = 0; j < markers.Length; j++)
            {
                var globalId = GlobalObjectId.GetGlobalObjectIdSlow(markers[j]);
                if (globalId.targetObjectId == 0)
                {
                    continue;
                }

                changed |= PersistentIdWriter.Write(markers[j], EntitySpawnSpotMarker.IdPropertyName, FormatSceneObjectId(globalId));
            }
        }
        return changed;
    }

    public static int SyncAllScenes()
    {
        var changedCount = 0;
        var guids = AssetDatabase.FindAssets("t:Scene", new[] { GameRootFolder });
        for (int i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var scene = SceneManager.GetSceneByPath(path);
            var isInHierarchy = scene.IsValid();
            var wasLoaded = isInHierarchy && scene.isLoaded;
            var hadUnsavedChanges = wasLoaded && scene.isDirty;
            if (!wasLoaded)
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            }

            if (SyncScene(scene))
            {
                changedCount++;
                // Saving a scene with unsaved edits would also save those edits
                if (hadUnsavedChanges)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                else
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }

            if (!wasLoaded)
            {
                EditorSceneManager.CloseScene(scene, !isInHierarchy);
            }
        }
        return changedCount;
    }

    public static string FormatSceneObjectId(GlobalObjectId globalId)
    {
        // Objects inside different instances of one prefab share the local id of the prefab's source object
        if (globalId.targetPrefabId == 0)
        {
            return globalId.targetObjectId.ToString();
        }
        return $"{globalId.targetObjectId}_{globalId.targetPrefabId}";
    }

    private static void OnSceneSaving(Scene scene, string path)
    {
        SyncScene(scene);
    }

    private static void OnSceneSaved(Scene scene)
    {
        // Objects of a scene saved for the first time get a GlobalObjectId only once the scene file exists,
        // so the file just written lacks their ids
        if (SyncScene(scene))
        {
            EditorSceneManager.SaveScene(scene);
        }
    }
}
