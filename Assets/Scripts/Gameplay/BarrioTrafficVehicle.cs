using UnityEngine;

/// <summary>Tráfico ambiental sobre una ruta cerrada. Cede el paso a peatones y repartidores.</summary>
public sealed class BarrioTrafficVehicle : MonoBehaviour
{
    [SerializeField] private Vector3[] waypoints;
    [SerializeField] private float cruiseSpeed = 5f;
    [SerializeField] private float acceleration = 3f;
    [SerializeField] private float braking = 9f;
    [SerializeField] private float turnRate = 95f;
    [SerializeField] private float pedestrianClearance = 1.65f;
    [SerializeField] private float vehicleClearance = 2.3f;
    [SerializeField] private int targetIndex;
    private float speed;
    private CityPeopleSidewalkWalker[] pedestrians;
    private CourierCharacterController[] couriers;
    private BarrioTrafficVehicle[] traffic;
    private float nextScan;

    public void Configure(Vector3[] route, float maxSpeed, int startingTarget)
    {
        waypoints = route;
        cruiseSpeed = maxSpeed;
        targetIndex = startingTarget;
    }

    private void Start() { RefreshActors(); }

    private void Update()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        if (Time.time >= nextScan) RefreshActors();
        Vector3 target = waypoints[targetIndex];
        Vector3 delta = target - transform.position; delta.y = 0f;
        if (delta.magnitude < 0.7f)
        {
            targetIndex = (targetIndex + 1) % waypoints.Length;
            target = waypoints[targetIndex];
            delta = target - transform.position; delta.y = 0f;
        }
        Vector3 forward = delta.sqrMagnitude > .01f ? delta.normalized : transform.forward;
        bool blocked = IsBlocked(forward, Mathf.Max(4.5f, speed * 1.3f + 2f));
        float turnAngle = Vector3.Angle(transform.forward, forward);
        float desiredSpeed = blocked || turnAngle > 18f ? 0f : delta.magnitude < 3f ? Mathf.Min(cruiseSpeed, 2f) : cruiseSpeed;
        speed = Mathf.MoveTowards(speed, desiredSpeed, (blocked || turnAngle > 18f ? braking : acceleration) * Time.deltaTime);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), turnRate * Time.deltaTime);
        if (speed < .02f) return;
        Vector3 next = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        transform.position = next;
    }

    private void RefreshActors()
    {
        pedestrians = FindObjectsByType<CityPeopleSidewalkWalker>(FindObjectsSortMode.None);
        couriers = FindObjectsByType<CourierCharacterController>(FindObjectsSortMode.None);
        traffic = FindObjectsByType<BarrioTrafficVehicle>(FindObjectsSortMode.None);
        nextScan = Time.time + 0.5f;
    }

    private bool IsBlocked(Vector3 forward, float lookAhead)
    {
        if (pedestrians != null) foreach (var p in pedestrians)
            if (p != null && InPath(p.transform.position, forward, lookAhead, pedestrianClearance)) return true;
        if (couriers != null) foreach (var c in couriers)
            if (c != null && InPath(c.transform.position, forward, lookAhead, pedestrianClearance)) return true;
        if (traffic != null) foreach (var car in traffic)
            if (car != null && car != this && InPath(car.transform.position, forward, lookAhead, vehicleClearance)) return true;
        return false;
    }

    private bool InPath(Vector3 position, Vector3 forward, float lookAhead, float clearance)
    {
        Vector3 toActor = position - transform.position; toActor.y = 0f;
        float ahead = Vector3.Dot(toActor, forward);
        if (ahead < -0.5f || ahead > lookAhead) return false;
        Vector3 lateral = toActor - forward * ahead;
        return lateral.sqrMagnitude < clearance * clearance;
    }

    private void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++) Gizmos.DrawLine(waypoints[i] + Vector3.up, waypoints[(i + 1) % waypoints.Length] + Vector3.up);
    }
}
