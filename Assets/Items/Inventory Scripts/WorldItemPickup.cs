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

    [Header("Sounds")]
    [SerializeField] private AudioClip itemPickupSound;    // sound: ammo, health, shields, keys, anything that is not a gun
    [SerializeField] private AudioClip weaponPickupSound;  // sound: used instead when this pickup unlocks a weapon
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 1f;

    private ItemInstance contents;

    public ItemDefinition ItemDefinition => itemDefinition;
    public virtual string PickupBlockedMessage => null;

    protected virtual ItemInstance CreateContents()
    {
        return new ItemInstance { def = itemDefinition, unlocksWeapon = unlocksWeapon };
    }

    // sound: picks the gun sound or the item sound, then plays it where the pickup is
    // PlayClipAtPoint is used because the pickup object gets destroyed right after
    protected void PlayPickupSound()
    {
        AudioClip clip = unlocksWeapon ? weaponPickupSound : itemPickupSound;
        if (clip == null)
            clip = itemPickupSound; // no gun sound set, fall back to the item sound

        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, transform.position, pickupVolume);
    }

    public virtual bool TryPickup(InventoryController inventoryController)
    {
        if (!isActiveAndEnabled || inventoryController == null || itemDefinition == null)
            return false;

        contents ??= CreateContents();
        int collected = inventoryController.Collect(contents);
        if (collected == 0)
            return false;

        PlayPickupSound(); // sound: only plays when something was actually picked up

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