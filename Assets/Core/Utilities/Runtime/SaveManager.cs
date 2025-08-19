using System;
using System.Collections.Generic;
using System.Threading;
using UniRx;
using UnityEngine;

namespace Core.Runtime.Utilities
{
    public interface ISaveObject
    {
        void OnBeforeSave();
        void OnAfterLoad();
    }

    public interface IStorageProvider
    {
        GlobalSave Load(string fileName);
        void Save(GlobalSave save, string fileName);
        void Delete(string fileName);
        bool UseThreads();
    }

    public sealed class GlobalSave
    {
        private readonly Dictionary<int, ISaveObject> _objects = new Dictionary<int, ISaveObject>();
        public float GameTime { get; private set; }
        public DateTime LastExitTime { get; private set; }

        public void Init(float time)
        {
            GameTime = time;
        }

        public void SetGameTime(float time)
        {
            GameTime = time;
        }

        public void Flush(bool updateExitTime)
        {
            foreach (var kv in _objects) kv.Value.OnBeforeSave();
            if (updateExitTime) LastExitTime = DateTime.UtcNow;
        }

        public T GetSave<T>(int key) where T : ISaveObject, new()
        {
            if (_objects.TryGetValue(key, out var obj)) return (T)obj;
            var created = new T();
            _objects[key] = created;
            return created;
        }

        public void Info()
        {
            DebugManager.Log($"Save Info | Objects: {_objects.Count} | GameTime: {GameTime} | LastExit: {LastExitTime:o}", DebugManager.MessageType.Log);
        }
    }

    public struct MarkSaveDirty { }
    public struct RequestSave { public bool Force; public bool UseThreads; }
    public struct SaveLoaded { }

    public static class SaveManager
    {
        private const string SaveFileName = "save";

        private static IStorageProvider _storage;
        private static GlobalSave _globalSave;
        private static bool _initialized;
        private static bool _useThreads;
        private static bool _enableDebug;
        private static IDisposable _autoSaveSub;
        private static readonly ReactiveProperty<bool> _isLoaded = new ReactiveProperty<bool>(false);
        private static readonly ReactiveProperty<bool> _isDirty = new ReactiveProperty<bool>(false);
        private static readonly CompositeDisposable _busDisposables = new CompositeDisposable();

        public static IReadOnlyReactiveProperty<bool> IsLoaded => _isLoaded;
        public static IReadOnlyReactiveProperty<bool> IsDirty => _isDirty;
        public static float GameTime => _globalSave != null ? _globalSave.GameTime : 0f;
        public static DateTime LastExitTime => _globalSave != null ? _globalSave.LastExitTime : DateTime.MinValue;

        public static void Init(IStorageProvider storageProvider, float autoSaveSeconds = 30f, bool clearSave = false, float overrideTime = -1f, bool useThreads = true, bool enableDebug = false)
        {
            if (_initialized) return;
            _storage = storageProvider;
            _useThreads = useThreads;
            _enableDebug = enableDebug;

            MessageBroker.Default.Receive<MarkSaveDirty>()
                .Subscribe(_ => MarkDirty())
                .AddTo(_busDisposables);

            MessageBroker.Default.Receive<RequestSave>()
                .Subscribe(req => Save(req.Force, req.UseThreads))
                .AddTo(_busDisposables);

            if (autoSaveSeconds > 0f)
            {
                _autoSaveSub = Observable.Interval(TimeSpan.FromSeconds(autoSaveSeconds))
                    .Where(_ => _isLoaded.Value && _isDirty.Value)
                    .Subscribe(_ => Save());
            }

            Application.focusChanged += OnFocusChanged;
            Application.quitting += OnQuitting;

            var now = overrideTime >= 0f ? overrideTime : Time.time;
            if (clearSave) InitClear(now);
            else Load(now);

            _initialized = true;
        }

        public static void MarkDirty()
        {
            _isDirty.Value = true;
            if (_enableDebug) DebugManager.Log("SaveManager: MarkDirty", DebugManager.MessageType.Log);
        }

        public static void SetGameTime(float time)
        {
            if (_globalSave == null) return;
            _globalSave.SetGameTime(time);
            MarkDirty();
        }

        public static T GetSave<T>(int key) where T : ISaveObject, new()
        {
            if (!_isLoaded.Value)
            {
                DebugManager.Log("SaveManager: Save not loaded", DebugManager.MessageType.Error);
                return default;
            }
            return _globalSave.GetSave<T>(key);
        }

        public static T GetSave<T>(string uniqueId) where T : ISaveObject, new()
        {
            if (string.IsNullOrEmpty(uniqueId))
            {
                DebugManager.Log("SaveManager: uniqueId is null or empty", DebugManager.MessageType.Error);
                return default;
            }
            return GetSave<T>(uniqueId.GetHashCode());
        }

        public static void Save(bool forceSave = false, bool? useThreads = null)
        {
            if (!_isLoaded.Value || _globalSave == null) return;
            if (!forceSave && !_isDirty.Value) return;

            _globalSave.Flush(true);

            var threaded = useThreads ?? _useThreads;
            if (threaded && _storage.UseThreads())
            {
                var t = new Thread(() => _storage.Save(_globalSave, SaveFileName));
                t.Start();
            }
            else
            {
                _storage.Save(_globalSave, SaveFileName);
            }

            if (_enableDebug) DebugManager.Log("SaveManager: Saved", DebugManager.MessageType.Log);
            _isDirty.Value = false;
        }

        public static GlobalSave GetSnapshot()
        {
            var temp = _storage.Load(SaveFileName);
            temp.Init(Time.time);
            return temp;
        }

        public static void PresetsSave(string fullFileName)
        {
            if (_globalSave == null) return;
            _globalSave.Flush(false);
            _storage.Save(_globalSave, fullFileName);
            if (_enableDebug) DebugManager.Log($"SaveManager: Preset saved -> {fullFileName}", DebugManager.MessageType.Log);
        }

        public static void DeleteSaveFile()
        {
            _storage.Delete(SaveFileName);
            if (_enableDebug) DebugManager.Log("SaveManager: Save file deleted", DebugManager.MessageType.Warning);
        }

        public static void PrintInfo()
        {
            _globalSave?.Info();
        }

        public static void Shutdown()
        {
            Save(true);
            _autoSaveSub?.Dispose();
            _busDisposables.Dispose();
            Application.focusChanged -= OnFocusChanged;
            Application.quitting -= OnQuitting;
            _globalSave = null;
            _storage = null;
            _isLoaded.Value = false;
            _isDirty.Value = false;
            _initialized = false;
        }

        private static void InitClear(float time)
        {
            _globalSave = new GlobalSave();
            _globalSave.Init(time);
            _isLoaded.Value = true;
            _isDirty.Value = false;
            if (_enableDebug) DebugManager.Log("SaveManager: Clear save created", DebugManager.MessageType.Log);
            MessageBroker.Default.Publish(new SaveLoaded());
        }

        private static void Load(float time)
        {
            if (_isLoaded.Value) return;
            _globalSave = _storage.Load(SaveFileName) ?? new GlobalSave();
            _globalSave.Init(time);
            _isLoaded.Value = true;
            _isDirty.Value = false;
            if (_enableDebug) DebugManager.Log("SaveManager: Save loaded", DebugManager.MessageType.Log);
            MessageBroker.Default.Publish(new SaveLoaded());
        }

        private static void OnFocusChanged(bool focus)
        {
#if !UNITY_EDITOR
            if (!focus) Save();
#endif
        }

        private static void OnQuitting()
        {
            Save(true);
        }
    }
}
