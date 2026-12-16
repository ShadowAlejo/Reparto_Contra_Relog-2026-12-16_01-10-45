using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FreeForkLift
{
    /// <summary>
    /// Provides user input to the NewCarController.
    /// Automatically switches between the legacy Input Manager and the new Input System
    /// based on whether the Input System package is installed.
    ///
    /// To use the new system:
    /// 1. Install the Input System package from Package Manager.
    /// 2. Enable "Both" in Player Settings → Active Input Handling.
    /// 3. The included VehicleInputActions asset will be used for steering, acceleration and handbrake.
    ///
    /// To customize controls, edit the VehicleInputActions.inputactions asset.
    /// </summary>

    [RequireComponent(typeof(NewCarController))]
    public class NewCarUserControl : MonoBehaviour
    {
        private NewCarController m_Car; // the car controller we want to use

#if ENABLE_INPUT_SYSTEM

        private VehicleInputActions inputActions;
#endif

        private void Awake()
        {
            // get the car controller
            m_Car = GetComponent<NewCarController>();

#if ENABLE_INPUT_SYSTEM
            // Create the input actions instance.
            // If you renamed the generated C# class, change this line accordingly.
            inputActions = new VehicleInputActions();
#endif
        }
        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            // Activate the CarControls action map.
            inputActions.CarControls.Enable();
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            // Deactivate CarControls to stop input processing.
            inputActions.CarControls.Disable();
#endif
        }


        private void FixedUpdate()
        {
            float h, v, handbrake;

#if ENABLE_INPUT_SYSTEM
            if (inputActions != null)
            {
                // Steering: 1D axis, returns -1 (left) to 1 (right)
                h = inputActions.CarControls.Steering.ReadValue<float>();
                // Acceleration: 1D axis, -1 (reverse) to 1 (forward)
                v = inputActions.CarControls.Acceleration.ReadValue<float>();
                // Handbrake: button, 0 = released, 1 = pressed
                handbrake = inputActions.CarControls.Handbrake.IsPressed() ? 1f : 0f;
            }
            else
            {
                // Fallback to legacy input (should be unreachable in normal setup)
                h = Input.GetAxis("Horizontal");
                v = Input.GetAxis("Vertical");
                handbrake = Input.GetAxis("Jump");
            }
#else
        // Legacy Input Manager (original behaviour)
        h = Input.GetAxis("Horizontal");
        v = Input.GetAxis("Vertical");
        handbrake = Input.GetAxis("Jump");
#endif

            // Передаём те же параметры, что и раньше: accel и footbrake получают одно значение v
            m_Car.Move(h, v, v, handbrake);
        }

        private void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            // Release the input actions asset when the object is destroyed.
            inputActions?.Dispose();
#endif
        }
    }
}
