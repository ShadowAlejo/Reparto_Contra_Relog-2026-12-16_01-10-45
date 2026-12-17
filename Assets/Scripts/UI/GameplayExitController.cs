using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
#if MIRROR_PRESENT
using Mirror;
#endif

/// <summary>
/// Menú de pausa/salida disponible en cualquier escena jugable (Barrio, ZonaIndustrial, etc.)
/// tanto en builds como en el Editor:
/// - Se abre/cierra con ESC (o botón Start del mando) o con el botón discreto "ESC | SALIR" en el HUD.
/// - Permite Continuar, Volver al Menú Principal o Salir del Juego (cerrar aplicación en la build).
/// - Antes de volver al menú o cerrar la build, sella y sincroniza el progreso hasta ese momento
///   (entregas, puntos y métricas) en la cola local y en Firebase Firestore.
/// - También intercepta Application.wantsToQuit (Alt+F4 / botón X de la ventana en Windows)
///   para guardar y sincronizar los datos antes de cerrar el proceso.
/// </summary>
[DisallowMultipleComponent]
public sealed class GameplayExitController : MonoBehaviour
{
    public static GameplayExitController Instance { get; private set; }

    public static bool IsMenuOpen => Instance != null && (Instance.isMenuOpen || Instance.isSavingAndExiting);
    public static bool IsSavingExit => Instance != null && Instance.isSavingAndExiting;

    private const string MenuSceneName = "MenuLobby";
    private const float SaveFlushTimeoutSeconds = 6.0f;

    private enum ExitTarget
    {
        ReturnToMenu,
        QuitApplication
    }

