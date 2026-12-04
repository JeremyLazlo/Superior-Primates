using UnityEngine;

public class HealthPickup : WorldItemPickup
{
    [SerializeField, Min(1)] private int healAmount = 25;

    protected override ItemInstance CreateContents()
    {
        ItemInstance item = base.CreateContents();
        item.healAmount = healAmount;
        return item;
    }
}
