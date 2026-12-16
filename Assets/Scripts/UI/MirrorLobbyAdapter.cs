using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if MIRROR_PRESENT
using Mirror;
#endif

/// <summary>
/// Adaptador de red para la Sala Lobby con Mirror (KCP / Telepathy por IP + Puerto 7777, hasta 4 jugadores).
/// Cuando Mirror está importado (MIRROR_PRESENT), delega directamente en NetworkRoomManager / NetworkManager.
/// Antes de importar Mirror, ofrece simulación local completa para validar flujo de UI, estado Listo y carga de Barrio.
/// </summary>
public sealed class MirrorLobbyAdapter : MonoBehaviour
{
    public const int MaxLobbySlots = 4;

    public event Action<LobbySlotViewData[]> OnSlotsUpdated;
    public event Action<string, bool> OnStatusChanged;
    public event Action<bool, bool> OnRoomMembershipChanged;

    private readonly LobbySlotViewData[] slots = new LobbySlotViewData[MaxLobbySlots];
    private LobbyConnectionSettings activeSettings = new LobbyConnectionSettings();
    private float pollTimer;

    public bool IsMirrorInstalled
    {
        get
        {
#if MIRROR_PRESENT
            return true;
#else
            return false;
#endif
        }
    }

    public bool IsInRoom { get; private set; }
    public bool IsLocalHost { get; private set; }
    public bool IsLocalReady { get; private set; }
    public string ActiveEndpoint => $"{activeSettings.networkAddress}:{activeSettings.port}";
    public string SelectedGameplayScene => activeSettings.gameplayScene;

    public void SelectGameplayScene(string sceneName)
    {
        if (!IsInRoom || !IsLocalHost) return;
        if (sceneName != "Barrio" && sceneName != "ZonaIndustrial") return;
        activeSettings.gameplayScene = sceneName;
        NotifyStatus(sceneName == "Barrio" ? "Escenario seleccionado: Barrio." : "Escenario seleccionado: Zona Industrial.", false);
    }

    private void Awake()
    {
        ResetSlots();
    }

    private void Update()
    {
#if MIRROR_PRESENT
        if (!IsInRoom && !NetworkClient.active && !NetworkServer.active) return;
        pollTimer -= Time.unscaledDeltaTime;
        if (pollTimer <= 0f)
        {
            pollTimer = 0.25f;
            SyncFromMirror();
        }
#endif
    }

    public void StartHostRoom(LobbyConnectionSettings settings)
    {
        activeSettings = CloneAndSanitize(settings);
        IsLocalReady = false;

#if MIRROR_PRESENT
        var manager = NetworkManager.singleton;
        if (manager == null)
        {
            NotifyStatus("Mirror está instalado, pero falta un NetworkManager / NetworkRoomManager en MenuLobby.", true);
            return;
        }

        ConfigureMirrorEndpoint(manager, activeSettings);
        manager.StartHost();
        IsInRoom = true;
        IsLocalHost = true;
        SyncFromMirror();
        OnRoomMembershipChanged?.Invoke(true, true);
        NotifyStatus($"Sala Host iniciada en {ActiveEndpoint} (Mirror activo).", false);
#else
        ResetSlots();
        IsInRoom = true;
        IsLocalHost = true;
        slots[0] = new LobbySlotViewData
        {
            slotIndex = 0,
            isOccupied = true,
            playerName = activeSettings.playerName,
            isHost = true,
            isLocalPlayer = true,
            isReady = false
        };
        OnRoomMembershipChanged?.Invoke(true, true);
        OnSlotsUpdated?.Invoke(slots);
        NotifyStatus($"Sala Host creada en {ActiveEndpoint} (Vista previa local — importa Mirror para red real).", false);
#endif
    }

