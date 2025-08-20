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
        bool bootstrapped;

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
                    if (e.Data != null && e.Data.BusOrder != null && e.Data.BusOrder.Length > 0)
                    {
                        busOrder = e.Data.BusOrder;
                        orderIndex = 0;
                    }
                    EnsureBootstrapped();
                })
                .AddTo(disposables);
        }

        void OnEnable()
        {
            Observable.EveryUpdate()
                .Subscribe(_ => { if (!bootstrapped) TryBootstrap(); })
                .AddTo(disposables);
        }

        void OnDisable() => disposables.Clear();

        public void EnsureBootstrapped() { if (!bootstrapped) TryBootstrap(); }

        void TryBootstrap()
        {
            if (env == null)
            {
                var sl = ServiceLocator.Instance;
                env = sl != null ? sl.GetService<EnvironmentController>(gameObject) : null;
                if (env == null) return;
            }
            if (busPrefab == null) return;
            if (busOrder == null || busOrder.Length == 0) return;

            collectBus = SpawnBus(NextType(), env.BusCollectPos);
            collectBus.SetState(BusState.Collecting);
            MessageBroker.Default.Publish(new BusArrivedEvent(collectBus.BusType, boardingCell));

            waitBus = SpawnBus(NextType(), env.BusWaitPos);
            waitBus.SetState(BusState.Waiting);

            spawnBus = SpawnBus(NextType(), env.BusSpawnPos);
            spawnBus.SetState(BusState.Waiting);

            bootstrapped = true;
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
                PromoteQueue();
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

            spawnBus = SpawnBus(NextType(), env.BusSpawnPos);
            spawnBus.SetState(BusState.Waiting);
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

        BusType NextType()
        {
            var t = busOrder[orderIndex % busOrder.Length];
            orderIndex++;
            return t;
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
