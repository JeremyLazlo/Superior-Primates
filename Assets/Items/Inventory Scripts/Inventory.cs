
using UnityEngine;
using System.Collections.Generic;
using System;

public class Inventory
{
    private readonly List<ItemInstance> items = new List<ItemInstance>();
    public IReadOnlyList<ItemInstance> Items => items;

    private ItemInstance[,] grid;

    public int Width => grid.GetLength(0);
    public int Height => grid.GetLength(1);

    public Inventory(int width, int height)
    {
        grid = new ItemInstance[width, height];
    }

    public void ExpandGrid()
    {
        grid = new ItemInstance[Width + 1, Height + 1];
        foreach (ItemInstance item in items)
            WriteCells(item);
    }

    public ItemInstance GetPos(Vector2Int position)
    {
        if (!IsInsideGrid(position))
            return null;

        return grid[position.x, position.y];
    }

    private bool IsInsideGrid(Vector2Int position)
    {
        return position.x >= 0 && position.x < Width &&
               position.y >= 0 && position.y < Height;
    }

    public bool CanPlace(
        ItemInstance item,
        Vector2Int position,
        ItemInstance ignoreItem = null,
        Rotation? rotation = null)
    {
        if (item == null || item.def == null)
            return false;

        Vector2Int size = item.GetRotatedSize(rotation ?? item.inventoryRotation);

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int cell = position + new Vector2Int(x, y);

                if (!IsInsideGrid(cell))
                    return false;

                ItemInstance occupant = grid[cell.x, cell.y];

                if (occupant != null && occupant != ignoreItem)
                    return false;
            }
        }

        return true;
    }

    public bool PlaceItem(ItemInstance item, Vector2Int position)
    {
        if (item == null || items.Contains(item))
            return false;

        if (!CanPlace(item, position))
            return false;

        item.inventoryPosition = position;

        WriteCells(item);
        items.Add(item);

        return true;
    }

    public bool AddItem(ItemInstance item)
    {
        if (item == null || item.def == null || items.Contains(item))
            return false;

        if (TryFit(item))
            return true;

        // A dropped weapon may only fit sideways when picked back up.
        if (item.def.itemSize.x == item.def.itemSize.y)
            return false;

        Rotation original = item.inventoryRotation;
        item.inventoryRotation = ItemInstance.NextRotation(original);
        if (TryFit(item))
            return true;

        item.inventoryRotation = original;
        return false;
    }

    private bool TryFit(ItemInstance item)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Vector2Int position = new Vector2Int(x, y);

                if (PlaceItem(item, position))
                    return true;
            }
        }

        return false;
    }

    // Keep the pickup separate from inventory stacks so a partial pickup can stay in the world.
    public int AddFromPickup(ItemInstance pickup)
    {
        int remaining = pickup.stackQuantity;
        int limit = Mathf.Max(1, pickup.def.itemStack);
        foreach (ItemInstance stack in items)
        {
            if (stack.def != pickup.def || stack.healAmount != pickup.healAmount ||
                stack.unlocksWeapon != pickup.unlocksWeapon || stack.stackQuantity >= limit)
                continue;

            int added = Mathf.Min(remaining, limit - stack.stackQuantity);
            stack.stackQuantity += added;
            remaining -= added;
            if (remaining == 0)
                break;
        }

        while (remaining > 0)
        {
            int added = Mathf.Min(remaining, limit);
            if (!AddItem(pickup.CopyStack(added)))
                break;
            remaining -= added;
        }

        return pickup.stackQuantity - remaining;
    }

    private void WriteCells(ItemInstance item)
    {
        Vector2Int size = item.GetRotatedSize();

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector2Int cell =
                    item.inventoryPosition + new Vector2Int(x, y);

                grid[cell.x, cell.y] = item;
            }
        }
    }

    private void ClearCells(ItemInstance item)
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                if (grid[x, y] == item)
                    grid[x, y] = null;
            }
        }
    }

    public void RemoveItem(ItemInstance item)
    {
        if (item == null)
            return;

        ClearCells(item);
        items.Remove(item);
    }

    public bool MoveItem(ItemInstance item, Vector2Int newPosition, Rotation? rotation = null)
    {
        if (item == null || !items.Contains(item))
            return false;

        if (!CanPlace(item, newPosition, item, rotation))
            return false;

        ClearCells(item);

        item.inventoryPosition = newPosition;
        item.inventoryRotation = rotation ?? item.inventoryRotation;
        WriteCells(item);

        return true;
    }

    public bool RotateItem(ItemInstance item)
    {
        if (item == null || !items.Contains(item))
            return false;

        Rotation next = ItemInstance.NextRotation(item.inventoryRotation);
        // Prefer the current corner. Near an edge, shift just enough to fit.
        Vector2Int best = item.inventoryPosition;
        int bestDistance = int.MaxValue;
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                Vector2Int position = new Vector2Int(x, y);
                int distance = (position - item.inventoryPosition).sqrMagnitude;
                if (distance < bestDistance && CanPlace(item, position, item, next))
                {
                    best = position;
                    bestDistance = distance;
                }
            }
        }
        return bestDistance != int.MaxValue && MoveItem(item, best, next);
    }

    public ItemInstance HasItem(String name)
    {
        foreach(ItemInstance i in items)
        {
            if(i.def.itemName.Equals(name))
            {
                return i;
            }
        }
        return null;
    }
}
