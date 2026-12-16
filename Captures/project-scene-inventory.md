## MenuLobby — jerarquía serializada

```text
Main Camera [Camera, AudioListener, UniversalAdditionalCameraData]
EventSystem [EventSystem, InputSystemUIInputModule]
NetworkLobbyBridge [MirrorLobbyAdapter]
MenuCanvas [Canvas, CanvasScaler, GraphicRaycaster, MenuLobbyUIController]
  Background_Hero [CanvasRenderer, Image]
  Background_ContrastOverlay [CanvasRenderer, Image]
  Panel_MainMenu
    MainHeroCard_Border [CanvasRenderer, Image]
      MainHeroCard [CanvasRenderer, Image]
        … 8 hijos
  Panel_Connection [inactivo]
    BackdropDim [CanvasRenderer, Image]
    ConnectionCard_Border [CanvasRenderer, Image]
      ConnectionCard [CanvasRenderer, Image]
        … 10 hijos
  Panel_LobbyRoom [inactivo]
    BackdropDim [CanvasRenderer, Image]
    LobbyDispatchCard_Border [CanvasRenderer, Image]
      LobbyDispatchCard [CanvasRenderer, Image]
        … 12 hijos
  Modal_Controls [inactivo]
    ModalBackdrop [CanvasRenderer, Image]
    ControlsCard_Border [CanvasRenderer, Image]
      ControlsCard [CanvasRenderer, Image]
        … 5 hijos
MirrorNetworkManager [RepartoNetworkManager, KcpTransport]
```

### Configuración: MirrorNetworkManager / RepartoNetworkManager

```json
{
    "MonoBehaviour": {
        "m_Enabled": true,
        "m_EditorHideFlags": 0,
        "m_Name": "",
        "m_EditorClassIdentifier": "Assembly-CSharp::RepartoNetworkManager",
        "dontDestroyOnLoad": true,
        "runInBackground": true,
        "headlessStartMode": 0,
        "editorAutoStart": false,
        "sendRate": 60,
        "offlineScene": "Assets/Scenes/MenuLobby.unity",
        "onlineScene": "",
        "offlineSceneLoadDelay": 0.0,
        "transport": {
            "instanceID": 0
        },
        "networkAddress": "localhost",
        "maxConnections": 4,
        "disconnectInactiveConnections": false,
        "disconnectInactiveTimeout": 60.0,
        "authenticator": {
            "instanceID": 0
        },
        "playerPrefab": {
            "fileID": 5105422568917120330,
            "guid": "2d8d953b924816e4caee24ab3239aaa6",
            "type": 3
        },
        "autoCreatePlayer": true,
        "playerSpawnMethod": 0,
        "spawnPrefabs": [
            {
                "fileID": 8700644445474807453,
                "guid": "3523f62b5bd29d348bf1183f3f9a107c",
                "type": 3
            },
            {
                "fileID": 731302359375419940,
                "guid": "9058f64368ff2f2489f440395d7a4603",
                "type": 3
            },
            {
                "fileID": 9043737945800158544,
                "guid": "75673391e40f36e4a8f567fa30ab464c",
                "type": 3
            }
        ],
        "exceptionsDisconnect": true,
        "snapshotSettings": {
            "bufferTimeMultiplier": 2.0,
            "bufferLimit": 32,
            "catchupNegativeThreshold": -1.0,
            "catchupPositiveThreshold": 1.0,
            "catchupSpeed": 0.019999999552965165,
            "slowdownSpeed": 0.03999999910593033,
            "driftEmaDuration": 1,
            "dynamicAdjustment": true,
            "dynamicAdjustmentTolerance": 1.0,
            "deliveryTimeEmaDuration": 2
        },
        "evaluationMethod": 0,
        "evaluationInterval": 3.0,
        "timeInterpolationGui": false,
        "showRoomGUI": false,
        "minPlayers": 1,
        "roomPlayerPrefab": {
            "fileID": 3713619434640247171,
            "guid": "aa4bae70d4c6d9a478ba0789249f976f",
            "type": 3
        },
        "RoomScene": "Assets/Scenes/MenuLobby.unity",
        "GameplayScene": "Assets/Scenes/Barrio.unity",
        "_allPlayersReady": false,
        "clientIndex": 0,
        "courierPrefabs": [
            {
                "fileID": 5105422568917120330,
                "guid": "2d8d953b924816e4caee24ab3239aaa6",
                "type": 3
            },
            {
                "fileID": 8700644445474807453,
                "guid": "3523f62b5bd29d348bf1183f3f9a107c",
                "type": 3
            },
            {
                "fileID": 731302359375419940,
                "guid": "9058f64368ff2f2489f440395d7a4603",
                "type": 3
            },
            {
                "fileID": 9043737945800158544,
                "guid": "75673391e40f36e4a8f567fa30ab464c",
                "type": 3
            }
        ]
    }
}
```

