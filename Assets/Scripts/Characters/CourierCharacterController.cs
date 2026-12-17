using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Controlador en tercera persona para los personajes jugables de "Reparto a contrarreloj".
/// - Mismas capacidades principales para los 4 repartidores (Personajes_Jugables.md).
/// - Movimiento relativo a la cámara activa (Caminar, Trotar, Correr/Sprint, Saltar y Caer).
/// - Sincroniza parámetros del Animator Humanoid:
///     Speed (float 0..1: 0=Idle, 0.35=Walk, 0.7=Jog, 1.0=Run)
///     MoveMagnitude (float 0..1)
///     IsMoving (bool)
///     IsGrounded (bool)
///     IsSprinting (bool)
///     VerticalSpeed (float)
///     Jump (trigger)
///     Celebrate (trigger opcional)
/// - Nota: la animación de levantar/cargar cajas aún no existe, por lo que no se incluye aquí.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
public sealed class CourierCharacterController : MonoBehaviour
{
    private static readonly int HashSpeed = Animator.StringToHash("Speed");
    private static readonly int HashMoveMagnitude = Animator.StringToHash("MoveMagnitude");
    private static readonly int HashIsMoving = Animator.StringToHash("IsMoving");
    private static readonly int HashIsGrounded = Animator.StringToHash("IsGrounded");
    private static readonly int HashIsSprinting = Animator.StringToHash("IsSprinting");
    private static readonly int HashVerticalSpeed = Animator.StringToHash("VerticalSpeed");
    private static readonly int HashJump = Animator.StringToHash("Jump");
    private static readonly int HashCelebrate = Animator.StringToHash("Celebrate");

    [Header("Control de Jugador")]
    [Tooltip("Solo el personaje controlado localmente procesa entrada de teclado/gamepad.")]
    [SerializeField] private bool isLocalControlled = true;

    [Header("Velocidades Iguales para Todos los Repartidores")]
    [SerializeField] private float walkSpeed = 3.6f;
    [SerializeField] private float sprintSpeed = 6.2f;
    [SerializeField] private float rotationSmoothTime = 0.08f;
    [SerializeField] private float speedChangeRate = 11f;

    [Header("Salto y Gravedad")]
    [SerializeField] private float jumpHeight = 1.15f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float groundedStickForce = -2.5f;
    [SerializeField] private float groundCheckRadius = 0.24f;
    [SerializeField] private float groundCheckOffset = 0.08f;
    [SerializeField] private LayerMask groundLayers = ~0;

    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private RuntimeAnimatorController fallbackController;
    [SerializeField] private Transform cameraTransform;

    private CharacterController characterController;
    private float currentPlanarSpeed;
    private float targetRotationYaw;
    private float rotationVelocity;
    private float verticalVelocity;
    private float jumpGroundIgnoreTimer;
    private float normalizedAnimSpeed;
    private bool isGrounded = true;

    public bool IsLocalControlled
    {
        get => isLocalControlled;
        set => isLocalControlled = value;
    }

    public bool IsGrounded => isGrounded;
    public float CurrentPlanarSpeed => currentPlanarSpeed;
    public Animator CharacterAnimator => animator;

    public void SetCameraTransform(Transform cam)
    {
        cameraTransform = cam;
    }

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            if (animator.runtimeAnimatorController == null && fallbackController != null)
                animator.runtimeAnimatorController = fallbackController;

