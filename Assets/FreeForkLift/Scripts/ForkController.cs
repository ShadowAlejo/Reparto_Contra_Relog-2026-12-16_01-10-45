using UnityEngine;

// Conditional using: if Input System package is present, enable new input API
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace FreeForkLift
{
    /// <summary>
    /// Controls the fork and mast movement of a forklift.
    /// Supports both legacy Input Manager and the new Input System (automatic switch).
    /// </summary>
    public class ForkController : MonoBehaviour
    {

        public Transform fork;
        public Transform mast;
        public float speedTranslate; //Platform travel speed
        public Vector3 maxY; //The maximum height of the platform
        public Vector3 minY; //The minimum height of the platform
        public Vector3 maxYmast; //The maximum height of the mast
        public Vector3 minYmast; //The minimum height of the mast

        private bool mastMoveTrue = false; //Activate or deactivate the movement of the mast

#if ENABLE_INPUT_SYSTEM
        // Reference to the generated input actions asset (auto-created in Awake)
        private VehicleInputActions inputActions;
#endif

        private void Awake()
        {
#if ENABLE_INPUT_SYSTEM
            // Instantiate the input actions asset.
            // Change "VehicleInputActions" if you renamed the generated class.
            inputActions = new VehicleInputActions();
#endif
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            // Enable the ForkControls action map to receive input.
            inputActions.ForkControls.Enable();
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            // Disable to avoid processing input when the object is inactive.
            inputActions.ForkControls.Disable();
#endif
        }

        // Update is called once per frame
        void FixedUpdate()
        {

            if (fork.transform.localPosition.y >= maxYmast.y && fork.transform.localPosition.y < maxY.y)
            {
                mastMoveTrue = true;
            }
            else
            {
                mastMoveTrue = false;

            }

            if (fork.transform.localPosition.y <= maxYmast.y)
            {
                mastMoveTrue = false;
            }

            // Read input for fork up/down
            bool forkUp = false;
            bool forkDown = false;

#if ENABLE_INPUT_SYSTEM
            // Use the new Input System actions if available.
            if (inputActions != null)
            {
                forkUp = inputActions.ForkControls.ForkUp.IsPressed();
                forkDown = inputActions.ForkControls.ForkDown.IsPressed();
            }
            else // Fallback to legacy input (should never happen if correctly set up)
            {
                forkUp = Input.GetKey(KeyCode.PageUp);
                forkDown = Input.GetKey(KeyCode.PageDown);
            }
#else
        // Legacy Input Manager – original behaviour.
        forkUp = Input.GetKey(KeyCode.PageUp);
        forkDown = Input.GetKey(KeyCode.PageDown);
#endif

            // Apply movement
            if (forkUp)
            {
                fork.transform.localPosition = Vector3.MoveTowards(fork.transform.localPosition, maxY, speedTranslate * Time.deltaTime);
                if (mastMoveTrue)
                    mast.transform.localPosition = Vector3.MoveTowards(mast.transform.localPosition, maxYmast, speedTranslate * Time.deltaTime);
            }
            if (forkDown)
            {
                fork.transform.localPosition = Vector3.MoveTowards(fork.transform.localPosition, minY, speedTranslate * Time.deltaTime);
                if (mastMoveTrue)
                    mast.transform.localPosition = Vector3.MoveTowards(mast.transform.localPosition, minYmast, speedTranslate * Time.deltaTime);
            }
        }

        private void OnDestroy()
        {
#if ENABLE_INPUT_SYSTEM
            // Dispose the input actions asset to free resources.
            inputActions?.Dispose();
#endif
        }

    }
}
