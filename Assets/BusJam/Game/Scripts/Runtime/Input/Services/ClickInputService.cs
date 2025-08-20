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

        void OnEnable()
        {
            var mouseClicks =
                Observable.EveryUpdate()
                          .Where(_ => Input.GetMouseButtonDown(0))
                          .Where(_ => !IsPointerOverUI());

            var touchClicks =
                Observable.EveryUpdate()
                          .Where(_ => Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
                          .Where(_ => !IsPointerOverUI(Input.GetTouch(0).fingerId));

            mouseClicks.Select(_ => (Vector2)Input.mousePosition)
                       .Merge(touchClicks.Select(_ => Input.GetTouch(0).position))
                       .Subscribe(ScreenPickCharacterAndPublish)
                       .AddTo(this);
        }

        static bool IsPointerOverUI(int fingerId = -1)
        {
            if (EventSystem.current == null) return false;
            var overUI = fingerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(fingerId)
                : EventSystem.current.IsPointerOverGameObject();
            return overUI;
        }

        void ScreenPickCharacterAndPublish(Vector2 screenPos)
        {
            var cam = Camera.main;
            var ray = cam.ScreenPointToRay(screenPos);
            Debug.DrawRay(ray.origin, ray.direction * 5f, Color.yellow, 1.0f);

            if (Physics.Raycast(ray, out var hit, 250f, rayMask, triggerMode))
            {
                var cc = hit.collider.GetComponentInParent<CharacterController>();
                if (cc != null)
                {
                    MessageBroker.Default.Publish(new CharacterClickedEvent(cc));
                }
            }
        }
    }
}
