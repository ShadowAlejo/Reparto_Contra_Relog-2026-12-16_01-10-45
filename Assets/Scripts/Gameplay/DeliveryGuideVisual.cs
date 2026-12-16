using UnityEngine;

/// <summary>Baliza de mundo para cajas y destino activo. Solo contiene presentación.</summary>
public sealed class DeliveryGuideVisual : MonoBehaviour
{
    private LineRenderer ring;
    private LineRenderer beam;
    private TextMesh caption;
    private Color tint;
    private Vector3 anchor;

    public void Configure(string title, Color color, Vector3 worldAnchor)
    {
        tint = color;
        anchor = worldAnchor;
        if (ring == null) ring = CreateLine("Anillo", 0.09f);
        if (beam == null) beam = CreateLine("Haz", 0.045f);
        if (caption == null)
        {
            var textObject = new GameObject("Etiqueta");
            textObject.transform.SetParent(transform, false);
            caption = textObject.AddComponent<TextMesh>();
            caption.anchor = TextAnchor.MiddleCenter;
            caption.alignment = TextAlignment.Center;
            caption.fontSize = 64;
            caption.characterSize = 0.028f;
        }
        caption.text = title;
        caption.color = color;
        ring.startColor = ring.endColor = color;
        beam.startColor = beam.endColor = color;
    }

    private LineRenderer CreateLine(string title, float width)
    {
        var child = new GameObject(title);
        child.transform.SetParent(transform, false);
        var line = child.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.numCapVertices = 3;
        var shader = Shader.Find("Sprites/Default");
        if (shader != null) line.material = new Material(shader);
        return line;
    }

    private void LateUpdate()
    {
        if (ring == null || caption == null) return;
        float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.07f;
        const int segments = 32;
        ring.positionCount = segments + 1;
        for (int i = 0; i <= segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            ring.SetPosition(i, anchor + new Vector3(Mathf.Cos(angle) * 0.85f * pulse, 0.12f, Mathf.Sin(angle) * 0.85f * pulse));
        }
        beam.positionCount = 2;
        beam.SetPosition(0, anchor + Vector3.up * 0.12f);
        beam.SetPosition(1, anchor + Vector3.up * 2.6f);
        caption.transform.position = anchor + Vector3.up * (2.8f + Mathf.Sin(Time.time * 2f) * 0.1f);
        var camera = Camera.main;
        if (camera != null) caption.transform.rotation = Quaternion.LookRotation(caption.transform.position - camera.transform.position);
    }

    private void OnDestroy()
    {
        if (ring != null && ring.material != null) Destroy(ring.material);
        if (beam != null && beam.material != null) Destroy(beam.material);
    }
}