    private bool isMenuOpen;
    private bool isSavingAndExiting;
    private bool allowImmediateQuit;
    private string savingMessage = "Guardando progreso...";
    private Texture2D solidPixel;
    private CursorLockMode previousLockState;
    private bool previousCursorVisible = true;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        Application.wantsToQuit += HandleApplicationWantsToQuit;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Application.wantsToQuit -= HandleApplicationWantsToQuit;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }
        if (solidPixel != null)
            Destroy(solidPixel);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!isSavingAndExiting)
            SetMenuOpen(false);
    }

    private static bool IsInGameplayScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        return !string.IsNullOrEmpty(sceneName) && sceneName != MenuSceneName;
    }

    private void Update()
    {
        if (!IsInGameplayScene() || isSavingAndExiting)
            return;

        bool togglePressed = false;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            togglePressed = true;
        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            togglePressed = true;

        if (togglePressed)
        {
            SetMenuOpen(!isMenuOpen);
        }
    }

    public void SetMenuOpen(bool open)
    {
        if (isMenuOpen == open) return;
        isMenuOpen = open;

        if (isMenuOpen)
        {
            previousLockState = Cursor.lockState;
            previousCursorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = previousLockState;
            Cursor.visible = previousCursorVisible;
        }
    }

    private bool HandleApplicationWantsToQuit()
    {
        if (allowImmediateQuit)
            return true;

        var activeManager = FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
        var bootstrap = PersistenceBootstrap.Instance;
        bool hasUnsavedGameplay = activeManager != null && activeManager.DeliveredCount > 0 && activeManager.CompletedResult == null;
        bool hasPendingSync = bootstrap != null && bootstrap.Results != null && bootstrap.Results.IsSyncInFlight;

        // Sellar inmediatamente en disco por seguridad ante cualquier cierre brusco.
        if (activeManager != null)
            activeManager.FinalizeSceneIfNeeded();
        PlayerPrefs.Save();

        bool canFlushOnline = bootstrap != null && bootstrap.Service != null && bootstrap.Service.IsReady;
        if ((hasUnsavedGameplay || hasPendingSync || (bootstrap != null && bootstrap.Results != null && bootstrap.Results.HasPendingForCurrentSession())) && canFlushOnline)
        {
            if (!isSavingAndExiting)
            {
                isMenuOpen = true;
                StartCoroutine(SaveAndExecuteExitCoroutine(ExitTarget.QuitApplication));
            }
            return false;
        }

        allowImmediateQuit = true;
        return true;
    }

    public void RequestReturnToMenu()
    {
        if (isSavingAndExiting) return;
        StartCoroutine(SaveAndExecuteExitCoroutine(ExitTarget.ReturnToMenu));
    }

    public void RequestQuitApplication()
    {
        if (isSavingAndExiting) return;
        StartCoroutine(SaveAndExecuteExitCoroutine(ExitTarget.QuitApplication));
    }

    private IEnumerator SaveAndExecuteExitCoroutine(ExitTarget target)
    {
        isSavingAndExiting = true;
        isMenuOpen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        savingMessage = "Guardando entregas y puntuación actual...";

        // 1. Si el jugador lleva una caja en las manos, soltarla limpiamente antes de salir (especialmente en cooperativo).
        ReleaseLocalCarriedPackage();

        // 2. Sellar el estado actual de la escena para que cuente todo lo logrado hasta este momento.
        var orderManager = FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
        if (orderManager != null)
        {
            orderManager.FinalizeSceneIfNeeded();
        }

        // 3. Sincronizar con Firebase (y respaldar en pending-rounds.json si no hay red).
        var bootstrap = PersistenceBootstrap.Instance;
        if (bootstrap != null && bootstrap.Results != null)
        {
            yield return bootstrap.StartCoroutine(bootstrap.Results.FlushPendingBeforeExitCoroutine(SaveFlushTimeoutSeconds));
        }
        else
        {
            PlayerPrefs.Save();
        }

        // 4. Cerrar sesión de red Mirror de forma limpia si estaba activa.
        if (target == ExitTarget.ReturnToMenu)
        {
            savingMessage = "Volviendo al menú principal...";
            yield return null;
            ShutdownNetworkAndLoadMenu();
            isSavingAndExiting = false;
            isMenuOpen = false;
        }
        else
        {
            savingMessage = "Cerrando juego...";
            yield return null;
            ShutdownNetworkOnly();
            allowImmediateQuit = true;
            isSavingAndExiting = false;
#if UNITY_EDITOR
            isMenuOpen = false;
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private static void ReleaseLocalCarriedPackage()
    {
        var orderManager = FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
        if (orderManager == null) return;

#if MIRROR_PRESENT
        if (NetworkClient.active && NetworkClient.localPlayer != null)
        {
            var netCourier = NetworkClient.localPlayer.GetComponent<RepartoNetworkCourier>();
            var interactor = NetworkClient.localPlayer.GetComponent<CourierPackageInteractor>();
            if (interactor != null && interactor.Order != null)
            {
                if (NetworkServer.active)
                    orderManager.Drop(interactor);
                else if (netCourier != null)
                    netCourier.CmdDropPackage();
            }
            return;
        }
#endif
        var spawnZone = FindFirstObjectByType<PlayableCharacterSpawnZone>();
        if (spawnZone != null && spawnZone.ActiveLocalCourier != null)
        {
            var interactor = spawnZone.ActiveLocalCourier.GetComponent<CourierPackageInteractor>();
            if (interactor != null && interactor.Order != null)
                orderManager.Drop(interactor);
        }
    }

    private static void ShutdownNetworkOnly()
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
    }

    private static void ShutdownNetworkAndLoadMenu()
    {
        bool mirrorHandledOfflineScene = false;
#if MIRROR_PRESENT
        var manager = NetworkManager.singleton;
        bool wasNetworkActive = NetworkServer.active || NetworkClient.active;
        if (wasNetworkActive && manager != null && !string.IsNullOrEmpty(manager.offlineScene))
        {
            mirrorHandledOfflineScene = true;
        }
#endif
        var lobbyAdapter = FindFirstObjectByType<MirrorLobbyAdapter>();
        if (lobbyAdapter != null)
        {
            lobbyAdapter.LeaveRoom();
        }
        else
        {
            ShutdownNetworkOnly();
        }

        if (!mirrorHandledOfflineScene &&
            SceneManager.GetActiveScene().name != MenuSceneName &&
            Application.CanStreamedLevelBeLoaded(MenuSceneName))
        {
            SceneManager.LoadScene(MenuSceneName);
        }
    }

    private void OnGUI()
    {
        if (!IsInGameplayScene() && !isSavingAndExiting)
            return;

        if (solidPixel == null)
        {
            solidPixel = new Texture2D(1, 1);
            solidPixel.SetPixel(0, 0, Color.white);
            solidPixel.Apply();
        }

        int prevDepth = GUI.depth;
        GUI.depth = -100;

        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        if (scale <= 0f)
        {
            GUI.depth = prevDepth;
            return;
        }

        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale;
        float height = Screen.height / scale;

        Color panelBg = new Color(0.035f, 0.07f, 0.11f, 0.96f);
        Color cardBg = new Color(0.07f, 0.12f, 0.18f, 0.98f);
        Color mint = new Color(0.27f, 0.92f, 0.75f, 1f);
        Color orange = new Color(1f, 0.64f, 0.25f, 1f);
        Color danger = new Color(0.88f, 0.27f, 0.29f, 1f);
        Color ink = new Color(0.94f, 0.97f, 1f, 1f);
        Color muted = new Color(0.68f, 0.75f, 0.82f, 1f);

        // Botón rápido accesible con clic en la esquina superior derecha (debajo del marcador de puntos/tiempo)
        if (!isMenuOpen && !isSavingAndExiting && IsInGameplayScene())
        {
            Rect quickBtnRect = new Rect(width - 176f, 114f, 156f, 34f);
            DrawRect(quickBtnRect, panelBg);
            DrawRect(new Rect(quickBtnRect.x, quickBtnRect.y, 4f, quickBtnRect.height), orange);
            if (DrawInvisibleButton(quickBtnRect))
            {
                SetMenuOpen(true);
            }
            DrawLabel(new Rect(quickBtnRect.x + 10f, quickBtnRect.y + 4f, quickBtnRect.width - 16f, 26f),
                "ESC  •  SALIR", 13, ink, true, TextAnchor.MiddleCenter);
        }

        if (isMenuOpen || isSavingAndExiting)
        {
            // Fondo oscurecido
            DrawRect(new Rect(0f, 0f, width, height), new Color(0.01f, 0.02f, 0.05f, 0.76f));

            float modalW = 500f;
            float modalH = 360f;
            Rect modal = new Rect((width - modalW) * 0.5f, (height - modalH) * 0.5f, modalW, modalH);
            DrawRect(modal, cardBg);
            DrawRect(new Rect(modal.x, modal.y, modal.width, 5f), mint);

            var orderManager = FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
            int currentDeliveries = orderManager != null ? orderManager.DeliveredCount : 0;
            int currentScore = orderManager != null ? orderManager.Score : 0;

            DrawLabel(new Rect(modal.x + 28f, modal.y + 22f, modal.width - 56f, 32f),
                isSavingAndExiting ? "GUARDANDO Y SALIENDO" : "PAUSA / SALIR DE LA PARTIDA",
                22, mint, true, TextAnchor.MiddleCenter);

            string progressLine = orderManager != null
                ? $"Progreso actual en escena: {currentDeliveries} entregas  •  {currentScore} puntos"
                : "Tu progreso sincronizado está respaldado.";
            DrawLabel(new Rect(modal.x + 28f, modal.y + 60f, modal.width - 56f, 24f),
                progressLine, 14, ink, true, TextAnchor.MiddleCenter);

            var bootstrap = PersistenceBootstrap.Instance;
            string syncText = isSavingAndExiting
                ? savingMessage
                : (currentDeliveries > 0
                    ? "Al salir se guardarán automáticamente tus entregas y puntos obtenidos hasta ahora."
                    : "Aún no hay entregas registradas en esta ronda.");
            if (!isSavingAndExiting && bootstrap != null && bootstrap.Results != null && bootstrap.Results.PendingCount > 0)
            {
                syncText = $"Estado Firebase: {bootstrap.Results.SyncStatus}";
            }

            DrawLabel(new Rect(modal.x + 32f, modal.y + 88f, modal.width - 64f, 40f),
                syncText, 13, muted, false, TextAnchor.MiddleCenter);

            if (!isSavingAndExiting)
            {
                float btnX = modal.x + 65f;
                float btnW = modal.width - 130f;
                float btnH = 46f;

                // 1. Continuar jugando
                Rect resumeRect = new Rect(btnX, modal.y + 144f, btnW, btnH);
                DrawStyledButton(resumeRect, "CONTINUAR REPARTO (ESC)", new Color(0.11f, 0.42f, 0.34f, 1f), mint, ink);
                if (DrawInvisibleButton(resumeRect))
                {
                    SetMenuOpen(false);
                }

                // 2. Guardar y volver al Menú Principal
                Rect menuRect = new Rect(btnX, modal.y + 204f, btnW, btnH);
                DrawStyledButton(menuRect, "GUARDAR Y VOLVER AL MENÚ", new Color(0.14f, 0.24f, 0.36f, 1f), orange, ink);
                if (DrawInvisibleButton(menuRect))
                {
                    RequestReturnToMenu();
                }

                // 3. Guardar y salir del juego (cerrar la build)
                Rect quitRect = new Rect(btnX, modal.y + 264f, btnW, btnH);
                DrawStyledButton(quitRect, "GUARDAR Y SALIR DEL JUEGO", new Color(0.34f, 0.11f, 0.14f, 1f), danger, ink);
                if (DrawInvisibleButton(quitRect))
                {
                    RequestQuitApplication();
                }

                DrawLabel(new Rect(modal.x + 24f, modal.y + 322f, modal.width - 48f, 22f),
                    "Pulsa ESC para volver a la partida", 12, muted, false, TextAnchor.MiddleCenter);
            }
            else
            {
                Rect waitBox = new Rect(modal.x + 65f, modal.y + 185f, modal.width - 130f, 64f);
                DrawRect(waitBox, panelBg);
                DrawRect(new Rect(waitBox.x, waitBox.y, 4f, waitBox.height), orange);
                DrawLabel(new Rect(waitBox.x + 16f, waitBox.y + 12f, waitBox.width - 32f, 40f),
                    "Sincronizando datos con Firebase, espera un instante...",
                    14, ink, true, TextAnchor.MiddleCenter);
            }
        }

        GUI.matrix = previousMatrix;
        GUI.depth = prevDepth;
    }

    private void DrawStyledButton(Rect rect, string label, Color fill, Color accent, Color textColor)
    {
        DrawRect(rect, fill);
        DrawRect(new Rect(rect.x, rect.y, 5f, rect.height), accent);
        DrawLabel(new Rect(rect.x + 14f, rect.y + 6f, rect.width - 24f, rect.height - 12f),
            label, 15, textColor, true, TextAnchor.MiddleCenter);
    }

    private static bool DrawInvisibleButton(Rect rect)
    {
        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.01f);
        bool clicked = GUI.Button(rect, GUIContent.none);
        GUI.color = prev;
        return clicked;
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, solidPixel);
        GUI.color = previous;
    }

    private static void DrawLabel(Rect rect, string text, int size, Color color, bool bold, TextAnchor alignment)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            alignment = alignment,
            wordWrap = true
        };
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
    }
}
