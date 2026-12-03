
using System;
using UnityEngine;

public class InventoryController : MonoBehaviour
{
    [SerializeField, Min(1)] private int width = 3;
    [SerializeField, Min(1)] private int height = 2;
    [SerializeField] private InventoryUI inventoryUI;

    private Inventory inventory;

    public Inventory Inventory => inventory ??= new Inventory(width, height);

    public void ExpandGrid()
    {
        Inventory.ExpandGrid();
        inventoryUI.RefreshItems();
    }

    public bool TryAddItem(ItemDefinition itemDefinition)
    {
        if (itemDefinition == null)
        {
            Debug.LogWarning("Cannot add item: ItemDefinition is missing.");
            return false;
        }

        ItemInstance newItem = new ItemInstance
        {
            def = itemDefinition,
            inventoryRotation = Rotation.Rotation0,
            stackQuantity = 1
        };

        bool success = Inventory.AddItem(newItem);

        if (success)
        {
            Debug.Log($"Added {itemDefinition.itemName} to inventory.");
            inventoryUI.RefreshItems();
        }
        else
        {
            Debug.Log($"Inventory is full. Could not add {itemDefinition.itemName}.");
        }

        return success;
    }

    //Deletes key in inventory when using to unlock door
    public void UseKey(ItemInstance item)
    {
        if(item != null && item.def.itemName == "Key")
        {
            Inventory.RemoveItem(item);
            inventoryUI.RefreshItems();
        }
    }

    //Returns true if item with name 'name' is found in inventory
    public ItemInstance FindItem(String name)
    {
        return Inventory.HasItem(name);
    }
}
