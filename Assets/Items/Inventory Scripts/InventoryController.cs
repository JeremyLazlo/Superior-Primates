
using System;
using System.Linq;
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
        return Collect(new ItemInstance { def = itemDefinition }) > 0;
    }

    public int Collect(ItemInstance pickup)
    {
        if (pickup?.def == null || pickup.stackQuantity <= 0)
            return 0;

        if (pickup.healAmount > 0)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
            if (player == null)
                return 0;
            if (player.Heal(pickup.healAmount))
                return 1;
        }

        int added = Inventory.AddFromPickup(pickup);
        if (added > 0)
            inventoryUI.RefreshItems();
        return added;
    }

    public bool TryUseHealth(ItemInstance item)
    {
        if (item == null || item.healAmount <= 0 || !Inventory.Items.Contains(item))
            return false;

        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player == null || !player.Heal(item.healAmount))
            return false;

        if (--item.stackQuantity == 0)
            Inventory.RemoveItem(item);
        inventoryUI.RefreshItems();
        return true;
    }

    public int TakeAmmo(ItemDefinition ammo, int amount)
    {
        if (ammo == null || amount <= 0)
            return 0;

        int taken = 0;
        for (int i = Inventory.Items.Count - 1; i >= 0 && taken < amount; i--)
        {
            ItemInstance stack = Inventory.Items[i];
            if (stack.def != ammo || stack.stackQuantity <= 0)
                continue;

            int used = Mathf.Min(amount - taken, stack.stackQuantity);
            stack.stackQuantity -= used;
            taken += used;
            if (stack.stackQuantity == 0)
                Inventory.RemoveItem(stack);
        }

        if (taken > 0 && inventoryUI != null)
            inventoryUI.RefreshItems();
        return taken;
    }

    public bool TryDropItem(ItemInstance item)
    {
        if (item?.def == null || !Inventory.Items.Contains(item))
            return false;

        PlayerInteraction player = FindAnyObjectByType<PlayerInteraction>();
        if (player == null || !player.TryGetDropPosition(out Vector3 position))
            return false;

        WorldItemPickup.SpawnDropped(item, position);
        Inventory.RemoveItem(item);

        if (item.unlocksWeapon && !Inventory.Items.Any(other =>
            other.unlocksWeapon && other.def.itemID == item.def.itemID))
        {
            WeaponLoadout loadout = FindAnyObjectByType<WeaponLoadout>();
            if (loadout != null)
                loadout.Remove(item.def);
        }

        inventoryUI.RefreshItems();
        return true;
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
