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
    public const int CurrentScoringVersion = 2;

    public static FirebasePersistenceService Instance { get; private set; }
    public bool IsReady { get; private set; }
    public string CurrentUid => auth != null && auth.CurrentUser != null ? auth.CurrentUser.UserId : null;
    public string Status { get; private set; } = "Conectando con Firebase";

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
                Debug.LogError(Status);
                return;
            }
            auth = FirebaseAuth.DefaultInstance;
            db = FirebaseFirestore.DefaultInstance;
            if (auth.CurrentUser == null) await auth.SignInAnonymouslyAsync();
            if (auth.CurrentUser == null) throw new InvalidOperationException("Firebase no devolvió un usuario");
            IsReady = true;
            Status = "Sesión Firebase lista";
        }
        catch (Exception e)
        {
            Status = "No se pudo iniciar sesión con Firebase";
            Debug.LogWarning(Status + ": " + e.Message);
        }
    }

    public async Task<PlayerProfile> LoadProfileAsync()
    {
        if (!IsReady) throw new InvalidOperationException("La sesión Firebase no está lista");
        var snapshot = await db.Collection("players").Document(CurrentUid).GetSnapshotAsync();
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
            if (match.Exists)
            {
                if (ReadLong(match, "score") != result.score ||
                    ReadLong(match, "deliveries") != result.deliveries ||
                    ReadLong(match, "teamSize") != result.teamSize ||
                    ReadString(match, "sceneId") != result.sceneId)
                    throw new InvalidOperationException("El matchId ya existe con otro resultado");
                return profile;
            }

            ApplyRoundToProfile(
                profile,
                result.sceneId,
                result.score,
                normalizedBonus,
                result.deliveries,
                normalizedAvgSeconds,
                normalizedFastestSeconds,
                preferredName);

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

            var matchData = new Dictionary<string, object>
            {
                { "sceneId", result.sceneId },
                { "score", result.score },
                { "baseScore", normalizedBase },
                { "timeBonusScore", normalizedBonus },
                { "deliveries", result.deliveries },
                { "averageDeliverySeconds", Math.Round(normalizedAvgSeconds, 2) },
                { "fastestDeliverySeconds", Math.Round(normalizedFastestSeconds, 2) },
                { "teamSize", result.teamSize },
                { "scoringVersion", CurrentScoringVersion },
                { "finishedAt", FieldValue.ServerTimestamp },
                { "status", "completed" }
            };
            transaction.Set(playerRef, playerData, SetOptions.MergeAll);
            transaction.Set(matchRef, matchData);
            return profile;
        });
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
        if (profile == null) return;
        if (!string.IsNullOrWhiteSpace(displayName))
            profile.displayName = displayName.Trim();
        else if (string.IsNullOrWhiteSpace(profile.displayName))
            profile.displayName = "Repartidor";

        profile.matchesPlayed++;
        profile.deliveriesTotal += Mathf.Max(0, deliveries);
        profile.timeBonusTotal += Mathf.Max(0, timeBonusScore);

        if (sceneId == "Barrio")
        {
            profile.bestScoreBarrio = Math.Max(profile.bestScoreBarrio, totalScore);
            if (deliveries > 0)
            {
                profile.fastestDeliveryBarrioSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.fastestDeliveryBarrioSeconds,
                    fastestDeliverySeconds);
                profile.bestAvgTimeBarrioSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.bestAvgTimeBarrioSeconds,
                    averageDeliverySeconds);
            }
        }
        else if (sceneId == "ZonaIndustrial")
        {
            profile.bestScoreZonaIndustrial = Math.Max(profile.bestScoreZonaIndustrial, totalScore);
            if (deliveries > 0)
            {
                profile.fastestDeliveryZonaIndustrialSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.fastestDeliveryZonaIndustrialSeconds,
                    fastestDeliverySeconds);
                profile.bestAvgTimeZonaIndustrialSeconds = DeliveryScoringCalculator.UpdateBestPositiveTime(
                    profile.bestAvgTimeZonaIndustrialSeconds,
                    averageDeliverySeconds);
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

    private void OnDestroy() { if (Instance == this) Instance = null; }
}