### Configuración: MirrorNetworkManager / KcpTransport

```json
{
    "MonoBehaviour": {
        "m_Enabled": true,
        "m_EditorHideFlags": 0,
        "m_Name": "",
        "m_EditorClassIdentifier": "Mirror.Transports::kcp2k.KcpTransport",
        "port": 7777,
        "DualMode": true,
        "NoDelay": true,
        "Interval": 10,
        "Timeout": 10000,
        "RecvBufferSize": 7361536,
        "SendBufferSize": 7361536,
        "FastResend": 2,
        "ReceiveWindowSize": 4096,
        "SendWindowSize": 4096,
        "MaxRetransmit": 40,
        "MaximizeSocketBuffers": true,
        "ReliableMaxMessageSize": 297433,
        "UnreliableMaxMessageSize": 1194,
        "debugLog": false,
        "statisticsGUI": false,
        "statisticsLog": false
    }
}
```

Puntos de entrega: 0

## Barrio — jerarquía serializada

```text
Barrio
  Environment
    Ground_80x60 [MeshFilter, BoxCollider, MeshRenderer]
    Road_North [MeshFilter, BoxCollider, MeshRenderer]
    Road_South [MeshFilter, BoxCollider, MeshRenderer]
    Road_West [MeshFilter, BoxCollider, MeshRenderer]
    Road_East [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_21 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_11 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_11 (1) [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_-11 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_NorthSouth_-21 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_-30 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_-20 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_20 [MeshFilter, BoxCollider, MeshRenderer]
    Sidewalk_EastWest_30 [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    Crosswalk [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_Cross [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_Cross [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_North [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_South [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_West [MeshFilter, BoxCollider, MeshRenderer]
    LaneDash_East [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutAlley [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutSidewalk_L [MeshFilter, BoxCollider, MeshRenderer]
    ShortcutSidewalk_R [MeshFilter, BoxCollider, MeshRenderer]
    Expansion_Environment
      Road_OuterNorth [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterSouth [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterWest [MeshFilter, BoxCollider, MeshRenderer]
      Road_OuterEast [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_NW [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_W [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_SE [MeshFilter, BoxCollider, MeshRenderer]
      Road_Connect_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Top [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Bot_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterNorth_Bot_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Bot [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Top_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterSouth_Top_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Outer [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Inner_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterWest_Inner_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Outer [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Inner_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_OuterEast_Inner_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnNW_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnNW_E [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnW_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnW_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_W [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_E_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnSE_E_S [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnE_N [MeshFilter, BoxCollider, MeshRenderer]
      Sidewalk_ConnE_S [MeshFilter, BoxCollider, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_H [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      LaneDash_V [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      Crosswalk_Ext [MeshFilter, MeshRenderer]
      GardenPath_Casa_NorteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_NorteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Norte_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteExt_08 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteExt_08 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaNO_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaNO_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaNO_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaNO_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_NorteInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_NorteInt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_NorteInt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_OesteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_OesteExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Oeste_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_OesteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_OesteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_OesteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_OesteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaSO_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_ManzanaSO_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_04 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSO_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_ManzanaSO_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSO_06 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSO_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_SurInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurExt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Sur_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_SurExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_SurExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_SurExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_SurExt_07 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSE_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaSE_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaSE_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteInt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_EsteInt_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteInt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_EsteExt_01 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_EdificioResidencial_Este_02 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_CasaPanadero_EsteExt_03 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_04 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_EsteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_EsteExt_05 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_CasaPanadero_EsteExt_06 [MeshFilter, BoxCollider, MeshRenderer]
      GardenPath_Casa_ManzanaCentro_01 [MeshFilter, BoxCollider, MeshRenderer]
      Mailbox_Casa_ManzanaCentro_01 [MeshFilter, BoxCollider, MeshRenderer]
  Buildings
    Depot_Mensajeria
      Building [MeshFilter, BoxCollider, MeshRenderer]
      FlatRoof [MeshFilter, BoxCollider, MeshRenderer]
      WideLoadingDoor [MeshFilter, BoxCollider, MeshRenderer]
      DoorHeader [MeshFilter, BoxCollider, MeshRenderer]
      Sign [MeshFilter, BoxCollider, MeshRenderer]
      ServiceWindow [MeshFilter, BoxCollider, MeshRenderer]
    BakerHouse_Principal
      Baker_house [MeshFilter, MeshRenderer, MeshCollider]
    Casa_Barrio_01
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Casa_Barrio_02
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Casa_Barrio_03
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    Edificio_Correo_Alterno
      Walls [MeshFilter, BoxCollider, MeshRenderer]
      Roof_FrontSlope [MeshFilter, BoxCollider, MeshRenderer]
      Roof_BackSlope [MeshFilter, BoxCollider, MeshRenderer]
      Door [MeshFilter, BoxCollider, MeshRenderer]
      Window_L [MeshFilter, BoxCollider, MeshRenderer]
      Window_R [MeshFilter, BoxCollider, MeshRenderer]
    GasStation_Referencia [MeshFilter, MeshRenderer, MeshCollider, Animator]
      Gas_Station_1A_D_Addon [MeshFilter, MeshRenderer]
      Gas_Station_1A_Rotating_Text [MeshFilter, MeshRenderer]
      Gas_Station_1A_Window_Lights [MeshFilter, MeshRenderer]
    Expansion_Houses
      Casa_NorteExt_01
        … 6 hijos
      CasaPanadero_NorteExt_02
        … 1 hijos
      Casa_NorteExt_03
        … 6 hijos
      Casa_NorteExt_04
        … 6 hijos
      EdificioResidencial_Norte_05 [MeshFilter, MeshRenderer, MeshCollider]
        … 1 hijos
      Casa_NorteExt_06
        … 6 hijos
      CasaPanadero_NorteExt_07
        … 1 hijos
      Casa_NorteExt_08
        … 6 hijos
      CasaPanadero_ManzanaNO_01
        … 1 hijos
      Barrel_CasaPanadero_ManzanaNO_01
        … 1 hijos
      Casa_ManzanaNO_02
        … 6 hijos
      Casa_ManzanaNO_03
        … 6 hijos
      Casa_ManzanaNO_04
        … 6 hijos
      Casa_NorteInt_01
        … 6 hijos
      Casa_NorteInt_02
        … 6 hijos
      CasaPanadero_NorteInt_03
        … 1 hijos
      Barrel_CasaPanadero_NorteInt_03
        … 1 hijos
      Casa_NorteInt_04
        … 6 hijos
      Casa_OesteExt_01
        … 6 hijos
      CasaPanadero_OesteExt_02
        … 1 hijos
      Barrel_CasaPanadero_OesteExt_02
        … 1 hijos
      EdificioResidencial_Oeste_03 [MeshFilter, MeshRenderer, MeshCollider]
        … 2 hijos
      Casa_OesteExt_04
        … 6 hijos
      CasaPanadero_OesteExt_05
        … 1 hijos
      Barrel_CasaPanadero_OesteExt_05
        … 1 hijos
      Casa_OesteExt_06
        … 6 hijos
      Casa_ManzanaSO_01
        … 6 hijos
      CasaPanadero_ManzanaSO_02
        … 1 hijos
      Barrel_CasaPanadero_ManzanaSO_02
        … 1 hijos
      Casa_ManzanaSO_03
        … 6 hijos
      Casa_ManzanaSO_04
        … 6 hijos
      CasaPanadero_ManzanaSO_05
        … 1 hijos
      Barrel_CasaPanadero_ManzanaSO_05
        … 1 hijos
      Casa_ManzanaSO_06
        … 6 hijos
      Casa_SurInt_01
        … 6 hijos
      CasaPanadero_SurInt_02
        … 1 hijos
      Barrel_CasaPanadero_SurInt_02
        … 1 hijos
      Casa_SurInt_03
        … 6 hijos
      Casa_SurExt_01
        … 6 hijos
      CasaPanadero_SurExt_02
        … 1 hijos
      Barrel_CasaPanadero_SurExt_02
        … 1 hijos
      Casa_SurExt_03
        … 6 hijos
      EdificioResidencial_Sur_04 [MeshFilter, MeshRenderer, MeshCollider]
        … 1 hijos
      Casa_SurExt_05
        … 6 hijos
      Casa_SurExt_06
        … 6 hijos
      CasaPanadero_SurExt_07
        … 1 hijos
      Casa_ManzanaSE_01
        … 6 hijos
      Casa_ManzanaSE_02
        … 6 hijos
      Casa_EsteInt_01
        … 6 hijos
      CasaPanadero_EsteInt_02
        … 1 hijos
      Barrel_CasaPanadero_EsteInt_02
        … 1 hijos
      Casa_EsteInt_03
        … 6 hijos
      Casa_EsteExt_01
        … 6 hijos
      EdificioResidencial_Este_02 [MeshFilter, MeshRenderer, MeshCollider]
        … 2 hijos
      CasaPanadero_EsteExt_03
        … 1 hijos
      Casa_EsteExt_04
        … 6 hijos
      Casa_EsteExt_05
        … 6 hijos
      CasaPanadero_EsteExt_06
        … 1 hijos
      Casa_ManzanaCentro_01
        … 6 hijos
  Props
    ParkedCars
      Auto_Estacionado_01
        … 5 hijos
      Auto_Estacionado_02
        … 5 hijos
      Auto_Estacionado_03
        … 5 hijos
      Car_4_Estacionado_A
        … 5 hijos
      Car_2_Estacionado_B
        … 5 hijos
    StreetLights
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
      StreetLight
        … 3 hijos
    Trees
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
      LowPolyTree
        … 4 hijos
    Obstacles
      Cone_Base [MeshFilter, BoxCollider, MeshRenderer]
      TrafficCone [MeshFilter, MeshRenderer]
      Cone_Base [MeshFilter, BoxCollider, MeshRenderer]
      TrafficCone [MeshFilter, MeshRenderer]
      Crate_Street [MeshFilter, BoxCollider, MeshRenderer]
    Mailbox_North [MeshFilter, BoxCollider, MeshRenderer]
    Expansion_Props
      Trees_And_Gardens
        … 59 hijos
      StreetLights_And_Signs
        … 26 hijos
      ParkedCars_Extended
        … 11 hijos
  Gameplay [DeliveryOrderManager, ScenarioAutoAdvance, NetworkIdentity]
    DeliveryPoints
      Entrega_01_Panaderia [DeliveryPoint]
        … 3 hijos
      Entrega_02_CasaNorte [DeliveryPoint]
        … 3 hijos
      Entrega_03_CasaSur [DeliveryPoint]
        … 3 hijos
      Entrega_04_CasaOeste [DeliveryPoint]
        … 3 hijos
      Entrega_05_Gasolinera_Opcional [DeliveryPoint]
        … 3 hijos
      Expansion_DeliveryPoints
        … 10 hijos
    VehicleSpawn
    PlayerSpawnPoints
      PlayerSpawn_01
      PlayerSpawn_02
      PlayerSpawn_03
      PlayerSpawn_04
    LoadingBay [MeshFilter, BoxCollider, MeshRenderer]
    PackageDepot
      Rack_Base [MeshFilter, BoxCollider, MeshRenderer]
      Rack_Shelf [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_1 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_1 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_2 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_2 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_3 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_3 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Pendiente_4 [MeshFilter, BoxCollider, MeshRenderer]
      Paquete_Abajo_4 [MeshFilter, BoxCollider, MeshRenderer]
    Route_ReturnToDepot
    PackageSpawnPoint
    ActivePackages
    TrafficVehicles
      TrafficCar_01 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_02 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_03 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_04 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_05 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_06 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_07 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_08 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_09 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_10 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_11 [BarrioTrafficVehicle]
        … 1 hijos
      TrafficCar_12 [BarrioTrafficVehicle]
        … 1 hijos
    CourierSpawnZone [PlayableCharacterSpawnZone]
      TeamStagingApron [MeshFilter, BoxCollider, MeshRenderer]
      SafetyFrontLine [MeshFilter, MeshRenderer]
      SpawnSignPost [MeshFilter, BoxCollider, MeshRenderer]
      SpawnSignBoard [MeshFilter, BoxCollider, MeshRenderer]
      SpawnPad_01_Luna
        … 3 hijos
      SpawnPad_02_Mateo
        … 3 hijos
      SpawnPad_03_Sara
        … 3 hijos
      SpawnPad_04_Bruno
        … 3 hijos
  Lighting
    Sun [Light, UniversalAdditionalLightData]
  UI
    BarrioCamera [Camera, AudioListener, CourierThirdPersonCamera]
Peatones_CityPeople
  Peatones_CircuitoExterior
    Corredor_PerimetroCompleto_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Corredora_PerimetroCompleto_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AvenidaNorte_Oeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_AvenidaNorte_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_AvenidaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Doctor_AvenidaEste_Norte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
    Paseante_EsquinaSurEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_AvenidaSur_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Policia_PatrullaSurOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      police_Female_A [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AvenidaOeste_Centro [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_EsquinaNoroeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_AceraEsteInterior [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanasNorte
    Vecina_CircuitoManzanaNO_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecino_CircuitoManzanaNO_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorNO_Este [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_PanaderiaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_ManzanaNorteEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorOeste_Sur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanasSur
    Vecino_CircuitoManzanaSE_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CircuitoManzanaSE_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ManzanaSO_Oeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ManzanaSurCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Doctor_AceraSurDeposito [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
    Policia_RondaGasolinera [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      police_Female_A [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_ConectorEste_Norte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_ManzanaCentral
    Paseante_CircuitoManzanaCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PaseanteCelular_CentroOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    AdultaMayor_PlazaCentral [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Nino_AceraCentralSur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      hair [SkinnedMeshRenderer]
      little_boy_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Paseante_PasajeCorreo [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Peatones_CrucesPeatonales
    PeatonCruce_NorteOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_SurEste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_ConectorOeste [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_AvenidaNorte [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_AvenidaSur [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    PeatonCruce_FrenteDeposito [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      Doctor_Male_B [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
      stetho [SkinnedMeshRenderer]
  Vecinos_Ambientales
    Operario_DepositoMensajeria [Animator, CapsuleCollider, CityPeopleSidewalkWalker]
      rig_CharRoot
        … 1 hijos
      worker_Male_constructor_B [SkinnedMeshRenderer]
    Vecina_CharlaTorreNorte_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      casual_Female_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CharlaTorreNorte_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_hair_punkin [SkinnedMeshRenderer]
      ProstheticLeg_girl [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Cliente_Gasolinera [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      casual_Male_K [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecino_CharlaTorreSur_A [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      casual_Male_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
    Vecina_CharlaTorreSur_B [Animator, CityPeople, CapsuleCollider, CityPeopleSidewalkWalker]
      acc_intelect_glasses [SkinnedMeshRenderer]
      elder_Female_A [SkinnedMeshRenderer]
      hair_oldLady [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
```

