using UnityEngine;

public class LockedDoor : MonoBehaviour
{
    public Animator doorAnim;
    [SerializeField] private InventoryController inventoryController;
    private bool isUnlocked;

    private void OnTriggerEnter(Collider other)
    {
        if (isUnlocked || !other.CompareTag("Player"))
            return;

        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryController>();

        if (inventoryController == null || doorAnim == null)
        {
            Debug.LogError("Locked door needs an inventory and door animator.", this);
            return;
        }

        ItemInstance key = inventoryController.FindItem("Key");
        if (key == null)
            return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        WeaponLoadout weapons = FindAnyObjectByType<WeaponLoadout>();
        if (health == null || weapons == null)
        {
            Debug.LogError("Door upgrades need player health and a weapon loadout.", this);
            return;
        }

        // Reserve the reward before consuming the key. Multiple doors can queue choices.
        if (!DialoguePopup.TryShowDoorUpgrade(weapons.IncreaseDamage, health.IncreaseMaxHealth, inventoryController.ExpandGrid))
            return;

        isUnlocked = true;
        inventoryController.UseKey(key);
        doorAnim.SetTrigger("OpenDoor");
    }
}
