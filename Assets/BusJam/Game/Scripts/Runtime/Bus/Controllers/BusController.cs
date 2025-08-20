using Core.Runtime.ColorAtlas;
using DG.Tweening;
using Game.Runtime.Extensions;
using Game.Runtime.Gameplay;
using UniRx;
using UnityEngine;
using System.Collections.Generic;

namespace Game.Runtime.Bus
{
    public class BusController : MonoBehaviour
    {
        [SerializeField] Transform door;
        [SerializeField] Transform[] seats = new Transform[3];
        [SerializeField] float moveDuration = 1.2f;
        [SerializeField] float seatTweenTime = 0.35f;

        public BusType BusType { get; private set; }
        public BusState State { get; private set; }
        public int Capacity => seats != null ? seats.Length : 3;
        public int Filled { get; private set; }
        public int RemainingCapacity => Mathf.Max(0, Capacity - Filled);

        readonly List<Game.Runtime.Actor.CharacterController> passengers = new List<Game.Runtime.Actor.CharacterController>();
        static readonly Vector3 SeatLocalOffset = new Vector3(-0.3f, 0f, 0f);
        static readonly Quaternion SeatLocalRotation = Quaternion.Euler(0f, -90f, 0f);

        AtlasColorController atlas;

        void Awake() => atlas = GetComponent<AtlasColorController>();

        public void Initialize(BusType type)
        {
            BusType = type;
            State = BusState.Waiting;
            Filled = 0;
            passengers.Clear();
            ApplyColor(type);
        }

        void ApplyColor(BusType type)
        {
            if (atlas == null) return;
            atlas.SetColor(new AtlasColor(type.ToBaseColor(), ColorTone.Pastel));
        }

        public Vector3 DoorWorld => door != null ? door.position : transform.position;

        public void SetState(BusState s) => State = s;

        public Tween MoveTo(Vector3 worldPos)
        {
            SetState(BusState.Moving);
            return transform.DOMove(worldPos, moveDuration).SetEase(Ease.InOutSine);
        }

        public bool TryBoard(Game.Runtime.Actor.CharacterController cc)
        {
            if (RemainingCapacity <= 0) return false;

            var idx = Filled;
            if (seats == null || idx < 0 || idx >= seats.Length) return false;
            var seat = seats[idx];

            Filled++;

            var col = cc.GetComponent<Collider>();
            if (col) col.enabled = false;

            cc.IsMoving = true;
            cc.transform.SetParent(seat, true);

            var seq = DOTween.Sequence();
            seq.Append(cc.transform.DOLocalMove(SeatLocalOffset, seatTweenTime).SetEase(Ease.OutSine));
            seq.Join(cc.transform.DOLocalRotateQuaternion(SeatLocalRotation, seatTweenTime));
            seq.OnComplete(() =>
            {
                cc.PlaySit();
                cc.IsMoving = false;
            });

            passengers.Add(cc);

            if (RemainingCapacity == 0)
                MessageBroker.Default.Publish(new BusFilledEvent(this));

            return true;
        }

        public void ReleasePassengersToPool()
        {
            for (int i = 0; i < passengers.Count; i++)
            {
                var p = passengers[i];
                if (p == null) continue;
                p.transform.SetParent(null, true);
                p.gameObject.SetActive(false);
            }
            passengers.Clear();
        }

        public void ResetForPool()
        {
            Filled = 0;
            passengers.Clear();
            SetState(BusState.Waiting);
            gameObject.SetActive(false);
        }
    }
}
