using System;
using UnityEngine;

/// <summary>
/// Identificador de los 4 repartidores jugables definidos en Personajes_Jugables.md.
/// Todos comparten exactamente las mismas capacidades jugables.
/// </summary>
public enum PlayableCourierId
{
    Luna = 0,
    Mateo = 1,
    Sara = 2,
    Bruno = 3
}

/// <summary>
/// Metadatos visuales y de accesibilidad de un personaje jugable (nombre, rol, color y símbolo).
/// Se adjunta a cada prefab jugable para selección, marcadores de jugador e interfaz.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayableCharacterProfile : MonoBehaviour
{
    [Header("Identidad del Repartidor")]
    public PlayableCourierId courierId = PlayableCourierId.Luna;
    public string displayName = "Luna";
    public string roleTitle = "La organizadora";
    [TextArea(2, 3)]
    public string personalityTagline = "Atenta y práctica: mantiene la ruta y los pedidos bajo control.";
    public string playerSymbol = "clipboard";
    public Color primaryColor = new Color(0.12f, 0.71f, 0.68f, 1f);
    public Color secondaryColor = new Color(0.93f, 0.88f, 0.62f, 1f);

    [Header("Referencias Visuales")]
    public Transform cameraFollowPivot;
    public Transform overheadBadgeAnchor;

    private void Reset()
    {
        EnsureAnchors();
    }

    public void EnsureAnchors()
    {
        if (cameraFollowPivot == null)
        {
            Transform existingPivot = transform.Find("CameraFollowPivot");
            if (existingPivot == null)
            {
                var go = new GameObject("CameraFollowPivot");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 1.38f, 0f);
                existingPivot = go.transform;
            }
            cameraFollowPivot = existingPivot;
        }

        if (overheadBadgeAnchor == null)
        {
            Transform existingBadge = transform.Find("OverheadBadgeAnchor");
            if (existingBadge == null)
            {
                var go = new GameObject("OverheadBadgeAnchor");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
                existingBadge = go.transform;
            }
            overheadBadgeAnchor = existingBadge;
        }
    }
}
