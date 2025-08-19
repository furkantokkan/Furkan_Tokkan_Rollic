using Game.Runtime.Gameplay;
using UniRx;
using UnityEngine;

namespace Game.Runtime.Actor
{
    public class GameManagerService : MonoBehaviour
    {
        [SerializeField] private bool autoStart = true;
        private bool isRunning;

        public bool IsRunning => isRunning;

        private void OnEnable()
        {
            if (autoStart) StartGame();
            MessageBroker.Default.Receive<LoseEvent>().Subscribe(_ => LoseGame()).AddTo(this);
            MessageBroker.Default.Receive<WinEvent>().Subscribe(_ => WinGame()).AddTo(this);
        }

        public void StartGame()
        {
            isRunning = true;
            MessageBroker.Default.Publish(new StartEvent());
        }

        public void WinGame()
        {
            if (!isRunning) return;
            isRunning = false;
        }

        public void LoseGame()
        {
            if (!isRunning) return;
            isRunning = false;
        }
    }
}