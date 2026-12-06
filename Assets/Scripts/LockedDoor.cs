using System.Collections;
using TMPro;
using UnityEngine;

public class LockedDoor : MonoBehaviour
{
    public Animator doorAnim;
    public AudioClip unlockSound;               // sound: the click, plays the moment the key works
    public AudioClip openSound;                 // sound: the door sliding open, plays right after the click
    public float openSoundDelay = 0.25f;        // sound: seconds between the click and the open sound
    [Range(0f, 1f)] public float openVolume = 1f;
    [SerializeField] private InventoryController inventoryController;
    private bool isUnlocked;
    private ChangeDoorMat doorMatChanger;
    private KeyNumDisplay keyNumDisplay;
    public int numKeys = 1;     //keys needed to open; default 1

    public void Start()
    {
        doorMatChanger = GetComponentInChildren<ChangeDoorMat>();
        keyNumDisplay = GetComponentInChildren<KeyNumDisplay>();
    }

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

        //Use keys in inventory
        while(numKeys > 0 && key != null)
        {
            inventoryController.UseKey(key);
            numKeys--;
            key = inventoryController.FindItem("Key");
        }
        //Update display
        if(!keyNumDisplay)
            keyNumDisplay = GetComponentInChildren<KeyNumDisplay>();
        if(keyNumDisplay)
        {
            keyNumDisplay.updateNumDisplay();
        }

        //Return if keys are still needed
        if(numKeys > 0)
        {
            Debug.Log(numKeys + " keys left");
            return;
        }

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
        //inventoryController.UseKey(key);
        //Change door material to unlocked
        if(!doorMatChanger)
            doorMatChanger = GetComponentInChildren<ChangeDoorMat>();
        if(doorMatChanger)
            doorMatChanger.changeToUnlock();
        doorAnim.SetTrigger("OpenDoor");

        // sound: click first, then the door sliding open
        StartCoroutine(PlayDoorSounds());
    }

    // sound: the upgrade popup freezes time and pauses audio, so these sounds ignore both
    private IEnumerator PlayDoorSounds()
    {
        if (unlockSound != null)
        {
            PlaySoundIgnoringPause(unlockSound);
            yield return new WaitForSecondsRealtime(openSoundDelay);
        }

        if (openSound != null)
            PlaySoundIgnoringPause(openSound);
    }

    // sound: plays a clip at the door even while the game is paused, then cleans itself up
    private void PlaySoundIgnoringPause(AudioClip clip)
    {
        GameObject soundObject = new GameObject("DoorSound");
        soundObject.transform.position = transform.position;

        AudioSource source = soundObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = openVolume;
        source.spatialBlend = 1f;
        source.ignoreListenerPause = true;
        source.Play();

        Destroy(soundObject, clip.length + 0.5f);
    }
}