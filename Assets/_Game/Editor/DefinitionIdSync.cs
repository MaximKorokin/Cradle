using Assets._Game.Scripts.Shared;
using System;
using UnityEditor;

public sealed class DefinitionIdSync : AssetPostprocessor
{
    private const string AssetExtension = ".asset";

    public static int SyncAllAssets()
    {
        var changedCount = 0;
        var guids = AssetDatabase.FindAssets($"t:{nameof(GuidScriptableObject)}");
        for (int i = 0; i < guids.Length; i++)
        {
            if (SyncAsset(AssetDatabase.GUIDToAssetPath(guids[i])))
            {
                changedCount++;
            }
        }
        return changedCount;
    }

    private static void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        for (int i = 0; i < importedAssets.Length; i++)
        {
            if (importedAssets[i].EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase))
            {
                SyncAsset(importedAssets[i]);
            }
        }
    }

    private static bool SyncAsset(string path)
    {
        if (!typeof(GuidScriptableObject).IsAssignableFrom(AssetDatabase.GetMainAssetTypeAtPath(path)))
        {
            return false;
        }

        var asset = AssetDatabase.LoadAssetAtPath<GuidScriptableObject>(path);
        if (!PersistentIdWriter.Write(asset, GuidScriptableObject.IdPropertyName, AssetDatabase.AssetPathToGUID(path)))
        {
            return false;
        }

        AssetDatabase.SaveAssetIfDirty(asset);
        return true;
    }
}
