using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InventoryItemUI : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public ItemInstance Item { get; private set; }

    private InventoryUI inventoryUI;
    private RectTransform itemRect;
    private Image image;

    // The grid still owns the original cells until the player releases a valid preview.
    private bool isDragging;
    private Rotation previewRotation;
    private Vector2 pointer;
    private Vector2 grabOffset;
    private Vector2Int previewPosition;

    public void Initialize(ItemInstance item, InventoryUI ui)
    {
        Item = item;
        inventoryUI = ui;
        itemRect = (RectTransform)transform;
        image = GetComponentInChildren<Image>(true);
        image.sprite = item.def.itemIcon;
        image.raycastTarget = true;
    }

    public void OnPointerEnter(PointerEventData eventData) => inventoryUI.SetHovered(this, true);
    public void OnPointerExit(PointerEventData eventData) => inventoryUI.SetHovered(this, false);

    public void OnPointerClick(PointerEventData eventData)
    {
        // Unity can send a click when a drag ends over the same item.
        if (eventData.dragging)
            return;

        if (eventData.button == PointerEventData.InputButton.Left ||
            eventData.button == PointerEventData.InputButton.Right)
            inventoryUI.TryUseHealth(Item);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left ||
            !TryLocalPoint(eventData.pressPosition, eventData, out Vector2 press))
            return;

        isDragging = true;
        inventoryUI.BeginItemDrag(this);
        previewRotation = Item.inventoryRotation;
        grabOffset = press - itemRect.anchoredPosition;
        itemRect.SetAsLastSibling();
        OnDrag(eventData);
    }

    private bool TryLocalPoint(Vector2 screenPoint, PointerEventData eventData, out Vector2 local)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)itemRect.parent, screenPoint, eventData.pressEventCamera, out local);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging && TryLocalPoint(eventData.position, eventData, out pointer))
            ShowPreview();
    }

    public void RotatePreview()
    {
        // Rotate around the point held by the mouse. Local Y runs upward from the top left.
        float height = Item.GetRotatedSize(previewRotation).y * inventoryUI.CellSize;
        grabOffset = new Vector2(height + grabOffset.y, -grabOffset.x);
        previewRotation = ItemInstance.NextRotation(previewRotation);
        ShowPreview();
    }

    private void ShowPreview()
    {
        previewPosition = inventoryUI.GetGridPosition(pointer - grabOffset);
        bool fits = inventoryUI.Inventory.CanPlace(Item, previewPosition, Item, previewRotation);
        Draw(previewPosition, previewRotation, inventoryUI.CellSize, fits);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging || eventData.button != PointerEventData.InputButton.Left)
            return;

        OnDrag(eventData);
        isDragging = false;
        inventoryUI.EndItemDrag(this);
        inventoryUI.Inventory.MoveItem(Item, previewPosition, previewRotation);
        RefreshVisual(inventoryUI.CellSize);
    }

    private void OnDisable()
    {
        if (!isDragging)
            return;

        isDragging = false;
        inventoryUI.EndItemDrag(this);
    }

    public void RefreshVisual(float cellSize)
    {
        Draw(Item.inventoryPosition, Item.inventoryRotation, cellSize, true);
    }

    private void Draw(Vector2Int position, Rotation rotation, float cellSize, bool fits)
    {
        itemRect.sizeDelta = (Vector2)Item.GetRotatedSize(rotation) * cellSize;
        itemRect.anchoredPosition = new Vector2(position.x, -position.y) * cellSize;

        RectTransform icon = image.rectTransform;
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = Vector2.zero;
        icon.sizeDelta = (Vector2)Item.def.itemSize * cellSize;
        icon.localRotation = Quaternion.Euler(0f, 0f, -(int)rotation * 90f);
        image.color = fits ? Color.white : new Color(1f, 0.35f, 0.35f, 0.8f);
    }
}
