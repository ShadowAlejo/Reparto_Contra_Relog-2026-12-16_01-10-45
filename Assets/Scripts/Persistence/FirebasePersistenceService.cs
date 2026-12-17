using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using Firebase.Firestore;
using UnityEngine;

[Serializable]
public sealed class PlayerProfile
{
    public string displayName;
    public int bestScoreBarrio;
    public int bestScoreZonaIndustrial;
    public int matchesPlayed;
    public int deliveriesTotal;
    public int timeBonusTotal;
    public float fastestDeliveryBarrioSeconds;
    public float fastestDeliveryZonaIndustrialSeconds;
    public float bestAvgTimeBarrioSeconds;
    public float bestAvgTimeZonaIndustrialSeconds;
}

[DisallowMultipleComponent]
public sealed class FirebasePersistenceService : MonoBehaviour
{
    public const int CurrentScoringVersion = 3;

    public static FirebasePersistenceService Instance { get; private set; }
    public bool IsReady { get; private set; }
    public string CurrentUid => auth != null && auth.CurrentUser != null ? auth.CurrentUser.UserId : null;
    public string Status { get; private set; } = "Conectando con Firebase";

    private FirebaseApp app;
    private FirebaseAuth auth;
    private FirebaseFirestore db;

    private async void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        await InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            var dependencyStatus = await FirebaseApp.CheckAndFixDependenciesAsync();
            if (dependencyStatus != DependencyStatus.Available)
            {
                Status = "Firebase no disponible: " + dependencyStatus;
                Debug.LogError("[FirebasePersistence] " + Status);
                return;
            }

            app = ResolveFirebaseAppInstance();
            auth = FirebaseAuth.GetAuth(app);
            db = FirebaseFirestore.GetInstance(app);

            // Desactivar caché LevelDB en disco de Firestore en Windows/Editor:
            // evita el interbloqueo del archivo %LOCALAPPDATA%/firestore/.../LOCK cuando
            // el Editor y una o varias builds se ejecutan al mismo tiempo en la misma PC.
            // La cola offline ya la gestiona de forma segura RoundResultsCoordinator (pending-rounds.json).
            try
            {
                db.Settings.PersistenceEnabled = false;
            }
            catch (Exception settingsEx)
            {
                Debug.LogWarning("[FirebasePersistence] No se pudo ajustar PersistenceEnabled: " + settingsEx.Message);
            }

