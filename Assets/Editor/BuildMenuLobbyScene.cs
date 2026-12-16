using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Construye de manera idempotente la escena MenuLobby.unity con sus 4 secciones
/// (Menú Principal, Conexión Mirror IP+Puerto, Sala Lobby 2-4J y Modal de Controles),
/// utilizando los sprites generados en Assets/UI/Sprites/ y sin modificar Barrio.unity.
/// </summary>
public static class BuildMenuLobbyScene
{
    private const string MenuScenePath = "Assets/Scenes/MenuLobby.unity";
    private const string BarrioScenePath = "Assets/Scenes/Barrio.unity";

    private const string SprBgHero = "Assets/UI/Sprites/menu_bg_hero.png";
    private const string SprLogoEmblem = "Assets/UI/Sprites/menu_logo_emblem.png";
    private const string SprBtnPlayAmber = "Assets/UI/Sprites/btn_play_amber.png";
    private const string SprBtnHostAmber = "Assets/UI/Sprites/btn_host_amber.png";
    private const string SprBtnJoinBlue = "Assets/UI/Sprites/btn_join_blue.png";
    private const string SprBtnControlsBlue = "Assets/UI/Sprites/btn_controls_blue.png";
    private const string SprBtnReadyGreen = "Assets/UI/Sprites/btn_ready_green.png";
    private const string SprBtnExitRed = "Assets/UI/Sprites/btn_exit_red.png";

    private static TMP_FontAsset defaultFont;

    [MenuItem("Tools/UI/Build Menu & Mirror Lobby Scene")]
    public static void BuildScene()
    {
        EnsureSpritesConfigured();
        defaultFont = LoadDefaultTmpFont();

        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);

        // Limpiar objetos raíz previos en MenuLobby.unity (idempotente)
        foreach (var rootGo in scene.GetRootGameObjects())
        {
            Object.DestroyImmediate(rootGo);
        }

