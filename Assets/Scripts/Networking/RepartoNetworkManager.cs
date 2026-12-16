using Mirror;
using UnityEngine;

public sealed class RepartoNetworkManager : NetworkRoomManager
{
    [SerializeField] private GameObject[] courierPrefabs = new GameObject[4];

    public override void OnRoomServerPlayersReady()
    {
        // The host starts the chosen scenario from the existing lobby UI.
    }

    public override GameObject OnRoomServerCreateGamePlayer(NetworkConnectionToClient conn, GameObject roomPlayer)
    {
        var player = roomPlayer.GetComponent<RepartoRoomPlayer>();
        int index = player != null ? Mathf.Clamp(player.index, 0, courierPrefabs.Length - 1) : 0;
        GameObject prefab = courierPrefabs.Length > 0 ? courierPrefabs[index] : playerPrefab;
        if (prefab == null) return null;

        var zone = FindFirstObjectByType<PlayableCharacterSpawnZone>();
        Transform start = zone != null ? zone.GetSpawnSlot(index) : GetStartPosition();
        Vector3 position = start != null ? start.position : Vector3.zero;
        Quaternion rotation = start != null ? start.rotation : Quaternion.identity;
        return Instantiate(prefab, position, rotation);
    }

    public override void ServerChangeScene(string newSceneName)
    {
        // Restore room players before moving between gameplay scenes. Mirror then
        // creates new couriers at the destination scene's spawn points.
        if (NetworkServer.active && !string.IsNullOrEmpty(newSceneName) &&
            newSceneName != RoomScene && UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != RoomScene)
        {
            foreach (NetworkRoomPlayer roomPlayer in roomSlots)
            {
                if (roomPlayer == null) continue;
                var conn = roomPlayer.GetComponent<NetworkIdentity>().connectionToClient;
                if (conn != null && conn.identity != roomPlayer.GetComponent<NetworkIdentity>())
                    NetworkServer.ReplacePlayerForConnection(conn, roomPlayer.gameObject, ReplacePlayerOptions.KeepAuthority);
            }
        }
        base.ServerChangeScene(newSceneName);
    }
}
