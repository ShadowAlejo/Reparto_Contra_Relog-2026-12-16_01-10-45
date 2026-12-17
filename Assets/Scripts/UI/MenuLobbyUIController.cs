using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Controlador principal de las 4 secciones de MenuLobby.unity:
/// 1. Pantalla Principal (MainMenu)
/// 2. Panel de Conexión Mirror (Host / Unirse por IP + Puerto 7777)
/// 3. Sala de Espera Lobby (2 a 4 jugadores con estado Listo e Iniciar Reparto)
/// 4. Modal de Controles y Reglas Cooperativas
/// </summary>
public sealed class MenuLobbyUIController : MonoBehaviour
{
    private const string PrefPlayerNameKey = "Reparto.PlayerName";
    private const string PrefAddressKey = "Reparto.LastAddress";
    private const string PrefPortKey = "Reparto.LastPort";

    [Serializable]
    public struct PlayerSlotCardRefs
    {
        public Image cardBackground;
        public TextMeshProUGUI slotHeaderText;
        public TextMeshProUGUI playerNameText;
        public Image statusBadgeImage;
        public TextMeshProUGUI statusBadgeText;
    }

    [Header("Adaptador de Red (Mirror)")]
    [SerializeField] private MirrorLobbyAdapter lobbyAdapter;

    [Header("Secciones / Paneles")]
    [SerializeField] private GameObject panelMainMenu;
    [SerializeField] private GameObject panelConnection;
    [SerializeField] private GameObject panelLobbyRoom;
    [SerializeField] private GameObject modalControls;

    [Header("Menú Principal")]
    [SerializeField] private Button btnMainPlayMultiplayer;
    [SerializeField] private Button btnMainControls;
    [SerializeField] private Button btnMainQuit;
    [SerializeField] private TextMeshProUGUI txtNetworkBadge;

    [Header("Panel Conexión Mirror")]
    [SerializeField] private TMP_InputField inputPlayerName;
    [SerializeField] private TMP_InputField inputIpAddress;
    [SerializeField] private TMP_InputField inputPort;
    [SerializeField] private Button btnCreateHost;
    [SerializeField] private Button btnJoinClient;
    [SerializeField] private Button btnConnectionBack;
    [SerializeField] private TextMeshProUGUI txtConnectionFeedback;

    [Header("Sala de Espera (Lobby 2-4J)")]
    [SerializeField] private TextMeshProUGUI txtRoomHeaderEndpoint;
    [SerializeField] private TextMeshProUGUI txtRoomPlayersSummary;
    [SerializeField] private TextMeshProUGUI txtRoomStatusBanner;
    [SerializeField] private Button btnMapBarrio;
    [SerializeField] private Button btnMapIndustrialLocked;
    [SerializeField] private Button btnToggleReady;
    [SerializeField] private TextMeshProUGUI txtToggleReadyLabel;
    [SerializeField] private Button btnStartMatch;
    [SerializeField] private TextMeshProUGUI txtStartMatchLabel;
    [SerializeField] private Button btnLeaveRoom;
    [SerializeField] private PlayerSlotCardRefs[] slotCards = new PlayerSlotCardRefs[MirrorLobbyAdapter.MaxLobbySlots];

    [Header("Modal de Controles")]
    [SerializeField] private Button btnCloseControls;

    private static readonly Color CardOccupiedBg = new Color(0.12f, 0.17f, 0.27f, 0.96f);
    private static readonly Color CardEmptyBg = new Color(0.08f, 0.11f, 0.18f, 0.78f);
    private static readonly Color BadgeReadyBg = new Color(0.11f, 0.65f, 0.30f, 1f);
    private static readonly Color BadgeWaitingBg = new Color(0.86f, 0.53f, 0.06f, 1f);
    private static readonly Color BadgeEmptyBg = new Color(0.24f, 0.29f, 0.38f, 0.85f);

    private void Awake()
    {
        if (lobbyAdapter == null)
            lobbyAdapter = FindFirstObjectByType<MirrorLobbyAdapter>();

        BindButtons();
        LoadSavedPreferences();
    }

    private void OnEnable()
    {
        if (lobbyAdapter != null)
        {
            lobbyAdapter.OnSlotsUpdated += HandleSlotsUpdated;
            lobbyAdapter.OnStatusChanged += HandleStatusChanged;
            lobbyAdapter.OnRoomMembershipChanged += HandleRoomMembershipChanged;
        }
    }

