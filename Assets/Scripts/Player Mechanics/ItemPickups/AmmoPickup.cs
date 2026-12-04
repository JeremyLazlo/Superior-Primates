using UnityEngine;

public class AmmoPickup : WorldItemPickup
{
    [SerializeField, Min(1)] private int amount = 6;

    protected override ItemInstance CreateContents()
    {
        ItemInstance item = base.CreateContents();
        item.stackQuantity = amount;
        return item;
    }
}
