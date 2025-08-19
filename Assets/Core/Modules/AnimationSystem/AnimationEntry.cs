using System;

namespace Core.AnimationSystem
{
    /// <summary>
    /// Represents a single animation state with its cached length (if available).
    /// </summary>
    [Serializable]
    public struct AnimationEntry
    {
        public string StateName;
        public float Length;

        public AnimationEntry(string stateName, float length = 0f)
        {
            StateName = stateName;
            Length = length;
        }

        public bool IsValid => !string.IsNullOrEmpty(StateName);
        public override string ToString() => $"{StateName} ({(Length > 0 ? Length : -1f)}s)";
    }
}