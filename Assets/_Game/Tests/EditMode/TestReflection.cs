using System;
using System.Reflection;

namespace Assets._Game.Tests.EditMode
{
    public static class TestReflection
    {
        public static void SetAutoProperty(object target, string propertyName, object value)
        {
            var fieldName = $"<{propertyName}>k__BackingField";
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }

            throw new MissingFieldException(target.GetType().Name, fieldName);
        }

        public static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(target.GetType().Name, fieldName);
            field.SetValue(target, value);
        }
    }
}
