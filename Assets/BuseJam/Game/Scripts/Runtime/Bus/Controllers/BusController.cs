using Core.Runtime.ColorAtlas;
using DG.Tweening;
using Game.Runtime.Gameplay;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Bus
{
    public class BusController : MonoBehaviour
    {
        [SerializeField] Transform door;
        [SerializeField] Transform[] seats = new Transform[3];
        [SerializeField] float moveDuration = 1.2f;

        public BusType BusType { get; private set; }
        public BusState State { get; private set; }
        public int Capacity => seats != null ? seats.Length : 3;
        public int Filled { get; private set; }
        public int RemainingCapacity => Mathf.Max(0, Capacity - Filled);
        public Vector3 DoorWorld => door != null ? door.position : transform.position;

        AtlasColorController atlas;

        void Awake() { atlas = GetComponent<AtlasColorController>(); }

        public void Initialize(BusType type)
        {
            BusType = type;
            State = BusState.Waiting;
            Filled = 0;
            ApplyColor(type);
            ShowSeatPassengers(0);
        }

        void ApplyColor(BusType type)
        {
            if (atlas == null) return;
            var idx = ToAtlasVerticalIndex(type);
            const int tone = 13;
            atlas.SetColor(new AtlasColor((BaseColor)idx, (ColorTone)tone));
        }

        public static int ToAtlasVerticalIndex(BusType type)
        {
            switch (type)
            {
                case BusType.Red: return 1;
                case BusType.Pink: return 2;
                case BusType.Purple: return 3;
                case BusType.Blue: return 5;
                case BusType.Teal: return 6;
                case BusType.Green: return 9;
                case BusType.Yellow: return 11;
                default: return 1;
            }
        }

        public void SetState(BusState s) { State = s; }

        public Tween MoveTo(Vector3 worldPos)
        {
            SetState(BusState.Moving);
            return transform.DOMove(worldPos, moveDuration).SetEase(Ease.InOutSine);
        }

        public bool TryBoard(Game.Runtime.Actor.CharacterController cc)
        {
            if (RemainingCapacity <= 0) return false;
            cc.gameObject.SetActive(false);
            Filled++;
            ShowSeatPassengers(Filled);
            if (RemainingCapacity == 0) MessageBroker.Default.Publish(new BusFilledEvent(this));
            return true;
        }

        void ShowSeatPassengers(int count)
        {
            if (seats == null) return;
            for (int i = 0; i < seats.Length; i++)
                if (seats[i] != null) seats[i].gameObject.SetActive(i < count);
        }

        public void ResetForPool()
        {
            Filled = 0;
            ShowSeatPassengers(0);
            SetState(BusState.Waiting);
            gameObject.SetActive(false);
        }
    }
}
