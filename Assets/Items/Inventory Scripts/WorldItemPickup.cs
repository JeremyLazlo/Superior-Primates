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

    private ItemInstance contents;

    public ItemDefinition ItemDefinition => itemDefinition;
    public virtual string PickupBlockedMessage => null;

    protected virtual ItemInstance CreateContents()
    {
        return new ItemInstance { def = itemDefinition, unlocksWeapon = unlocksWeapon };
    }

    public virtual bool TryPickup(InventoryController inventoryController)
    {
        if (!isActiveAndEnabled || inventoryController == null || itemDefinition == null)
            return false;

        contents ??= CreateContents();
        int collected = inventoryController.Collect(contents);
        if (collected == 0)
            return false;

        contents.stackQuantity -= collected;
        if (contents.unlocksWeapon)
        {
            if (weaponLoadout == null)
                weaponLoadout = FindAnyObjectByType<WeaponLoadout>();

            if (weaponLoadout != null)
                weaponLoadout.Unlock(itemDefinition);
            else
                Debug.LogError("Weapon pickup needs a WeaponLoadout in the scene.", this);
        }

        if (contents.stackQuantity == 0)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        return true;
    }

    public static void SpawnDropped(ItemInstance item, Vector3 position)
    {
        // Use the same pickup path for placed and dropped items, including partial stacks.
        Sprite icon = item.def.itemIcon;
        GameObject root = icon != null ? new GameObject() : GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = item.def.itemName + " (Dropped)";
        root.transform.position = position;
        WorldItemPickup pickup = root.AddComponent<WorldItemPickup>();
        pickup.itemDefinition = item.def;
        pickup.contents = item;

        if (icon == null)
        {
            // Some unfinished item definitions have no art. Keep those pickups visible.
            root.transform.localScale = Vector3.one * 0.45f;
            root.GetComponent<BoxCollider>().isTrigger = true;
            return;
        }

        BoxCollider trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.size = Vector3.one * 0.6f;

        GameObject visual = new GameObject("ItemVisual", typeof(SpriteRenderer));
        visual.transform.SetParent(root.transform, false);
        float size = Mathf.Max(icon.bounds.size.x, icon.bounds.size.y);
        visual.transform.localScale = Vector3.one * (0.6f / size);
        visual.AddComponent<WorldItemBillboard>();
    }
}
