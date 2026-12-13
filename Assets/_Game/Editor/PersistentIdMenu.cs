using Assets._Game.Scripts.Shared;
using UnityEditor;

public static class PersistentIdMenu
{
    [MenuItem("Tools/Ids/Sync All Ids")]
    public static void SyncAll()
    {
        var assetCount = DefinitionIdSync.SyncAllAssets();
        var sceneCount = SpawnSpotMarkerIdSync.SyncAllScenes();
        SLog.Info($"Updated ids in {assetCount} definition assets and {sceneCount} scenes.");
    }
}