    public void JoinClientRoom(LobbyConnectionSettings settings)
    {
        activeSettings = CloneAndSanitize(settings);
        IsLocalReady = false;

#if MIRROR_PRESENT
        var manager = NetworkManager.singleton;
        if (manager == null)
        {
            NotifyStatus("Mirror está instalado, pero falta un NetworkManager / NetworkRoomManager en MenuLobby.", true);
            return;
        }

        ConfigureMirrorEndpoint(manager, activeSettings);
        manager.StartClient();
        IsInRoom = false;
        IsLocalHost = false;
        NotifyStatus($"Conectando como cliente a {ActiveEndpoint}...", false);
#else
        ResetSlots();
        IsInRoom = true;
        IsLocalHost = false;
        slots[0] = new LobbySlotViewData
        {
            slotIndex = 0,
            isOccupied = true,
            playerName = "Host_Central",
            isHost = true,
            isLocalPlayer = false,
            isReady = true
        };
        slots[1] = new LobbySlotViewData
        {
            slotIndex = 1,
            isOccupied = true,
            playerName = activeSettings.playerName,
            isHost = false,
            isLocalPlayer = true,
            isReady = false
        };
        OnRoomMembershipChanged?.Invoke(true, false);
        OnSlotsUpdated?.Invoke(slots);
        NotifyStatus($"Unido a {ActiveEndpoint} (Vista previa local — importa Mirror para red real).", false);
#endif
    }

    public void LeaveRoom()
    {
#if MIRROR_PRESENT
        var manager = NetworkManager.singleton;
        if (manager != null)
        {
            if (NetworkServer.active && NetworkClient.isConnected)
                manager.StopHost();
            else if (NetworkClient.isConnected || NetworkClient.active)
                manager.StopClient();
            else if (NetworkServer.active)
                manager.StopServer();
        }
#endif
        IsInRoom = false;
        IsLocalHost = false;
        IsLocalReady = false;
        ResetSlots();
        OnRoomMembershipChanged?.Invoke(false, false);
        OnSlotsUpdated?.Invoke(slots);
        NotifyStatus("Has salido de la sala.", false);
    }

    public void ToggleLocalReady()
    {
        if (!IsInRoom) return;
        IsLocalReady = !IsLocalReady;

#if MIRROR_PRESENT
        if (NetworkManager.singleton is NetworkRoomManager roomMgr)
        {
            foreach (var rp in roomMgr.roomSlots)
            {
                if (rp != null && rp.isLocalPlayer)
                {
                    rp.CmdChangeReadyState(IsLocalReady);
                    break;
                }
            }
        }
        SyncFromMirror();
#else
        for (int i = 0; i < MaxLobbySlots; i++)
        {
            if (slots[i].isOccupied && slots[i].isLocalPlayer)
            {
                var updated = slots[i];
                updated.isReady = IsLocalReady;
                slots[i] = updated;
            }
        }
        OnSlotsUpdated?.Invoke(slots);
#endif
        NotifyStatus(IsLocalReady ? "Estado actualizado: ¡LISTO para repartir!" : "Estado actualizado: En espera.", false);
    }

    public int GetOccupiedCount()
    {
        int count = 0;
        for (int i = 0; i < MaxLobbySlots; i++)
        {
            if (slots[i].isOccupied) count++;
        }
        return count;
    }

    public int GetReadyCount()
    {
        int count = 0;
        for (int i = 0; i < MaxLobbySlots; i++)
        {
            if (slots[i].isOccupied && slots[i].isReady) count++;
        }
        return count;
    }

    /// <summary>
    /// Regla acordada: solo el Host puede iniciar, con al menos 1 jugador conectado (1 a 4J)
    /// y TODOS los jugadores conectados actualmente en estado Listo.
    /// </summary>
    public bool CanHostStartMatch()
    {
        if (!IsInRoom || !IsLocalHost) return false;
        int occupied = GetOccupiedCount();
        if (occupied < 1) return false;
        return GetReadyCount() == occupied;
    }

    public void StartMatch()
    {
        if (!CanHostStartMatch())
        {
            NotifyStatus("Todos los repartidores conectados deben pulsar '¡Estoy Listo!' antes de iniciar.", true);
            return;
        }

        string targetScene = string.IsNullOrWhiteSpace(activeSettings.gameplayScene)
            ? "Barrio"
            : activeSettings.gameplayScene;

        NotifyStatus($"Iniciando turno de reparto en '{targetScene}'...", false);

#if MIRROR_PRESENT
        var manager = NetworkManager.singleton;
        if (manager != null)
        {
            if (manager is NetworkRoomManager roomManager)
                roomManager.GameplayScene = targetScene;
            manager.ServerChangeScene(targetScene);
            return;
        }
#endif
        SceneManager.LoadScene(targetScene);
    }

    public LobbySlotViewData[] GetCurrentSlots() => slots;

    private void ResetSlots()
    {
        for (int i = 0; i < MaxLobbySlots; i++)
        {
            slots[i] = new LobbySlotViewData
            {
                slotIndex = i,
                isOccupied = false,
                playerName = "Espacio disponible",
                isHost = false,
                isLocalPlayer = false,
                isReady = false
            };
        }
    }