            if (auth.CurrentUser == null) await auth.SignInAnonymouslyAsync();
            if (auth.CurrentUser == null) throw new InvalidOperationException("Firebase no devolvió un usuario");
            IsReady = true;
            Status = "Sesión Firebase lista";
            Debug.Log($"[FirebasePersistence] Conectado a Firestore (App='{app.Name}', Project='{app.Options?.ProjectId}', UID='{CurrentUid}').");
        }
        catch (Exception e)
        {
            Status = "No se pudo iniciar sesión con Firebase";
            Debug.LogError("[FirebasePersistence] " + Status + ": " + e);
        }
    }

    private static FirebaseApp ResolveFirebaseAppInstance()
    {
        var defaultApp = FirebaseApp.DefaultInstance;
#if !UNITY_EDITOR && (UNITY_STANDALONE || UNITY_STANDALONE_WIN)
        // En builds de escritorio usamos un nombre de instancia aislado por ranura/proceso
        // para que ni Auth ni Firestore colisionen con el archivo LOCK del Editor o de otra ventana cooperativo.
        try
        {
            var baseOptions = defaultApp.Options;
            if (baseOptions != null && !string.IsNullOrEmpty(baseOptions.ApiKey) && !string.IsNullOrEmpty(baseOptions.ProjectId))
            {
                string slotName = AcquireProcessSlotName();
                var clonedOptions = new AppOptions
                {
                    ApiKey = baseOptions.ApiKey,
                    AppId = baseOptions.AppId,
                    ProjectId = baseOptions.ProjectId,
                    StorageBucket = baseOptions.StorageBucket,
                    MessageSenderId = baseOptions.MessageSenderId,
                    DatabaseUrl = baseOptions.DatabaseUrl
                };
                return FirebaseApp.Create(clonedOptions, slotName);
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[FirebasePersistence] Usando DefaultInstance como respaldo: " + ex.Message);
        }
#endif
        return defaultApp;
    }

#if !UNITY_EDITOR && (UNITY_STANDALONE || UNITY_STANDALONE_WIN)
    private static System.IO.FileStream heldSlotLock;

    private static string AcquireProcessSlotName()
    {
        // Reutiliza de forma estable 'build_slot_1' para el jugador principal (conserva su mismo UID entre partidas)
        // y asigna 'build_slot_2..8' automáticamente si se abren varias ventanas cooperativas en la misma PC.
        string lockDir = System.IO.Path.Combine(Application.persistentDataPath, "firebase-slots");
        System.IO.Directory.CreateDirectory(lockDir);
        for (int i = 1; i <= 8; i++)
        {
            string lockFile = System.IO.Path.Combine(lockDir, $"slot_{i}.lock");
            try
            {
                heldSlotLock = new System.IO.FileStream(
                    lockFile,
                    System.IO.FileMode.OpenOrCreate,
                    System.IO.FileAccess.ReadWrite,
                    System.IO.FileShare.None);
                return $"reparto_build_slot_{i}";
            }
            catch (System.IO.IOException)
            {
                // Slot en uso por otra instancia abierta de la build; probar siguiente.
            }
        }
        return "reparto_build_" + System.Diagnostics.Process.GetCurrentProcess().Id;
    }
#endif

    public async Task<PlayerProfile> LoadProfileAsync()
    {
        if (!IsReady) throw new InvalidOperationException("La sesión Firebase no está lista");
        var snapshot = await db.Collection("players").Document(CurrentUid).GetSnapshotAsync(Source.Server);
        return ProfileFrom(snapshot);
    }

    public async Task<PlayerProfile> SaveRoundResultAsync(RoundSnapshot result, string displayName = null)
    {
        if (!IsReady) throw new InvalidOperationException("La sesión Firebase no está lista");
        if (result == null || string.IsNullOrEmpty(result.matchId) ||
            (result.sceneId != "Barrio" && result.sceneId != "ZonaIndustrial") ||
            result.score < 0 || result.deliveries < 0 || result.teamSize < 1)
            throw new ArgumentException("Resultado de ronda inválido");

        string preferredName = string.IsNullOrWhiteSpace(displayName)
            ? PlayerPrefs.GetString("Reparto.PlayerName", "Repartidor").Trim()
            : displayName.Trim();
        if (string.IsNullOrEmpty(preferredName)) preferredName = "Repartidor";

        int normalizedBonus = Mathf.Max(0, result.timeBonusScore);
        int normalizedBase = (result.baseScore > 0 || result.score == 0)
            ? Mathf.Max(0, result.baseScore)
            : Mathf.Max(0, result.score - normalizedBonus);
        float normalizedAvgSeconds = result.deliveries > 0 ? Mathf.Max(0f, result.averageDeliverySeconds) : 0f;
        float normalizedFastestSeconds = result.deliveries > 0 ? Mathf.Max(0f, result.fastestDeliverySeconds) : 0f;

        var playerRef = db.Collection("players").Document(CurrentUid);
        var matchRef = playerRef.Collection("matchResults").Document(result.matchId);
        return await db.RunTransactionAsync(async transaction =>
        {
            // Todas las lecturas van antes de la primera escritura.
            var match = await transaction.GetSnapshotAsync(matchRef);
            var player = await transaction.GetSnapshotAsync(playerRef);
            var profile = ProfileFrom(player);

            int previousDeliveries = 0;
            int previousBonus = 0;
            int previousScore = 0;
            string previousStatus = string.Empty;

            if (match.Exists)
            {
                string existingScene = ReadString(match, "sceneId");
                if (!string.IsNullOrEmpty(existingScene) && existingScene != result.sceneId)
                    throw new InvalidOperationException("El matchId ya existe con otro escenario");

                previousScore = (int)ReadLong(match, "score");
                previousDeliveries = (int)ReadLong(match, "deliveries");
                previousBonus = (int)ReadLong(match, "timeBonusScore");
                previousStatus = ReadString(match, "status");

                // Idempotencia: si ya estaba finalizado con al menos el mismo progreso, no repetir escritura.
                if (previousStatus == "completed" &&
                    previousDeliveries >= result.deliveries &&
                    previousScore >= result.score)
                {
                    if (!result.isCompleted || (previousDeliveries == result.deliveries && previousScore == result.score))
                        return profile;
                }

                // Ignorar snapshots desactualizados que lleguen fuera de orden.
                if (!result.isCompleted &&
                    previousDeliveries >= result.deliveries &&
                    previousScore >= result.score)
                {
                    return profile;
                }
            }

            int deltaDeliveries = Mathf.Max(0, result.deliveries - previousDeliveries);
            int deltaTimeBonus = Mathf.Max(0, normalizedBonus - previousBonus);
            bool countNewMatch = !match.Exists
                ? (result.isCompleted || result.deliveries > 0)
                : (previousDeliveries == 0 && previousStatus != "completed" && (result.isCompleted || result.deliveries > 0));
            bool updateAverageRecord = result.isCompleted;
            string targetStatus = (result.isCompleted || previousStatus == "completed") ? "completed" : "in_progress";

            ApplyRoundDeltaToProfile(
                profile,
                result.sceneId,
                Mathf.Max(previousScore, result.score),
                deltaTimeBonus,
                deltaDeliveries,
                result.deliveries,
                normalizedAvgSeconds,
                normalizedFastestSeconds,
                preferredName,
                countNewMatch,
                updateAverageRecord);

            var playerData = new Dictionary<string, object>
            {
                { "displayName", profile.displayName },
                { "updatedAt", FieldValue.ServerTimestamp },
                { "matchesPlayed", profile.matchesPlayed },
                { "deliveriesTotal", profile.deliveriesTotal },
                { "timeBonusTotal", profile.timeBonusTotal },
                { "bestScoreBarrio", profile.bestScoreBarrio },
                { "bestScoreZonaIndustrial", profile.bestScoreZonaIndustrial },
                { "fastestDeliveryBarrioSeconds", Math.Round(profile.fastestDeliveryBarrioSeconds, 2) },
                { "fastestDeliveryZonaIndustrialSeconds", Math.Round(profile.fastestDeliveryZonaIndustrialSeconds, 2) },
                { "bestAvgTimeBarrioSeconds", Math.Round(profile.bestAvgTimeBarrioSeconds, 2) },
                { "bestAvgTimeZonaIndustrialSeconds", Math.Round(profile.bestAvgTimeZonaIndustrialSeconds, 2) }
            };
            if (!player.Exists) playerData["createdAt"] = FieldValue.ServerTimestamp;

            int finalDeliveries = Mathf.Max(previousDeliveries, result.deliveries);
            int finalScore = Mathf.Max(previousScore, result.score);
            int finalBase = match.Exists ? Mathf.Max((int)ReadLong(match, "baseScore"), normalizedBase) : normalizedBase;
            int finalBonus = Mathf.Max(previousBonus, normalizedBonus);
            float finalFastest = match.Exists
                ? DeliveryScoringCalculator.UpdateBestPositiveTime(ReadFloat(match, "fastestDeliverySeconds"), normalizedFastestSeconds)
                : normalizedFastestSeconds;

            var matchData = new Dictionary<string, object>
            {
                { "sceneId", result.sceneId },
                { "score", finalScore },
                { "baseScore", finalBase },
                { "timeBonusScore", finalBonus },
                { "deliveries", finalDeliveries },
                { "averageDeliverySeconds", Math.Round(normalizedAvgSeconds, 2) },
                { "fastestDeliverySeconds", Math.Round(finalFastest, 2) },
                { "teamSize", result.teamSize },
                { "scoringVersion", CurrentScoringVersion },
                { "scoringMode", "individual" },
                { "updatedAt", FieldValue.ServerTimestamp },
                { "status", targetStatus }
            };
            if (!match.Exists) matchData["startedAt"] = FieldValue.ServerTimestamp;
            if (targetStatus == "completed" && previousStatus != "completed")
                matchData["finishedAt"] = FieldValue.ServerTimestamp;

            transaction.Set(playerRef, playerData, SetOptions.MergeAll);
            transaction.Set(matchRef, matchData, SetOptions.MergeAll);
            return profile;
        });
    }

    public async Task WaitForServerSyncAsync()
    {
        if (db != null)
            await db.WaitForPendingWritesAsync();
    }

    public static void ApplyRoundToProfile(
        PlayerProfile profile,
        string sceneId,
        int totalScore,
        int timeBonusScore,
        int deliveries,
        float averageDeliverySeconds,
        float fastestDeliverySeconds,
        string displayName)
    {
        ApplyRoundDeltaToProfile(
            profile,
            sceneId,
            totalScore,
            timeBonusScore,
            deliveries,
            deliveries,
            averageDeliverySeconds,
            fastestDeliverySeconds,
            displayName,
            incrementMatchesPlayed: true,
            updateBestAverageTime: true);
    }

    public static void ApplyRoundDeltaToProfile(
        PlayerProfile profile,
        string sceneId,
        int totalScore,
        int deltaTimeBonusScore,
        int deltaDeliveries,
        int totalRoundDeliveries,
        float averageDeliverySeconds,
        float fastestDeliverySeconds,
        string displayName,
        bool incrementMatchesPlayed,
        bool updateBestAverageTime)
    {
        if (profile == null) return;
        if (!string.IsNullOrWhiteSpace(displayName))
            profile.displayName = displayName.Trim();
        else if (string.IsNullOrWhiteSpace(profile.displayName))
            profile.displayName = "Repartidor";

        if (incrementMatchesPlayed)
            profile.matchesPlayed++;
        profile.deliveriesTotal += Mathf.Max(0, deltaDeliveries);
        profile.timeBonusTotal += Mathf.Max(0, deltaTimeBonusScore);

        if (sceneId == "Barrio")
        {
            profile.bestScoreBarrio = Math.Max(profile.bestScoreBarrio, totalScore);
            if (totalRoundDeliveries > 0)
            {
                profile.fastestDeliveryBarrioSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.fastestDeliveryBarrioSeconds,
                    fastestDeliverySeconds);
                if (updateBestAverageTime)
                {
                    profile.bestAvgTimeBarrioSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                        profile.bestAvgTimeBarrioSeconds,
                        averageDeliverySeconds);
                }
            }
        }
        else if (sceneId == "ZonaIndustrial")
        {
            profile.bestScoreZonaIndustrial = Math.Max(profile.bestScoreZonaIndustrial, totalScore);
            if (totalRoundDeliveries > 0)
            {
                profile.fastestDeliveryZonaIndustrialSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.fastestDeliveryZonaIndustrialSeconds,
                    fastestDeliverySeconds);
                if (updateBestAverageTime)
                {
                    profile.bestAvgTimeZonaIndustrialSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                        profile.bestAvgTimeZonaIndustrialSeconds,
                        averageDeliverySeconds);
                }
            }
        }
    }

    private static PlayerProfile ProfileFrom(DocumentSnapshot snapshot)
    {
        if (snapshot == null || !snapshot.Exists) return new PlayerProfile();
        return new PlayerProfile
        {
            displayName = ReadString(snapshot, "displayName"),
            matchesPlayed = (int)ReadLong(snapshot, "matchesPlayed"),
            deliveriesTotal = (int)ReadLong(snapshot, "deliveriesTotal"),
            timeBonusTotal = (int)ReadLong(snapshot, "timeBonusTotal"),
            bestScoreBarrio = (int)ReadLong(snapshot, "bestScoreBarrio"),
            bestScoreZonaIndustrial = (int)ReadLong(snapshot, "bestScoreZonaIndustrial"),
            fastestDeliveryBarrioSeconds = ReadFloat(snapshot, "fastestDeliveryBarrioSeconds"),
            fastestDeliveryZonaIndustrialSeconds = ReadFloat(snapshot, "fastestDeliveryZonaIndustrialSeconds"),
            bestAvgTimeBarrioSeconds = ReadFloat(snapshot, "bestAvgTimeBarrioSeconds"),
            bestAvgTimeZonaIndustrialSeconds = ReadFloat(snapshot, "bestAvgTimeZonaIndustrialSeconds")
        };
    }

    private static long ReadLong(DocumentSnapshot snapshot, string field)
    {
        if (snapshot.TryGetValue(field, out long longValue)) return longValue;
        if (snapshot.TryGetValue(field, out double doubleValue)) return (long)Math.Round(doubleValue);
        return 0;
    }

    private static float ReadFloat(DocumentSnapshot snapshot, string field)
    {
        if (snapshot.TryGetValue(field, out double doubleValue)) return (float)doubleValue;
        if (snapshot.TryGetValue(field, out float floatValue)) return floatValue;
        if (snapshot.TryGetValue(field, out long longValue)) return longValue;
        return 0f;
    }

    private static string ReadString(DocumentSnapshot snapshot, string field)
    {
        return snapshot.TryGetValue(field, out string value) ? value : string.Empty;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
#if !UNITY_EDITOR && (UNITY_STANDALONE || UNITY_STANDALONE_WIN)
            try { heldSlotLock?.Dispose(); heldSlotLock = null; } catch { }
#endif
            Instance = null;
        }
    }
}
