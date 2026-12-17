using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class PersistenceBootstrap : MonoBehaviour
{
    public static PersistenceBootstrap Instance { get; private set; }
    public FirebasePersistenceService Service { get; private set; }
    public PlayerProfile Profile { get; private set; }
    public RoundResultsCoordinator Results { get; private set; }
    public string ProfileStatus { get; private set; } = "Esperando sesión";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (Instance != null) return;
        var root = new GameObject("FirebasePersistence");
        DontDestroyOnLoad(root);
        root.AddComponent<FirebasePersistenceService>();
        root.AddComponent<PersistenceBootstrap>();
        root.AddComponent<GameplayExitController>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Service = GetComponent<FirebasePersistenceService>();
        Results = new RoundResultsCoordinator(this);
        StartCoroutine(LoadWhenReady());
    }

    private IEnumerator LoadWhenReady()
    {
        while (Service != null && !Service.IsReady && Service.Status == "Conectando con Firebase") yield return null;
        if (Service == null || !Service.IsReady) yield break;
        var task = Service.LoadProfileAsync();
        while (!task.IsCompleted) yield return null;
        if (task.IsFaulted || task.IsCanceled)
            ProfileStatus = "No se pudo cargar el perfil";
        else
        {
            Profile = task.Result;
            ProfileStatus = "Perfil cargado";
        }
        Results.Retry();
    }

    public void SetProfile(PlayerProfile value) { Profile = value; }

    private void Update()
    {
        Results?.TickAutoRetry();
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        Results?.Dispose();
        Instance = null;
    }

    private void OnGUI()
    {
        bool menu = SceneManager.GetActiveScene().name == "MenuLobby";
        float width = Mathf.Min(menu ? 465f : 330f, Screen.width - 20f);
        if (width <= 0) return;
        bool hasPending = Results != null && Results.PendingCount > 0;
        float height = menu ? (hasPending ? 174f : 148f) : (hasPending ? 92f : 64f);
        GUILayout.BeginArea(new Rect(10f, Screen.height - height - 10f, width, height), GUI.skin.box);
        GUILayout.Label("Firebase: " + (Service != null ? Service.Status : "No disponible"));
        if (menu && Profile != null)
        {
            GUILayout.Label($"Récord Barrio: {Profile.bestScoreBarrio} pts  |  Industrial: {Profile.bestScoreZonaIndustrial} pts");
            GUILayout.Label($"Mejor entrega Barrio: {FormatTime(Profile.fastestDeliveryBarrioSeconds)}  |  Industrial: {FormatTime(Profile.fastestDeliveryZonaIndustrialSeconds)}");
            GUILayout.Label($"Partidas: {Profile.matchesPlayed}  |  Entregas: {Profile.deliveriesTotal}  |  Bono vel.: +{Profile.timeBonusTotal}");
        }
        if (Results != null)
        {
            GUILayout.Label(Results.SyncStatus);
            if (hasPending && GUILayout.Button("Reintentar sincronización")) Results.Retry();
        }
        GUILayout.EndArea();
    }

    private static string FormatTime(float seconds)
    {
        return seconds > 0f ? $"{seconds:0.0}s" : "--";
    }
}
