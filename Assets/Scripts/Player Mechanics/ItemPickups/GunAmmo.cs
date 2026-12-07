using System;
using System.Collections;
using UnityEngine;

// Attach to the same GameObject as Gun.
public class GunAmmo : MonoBehaviour
{
    [Min(1)] public int maxAmmo = 12;
    [Min(0)] public int currentAmmo = 6;
    public ItemDefinition ammoItem;
    public InventoryController inventoryController;
    [Tooltip("Seconds for a full reload. Individual shells use the animation timing instead.")]
    [Min(0.01f)] public float reloadTime = 2f;
    [Tooltip("Use the PlayShellLoadSound and LoadShell animation events for each shell.")]
    [SerializeField] private bool reloadOneAtATime;
    [SerializeField] private Animator reloadAnimator;
    [SerializeField] private AudioSource reloadAudio;

    // Keep input locked while the last shell animation returns to idle.
    public bool IsReloading => reloadRequested ||
        (reloadOneAtATime && reloadAnimator != null && reloadAnimator.isActiveAndEnabled &&
         reloadAnimator.GetCurrentAnimatorStateInfo(0).IsTag("Reload"));
    public bool BlocksAim => reloadOneAtATime && IsReloading;
    public event Action AmmoChanged;

    private Coroutine reloadRoutine;
    private bool reloadRequested;
    private bool audioPaused;
    private bool shootingEnabled = true;

    void Awake()
    {
        maxAmmo = Mathf.Max(1, maxAmmo);
        currentAmmo = Mathf.Clamp(currentAmmo, 0, maxAmmo);
    }

    void Start()
    {
        if (inventoryController == null)
            inventoryController = FindAnyObjectByType<InventoryController>();

        if (ammoItem == null)
            Debug.LogWarning("GunAmmo needs an ammo ItemDefinition to reload.", this);
    }

    void Update()
    {
        // Opening the inventory stops animation time without pausing the AudioListener.
        if (reloadAudio != null)
        {
            if (Time.timeScale == 0f && !audioPaused && reloadAudio.isPlaying)
            {
                reloadAudio.Pause();
                audioPaused = true;
            }
            else if (Time.timeScale > 0f && audioPaused)
            {
                reloadAudio.UnPause();
                audioPaused = false;
            }
        }

        // Also retries if spare ammo is picked up after the gun becomes empty.
        if (shootingEnabled && Time.timeScale > 0f && currentAmmo == 0 && !IsReloading)
            TryStartReload();
    }

    public void SetShootingEnabled(bool enabled)
    {
        shootingEnabled = enabled;
        if (!enabled)
            CancelReload();
    }

    public bool TryUseRound()
    {
        if (IsReloading || currentAmmo <= 0)
            return false;

        currentAmmo--;
        AmmoChanged?.Invoke();
        return true;
    }

    public bool Uses(ItemDefinition item)
    {
        return ammoItem == null || ammoItem == item;
    }

    // Updates the HUD and returns any amount that did not fit.
    public int AddAmmo(int amount)
    {
        if (amount <= 0)
            return amount;

        int loaded = Mathf.Min(amount, Mathf.Max(0, maxAmmo - currentAmmo));
        currentAmmo += loaded;
        if (loaded > 0)
            AmmoChanged?.Invoke();
        return amount - loaded;
    }

    public int GetReserveAmmo()
    {
        if (ammoItem == null || inventoryController == null || inventoryController.Inventory == null)
            return 0;

        int total = 0;
        foreach (ItemInstance stack in inventoryController.Inventory.Items)
            if (stack.def == ammoItem)
                total += Mathf.Max(0, stack.stackQuantity);
        return total;
    }

    private bool CanLoad => currentAmmo < maxAmmo && GetReserveAmmo() > 0;

    public bool TryStartReload()
    {
        if (!isActiveAndEnabled || !shootingEnabled || IsReloading || !CanLoad)
            return false;

        if (reloadOneAtATime && (reloadAnimator == null || !reloadAnimator.isActiveAndEnabled))
            return false;

        SetReloading(true);
        if (!reloadOneAtATime)
        {
            PlayReloadSound();
            reloadRoutine = StartCoroutine(Reload());
        }
        return true;
    }

    private IEnumerator Reload()
    {
        yield return new WaitForSeconds(Mathf.Max(0.01f, reloadTime));
        reloadRoutine = null;
        SetReloading(false);
        LoadFromInventory(maxAmmo - currentAmmo);
    }

    public void PlayReloadSound()
    {
        if (reloadRequested && reloadAudio != null && CanLoad)
            reloadAudio.Play();
    }

    // Called once per loop by the UI_Shotgun_Reload animation.
    public void LoadShell()
    {
        if (!reloadRequested || !reloadOneAtATime)
            return;

        LoadFromInventory(1);
        if (!CanLoad)
            SetReloading(false);
    }

    private void LoadFromInventory(int amount)
    {
        // Recheck the live stacks because the player can drop ammo mid-animation.
        if (inventoryController == null)
            return;

        int needed = Mathf.Min(amount, maxAmmo - currentAmmo);
        AddAmmo(inventoryController.TakeAmmo(ammoItem, needed));
    }

    private void SetReloading(bool value)
    {
        reloadRequested = value;
        if (reloadAnimator != null && reloadAnimator.isActiveAndEnabled)
            reloadAnimator.SetBool("Reloading", value);
    }

    private void CancelReload()
    {
        if (reloadRoutine != null)
            StopCoroutine(reloadRoutine);
        reloadRoutine = null;
        if (reloadRequested)
            SetReloading(false);
        if (reloadAudio != null)
            reloadAudio.Stop();
        audioPaused = false;
    }

    void OnDisable()
    {
        CancelReload();
    }
}