### Configuración: Barrio/Gameplay / DeliveryOrderManager

```json
{
    "MonoBehaviour": {
        "m_Enabled": true,
        "m_EditorHideFlags": 0,
        "m_Name": "",
        "m_EditorClassIdentifier": "Assembly-CSharp::DeliveryOrderManager",
        "syncDirection": 0,
        "syncMode": 0,
        "syncInterval": 0.0,
        "packageDepot": {
            "instanceID": 0
        },
        "loadingBay": {
            "instanceID": 0
        },
        "activePackages": {
            "instanceID": 0
        },
        "lightVisual": {
            "fileID": 766033801936854280,
            "guid": "57a9543743a1249198279fbe0b56678d",
            "type": 3
        },
        "heavyVisual": {
            "fileID": 4460425605253287126,
            "guid": "8c6e35c8a52af524eabab5ee2b115ff8",
            "type": 3
        },
        "roundSeconds": 600.0,
        "interactionRadius": 2.700000047683716,
        "simultaneousOrders": 3,
        "scoringConfig": {
            "lightBasePoints": 100,
            "heavyBasePoints": 200,
            "maxBonusMultiplier": 1.0,
            "fullBonusWindowRatio": 0.15000000596046449,
            "lightBaseGraceSeconds": 25.0,
            "lightSecondsPerMeter": 0.75,
            "lightMinTargetSeconds": 35.0,
            "lightMaxTargetSeconds": 150.0,
            "heavyBaseGraceSeconds": 38.0,
            "heavySecondsPerMeter": 0.949999988079071,
            "heavyMinTargetSeconds": 50.0,
            "heavyMaxTargetSeconds": 175.0
        }
    }
}
```

