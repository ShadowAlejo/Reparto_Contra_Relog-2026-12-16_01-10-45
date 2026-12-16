using UnityEngine;
public sealed class DeliveryPoint : MonoBehaviour
{
    [SerializeField] private int deliveryPointId;
    [SerializeField] private Collider dropOffTrigger;
    public int Id => deliveryPointId;
    public Collider Trigger => dropOffTrigger;
    public void Configure(int id, Collider trigger) { deliveryPointId = id; dropOffTrigger = trigger; }
    public bool Contains(Vector3 position)
    {
        if (dropOffTrigger == null || !dropOffTrigger.enabled || !dropOffTrigger.gameObject.activeInHierarchy) return false;
        // El trigger está sobre el suelo y el pivote del jugador está a otra altura.
        // Comprobar la huella horizontal evita que una zona visible rechace la entrega.
        Bounds bounds = dropOffTrigger.bounds;
        Vector3 probe = new Vector3(position.x, bounds.center.y, position.z);
        Vector3 nearest = dropOffTrigger.ClosestPoint(probe);
        nearest.y = probe.y;
        return Vector3.Distance(nearest, probe) <= 0.45f && Mathf.Abs(position.y - bounds.center.y) <= 2.5f;
    }
}
