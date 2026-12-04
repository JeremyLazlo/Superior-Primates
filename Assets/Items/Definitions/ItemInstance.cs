using UnityEngine;

public enum Rotation
{
    Rotation0,
    Rotation90,
    Rotation180,
    Rotation270
}



public class ItemInstance
{
    public ItemDefinition def;
    public Rotation inventoryRotation;
    public Vector2Int inventoryPosition;
    public int stackQuantity = 1;
    public int healAmount;
    public bool unlocksWeapon;

    public static Rotation NextRotation(Rotation rotation)
    {
        return (Rotation)(((int)rotation + 1) % 4);
    }

    public Vector2Int GetRotatedSize() => GetRotatedSize(inventoryRotation);

    public Vector2Int GetRotatedSize(Rotation rotation)
    {
        return rotation == Rotation.Rotation90 || rotation == Rotation.Rotation270
            ? new Vector2Int(def.itemSize.y, def.itemSize.x)
            : def.itemSize;
    }

    public ItemInstance CopyStack(int quantity)
    {
        ItemInstance copy = (ItemInstance)MemberwiseClone();
        copy.stackQuantity = quantity;
        return copy;
    }
}
