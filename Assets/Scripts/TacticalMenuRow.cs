using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class TacticalMenuRow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    [SerializeField] CanvasGroup focus;
    [SerializeField] RectTransform direction;
    [SerializeField] TMP_Text label;
    [SerializeField] Color restingText = new Color32(213, 214, 194, 255);
    [SerializeField] Color focusedText = new Color32(250, 240, 212, 255);

    private bool hovered;
    private bool selected;
    private float amount;
    private Vector2 arrowRest;

    private Button button;

    private void Awake()
    {
        arrowRest = direction.anchoredPosition;
        button = GetComponent<Button>();
    }

    private void OnDisable()
    {
        hovered = false;
        selected = false;
    }

    private void Update()
    {
        amount = Mathf.MoveTowards(amount, button.IsInteractable() && (hovered || selected) ? 1f : 0f, Time.unscaledDeltaTime / .16f);
        float eased = Mathf.SmoothStep(0f, 1f, amount);
        focus.alpha = eased;
        direction.anchoredPosition = arrowRest + Vector2.right * (7f * eased);
        label.color = button.IsInteractable()
            ? Color.Lerp(restingText, focusedText, eased)
            : new Color(restingText.r, restingText.g, restingText.b, .42f);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        button.Select();
    }

    public void OnPointerExit(PointerEventData eventData) => hovered = false;
    public void OnSelect(BaseEventData eventData) => selected = true;
    public void OnDeselect(BaseEventData eventData) => selected = false;
}