    private static LobbyConnectionSettings CloneAndSanitize(LobbyConnectionSettings input)
    {
        var src = input ?? new LobbyConnectionSettings();
        return new LobbyConnectionSettings
        {
            playerName = string.IsNullOrWhiteSpace(src.playerName) ? "Repartidor" : src.playerName.Trim(),
            networkAddress = string.IsNullOrWhiteSpace(src.networkAddress) ? "localhost" : src.networkAddress.Trim(),
            port = src.port < 1024 ? (ushort)7777 : src.port,
            maxPlayers = Mathf.Clamp(src.maxPlayers, 2, MaxLobbySlots),
            gameplayScene = string.IsNullOrWhiteSpace(src.gameplayScene) ? "Barrio" : src.gameplayScene.Trim()
        };
    }

    private void NotifyStatus(string message, bool isError)
    {
        OnStatusChanged?.Invoke(message, isError);
    }

#if MIRROR_PRESENT
    private static void ConfigureMirrorEndpoint(NetworkManager manager, LobbyConnectionSettings settings)
    {
        manager.networkAddress = settings.networkAddress;
        manager.maxConnections = settings.maxPlayers;

        if (Transport.active is PortTransport portTransport)
        {
            portTransport.Port = settings.port;
        }
    }

    private void SyncFromMirror()
    {
        ResetSlots();
        var manager = NetworkManager.singleton;
        if (manager == null || (!NetworkClient.active && !NetworkServer.active))
        {
            bool wasInRoom = IsInRoom;
            IsInRoom = false;
            if (wasInRoom) OnRoomMembershipChanged?.Invoke(false, false);
            OnSlotsUpdated?.Invoke(slots);
            return;
        }

        if (NetworkClient.isConnected && !IsInRoom)
        {
            IsInRoom = true;
            OnRoomMembershipChanged?.Invoke(true, IsLocalHost);
        }

        if (manager is NetworkRoomManager roomMgr && roomMgr.roomSlots.Count > 0)
        {
            int idx = 0;
            foreach (var rp in roomMgr.roomSlots)
            {
                if (rp == null || idx >= MaxLobbySlots) continue;
                bool isLocal = rp.isLocalPlayer;
                if (isLocal) IsLocalReady = rp.readyToBegin;
                if (isLocal && rp is RepartoRoomPlayer localRoomPlayer && localRoomPlayer.playerName != activeSettings.playerName)
                    localRoomPlayer.CmdSetPlayerName(activeSettings.playerName);
                int slot = Mathf.Clamp(rp.index, 0, MaxLobbySlots - 1);
                slots[slot] = new LobbySlotViewData
                {
                    slotIndex = slot,
                    isOccupied = true,
                    playerName = rp is RepartoRoomPlayer namedPlayer ? namedPlayer.playerName : $"Repartidor {rp.index + 1}",
                    isHost = rp.index == 0,
                    isLocalPlayer = isLocal,
                    isReady = rp.readyToBegin
                };
                idx++;
            }
        }
        else
        {
            int idx = 0;
            if (NetworkServer.active)
            {
                foreach (var kvp in NetworkServer.connections)
                {
                    if (idx >= MaxLobbySlots) break;
                    bool isHostConn = kvp.Key == 0;
                    slots[idx] = new LobbySlotViewData
                    {
                        slotIndex = idx,
                        isOccupied = true,
                        playerName = isHostConn ? activeSettings.playerName : $"Cliente #{kvp.Key}",
                        isHost = isHostConn,
                        isLocalPlayer = isHostConn,
                        isReady = isHostConn ? IsLocalReady : true
                    };
                    idx++;
                }
            }
            else if (NetworkClient.active)
            {
                slots[0] = new LobbySlotViewData
                {
                    slotIndex = 0,
                    isOccupied = true,
                    playerName = "Host",
                    isHost = true,
                    isLocalPlayer = false,
                    isReady = true
                };
                slots[1] = new LobbySlotViewData
                {
                    slotIndex = 1,
                    isOccupied = true,
                    playerName = activeSettings.playerName,
                    isHost = false,
                    isLocalPlayer = true,
                    isReady = IsLocalReady
                };
            }
        }

        OnSlotsUpdated?.Invoke(slots);
    }
#endif
}
