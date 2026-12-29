using UnityEngine;
using UnityEngine.InputSystem;

namespace BeitSitti.Gameplay
{
    /// <summary>
    /// قراءة التحكّم: كيبورد + ماوس + يد تحكّم. مكان واحد لكل الأزرار.
    /// WASD / الأسهم = مشي، Space = نطّة (اضغط مطوّل بالهوا = هوي)، E = تفاعل، الماوس = كاميرا.
    /// </summary>
    public static class PlayInput
    {
        // للفحص الآلي فقط (AutoPilot): أزرار مزيّفة. باللعب العادي كلها فاضية.
        public static Vector2? SimMove; public static bool SimJump, SimJumpHeld, SimInteract, SimLight;

        public static Vector2 Move
        {
            get
            {
                if (SimMove.HasValue) return SimMove.Value;
                Vector2 v = Vector2.zero;
                var k = Keyboard.current;
                if (k != null)
                {
                    if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                    if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                    if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                    if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                }
                var g = Gamepad.current;
                if (g != null && g.leftStick.ReadValue().sqrMagnitude > v.sqrMagnitude) v = g.leftStick.ReadValue();
                return Vector2.ClampMagnitude(v, 1f);
            }
        }

        public static Vector2 Look
        {
            get
            {
                Vector2 v = Vector2.zero;
                var m = Mouse.current;
                if (m != null && Cursor.lockState == CursorLockMode.Locked) v += m.delta.ReadValue() * 0.08f;
                var g = Gamepad.current;
                if (g != null) v += g.rightStick.ReadValue() * 160f * Time.unscaledDeltaTime;
                return v;
            }
        }

        public static bool JumpDown => SimJump ||
            (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        public static bool JumpHeld => SimJumpHeld ||
            (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) ||
            (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed);

        public static bool InteractDown => SimInteract ||
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        /// نفخة ضو سراج: F أو زر الماوس اليمين أو R1/RB أو Y/مثلث
        public static bool LightDown => SimLight ||
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
            (Gamepad.current != null && (Gamepad.current.rightShoulder.wasPressedThisFrame || Gamepad.current.buttonNorth.wasPressedThisFrame));

        public static bool PauseDown =>
            (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);

        public static bool ClickDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
    }
}
