using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MergeBlast
{
    public sealed class CannonInput
    {
        private bool dragging;
        private bool touchDrag;
        private int touchId;
        private float previousX;
        private EventSystem uiEventSystem;
        private PointerEventData uiPointer;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>(8);

        public void Reset()
        {
            dragging = false;
            touchDrag = false;
            touchId = 0;
        }

        public void Read(BattleSimulation battle, Rect screenRect, BattleSettings settings, CannonSettings cannon)
        {
            if (screenRect.width <= 0f) return;
#if ENABLE_INPUT_SYSTEM
            var screen = Touchscreen.current;
            bool trackedTouchFound = false;
            if (screen != null)
            {
                foreach (var touch in screen.touches)
                {
                    if (!dragging && touch.press.wasPressedThisFrame)
                    {
                        int id = touch.touchId.ReadValue();
                        Begin(touch.position.ReadValue(), screenRect, id);
                        touchId = id;
                        touchDrag = dragging;
                    }
                    if (!dragging || !touchDrag || touch.touchId.ReadValue() != touchId) continue;
                    trackedTouchFound = true;
                    if (!touch.press.isPressed) { Reset(); break; }
                    Move(touch.position.ReadValue().x, battle, screenRect, settings, cannon);
                    break;
                }
            }
            if (touchDrag && !trackedTouchFound) Reset();
            var mouse = Mouse.current;
            if (mouse != null && !touchDrag)
            {
                if (mouse.leftButton.wasPressedThisFrame) Begin(mouse.position.ReadValue(), screenRect, -1);
                if (!mouse.leftButton.isPressed) dragging = false;
                if (dragging) Move(mouse.position.ReadValue().x, battle, screenRect, settings, cannon);
            }
            if (!dragging) touchDrag = false;
#else
            if (UnityEngine.Input.touchCount > 0)
            {
                var touch = UnityEngine.Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began) Begin(touch.position, screenRect, touch.fingerId);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) Reset();
                if (dragging) Move(touch.position.x, battle, screenRect, settings, cannon);
            }
            else
            {
                if (UnityEngine.Input.GetMouseButtonDown(0)) Begin(UnityEngine.Input.mousePosition, screenRect, -1);
                if (!UnityEngine.Input.GetMouseButton(0)) Reset();
                if (dragging) Move(UnityEngine.Input.mousePosition.x, battle, screenRect, settings, cannon);
            }
#endif
        }

        private void Begin(Vector2 position, Rect rect, int pointerId)
        {
            if (!rect.Contains(position)) return;
            if (IsOverUI(position, pointerId)) return;
            dragging = true;
            previousX = position.x;
        }

        private void Move(float x, BattleSimulation battle, Rect rect, BattleSettings settings, CannonSettings cannon)
        {
            battle.SetTargetX(battle.TargetX + (x - previousX) * settings.Width / rect.width * cannon.DragSensitivity);
            previousX = x;
        }

        private bool IsOverUI(Vector2 position, int pointerId)
        {
            var current = EventSystem.current;
            if (current == null) return false;
            if (current != uiEventSystem)
            {
                uiEventSystem = current;
                uiPointer = new PointerEventData(current);
            }
            uiPointer.Reset();
            uiPointer.position = position;
            uiPointer.pointerId = pointerId;
            uiHits.Clear();
            current.RaycastAll(uiPointer, uiHits);
            return uiHits.Count > 0;
        }
    }
}
