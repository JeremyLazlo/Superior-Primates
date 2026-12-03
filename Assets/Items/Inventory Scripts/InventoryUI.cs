
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [SerializeField] private InventoryController inventoryController;
    [SerializeField] private GameObject inventoryCellPrefab;
    [SerializeField] private GameObject inventoryItemPrefab;
    [SerializeField] private Transform gridTransform;
    [SerializeField] private Transform itemsTransform;
    [SerializeField] private float cellSize = 64f;

    private Inventory inventory;
    private Vector2Int displayedSize;

    private readonly Dictionary<ItemInstance, InventoryItemUI> itemUIs =
        new Dictionary<ItemInstance, InventoryItemUI>();

    private ItemInstance itemBeingDragged;

    public float CellSize => cellSize;

    private void OnEnable()
    {
        RefreshItems();
        FitGridToCanvas();
    }

    private void OnRectTransformDimensionsChange()
    {
        FitGridToCanvas();
    }

    private void FitGridToCanvas()
    {
        RectTransform grid = (RectTransform)transform;
        if (grid.parent is not RectTransform canvas || grid.rect.width <= 0f || grid.rect.height <= 0f)
            return;

        // Scale items and cells together so dragging still uses the same local coordinates.
        float fit = Mathf.Min(canvas.rect.width / grid.rect.width, canvas.rect.height / grid.rect.height);
        float scale = Mathf.Min(1f, fit * 0.95f);
        grid.localScale = new Vector3(scale, scale, 1f);
    }

    private void RefreshGrid()
    {
        Vector2Int size = new Vector2Int(inventory.Width, inventory.Height);
        if (displayedSize == size)
            return;

        GridLayoutGroup layout = gridTransform.GetComponent<GridLayoutGroup>();
        layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        layout.constraintCount = size.x;
        layout.cellSize = new Vector2(cellSize, cellSize);
        ((RectTransform)transform).sizeDelta = new Vector2(size.x * cellSize, size.y * cellSize);

        // Adding a column changes the row boundaries of the existing cells.
        for (int index = 0; index < size.x * size.y; index++)
        {
            GameObject cell = index < gridTransform.childCount
                ? gridTransform.GetChild(index).gameObject
                : Instantiate(inventoryCellPrefab, gridTransform);
            cell.GetComponent<InventoryCellUI>().Initialize(new Vector2Int(index % size.x, index / size.x));
        }
        displayedSize = size;
    }

    public void RefreshItems()
    {
        if (inventoryController == null)
        {
            Debug.LogError("InventoryUI is missing InventoryController.", this);
            return;
        }

        inventory = inventoryController.Inventory;
        RefreshGrid();

        foreach (ItemInstance item in inventory.Items)
        {
            if (itemUIs.TryGetValue(item, out InventoryItemUI existingUI))
            {
                existingUI.RefreshVisual(cellSize);
                continue;
            }

            GameObject itemObject = Instantiate(
                inventoryItemPrefab,
                itemsTransform
            );

            InventoryItemUI itemUI =
                itemObject.GetComponent<InventoryItemUI>();

            if (itemUI == null)
            {

                Destroy(itemObject);
                continue;
            }

            itemUI.Initialize(item, this);
            itemUI.RefreshVisual(cellSize);

            itemUIs.Add(item, itemUI);
        }

        List<ItemInstance> removedItems = new List<ItemInstance>();

        foreach (KeyValuePair<ItemInstance, InventoryItemUI> entry in itemUIs)
        {
            if (!inventory.Items.Contains(entry.Key))
            {
                Destroy(entry.Value.gameObject);
                removedItems.Add(entry.Key);
            }
        }

        foreach (ItemInstance item in removedItems)
        {
            itemUIs.Remove(item);
        }
    }

    public Vector2Int GetGridPosition(Vector2 anchoredPosition)
    {
        int x = Mathf.RoundToInt(anchoredPosition.x / cellSize);
        int y = Mathf.RoundToInt(-anchoredPosition.y / cellSize);

        return new Vector2Int(x, y);
    }

    public bool CanPlaceAt(ItemInstance item, Vector2Int position)
    {
        if (inventory == null || item == null)
            return false;

        bool canPlace = inventory.CanPlace(item, position, item);


        return canPlace;
    }

    public bool TryMoveItem(ItemInstance item, Vector2Int position)
    {
        if (inventory == null || item == null)
            return false;

        bool success = inventory.MoveItem(item, position);

        if (success)
            RefreshItems();

        return success;
    }

    public void BeginItemDrag(ItemInstance item)
    {
        itemBeingDragged = item;
    }

    public void EndItemDrag(ItemInstance item)
    {
        if (itemBeingDragged == item)
            itemBeingDragged = null;
    }

    public void RotateDraggedItem()
    {
        if (inventory == null || itemBeingDragged == null)
            return;

        bool success = inventory.RotateItem(itemBeingDragged);

        if (success)
        {
            if (itemUIs.TryGetValue(
                itemBeingDragged,
                out InventoryItemUI itemUI))
            {
                itemUI.RefreshSize(cellSize);
            }
        }
    }
}
