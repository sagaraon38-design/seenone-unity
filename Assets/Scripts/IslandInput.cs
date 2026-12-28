using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace SeeNone
{
    internal struct IslandControls
    {
        public Vector2 Move, Look, Stick;
        public bool Jump, Sprint, Crouch, Interact, Torch, Menu, Inventory, Rotate, Map;
        public bool TouchMode, StickActive;
    }

    internal sealed class IslandInput
    {
        private int moveFinger = -1;
        private int lookFinger = -1;
        private int runFinger = -1;
        private Vector2 moveOrigin = Vector2.zero;
        private Vector2 movePosition = Vector2.zero;

        public void Release()
        {
            moveFinger = -1;
            lookFinger = -1;
            runFinger = -1;
        }

        public IslandControls Read(IslandHud hud, bool allowMovement)
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool touchMode = Application.isMobilePlatform || Touch.activeTouches.Count > 0;
            var input = new IslandControls
            {
                TouchMode = touchMode,
                Menu = keys != null && keys.escapeKey.wasPressedThisFrame,
                Inventory = keys != null && keys.tabKey.wasPressedThisFrame,
                Map = keys != null && keys.mKey.wasPressedThisFrame
            };
            if (!allowMovement)
            {
                Release();
                return input;
            }

            if (keys != null && !touchMode)
            {
                input.Move = Vector2.ClampMagnitude(new Vector2(
                    Pressed(keys.dKey.isPressed) - Pressed(keys.aKey.isPressed),
                    Pressed(keys.wKey.isPressed) - Pressed(keys.sKey.isPressed)), 1f);
                input.Jump = keys.spaceKey.wasPressedThisFrame;
                input.Sprint = keys.leftShiftKey.isPressed;
                input.Crouch = keys.cKey.wasPressedThisFrame;
                input.Torch = keys.fKey.wasPressedThisFrame;
                input.Interact = keys.eKey.wasPressedThisFrame;
                input.Rotate = keys.rKey.wasPressedThisFrame;
            }
            if (mouse != null && !touchMode && Cursor.lockState == CursorLockMode.Locked)
                input.Look = mouse.delta.ReadValue() * 0.105f;
            if (!touchMode)
            {
                Release();
                return input;
            }

            var touches = Touch.activeTouches;
            bool moving = false, looking = false, running = false;
            foreach (Touch touch in touches)
            {
                if (touch.phase == TouchPhase.Began || touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    continue;
                moving |= touch.touchId == moveFinger;
                looking |= touch.touchId == lookFinger;
                running |= touch.touchId == runFinger;
            }
            if (!moving) moveFinger = -1;
            if (!looking) lookFinger = -1;
            if (!running) runFinger = -1;
            float outputScale = Mathf.Max(0.42f, Screen.height / 720f);
            foreach (Touch touch in touches)
            {
                int finger = touch.touchId;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    continue;

                if (touch.phase == TouchPhase.Began)
                {
                    if (hud.RunContains(touch.screenPosition))
                        runFinger = finger;
                    else if (hud.ControlContains(touch.screenPosition))
                        continue;
                    else if (moveFinger < 0 && touch.screenPosition.x < Screen.width * 0.44f)
                    {
                        moveFinger = finger;
                        moveOrigin = touch.screenPosition;
                        movePosition = moveOrigin;
                    }
                    else if (lookFinger < 0)
                        lookFinger = finger;
                }

                if (finger == moveFinger)
                    movePosition = touch.screenPosition;
                if (finger == lookFinger && touch.phase != TouchPhase.Began)
                    input.Look += touch.delta * (0.17f / outputScale);
            }

            if (moveFinger >= 0)
            {
                input.Move = Vector2.ClampMagnitude((movePosition - moveOrigin) / (59f * outputScale), 1f);
                input.Stick = input.Move;
                input.StickActive = true;
            }
            input.Sprint = runFinger >= 0;
            return input;
        }

        private static float Pressed(bool pressed) => pressed ? 1f : 0f;
    }
}
