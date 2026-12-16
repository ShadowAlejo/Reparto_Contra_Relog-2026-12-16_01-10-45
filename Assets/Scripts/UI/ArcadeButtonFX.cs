using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Micro-interacción táctil estilo Arcade para botones con sprites personalizados.
/// </summary>
[DisallowMultipleComponent]
public sealed class ArcadeButtonFX : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler,
    ISelectHandler, IDeselectHandler
{
    [SerializeField] private float hoverScale = 1.045f;
    [SerializeField] private float pressScale = 0.955f;
    [SerializeField] private float transitionSpeed = 14f;

    private Button button;
    private Image targetImage;
    private Vector3 baseScale = Vector3.one;
    private bool isHovered;
    private bool isPressed;
    private bool isSelected;

    private void Awake()
    {
        button = GetComponent<Button>();
        targetImage = GetComponent<Image>();
        baseScale = transform.localScale;
        if (baseScale.sqrMagnitude < 0.001f)
            baseScale = Vector3.one;
    }

    private bool lastInteractable = true;

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;
        isSelected = false;
        transform.localScale = baseScale;
        lastInteractable = button == null || button.interactable;
        if (targetImage != null)
        {
            targetImage.color = lastInteractable
                ? new Color(0.97f, 0.97f, 0.98f, 1f)
                : new Color(0.55f, 0.55f, 0.58f, 0.72f);
        }
    }

    private void Update()
    {
        bool interactable = button == null || button.interactable;
        float mult = 1f;

        if (interactable)
        {
            if (isPressed) mult = pressScale;
            else if (isHovered || isSelected) mult = hoverScale;
        }

        Vector3 desired = baseScale * mult;
        transform.localScale = Vector3.Lerp(transform.localScale, desired, Time.unscaledDeltaTime * transitionSpeed);

        if (targetImage != null)
        {
            Color targetColor = !interactable
                ? new Color(0.55f, 0.55f, 0.58f, 0.72f)
                : (isHovered || isSelected ? Color.white : new Color(0.97f, 0.97f, 0.98f, 1f));

            if (interactable != lastInteractable)
            {
                targetImage.color = targetColor;
                lastInteractable = interactable;
            }
            else
            {
                targetImage.color = Color.Lerp(targetImage.color, targetColor, Time.unscaledDeltaTime * transitionSpeed);
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData) => isPressed = true;

    public void OnPointerUp(PointerEventData eventData) => isPressed = false;

    public void OnSelect(BaseEventData eventData) => isSelected = true;

    public void OnDeselect(BaseEventData eventData) => isSelected = false;
}
