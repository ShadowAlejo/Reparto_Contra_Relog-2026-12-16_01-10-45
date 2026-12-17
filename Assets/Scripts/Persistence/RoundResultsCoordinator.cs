using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RoundResultsCoordinator
{
    [Serializable] private sealed class PendingEntry { public string uid; public string runId; public string playerName; public RoundSnapshot result; }
    [Serializable] private sealed class PendingStore { public List<PendingEntry> entries = new List<PendingEntry>(); }

    private readonly PersistenceBootstrap bootstrap;
    private readonly PendingStore store;
    private readonly string path;
    private readonly string runId = Guid.NewGuid().ToString("N");
    private DeliveryOrderManager observed;
    private bool sending;
    private float nextAutoRetryAt = -1f;

    public int PendingCount => store.entries.Count;
    public bool IsSyncInFlight => sending || HasPendingForCurrentSession();
    public string SyncStatus { get; private set; } = "Sin resultados pendientes";

    public bool HasPendingForCurrentSession()
    {
        if (store == null || store.entries == null || store.entries.Count == 0) return false;
        string currentUid = bootstrap != null && bootstrap.Service != null ? bootstrap.Service.CurrentUid : null;
        return store.entries.Exists(item =>
            string.IsNullOrEmpty(item.uid) ||
            item.runId == runId ||
            (!string.IsNullOrEmpty(currentUid) && item.uid == currentUid));
    }

    public IEnumerator FlushPendingBeforeExitCoroutine(float timeoutSeconds = 3.5f)
    {
        if (observed != null)
            observed.FinalizeSceneIfNeeded();

        Save();
        PlayerPrefs.Save();

        if (bootstrap == null || bootstrap.Service == null)
            yield break;

        float deadline = Time.realtimeSinceStartup + Mathf.Max(0.5f, timeoutSeconds);
        while (!bootstrap.Service.IsReady &&
               bootstrap.Service.Status == "Conectando con Firebase" &&
               Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        if (!bootstrap.Service.IsReady)
            yield break;

        Retry();
        while ((sending || HasPendingForCurrentSession()) && Time.realtimeSinceStartup < deadline)
        {
            if (!sending && HasPendingForCurrentSession())
                Retry();
            yield return null;
        }
        Save();
    }

    public RoundResultsCoordinator(PersistenceBootstrap owner)
    {
        bootstrap = owner;
        path = Path.Combine(Application.persistentDataPath, "pending-rounds.json");
        try { store = File.Exists(path) ? JsonUtility.FromJson<PendingStore>(File.ReadAllText(path)) : new PendingStore(); }
        catch (Exception) { store = new PendingStore(); SyncStatus = "No se pudo leer la cola local"; }
        if (store == null || store.entries == null) store = new PendingStore();
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        DeliveryOrderManager.ManagerActivated += OnManagerActivated;
        ObserveCurrentScene();
    }

    public void Dispose()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        DeliveryOrderManager.ManagerActivated -= OnManagerActivated;
        UnobserveCurrent();
    }

    private void OnManagerActivated(DeliveryOrderManager manager)
    {
        if (manager != null && observed != manager)
        {
            AttachToManager(manager);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { ObserveCurrentScene(); }

    private void OnSceneUnloaded(Scene scene)
    {
        if (observed != null && observed.gameObject.scene == scene)
        {
            observed.FinalizeSceneIfNeeded();
            UnobserveCurrent();
        }
    }

    private void UnobserveCurrent()
    {
        if (observed == null) return;
        observed.RoundProgressUpdated -= OnRoundSnapshotEmitted;
        observed.RoundCompleted -= OnRoundSnapshotEmitted;
        observed = null;
    }

    private void ObserveCurrentScene()
    {
        // En Mirror, NetworkScenePostProcess mantiene los objetos con NetworkIdentity desactivados (SetActive(false))
        // en el instante de SceneManager.sceneLoaded hasta que FinishLoadScene / ObjectSpawnMessage los activa.
        // Incluimos FindObjectsInactive.Include para no perder la suscripción en Builds ni en multijugador.
        var candidate = UnityEngine.Object.FindFirstObjectByType<DeliveryOrderManager>(FindObjectsInactive.Include);
        if (candidate == observed) return;
        AttachToManager(candidate);
    }

    private void AttachToManager(DeliveryOrderManager manager)
    {
        if (observed != null && observed != manager)
        {
            observed.FinalizeSceneIfNeeded();
            UnobserveCurrent();
        }

        observed = manager;
        if (observed != null)
        {
            observed.RoundProgressUpdated -= OnRoundSnapshotEmitted;
            observed.RoundCompleted -= OnRoundSnapshotEmitted;
            observed.RoundProgressUpdated += OnRoundSnapshotEmitted;
            observed.RoundCompleted += OnRoundSnapshotEmitted;
            if (observed.CompletedResult != null)
                OnRoundSnapshotEmitted(observed.CompletedResult);
            else if (observed.LatestProgressResult != null && observed.LatestProgressResult.deliveries > 0)
                OnRoundSnapshotEmitted(observed.LatestProgressResult);
        }
    }

    private void OnRoundSnapshotEmitted(RoundSnapshot result)
    {
        if (result == null || string.IsNullOrEmpty(result.matchId) ||
            (result.sceneId != "Barrio" && result.sceneId != "ZonaIndustrial"))
            return;

        NormalizeLegacyFields(result);
        string currentPlayerName = PlayerPrefs.GetString("Reparto.PlayerName", "Repartidor").Trim();
        if (string.IsNullOrEmpty(currentPlayerName)) currentPlayerName = "Repartidor";

        var snapshotCopy = CloneSnapshot(result);
        string currentUid = bootstrap.Service != null ? bootstrap.Service.CurrentUid : null;

        int existingIndex = store.entries.FindIndex(entry =>
            entry.result != null &&
            entry.result.matchId == snapshotCopy.matchId &&
            (string.IsNullOrEmpty(entry.uid) || string.IsNullOrEmpty(currentUid) || entry.uid == currentUid));

        if (existingIndex >= 0)
        {
            var existing = store.entries[existingIndex];
            if (!IsNewerOrFinal(existing.result, snapshotCopy))
                return;

            // Si había un snapshot parcial en cola, conservar estado completado si cualquiera de los dos ya cerró la escena.
            if (existing.result.isCompleted)
                snapshotCopy.isCompleted = true;

            existing.playerName = currentPlayerName;
            if (string.IsNullOrEmpty(existing.uid) && !string.IsNullOrEmpty(currentUid))
                existing.uid = currentUid;
            existing.result = snapshotCopy;
        }
        else
        {
            store.entries.Add(new PendingEntry
            {
                uid = currentUid,
                runId = runId,
                playerName = currentPlayerName,
                result = snapshotCopy
            });
        }

        Save();
        SyncStatus = snapshotCopy.isCompleted
            ? "Guardando cierre de escena..."
            : $"Guardando entrega ({snapshotCopy.deliveries})...";
        Retry();
    }

    public void TickAutoRetry()
    {
        if (observed == null)
        {
            string activeScene = SceneManager.GetActiveScene().name;
            if (activeScene == "Barrio" || activeScene == "ZonaIndustrial")
                ObserveCurrentScene();
        }

        if (sending || nextAutoRetryAt < 0f || Time.unscaledTime < nextAutoRetryAt)
            return;
        nextAutoRetryAt = -1f;
        Retry();
    }

    public void Retry()
    {
        if (!sending && store.entries.Count > 0 && bootstrap.Service != null && bootstrap.Service.IsReady)
            bootstrap.StartCoroutine(SendPending());
    }

    private IEnumerator SendPending()
    {
        sending = true;
        string activeUid = bootstrap.Service.CurrentUid;
        foreach (var item in store.entries)
        {
            if (string.IsNullOrEmpty(item.uid) && !string.IsNullOrEmpty(activeUid))
                item.uid = activeUid;
        }
        Save();
        while (store.entries.Count > 0)
        {
            activeUid = bootstrap.Service.CurrentUid;
            int index = store.entries.FindIndex(item => item.uid == activeUid);
            if (index < 0)
            {
                SyncStatus = "Resultado pendiente: requiere la sesión original";
                break;
            }
            var entry = store.entries[index];
            NormalizeLegacyFields(entry.result);
            var sentSnapshot = CloneSnapshot(entry.result);
            string displayName = !string.IsNullOrWhiteSpace(entry.playerName)
                ? entry.playerName
                : PlayerPrefs.GetString("Reparto.PlayerName", "Repartidor");

            Task<PlayerProfile> task = bootstrap.Service.SaveRoundResultAsync(sentSnapshot, displayName);
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted || task.IsCanceled)
            {
                string errMsg = task.Exception != null ? task.Exception.GetBaseException().Message : "operación cancelada";
                SyncStatus = "Error al guardar en Firebase: " + errMsg;
                Debug.LogError($"[FirebasePersistence] Falló guardado de matchId='{sentSnapshot.matchId}' ({sentSnapshot.sceneId}, entregas={sentSnapshot.deliveries}, score={sentSnapshot.score}, completed={sentSnapshot.isCompleted}): {task.Exception}");
                nextAutoRetryAt = Time.unscaledTime + 5f;
                break;
            }

            Task flushTask = bootstrap.Service.WaitForServerSyncAsync();
            while (!flushTask.IsCompleted) yield return null;

            bootstrap.SetProfile(task.Result);
            Debug.Log($"[FirebasePersistence] Guardado OK matchId='{sentSnapshot.matchId}' ({sentSnapshot.sceneId}) -> entregas={sentSnapshot.deliveries}, pts={sentSnapshot.score}, completed={sentSnapshot.isCompleted}, uid='{activeUid}'.");

            // Re-localizar la entrada actual: si durante el await llegó una nueva entrega o el fin de escena,
            // conservamos la entrada actualizada para enviarla en la siguiente iteración del bucle.
            int currentIndex = store.entries.FindIndex(item =>
                item.uid == activeUid &&
                item.result != null &&
                item.result.matchId == sentSnapshot.matchId);

            if (currentIndex >= 0)
            {
                var currentInQueue = store.entries[currentIndex].result;
                bool changedWhileSending = currentInQueue.deliveries > sentSnapshot.deliveries ||
                                           currentInQueue.score > sentSnapshot.score ||
                                           (currentInQueue.isCompleted && !sentSnapshot.isCompleted);
                if (!changedWhileSending)
                {
                    store.entries.RemoveAt(currentIndex);
                }
            }

            Save();
            SyncStatus = sentSnapshot.isCompleted
                ? "Escena guardada en Firebase"
                : $"Entrega {sentSnapshot.deliveries} guardada";
        }
        sending = false;
    }

    private static bool IsNewerOrFinal(RoundSnapshot previous, RoundSnapshot candidate)
    {
        if (previous == null) return true;
        if (candidate.isCompleted && !previous.isCompleted) return true;
        if (candidate.deliveries > previous.deliveries) return true;
        if (candidate.deliveries == previous.deliveries && candidate.score > previous.score) return true;
        return false;
    }

    private static RoundSnapshot CloneSnapshot(RoundSnapshot source)
    {
        return new RoundSnapshot(
            source.matchId,
            source.sceneId,
            source.score,
            source.baseScore,
            source.timeBonusScore,
            source.deliveries,
            source.averageDeliverySeconds,
            source.fastestDeliverySeconds,
            source.teamSize,
            source.finishedAt,
            source.isCompleted);
    }

    private static void NormalizeLegacyFields(RoundSnapshot result)
    {
        if (result == null) return;
        if (result.baseScore == 0 && result.timeBonusScore == 0 && result.score > 0)
            result.baseScore = result.score;
    }

    private void Save()
    {
        try { File.WriteAllText(path, JsonUtility.ToJson(store)); }
        catch (Exception) { SyncStatus = "No se pudo guardar la cola local"; }
    }
}
