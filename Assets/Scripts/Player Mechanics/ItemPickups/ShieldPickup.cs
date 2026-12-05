using UnityEngine;

public class ShieldPickup : WorldItemPickup
{
    [SerializeField, Min(1)] private int slotsRestored = 1;
    private PlayerHealth playerHealth;

    private PlayerHealth Player
    {
        get
        {
            if (playerHealth == null)
                playerHealth = FindAnyObjectByType<PlayerHealth>();
            return playerHealth;
        }
    }

    public override string PickupBlockedMessage => Player != null && Player.ShieldsFull ? "Shields full" : null;

    public override bool TryPickup(InventoryController inventoryController)
    {
        if (!isActiveAndEnabled || Player == null || !Player.RestoreShields(slotsRestored))
            return false;

        PlayPickupSound(); // sound: shields skip the base TryPickup, so they play the item sound here

        gameObject.SetActive(false);
        Destroy(gameObject);
        return true;
    }
}