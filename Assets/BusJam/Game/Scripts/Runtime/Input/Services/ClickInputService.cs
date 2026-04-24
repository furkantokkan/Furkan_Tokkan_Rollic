using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using Game.Runtime.Actor;
using CharacterController = Game.Runtime.Actor.CharacterController;

namespace Game.Runtime.Inputs
{
    public class ClickInputService : MonoBehaviour
    {
        [SerializeField] QueryTriggerInteraction triggerMode = QueryTriggerInteraction.Collide;
        [SerializeField] LayerMask rayMask = ~0;

        static readonly List<RaycastResult> uiHits = new List<RaycastResult>(8);

        void OnEnable()
        {
            Observable.EveryUpdate()
                .Select(_ => TryGetPointerDown(out var screenPos) ? (Vector2?)screenPos : null)
                .Where(screenPos => screenPos.HasValue)
                .Select(screenPos => screenPos.Value)
                .Where(screenPos => !IsPointerOverUI(screenPos))
                .Do(_ => MessageBroker.Default.Publish(new UserTapEvent()))
                .Subscribe(ScreenPickCharacterAndPublish)
                .AddTo(this);
        }

        static bool TryGetPointerDown(out Vector2 screenPos)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase != TouchPhase.Began) continue;

                screenPos = touch.position;
                return true;
            }

            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }

            screenPos = default;
            return false;
        }

        static bool IsPointerOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;

            var pointerEventData = new PointerEventData(EventSystem.current)
            {
                position = screenPos
            };

            uiHits.Clear();
            EventSystem.current.RaycastAll(pointerEventData, uiHits);
            return uiHits.Count > 0;
        }

        void ScreenPickCharacterAndPublish(Vector2 screenPos)
        {
            var cam = Camera.main;
            if (cam == null) return;

            var ray = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(ray, out var hit, 250f, rayMask, triggerMode))
            {
                var cc = hit.collider.GetComponentInParent<CharacterController>();
                if (cc != null)
                    MessageBroker.Default.Publish(new CharacterClickedEvent(cc));
            }
        }
    }
}
