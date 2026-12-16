using UnityEngine;
public sealed class PackageInteractable : MonoBehaviour
{
    public int orderId;
    public Vector3 origin;
    public DeliveryOrderManager manager;
    public void Configure(int id, DeliveryOrderManager owner) { orderId = id; manager = owner; origin = transform.position; }
}
