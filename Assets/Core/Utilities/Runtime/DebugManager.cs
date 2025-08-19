using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Core.Runtime.Utilities
{
    public static class DebugManager
    {
        public static void Log(string message, MessageType messageType, Object context = null)
        {
#if UNITY_EDITOR
            switch (messageType)
            {
                case MessageType.Log:
                    Debug.Log(message, context);
                    break;
                case MessageType.Warning:
                    Debug.LogWarning(message, context);
                    break;
                case MessageType.Error:
                    Debug.LogError(message, context);
                    break;
            }
#endif
        }

        public enum MessageType
        {
            Log,
            Warning,
            Error
        }

    }
}

