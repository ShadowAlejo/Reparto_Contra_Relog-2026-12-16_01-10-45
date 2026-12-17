using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cámara en tercera persona amplia y legible para los repartidores jugables:
/// - Seguimiento suave con amortiguación para buena lectura del personaje, uniforme y entorno.
/// - Órbita opcional con clic derecho mantenido o stick derecho (y zoom con rueda del ratón),
///   permitiendo mantener el cursor libre cuando se necesite interactuar con UI o cambiar de personaje.
/// - Prevención de colisiones (SphereCast) contra muros, casas y vehículos para no atravesar geometría.
/// - Permite alternar entre seguimiento en 3ra persona y vista panorámica del barrio con tecla [V].
/// </summary>
[DisallowMultipleComponent]
public sealed class CourierThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo de Seguimiento")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.38f, 0f);

    [Header("Encuadre 3ra Persona (Amplio y Legible)")]
    [SerializeField] private float distance = 5.4f;
    [SerializeField] private float minDistance = 2.8f;
    [SerializeField] private float maxDistance = 9.5f;
    [SerializeField] private float yaw = 0f;
    [SerializeField] private float pitch = 22f;
    [SerializeField] private float minPitch = 6f;
    [SerializeField] private float maxPitch = 62f;
    [SerializeField] private float gameplayFov = 56f;

    [Header("Suavizado y Control")]
    [SerializeField] private float followSmoothTime = 0.08f;
    [SerializeField] private float mouseSensitivity = 0.18f;
    [SerializeField] private float gamepadSensitivity = 125f;
    [SerializeField] private float zoomStep = 0.55f;
    [SerializeField] private bool orbitOnlyWhileRightMouseHeld = true;

    [Header("Colisión de Cámara")]
    [SerializeField] private float collisionRadius = 0.24f;
    [SerializeField] private float collisionPadding = 0.15f;
    [SerializeField] private LayerMask collisionMask = ~0;

    [Header("Vista Panorámica Alternativa (Tecla V)")]
    [SerializeField] private bool allowOverviewToggle = true;
    [SerializeField] private Vector3 overviewPosition = new Vector3(0f, 108f, -125f);
    [SerializeField] private Vector3 overviewEuler = new Vector3(42f, 0f, 0f);

    private Camera cachedCamera;
    private Vector3 currentPivotPos;
    private Vector3 followVelocity;
    private bool inOverviewMode;
    private bool pivotInitialized;

    public Transform Target => target;
    public bool InOverviewMode => inOverviewMode;

    public void SetTarget(Transform newTarget, bool snapImmediately = false)
    {
        if (newTarget == null)
            return;

        // Si el personaje tiene un PlayableCharacterProfile con cameraFollowPivot, usar el root + offset limpio
        var profile = newTarget.GetComponent<PlayableCharacterProfile>();
        if (profile != null && profile.cameraFollowPivot != null)
        {
            target = profile.cameraFollowPivot;
            targetOffset = Vector3.zero;
        }
        else
        {
            target = newTarget;
            targetOffset = new Vector3(0f, 1.38f, 0f);
        }

        if (snapImmediately || !pivotInitialized)
        {
            Transform rootTransform = profile != null ? profile.transform : newTarget;
            yaw = rootTransform.eulerAngles.y;
            currentPivotPos = target.position + targetOffset;
            followVelocity = Vector3.zero;
            pivotInitialized = true;
            inOverviewMode = false;
            ApplyCameraTransformImmediate();
        }
    }

    private void Awake()
    {
        cachedCamera = GetComponent<Camera>();
        if (cachedCamera != null)
            cachedCamera.fieldOfView = gameplayFov;
    }

    private void Start()
    {
        if (target != null && !pivotInitialized)
        {
            currentPivotPos = target.position + targetOffset;
            pivotInitialized = true;
            ApplyCameraTransformImmediate();
        }
    }

    private void LateUpdate()
    {
        if (!GameplayExitController.IsMenuOpen && allowOverviewToggle && Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame)
        {
            inOverviewMode = !inOverviewMode;
        }

        if (inOverviewMode)
        {
            transform.position = Vector3.Lerp(transform.position, overviewPosition, Time.deltaTime * 6f);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(overviewEuler), Time.deltaTime * 6f);
            return;
        }

        if (target == null)
            return;

        HandleOrbitAndZoomInput();

        Vector3 desiredPivot = target.position + targetOffset;
        if (!pivotInitialized)
        {
            currentPivotPos = desiredPivot;
            pivotInitialized = true;
        }
        else
        {
            currentPivotPos = Vector3.SmoothDamp(currentPivotPos, desiredPivot, ref followVelocity, followSmoothTime);
        }

        ApplyCameraTransform(currentPivotPos);
    }

    private void HandleOrbitAndZoomInput()
    {
        if (GameplayExitController.IsMenuOpen)
            return;

        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                float dir = Mathf.Sign(scroll);
                distance = Mathf.Clamp(distance - dir * zoomStep, minDistance, maxDistance);
            }

            bool canOrbitMouse = !orbitOnlyWhileRightMouseHeld || Mouse.current.rightButton.isPressed;
            if (canOrbitMouse)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                yaw += delta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, minPitch, maxPitch);
            }
        }

        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            if (rightStick.sqrMagnitude > 0.01f)
            {
                yaw += rightStick.x * gamepadSensitivity * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - rightStick.y * gamepadSensitivity * Time.deltaTime, minPitch, maxPitch);
            }
        }
    }

    private void ApplyCameraTransformImmediate()
    {
        if (target == null)
            return;

        currentPivotPos = target.position + targetOffset;
        ApplyCameraTransform(currentPivotPos);
    }

    private void ApplyCameraTransform(Vector3 pivot)
    {
        Quaternion orbitRot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 backDir = orbitRot * Vector3.back;
        float resolvedDist = ResolveCollisionDistance(pivot, backDir, distance);

        transform.position = pivot + backDir * resolvedDist;
        transform.rotation = orbitRot;

        if (cachedCamera != null && Mathf.Abs(cachedCamera.fieldOfView - gameplayFov) > 0.05f)
            cachedCamera.fieldOfView = gameplayFov;
    }

    private float ResolveCollisionDistance(Vector3 pivot, Vector3 dir, float desiredDistance)
    {
        if (Physics.SphereCast(
                pivot,
                collisionRadius,
                dir,
                out RaycastHit hit,
                desiredDistance,
                collisionMask,
                QueryTriggerInteraction.Ignore))
        {
            // Ignorar colisión con el propio personaje seguido
            if (target != null && (hit.transform == target || hit.transform.IsChildOf(target.root)))
                return desiredDistance;

            return Mathf.Clamp(hit.distance - collisionPadding, 0.75f, desiredDistance);
        }

        return desiredDistance;
    }
}
