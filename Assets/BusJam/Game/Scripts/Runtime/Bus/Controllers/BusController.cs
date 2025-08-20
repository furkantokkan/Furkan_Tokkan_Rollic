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

        [SerializeField] Vector3 seatLocalOffset = new Vector3(-0.3f, 0f, 0f);
        [SerializeField] Vector3 seatLocalEuler = new Vector3(0f, -90f, 0f);

        public BusType BusType { get; private set; }
        public BusState State { get; private set; }
        public int Capacity => seats != null ? seats.Length : 3;
        public int Filled { get; private set; }
        public int RemainingCapacity => Mathf.Max(0, Capacity - Filled);

        AtlasColorController atlas;
        readonly List<Game.Runtime.Actor.CharacterController> boarded = new List<Game.Runtime.Actor.CharacterController>(3);

        void Awake() => atlas = GetComponent<AtlasColorController>();

        public void Initialize(BusType type)
        {
            BusType = type;
            State = BusState.Waiting;
            Filled = 0;
            boarded.Clear();
            if (atlas != null) atlas.SetColor(new AtlasColor(type.ToBaseColor(), ColorTone.Pastel));
        }

        public Vector3 DoorWorld => door != null ? door.position : transform.position;
        public void SetState(BusState s) => State = s;

        public Tween MoveTo(Vector3 worldPos)
        {
            SetState(BusState.Moving);
            return transform.DOMove(worldPos, moveDuration).SetEase(Ease.InOutSine);
        }

        public bool TryBoard(Game.Runtime.Actor.CharacterController character)
        {
            if (RemainingCapacity <= 0) return false;

            var seatIndex = Filled;
            var seat = (seats != null && seatIndex < seats.Length) ? seats[seatIndex] : null;
            if (seat == null) return false;

            Filled++;
            boarded.Add(character);

            var col = character.GetComponent<Collider>();
            if (col) col.enabled = false;

            character.IsMoving = true;

            character.transform.SetParent(seat, false);
            character.transform.localPosition = Vector3.zero;
            character.transform.localRotation = Quaternion.identity;

            var seq = DOTween.Sequence();
            seq.Append(character.transform.DOLocalMove(seatLocalOffset, seatTweenTime).SetEase(Ease.OutSine));
            seq.Join(character.transform.DOLocalRotate(seatLocalEuler, seatTweenTime));
            seq.OnComplete(() =>
            {
                character.transform.localPosition = seatLocalOffset;
                character.transform.localRotation = Quaternion.Euler(seatLocalEuler);
                character.PlaySit();
                character.IsMoving = false;
            });

            if (RemainingCapacity == 0)
                MessageBroker.Default.Publish(new BusFilledEvent(this));

            return true;
        }

        public void ReleasePassengersToPool()
        {
            for (int i = 0; i < boarded.Count; i++)
            {
                var c = boarded[i];
                if (c == null) continue;
                c.transform.SetParent(null, true);
                c.gameObject.SetActive(false);
            }
            boarded.Clear();
        }

        public void ResetForPool()
        {
            Filled = 0;
            boarded.Clear();
            SetState(BusState.Waiting);
            gameObject.SetActive(false);
        }
    }
}
