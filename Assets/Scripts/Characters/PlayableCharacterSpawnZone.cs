using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
#if MIRROR_PRESENT
using Mirror;
#endif

/// <summary>
/// Zona de Spawn Cooperativa (1 a 4 jugadores) frente al Depósito de Mensajería:
/// - Mantiene los 4 puntos de aparición (Slot 1 a Slot 4) con color, orientación y Gizmos visibles.
/// - Permite instanciar a cualquier repartidor jugable (Luna, Mateo, Sara o Bruno) en un slot específico,
///   soportando también personajes repetidos si dos jugadores eligen el mismo (Personajes_Jugables.md).
/// - En modo local / prueba rápida en escena, genera al personaje activo (o al equipo completo de 4 en sus
///   plataformas) y permite cambiar entre Luna [1], Mateo [2], Sara [3] y Bruno [4], o reaparecer en su
///   plataforma con [R], actualizando automáticamente la cámara en tercera persona.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayableCharacterSpawnZone : MonoBehaviour
{
    public const string SelectedCourierPrefKey = "Reparto.SelectedCourierId";

    [Header("Prefabs de los 4 Repartidores Jugables")]
    [SerializeField] private GameObject[] courierPrefabs = new GameObject[4];
    [SerializeField] private RuntimeAnimatorController sharedCourierAnimatorController;

    [Header("Puntos de Aparición (4 Slots Cooperativos)")]
    [SerializeField] private Transform[] spawnSlots = new Transform[4];

    [Header("Cámara de Seguimiento")]
    [SerializeField] private CourierThirdPersonCamera thirdPersonCamera;

    [Header("Modo Inicio de Escena / Prueba Local")]
    [Tooltip("Instancia automáticamente los personajes al iniciar la escena si no hay red activa.")]
    [SerializeField] private bool autoSpawnOnStart = true;
    [Tooltip("Si está activo, muestra a los otros 3 repartidores en espera sobre sus plataformas de spawn y permite alternar el control entre los 4 con las teclas 1-4.")]
    [SerializeField] private bool spawnFullTeamShowcase = true;
    [SerializeField] private PlayableCourierId initialCourier = PlayableCourierId.Luna;
    [SerializeField] private bool allowHotkeys1To4 = true;
    [SerializeField] private bool showCornerHudHint = true;

    private readonly List<CourierCharacterController> spawnedInstances = new List<CourierCharacterController>(4);
    private CourierCharacterController activeLocalCourier;
    private int activeSlotIndex;

    public CourierCharacterController ActiveLocalCourier => activeLocalCourier;
    public IReadOnlyList<Transform> SpawnSlots => spawnSlots;
    public IReadOnlyList<GameObject> CourierPrefabs => courierPrefabs;

    public void ConfigureReferences(
        GameObject[] prefabs,
        Transform[] slots,
        CourierThirdPersonCamera cameraRig,
        RuntimeAnimatorController animatorController = null)
    {
        courierPrefabs = prefabs;
        spawnSlots = slots;
        thirdPersonCamera = cameraRig;
        if (animatorController != null)
            sharedCourierAnimatorController = animatorController;
    }

    private void Awake()
    {
        if (thirdPersonCamera == null && Camera.main != null)
            thirdPersonCamera = Camera.main.GetComponent<CourierThirdPersonCamera>();
    }

    private void Start()
    {
#if MIRROR_PRESENT
        if (NetworkClient.active || NetworkServer.active) return;
#endif
        if (FindFirstObjectByType<DeliveryOrderManager>() != null)
            showCornerHudHint = false;
        if (!autoSpawnOnStart)
            return;

        int savedIndex = PlayerPrefs.GetInt(SelectedCourierPrefKey, (int)initialCourier);
        savedIndex = Mathf.Clamp(savedIndex, 0, 3);
        initialCourier = (PlayableCourierId)savedIndex;

        if (spawnFullTeamShowcase)
        {
            SpawnAllFourSlots((int)initialCourier);
        }
        else
        {
            SpawnSingleLocalCourier(initialCourier, 0);
        }
    }

    private void Update()
    {
#if MIRROR_PRESENT
        if (NetworkClient.active || NetworkServer.active) return;
#endif
        if (Keyboard.current == null || GameplayExitController.IsMenuOpen)
            return;

        if (allowHotkeys1To4)
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame) ActivateOrSwitchCourier(PlayableCourierId.Luna);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame) ActivateOrSwitchCourier(PlayableCourierId.Mateo);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame) ActivateOrSwitchCourier(PlayableCourierId.Sara);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame) ActivateOrSwitchCourier(PlayableCourierId.Bruno);
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            RespawnActiveCourierAtSlot();
        }
    }

    /// <summary>
    /// Instancia un repartidor específico en el slot indicado (útil para Host/Clientes en multijugador o local).
    /// </summary>
    public CourierCharacterController SpawnCourierAtSlot(PlayableCourierId courierId, int slotIndex, bool isLocalPlayer)
    {
        GameObject prefab = GetPrefabForCourier(courierId);
        if (prefab == null)
        {
            Debug.LogWarning($"[PlayableCharacterSpawnZone] Falta asignar el prefab para {courierId}.");
            return null;
        }

        Transform slot = GetSpawnSlot(slotIndex);
        Vector3 pos = slot != null ? slot.position : transform.position + Vector3.right * (slotIndex * 1.6f);
        Quaternion rot = slot != null ? slot.rotation : transform.rotation;

        GameObject instance = Instantiate(prefab, pos, rot);
        instance.name = $"Courier_{courierId}_Slot{slotIndex + 1}";

        var anim = instance.GetComponentInChildren<Animator>();
        if (anim != null && anim.runtimeAnimatorController == null && sharedCourierAnimatorController != null)
        {
            anim.runtimeAnimatorController = sharedCourierAnimatorController;
            anim.Rebind();
            anim.Update(0f);
        }

        var controller = instance.GetComponent<CourierCharacterController>();
        if (controller == null)
            controller = instance.AddComponent<CourierCharacterController>();

        controller.IsLocalControlled = isLocalPlayer;
        if (instance.GetComponent<CourierPackageInteractor>() == null)
            instance.AddComponent<CourierPackageInteractor>();
        if (thirdPersonCamera != null)
            controller.SetCameraTransform(thirdPersonCamera.transform);

        spawnedInstances.Add(controller);

        if (isLocalPlayer)
        {
            SetActiveLocalCourier(controller, slotIndex, snapCamera: true);
        }

        return controller;
    }

    public void SpawnAllFourSlots(int activeIndex = 0)
    {
        ClearSpawnedCouriers();
        activeIndex = Mathf.Clamp(activeIndex, 0, 3);

        for (int i = 0; i < 4; i++)
        {
            bool isLocal = i == activeIndex;
            SpawnCourierAtSlot((PlayableCourierId)i, i, isLocal);
        }
    }

    public void SpawnSingleLocalCourier(PlayableCourierId courierId, int slotIndex = 0)
    {
        ClearSpawnedCouriers();
        SpawnCourierAtSlot(courierId, slotIndex, isLocalPlayer: true);
    }

    public void ActivateOrSwitchCourier(PlayableCourierId courierId)
    {
        PlayerPrefs.SetInt(SelectedCourierPrefKey, (int)courierId);

        if (spawnFullTeamShowcase && spawnedInstances.Count == 4)
        {
            int idx = Mathf.Clamp((int)courierId, 0, spawnedInstances.Count - 1);
            SetActiveLocalCourier(spawnedInstances[idx], idx, snapCamera: false);
            return;
        }

        // Reemplazar personaje único conservando su posición actual o slot
        Vector3 pos = activeLocalCourier != null ? activeLocalCourier.transform.position : GetSpawnSlot(0).position;
        Quaternion rot = activeLocalCourier != null ? activeLocalCourier.transform.rotation : GetSpawnSlot(0).rotation;

        ClearSpawnedCouriers();
        CourierCharacterController created = SpawnCourierAtSlot(courierId, 0, isLocalPlayer: true);
        if (created != null)
        {
            var cc = created.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            created.transform.SetPositionAndRotation(pos, rot);
            if (cc != null) cc.enabled = true;
        }
    }

    public void RespawnActiveCourierAtSlot()
    {
        if (activeLocalCourier == null)
            return;

        var packageInteractor = activeLocalCourier.GetComponent<CourierPackageInteractor>();
        if (packageInteractor != null && packageInteractor.Order != null)
        {
            var orderManager = FindFirstObjectByType<DeliveryOrderManager>();
            if (orderManager != null) orderManager.Drop(packageInteractor);
        }

        Transform slot = GetSpawnSlot(activeSlotIndex);
        if (slot == null)
            return;

        var cc = activeLocalCourier.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        activeLocalCourier.transform.SetPositionAndRotation(slot.position, slot.rotation);
        if (cc != null) cc.enabled = true;

        if (thirdPersonCamera != null)
            thirdPersonCamera.SetTarget(activeLocalCourier.transform, snapImmediately: true);
    }

    private void SetActiveLocalCourier(CourierCharacterController targetController, int slotIndex, bool snapCamera)
    {
        for (int i = 0; i < spawnedInstances.Count; i++)
        {
            if (spawnedInstances[i] != null)
                spawnedInstances[i].IsLocalControlled = (spawnedInstances[i] == targetController);
        }

        activeLocalCourier = targetController;
        activeSlotIndex = slotIndex;

        if (thirdPersonCamera != null && activeLocalCourier != null)
        {
            thirdPersonCamera.SetTarget(activeLocalCourier.transform, snapImmediately: snapCamera);
        }
    }

    public void ClearSpawnedCouriers()
    {
        for (int i = spawnedInstances.Count - 1; i >= 0; i--)
        {
            if (spawnedInstances[i] != null)
                Destroy(spawnedInstances[i].gameObject);
        }
        spawnedInstances.Clear();
        activeLocalCourier = null;
    }

    public Transform GetSpawnSlot(int index)
    {
        if (spawnSlots == null || spawnSlots.Length == 0)
            return transform;

        int safe = Mathf.Clamp(index, 0, spawnSlots.Length - 1);
        return spawnSlots[safe] != null ? spawnSlots[safe] : transform;
    }

    public GameObject GetPrefabForCourier(PlayableCourierId courierId)
    {
        if (courierPrefabs == null || courierPrefabs.Length == 0)
            return null;

        int idx = Mathf.Clamp((int)courierId, 0, courierPrefabs.Length - 1);
        return courierPrefabs[idx];
    }

    private void OnGUI()
    {
        if (!showCornerHudHint || activeLocalCourier == null)
            return;

        var profile = activeLocalCourier.GetComponent<PlayableCharacterProfile>();
        string charLabel = profile != null
            ? $"{profile.displayName} — {profile.roleTitle}"
            : activeLocalCourier.name;

        const float width = 620f;
        const float height = 74f;
        Rect boxRect = new Rect(16f, 16f, width, height);

        Color prev = GUI.color;
        GUI.color = new Color(0.07f, 0.10f, 0.16f, 0.86f);
        GUI.Box(boxRect, GUIContent.none);
        GUI.color = prev;

        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold,
            normal = { textColor = profile != null ? Color.Lerp(profile.primaryColor, Color.white, 0.35f) : Color.white }
        };

        GUIStyle subStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 12,
            normal = { textColor = new Color(0.88f, 0.91f, 0.96f, 1f) }
        };

        GUI.Label(new Rect(28f, 22f, width - 24f, 22f), $"Repartidor activo: {charLabel}", titleStyle);
        GUI.Label(new Rect(28f, 44f, width - 24f, 20f), "WASD: Mover | Shift: Correr | Espacio: Saltar | 1-4: Cambiar | Clic Der: Cámara | V: Mapa | R: Spawn", subStyle);
    }

    private void OnDrawGizmos()
    {
        if (spawnSlots == null)
            return;

        Color[] slotColors =
        {
            new Color(0.12f, 0.71f, 0.68f, 0.85f), // Luna - Turquesa
            new Color(1.00f, 0.48f, 0.10f, 0.85f), // Mateo - Naranja
            new Color(0.49f, 0.34f, 0.76f, 0.85f), // Sara - Violeta
            new Color(0.62f, 0.85f, 0.15f, 0.85f)  // Bruno - Verde lima
        };

        for (int i = 0; i < spawnSlots.Length; i++)
        {
            Transform slot = spawnSlots[i];
            if (slot == null) continue;

            Gizmos.color = slotColors[i % slotColors.Length];
            Gizmos.DrawWireSphere(slot.position + Vector3.up * 0.08f, 0.55f);
            Gizmos.DrawLine(slot.position + Vector3.up * 0.1f, slot.position + Vector3.up * 0.1f + slot.forward * 0.95f);
        }
    }
}
