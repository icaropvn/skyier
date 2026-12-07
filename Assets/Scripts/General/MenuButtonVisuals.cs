using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

public class MenuButtonVisuals : MonoBehaviour,
    ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    public TextMeshProUGUI buttonText;

    [Header("Colors")]
    public Color normalColor = Color.white;
    public Color selectedColor = Color.black;
    [SerializeField] private Color disabledColor = new Color32(85, 85, 85, 255);

    [Header("Scale")]
    public float selectedScale = 1.05f;

    private Button button;
    private bool wasInteractable;
    private Vector3 originalScale;
    private bool mouseOver;
    private bool isSelected;

    private void Awake()
    {
        originalScale = transform.localScale;
        button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        UpdateVisuals();
    }

    private void LateUpdate()
    {
        if (IsInteractable() != wasInteractable)
            UpdateVisuals();
    }

    private bool IsInteractable()
    {
        return button == null || button.IsInteractable();
    }

    private void UpdateVisuals()
    {
        bool highlighted = isSelected || (mouseOver && Cursor.visible);

        wasInteractable = IsInteractable();
        buttonText.color = !wasInteractable
            ? disabledColor
            : (highlighted ? selectedColor : normalColor);

        transform.localScale = highlighted
            ? originalScale * selectedScale
            : originalScale;
    }

    public void OnSelect(BaseEventData eventData)
    {
        isSelected = true;
        var sfx = SFXManager.Instance;
        if (sfx != null)
            sfx.Play(sfx.menuNavigationSound);
        UpdateVisuals();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        isSelected = false;
        UpdateVisuals();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!Cursor.visible)
            return;

        mouseOver = true;
        EventSystem.current.SetSelectedGameObject(gameObject);
        UpdateVisuals();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        mouseOver = false;
        UpdateVisuals();
    }

    private void OnDisable()
    {
        mouseOver = false;
        isSelected = false;
        transform.localScale = originalScale;
        buttonText.color = normalColor;
    }

    public void PlayClickSound()
    {
        var sfx = SFXManager.Instance;
        if (sfx != null)
            sfx.Play(sfx.menuConfirmSound);
    }
}
