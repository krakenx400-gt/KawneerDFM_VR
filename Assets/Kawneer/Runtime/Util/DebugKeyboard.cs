#if KAWNEER_READY
using UnityEngine;
#if KAWNEER_READY && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kawneer.DFM
{
    /// <summary>Lets you play through the app in the Editor without a headset:
    /// F5 = left button on the active screen, F6 = right button, F7 / F8 = answer YES / NO.
    /// Without the XR simulator in the scene: WASD/QE + right mouse move the view.</summary>
    public class DebugKeyboard : MonoBehaviour
    {
        public GameFlow flow;
        public Transform rigRoot;

#if KAWNEER_READY && ENABLE_INPUT_SYSTEM
        bool? simulatorPresent;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || flow == null) return;
            if (kb.f5Key.wasPressedThisFrame) flow.DebugPressPrimary();
            if (kb.f6Key.wasPressedThisFrame) flow.DebugPressSecondary();
            if (kb.f7Key.wasPressedThisFrame) flow.DebugAnswer(true);
            if (kb.f8Key.wasPressedThisFrame) flow.DebugAnswer(false);

            if (simulatorPresent == null) simulatorPresent = FindFirstObjectByType<XRSimulatorGuard>() != null;
            if (rigRoot != null && !simulatorPresent.Value && !UnityEngine.XR.XRSettings.isDeviceActive)
            {
                Vector3 mv = Vector3.zero;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv += Vector3.forward;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv += Vector3.back;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv += Vector3.left;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv += Vector3.right;
                if (kb.qKey.isPressed) mv += Vector3.down;
                if (kb.eKey.isPressed) mv += Vector3.up;
                var cam = Camera.main != null ? Camera.main.transform : rigRoot;
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, fwd);
                rigRoot.position += (fwd * mv.z + right * mv.x + Vector3.up * mv.y) * 1.2f * Time.deltaTime;

                var mouse = Mouse.current;
                if (mouse != null && mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue() * 0.15f;
                    rigRoot.RotateAround(cam.position, Vector3.up, d.x);
                    cam.localRotation = Quaternion.Euler(Mathf.Clamp(NormalizeAngle(cam.localEulerAngles.x) - d.y, -80, 80), cam.localEulerAngles.y, 0);
                }
            }
        }

        static float NormalizeAngle(float a) { a %= 360f; return a > 180f ? a - 360f : a; }
#endif
    }
}

#endif
