using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponLoadout : MonoBehaviour
{
    [Tooltip("Number keys select slots starting at 1. Scroll up for the next unlocked slot or down for the previous one.")]
    [SerializeField] private Gun[] slots;
    [SerializeField] private AmmoHUD ammoHUD;

    private readonly HashSet<Gun> unlocked = new HashSet<Gun>();
    private Gun equipped;
    private bool inventoryAllowsInput = true;

    public bool IsAiming { get; private set; }

    public void IncreaseDamage()
    {
        foreach (Gun gun in slots)
        {
            if (gun != null)
                gun.damage *= 1.1f;
        }
    }

    public void Unlock(ItemDefinition item)
    {
        if (item == null)
            return;

        foreach (Gun gun in slots)
        {
            if (gun != null && gun.weaponItem != null &&
                gun.weaponItem.itemID == item.itemID && unlocked.Add(gun))
            {
                Equip(gun);
                return;
            }
        }
    }

    public void Remove(ItemDefinition item)
    {
        foreach (Gun gun in slots)
        {
            if (gun != null && gun.weaponItem != null && gun.weaponItem.itemID == item.itemID)
                unlocked.Remove(gun);
        }

        if (equipped != null && !unlocked.Contains(equipped))
            Equip(System.Array.Find(slots, slot => slot != null && unlocked.Contains(slot)));
    }

    private void Equip(Gun gun)
    {
        if (equipped == gun)
            return;

        if (equipped != null)
            equipped.SetEquipped(false);

        equipped = gun;
        IsAiming = false;
        if (equipped != null)
            equipped.SetEquipped(true);
        ammoHUD.SetGun(equipped != null ? equipped.Ammo : null);
    }

    private void SelectWeapon(Keyboard keyboard, Mouse mouse)
    {
        if (keyboard != null)
        {
            for (int i = Mathf.Min(slots.Length, 9) - 1; i >= 0; i--)
            {
                Key key = (Key)((int)Key.Digit1 + i);
                if (keyboard[key].wasPressedThisFrame && slots[i] != null && unlocked.Contains(slots[i]))
                {
                    Equip(slots[i]);
                    return;
                }
            }
        }

        float scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
        if (scroll == 0f || equipped == null || unlocked.Count < 2)
            return;

        int direction = scroll > 0f ? 1 : -1;
        int index = System.Array.IndexOf(slots, equipped);
        for (int step = 1; step < slots.Length; step++)
        {
            index = (index + direction + slots.Length) % slots.Length;
            Gun candidate = slots[index];
            if (candidate != null && candidate != equipped && unlocked.Contains(candidate))
            {
                Equip(candidate);
                return;
            }
        }
    }

    private void Update()
    {
        if (!inventoryAllowsInput || Time.timeScale <= 0f)
            return;

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        SelectWeapon(keyboard, mouse);
        if (equipped == null)
            return;

        IsAiming = mouse != null && mouse.rightButton.isPressed && !equipped.Ammo.BlocksAim;
        if (equipped.weaponAnimator != null)
            equipped.weaponAnimator.SetBool("Aim", IsAiming);

        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            equipped.Ammo.TryStartReload();

        if (mouse != null && (mouse.leftButton.wasPressedThisFrame ||
                              (equipped.holdToFire && mouse.leftButton.isPressed)))
            equipped.TryFire();
    }

    public void SetInventoryAllowsShooting(bool allowed)
    {
        inventoryAllowsInput = allowed;
    }
}
