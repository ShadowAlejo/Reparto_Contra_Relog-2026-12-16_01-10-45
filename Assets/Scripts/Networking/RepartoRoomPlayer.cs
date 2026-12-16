using Mirror;

public sealed class RepartoRoomPlayer : NetworkRoomPlayer
{
    [SyncVar] public string playerName = "Repartidor";

    [Command]
    public void CmdSetPlayerName(string value)
    {
        playerName = string.IsNullOrWhiteSpace(value) ? "Repartidor" : value.Trim().Substring(0, System.Math.Min(value.Trim().Length, 24));
    }
}
