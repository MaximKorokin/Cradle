using Assets._Game.Scripts.Shared;
using UnityEditor;
using UnityEngine;

public static class PersistentIdWriter
{
    public static bool Write(Object target, string propertyName, string id)
    {
        using var serializedObject = new SerializedObject(target);
        var property = serializedObject.FindProperty(propertyName);
        if (property == null)
        {
            SLog.Error($"{target.GetType().Name} '{target.name}' has no serialized property '{propertyName}'.");
            return false;
        }
        if (property.stringValue == id)
        {
            return false;
        }

        property.stringValue = id;
        serializedObject.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return true;
    }
}
