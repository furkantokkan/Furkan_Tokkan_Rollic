using System;
using System.Collections.Generic;
using UnityEngine;
using UniRx;

namespace Core.ServiceLocator
{
    [DefaultExecutionOrder(-1000)]
    public class UpdateService : MonoBehaviour, IUpdateService
    {
        private readonly List<IUpdatable> _updateObservers = new List<IUpdatable>();
        private readonly List<IFixedUpdatable> _fixedUpdateObservers = new List<IFixedUpdatable>();
        private readonly List<ILateUpdatable> _lateUpdateObservers = new List<ILateUpdatable>();

        private readonly Subject<Unit> _updateStream = new Subject<Unit>();
        private readonly Subject<Unit> _fixedUpdateStream = new Subject<Unit>();
        private readonly Subject<Unit> _lateUpdateStream = new Subject<Unit>();

        public IObservable<Unit> UpdateStream => _updateStream.AsObservable();
        public IObservable<Unit> FixedUpdateStream => _fixedUpdateStream.AsObservable();
        public IObservable<Unit> LateUpdateStream => _lateUpdateStream.AsObservable();

        private int _currentUpdateIndex;
        private bool _isUpdating;

        #region Unity Lifecycle

        private void Update()
        {
            _isUpdating = true;
            
            // Traditional update loop
            for (_currentUpdateIndex = _updateObservers.Count - 1; _currentUpdateIndex >= 0; _currentUpdateIndex--)
            {
                if (_currentUpdateIndex < _updateObservers.Count)
                {
                    var observer = _updateObservers[_currentUpdateIndex];
                    observer?.ManagedUpdate();
                }
            }
            
            _isUpdating = false;
            
            // UniRx stream notification
            _updateStream.OnNext(Unit.Default);
        }
        
        private void FixedUpdate()
        {
            // Traditional fixed update loop
            foreach (var observer in _fixedUpdateObservers)
            {
                observer?.ManagedFixedUpdate();
            }
            
            // UniRx stream notification
            _fixedUpdateStream.OnNext(Unit.Default);
        }
        
        private void LateUpdate()
        {
            // Traditional late update loop
            foreach (var observer in _lateUpdateObservers)
            {
                observer?.ManagedLateUpdate();
            }
            
            // UniRx stream notification
            _lateUpdateStream.OnNext(Unit.Default);
        }

        #endregion

        #region IUpdateService Implementation

        public void RegisterUpdatable(IUpdatable observer)
        {
            if (observer == null) return;

            if (_isUpdating)
            {
                // Safe insertion during iteration
                if (!_updateObservers.Contains(observer))
                {
                    _updateObservers.Insert(0, observer);
                    _currentUpdateIndex++;
                }
            }
            else
            {
                if (!_updateObservers.Contains(observer))
                    _updateObservers.Add(observer);
            }
        }

        public void UnregisterUpdatable(IUpdatable observer)
        {
            if (observer == null) return;

            if (_isUpdating)
            {
                var indexOfObserver = _updateObservers.IndexOf(observer);
                _updateObservers.Remove(observer);

                if (indexOfObserver >= 0 && indexOfObserver <= _currentUpdateIndex)
                {
                    _currentUpdateIndex--;
                }
            }
            else
            {
                _updateObservers.Remove(observer);
            }
        }

        public void RegisterFixedUpdatable(IFixedUpdatable observer)
        {
            if (observer != null && !_fixedUpdateObservers.Contains(observer))
                _fixedUpdateObservers.Add(observer);
        }

        public void UnregisterFixedUpdatable(IFixedUpdatable observer)
        {
            _fixedUpdateObservers.Remove(observer);
        }
        
        public void RegisterLateUpdatable(ILateUpdatable observer)
        {
            if (observer != null && !_lateUpdateObservers.Contains(observer))
                _lateUpdateObservers.Add(observer);
        }

        public void UnregisterLateUpdatable(ILateUpdatable observer)
        {
            _lateUpdateObservers.Remove(observer);
        }

        public int GetUpdateableCount() => _updateObservers.Count;
        public int GetFixedUpdateableCount() => _fixedUpdateObservers.Count;
        public int GetLateUpdateableCount() => _lateUpdateObservers.Count;

        #endregion

        #region Cleanup

        private void OnDestroy()
        {
            _updateObservers.Clear();
            _fixedUpdateObservers.Clear();
            _lateUpdateObservers.Clear();
            
            _updateStream?.Dispose();
            _fixedUpdateStream?.Dispose();
            _lateUpdateStream?.Dispose();
        }

        #endregion
    }
}