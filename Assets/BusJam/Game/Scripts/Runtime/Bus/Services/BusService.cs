using Core.ServiceLocator;
using DG.Tweening;
using Game.Runtime.Extensions;
using Game.Runtime.Level;
using Game.Runtime.Gameplay;
using System.Collections.Generic;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Bus
{
    public class BusService : MonoBehaviour
    {
        [SerializeField] BusController busPrefab;
        [SerializeField] Vector2Int boardingCell = new Vector2Int(0, 0);
        BusType[] busOrder;

        readonly Queue<BusController> pool = new Queue<BusController>();
        readonly CompositeDisposable disposables = new CompositeDisposable();

        EnvironmentController env;

        BusController spawnBus, waitBus, collectBus;
        int orderIndex;
        int totalBuses;
        int departedCount;
        bool isWorking;
        bool finishPublished;

        public BusController CurrentCollectBus => collectBus;

        void Awake()
        {
            var sl = ServiceLocator.Instance;
            env = sl != null ? sl.GetService<EnvironmentController>(gameObject) : null;

            MessageBroker.Default.Receive<BusFilledEvent>()
                .Subscribe(e => OnBusFilled(e.Bus))
                .AddTo(disposables);

            MessageBroker.Default.Receive<LevelLoadedEvent>()
                .Subscribe(e =>
                {
                    ResetBuses();
                    if (e.Data != null && e.Data.BusOrder != null && e.Data.BusOrder.Length > 0)
                    {
                        busOrder = e.Data.BusOrder;
                        orderIndex = 0;
                        totalBuses = busOrder.Length;
                        departedCount = 0;
                        finishPublished = false;
                    }
                    EnsureIsWorking();
                })
                .AddTo(disposables);

            MessageBroker.Default.Receive<RestartLevelEvent>()
                .Subscribe(_ => ResetBuses())
                .AddTo(disposables);

            MessageBroker.Default.Receive<NextLevelEvent>()
                .Subscribe(_ => ResetBuses())
                .AddTo(disposables);
        }

        void OnEnable()
        {
            Observable.EveryUpdate()
                .Subscribe(_ => { if (!isWorking) TrySetup(); })
                .AddTo(disposables);
        }

        void OnDisable()
        {
            disposables.Clear();
            ResetBuses();
        }

        public void EnsureIsWorking() { if (!isWorking) TrySetup(); }

        void TrySetup()
        {
            if (env == null)
            {
                var sl = ServiceLocator.Instance;
                env = sl != null ? sl.GetService<EnvironmentController>(gameObject) : null;
                if (env == null) return;
            }
            if (busPrefab == null) return;
            if (busOrder == null || busOrder.Length == 0) return;

            if (TryGetNextType(out var t1))
            {
                collectBus = SpawnBus(t1, env.BusCollectPos);
                collectBus.SetState(BusState.Collecting);
                MessageBroker.Default.Publish(new BusArrivedEvent(collectBus.BusType, boardingCell));
            }

            if (TryGetNextType(out var t2))
            {
                waitBus = SpawnBus(t2, env.BusWaitPos);
                waitBus.SetState(BusState.Waiting);
            }

            if (TryGetNextType(out var t3))
            {
                spawnBus = SpawnBus(t3, env.BusSpawnPos);
                spawnBus.SetState(BusState.Waiting);
            }

            isWorking = true;
            TryFinish();
        }

        void OnBusFilled(BusController bus)
        {
            if (bus == null || bus != collectBus) return;

            MessageBroker.Default.Publish(new BusDepartedEvent(collectBus.BusType));

            var leaving = collectBus;
            leaving.MoveTo(env.BusExitPos).OnComplete(() =>
            {
                leaving.ReleasePassengersToPool();
                Despawn(leaving);
                if (collectBus == leaving) collectBus = null;
                departedCount++;
                PromoteQueue();
                TryFinish();
            });
        }

        void PromoteQueue()
        {
            if (waitBus != null)
            {
                var promoted = waitBus;
                waitBus = null;
                promoted.MoveTo(env.BusCollectPos).OnComplete(() =>
                {
                    collectBus = promoted;
                    collectBus.SetState(BusState.Collecting);
                    MessageBroker.Default.Publish(new BusArrivedEvent(collectBus.BusType, boardingCell));
                });
            }

            if (spawnBus != null)
            {
                var promoted = spawnBus;
                spawnBus = null;
                promoted.MoveTo(env.BusWaitPos).OnComplete(() =>
                {
                    waitBus = promoted;
                });
            }

            if (TryGetNextType(out var nextType))
            {
                spawnBus = SpawnBus(nextType, env.BusSpawnPos);
                spawnBus.SetState(BusState.Waiting);
            }
        }

        BusController SpawnBus(BusType type, Vector3 pos)
        {
            var b = pool.Count > 0 ? pool.Dequeue() : Instantiate(busPrefab, transform);
            b.gameObject.SetActive(true);
            b.transform.SetPositionAndRotation(pos, Quaternion.identity);
            b.Initialize(type);
            return b;
        }

        void Despawn(BusController b)
        {
            if (b == null) return;
            b.ResetForPool();
            pool.Enqueue(b);
        }

        bool TryGetNextType(out BusType type)
        {
            type = default;
            if (busOrder == null) return false;
            if (orderIndex >= busOrder.Length) return false;
            type = busOrder[orderIndex];
            orderIndex++;
            return true;
        }

        void TryFinish()
        {
            if (finishPublished) return;
            if (departedCount >= totalBuses && collectBus == null && waitBus == null && spawnBus == null)
            {
                finishPublished = true;
                MessageBroker.Default.Publish(new BusFinishEvent());
            }
        }

        void ResetBuses()
        {
            finishPublished = false;
            isWorking = false;

            KillAndDespawn(ref collectBus);
            KillAndDespawn(ref waitBus);
            KillAndDespawn(ref spawnBus);

            busOrder = null;
            orderIndex = 0;
            totalBuses = 0;
            departedCount = 0;
        }

        void KillAndDespawn(ref BusController b)
        {
            if (b == null) return;
            DOTween.Kill(b.transform);
            b.ReleasePassengersToPool();
            Despawn(b);
            b = null;
        }

        public bool TryBoard(Game.Runtime.Actor.CharacterController cc)
        {
            if (collectBus == null) return false;
            if (collectBus.BusType.ToGridType() != cc.ColorType) return false;
            if (collectBus.RemainingCapacity <= 0) return false;
            return collectBus.TryBoard(cc);
        }
    }
}
