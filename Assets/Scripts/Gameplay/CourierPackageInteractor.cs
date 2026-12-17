using UnityEngine;
using UnityEngine.InputSystem;
#if MIRROR_PRESENT
using Mirror;
#endif
[DisallowMultipleComponent]
public sealed class CourierPackageInteractor : MonoBehaviour
{
    public DeliveryOrder Order { get; private set; }
    public Transform CarryPoint { get; private set; }
    private CourierCharacterController controller;
    private DeliveryOrderManager manager;

    private void Awake()
    {
        controller = GetComponent<CourierCharacterController>();
        var anchor = transform.Find("CarryPoint");
        if (anchor == null) { var go = new GameObject("CarryPoint"); anchor = go.transform; anchor.SetParent(transform, false); anchor.localPosition = new Vector3(0, 1.15f, 0.65f); }
        CarryPoint = anchor;
    }
    private void Update()
    {
        if (controller == null || !controller.IsLocalControlled || Keyboard.current == null || GameplayExitController.IsMenuOpen) return;
        if (manager == null) manager = FindFirstObjectByType<DeliveryOrderManager>();
        if (manager == null) return;
        if (Keyboard.current.qKey.wasPressedThisFrame)
        {
#if MIRROR_PRESENT
            if (NetworkClient.active && TryGetComponent(out RepartoNetworkCourier net)) net.CmdDropPackage();
            else
#endif
                manager.Drop(this);
        }
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
#if MIRROR_PRESENT
            if (NetworkClient.active && TryGetComponent(out RepartoNetworkCourier net)) net.CmdInteractWithPackage();
            else
#endif
                manager.Interact(this);
        }
    }
    public void Assign(DeliveryOrder order) { Order = order; }
    private void OnDisable() { DropOnServerOrOffline(); }
    private void OnDestroy() { DropOnServerOrOffline(); }
    private void DropOnServerOrOffline()
    {
#if MIRROR_PRESENT
        if (NetworkClient.active && !NetworkServer.active) return;
#endif
        var currentManager = manager != null ? manager : FindFirstObjectByType<DeliveryOrderManager>();
        if (currentManager != null) currentManager.Drop(this);
    }
}
