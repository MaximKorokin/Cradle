using Assets._Game.Scripts.Shared.Extensions;
using System.Collections;
using System.Text;
using UnityEngine;

namespace Assets._Game.Scripts.Shared
{
    public static class SLog
    {
        private const string Delimiter = ", ";

        [HideInCallstack]
        public static void Log(object obj)
        {
            if (obj is string)
            {
                Debug.Log(obj);
            }
            else if (obj is IEnumerable enumerable)
            {
                var sb = new StringBuilder();
                foreach (var element in enumerable)
                {
                    sb.Append(element?.ToString());
                    sb.Append(Delimiter);
                }
                if (sb.Length > 0)
                {
                    sb.Remove(sb.Length - Delimiter.Length, Delimiter.Length);
                }
                Debug.Log(sb.ToString());
            }
            else
            {
                Debug.Log(obj);
            }
        }

        [HideInCallstack]
        public static void Log() => Log("");

        [HideInCallstack]
        public static void Log(object obj, params object[] objects) => Log(obj.YieldWith(objects));

        [HideInCallstack]
        public static void Info(object obj, params object[] objects) => Log(obj.YieldWith(objects));

        [HideInCallstack]
        public static void Warn(object obj)
        {
            Debug.LogWarning(obj);
        }

        [HideInCallstack]
        public static void Error(object obj)
        {
            Debug.LogError(obj);
        }

        [HideInCallstack]
        public static void Exception(System.Exception exception)
        {
            Debug.LogException(exception);
        }

        [HideInCallstack]
        public static void Write(object obj, LogLevel logLevel)
        {
            switch (logLevel)
            {
                case LogLevel.Log: Log(obj); break;
                case LogLevel.Warn: Warn(obj); break;
                case LogLevel.Error: Error(obj); break;
            }
        }
    }

    public enum LogLevel
    {
        Log = 10,
        Warn = 20,
        Error = 30,
    }
}
