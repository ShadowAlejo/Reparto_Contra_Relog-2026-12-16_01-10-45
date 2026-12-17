using UnityEngine;
using UnityEngine.SceneManagement;
#if MIRROR_PRESENT
using Mirror;
#endif

/// <summary>Al terminar una ronda, muestra el resultado y carga el siguiente escenario.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(DeliveryOrderManager))]
public sealed class ScenarioAutoAdvance : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "ZonaIndustrial";
    [SerializeField, Min(0f)] private float transitionDelaySeconds = 7f;

    private DeliveryOrderManager orderManager;
    private float finishTime = -1f;
    private bool transitionRequested;

    private void Awake()
    {
        orderManager = GetComponent<DeliveryOrderManager>();
    }

    private void Update()
    {
        if (transitionRequested || orderManager == null || !orderManager.RoundFinished) return;
        if (finishTime < 0f) finishTime = Time.unscaledTime;
        if (Time.unscaledTime - finishTime < transitionDelaySeconds) return;

        if (string.IsNullOrWhiteSpace(nextSceneName) ||
            nextSceneName == SceneManager.GetActiveScene().name ||
            !Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("No se puede cargar el siguiente escenario: " + nextSceneName);
            transitionRequested = true;
            return;
        }

        orderManager.FinalizeSceneIfNeeded();

#if MIRROR_PRESENT
        // En red, el Host cambia la escena para todos. Los clientes esperan ese cambio.
        if (NetworkServer.active && NetworkManager.singleton != null)
        {
            transitionRequested = true;
            NetworkManager.singleton.ServerChangeScene(nextSceneName);
            return;
        }
        if (NetworkClient.active) return;
#endif
        transitionRequested = true;
        SceneManager.LoadScene(nextSceneName);
    }

    private void OnGUI()
    {
        if (finishTime < 0f || transitionRequested || GameplayExitController.IsMenuOpen) return;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, transitionDelaySeconds - (Time.unscaledTime - finishTime)));
        string label = "SIGUIENTE: ZONA INDUSTRIAL EN " + seconds + " s";
        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(13, Mathf.RoundToInt(Screen.height * .018f)),
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Box(new Rect(Screen.width * .5f - 190f, Screen.height * .5f + 136f, 380f, 38f), label, style);
    }
}