    private void Start()
    {
        RefreshMirrorBadge();
        ShowMainMenu();
        if (lobbyAdapter != null)
            HandleSlotsUpdated(lobbyAdapter.GetCurrentSlots());
    }

    private void OnDisable()
    {
        if (lobbyAdapter != null)
        {
            lobbyAdapter.OnSlotsUpdated -= HandleSlotsUpdated;
            lobbyAdapter.OnStatusChanged -= HandleStatusChanged;
            lobbyAdapter.OnRoomMembershipChanged -= HandleRoomMembershipChanged;
        }
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (modalControls != null && modalControls.activeSelf)
                SetControlsModal(false);
            else if (panelConnection != null && panelConnection.activeSelf)
                ShowMainMenu();
        }
    }

    private void BindButtons()
    {
        if (btnMainPlayMultiplayer != null)
            btnMainPlayMultiplayer.onClick.AddListener(ShowConnectionPanel);
        if (btnMainControls != null)
            btnMainControls.onClick.AddListener(() => SetControlsModal(true));
        if (btnMainQuit != null)
            btnMainQuit.onClick.AddListener(HandleQuit);

        if (btnCloseControls != null)
            btnCloseControls.onClick.AddListener(() => SetControlsModal(false));

        if (btnCreateHost != null)
            btnCreateHost.onClick.AddListener(HandleCreateHostClicked);
        if (btnJoinClient != null)
            btnJoinClient.onClick.AddListener(HandleJoinClientClicked);
        if (btnConnectionBack != null)
            btnConnectionBack.onClick.AddListener(ShowMainMenu);

        if (btnToggleReady != null)
            btnToggleReady.onClick.AddListener(HandleToggleReadyClicked);
        if (btnStartMatch != null)
            btnStartMatch.onClick.AddListener(HandleStartMatchClicked);
        if (btnLeaveRoom != null)
            btnLeaveRoom.onClick.AddListener(HandleLeaveRoomClicked);

        if (btnMapBarrio != null)
            btnMapBarrio.onClick.AddListener(() => SelectMap("Barrio"));
        if (btnMapIndustrialLocked != null)
            btnMapIndustrialLocked.onClick.AddListener(() => SelectMap("ZonaIndustrial"));
    }

    private void LoadSavedPreferences()
    {
        string defaultName = PlayerPrefs.GetString(PrefPlayerNameKey, "Repartidor_01");
        string defaultIp = PlayerPrefs.GetString(PrefAddressKey, "localhost");
        int defaultPort = PlayerPrefs.GetInt(PrefPortKey, 7777);

        if (inputPlayerName != null) inputPlayerName.text = defaultName;
        if (inputIpAddress != null) inputIpAddress.text = defaultIp;
        if (inputPort != null) inputPort.text = defaultPort.ToString();
    }

    private void SavePreferences(LobbyConnectionSettings settings)
    {
        PlayerPrefs.SetString(PrefPlayerNameKey, settings.playerName);
        PlayerPrefs.SetString(PrefAddressKey, settings.networkAddress);
        PlayerPrefs.SetInt(PrefPortKey, settings.port);
        PlayerPrefs.Save();
    }

    private void RefreshMirrorBadge()
    {
        if (txtNetworkBadge == null) return;
        bool mirrorReady = lobbyAdapter != null && lobbyAdapter.IsMirrorInstalled;
        txtNetworkBadge.text = mirrorReady
            ? "RED: MIRROR ACTIVO (KCP / TELEPATHY • HASTA 4 JUGADORES)"
            : "RED: PREPARADO PARA MIRROR (MODO VISTA PREVIA LOCAL • PUERTO 7777)";
    }

    public void ShowMainMenu()
    {
        if (panelMainMenu != null) panelMainMenu.SetActive(true);
        if (panelConnection != null) panelConnection.SetActive(false);
        if (panelLobbyRoom != null) panelLobbyRoom.SetActive(false);
        if (modalControls != null) modalControls.SetActive(false);
    }

    public void ShowConnectionPanel()
    {
        if (panelMainMenu != null) panelMainMenu.SetActive(false);
        if (panelConnection != null) panelConnection.SetActive(true);
        if (panelLobbyRoom != null) panelLobbyRoom.SetActive(false);
        if (modalControls != null) modalControls.SetActive(false);
        SetFeedbackText(txtConnectionFeedback, "Ingresa tu nombre, IP y puerto (7777) para crear o unirte a una sala.", false);
    }

    public void ShowLobbyRoomPanel()
    {
        if (panelMainMenu != null) panelMainMenu.SetActive(false);
        if (panelConnection != null) panelConnection.SetActive(false);
        if (panelLobbyRoom != null) panelLobbyRoom.SetActive(true);
        if (modalControls != null) modalControls.SetActive(false);
        RefreshLobbyActionButtons();
    }

    public void SetControlsModal(bool visible)
    {
        if (modalControls != null)
            modalControls.SetActive(visible);
    }

    private bool TryBuildValidatedSettings(out LobbyConnectionSettings settings)
    {
        settings = new LobbyConnectionSettings();

        string rawName = inputPlayerName != null ? inputPlayerName.text.Trim() : "Repartidor_01";
        if (string.IsNullOrEmpty(rawName) || rawName.Length < 2)
        {
            SetFeedbackText(txtConnectionFeedback, "Escribe un nombre de repartidor válido (mínimo 2 caracteres).", true);
            return false;
        }

        string rawIp = inputIpAddress != null ? inputIpAddress.text.Trim() : "localhost";
        if (string.IsNullOrEmpty(rawIp))
        {
            SetFeedbackText(txtConnectionFeedback, "Ingresa una dirección IP válida o 'localhost'.", true);
            return false;
        }

        string rawPort = inputPort != null ? inputPort.text.Trim() : "7777";
        if (!ushort.TryParse(rawPort, out ushort parsedPort) || parsedPort < 1024)
        {
            SetFeedbackText(txtConnectionFeedback, "El puerto debe ser un número válido entre 1024 y 65535 (ej. 7777).", true);
            return false;
        }

        settings.playerName = rawName;
        settings.networkAddress = rawIp;
        settings.port = parsedPort;
        settings.maxPlayers = MirrorLobbyAdapter.MaxLobbySlots;
        settings.gameplayScene = "Barrio";
        SavePreferences(settings);
        return true;
    }

    private void HandleCreateHostClicked()
    {
        if (!TryBuildValidatedSettings(out var settings)) return;
        if (lobbyAdapter == null) return;
        lobbyAdapter.StartHostRoom(settings);
    }

    private void HandleJoinClientClicked()
    {
        if (!TryBuildValidatedSettings(out var settings)) return;
        if (lobbyAdapter == null) return;
        lobbyAdapter.JoinClientRoom(settings);
    }

    private void HandleToggleReadyClicked()
    {
        if (lobbyAdapter == null) return;
        lobbyAdapter.ToggleLocalReady();
        RefreshLobbyActionButtons();
    }

    private void HandleStartMatchClicked()
    {
        if (lobbyAdapter == null) return;
        lobbyAdapter.StartMatch();
    }

    private void SelectMap(string sceneName)
    {
        if (lobbyAdapter == null) return;
        lobbyAdapter.SelectGameplayScene(sceneName);
        RefreshMapButtons();
    }

    private void RefreshMapButtons()
    {
        if (lobbyAdapter == null) return;
        bool host = lobbyAdapter.IsInRoom && lobbyAdapter.IsLocalHost;
        bool industrial = lobbyAdapter.SelectedGameplayScene == "ZonaIndustrial";
        if (btnMapBarrio != null)
        {
            btnMapBarrio.interactable = host;
            var image = btnMapBarrio.GetComponent<Image>();
            if (image != null) image.color = industrial ? new Color(.18f,.22f,.30f) : new Color(.14f,.44f,.24f);
            var label = btnMapBarrio.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = industrial ? "ESCENA 1: BARRIO" : "ESCENA 1: BARRIO (ACTIVA)";
        }
        if (btnMapIndustrialLocked != null)
        {
            btnMapIndustrialLocked.interactable = host;
            var image = btnMapIndustrialLocked.GetComponent<Image>();
            if (image != null) image.color = industrial ? new Color(.14f,.44f,.24f) : new Color(.18f,.22f,.30f);
            var label = btnMapIndustrialLocked.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.text = industrial ? "ESCENA 2: ZONA INDUSTRIAL (ACTIVA)" : "ESCENA 2: ZONA INDUSTRIAL";
        }
    }

    private void HandleLeaveRoomClicked()
    {
        if (lobbyAdapter != null)
            lobbyAdapter.LeaveRoom();
        ShowConnectionPanel();
    }

    private void HandleRoomMembershipChanged(bool inRoom, bool isHost)
    {
        if (inRoom)
        {
            if (txtRoomHeaderEndpoint != null && lobbyAdapter != null)
            {
                string roleLabel = isHost ? "ANFITRIÓN (HOST)" : "CLIENTE";
                txtRoomHeaderEndpoint.text = $"SALA MIRROR • {lobbyAdapter.ActiveEndpoint}  |  ROL: {roleLabel}";
            }
            ShowLobbyRoomPanel();
        }
        else
        {
            ShowConnectionPanel();
        }
    }

    private void HandleSlotsUpdated(LobbySlotViewData[] updatedSlots)
    {
        if (updatedSlots == null) return;

        for (int i = 0; i < slotCards.Length && i < updatedSlots.Length; i++)
        {
            var card = slotCards[i];
            var data = updatedSlots[i];

            if (card.cardBackground != null)
                card.cardBackground.color = data.isOccupied ? CardOccupiedBg : CardEmptyBg;

            if (card.slotHeaderText != null)
            {
                string roleSuffix = !data.isOccupied ? "VACÍO" : (data.isHost ? "ANFITRIÓN [HOST]" : "REPARTIDOR");
                card.slotHeaderText.text = $"PUESTO {i + 1}  •  {roleSuffix}";
            }

            if (card.playerNameText != null)
            {
                if (!data.isOccupied)
                {
                    card.playerNameText.text = "Esperando jugador...";
                    card.playerNameText.color = new Color(0.58f, 0.64f, 0.72f, 0.85f);
                }
                else
                {
                    string youTag = data.isLocalPlayer ? " (Tú)" : string.Empty;
                    card.playerNameText.text = data.playerName + youTag;
                    card.playerNameText.color = Color.white;
                }
            }

            if (card.statusBadgeImage != null)
            {
                card.statusBadgeImage.color = !data.isOccupied
                    ? BadgeEmptyBg
                    : (data.isReady ? BadgeReadyBg : BadgeWaitingBg);
            }

            if (card.statusBadgeText != null)
            {
                card.statusBadgeText.text = !data.isOccupied
                    ? "LIBRE"
                    : (data.isReady ? "¡LISTO!" : "PREPARANDO");
            }
        }

        RefreshLobbyActionButtons();
    }

    private void RefreshLobbyActionButtons()
    {
        if (lobbyAdapter == null) return;
        RefreshMapButtons();

        int occupied = lobbyAdapter.GetOccupiedCount();
        int ready = lobbyAdapter.GetReadyCount();

        if (txtRoomPlayersSummary != null)
            txtRoomPlayersSummary.text = $"EQUIPO EN SALA: {occupied}/{MirrorLobbyAdapter.MaxLobbySlots} CONECTADOS  •  {ready}/{occupied} LISTOS";

        if (txtToggleReadyLabel != null)
            txtToggleReadyLabel.text = lobbyAdapter.IsLocalReady ? "CANCELAR LISTO" : "¡ESTOY LISTO!";

        if (btnStartMatch != null)
        {
            bool isHost = lobbyAdapter.IsLocalHost;
            btnStartMatch.gameObject.SetActive(isHost);
            btnStartMatch.interactable = lobbyAdapter.CanHostStartMatch();
        }

        if (txtStartMatchLabel != null)
        {
            txtStartMatchLabel.text = lobbyAdapter.CanHostStartMatch()
                ? "INICIAR REPARTO"
                : "ESPERANDO LISTOS...";
        }
    }

    private void HandleStatusChanged(string message, bool isError)
    {
        SetFeedbackText(txtConnectionFeedback, message, isError);
        SetFeedbackText(txtRoomStatusBanner, message, isError);
    }

    private static void SetFeedbackText(TextMeshProUGUI label, string message, bool isError)
    {
        if (label == null) return;
        label.text = message;
        label.color = isError
            ? new Color(1f, 0.48f, 0.48f, 1f)
            : new Color(0.82f, 0.92f, 1f, 1f);
    }

    private static void HandleQuit()
    {
        if (GameplayExitController.Instance != null)
        {
            GameplayExitController.Instance.RequestQuitApplication();
            return;
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
