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

    public int PendingCount => store.entries.Count;
    public string SyncStatus { get; private set; } = "Sin resultados pendientes";

    public RoundResultsCoordinator(PersistenceBootstrap owner)
    {
        bootstrap = owner;
        path = Path.Combine(Application.persistentDataPath, "pending-rounds.json");
        try { store = File.Exists(path) ? JsonUtility.FromJson<PendingStore>(File.ReadAllText(path)) : new PendingStore(); }
        catch (Exception) { store = new PendingStore(); SyncStatus = "No se pudo leer la cola local"; }
        if (store == null || store.entries == null) store = new PendingStore();
        SceneManager.sceneLoaded += OnSceneLoaded;
        ObserveCurrentScene();
    }

    public void Dispose()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (observed != null) observed.RoundCompleted -= OnRoundCompleted;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { ObserveCurrentScene(); }

    private void ObserveCurrentScene()
    {
        if (observed != null) observed.RoundCompleted -= OnRoundCompleted;
        observed = UnityEngine.Object.FindFirstObjectByType<DeliveryOrderManager>();
        if (observed != null)
        {
            observed.RoundCompleted += OnRoundCompleted;
            if (observed.CompletedResult != null) OnRoundCompleted(observed.CompletedResult);
        }
    }

    private void OnRoundCompleted(RoundSnapshot result)
    {
        if (result == null || (result.sceneId != "Barrio" && result.sceneId != "ZonaIndustrial")) return;
        if (store.entries.Exists(entry => entry.result != null && entry.result.matchId == result.matchId)) return;

        NormalizeLegacyFields(result);
        string currentPlayerName = PlayerPrefs.GetString("Reparto.PlayerName", "Repartidor").Trim();
        if (string.IsNullOrEmpty(currentPlayerName)) currentPlayerName = "Repartidor";

        store.entries.Add(new PendingEntry
        {
            uid = bootstrap.Service != null ? bootstrap.Service.CurrentUid : null,
            runId = runId,
            playerName = currentPlayerName,
            result = result
        });
        Save();
        SyncStatus = "Resultado pendiente de sincronizar";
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
        foreach (var item in store.entries)
            if (string.IsNullOrEmpty(item.uid) && item.runId == runId) item.uid = bootstrap.Service.CurrentUid;
        Save();
        while (store.entries.Count > 0)
        {
            int index = store.entries.FindIndex(item => item.uid == bootstrap.Service.CurrentUid);
            if (index < 0)
            {
                SyncStatus = "Resultado pendiente: requiere la sesión original";
                break;
            }
            var entry = store.entries[index];
            NormalizeLegacyFields(entry.result);
            string displayName = !string.IsNullOrWhiteSpace(entry.playerName)
                ? entry.playerName
                : PlayerPrefs.GetString("Reparto.PlayerName", "Repartidor");

            Task<PlayerProfile> task = bootstrap.Service.SaveRoundResultAsync(entry.result, displayName);
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted || task.IsCanceled)
            {
                SyncStatus = "Resultado pendiente de sincronizar: " +
                    (task.Exception != null ? task.Exception.GetBaseException().Message : "operación cancelada");
                break;
            }
            bootstrap.SetProfile(task.Result);
            store.entries.RemoveAt(index);
            Save();
            SyncStatus = "Récord sincronizado";
        }
        sending = false;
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
