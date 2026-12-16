using System;

[Serializable]
public sealed class LobbyConnectionSettings
{
    public string playerName = "Repartidor";
    public string networkAddress = "localhost";
    public ushort port = 7777;
    public int maxPlayers = 4;
    public string gameplayScene = "Barrio";
}

[Serializable]
public struct LobbySlotViewData
{
    public int slotIndex;
    public bool isOccupied;
    public string playerName;
    public bool isHost;
    public bool isLocalPlayer;
    public bool isReady;
}
