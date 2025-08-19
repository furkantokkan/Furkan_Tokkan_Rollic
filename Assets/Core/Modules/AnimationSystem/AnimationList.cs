using System.Collections.Generic;
using UnityEngine;

namespace Core.AnimationSystem
{
    /// <summary>
    /// Holds animation state names and provides methods to play them randomly.
    /// </summary>
    [System.Serializable]
    public class AnimationList
    {
        [Tooltip("Animator state/clip names that exist in the controller")]
        [SerializeField] private string[] animationStateNames;

        private AnimationEntry[] _entries;
        private Animator _animator;
        private Dictionary<string, float> _clipLengthCache;

        public int Count => _entries?.Length ?? 0;

        public void Initialize(Animator animator)
        {
            _animator = animator;
            _clipLengthCache = new Dictionary<string, float>(32);

            if (animationStateNames == null || animationStateNames.Length == 0)
            {
                _entries = System.Array.Empty<AnimationEntry>();
                return;
            }

            _entries = new AnimationEntry[animationStateNames.Length];
            for (int i = 0; i < animationStateNames.Length; i++)
                _entries[i] = new AnimationEntry(animationStateNames[i]);

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                foreach (var clip in _animator.runtimeAnimatorController.animationClips)
                    if (clip != null && !_clipLengthCache.ContainsKey(clip.name))
                        _clipLengthCache.Add(clip.name, clip.length);
            }
        }

        public float GetAnimationLength(string stateName)
        {
            if (string.IsNullOrEmpty(stateName) || _animator == null)
                return 0f;

            if (_clipLengthCache != null && _clipLengthCache.TryGetValue(stateName, out var len))
                return len;

            var controller = _animator.runtimeAnimatorController;
            if (controller == null) return 0f;

            foreach (var clip in controller.animationClips)
            {
                if (clip != null && clip.name == stateName)
                {
                    _clipLengthCache[stateName] = clip.length;
                    return clip.length;
                }
            }

            return 0f;
        }

        public bool TryPlay(string stateName, int layer = 0, float normalizedTime = 0f)
        {
            if (_animator == null || string.IsNullOrEmpty(stateName)) return false;
            _animator.Play(stateName, layer, normalizedTime);
            return true;
        }

        public void PlayRandom()
        {
            if (!TryGetRandom(out var entry)) return;
            _animator.Play(entry.StateName);
        }

        public void PlayRandom(out AnimationEntry entry)
        {
            if (!TryGetRandom(out entry)) return;
            _animator.Play(entry.StateName);

            if (entry.Length <= 0f)
            {
                var len = GetAnimationLength(entry.StateName);
                for (int i = 0; i < _entries.Length; i++)
                {
                    if (_entries[i].StateName == entry.StateName)
                    {
                        _entries[i] = new AnimationEntry(entry.StateName, len);
                        entry = _entries[i];
                        break;
                    }
                }
            }
        }

        public bool TryPlayRandom(out AnimationEntry entry, int layer = 0, float crossFade = 0f)
        {
            entry = default;
            if (!TryGetRandom(out entry)) return false;

            if (crossFade > 0f)
                _animator.CrossFade(entry.StateName, crossFade, layer, 0f);
            else
                _animator.Play(entry.StateName, layer, 0f);

            if (entry.Length <= 0f)
            {
                var len = GetAnimationLength(entry.StateName);
                for (int i = 0; i < _entries.Length; i++)
                {
                    if (_entries[i].StateName == entry.StateName)
                    {
                        _entries[i] = new AnimationEntry(entry.StateName, len);
                        entry = _entries[i];
                        break;
                    }
                }
            }

            return true;
        }

        private bool TryGetRandom(out AnimationEntry entry)
        {
            entry = default;
            if (_entries == null || _entries.Length == 0) return false;

            for (int guard = 0; guard < 8; guard++)
            {
                int idx = Random.Range(0, _entries.Length);
                if (_entries[idx].IsValid)
                {
                    entry = _entries[idx];
                    return true;
                }
            }

            return false;
        }
    }
}
