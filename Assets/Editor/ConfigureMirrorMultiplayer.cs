#if MIRROR_PRESENT
using System;
using System.IO;
using Mirror;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConfigureMirrorMultiplayer
{
    private const string MenuPath = "Assets/Scenes/MenuLobby.unity";
    private const string BarrioPath = "Assets/Scenes/Barrio.unity";
    private const string IndustrialPath = "Assets/Scenes/ZonaIndustrial.unity";
    private const string SamplePath = "Assets/Scenes/SampleScene.unity";
    private const string NetworkFolder = "Assets/Prefabs/Networking";
    private const string RoomPrefabPath = NetworkFolder + "/RepartoRoomPlayer.prefab";
    private static readonly string[] Names = { "Luna", "Mateo", "Sara", "Bruno" };

    [MenuItem("Tools/Multiplayer/Configure Mirror in All Game Scenes")]
    public static void Configure()
    {
        if (!Directory.Exists(NetworkFolder)) Directory.CreateDirectory(NetworkFolder);
        GameObject roomPrefab = EnsureRoomPrefab();
        GameObject[] couriers = new GameObject[Names.Length];
        for (int i = 0; i < Names.Length; i++) couriers[i] = EnsureCourierPrefab(Names[i]);
        if (Array.Exists(couriers, p => p == null))
        {
            Debug.LogError("Mirror: faltan prefabs de repartidor. Ejecuta Tools/Characters/Build Playable Characters, Spawn Zone & Camera antes de configurar Mirror.");
            return;
        }

        var original = EditorSceneManager.GetActiveScene().path;
        ConfigureMenu(roomPrefab, couriers);
        ConfigureGameplayScene(BarrioPath);
        ConfigureGameplayScene(IndustrialPath);
        ConfigureGameplayScene(SamplePath);
        if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
        AssetDatabase.SaveAssets();
        Debug.Log("Mirror configurado en MenuLobby, Barrio, ZonaIndustrial y SampleScene.");
    }

    private static GameObject EnsureRoomPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);
        if (existing != null) return existing;
        var go = new GameObject("RepartoRoomPlayer");
        go.AddComponent<NetworkIdentity>();
        var player = go.AddComponent<RepartoRoomPlayer>();
        player.showRoomGUI = false;
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, RoomPrefabPath);
        UnityEngine.Object.DestroyImmediate(go);
        return prefab;
    }

    private static GameObject EnsureCourierPrefab(string name)
    {
        string path = "Assets/Characters/Prefabs/Courier_" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return null;
        var root = PrefabUtility.LoadPrefabContents(path);
        EnsureCourierNetworkComponents(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    [MenuItem("Tools/Multiplayer/Repair Courier Prefabs")]
    public static void RepairCourierPrefabs()
    {
        foreach (var name in Names) EnsureCourierPrefab(name);
        AssetDatabase.SaveAssets();
        Debug.Log("Componentes de red restaurados en los cuatro repartidores.");
    }

    public static void EnsureCourierNetworkComponents(GameObject root)
    {
        if (root.GetComponent<NetworkIdentity>() == null) root.AddComponent<NetworkIdentity>();
        if (root.GetComponent<RepartoNetworkCourier>() == null) root.AddComponent<RepartoNetworkCourier>();
        if (root.GetComponent<CourierPackageInteractor>() == null) root.AddComponent<CourierPackageInteractor>();
        var transformSync = root.GetComponent<NetworkTransformReliable>();
        if (transformSync == null) transformSync = root.AddComponent<NetworkTransformReliable>();
        transformSync.syncDirection = SyncDirection.ClientToServer;
        transformSync.target = root.transform;
        var animatorSync = root.GetComponent<NetworkAnimator>();
        if (animatorSync == null) animatorSync = root.AddComponent<NetworkAnimator>();
        animatorSync.clientAuthority = true;
        animatorSync.syncDirection = SyncDirection.ClientToServer;
        animatorSync.animator = root.GetComponentInChildren<Animator>();
    }

    private static void ConfigureMenu(GameObject roomPrefab, GameObject[] couriers)
    {
        var scene = EditorSceneManager.OpenScene(MenuPath);
        var manager = UnityEngine.Object.FindFirstObjectByType<RepartoNetworkManager>();
        if (manager == null)
        {
            var go = new GameObject("MirrorNetworkManager");
            manager = go.AddComponent<RepartoNetworkManager>();
        }
        var transport = manager.GetComponent<kcp2k.KcpTransport>();
        if (transport == null) transport = manager.gameObject.AddComponent<kcp2k.KcpTransport>();
        transport.Port = 7777;
        manager.transport = transport;
        manager.offlineScene = MenuPath;
        manager.onlineScene = "";
        manager.RoomScene = MenuPath;
        manager.GameplayScene = BarrioPath;
        manager.roomPlayerPrefab = roomPrefab.GetComponent<RepartoRoomPlayer>();
        manager.playerPrefab = couriers[0];
        manager.spawnPrefabs.Clear();
        foreach (var courier in couriers) manager.spawnPrefabs.Add(courier);
        manager.maxConnections = 4;
        manager.minPlayers = 1;
        manager.autoCreatePlayer = true;
        manager.dontDestroyOnLoad = true;
        manager.runInBackground = true;
        manager.showRoomGUI = false;
        var serialized = new SerializedObject(manager);
        var array = serialized.FindProperty("courierPrefabs");
        array.arraySize = couriers.Length;
        for (int i = 0; i < couriers.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = couriers[i];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureGameplayScene(string path)
    {
        if (!File.Exists(path)) return;
        var scene = EditorSceneManager.OpenScene(path);
        var orders = UnityEngine.Object.FindFirstObjectByType<DeliveryOrderManager>();
        if (orders != null && orders.GetComponent<NetworkIdentity>() == null)
            orders.gameObject.AddComponent<NetworkIdentity>();
        var zone = UnityEngine.Object.FindFirstObjectByType<PlayableCharacterSpawnZone>();
        if (zone != null)
        {
            var serialized = new SerializedObject(zone);
            serialized.FindProperty("autoSpawnOnStart").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
#endif
