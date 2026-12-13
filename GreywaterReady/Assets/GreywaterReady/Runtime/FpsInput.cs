using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Greywater.Ready
{
    internal struct FpsInput
    {
        public Vector2 move, look;
        public bool jump, run, crouch, click, refill, inspect, escape;
        public int slot, cycle;
        public static FpsInput Read()
        {
            var v = new FpsInput { slot = -1 };
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            if (k != null)
            {
                v.move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0),
                                     (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                v.jump = k.spaceKey.wasPressedThisFrame;
                v.run = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
                v.crouch = k.leftCtrlKey.isPressed || k.cKey.isPressed;
                v.escape = k.escapeKey.wasPressedThisFrame;
                v.refill = k.rKey.wasPressedThisFrame;
                v.inspect = k.fKey.wasPressedThisFrame;
                for (int i = 0; i < 9; i++)
                    if (k[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) v.slot = i;
            }
            var m = Mouse.current;
            if (m != null)
            {
                v.look = m.delta.ReadValue() * .1f;
                v.cycle = -System.Math.Sign(m.scroll.ReadValue().y);
                v.click = m.leftButton.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            v.move = new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                                 (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            v.look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            v.jump = Input.GetKeyDown(KeyCode.Space);
            v.run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            v.crouch = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
            v.escape = Input.GetKeyDown(KeyCode.Escape);
            v.refill = Input.GetKeyDown(KeyCode.R);
            v.inspect = Input.GetKeyDown(KeyCode.F);
            v.click = Input.GetMouseButtonDown(0);
            v.cycle = -System.Math.Sign(Input.mouseScrollDelta.y);
            for (int i = 0; i < 9; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) v.slot = i;
#endif
            v.move = Vector2.ClampMagnitude(v.move, 1f);
            return v;
        }
    }
}
