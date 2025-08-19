using System.Collections;
using UniRx;
using UnityEngine;
using Core.Runtime.ColorAtlas;
using Game.Runtime.Gameplay;

namespace Game.Runtime.Bus
{
    public class BusService : MonoBehaviour
    {
        [SerializeField] private float arriveInterval = 6f;
        [SerializeField] private float dwellTime = 4f;
        [SerializeField] private Vector2Int boardingCell = new Vector2Int(0, 0);
        [SerializeField] private BusType[] busOrder;

        private int index;
        private Coroutine loop;

        private void OnEnable()
        {
            if (loop == null) loop = StartCoroutine(RunLoop());
        }

        private void OnDisable()
        {
            if (loop != null) StopCoroutine(loop);
            loop = null;
        }

        private IEnumerator RunLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(arriveInterval);
                if (busOrder == null || busOrder.Length == 0) continue;
                var t = busOrder[index % busOrder.Length];
                index++;
                MessageBroker.Default.Publish(new BusArrivedEvent(t, boardingCell));
                yield return new WaitForSeconds(dwellTime);
                MessageBroker.Default.Publish(new BusDepartedEvent(t));
            }
        }

        public static BaseColor ToBaseColor(BusType type)
        {
            switch (type)
            {
                case BusType.Blue: return BaseColor.Blue;
                case BusType.Green: return BaseColor.Green;
                case BusType.Pink: return BaseColor.Pink;
                case BusType.Purple: return BaseColor.Purple;
                case BusType.Red: return BaseColor.Red;
                case BusType.Teal: return BaseColor.Cyan;
                case BusType.Yellow: return BaseColor.Yellow;
                default: return BaseColor.Gray;
            }
        }
    }
}