            animator.applyRootMotion = false;
        }
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        targetRotationYaw = transform.eulerAngles.y;
    }

    private void Update()
    {
        if (!isLocalControlled) return;
        CheckGrounded();
        HandleJumpAndGravity();
        HandleMovement();
        UpdateAnimator();
    }

    private void CheckGrounded()
    {
        if (jumpGroundIgnoreTimer > 0f)
        {
            jumpGroundIgnoreTimer -= Time.deltaTime;
            isGrounded = false;
            return;
        }

        if (verticalVelocity > 0.05f)
        {
            isGrounded = false;
            return;
        }

        if (characterController.isGrounded)
        {
            isGrounded = true;
            return;
        }

        // SphereCast corto hacia abajo ignorando el propio CharacterController del personaje
        Vector3 castOrigin = transform.position + Vector3.up * (groundCheckRadius + 0.12f);
        float castDist = 0.12f + groundCheckOffset;
        int hitCount = Physics.SphereCastNonAlloc(
            castOrigin,
            groundCheckRadius,
            Vector3.down,
            groundHitsBuffer,
            castDist,
            groundLayers,
            QueryTriggerInteraction.Ignore);

        bool foundGround = false;
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = groundHitsBuffer[i].collider;
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform))
                continue;

            foundGround = true;
            break;
        }

        isGrounded = foundGround;
    }

    private readonly RaycastHit[] groundHitsBuffer = new RaycastHit[8];

    private void HandleJumpAndGravity()
    {
        bool jumpPressed = false;
        bool celebratePressed = false;

        bool menuBlocked = GameplayExitController.IsMenuOpen;

        if (isLocalControlled && !menuBlocked)
        {
            if (Keyboard.current != null)
            {
                jumpPressed |= Keyboard.current.spaceKey.wasPressedThisFrame;
                celebratePressed |= Keyboard.current.gKey.wasPressedThisFrame;
            }
            if (Gamepad.current != null)
            {
                jumpPressed |= Gamepad.current.buttonSouth.wasPressedThisFrame;
                celebratePressed |= Gamepad.current.dpad.up.wasPressedThisFrame;
            }
        }

        if (isGrounded)
        {
            if (verticalVelocity < 0f)
                verticalVelocity = groundedStickForce;

            if (jumpPressed)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpGroundIgnoreTimer = 0.14f;
                isGrounded = false;
                if (animator != null && animator.runtimeAnimatorController != null)
                    animator.SetTrigger(HashJump);
            }

            if (celebratePressed && animator != null && animator.runtimeAnimatorController != null && currentPlanarSpeed < 0.25f)
            {
                animator.SetTrigger(HashCelebrate);
            }
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }
    }

    private void HandleMovement()
    {
        Vector2 moveInput = ReadMoveInput();
        bool sprinting = ReadSprintInput();

        float inputMag = Mathf.Clamp01(moveInput.magnitude);
        float desiredMaxSpeed = sprinting ? sprintSpeed : walkSpeed;
        float targetSpeed = inputMag > 0.01f ? desiredMaxSpeed * inputMag : 0f;

        currentPlanarSpeed = Mathf.MoveTowards(
            currentPlanarSpeed,
            targetSpeed,
            speedChangeRate * Time.deltaTime);

        Vector3 moveDirection = Vector3.zero;
        if (inputMag > 0.01f)
        {
            Vector3 inputDir = new Vector3(moveInput.x, 0f, moveInput.y).normalized;
            float camYaw = GetReferenceCameraYaw();
            targetRotationYaw = Mathf.Atan2(inputDir.x, inputDir.z) * Mathf.Rad2Deg + camYaw;

            float smoothYaw = Mathf.SmoothDampAngle(
                transform.eulerAngles.y,
                targetRotationYaw,
                ref rotationVelocity,
                rotationSmoothTime);

            transform.rotation = Quaternion.Euler(0f, smoothYaw, 0f);
            moveDirection = Quaternion.Euler(0f, targetRotationYaw, 0f) * Vector3.forward;
        }
        else if (currentPlanarSpeed > 0.01f)
        {
            moveDirection = transform.forward;
        }

        Vector3 velocity = moveDirection * currentPlanarSpeed + Vector3.up * verticalVelocity;
        CollisionFlags flags = characterController.Move(velocity * Time.deltaTime);
        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
        {
            verticalVelocity = -0.5f;
        }

        // Normalizar velocidad para el BlendTree:
        // 0.0 = Idle | ~0.55 = Walk/Jog | 1.0 = Run/Sprint
        float targetNormalized = 0f;
        if (targetSpeed > 0.01f)
        {
            targetNormalized = sprinting
                ? Mathf.Lerp(0.65f, 1.0f, inputMag)
                : Mathf.Lerp(0.25f, 0.58f, inputMag);
        }

        normalizedAnimSpeed = Mathf.MoveTowards(normalizedAnimSpeed, targetNormalized, Time.deltaTime * 4.5f);
    }

    private Vector2 ReadMoveInput()
    {
        if (!isLocalControlled || GameplayExitController.IsMenuOpen)
            return Vector2.zero;

        Vector2 kb = Vector2.zero;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) kb.y += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) kb.y -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) kb.x += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) kb.x -= 1f;
        }

        if (kb.sqrMagnitude > 1f)
            kb.Normalize();

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.sqrMagnitude > kb.sqrMagnitude)
                return Vector2.ClampMagnitude(stick, 1f);
        }

        return kb;
    }

    private bool ReadSprintInput()
    {
        if (!isLocalControlled || GameplayExitController.IsMenuOpen)
            return false;

        bool sprint = false;
        if (Keyboard.current != null)
            sprint |= Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
        if (Gamepad.current != null)
            sprint |= Gamepad.current.leftStickButton.isPressed || Gamepad.current.rightTrigger.ReadValue() > 0.4f;

        return sprint;
    }

    private float GetReferenceCameraYaw()
    {
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        return cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
    }

    private void UpdateAnimator()
    {
        if (animator == null)
            return;

        if (animator.runtimeAnimatorController == null)
        {
            if (fallbackController != null)
                animator.runtimeAnimatorController = fallbackController;
            if (animator.runtimeAnimatorController == null)
                return;
        }

        bool moving = currentPlanarSpeed > 0.12f;
        bool sprinting = currentPlanarSpeed > (walkSpeed + 0.45f);

        animator.SetFloat(HashSpeed, normalizedAnimSpeed);
        animator.SetFloat(HashMoveMagnitude, Mathf.Clamp01(currentPlanarSpeed / Mathf.Max(0.01f, sprintSpeed)));
        animator.SetBool(HashIsMoving, moving);
        animator.SetBool(HashIsGrounded, isGrounded);
        animator.SetBool(HashIsSprinting, sprinting);
        animator.SetFloat(HashVerticalSpeed, verticalVelocity);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = isGrounded ? new Color(0.15f, 0.85f, 0.35f, 0.55f) : new Color(0.95f, 0.3f, 0.2f, 0.55f);
        Vector3 spherePos = transform.position + Vector3.up * (groundCheckRadius - groundCheckOffset);
        Gizmos.DrawWireSphere(spherePos, groundCheckRadius);
    }
}