        // 1. Cámara principal UI
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.04f, 0.07f, 0.13f, 1f);
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
        var urpCam = camGo.GetComponent<UniversalAdditionalCameraData>();
        if (urpCam == null) urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
        urpCam.renderPostProcessing = false;

        // 2. EventSystem con InputSystemUIInputModule (Unity 6 Input System)
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<InputSystemUIInputModule>();

        // 3. Puente de red para Mirror
        var netGo = new GameObject("NetworkLobbyBridge");
        var adapter = netGo.AddComponent<MirrorLobbyAdapter>();

        // 4. Canvas Principal 1920x1080
        var canvasGo = new GameObject("MenuCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.pixelPerfect = false;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();
        var uiController = canvasGo.AddComponent<MenuLobbyUIController>();

        var rootRect = canvasGo.GetComponent<RectTransform>();

        // Fondo Hero ilustrado a pantalla completa + viñeta suave para contraste
        var bgImg = CreateImage(rootRect, "Background_Hero", LoadSprite(SprBgHero), Color.white);
        StretchFull(bgImg.rectTransform);
        bgImg.preserveAspect = false;

        var vignette = CreateImage(rootRect, "Background_ContrastOverlay", null, new Color(0.03f, 0.05f, 0.10f, 0.24f));
        StretchFull(vignette.rectTransform);
        vignette.raycastTarget = false;

        // =====================================================================
        // SECCIÓN 1: PANTALLA PRINCIPAL (Panel_MainMenu)
        // =====================================================================
        var panelMain = CreatePanelRoot(rootRect, "Panel_MainMenu");

        var mainCard = CreateCard(panelMain, "MainHeroCard", new Vector2(-475f, 0f), new Vector2(760f, 900f),
            new Color(0.05f, 0.08f, 0.15f, 0.88f), new Color(0.96f, 0.62f, 0.04f, 1f));

        var logoImg = CreateImage(mainCard, "LogoEmblem", LoadSprite(SprLogoEmblem), Color.white);
        SetAnchored(logoImg.rectTransform, new Vector2(0f, 305f), new Vector2(175f, 205f));
        logoImg.preserveAspect = true;

        var titleTxt = CreateText(mainCard, "TitleText", "REPARTO A\nCONTRARRELOJ", 46f, FontStyles.Bold,
            new Color(1f, 0.96f, 0.82f, 1f), TextAlignmentOptions.Center);
        SetAnchored(titleTxt.rectTransform, new Vector2(0f, 130f), new Vector2(690f, 130f));
        AddTextShadow(titleTxt.gameObject);

        var subTxt = CreateText(mainCard, "SubtitleText",
            "COOPERATIVO MULTIJUGADOR  •  2 A 4 REPARTIDORES", 18f, FontStyles.Bold,
            new Color(0.35f, 0.80f, 1f, 1f), TextAlignmentOptions.Center);
        SetAnchored(subTxt.rectTransform, new Vector2(0f, 48f), new Vector2(680f, 36f));

        var btnPlay = CreateSpriteButton(mainCard, "Btn_PlayMultiplayer", SprBtnPlayAmber,
            "JUGAR MULTIJUGADOR", new Vector2(0f, -55f), new Vector2(465f, 132f), 25f);

        var btnControls = CreateSpriteButton(mainCard, "Btn_Controls", SprBtnControlsBlue,
            "CONTROLES Y REGLAS", new Vector2(0f, -195f), new Vector2(465f, 132f), 25f);

        var btnQuit = CreateSpriteButton(mainCard, "Btn_Quit", SprBtnExitRed,
            "SALIR DEL JUEGO", new Vector2(0f, -335f), new Vector2(465f, 132f), 25f);

        var txtNetBadge = CreateText(mainCard, "Txt_NetworkBadge",
            "RED: PREPARADO PARA MIRROR (PUERTO 7777)", 14f, FontStyles.Bold,
            new Color(0.65f, 0.74f, 0.86f, 0.95f), TextAlignmentOptions.Center);
        SetAnchored(txtNetBadge.rectTransform, new Vector2(0f, -422f), new Vector2(700f, 28f));

        // =====================================================================
        // SECCIÓN 2: PANEL DE CONEXIÓN MIRROR (Panel_Connection)
        // =====================================================================
        var panelConn = CreatePanelRoot(rootRect, "Panel_Connection");
        var connDim = CreateImage(panelConn, "BackdropDim", null, new Color(0.02f, 0.04f, 0.09f, 0.55f));
        StretchFull(connDim.rectTransform);

        var connCard = CreateCard(panelConn, "ConnectionCard", Vector2.zero, new Vector2(1040f, 820f),
            new Color(0.05f, 0.08f, 0.15f, 0.94f), new Color(0.22f, 0.68f, 0.98f, 1f));

        var connTitle = CreateText(connCard, "ConnTitle", "CONEXIÓN MULTIJUGADOR", 40f, FontStyles.Bold,
            new Color(1f, 0.96f, 0.84f, 1f), TextAlignmentOptions.Center);
        SetAnchored(connTitle.rectTransform, new Vector2(0f, 340f), new Vector2(920f, 54f));
        AddTextShadow(connTitle.gameObject);

        var connSub = CreateText(connCard, "ConnSubtitle",
            "MIRROR NETWORKING (KCP / TELEPATHY)  •  CREA UNA SALA O ÚNETE POR IP Y PUERTO", 17f, FontStyles.Bold,
            new Color(0.45f, 0.80f, 1f, 1f), TextAlignmentOptions.Center);
        SetAnchored(connSub.rectTransform, new Vector2(0f, 294f), new Vector2(920f, 30f));

        var inputName = CreateLabeledInput(connCard, "Field_PlayerName", "NOMBRE DEL REPARTIDOR",
            "Repartidor_01", "Escribe tu apodo...", new Vector2(0f, 185f), new Vector2(820f, 64f),
            TMP_InputField.ContentType.Standard, 18);

        var inputIp = CreateLabeledInput(connCard, "Field_IpAddress", "DIRECCIÓN IP DEL ANFITRIÓN (HOST)",
            "localhost", "Ej: localhost o 192.168.1.15", new Vector2(-150f, 55f), new Vector2(520f, 64f),
            TMP_InputField.ContentType.Standard, 45);

        var inputPort = CreateLabeledInput(connCard, "Field_Port", "PUERTO (KCP/TCP)",
            "7777", "7777", new Vector2(275f, 55f), new Vector2(270f, 64f),
            TMP_InputField.ContentType.IntegerNumber, 5);

        var feedbackBg = CreateImage(connCard, "FeedbackBanner", null, new Color(0.09f, 0.14f, 0.23f, 0.95f));
        SetAnchored(feedbackBg.rectTransform, new Vector2(0f, -45f), new Vector2(820f, 54f));
        var txtConnFeedback = CreateText(feedbackBg.rectTransform, "Txt_ConnectionFeedback",
            "Ingresa tu nombre, IP y puerto (7777) para crear o unirte a una sala.", 18f, FontStyles.Normal,
            new Color(0.82f, 0.92f, 1f, 1f), TextAlignmentOptions.Center);
        StretchFull(txtConnFeedback.rectTransform, 18f, 6f);

        var btnHost = CreateSpriteButton(connCard, "Btn_CreateHost", SprBtnHostAmber,
            "CREAR SALA (HOST)", new Vector2(-215f, -165f), new Vector2(410f, 122f), 23f);

        var btnJoin = CreateSpriteButton(connCard, "Btn_JoinClient", SprBtnJoinBlue,
            "UNIRSE A SALA", new Vector2(215f, -165f), new Vector2(410f, 122f), 24f);

        var btnConnBack = CreateSpriteButton(connCard, "Btn_BackToMain", SprBtnExitRed,
            "VOLVER AL INICIO", new Vector2(0f, -315f), new Vector2(360f, 106f), 21f);

        // =====================================================================
        // SECCIÓN 3: SALA DE ESPERA / LOBBY 2-4 JUGADORES (Panel_LobbyRoom)
        // =====================================================================
        var panelLobby = CreatePanelRoot(rootRect, "Panel_LobbyRoom");
        var lobbyDim = CreateImage(panelLobby, "BackdropDim", null, new Color(0.02f, 0.04f, 0.09f, 0.62f));
        StretchFull(lobbyDim.rectTransform);

        var lobbyCard = CreateCard(panelLobby, "LobbyDispatchCard", Vector2.zero, new Vector2(1420f, 900f),
            new Color(0.05f, 0.08f, 0.15f, 0.95f), new Color(0.96f, 0.62f, 0.04f, 1f));

        var lobbyTitle = CreateText(lobbyCard, "LobbyTitle", "SALA DE ESPERA — EQUIPO DE REPARTO", 31f, FontStyles.Bold,
            new Color(1f, 0.96f, 0.84f, 1f), TextAlignmentOptions.Left);
        SetAnchored(lobbyTitle.rectTransform, new Vector2(-280f, 386f), new Vector2(750f, 46f));
        AddTextShadow(lobbyTitle.gameObject);

        var txtEndpoint = CreateText(lobbyCard, "Txt_RoomEndpoint",
            "SALA MIRROR • localhost:7777  |  ROL: ANFITRIÓN (HOST)", 18f, FontStyles.Bold,
            new Color(0.38f, 0.82f, 1f, 1f), TextAlignmentOptions.Right);
        SetAnchored(txtEndpoint.rectTransform, new Vector2(360f, 382f), new Vector2(580f, 42f));

        // Barra resumen + Selector de Escena
        var subBar = CreateImage(lobbyCard, "RoomSubHeaderBar", null, new Color(0.09f, 0.13f, 0.22f, 0.95f));
        SetAnchored(subBar.rectTransform, new Vector2(0f, 312f), new Vector2(1310f, 64f));

        var txtPlayersSummary = CreateText(subBar.rectTransform, "Txt_PlayersSummary",
            "EQUIPO EN SALA: 1/4 CONECTADOS  •  0/1 LISTOS", 19f, FontStyles.Bold,
            new Color(0.98f, 0.82f, 0.32f, 1f), TextAlignmentOptions.Left);
        SetAnchored(txtPlayersSummary.rectTransform, new Vector2(-345f, 0f), new Vector2(580f, 46f));

        var btnMapBarrio = CreatePillMapButton(subBar.rectTransform, "Btn_MapBarrio",
            "ESCENA 1: BARRIO (ACTIVA)", new Vector2(175f, 0f), new Vector2(320f, 44f),
            new Color(0.14f, 0.44f, 0.24f, 1f), Color.white);

        var btnMapIndustrial = CreatePillMapButton(subBar.rectTransform, "Btn_MapIndustrialLocked",
            "ESCENA 2: ZONA INDUSTRIAL (PRÓX.)", new Vector2(495f, 0f), new Vector2(300f, 44f),
            new Color(0.18f, 0.22f, 0.30f, 0.9f), new Color(0.68f, 0.74f, 0.82f, 0.9f));

        // Cuadrícula 2x2 de Puestos de Jugadores (J1..J4)
        var slotRefs = new MenuLobbyUIController.PlayerSlotCardRefs[MirrorLobbyAdapter.MaxLobbySlots];
        Vector2[] slotPositions =
        {
            new Vector2(-335f, 150f),
            new Vector2(335f, 150f),
            new Vector2(-335f, -45f),
            new Vector2(335f, -45f)
        };

        for (int i = 0; i < MirrorLobbyAdapter.MaxLobbySlots; i++)
        {
            slotRefs[i] = CreatePlayerSlotCard(lobbyCard, i, slotPositions[i], new Vector2(635f, 168f));
        }

        // Banner informativo de estado en la sala
        var roomBannerBg = CreateImage(lobbyCard, "RoomStatusBanner", null, new Color(0.09f, 0.14f, 0.23f, 0.95f));
        SetAnchored(roomBannerBg.rectTransform, new Vector2(0f, -190f), new Vector2(1310f, 52f));
        var txtRoomBanner = CreateText(roomBannerBg.rectTransform, "Txt_RoomStatusBanner",
            "Pulsa '¡Estoy Listo!' cuando estés preparado para iniciar el turno.", 18f, FontStyles.Normal,
            new Color(0.82f, 0.92f, 1f, 1f), TextAlignmentOptions.Center);
        StretchFull(txtRoomBanner.rectTransform, 18f, 6f);

        // Botonera inferior del Lobby con los sprites generados
        var btnLeaveRoom = CreateSpriteButton(lobbyCard, "Btn_LeaveRoom", SprBtnExitRed,
            "ABANDONAR SALA", new Vector2(-455f, -330f), new Vector2(380f, 114f), 21f);

        var btnReady = CreateSpriteButton(lobbyCard, "Btn_ToggleReady", SprBtnReadyGreen,
            "¡ESTOY LISTO!", new Vector2(0f, -330f), new Vector2(420f, 124f), 24f);
        var txtReadyLabel = btnReady.GetComponentInChildren<TextMeshProUGUI>();

        var btnStartMatch = CreateSpriteButton(lobbyCard, "Btn_StartMatch", SprBtnPlayAmber,
            "INICIAR REPARTO", new Vector2(455f, -330f), new Vector2(420f, 124f), 23f);
        var txtStartLabel = btnStartMatch.GetComponentInChildren<TextMeshProUGUI>();

        // =====================================================================
        // SECCIÓN 4: MODAL DE CONTROLES Y REGLAS COOPERATIVAS (Modal_Controls)
        // =====================================================================
        var modalControls = CreatePanelRoot(rootRect, "Modal_Controls");
        var modalDim = CreateImage(modalControls, "ModalBackdrop", null, new Color(0.01f, 0.03f, 0.07f, 0.80f));
        StretchFull(modalDim.rectTransform);

        var modalCard = CreateCard(modalControls, "ControlsCard", Vector2.zero, new Vector2(1140f, 760f),
            new Color(0.05f, 0.09f, 0.16f, 0.97f), new Color(0.22f, 0.68f, 0.98f, 1f));

        var modalTitle = CreateText(modalCard, "ModalTitle", "CONTROLES Y REGLAS DE REPARTO", 38f, FontStyles.Bold,
            new Color(1f, 0.96f, 0.84f, 1f), TextAlignmentOptions.Center);
        SetAnchored(modalTitle.rectTransform, new Vector2(0f, 305f), new Vector2(960f, 52f));
        AddTextShadow(modalTitle.gameObject);

        var colLeft = CreateImage(modalCard, "Col_Controls", null, new Color(0.09f, 0.14f, 0.24f, 0.95f));
        SetAnchored(colLeft.rectTransform, new Vector2(-265f, 35f), new Vector2(495f, 420f));
        var txtLeft = CreateText(colLeft.rectTransform, "Txt_ControlsBody",
            "<color=#FACC15><b>CONTROLES DEL REPARTIDOR</b></color>\n\n" +
            "• <b>W / A / S / D</b> o <b>Flechas</b>:\n  Conducir vehículo y desplazarse\n\n" +
            "• <b>Espacio</b>:\n  Freno de mano / giro rápido\n\n" +
            "• <b>Tecla E</b>:\n  Recoger paquete en bodega y entregar\n\n" +
            "• <b>Tab</b>: Ver pedidos activos\n" +
            "• <b>Esc</b>: Cerrar ventana / Volver",
            20f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        StretchFull(txtLeft.rectTransform, 28f, 26f);

        var colRight = CreateImage(modalCard, "Col_CoopRules", null, new Color(0.09f, 0.14f, 0.24f, 0.95f));
        SetAnchored(colRight.rectTransform, new Vector2(265f, 35f), new Vector2(495f, 420f));
        var txtRight = CreateText(colRight.rectTransform, "Txt_RulesBody",
            "<color=#38BDF8><b>REGLAS COOPERATIVAS (2 A 4J)</b></color>\n\n" +
            "• <b>Paquetes Livianos (1J - 100 pts base)</b>:\n  Ideales para entregas rápidas individuales.\n\n" +
            "• <b>Paquetes Pesados (2J - 200 pts base)</b>:\n  Requieren <b>2 compañeros</b> coordinados sin separarse.\n\n" +
            "• <b>Bono por Menor Tiempo (hasta +100%)</b>:\n  El bono corre desde que aparece la caja y se ajusta a la distancia: ¡cuanto antes entregues, más puntos ganas!",
            20f, FontStyles.Normal, Color.white, TextAlignmentOptions.TopLeft);
        StretchFull(txtRight.rectTransform, 28f, 26f);

        var btnCloseControls = CreateSpriteButton(modalCard, "Btn_CloseControls", SprBtnExitRed,
            "CERRAR VENTANA", new Vector2(0f, -275f), new Vector2(380f, 112f), 22f);

        // Estado inicial de visibilidad en escena (solo Panel_MainMenu activo)
        panelMain.gameObject.SetActive(true);
        panelConn.gameObject.SetActive(false);
        panelLobby.gameObject.SetActive(false);
        modalControls.gameObject.SetActive(false);

        // Conectar todas las referencias serializadas en MenuLobbyUIController
        WireControllerReferences(
            uiController, adapter,
            panelMain.gameObject, panelConn.gameObject, panelLobby.gameObject, modalControls.gameObject,
            btnPlay, btnControls, btnQuit, txtNetBadge,
            inputName, inputIp, inputPort, btnHost, btnJoin, btnConnBack, txtConnFeedback,
            txtEndpoint, txtPlayersSummary, txtRoomBanner,
            btnMapBarrio, btnMapIndustrial,
            btnReady, txtReadyLabel, btnStartMatch, txtStartLabel, btnLeaveRoom,
            slotRefs, btnCloseControls);

        // Verificar Build Settings: 0 = MenuLobby, 1 = Barrio
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuScenePath, true),
            new EditorBuildSettingsScene(BarrioScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false)
        };

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("MenuLobby.unity construido exitosamente con sus 4 secciones, sprites de botones IA y puente Mirror.");
    }

    private static void EnsureSpritesConfigured()
    {
        string[] paths =
        {
            SprBgHero, SprLogoEmblem, SprBtnPlayAmber, SprBtnHostAmber,
            SprBtnJoinBlue, SprBtnControlsBlue, SprBtnReadyGreen, SprBtnExitRed
        };

        foreach (string p in paths)
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = !p.EndsWith("menu_bg_hero.png");
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
        }
    }

    private static TMP_FontAsset LoadDefaultTmpFont()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (font != null) return font;
        return TMP_Settings.defaultFontAsset;
    }

    private static Sprite LoadSprite(string path)
    {
        var spr = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (spr == null)
            Debug.LogError("Falta el Sprite requerido: " + path);
        return spr;
    }

    private static RectTransform CreatePanelRoot(RectTransform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        StretchFull(rt);
        return rt;
    }

    private static RectTransform CreateCard(RectTransform parent, string name, Vector2 anchoredPos, Vector2 size, Color bgColor, Color accentColor)
    {
        var borderImg = CreateImage(parent, name + "_Border", null, new Color(1f, 1f, 1f, 0.12f));
        SetAnchored(borderImg.rectTransform, anchoredPos, size + new Vector2(6f, 6f));

        var cardImg = CreateImage(borderImg.rectTransform, name, null, bgColor);
        StretchFull(cardImg.rectTransform, 3f, 3f);

        var topBar = CreateImage(cardImg.rectTransform, "AccentTopStrip", null, accentColor);
        topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
        topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
        topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
        topBar.rectTransform.anchoredPosition = Vector2.zero;
        topBar.rectTransform.sizeDelta = new Vector2(0f, 10f);

        return cardImg.rectTransform;
    }

    private static Button CreateSpriteButton(
        RectTransform parent,
        string name,
        string spritePath,
        string label,
        Vector2 anchoredPos,
        Vector2 size,
        float fontSize)
    {
        var img = CreateImage(parent, name, LoadSprite(spritePath), Color.white);
        SetAnchored(img.rectTransform, anchoredPos, size);
        img.preserveAspect = true;

        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.88f, 0.88f, 0.90f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.55f, 0.58f, 0.70f);
        btn.colors = colors;

        img.gameObject.AddComponent<ArcadeButtonFX>();

        // Texto centrado en el 70% derecho de la placa para respetar el ícono 3D izquierdo
        var txt = CreateText(img.rectTransform, "Label", label, fontSize, FontStyles.Bold,
            Color.white, TextAlignmentOptions.Center);
        txt.rectTransform.anchorMin = Vector2.zero;
        txt.rectTransform.anchorMax = Vector2.one;
        txt.rectTransform.offsetMin = new Vector2(size.x * 0.28f, 10f);
        txt.rectTransform.offsetMax = new Vector2(-24f, -12f);
        txt.enableAutoSizing = true;
        txt.fontSizeMin = 15f;
        txt.fontSizeMax = fontSize;
        AddTextShadow(txt.gameObject);

        return btn;
    }

    private static Button CreatePillMapButton(
        RectTransform parent,
        string name,
        string label,
        Vector2 anchoredPos,
        Vector2 size,
        Color bgColor,
        Color textColor)
    {
        var img = CreateImage(parent, name, null, bgColor);
        SetAnchored(img.rectTransform, anchoredPos, size);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var txt = CreateText(img.rectTransform, "Label", label, 15f, FontStyles.Bold, textColor, TextAlignmentOptions.Center);
        StretchFull(txt.rectTransform, 10f, 4f);
        return btn;
    }

    private static TMP_InputField CreateLabeledInput(
        RectTransform parent,
        string name,
        string fieldTitle,
        string initialValue,
        string placeholderText,
        Vector2 anchoredPos,
        Vector2 boxSize,
        TMP_InputField.ContentType contentType,
        int charLimit)
    {
        var container = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        container.SetParent(parent, false);
        SetAnchored(container, anchoredPos, new Vector2(boxSize.x, boxSize.y + 34f));

        var lbl = CreateText(container, "FieldLabel", fieldTitle, 16f, FontStyles.Bold,
            new Color(0.98f, 0.80f, 0.28f, 1f), TextAlignmentOptions.BottomLeft);
        lbl.rectTransform.anchorMin = new Vector2(0f, 1f);
        lbl.rectTransform.anchorMax = new Vector2(1f, 1f);
        lbl.rectTransform.pivot = new Vector2(0.5f, 1f);
        lbl.rectTransform.anchoredPosition = Vector2.zero;
        lbl.rectTransform.sizeDelta = new Vector2(0f, 28f);

        var boxBorder = CreateImage(container, "InputBorder", null, new Color(0.28f, 0.56f, 0.88f, 0.65f));
        boxBorder.rectTransform.anchorMin = new Vector2(0f, 0f);
        boxBorder.rectTransform.anchorMax = new Vector2(1f, 0f);
        boxBorder.rectTransform.pivot = new Vector2(0.5f, 0f);
        boxBorder.rectTransform.anchoredPosition = Vector2.zero;
        boxBorder.rectTransform.sizeDelta = new Vector2(0f, boxSize.y);

        var boxBg = CreateImage(boxBorder.rectTransform, "InputBg", null, new Color(0.09f, 0.13f, 0.21f, 1f));
        StretchFull(boxBg.rectTransform, 2f, 2f);

        var textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
        textArea.SetParent(boxBg.rectTransform, false);
        StretchFull(textArea, 18f, 10f);

        var placeholder = CreateText(textArea, "Placeholder", placeholderText, 21f, FontStyles.Italic,
            new Color(0.48f, 0.56f, 0.68f, 0.75f), TextAlignmentOptions.MidlineLeft);
        StretchFull(placeholder.rectTransform);

        var inputText = CreateText(textArea, "Text", initialValue, 22f, FontStyles.Bold,
            Color.white, TextAlignmentOptions.MidlineLeft);
        StretchFull(inputText.rectTransform);

        var input = boxBg.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = textArea;
        input.textComponent = inputText;
        input.placeholder = placeholder;
        input.fontAsset = defaultFont;
        input.contentType = contentType;
        input.characterLimit = charLimit;
        input.text = initialValue;
        input.caretWidth = 3;
        input.customCaretColor = true;
        input.caretColor = new Color(0.98f, 0.78f, 0.18f, 1f);
        input.selectionColor = new Color(0.22f, 0.55f, 0.92f, 0.45f);

        return input;
    }

    private static MenuLobbyUIController.PlayerSlotCardRefs CreatePlayerSlotCard(
        RectTransform parent,
        int index,
        Vector2 anchoredPos,
        Vector2 size)
    {
        var border = CreateImage(parent, $"PlayerSlot_{index + 1}_Border", null, new Color(1f, 1f, 1f, 0.10f));
        SetAnchored(border.rectTransform, anchoredPos, size);

        var cardBg = CreateImage(border.rectTransform, "CardBg", null, new Color(0.08f, 0.11f, 0.18f, 0.85f));
        StretchFull(cardBg.rectTransform, 2f, 2f);

        var slotHeader = CreateText(cardBg.rectTransform, "Txt_SlotHeader",
            $"PUESTO {index + 1}  •  VACÍO", 16f, FontStyles.Bold,
            new Color(0.98f, 0.78f, 0.25f, 1f), TextAlignmentOptions.Left);
        SetAnchored(slotHeader.rectTransform, new Vector2(-115f, 46f), new Vector2(360f, 30f));

        var playerName = CreateText(cardBg.rectTransform, "Txt_PlayerName",
            "Esperando jugador...", 26f, FontStyles.Bold,
            new Color(0.62f, 0.68f, 0.76f, 0.9f), TextAlignmentOptions.Left);
        SetAnchored(playerName.rectTransform, new Vector2(-105f, -12f), new Vector2(380f, 52f));

        var badgeImg = CreateImage(cardBg.rectTransform, "StatusBadge", null, new Color(0.24f, 0.29f, 0.38f, 0.9f));
        SetAnchored(badgeImg.rectTransform, new Vector2(205f, 0f), new Vector2(165f, 52f));

        var badgeTxt = CreateText(badgeImg.rectTransform, "Txt_Status",
            "LIBRE", 18f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
        StretchFull(badgeTxt.rectTransform, 8f, 4f);

        return new MenuLobbyUIController.PlayerSlotCardRefs
        {
            cardBackground = cardBg,
            slotHeaderText = slotHeader,
            playerNameText = playerName,
            statusBadgeImage = badgeImg,
            statusBadgeText = badgeTxt
        };
    }

    private static Image CreateImage(RectTransform parent, string name, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI CreateText(
        RectTransform parent,
        string name,
        string content,
        float fontSize,
        FontStyles style,
        Color color,
        TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (defaultFont != null) tmp.font = defaultFont;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static void AddTextShadow(GameObject go)
    {
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.03f, 0.05f, 0.10f, 0.92f);
        shadow.effectDistance = new Vector2(2.5f, -2.5f);
    }

    private static void SetAnchored(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    private static void StretchFull(RectTransform rt, float padX = 0f, float padY = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    private static void WireControllerReferences(
        MenuLobbyUIController ctrl,
        MirrorLobbyAdapter adapter,
        GameObject pMain, GameObject pConn, GameObject pLobby, GameObject mControls,
        Button bPlay, Button bControls, Button bQuit, TextMeshProUGUI tNetBadge,
        TMP_InputField iName, TMP_InputField iIp, TMP_InputField iPort,
        Button bHost, Button bJoin, Button bConnBack, TextMeshProUGUI tConnFeedback,
        TextMeshProUGUI tEndpoint, TextMeshProUGUI tSummary, TextMeshProUGUI tRoomBanner,
        Button bMapBarrio, Button bMapInd,
        Button bReady, TextMeshProUGUI tReadyLbl, Button bStart, TextMeshProUGUI tStartLbl, Button bLeave,
        MenuLobbyUIController.PlayerSlotCardRefs[] slots,
        Button bCloseControls)
    {
        var so = new SerializedObject(ctrl);
        so.FindProperty("lobbyAdapter").objectReferenceValue = adapter;

        so.FindProperty("panelMainMenu").objectReferenceValue = pMain;
        so.FindProperty("panelConnection").objectReferenceValue = pConn;
        so.FindProperty("panelLobbyRoom").objectReferenceValue = pLobby;
        so.FindProperty("modalControls").objectReferenceValue = mControls;

        so.FindProperty("btnMainPlayMultiplayer").objectReferenceValue = bPlay;
        so.FindProperty("btnMainControls").objectReferenceValue = bControls;
        so.FindProperty("btnMainQuit").objectReferenceValue = bQuit;
        so.FindProperty("txtNetworkBadge").objectReferenceValue = tNetBadge;

        so.FindProperty("inputPlayerName").objectReferenceValue = iName;
        so.FindProperty("inputIpAddress").objectReferenceValue = iIp;
        so.FindProperty("inputPort").objectReferenceValue = iPort;
        so.FindProperty("btnCreateHost").objectReferenceValue = bHost;
        so.FindProperty("btnJoinClient").objectReferenceValue = bJoin;
        so.FindProperty("btnConnectionBack").objectReferenceValue = bConnBack;
        so.FindProperty("txtConnectionFeedback").objectReferenceValue = tConnFeedback;

        so.FindProperty("txtRoomHeaderEndpoint").objectReferenceValue = tEndpoint;
        so.FindProperty("txtRoomPlayersSummary").objectReferenceValue = tSummary;
        so.FindProperty("txtRoomStatusBanner").objectReferenceValue = tRoomBanner;
        so.FindProperty("btnMapBarrio").objectReferenceValue = bMapBarrio;
        so.FindProperty("btnMapIndustrialLocked").objectReferenceValue = bMapInd;
        so.FindProperty("btnToggleReady").objectReferenceValue = bReady;
        so.FindProperty("txtToggleReadyLabel").objectReferenceValue = tReadyLbl;
        so.FindProperty("btnStartMatch").objectReferenceValue = bStart;
        so.FindProperty("txtStartMatchLabel").objectReferenceValue = tStartLbl;
        so.FindProperty("btnLeaveRoom").objectReferenceValue = bLeave;

        var slotsProp = so.FindProperty("slotCards");
        slotsProp.arraySize = slots.Length;
        for (int i = 0; i < slots.Length; i++)
        {
            var elem = slotsProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("cardBackground").objectReferenceValue = slots[i].cardBackground;
            elem.FindPropertyRelative("slotHeaderText").objectReferenceValue = slots[i].slotHeaderText;
            elem.FindPropertyRelative("playerNameText").objectReferenceValue = slots[i].playerNameText;
            elem.FindPropertyRelative("statusBadgeImage").objectReferenceValue = slots[i].statusBadgeImage;
            elem.FindPropertyRelative("statusBadgeText").objectReferenceValue = slots[i].statusBadgeText;
        }

        so.FindProperty("btnCloseControls").objectReferenceValue = bCloseControls;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(ctrl);
    }
}