### Configuración: Barrio/Gameplay / ScenarioAutoAdvance

```json
{
    "MonoBehaviour": {
        "m_Enabled": true,
        "m_EditorHideFlags": 0,
        "m_Name": "",
        "m_EditorClassIdentifier": "Assembly-CSharp::ScenarioAutoAdvance",
        "nextSceneName": "ZonaIndustrial",
        "transitionDelaySeconds": 7.0
    }
}
```

Puntos de entrega: 15

- 1: Entrega_01_Panaderia — (-10.00, 0.25, 21.80)
- 2: Entrega_02_CasaNorte — (8.00, 0.25, 21.80)
- 3: Entrega_03_CasaSur — (8.00, 0.25, -21.80)
- 4: Entrega_04_CasaOeste — (-10.00, 0.25, -21.80)
- 5: Entrega_05_Gasolinera_Opcional — (28.00, 0.25, 7.00)
- 6: Entrega_06_NorteOeste — (-44.00, 0.25, 57.60)
- 7: Entrega_07_EdificioNorte — (5.00, 0.25, 57.60)
- 8: Entrega_08_NorteEste — (56.00, 0.25, 57.60)
- 9: Entrega_09_ManzanaNO — (-55.00, 0.25, 21.40)
- 10: Entrega_10_AvenidaOeste — (-73.60, 0.25, 7.00)
- 11: Entrega_11_ManzanaSO — (-62.50, 0.25, -27.00)
- 12: Entrega_12_SurOeste — (-41.00, 0.25, -57.60)
- 13: Entrega_13_EdificioSur — (-6.00, 0.25, -57.60)
- 14: Entrega_14_CalleEste — (54.00, 0.25, -31.40)
- 15: Entrega_15_AvenidaEste — (73.60, 0.25, 8.00)
## ZonaIndustrial — jerarquía serializada

