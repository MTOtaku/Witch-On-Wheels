using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/*
Feedback Visual para Hover/Seleção: muda os sprites e escala o botão.
Versão Canvas (UI). Não interfere com outros códigos.
Para adicionar mais efeitos (cor, som, rotação...), colocar dentro de ApplyInstant() e Update()
*/
public class ButtonHoverFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler
{
    [Header("Mudar Sprite")]
    [Tooltip("A Image que mostra o ícone")]
    [SerializeField] private Image iconImage;
    [Tooltip("A sprite sem estar hovering ou selecionada")]
    [SerializeField] private Sprite normalSprite;
    [Tooltip("A sprite durante o hovering")]
    [SerializeField] private Sprite hoverSprite;

    [Header("Escala")]
    [Tooltip("O que é para ser escalonado")]
    [SerializeField] private RectTransform scaleTarget;
    [SerializeField] private float hoverScaleMultiplier = 1.05f;
    [SerializeField] private float scaleSpeed = 12f;

    [Header("Área clicável (botões irregulares)")]
    [Tooltip("Pixels com alpha abaixo disso ignoram o mouse. 0 = desativado, 0.1 = ignora o transparente")]
    [Range(0f, 1f)]
    [SerializeField] private float alphaHitThreshold = 0.1f;

    private Vector3 baseScale;
    private bool hovered;
    private bool selected;

    private bool IsHighlighted => hovered || selected;

    private void Awake()
    {
        if (iconImage == null) iconImage = GetComponent<Image>();
        if (scaleTarget == null) scaleTarget = transform as RectTransform;
        baseScale = scaleTarget.localScale;

        if (iconImage != null)
        {
            // Substitui o PolygonCollider2D: só detecta o mouse onde a sprite é opaca
            iconImage.alphaHitTestMinimumThreshold = alphaHitThreshold;

            if (normalSprite == null) normalSprite = iconImage.sprite;
        }
        if (hoverSprite == null) hoverSprite = normalSprite;
    }

    private void OnEnable() => ApplyInstant();

    private void OnDisable()
    {
        hovered = false;
        selected = false;
        ApplyInstant();
    }

    private void Update()
    {
        Vector3 target = IsHighlighted ? baseScale * hoverScaleMultiplier : baseScale;
        scaleTarget.localScale = Vector3.Lerp(scaleTarget.localScale, target, scaleSpeed * Time.unscaledDeltaTime);
    }

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; RefreshSprite(); }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; RefreshSprite(); }

    public void OnSelect(BaseEventData eventData) => SetSelected(true);
    public void OnDeselect(BaseEventData eventData) => SetSelected(false);

    public void SetSelected(bool value) { selected = value; RefreshSprite(); }

    private void RefreshSprite()
    {
        if (iconImage == null) return;
        iconImage.sprite = IsHighlighted ? hoverSprite : normalSprite;
    }

    private void ApplyInstant()
    {
        RefreshSprite();
        if (scaleTarget != null)
            scaleTarget.localScale = IsHighlighted ? baseScale * hoverScaleMultiplier : baseScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (EventSystem.current != null &&
            EventSystem.current.currentSelectedGameObject == gameObject)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }
}
