using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponLoadout : MonoBehaviour
{
    [Tooltip("Number keys select these slots in order, starting at 1.")]
    [SerializeField] private Gun[] slots;
    [SerializeField] private AmmoHUD ammoHUD;

    private readonly HashSet<Gun> unlocked = new HashSet<Gun>();
    private Gun equipped;
    private bool inventoryAllowsInput = true;

    public bool IsAiming { get; private set; }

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

    private void Equip(Gun gun)
    {
        if (equipped == gun)
            return;

        if (equipped != null)
            equipped.SetEquipped(false);

        equipped = gun;
        equipped.SetEquipped(true);
        ammoHUD.SetGun(equipped.Ammo);
    }

    private void Update()
    {
        if (!inventoryAllowsInput || Time.timeScale <= 0f)
            return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            for (int i = 0; i < slots.Length && i < 9; i++)
            {
                Key key = (Key)((int)Key.Digit1 + i);
                if (keyboard[key].wasPressedThisFrame && unlocked.Contains(slots[i]))
                    Equip(slots[i]);
            }
        }

        if (equipped == null)
            return;

        Mouse mouse = Mouse.current;
        IsAiming = mouse != null && mouse.rightButton.isPressed;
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
