using UnityEngine;

/// <summary>
/// Mueve peatones de City People a lo largo de rutas sobre aceras y pasos peatonales,
/// soportando circuitos cerrados (manzanas completas), rutas ida y vuelta (ping-pong),
/// pausas naturales con animación idle y desincronización de pasos.
/// </summary>
public sealed class CityPeopleSidewalkWalker : MonoBehaviour
{
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private string walkState = "locom_m_basicWalk_30f";
    [SerializeField] private string idleState = "idle_m_2_220f";
    [SerializeField] private Vector3[] waypoints;
    [SerializeField, Min(0.1f)] private float speed = 1.15f;
    [SerializeField, Min(0.1f)] private float turnSpeed = 9f;
    [SerializeField] private bool pingPong;
    [SerializeField, Min(0f)] private float endpointPauseSeconds;
    [SerializeField] private float animatorSpeedMultiplier = 1f;

    private int targetIndex;
    private int directionStep = 1;
    private float pauseTimer;
    private bool isPaused;
    private string resolvedWalkState;
    private string resolvedIdleState;

    private static readonly string[] WalkFallbacks =
    {
        "locom_m_basicWalk_30f",
        "locom_f_basicWalk_30f",
        "forward",
        "locom_m_slowWalk_40f",
        "locom_f_slowWalk_40f"
    };

    private static readonly string[] IdleFallbacks =
    {
        "idle_m_2_220f",
        "idle_f_1_150f",
        "idle",
        "idle_f_2_190f",
        "idle_phoneTalking_180f"
    };

    public void Configure(Animator animator, string state, Vector3[] route, float walkSpeed)
    {
        Configure(animator, state, string.Empty, route, walkSpeed, true, 0f, 0, 1f);
    }

    public void Configure(
        Animator animator,
        string walkAnimState,
        string idleAnimState,
        Vector3[] route,
        float walkSpeed,
        bool usePingPong,
        float pauseAtEnds,
        int initialTargetIndex = 1,
        float animSpeed = 1f)
    {
        characterAnimator = animator;
        walkState = walkAnimState;
        idleState = idleAnimState;
        waypoints = route;
        speed = Mathf.Max(0.1f, walkSpeed);
        pingPong = usePingPong;
        endpointPauseSeconds = Mathf.Max(0f, pauseAtEnds);
        animatorSpeedMultiplier = Mathf.Clamp(animSpeed, 0.65f, 1.45f);
        if (route != null && route.Length > 1)
            targetIndex = Mathf.Clamp(initialTargetIndex, 0, route.Length - 1);
    }

    private void Start()
    {
        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>();

        if (waypoints == null || waypoints.Length < 2)
        {
            ResolveStates();
            PlayAnimation(resolvedIdleState, true);
            enabled = false;
            return;
        }

        targetIndex = Mathf.Clamp(targetIndex, 0, waypoints.Length - 1);
        if (Vector3.SqrMagnitude(waypoints[targetIndex] - transform.position) < 0.01f)
            AdvanceWaypoint(out _);

        ResolveStates();
        if (characterAnimator != null)
        {
            characterAnimator.applyRootMotion = false;
            characterAnimator.speed = animatorSpeedMultiplier;
        }
        PlayAnimation(resolvedWalkState, true);
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length < 2) return;

        if (isPaused)
        {
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f)
            {
                isPaused = false;
                if (characterAnimator != null)
                    characterAnimator.speed = animatorSpeedMultiplier;
                PlayAnimation(resolvedWalkState, false);
            }
            return;
        }

        Vector3 target = waypoints[targetIndex];
        Vector3 planarDelta = target - transform.position;
        planarDelta.y = 0f;

        if (planarDelta.sqrMagnitude > 0.0025f)
        {
            Quaternion desiredRot = Quaternion.LookRotation(planarDelta.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, turnSpeed * Time.deltaTime);
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        }
        else
        {
            transform.position = target;
            AdvanceWaypoint(out bool hitEndpoint);
            if (hitEndpoint && endpointPauseSeconds > 0.05f && !string.IsNullOrEmpty(resolvedIdleState))
            {
                isPaused = true;
                pauseTimer = endpointPauseSeconds + Random.Range(0f, 0.55f);
                if (characterAnimator != null)
                    characterAnimator.speed = 1f;
                PlayAnimation(resolvedIdleState, false);
            }
        }
    }

    private void AdvanceWaypoint(out bool hitEndpoint)
    {
        hitEndpoint = false;
        if (!pingPong)
        {
            targetIndex = (targetIndex + 1) % waypoints.Length;
            if (targetIndex == 0) hitEndpoint = true;
            return;
        }

        int next = targetIndex + directionStep;
        if (next >= waypoints.Length)
        {
            directionStep = -1;
            targetIndex = waypoints.Length - 2;
            hitEndpoint = true;
        }
        else if (next < 0)
        {
            directionStep = 1;
            targetIndex = 1;
            hitEndpoint = true;
        }
        else
        {
            targetIndex = next;
        }
    }

    private void ResolveStates()
    {
        resolvedWalkState = ResolveValidState(walkState, WalkFallbacks);
        resolvedIdleState = ResolveValidState(idleState, IdleFallbacks);
    }

    private string ResolveValidState(string preferred, string[] fallbacks)
    {
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
            return preferred;

        if (!string.IsNullOrEmpty(preferred) && characterAnimator.HasState(0, Animator.StringToHash(preferred)))
            return preferred;

        foreach (string candidate in fallbacks)
        {
            if (characterAnimator.HasState(0, Animator.StringToHash(candidate)))
                return candidate;
        }

        return preferred;
    }

    private void PlayAnimation(string stateName, bool randomizeStartOffset)
    {
        if (characterAnimator == null || string.IsNullOrEmpty(stateName)) return;

        int hash = Animator.StringToHash(stateName);
        if (!characterAnimator.HasState(0, hash)) return;

        float offset = randomizeStartOffset ? Random.Range(0f, 1f) : 0f;
        if (randomizeStartOffset)
            characterAnimator.Play(hash, 0, offset);
        else
            characterAnimator.CrossFadeInFixedTime(hash, 0.22f, 0, offset);
    }

    private void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = new Color(0.15f, 0.9f, 1f, 0.9f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Gizmos.DrawSphere(waypoints[i] + Vector3.up * 0.12f, 0.18f);
            if (i + 1 < waypoints.Length)
                Gizmos.DrawLine(waypoints[i] + Vector3.up * 0.12f, waypoints[i + 1] + Vector3.up * 0.12f);
            else if (!pingPong)
                Gizmos.DrawLine(waypoints[i] + Vector3.up * 0.12f, waypoints[0] + Vector3.up * 0.12f);
        }
    }
}
