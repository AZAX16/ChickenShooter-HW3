using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChickenShooter
{
    public sealed class ShooterInput : MonoBehaviour
    {
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference fire;
        [SerializeField] private InputActionReference bomb;
        [SerializeField] private InputActionReference pause;
        [Header("Mouse")]
        [SerializeField] private InputActionReference pointerPosition;
        [SerializeField] private InputActionReference pointerFire;
        [SerializeField] private InputActionReference pointerBomb;

        bool bombPending, pointerBombPending, pausePending;
        bool pointerActive, pointerBlocked, suppressMouseFire;
        Vector2 pointerAnchor;
        PointerEventData pointerEvent;
        EventSystem raycastEventSystem;
        readonly List<RaycastResult> raycastResults = new();

        public Vector2 Movement => move.action.ReadValue<Vector2>();
        public Vector2 PointerPosition => pointerPosition ? pointerPosition.action.ReadValue<Vector2>() : default;
        public bool SteeringWithMouse => pointerActive && !pointerBlocked;
        public bool Firing => fire.action.IsPressed() ||
            (pointerFire && !pointerBlocked && !suppressMouseFire && pointerFire.action.IsPressed());

        void OnEnable()
        {
            bomb.action.performed += QueueBomb;
            pause.action.performed += QueuePause;
            move.action.Enable(); fire.action.Enable(); bomb.action.Enable(); pause.action.Enable();
            if (pointerPosition) pointerPosition.action.Enable();
            if (pointerFire) pointerFire.action.Enable();
            if (pointerBomb)
            {
                pointerBomb.action.performed += QueuePointerBomb;
                pointerBomb.action.Enable();
            }
            Clear();
        }

        void OnDisable()
        {
            bomb.action.performed -= QueueBomb;
            pause.action.performed -= QueuePause;
            if (pointerBomb) pointerBomb.action.performed -= QueuePointerBomb;
            move.action.Disable(); fire.action.Disable(); bomb.action.Disable(); pause.action.Disable();
            if (pointerPosition) pointerPosition.action.Disable();
            if (pointerFire) pointerFire.action.Disable();
            if (pointerBomb) pointerBomb.action.Disable();
            Clear();
        }

        public void SamplePointer()
        {
            if (!pointerPosition || Mouse.current == null) { pointerActive = false; return; }
            Vector2 screen = PointerPosition;
            pointerBlocked = !Application.isFocused || screen.x < 0 || screen.y < 0 ||
                screen.x >= Screen.width || screen.y >= Screen.height || OverUI(screen);
            // A press begun on UI must be released before it can fire in the playfield.
            if (!pointerFire || !pointerFire.action.IsPressed()) suppressMouseFire = false;
            else if (pointerBlocked) suppressMouseFire = true;

            if (Movement.sqrMagnitude > .001f || pointerBlocked)
            {
                pointerActive = false;
                pointerAnchor = screen;
                return;
            }
            if ((screen - pointerAnchor).sqrMagnitude >= 4f)
            {
                pointerActive = true;
                pointerAnchor = screen;
            }
        }

        bool OverUI(Vector2 position)
        {
            var events = EventSystem.current;
            if (!events) return false;
            if (pointerEvent == null || raycastEventSystem != events)
            {
                pointerEvent = new PointerEventData(events);
                raycastEventSystem = events;
            }
            pointerEvent.Reset();
            pointerEvent.position = position;
            raycastResults.Clear();
            events.RaycastAll(pointerEvent, raycastResults);
            foreach (var hit in raycastResults)
                if (hit.module is GraphicRaycaster) return true;
            return false;
        }

        void QueueBomb(InputAction.CallbackContext _) => bombPending = true;
        void QueuePointerBomb(InputAction.CallbackContext _) => pointerBombPending = true;
        void QueuePause(InputAction.CallbackContext _) => pausePending = true;

        public bool TakeBomb()
        {
            bool result = bombPending || (pointerBombPending && !pointerBlocked);
            bombPending = pointerBombPending = false;
            return result;
        }

        public bool TakePause() { bool result = pausePending; pausePending = false; return result; }

        public void Clear()
        {
            bombPending = pointerBombPending = pausePending = pointerActive = false;
            pointerBlocked = true;
            suppressMouseFire = pointerFire && pointerFire.action.IsPressed();
            pointerAnchor = PointerPosition;
        }
    }
}
