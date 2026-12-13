using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Scripts.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class PersistentIdTests
    {
        private const string TempFolderName = "PersistentIdTestsTemp";
        private const string TempFolder = "Assets/" + TempFolderName;

        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            AssetDatabase.CreateFolder("Assets", TempFolderName);
        }

        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid())
            {
                // The only open scene cannot be closed, so replace it to release the scene file before deleting it
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                _scene = default;
            }
            AssetDatabase.DeleteAsset(TempFolder);
        }

        [Test]
        public void CreateAsset_Definition_IdIsAssetGuid()
        {
            var path = $"{TempFolder}/Entrance.asset";
            var definition = ScriptableObject.CreateInstance<LocationEntranceDefinition>();

            AssetDatabase.CreateAsset(definition, path);

            Assert.AreEqual(AssetDatabase.AssetPathToGUID(path), definition.Id);
        }

        [Test]
        public void CopyAsset_Definition_CopyIdIsItsOwnAssetGuid()
        {
            var path = $"{TempFolder}/Entrance.asset";
            var copyPath = $"{TempFolder}/EntranceCopy.asset";
            var definition = ScriptableObject.CreateInstance<LocationEntranceDefinition>();
            AssetDatabase.CreateAsset(definition, path);

            AssetDatabase.CopyAsset(path, copyPath);

            var copy = AssetDatabase.LoadAssetAtPath<LocationEntranceDefinition>(copyPath);
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(copyPath), copy.Id);
            Assert.AreNotEqual(definition.Id, copy.Id);
        }

        [Test]
        public void SyncAllAssets_StaleDefinitionId_RestoresAssetGuid()
        {
            var path = $"{TempFolder}/Entrance.asset";
            var definition = ScriptableObject.CreateInstance<LocationEntranceDefinition>();
            AssetDatabase.CreateAsset(definition, path);
            PersistentIdWriter.Write(definition, GuidScriptableObject.IdPropertyName, "stale");

            DefinitionIdSync.SyncAllAssets();

            Assert.AreEqual(AssetDatabase.AssetPathToGUID(path), definition.Id);
        }

        [Test]
        public void CreateInstance_Definition_GetsGeneratedId()
        {
            var definition = ScriptableObject.CreateInstance<LocationEntranceDefinition>();

            var id = definition.Id;

            Object.DestroyImmediate(definition);
            Assert.IsFalse(string.IsNullOrWhiteSpace(id));
        }

        [Test]
        public void SaveScene_DuplicatedMarker_EachMarkerGetsItsOwnLocalId()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(_scene, $"{TempFolder}/Markers.unity");
            var originalObject = new GameObject("Spot");
            var original = originalObject.AddComponent<EntitySpawnSpotMarker>();
            EditorSceneManager.SaveScene(_scene);
            var originalId = original.Id;
            var copy = Object.Instantiate(originalObject).GetComponent<EntitySpawnSpotMarker>();

            EditorSceneManager.SaveScene(_scene);

            Assert.AreEqual(ExpectedId(original), originalId);
            Assert.AreEqual(originalId, original.Id);
            Assert.AreEqual(ExpectedId(copy), copy.Id);
            Assert.AreNotEqual(original.Id, copy.Id);
            Assert.IsFalse(_scene.isDirty);
        }

        [Test]
        public void SaveScene_TwoInstancesOfOnePrefab_EachMarkerGetsItsOwnId()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(_scene, $"{TempFolder}/Markers.unity");
            var template = new GameObject("Spot");
            template.AddComponent<EntitySpawnSpotMarker>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(template, $"{TempFolder}/Spot.prefab");
            Object.DestroyImmediate(template);
            var first = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<EntitySpawnSpotMarker>();
            var second = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<EntitySpawnSpotMarker>();

            EditorSceneManager.SaveScene(_scene);

            Assert.AreEqual(ExpectedId(first), first.Id);
            Assert.AreEqual(ExpectedId(second), second.Id);
            Assert.AreNotEqual(first.Id, second.Id);
        }

        [Test]
        public void SaveScene_FirstSaveOfNewScene_FileHasMarkerId()
        {
            var path = $"{TempFolder}/Markers.unity";
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Spot").AddComponent<EntitySpawnSpotMarker>();

            EditorSceneManager.SaveScene(_scene, path);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var marker = _scene.GetRootGameObjects()[0].GetComponent<EntitySpawnSpotMarker>();
            Assert.IsFalse(string.IsNullOrWhiteSpace(marker.Id));
            Assert.AreEqual(ExpectedId(marker), marker.Id);
        }

        [Test]
        public void SyncScene_UnloadedScene_ReturnsFalse()
        {
            _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(_scene, $"{TempFolder}/Loaded.unity");
            var unloadedScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            EditorSceneManager.SaveScene(unloadedScene, $"{TempFolder}/Unloaded.unity");
            EditorSceneManager.CloseScene(unloadedScene, false);

            var changed = SpawnSpotMarkerIdSync.SyncScene(unloadedScene);

            Assert.IsFalse(changed);
        }

        [Test]
        public void FormatSceneObjectId_PlainObject_ReturnsLocalId()
        {
            Assert.IsTrue(GlobalObjectId.TryParse("GlobalObjectId_V1-2-0123456789abcdef0123456789abcdef-123-0", out var globalId));

            var id = SpawnSpotMarkerIdSync.FormatSceneObjectId(globalId);

            Assert.AreEqual("123", id);
        }

        [Test]
        public void FormatSceneObjectId_PrefabInstance_AppendsPrefabInstanceId()
        {
            Assert.IsTrue(GlobalObjectId.TryParse("GlobalObjectId_V1-2-0123456789abcdef0123456789abcdef-123-456", out var globalId));

            var id = SpawnSpotMarkerIdSync.FormatSceneObjectId(globalId);

            Assert.AreEqual("123_456", id);
        }

        private static string ExpectedId(EntitySpawnSpotMarker marker)
        {
            return SpawnSpotMarkerIdSync.FormatSceneObjectId(GlobalObjectId.GetGlobalObjectIdSlow(marker));
        }
    }
}