```text
ZonaIndustrial
  Environment
    GroundAndRoads
      Terrain_160x130 [MeshFilter, BoxCollider, MeshRenderer]
      ServiceYard [MeshFilter, BoxCollider, MeshRenderer]
      Road_North_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_South_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_West_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_East_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Cross_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Depot_8m [MeshFilter, BoxCollider, MeshRenderer]
      Road_Offices_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_WestYard_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_EastWorkshop_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_NorthBays_6m [MeshFilter, BoxCollider, MeshRenderer]
      Road_SouthExit_6m [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_-39 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_-25 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_25 [MeshFilter, BoxCollider, MeshRenderer]
      PedestrianStrip_39 [MeshFilter, BoxCollider, MeshRenderer]
      NorthLaneMark_-2 [MeshFilter, MeshRenderer]
      SouthLaneMark_-2 [MeshFilter, MeshRenderer]
      NorthLaneMark_-1 [MeshFilter, MeshRenderer]
      SouthLaneMark_-1 [MeshFilter, MeshRenderer]
      NorthLaneMark_0 [MeshFilter, MeshRenderer]
      SouthLaneMark_0 [MeshFilter, MeshRenderer]
      NorthLaneMark_1 [MeshFilter, MeshRenderer]
      SouthLaneMark_1 [MeshFilter, MeshRenderer]
      NorthLaneMark_2 [MeshFilter, MeshRenderer]
      SouthLaneMark_2 [MeshFilter, MeshRenderer]
      DetailPass
        … 93 hijos
    FencesAndSigns
      FenceWest_-44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_-44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_-22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_-22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_0 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_0 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_22 [MeshFilter, BoxCollider, MeshRenderer]
      FenceWest_44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceEast_44 [MeshFilter, BoxCollider, MeshRenderer]
      FenceNorth [MeshFilter, BoxCollider, MeshRenderer]
      FenceSouthWest [MeshFilter, BoxCollider, MeshRenderer]
      FenceSouthEast [MeshFilter, BoxCollider, MeshRenderer]
      Sign_ZONA INDUSTRIAL [MeshRenderer, TextMesh]
      Sign_MUELLES 03 / 04  ↑ [MeshRenderer, TextMesh]
      Sign_PATIO 02  ← [MeshRenderer, TextMesh]
      Sign_TALLER 05  → [MeshRenderer, TextMesh]
      DetailPass
        … 28 hijos
    LightingAndSky
      Sun_Directional [Light, UniversalAdditionalLightData]
      SkyPass
    BackgroundProps
      Car_Parked_Exit
        … 5 hijos
      ExitGate_Left [MeshFilter, BoxCollider, MeshRenderer]
      ExitGate_Right [MeshFilter, BoxCollider, MeshRenderer]
      ExitGate_Header [MeshFilter, BoxCollider, MeshRenderer]
      Forklift_Parked
        … 1 hijos
      DetailPass
        … 34 hijos
      IndustrialPass
        … 37 hijos
      Expansion_Logistica
        … 45 hijos
  Buildings
    CentralDepot
      DepotHangar
        … 2 hijos
      DepotLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      DepotYellowLine [MeshFilter, MeshRenderer]
      PackingTable
        … 14 hijos
      Pallet_01
        … 18 hijos
      DecorativeBox
        … 2 hijos
      DepotDockBumper
        … 4 hijos
      Sign_DEPÓSITO [MeshRenderer, TextMesh]
      IndustrialPass
        … 38 hijos
    AssemblyWarehouse
      AssemblyHangar
        … 3 hijos
      AssemblyLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      AssemblyRack_01
        … 30 hijos
      AssemblyRack_02
        … 18 hijos
      HighBayLight
        … 4 hijos
      IndustrialPass
        … 17 hijos
    ContainerYard
      Container_A1 [MeshFilter, MeshRenderer, BoxCollider]
      Container_A2 [MeshFilter, MeshRenderer, BoxCollider]
      Container_B1 [MeshFilter, MeshRenderer, BoxCollider]
      Container_B2 [MeshFilter, MeshRenderer, BoxCollider]
      IndustrialPass
        … 4 hijos
    Workshop
      WorkshopHangar [MeshFilter, MeshRenderer, BoxCollider]
      WorkshopLoadingApron [MeshFilter, BoxCollider, MeshRenderer]
      WorkshopGenerator [MeshFilter, MeshRenderer, BoxCollider]
      IndustrialPass
        … 5 hijos
    Offices
      OfficeBlock [MeshFilter, BoxCollider, MeshRenderer]
      OfficeRoof [MeshFilter, BoxCollider, MeshRenderer]
      OfficeGlass [MeshFilter, MeshRenderer]
      DetailPass
        … 3 hijos
      IndustrialPass
        … 12 hijos
  Gameplay [DeliveryOrderManager, NetworkIdentity]
    CourierSpawnZone [PlayableCharacterSpawnZone]
      PlayerSpawn_01
      SpawnPad_1 [MeshFilter, MeshRenderer]
      PlayerSpawn_02
      SpawnPad_2 [MeshFilter, MeshRenderer]
      PlayerSpawn_03
      SpawnPad_3 [MeshFilter, MeshRenderer]
      PlayerSpawn_04
      SpawnPad_4 [MeshFilter, MeshRenderer]
    PackageDepot
      PackageSpawnPoint_01
      PackageSpawnPoint_Heavy
    DeliveryPoints
      ZI_Entrega_01 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_02 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_03 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_04 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_05 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_06 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_07 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_08 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_09 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_10 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_11 [DeliveryPoint]
        … 5 hijos
      ZI_Entrega_12 [DeliveryPoint]
        … 5 hijos
    ActivePackages
  NPCs
    Worker_Office [Animator, CityPeopleSidewalkWalker]
      rig_CharRoot
        … 1 hijos
      worker_Male_constructor_B [SkinnedMeshRenderer]
    Worker_West [Animator, CityPeople, CityPeopleSidewalkWalker]
      casual_Female_G [SkinnedMeshRenderer]
      rig_CharRoot
        … 1 hijos
  Cameras
    IndustrialCamera [Camera, AudioListener, CourierThirdPersonCamera, UniversalAdditionalCameraData]
  UI
```

