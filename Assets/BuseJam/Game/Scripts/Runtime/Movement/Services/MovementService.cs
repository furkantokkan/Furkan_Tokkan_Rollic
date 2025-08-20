using System.Collections;
using System.Collections.Generic;
using Core.ServiceLocator;
using Core.Runtime.Utilities;
using UniRx;
using UnityEngine;
using Game.Runtime.Level;
using Game.Runtime.EnviromentSystem;
using Game.Runtime.Bus;
using Game.Runtime.Gameplay;
using Game.Runtime.Actor;
using Game.Runtime.Extensions;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Movement
{
    public class MovementService : MonoBehaviour
    {
        [SerializeField] float moveSpeed = 3f;

        TileController tile;
        EnvironmentController env;
        BusService bus;

        readonly Dictionary<CharacterController, Coroutine> running = new Dictionary<CharacterController, Coroutine>();

        enum MoveTarget { None, Dock, Bus }
        class MoveJob { public MoveTarget Target; public int DockIndex = -1; }
        readonly Dictionary<CharacterController, MoveJob> jobs = new Dictionary<CharacterController, MoveJob>();

        void Awake()
        {
            var sl = ServiceLocator.Instance;
            tile = sl.GetService<TileController>(gameObject);
            env = sl.GetService<EnvironmentController>(gameObject);
            bus = sl.GetService<BusService>(gameObject);

            MessageBroker.Default.Receive<CharacterClickedEvent>()
                .Subscribe(e => OnCharacterClicked(e.Character))
                .AddTo(this);

            MessageBroker.Default.Receive<BusArrivedEvent>()
                .Subscribe(e => OnBusArrived(e.BusType))
                .AddTo(this);
        }

        void OnCharacterClicked(CharacterController cc)
        {
            if (cc == null) return;
            if (tile == null)
            {
                DebugManager.Log("[Movement] Servis/Env/Dock eksik", DebugManager.MessageType.Warning, cc);
                return;
            }
            if (cc.IsMoving) return;

            if (env == null || env.Dock == null)
            {
                var sl = ServiceLocator.Instance;
                env = sl.GetService<EnvironmentController>(gameObject);
            }

            if (!CanMoveNow(cc))
            {
                DebugManager.Log("[Movement] Önü kapalı, hareket edemez", DebugManager.MessageType.Log, cc);
                return;
            }

            var collecting = bus != null ? bus.CurrentCollectBus : null;
            var canBoardNow = collecting != null &&
                              collecting.RemainingCapacity > 0 &&
                              cc.ColorType == collecting.BusType.ToGridType();   // <<< düzeltildi

            if (canBoardNow)
            {
                ReserveReleaseIfAny(cc);
                GoToBus(cc);
                return;
            }

            if (env.Dock.TryReserveSpot(cc.ColorType, out var idx, out var world))
            {
                jobs[cc] = new MoveJob { Target = MoveTarget.Dock, DockIndex = idx };
                StartWorldMove(cc, world);
                DebugManager.Log($"[Movement] Dock’a git -> idx:{idx}", DebugManager.MessageType.Log, cc);
                return;
            }

            DebugManager.Log("[Movement] Dock dolu, slot bulunamadı", DebugManager.MessageType.Log, cc);
        }

        void OnBusArrived(BusType t)
        {
            if (bus == null || env == null || env.Dock == null) return;
            var collecting = bus.CurrentCollectBus;
            if (collecting == null) return;

            var want = t.ToGridType();                         // <<< düzeltildi
            int cap = collecting.RemainingCapacity;
            if (cap <= 0) return;

            var redirected = 0;

            foreach (var idx in env.Dock.OccupiedIndicesWithColor(want))
            {
                if (redirected >= cap) break;
                var pos = env.Dock.GetWorldPos(idx);
                var cc = FindNearestIdleOfColor(want, pos, 0.9f);
                if (cc == null) continue;

                env.Dock.FreeSpot(idx);
                ReserveReleaseIfAny(cc);
                GoToBus(cc);
                redirected++;
            }

            if (redirected >= cap) return;

            foreach (var kv in new List<KeyValuePair<CharacterController, MoveJob>>(jobs))
            {
                if (redirected >= cap) break;
                var cc = kv.Key; var job = kv.Value;
                if (job.Target != MoveTarget.Dock) continue;
                if (cc.ColorType != want) continue;

                if (job.DockIndex >= 0) env.Dock.FreeSpot(job.DockIndex);
                ReserveReleaseIfAny(cc);
                GoToBus(cc);
                redirected++;
            }
        }

        void GoToBus(CharacterController cc)
        {
            var collecting = bus.CurrentCollectBus;
            if (collecting == null) return;

            jobs[cc] = new MoveJob { Target = MoveTarget.Bus, DockIndex = -1 };
            StartWorldMove(cc, collecting.DoorWorld);
            DebugManager.Log("[Movement] Go BUS", DebugManager.MessageType.Log, cc);
        }

        void StartWorldMove(CharacterController cc, Vector3 world)
        {
            if (running.TryGetValue(cc, out var co)) StopCoroutine(co);
            running[cc] = StartCoroutine(FollowWorld(cc, world));
        }

        bool CanMoveNow(CharacterController cc)
        {
            var c = cc.CurrentCell;
            if (c.y == 0) return true;
            for (int y = c.y - 1; y >= 0; y--)
            {
                var test = new Vector2Int(c.x, y);
                if (!tile.IsTile(test)) return false;
                if (tile.IsCellOccupied(test)) return false;
            }
            return true;
        }

        IEnumerator FollowWorld(CharacterController cc, Vector3 world)
        {
            cc.IsMoving = true;
            cc.PlayRun();

            tile.SetOccupant(cc.CurrentCell, null);

            var start = cc.transform.position;
            var dur = Mathf.Max(0.01f, Vector3.Distance(start, world) / moveSpeed);
            float t = 0f;

            while (t < dur)
            {
                t += Time.deltaTime;
                cc.transform.position = Vector3.Lerp(start, world, t / dur);

                var collecting = bus != null ? bus.CurrentCollectBus : null;
                if (collecting != null &&
                    jobs.TryGetValue(cc, out var job) &&
                    job.Target == MoveTarget.Dock &&
                    collecting.RemainingCapacity > 0 &&
                    cc.ColorType == collecting.BusType.ToGridType())   // <<< düzeltildi
                {
                    if (job.DockIndex >= 0 && env.Dock != null) env.Dock.FreeSpot(job.DockIndex);
                    jobs[cc] = new MoveJob { Target = MoveTarget.Bus, DockIndex = -1 };
                    start = cc.transform.position;
                    world = collecting.DoorWorld;
                    dur = Mathf.Max(0.01f, Vector3.Distance(start, world) / moveSpeed);
                    t = 0f;
                    DebugManager.Log("[Movement] Retarget → BUS", DebugManager.MessageType.Log, cc);
                }

                yield return null;
            }

            var boarded = false;
            if (jobs.TryGetValue(cc, out var finalJob) && finalJob.Target == MoveTarget.Bus && bus != null)
                boarded = bus.TryBoard(cc);

            if (!boarded)
            {
                if (finalJob.Target == MoveTarget.Dock) cc.PlaySit();
                else cc.PlayIdle();
            }

            running.Remove(cc);
            jobs.Remove(cc);
            cc.IsMoving = false;
        }

        void ReserveReleaseIfAny(CharacterController cc)
        {
            if (jobs.TryGetValue(cc, out var job) && job.DockIndex >= 0 && env != null && env.Dock != null)
                env.Dock.FreeSpot(job.DockIndex);
        }

        CharacterController FindNearestIdleOfColor(GridType color, Vector3 around, float maxDist)
        {
            CharacterController best = null;
            float bestD = maxDist;
            for (int x = 0; x < tile.MapWidth; x++)
            {
                for (int y = 0; y < tile.MapHeight; y++)
                {
                    var c = new Vector2Int(x, y);
                    var occ = tile.GetOccupant(c);
                    if (occ == null) continue;
                    if (occ.ColorType != color) continue;
                    if (occ.IsMoving) continue;
                    var d = Vector3.Distance(occ.transform.position, around);
                    if (d < bestD) { bestD = d; best = occ; }
                }
            }
            return best;
        }
    }
}
