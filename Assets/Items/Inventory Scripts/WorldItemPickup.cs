using UnityEngine;
using UnityEngine.Serialization;

public class WorldItemPickup : MonoBehaviour
{
    [SerializeField] private ItemDefinition itemDefinition;

    [Header("Weapon Unlock")]
    [FormerlySerializedAs("unlocksShotgun")]
    [SerializeField] private bool unlocksWeapon;
    [FormerlySerializedAs("shotgunUnlockController")]
    [SerializeField] private WeaponLoadout weaponLoadout;

    public ItemDefinition ItemDefinition => itemDefinition;
    public virtual string PickupBlockedMessage => null;

    public virtual bool TryPickup(InventoryController inventoryController)
    {
        if (inventoryController == null)
        {
            Debug.LogWarning(
                "Cannot pick up item: InventoryController is missing."
            );
            return false;
        }

        if (itemDefinition == null)
        {
            Debug.LogWarning(
                $"Cannot pick up {gameObject.name}: No ItemDefinition assigned."
            );
            return false;
        }

        bool success = inventoryController.TryAddItem(itemDefinition);

        Debug.Log($"Pickup result for {gameObject.name}: {success}");

        if (!success)
            return false;

        if (unlocksWeapon)
        {
            if (weaponLoadout == null)
                weaponLoadout = FindAnyObjectByType<WeaponLoadout>();

            if (weaponLoadout != null)
                weaponLoadout.Unlock(itemDefinition);
            else
                Debug.LogError("Weapon pickup needs a WeaponLoadout in the scene.", this);
        }

        Destroy(gameObject);
        return true;
    }
}
