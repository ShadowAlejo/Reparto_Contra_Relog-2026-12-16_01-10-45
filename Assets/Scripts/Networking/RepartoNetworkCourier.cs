using Mirror;
using UnityEngine;

[RequireComponent(typeof(NetworkIdentity))]
public sealed class RepartoNetworkCourier : NetworkBehaviour
{
    private CourierCharacterController controller;

    private void Awake()
    {
        controller = GetComponent<CourierCharacterController>();
        if (controller != null) controller.IsLocalControlled = false;
    }

    public override void OnStartLocalPlayer()
    {
        if (controller != null) controller.IsLocalControlled = true;
        var cameraRig = FindFirstObjectByType<CourierThirdPersonCamera>();
        if (cameraRig != null)
        {
            if (controller != null) controller.SetCameraTransform(cameraRig.transform);
            cameraRig.SetTarget(transform, snapImmediately: true);
        }
    }

    public override void OnStopLocalPlayer()
    {
        if (controller != null) controller.IsLocalControlled = false;
    }

    [Command]
    public void CmdInteractWithPackage()
    {
        var manager = FindFirstObjectByType<DeliveryOrderManager>();
        var interactor = GetComponent<CourierPackageInteractor>();
        if (manager != null && interactor != null) manager.Interact(interactor);
    }

    [Command]
    public void CmdDropPackage()
    {
        var manager = FindFirstObjectByType<DeliveryOrderManager>();
        var interactor = GetComponent<CourierPackageInteractor>();
        if (manager != null && interactor != null) manager.Drop(interactor);
    }
}