### Configuración: ZonaIndustrial/Gameplay / DeliveryOrderManager

```json
{
    "MonoBehaviour": {
        "m_Enabled": true,
        "m_EditorHideFlags": 0,
        "m_Name": "",
        "m_EditorClassIdentifier": "Assembly-CSharp::DeliveryOrderManager",
        "syncDirection": 0,
        "syncMode": 0,
        "syncInterval": 0.0,
        "packageDepot": {
            "instanceID": 0
        },
        "loadingBay": {
            "instanceID": 0
        },
        "activePackages": {
            "instanceID": 0
        },
        "lightVisual": {
            "fileID": 766033801936854280,
            "guid": "57a9543743a1249198279fbe0b56678d",
            "type": 3
        },
        "heavyVisual": {
            "fileID": 4460425605253287126,
            "guid": "8c6e35c8a52af524eabab5ee2b115ff8",
            "type": 3
        },
        "roundSeconds": 600.0,
        "interactionRadius": 2.700000047683716,
        "simultaneousOrders": 3,
        "scoringConfig": {
            "lightBasePoints": 100,
            "heavyBasePoints": 200,
            "maxBonusMultiplier": 1.0,
            "fullBonusWindowRatio": 0.15000000596046449,
            "lightBaseGraceSeconds": 25.0,
            "lightSecondsPerMeter": 0.75,
            "lightMinTargetSeconds": 35.0,
            "lightMaxTargetSeconds": 150.0,
            "heavyBaseGraceSeconds": 38.0,
            "heavySecondsPerMeter": 0.949999988079071,
            "heavyMinTargetSeconds": 50.0,
            "heavyMaxTargetSeconds": 175.0
        }
    }
}
```

Puntos de entrega: 12

- 101: ZI_Entrega_01 — (-20.00, 0.20, -35.00)
- 102: ZI_Entrega_02 — (-45.00, 0.20, 6.00)
- 103: ZI_Entrega_03 — (-11.00, 0.20, 33.00)
- 104: ZI_Entrega_04 — (11.00, 0.20, 33.00)
- 105: ZI_Entrega_05 — (42.00, 0.20, 7.00)
- 106: ZI_Entrega_06 — (25.00, 0.20, -39.00)
- 107: ZI_Entrega_07 — (51.00, 0.20, -39.00)
- 108: ZI_Entrega_08 — (-15.00, 0.20, 7.00)
- 109: ZI_Entrega_09 — (15.00, 0.20, -7.00)
- 110: ZI_Entrega_10 — (-62.00, 0.20, -6.00)
- 111: ZI_Entrega_11 — (40.00, 0.20, -16.00)
- 112: ZI_Entrega_12 — (-28.00, 0.20, 34.00)
